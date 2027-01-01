using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using LeftHolding.Core;
using LeftHolding.Core.Bots;

namespace LeftHolding.Game;

/// <summary>
/// Glue between the rules engine and the 3D table. Owns the engine, asks bots or the local
/// player for actions, applies them, logs the events and moves the cards.
///
/// A game is a <see cref="Match"/>: rounds until one player is left. Each round's loser is shot, the
/// cards are gathered and reshuffled, and the survivors are dealt a new round (the deck suits the
/// players left). The table never resizes: the dead stay slumped at their seats. If you're shot, you
/// watch the chipmunks play it out.
///
/// The turret: hangs over the table and swivels to aim at whoever's turn it is (that chipmunk looks
/// nervous). When the last player gets out it swings onto the one left holding cards and shoots them.
/// It's presentation only, derived from PlayStarted / TurnStarted / GameOver events.
///
/// Greybox simplification: after each action the table is re-laid out from the current state
/// in one tween. A proper per-event EventPlayer (card-by-card animation, character reactions)
/// replaces <see cref="Relayout"/> in a later milestone.
/// </summary>
public partial class GameDirector : Node3D
{
    public const int LocalSeat = 0;
    private const double BaseBotThinkSeconds = 0.7;
    private const double BaseMoveSeconds = 0.35;

    // Scaled by the Game speed setting; read each time so changes apply mid-game.
    private static double BotThinkSeconds => BaseBotThinkSeconds * GameSettings.SpeedFactor;
    private static double MoveSeconds => BaseMoveSeconds * GameSettings.SpeedFactor;

    /// <summary>How fast a bot's Play_Card animation runs: 1.5x at normal speed (the card leaves the paw
    /// after ~1.3 s), faster or slower with the game speed setting.</summary>
    private static float PlayCardSpeed => (float)(1.5 / GameSettings.SpeedFactor);

    private readonly Dictionary<int, CardView> _cards = new();
    private readonly List<Node3D> _seatProps = new();
    private readonly Dictionary<int, Node3D> _opponents = new();
    private readonly HashSet<int> _selected = new();

    private Match? _match;

    /// <summary>The current round (from <see cref="_match"/>).</summary>
    private GameEngine? _engine;

    /// <summary>Seats shot so far this match, and the round each was shot in.</summary>
    private readonly Dictionary<int, int> _dead = new();
    private RuleSet _rules = RuleSet.Default;
    private IBot[] _bots = Array.Empty<IBot>();
    private TableLayout _layout = new(3);
    private int _generation;
    private bool _waitingForLocal;
    private Vector2? _pendingClick;

    /// <summary>True: hand lies face down on the table. False: held up in view.</summary>
    private bool _handLowered;

    private Turret? _turret;

    /// <summary>
    /// Card under the mouse that's focused: your hand, the row you're playing from, any face-up card, or
    /// the play pile (stored as one of its cards; the whole top of the pile fans out).
    /// </summary>
    private int? _focusedCard;

    /// <summary>Invisible hover zone over the play pile (see TableLayout.PileHoverZone).</summary>
    private Area3D? _pileZone;

    /// <summary>Seat the turret is aimed at.</summary>
    private int? _targetSeat;

    /// <summary>The seat the turret just moved off: grinning with relief until it moves on again.</summary>
    private int? _relievedSeat;

    /// <summary>Chipmunks that picked up the pile: worried until the turret comes back round to them
    /// (no relief grin when it moves off).</summary>
    private readonly HashSet<int> _worried = new();

    /// <summary>Loser to shoot, set by GameOver and consumed by the turn loop.</summary>
    private int? _pendingShot;

    /// <summary>Game-over buttons wait until the match is over and the last shot has played.</summary>
    private bool _matchDone;


    /// <summary>Set by <see cref="Main"/> before this node enters the tree.</summary>
    public SeatedCamera Camera { get; set; } = null!;

    /// <summary>Set by <see cref="Main"/> before this node enters the tree.</summary>
    public Hud Hud { get; set; } = null!;

    public override void _Ready()
    {
        Hud.PlayPressed += OnPlayPressed;
        Hud.PickUpPressed += OnPickUpPressed;
        Hud.ConfirmPressed += OnConfirmPressed;
        Hud.PlayAgainPressed += () => NewGame(_layout.Players, NewSeed(), _rules);
    }

    public static int NewSeed() => (int)(Time.GetTicksUsec() % (ulong)int.MaxValue);

    /// <summary>Starts a new match (rounds until one player is left).</summary>
    /// <param name="rules">Rules for the match, including the deck chosen on the setup screen (used for the
    /// first round; later rounds use the standard deck for the players left). Reused by Play again.</param>
    public void NewGame(int players, int seed, RuleSet rules)
    {
        _rules = rules;
        _generation++;
        _match = new Match(players, seed, rules);
        _dead.Clear();
        foreach (var card in _cards.Values)
            card.QueueFree();
        _cards.Clear();
        foreach (var prop in _seatProps)
            prop.QueueFree();
        _seatProps.Clear();
        _opponents.Clear();
        _selected.Clear();
        _waitingForLocal = false;
        _targetSeat = null;
        _relievedSeat = null;
        _worried.Clear();
        _focusedCard = null;
        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
        _pendingShot = null;
        _matchDone = false;
        Hud.ClearSplatter();

        // The table is laid out for everyone who started, and stays that way all match.
        _layout = new TableLayout(players);
        Camera.SitAt(_layout.CameraPosition, _layout.CameraRestPitch, _layout.OverheadCamera);
        _bots = Enumerable.Range(0, players).Select(i => (IBot)new SimpleBot(unchecked(seed + i))).ToArray();

        SpawnSeats(players);
        SpawnPileZone();

        _turret?.QueueFree();
        _turret = new Turret { Position = TableLayout.TurretMount };
        AddChild(_turret);
        // Idle: barrel pointing straight down at the table until the first turn.
        _turret.AimAt(new Vector3(0f, TableLayout.TableTop, 0.001f), 0);

        Hud.ClearLog();
        Hud.ClearPowerPopups();
        Hud.ClearError();
        Hud.Log($"Seed {seed}");
        StartRound();
        _ = RunLoop(_generation);
    }

    /// <summary>
    /// Deals the next round of the match to the players still in. From round 2 the new cards start
    /// stacked on the draw pile and fly out to the players (the deal).
    /// </summary>
    private void StartRound()
    {
        foreach (var card in _cards.Values)
            card.QueueFree();
        _cards.Clear();
        _selected.Clear();
        _focusedCard = null;
        _targetSeat = null;
        _relievedSeat = null;
        _worried.Clear();
        _pendingShot = null;
        _waitingForLocal = false;

        _engine = _match!.StartNextRound(out var events);
        bool firstRound = _match.Round == 1;
        int i = 0;
        foreach (var card in _engine.State.AllCards())
        {
            var view = CardView.Create(card);
            AddChild(view);
            _cards[card.Id] = view;
            if (!firstRound)
                view.GlobalTransform = _layout.DrawPile(i++);
        }

        // Survivors cheer up for the new round; the dead stay dead.
        foreach (var (seat, chipmunk) in _opponents)
        {
            if (_dead.ContainsKey(seat))
                continue;
            ChipmunkFace.Set(chipmunk, ChipmunkFace.Happy);
            ChipmunkRig.Play(chipmunk, ChipmunkRig.Idle);
        }

        LogEvents(events);
        Relayout(firstRound ? 0 : 0.6 * GameSettings.SpeedFactor);
        UpdateHud();
    }

    /// <summary>
    /// Between rounds: the turret looks down, a "Round N" notice, and every card on the table is swept
    /// back into one face-down stack on the draw pile (the reshuffle) before the next deal.
    /// </summary>
    private async Task BetweenRounds(int generation)
    {
        int next = _match!.Round + 1;
        int left = _match.Alive.Count;
        Hud.ShowPowerPopup($"ROUND {next}", $"{left} players left. Reshuffling...");
        _turret?.AimAt(new Vector3(0f, TableLayout.TableTop, 0.001f), 0.65 * GameSettings.SpeedFactor);

        await Wait(0.8 * GameSettings.SpeedFactor);
        if (generation != _generation)
            return;

        int i = 0;
        foreach (var view in _cards.Values)
        {
            view.SetFocused(false);
            view.SetState(revealed: false, selected: false, playable: false);
            view.MoveTo(_layout.DrawPile(i++), 0.5 * GameSettings.SpeedFactor);
        }

        await Wait(Math.Max(1.0 * GameSettings.SpeedFactor, Hud.PowerPopupSecondsUntilRead));
        if (generation != _generation)
            return;

        StartRound();
        await Wait(0.6 * GameSettings.SpeedFactor);
    }

    // ---- turn loop ---------------------------------------------------------------------------

    private async Task RunLoop(int generation)
    {
        while (generation == _generation && _engine is { } engine)
        {
            var state = engine.State;

            if (state.Phase == Phase.Finished)
            {
                if (_pendingShot is { } loser)
                {
                    _pendingShot = null;
                    _waitingForLocal = false;
                    UpdateHud();
                    await PlayShot(generation, loser);
                    if (generation != _generation)
                        return;
                }

                if (_match!.RoundFinished)
                    LogEvents(_match.EndRound());

                if (!_match.IsOver)
                {
                    // Reshuffle and deal the survivors a new round, then carry on.
                    await BetweenRounds(generation);
                    if (generation != _generation)
                        return;
                    continue;
                }

                _matchDone = true;
                UpdateHud();
                return;
            }

            if (state.Phase == Phase.ChoosingFaceUp)
            {
                foreach (var player in state.Players)
                {
                    if (player.Seat != LocalSeat && !player.HasChosenFaceUp)
                        Submit(_bots[player.Seat].ChooseAction(engine.ViewFor(player.Seat)));
                }

                if (!state.Players[LocalSeat].HasChosenFaceUp)
                {
                    WaitForLocal();
                    return;
                }

                continue;
            }

            if (state.CurrentSeat == LocalSeat)
            {
                WaitForLocal();
                return;
            }

            UpdateHud();
            // Bots wait for any power-card popup to be read, so popups never fall behind the game.
            await Wait(Math.Max(BotThinkSeconds, Hud.PowerPopupSecondsUntilRead));
            if (generation != _generation)
                return;

            int seat = state.CurrentSeat;
            var action = _bots[seat].ChooseAction(engine.ViewFor(seat));

            // Playing cards: the chipmunk reaches out and puts them down; they fly to the pile as it lets go.
            if (action is PlayCards or PlayFaceDown && _opponents.TryGetValue(seat, out var actor) &&
                ChipmunkRig.PlayCardAt(actor, PlayCardSpeed) is { } release)
            {
                await Wait(release);
                if (generation != _generation)
                    return;
            }

            Submit(action);
            await Wait(MoveSeconds);
            if (generation != _generation)
                return;
        }
    }

    /// <summary>Waits in game time: the timer stops while the game is paused.</summary>
    private async Task Wait(double seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds, processAlways: false), SceneTreeTimer.SignalName.Timeout);

    public override void _ExitTree()
    {
        // Stop any running turn loop; it checks the generation after every await.
        _generation++;
        // Don't leave the pointing-hand cursor behind on the menus.
        Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
    }

    private bool Submit(GameAction action)
    {
        if (_engine is null)
            return false;

        var error = _engine.Validate(action);
        if (error is not null)
        {
            Hud.ShowError(error);
            return false;
        }

        Hud.ClearError();
        var events = _engine.Apply(action);
        LogEvents(events);
        ShowPowerPopup(events);
        TrackTurret(events);
        ReactToPickUps(events);
        Relayout(MoveSeconds);
        return true;
    }

    private void WaitForLocal()
    {
        _waitingForLocal = true;
        UpdateHud();
        Relayout(0.15);
    }

    private void ResumeAfterLocalAction()
    {
        _selected.Clear();
        _waitingForLocal = false;
        Relayout(MoveSeconds);
        _ = RunLoop(_generation);
    }

    // ---- local player input ------------------------------------------------------------------

    private void OnPlayPressed()
    {
        if (_waitingForLocal && _selected.Count > 0 && Submit(new PlayCards(LocalSeat, _selected.ToArray())))
            ResumeAfterLocalAction();
    }

    private void OnPickUpPressed()
    {
        if (_waitingForLocal && Submit(new PickUpPile(LocalSeat)))
            ResumeAfterLocalAction();
    }

    private void OnConfirmPressed()
    {
        if (_waitingForLocal && Submit(new ChooseFaceUp(LocalSeat, _selected.ToArray())))
            ResumeAfterLocalAction();
    }

    public override void _Process(double delta)
    {
        // Keep the Confirm / Play buttons just below the hand, even while the camera looks around.
        if (_engine is not null)
            Hud.PlaceHandButtons(BelowLocalHand());
    }

    /// <summary>Screen point a little below the lowest edge of the local player's hand.</summary>
    private Vector2 BelowLocalHand()
    {
        var hand = _engine!.State.Players[LocalSeat].Hand;
        int count = Math.Max(hand.Count, 1);
        float lowest = 0f;
        float sumX = 0f;

        for (int i = 0; i < count; i++)
        {
            // Always measured from the raised position so the buttons don't jump when the hand is lowered.
            var card = _layout.LocalHand(LocalSeat, i, count, selected: false, lowered: false);
            // The near edge of the card (local +Z) is the lowest point on screen.
            var nearEdge = card * new Vector3(0f, 0f, CardView.Length / 2f);
            var screen = Camera.UnprojectPosition(nearEdge);
            lowest = Mathf.Max(lowest, screen.Y);
            sumX += screen.X;
        }

        return new Vector2(sumX / count, lowest + 24f);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
            _pendingClick = click.Position;

        // Space (rebindable via InputActions.ToggleHand) raises/lowers the hand.
        if (@event.IsActionPressed(InputActions.ToggleHand))
        {
            GetViewport().SetInputAsHandled();
            SetHandLowered(!_handLowered);
        }
    }

    private void SetHandLowered(bool lowered)
    {
        if (_engine is null || _handLowered == lowered)
            return;

        _handLowered = lowered;
        UpdateHud();
        Relayout(0.25);
    }

    public override void _PhysicsProcess(double delta)
    {
        // Ray casts must run during the physics step.
        UpdateFocus(HoverTarget(GetViewport().GetMousePosition()));

        if (_pendingClick is not { } position)
            return;
        _pendingClick = null;

        if (CardUnder(position) is { } view)
            OnCardClicked(view.CardId);
    }

    private Area3D? AreaUnder(Vector2 screenPosition)
    {
        var from = Camera.ProjectRayOrigin(screenPosition);
        var to = from + Camera.ProjectRayNormal(screenPosition) * 20f;
        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.CollideWithAreas = true;
        query.CollideWithBodies = false;

        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        return hit.Count > 0 ? hit["collider"].AsGodotObject() as Area3D : null;
    }

    private CardView? CardUnder(Vector2 screenPosition) => AreaUnder(screenPosition)?.GetParent() as CardView;

    /// <summary>Card id under the pointer for hover purposes; the pile zone counts as the top pile card.</summary>
    private int? HoverTarget(Vector2 screenPosition)
    {
        var area = AreaUnder(screenPosition);
        if (area is not null && area == _pileZone)
        {
            var pile = _engine?.State.PlayPile;
            return pile is { Count: > 0 } ? pile[pile.Count - 1].Id : null;
        }

        return (area?.GetParent() as CardView)?.CardId;
    }

    /// <summary>Focuses the hovered card if it can be focused, and re-lays out the focusable cards when that changes.</summary>
    private void UpdateFocus(int? hoveredCard)
    {
        int? focus = hoveredCard is { } id && CanFocus(id) ? id : null;
        if (focus == _focusedCard)
            return;

        if (_focusedCard is { } previous && _cards.TryGetValue(previous, out var oldView))
            oldView.SetFocused(false);
        _focusedCard = focus;
        if (focus is { } current)
            _cards[current].SetFocused(true);

        // Pointing hand only where a click does something; looking at the pile / face-ups keeps the arrow.
        bool clickable = focus is { } card && IsClickable(card);
        Input.SetDefaultCursorShape(clickable ? Input.CursorShape.PointingHand : Input.CursorShape.Arrow);
        Relayout(0.12, focusOnly: true);
    }

    /// <summary>
    /// Focusable cards: your hand (while raised); any face-up card at the table; your face-down cards
    /// when you're playing from them; and the play pile (its top cards fan out). Hover is local only:
    /// it changes nothing in the game and other players never see it.
    /// </summary>
    private bool CanFocus(int cardId)
    {
        if (_engine is null || _engine.State.Phase == Phase.Finished)
            return false;

        var state = _engine.State;
        var me = state.Players[LocalSeat];
        if (me.Hand.Any(c => c.Id == cardId))
            return !_handLowered;

        if (state.PlayPile.Any(c => c.Id == cardId))
            return true;

        if (state.Players.Any(p => p.FaceUp.Any(c => c.Id == cardId)))
            return true;

        return me.ActiveSource == CardSource.FaceDown && me.FaceDown.Any(c => c.Id == cardId);
    }

    /// <summary>Cards a click acts on: your hand, or the row you're playing from.</summary>
    private bool IsClickable(int cardId)
    {
        if (_engine is null)
            return false;

        var me = _engine.State.Players[LocalSeat];
        bool inActiveRow = me.ActiveSource switch
        {
            CardSource.Hand => me.Hand.Any(c => c.Id == cardId),
            CardSource.FaceUp => me.FaceUp.Any(c => c.Id == cardId),
            CardSource.FaceDown => me.FaceDown.Any(c => c.Id == cardId),
            _ => false,
        };
        return inActiveRow || me.Hand.Any(c => c.Id == cardId);
    }

    private void SpawnPileZone()
    {
        _pileZone = new Area3D { Name = "PileHoverZone" };
        _pileZone.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = TableLayout.PileHoverZoneSize } });
        AddChild(_pileZone);
        _pileZone.GlobalTransform = _layout.PileHoverZone;
        _seatProps.Add(_pileZone);
    }

    private void OnCardClicked(int cardId)
    {
        if (_engine is null)
            return;

        var me = _engine.State.Players[LocalSeat];

        // Clicking a lowered hand picks it back up rather than selecting a card you can't see.
        if (_handLowered && me.Hand.Any(c => c.Id == cardId))
        {
            SetHandLowered(false);
            return;
        }

        if (!_waitingForLocal)
            return;

        if (_engine.State.Phase == Phase.ChoosingFaceUp)
        {
            if (me.Hand.Any(c => c.Id == cardId))
                ToggleSelected(cardId);
            return;
        }

        var source = me.ActiveSource;
        if (source == CardSource.FaceDown)
        {
            int index = IndexOf(me.FaceDown, cardId);
            if (index >= 0 && Submit(new PlayFaceDown(LocalSeat, index)))
                ResumeAfterLocalAction();
            return;
        }

        var cards = source == CardSource.Hand ? me.Hand : me.FaceUp;
        var card = cards.FirstOrDefault(c => c.Id == cardId);
        if (card is null)
            return;

        // Selecting a different face starts a new selection.
        if (_selected.Count > 0)
        {
            var first = cards.FirstOrDefault(c => _selected.Contains(c.Id));
            if (first is null || !first.SameFaceAs(card))
                _selected.Clear();
        }

        ToggleSelected(cardId);
    }

    private void ToggleSelected(int cardId)
    {
        if (!_selected.Remove(cardId))
            _selected.Add(cardId);
        UpdateHud();
        Relayout(0.12);
    }

    // ---- presentation ------------------------------------------------------------------------

    private void SpawnSeats(int players)
    {
        for (int seat = 0; seat < players; seat++)
        {
            if (seat == LocalSeat)
            {
                var chair = Placeholder.Spawn(AssetManifest.Chair, "your seat");
                AddChild(chair);
                ToonStyle.Apply(chair);
                chair.GlobalTransform = _layout.SeatProp(seat, _layout.ChairRadius);
                _seatProps.Add(chair);
                continue;
            }

            // Chipmunks are small: they stand on a stool so their faces are at about your eye height.
            var stool = Placeholder.Spawn(AssetManifest.Stool, $"seat {seat}");
            AddChild(stool);
            ToonStyle.Apply(stool);
            stool.GlobalTransform = _layout.SeatProp(seat, _layout.CharacterRadius);
            _seatProps.Add(stool);

            var opponent = Placeholder.Spawn(AssetManifest.OpponentFor(seat), $"seat {seat}");
            AddChild(opponent);
            ToonStyle.Apply(opponent, character: true);
            ChipmunkFace.Set(opponent, ChipmunkFace.Happy);
            ChipmunkRig.StartIdle(opponent);
            opponent.GlobalTransform = _layout.CharacterSpot(seat);
            AddCharacterLights(opponent.GlobalTransform);
            _seatProps.Add(opponent);
            _opponents[seat] = opponent;
        }
    }

    /// <summary>
    /// Each chipmunk's own lights, which light only the chipmunks (<see cref="Lighting.CharacterLayer"/>):
    /// a key in front, above and to one side, so the face has a lit side and a shadow side; and a warm rim
    /// behind and above, a bright edge on the ears and head that lifts it off the room. They stay where
    /// they are when the chipmunk is shot.
    /// </summary>
    private void AddCharacterLights(Transform3D spot)
    {
        // Fronts face +Z (towards the table): in front is +Z, behind is -Z. The face is at about y 0.66.
        AddCharacterLight(spot, "Character key", new Vector3(0.55f, 1.25f, 0.85f),
                          new Color(1f, 0.9f, 0.78f), energy: 1.1f, range: 1.7f);
        AddCharacterLight(spot, "Character rim", new Vector3(-0.15f, 1.1f, -0.4f),
                          new Color(1f, 0.78f, 0.52f), energy: 2.4f, range: 1.0f);
    }

    private void AddCharacterLight(Transform3D spot, string name, Vector3 local, Color colour, float energy,
                                   float range)
    {
        var light = new OmniLight3D
        {
            Name = name,
            LightColor = colour,
            LightEnergy = energy,
            OmniRange = range,
            LightCullMask = Lighting.CharacterLayer,
            ShadowEnabled = false,
            Visible = !Lighting.Classic,
        };
        light.AddToGroup(Lighting.NewLightsGroup);
        AddChild(light);
        light.GlobalPosition = spot * local;
        _seatProps.Add(light);
    }

    // ---- turret ------------------------------------------------------------------------------

    /// <summary>A chipmunk that picks up the pile looks worried (until the turret comes back to it).</summary>
    private void ReactToPickUps(IReadOnlyList<GameEvent> events)
    {
        foreach (var e in events)
        {
            if (e is PilePickedUp pickUp && !_dead.ContainsKey(pickUp.Seat) &&
                _opponents.TryGetValue(pickUp.Seat, out var chipmunk))
            {
                _worried.Add(pickUp.Seat);
                ChipmunkFace.Set(chipmunk, ChipmunkFace.Worried);
            }
        }
    }

    /// <summary>Points the turret at whoever's turn it is, and notes the loser.</summary>
    private void TrackTurret(IReadOnlyList<GameEvent> events)
    {
        foreach (var e in events)
        {
            switch (e)
            {
                case PlayStarted started:
                    Target(started.FirstSeat);
                    break;

                case TurnStarted turn:
                    // An extra turn for the same player doesn't move it.
                    Target(turn.Seat);
                    break;

                case GameOver over:
                    // PlayShot swings it round to the one left holding cards.
                    _pendingShot = over.Loser;
                    break;
            }
        }
    }

    /// <summary>
    /// Swivels the turret onto a seat. Faces: everyone is happy by default; the chipmunk it just moved off
    /// breaks into a big relieved grin, which settles back to happy when the turret moves on again; one
    /// that picked up the pile stays worried instead, until the turret comes back round to it. The one in
    /// its sights does the nervous animation.
    /// </summary>
    private void Target(int seat)
    {
        if (_turret is null || _targetSeat == seat)
            return;

        if (_relievedSeat is { } calmer && calmer != seat && !_dead.ContainsKey(calmer) &&
            !_worried.Contains(calmer) && _opponents.TryGetValue(calmer, out var settled))
            ChipmunkFace.Set(settled, ChipmunkFace.Happy);
        _relievedSeat = null;

        if (_targetSeat is { } previous && !_dead.ContainsKey(previous) &&
            _opponents.TryGetValue(previous, out var relieved))
        {
            if (!_worried.Contains(previous))
            {
                ChipmunkFace.Set(relieved, ChipmunkFace.Grin);
                _relievedSeat = previous;
            }
            ChipmunkRig.Play(relieved, ChipmunkRig.Idle);
        }
        if (_opponents.TryGetValue(seat, out var targeted))
        {
            if (_worried.Remove(seat))
                ChipmunkFace.Set(targeted, ChipmunkFace.Happy);
            ChipmunkRig.Play(targeted, ChipmunkRig.Nervous);
        }

        _targetSeat = seat;
        _turret.AimAt(HeadPosition(seat), 0.65 * GameSettings.SpeedFactor);
    }

    /// <summary>Where the turret aims for a seat: your eyes, or a chipmunk's face.</summary>
    private Vector3 HeadPosition(int seat) =>
        seat == LocalSeat
            ? _layout.CameraPosition
            : _layout.CharacterSpot(seat) * TableLayout.ChipmunkFaceSpot;

    /// <summary>
    /// Swings onto the loser, a beat of silence, then bang: flash, shake and cartoon gore.
    /// An opponent gets its Dead face (X-eyes) and a red splash, snaps back from the hit and slumps forward onto the
    /// table edge, where it stays for the rest of the match; if it's you, the screen is splattered.
    /// </summary>
    private async Task PlayShot(int generation, int loser)
    {
        if (_turret is null)
            return;

        Target(loser);
        await Wait(1.2);
        if (generation != _generation)
            return;

        _turret.Fire();
        Hud.FlashWhite();
        Camera.Shake(0.05f, 0.6);

        foreach (var (seat, chipmunk) in _opponents)
        {
            if (seat != loser && !_dead.ContainsKey(seat))
                ChipmunkFace.Set(chipmunk, ChipmunkFace.Worried);
        }

        _dead[loser] = _match?.Round ?? 1;
        if (loser == LocalSeat)
        {
            Hud.Splatter();
        }
        else if (_opponents.TryGetValue(loser, out var opponent))
        {
            ChipmunkFace.Set(opponent, ChipmunkFace.Dead);
            var head = HeadPosition(loser);
            Gore.Splash(this, head, head - _turret.PivotPosition + Vector3.Up * 0.3f);
            SlumpDead(opponent, loser);
        }

        await Wait(loser == LocalSeat ? 2.4 : 1.8);
    }

    /// <summary>
    /// The hit: the head snaps back, hangs there a moment, then the chipmunk slumps forward with its
    /// face on the table edge, gives a little bounce, and stays put. A blood splat spreads on the table
    /// under its head. With the rigged model the "lose" animation does the head snap and the floppy
    /// head and arms; the whole body only tips forward from its feet. (Older models: the whole body
    /// tips back for the snap.)
    /// </summary>
    private void SlumpDead(Node3D chipmunk, int seat)
    {
        var rest = _layout.CharacterSpot(seat);
        Transform3D Tilted(float degrees) =>
            rest * new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(degrees)), Vector3.Zero);

        // Positive tips the head forward (toward the table, +Z), negative back.
        var tween = chipmunk.CreateTween();
        if (ChipmunkRig.Play(chipmunk, ChipmunkRig.Lose))
        {
            // The animation's head snap takes ~0.4 s; then tip over as it flops.
            tween.TweenInterval(0.4);
        }
        else
        {
            tween.TweenProperty(chipmunk, "global_transform", Tilted(-24f), 0.07)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            tween.TweenInterval(0.25);
        }
        tween.TweenProperty(chipmunk, "global_transform", Tilted(TableLayout.SlumpDegrees), 0.55)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(chipmunk, "global_transform", Tilted(TableLayout.SlumpDegrees - 5f), 0.09)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(chipmunk, "global_transform", Tilted(TableLayout.SlumpDegrees), 0.12)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() => AddBloodPool(seat)));
    }

    /// <summary>A red splat (Decal) on the table under a slumped chipmunk's head; stays all match.</summary>
    private void AddBloodPool(int seat)
    {
        if (!ResourceLoader.Exists(AssetManifest.SplatterTexture))
            return;

        // Under the head, nudged onto the table top.
        var slumped = _layout.CharacterSpot(seat) *
                      new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(TableLayout.SlumpDegrees)), Vector3.Zero);
        var head = slumped * TableLayout.ChipmunkFaceSpot;
        var inward = new Vector3(-head.X, 0f, -head.Z).Normalized();
        var spot = new Vector3(head.X, TableLayout.TableTop, head.Z) + inward * 0.08f;

        var decal = new Decal
        {
            Size = new Vector3(0.55f, 0.3f, 0.4f),
            TextureAlbedo = GD.Load<Texture2D>(AssetManifest.SplatterTexture),
            Modulate = new Color(1f, 1f, 1f, 0f),
        };
        AddChild(decal);
        decal.GlobalPosition = spot;
        decal.Rotation = new Vector3(0f, (float)GD.RandRange(0.0, Mathf.Tau), 0f);
        _seatProps.Add(decal);
        decal.CreateTween().TweenProperty(decal, "modulate:a", 1f, 0.5);
    }

    /// <summary>Moves every card to where the current state says it should be.</summary>
    /// <param name="focusOnly">
    /// Only move cards that hover focus can affect (your cards, the play pile, face-up rows), so other
    /// moves in progress aren't rushed.
    /// </param>
    private void Relayout(double seconds, bool focusOnly = false)
    {
        if (_engine is null)
            return;

        // Drop focus from a card that's no longer focusable (played, picked up, hand lowered...).
        if (_focusedCard is { } focusedId && !CanFocus(focusedId))
        {
            if (_cards.TryGetValue(focusedId, out var stale))
                stale.SetFocused(false);
            _focusedCard = null;
            Input.SetDefaultCursorShape(Input.CursorShape.Arrow);
        }

        var state = _engine.State;
        var me = state.Players[LocalSeat];
        bool myTurn = _waitingForLocal && state.Phase == Phase.Playing && state.CurrentSeat == LocalSeat;
        var activeSource = me.ActiveSource;

        void Place(Card card, Transform3D target, bool revealed, CardSource? zone = null)
        {
            var view = _cards[card.Id];
            // A lowered hand shows only plain card backs: no selection or playable tint.
            bool hiddenHand = zone == CardSource.Hand && _handLowered;
            // Cards you'll play from next (not face-down: you don't know those). Too-low ones are crossed
            // out all game long, following the pile on everyone's turn; the green "playable" rim is
            // only shown on your turn, when you can act on it.
            bool playingFrom = !hiddenHand && state.Phase == Phase.Playing && !me.IsOut && zone is not null &&
                               zone == activeSource && zone != CardSource.FaceDown;
            bool canPlay = PlayRules.CanPlayOn(card, state.PileValue);
            view.SetState(revealed, !hiddenHand && _selected.Contains(card.Id),
                playable: playingFrom && myTurn && canPlay,
                blocked: playingFrom && !canPlay);
            view.MoveTo(target, seconds);
        }

        if (!focusOnly)
        {
            for (int i = 0; i < state.DrawPile.Count; i++)
                Place(state.DrawPile[i], _layout.DrawPile(i), revealed: false);
            for (int i = 0; i < state.BurnPile.Count; i++)
                Place(state.BurnPile[i], _layout.BurnPile(i), revealed: false);
        }

        // Play pile: when any of it is focused, the top few cards fan out.
        var pile = state.PlayPile;
        bool pileFocused = _focusedCard is { } focusId && pile.Any(c => c.Id == focusId);
        int fanCount = Math.Min(pile.Count, TableLayout.PileFanCount);
        for (int i = 0; i < pile.Count; i++)
        {
            int fanSlot = pileFocused && i >= pile.Count - fanCount ? i - (pile.Count - fanCount) : -1;
            Place(pile[i], _layout.PlayPile(i, pile[i].Id, fanSlot, fanCount), revealed: true);
        }

        foreach (var player in state.Players)
        {
            int seat = player.Seat;
            bool local = seat == LocalSeat;

            bool Focused(Card card) => card.Id == _focusedCard;

            // Opponents' face-down cards and hands are never focused.
            if (local || !focusOnly)
            {
                for (int i = 0; i < player.FaceDown.Count; i++)
                    Place(player.FaceDown[i], _layout.FaceDown(seat, i, local && Focused(player.FaceDown[i])), revealed: false, local ? CardSource.FaceDown : null);
            }

            for (int i = 0; i < player.FaceUp.Count; i++)
                Place(player.FaceUp[i], _layout.FaceUp(seat, i, Focused(player.FaceUp[i])), revealed: true, local ? CardSource.FaceUp : null);

            if (focusOnly && !local)
                continue;

            var hand = local ? player.Hand.OrderBy(SortKey).ToList() : player.Hand.ToList();
            int focusedIndex = local ? hand.FindIndex(c => c.Id == _focusedCard) : -1;
            for (int i = 0; i < hand.Count; i++)
            {
                var target = local
                    ? _layout.LocalHand(seat, i, hand.Count, _selected.Contains(hand[i].Id), _handLowered, focusedIndex)
                    : _layout.OpponentHand(seat, i, hand.Count);
                Place(hand[i], target, revealed: local && !_handLowered, local ? CardSource.Hand : null);
            }
        }
    }

    private static int SortKey(Card card) => card.Rank ?? 100 + (int)card.Power!.Value;

    private void UpdateHud()
    {
        if (_engine is null)
            return;

        var state = _engine.State;
        var me = state.Players[LocalSeat];

        bool matchOver = _matchDone && _match is { IsOver: true };
        string turn = state.Phase switch
        {
            Phase.ChoosingFaceUp => "Setup",
            Phase.Finished => matchOver ? "Match over" : "Round over",
            _ => state.CurrentSeat == LocalSeat ? "YOUR TURN" : $"Player {state.CurrentSeat} is thinking...",
        };
        string beat = state.PileValue == 0 ? "anything" : state.PileValue.ToString();
        string round = _match is null ? "" : $"Round {_match.Round} ({state.PlayersIn} in)    ";
        Hud.SetStatus($"{round}{turn}    Beat: {beat}    Draw pile: {state.DrawPile.Count}    Burned: {state.BurnPile.Count}    Direction: {(state.Direction > 0 ? "+1" : "-1")}");

        bool localDead = _dead.TryGetValue(LocalSeat, out int shotInRound);
        int? winner = matchOver ? _match!.Winner : null;
        bool handDown = _handLowered && me.Hand.Count > 0 && state.Phase != Phase.Finished;
        string hint = matchOver
            ? winner == LocalSeat
                ? "You're the last one standing - you win the match! Play again, or head back to the main menu."
                : localDead
                    ? $"Player {winner} wins the match. You were shot in round {shotInRound}. Play again, or head back to the main menu."
                    : $"Player {winner} wins the match. Play again, or head back to the main menu."
            : localDead
                ? "You were shot. Watching the chipmunks play it out... (Esc to quit)"
            : handDown ? "Your hand is face down. Press Space (or click your cards) to pick it up." : state.Phase switch
        {
            Phase.ChoosingFaceUp when !me.HasChosenFaceUp =>
                $"Choose {_engine.Rules.FaceUpCount} cards from your hand to place face-up, then Confirm.",
            Phase.Finished => state.Loser == LocalSeat
                ? "You were left holding the cards..."
                : "You got out this round!",
            Phase.Playing when _waitingForLocal && me.ActiveSource == CardSource.FaceDown =>
                "Click one of your face-down cards to flip it.",
            Phase.Playing when _waitingForLocal && _engine.Validate(new PickUpPile(LocalSeat)) is null &&
                               !Moves.Legal(_engine.ViewFor(LocalSeat)).Any(a => a is PlayCards) =>
                "Nothing you can play. Pick up the pile.",
            Phase.Playing when _waitingForLocal =>
                "Select cards of the same value (green = playable), then Play selected.",
            _ => "",
        };
        Hud.SetHint(hint);

        bool choosing = _waitingForLocal && state.Phase == Phase.ChoosingFaceUp;
        bool playing = _waitingForLocal && state.Phase == Phase.Playing && state.CurrentSeat == LocalSeat;
        Hud.SetButtons(
            play: playing && _selected.Count > 0 &&
                  _engine.Validate(new PlayCards(LocalSeat, _selected.ToArray())) is null,
            pickUp: playing && _engine.Validate(new PickUpPile(LocalSeat)) is null,
            showPlay: state.Phase == Phase.Playing && !me.IsOut,
            showGameOver: state.Phase == Phase.Finished && _matchDone,
            confirm: choosing && _selected.Count == _engine.Rules.FaceUpCount,
            showConfirm: state.Phase == Phase.ChoosingFaceUp && !me.HasChosenFaceUp);
    }

    /// <summary>Pops up what a power card (or four of a kind) just did, if anything.</summary>
    private void ShowPowerPopup(IReadOnlyList<GameEvent> events)
    {
        if (_engine is null)
            return;

        if (EventText.PowerEffect(events, LocalSeat, _engine.State.PileValue) is { } popup)
            Hud.ShowPowerPopup(popup.Title, popup.Detail);

        // Another player picked up: red notice. Same queue, so bots wait for it to be read too.
        if (EventText.PickUpNotice(events, LocalSeat) is { } pickUp)
            Hud.ShowPowerPopup(pickUp.Title, pickUp.Detail, PowerPopup.Red);
    }

    private void LogEvents(IEnumerable<GameEvent> events)
    {
        foreach (var e in events)
        {
            var line = EventText.Describe(e.RedactFor(LocalSeat), LocalSeat);
            if (line is not null)
                Hud.Log(line);
        }
    }

    private static int IndexOf(IReadOnlyList<Card> cards, int cardId)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].Id == cardId)
                return i;
        }

        return -1;
    }
}
