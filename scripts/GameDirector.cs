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
/// The bomb: passed to whoever just finished their turn (so the player whose turn it is never holds
/// it), beeping faster as the pile grows, and set off on the player left holding cards. It's
/// presentation only, derived from TurnStarted / PlayStarted / GameOver events.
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

    private readonly Dictionary<int, CardView> _cards = new();
    private readonly List<Node3D> _seatProps = new();
    private readonly Dictionary<int, Node3D> _opponents = new();
    private readonly HashSet<int> _selected = new();

    private GameEngine? _engine;
    private RuleSet _rules = RuleSet.Default;
    private IBot[] _bots = Array.Empty<IBot>();
    private TableLayout _layout = new(3);
    private int _generation;
    private bool _waitingForLocal;
    private Vector2? _pendingClick;

    /// <summary>True: hand lies face down on the table. False: held up in view.</summary>
    private bool _handLowered;

    private Bomb? _bomb;

    /// <summary>Seat whose turn it currently is, as last seen in a TurnStarted event.</summary>
    private int? _turnSeat;

    /// <summary>Loser to blow up, set by GameOver and consumed by the turn loop.</summary>
    private int? _pendingExplosion;

    /// <summary>Game-over buttons wait until the explosion has played.</summary>
    private bool _explosionDone;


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

    /// <param name="rules">Rules for this game, including the deck chosen on the setup screen. Reused by Play again.</param>
    public void NewGame(int players, int seed, RuleSet rules)
    {
        _rules = rules;
        _generation++;
        foreach (var card in _cards.Values)
            card.QueueFree();
        _cards.Clear();
        foreach (var prop in _seatProps)
            prop.QueueFree();
        _seatProps.Clear();
        _opponents.Clear();
        _selected.Clear();
        _waitingForLocal = false;
        _turnSeat = null;
        _pendingExplosion = null;
        _explosionDone = false;

        _layout = new TableLayout(players);
        Camera.SitAt(_layout.CameraPosition, _layout.CameraRestPitch, _layout.OverheadCamera);
        _engine = GameEngine.Start(players, seed, rules, out var events);
        _bots = Enumerable.Range(0, players).Select(i => (IBot)new SimpleBot(unchecked(seed + i))).ToArray();

        SpawnSeats(players);
        foreach (var card in _engine.State.AllCards())
        {
            var view = CardView.Create(card);
            AddChild(view);
            _cards[card.Id] = view;
        }

        _bomb?.QueueFree();
        _bomb = new Bomb();
        AddChild(_bomb);
        _bomb.MoveTo(_layout.BombSetupSpot, 0);
        _bomb.Arm(false);

        Hud.ClearLog();
        Hud.ClearPowerPopups();
        Hud.ClearError();
        Hud.Log($"Seed {seed}");
        LogEvents(events);
        Relayout(0);
        _ = RunLoop(_generation);
    }

    // ---- turn loop ---------------------------------------------------------------------------

    private async Task RunLoop(int generation)
    {
        while (generation == _generation && _engine is { } engine)
        {
            var state = engine.State;

            if (state.Phase == Phase.Finished)
            {
                if (_pendingExplosion is { } loser)
                {
                    _pendingExplosion = null;
                    _waitingForLocal = false;
                    UpdateHud();
                    await PlayExplosion(generation, loser);
                    if (generation != _generation)
                        return;
                }

                _explosionDone = true;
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
            Submit(_bots[seat].ChooseAction(engine.ViewFor(seat)));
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
        TrackBomb(events);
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
        if (_pendingClick is not { } position)
            return;
        _pendingClick = null;

        var from = Camera.ProjectRayOrigin(position);
        var to = from + Camera.ProjectRayNormal(position) * 20f;
        var query = PhysicsRayQueryParameters3D.Create(from, to);
        query.CollideWithAreas = true;
        query.CollideWithBodies = false;

        var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
        if (hit.Count > 0 && hit["collider"].AsGodotObject() is Area3D area && area.GetParent() is CardView view)
            OnCardClicked(view.CardId);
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
            var chair = Placeholder.Spawn(AssetManifest.Chair, seat == LocalSeat ? "your seat" : $"seat {seat}");
            AddChild(chair);
            chair.GlobalTransform = _layout.SeatProp(seat, _layout.ChairRadius);
            _seatProps.Add(chair);

            if (seat == LocalSeat)
                continue;

            var opponent = Placeholder.Spawn(AssetManifest.Opponent, $"seat {seat}");
            AddChild(opponent);
            opponent.GlobalTransform = _layout.SeatProp(seat, _layout.CharacterRadius);
            _seatProps.Add(opponent);
            _opponents[seat] = opponent;
        }
    }

    // ---- bomb ----------------------------------------------------------------------------------

    /// <summary>Moves the bomb when a turn ends, keeps its beeping in step with the pile, and notes the loser.</summary>
    private void TrackBomb(IReadOnlyList<GameEvent> events)
    {
        if (_engine is null || _bomb is null)
            return;

        foreach (var e in events)
        {
            switch (e)
            {
                case PlayStarted started:
                    // Starts with the player "before" the first player, as if they'd just had a turn.
                    GiveBomb(PreviousSeat(started.FirstSeat));
                    _bomb.Arm(true);
                    break;

                case TurnStarted turn:
                    // A new player's turn: the one who just finished takes the bomb.
                    // (An extra turn for the same player doesn't move it.)
                    if (_turnSeat is { } finished && finished != turn.Seat)
                        GiveBomb(finished);
                    _turnSeat = turn.Seat;
                    break;

                case GameOver over:
                    _pendingExplosion = over.Loser;
                    break;
            }
        }

        _bomb.SetPileSize(_engine.State.PlayPile.Count);
    }

    private void GiveBomb(int seat) =>
        _bomb?.MoveTo(_layout.BombSpot(seat), 0.45 * GameSettings.SpeedFactor);

    private int PreviousSeat(int seat)
    {
        int players = _layout.Players;
        int direction = _engine?.State.Direction ?? 1;
        return ((seat - direction) % players + players) % players;
    }

    /// <summary>Bomb to the loser, frantic beeping, then the blast: flash, shake, and a reaction.</summary>
    private async Task PlayExplosion(int generation, int loser)
    {
        if (_bomb is null)
            return;

        GiveBomb(loser);
        await Wait(0.6);
        if (generation != _generation)
            return;

        _bomb.GoFrantic();
        await Wait(1.3);
        if (generation != _generation)
            return;

        _bomb.Explode();
        Hud.FlashWhite();
        Camera.Shake(0.05f, 0.6);

        if (loser == LocalSeat)
            Hud.BlackOut();
        else if (_opponents.TryGetValue(loser, out var opponent))
            TipOver(opponent);

        await Wait(loser == LocalSeat ? 2.0 : 1.2);
    }

    /// <summary>Placeholder reaction: the opponent falls backwards off their seat (CHAR-OPPONENT "lose" anim later).</summary>
    private void TipOver(Node3D opponent)
    {
        // Front faces +Z (the table); rotating about local X by a negative angle tips the top away from it.
        var fallen = opponent.Transform * new Transform3D(new Basis(Vector3.Right, Mathf.DegToRad(-80f)), Vector3.Zero);
        var tween = opponent.CreateTween();
        tween.TweenProperty(opponent, "transform", fallen, 0.5)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
    }

    /// <summary>Moves every card to where the current state says it should be.</summary>
    private void Relayout(double seconds)
    {
        if (_engine is null)
            return;

        var state = _engine.State;
        var me = state.Players[LocalSeat];
        bool myTurn = _waitingForLocal && state.Phase == Phase.Playing && state.CurrentSeat == LocalSeat;
        var activeSource = me.ActiveSource;

        void Place(Card card, Transform3D target, bool revealed, CardSource? zone = null)
        {
            var view = _cards[card.Id];
            // A lowered hand shows only plain card backs: no selection or playable tint.
            bool hiddenHand = zone == CardSource.Hand && _handLowered;
            bool playable = !hiddenHand && myTurn && zone is not null && zone == activeSource &&
                            zone != CardSource.FaceDown && PlayRules.CanPlayOn(card, state.PileValue);
            view.SetState(revealed, !hiddenHand && _selected.Contains(card.Id), playable);
            view.MoveTo(target, seconds);
        }

        for (int i = 0; i < state.DrawPile.Count; i++)
            Place(state.DrawPile[i], _layout.DrawPile(i), revealed: false);
        for (int i = 0; i < state.PlayPile.Count; i++)
            Place(state.PlayPile[i], _layout.PlayPile(i, state.PlayPile[i].Id), revealed: true);
        for (int i = 0; i < state.BurnPile.Count; i++)
            Place(state.BurnPile[i], _layout.BurnPile(i), revealed: false);

        foreach (var player in state.Players)
        {
            int seat = player.Seat;
            bool local = seat == LocalSeat;

            for (int i = 0; i < player.FaceDown.Count; i++)
                Place(player.FaceDown[i], _layout.FaceDown(seat, i), revealed: false, local ? CardSource.FaceDown : null);
            for (int i = 0; i < player.FaceUp.Count; i++)
                Place(player.FaceUp[i], _layout.FaceUp(seat, i), revealed: true, local ? CardSource.FaceUp : null);

            var hand = local ? player.Hand.OrderBy(SortKey).ToList() : player.Hand.ToList();
            for (int i = 0; i < hand.Count; i++)
            {
                var target = local
                    ? _layout.LocalHand(seat, i, hand.Count, _selected.Contains(hand[i].Id), _handLowered)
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

        string turn = state.Phase switch
        {
            Phase.ChoosingFaceUp => "Setup",
            Phase.Finished => "Game over",
            _ => state.CurrentSeat == LocalSeat ? "YOUR TURN" : $"Seat {state.CurrentSeat} is thinking...",
        };
        string beat = state.PileValue == 0 ? "anything" : state.PileValue.ToString();
        Hud.SetStatus($"{turn}    Beat: {beat}    Draw pile: {state.DrawPile.Count}    Burned: {state.BurnPile.Count}    Direction: {(state.Direction > 0 ? "+1" : "-1")}");

        bool handDown = _handLowered && me.Hand.Count > 0 && state.Phase != Phase.Finished;
        string hint = handDown ? "Your hand is face down. Press Space (or click your cards) to pick it up." : state.Phase switch
        {
            Phase.ChoosingFaceUp when !me.HasChosenFaceUp =>
                $"Choose {_engine.Rules.FaceUpCount} cards from your hand to place face-up, then Confirm.",
            Phase.Finished => state.Loser == LocalSeat
                ? "You were left holding the cards. Play again, or head back to the main menu."
                : "You got out! Play again, or head back to the main menu.",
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
            showGameOver: state.Phase == Phase.Finished && _explosionDone,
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
