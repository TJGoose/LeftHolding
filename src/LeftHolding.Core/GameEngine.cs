namespace LeftHolding.Core;

/// <summary>
/// The authoritative rules engine. All changes go through <see cref="Apply"/>:
/// validate the action, mutate the state, return the events that describe what happened.
/// Pure C#: no Godot, no I/O, no timing. Deterministic for a given seed and action sequence.
/// </summary>
public sealed class GameEngine
{
    private readonly Random _rng;

    internal GameEngine(GameState state, Random rng)
    {
        State = state;
        _rng = rng;
    }

    public GameState State { get; }

    public RuleSet Rules => State.Rules;

    /// <summary>Shuffles, deals and returns an engine in the <see cref="Phase.ChoosingFaceUp"/> phase.</summary>
    public static GameEngine Start(int playerCount, int seed, RuleSet? rules, out IReadOnlyList<GameEvent> events) =>
        Start(playerCount, seed, rules, eliminated: null, out events);

    /// <summary>
    /// Starts a game at a table of <paramref name="playerCount"/> seats where the
    /// <paramref name="eliminated"/> seats (shot in earlier rounds of a <see cref="Match"/>) sit out:
    /// they're dealt nothing and never take a turn, and the deck is the one for the players left.
    /// Seat numbers stay the same as at the start of the match.
    /// </summary>
    public static GameEngine Start(int playerCount, int seed, RuleSet? rules, IReadOnlyCollection<int>? eliminated,
        out IReadOnlyList<GameEvent> events)
    {
        rules ??= RuleSet.Default;
        if (playerCount < RuleSet.MinPlayers || playerCount > RuleSet.MaxPlayers)
            throw new ArgumentOutOfRangeException(nameof(playerCount), playerCount, "2-6 players supported.");

        var gone = (eliminated ?? Array.Empty<int>()).Distinct().OrderBy(s => s).ToArray();
        if (gone.Any(s => s < 0 || s >= playerCount))
            throw new ArgumentOutOfRangeException(nameof(eliminated), "Eliminated seats must be at the table.");
        int dealtIn = playerCount - gone.Length;
        if (dealtIn < RuleSet.MinPlayers)
            throw new ArgumentException("At least two players must be left to play a round.", nameof(eliminated));

        var spec = rules.DeckFor(dealtIn);
        int perPlayer = rules.FaceDownCount + rules.FaceUpCount + rules.HandSize;
        if (spec.Size < perPlayer * dealtIn)
            throw new InvalidOperationException($"A {spec.Size}-card deck is too small for {dealtIn} players.");

        var rng = new Random(seed);
        var state = new GameState(rules, playerCount, seed, gone);
        var deck = Deck.Build(spec);
        Deck.Shuffle(deck, rng);

        var ev = new List<GameEvent> { new GameStarted(playerCount, spec.Size, gone.Length > 0 ? gone : null) };
        foreach (var player in state.PlayersList.Where(p => !p.IsEliminated))
        {
            for (int i = 0; i < rules.FaceDownCount; i++)
                player.FaceDownList.Add(Pop(deck));
            for (int i = 0; i < rules.FaceUpCount + rules.HandSize; i++)
                player.HandList.Add(Pop(deck));
            ev.Add(new CardsDealt(player.Seat, player.HandList.Count, player.FaceDownList.Count, player.HandList.ToArray()));
        }

        state.DrawPileList.AddRange(deck);
        state.Phase = Phase.ChoosingFaceUp;
        events = ev;
        return new GameEngine(state, rng);
    }

    /// <summary>Returns null if the action is legal, otherwise a player-facing reason.</summary>
    public string? Validate(GameAction action)
    {
        if (State.Phase == Phase.Finished)
            return "The game is over.";
        if (action.Seat < 0 || action.Seat >= State.PlayersList.Count)
            return "No such seat.";

        var player = State.PlayersList[action.Seat];
        if (player.IsEliminated)
            return "You're out of this match.";

        if (action is ChooseFaceUp choose)
        {
            if (State.Phase != Phase.ChoosingFaceUp)
                return "Face-up cards have already been chosen.";
            if (player.HasChosenFaceUp)
                return "You have already chosen your face-up cards.";
            if (choose.CardIds.Count != Rules.FaceUpCount)
                return $"Choose exactly {Rules.FaceUpCount} cards.";
            if (choose.CardIds.Distinct().Count() != choose.CardIds.Count)
                return "The same card was chosen twice.";
            if (!choose.CardIds.All(id => player.HandList.Any(c => c.Id == id)))
                return "Those cards aren't in your hand.";
            return null;
        }

        if (State.Phase != Phase.Playing)
            return "Waiting for everyone to choose their face-up cards.";
        if (action.Seat != State.CurrentSeat)
            return "It isn't your turn.";

        var source = player.ActiveSource;
        switch (action)
        {
            case PlayCards play:
            {
                if (source is not (CardSource.Hand or CardSource.FaceUp))
                    return "Flip one of your face-down cards.";
                if (play.CardIds.Count == 0)
                    return "Choose at least one card.";
                if (play.CardIds.Distinct().Count() != play.CardIds.Count)
                    return "The same card was chosen twice.";

                var from = player.ListFor(source.Value);
                var cards = new List<Card>();
                foreach (var id in play.CardIds)
                {
                    var card = from.Find(c => c.Id == id);
                    if (card is null)
                        return source == CardSource.Hand
                            ? "Play from your hand first."
                            : "Those cards aren't in your face-up row.";
                    cards.Add(card);
                }

                if (cards.Any(c => !c.SameFaceAs(cards[0])))
                    return "Cards played together must match.";
                if (!PlayRules.CanPlayOn(cards[0], State.PileValue))
                    return $"You need a {State.PileValue} or higher, or a power card.";
                return null;
            }

            case PlayFaceDown flip:
                if (source != CardSource.FaceDown)
                    return "You can only flip face-down cards once your hand and face-up cards are gone.";
                if (flip.Index < 0 || flip.Index >= player.FaceDownList.Count)
                    return "No such face-down card.";
                return null;

            case PickUpPile:
                if (source is not (CardSource.Hand or CardSource.FaceUp))
                    return "Flip one of your face-down cards.";
                if (State.PlayPileList.Count == 0)
                    return "The pile is empty.";
                if (!Rules.AllowVoluntaryPickup &&
                    player.ListFor(source.Value).Any(c => PlayRules.CanPlayOn(c, State.PileValue)))
                    return "You have a card you can play.";
                return null;

            default:
                return "Unknown action.";
        }
    }

    /// <summary>Applies a legal action. Throws <see cref="InvalidOperationException"/> if it isn't legal.</summary>
    public IReadOnlyList<GameEvent> Apply(GameAction action)
    {
        var error = Validate(action);
        if (error is not null)
            throw new InvalidOperationException(error);

        var ev = new List<GameEvent>();
        var player = State.PlayersList[action.Seat];

        switch (action)
        {
            case ChooseFaceUp choose:
            {
                var chosen = TakeCards(player.HandList, choose.CardIds);
                player.FaceUpList.AddRange(chosen);
                player.HasChosenFaceUp = true;
                ev.Add(new FaceUpChosen(player.Seat, chosen));
                if (State.PlayersList.All(p => p.HasChosenFaceUp))
                    StartPlay(ev);
                break;
            }

            case PlayCards play:
            {
                var source = player.ActiveSource!.Value;
                var played = TakeCards(player.ListFor(source), play.CardIds);
                State.PlayPileList.AddRange(played);
                ev.Add(new CardsPlayed(player.Seat, played, source));
                Resolve(player, played, ev);
                break;
            }

            case PlayFaceDown flip:
            {
                var card = player.FaceDownList[flip.Index];
                player.FaceDownList.RemoveAt(flip.Index);
                ev.Add(new FaceDownRevealed(player.Seat, flip.Index, card));

                if (PlayRules.CanPlayOn(card, State.PileValue))
                {
                    var played = new[] { card };
                    State.PlayPileList.Add(card);
                    ev.Add(new CardsPlayed(player.Seat, played, CardSource.FaceDown));
                    Resolve(player, played, ev);
                }
                else
                {
                    var taken = new List<Card>(State.PlayPileList) { card };
                    State.PlayPileList.Clear();
                    player.HandList.AddRange(taken);
                    ev.Add(new PilePickedUp(player.Seat, taken));
                    AdvanceTurn(ev);
                }

                break;
            }

            case PickUpPile:
            {
                var taken = State.PlayPileList.ToArray();
                State.PlayPileList.Clear();
                player.HandList.AddRange(taken);
                ev.Add(new PilePickedUp(player.Seat, taken));
                AdvanceTurn(ev);
                break;
            }
        }

        return ev;
    }

    /// <summary>What one seat is allowed to know. Give this, never <see cref="State"/>, to bots and UI.</summary>
    public PlayerView ViewFor(int seat)
    {
        var me = State.PlayersList[seat];
        var seats = State.PlayersList
            .Select(p => new SeatView(p.Seat, p.HandList.Count, p.FaceUpList.ToArray(), p.FaceDownList.Count, p.IsOut,
                p.HasChosenFaceUp, p.IsEliminated))
            .ToArray();

        return new PlayerView(
            Seat: seat,
            Phase: State.Phase,
            CurrentSeat: State.CurrentSeat,
            Direction: State.Direction,
            Hand: me.HandList.ToArray(),
            FaceUp: me.FaceUpList.ToArray(),
            FaceDownCount: me.FaceDownList.Count,
            HasChosenFaceUp: me.HasChosenFaceUp,
            Seats: seats,
            PlayPile: State.PlayPileList.ToArray(),
            PileValue: State.PileValue,
            DrawPileCount: State.DrawPileList.Count,
            BurnPileCount: State.BurnPileList.Count,
            ActiveCount: State.ActiveCount,
            FinishOrder: State.FinishOrderList.ToArray(),
            Rules: Rules);
    }

    // ---- internals -------------------------------------------------------------------------

    /// <summary>Effects after cards land on the pile: burns, reverse, refill, finishing, next turn.</summary>
    private void Resolve(PlayerState player, IReadOnlyList<Card> played, List<GameEvent> ev)
    {
        bool extraTurn = false;
        var face = played[0];

        if (face.Power == PowerKind.Burn)
        {
            BurnPile(player.Seat, BurnReason.BurnCard, ev);
            extraTurn = Rules.BurnGivesAnotherTurn;
        }
        else if (State.SameRankBurnLength > 0 && PlayRules.IsSameRankRun(State.PlayPileList, State.SameRankBurnLength))
        {
            BurnPile(player.Seat, BurnReason.SameRankRun, ev, State.SameRankBurnLength);
            extraTurn = Rules.BurnGivesAnotherTurn;
        }
        else if (face.Power == PowerKind.Reverse)
        {
            if (State.ActiveCount == 2)
            {
                extraTurn = Rules.TwoPlayerReverseRule == TwoPlayerReverse.PlayAgain;
            }
            else if (played.Count % 2 == 1)
            {
                State.Direction = -State.Direction;
                ev.Add(new DirectionReversed(State.Direction));
            }
        }

        Refill(player, ev);

        if (player.CardsLeft == 0)
        {
            FinishPlayer(player, ev);
            if (State.Phase == Phase.Finished)
                return;
            extraTurn = false;
        }

        if (extraTurn)
        {
            ev.Add(new ExtraTurn(player.Seat));
            BeginTurn(player.Seat, ev);
        }
        else
        {
            AdvanceTurn(ev);
        }
    }

    private void BurnPile(int seat, BurnReason reason, List<GameEvent> ev, int runLength = 0)
    {
        int count = State.PlayPileList.Count;
        State.BurnPileList.AddRange(State.PlayPileList);
        State.PlayPileList.Clear();
        ev.Add(new PileBurned(seat, reason, count, runLength));
    }

    private void Refill(PlayerState player, List<GameEvent> ev)
    {
        var drawn = new List<Card>();
        while (player.HandList.Count + drawn.Count < Rules.HandSize && State.DrawPileList.Count > 0)
            drawn.Add(Pop(State.DrawPileList));

        if (drawn.Count == 0)
            return;

        player.HandList.AddRange(drawn);
        ev.Add(new CardsDrawn(player.Seat, drawn.Count, drawn));
    }

    private void FinishPlayer(PlayerState player, List<GameEvent> ev)
    {
        player.IsOut = true;
        State.FinishOrderList.Add(player.Seat);
        ev.Add(new PlayerFinished(player.Seat, State.FinishOrderList.Count));

        if (State.ActiveCount == 1)
            EndGame(State.PlayersList.First(p => !p.IsOut).Seat, stalled: false, ev);
    }

    private void EndGame(int loser, bool stalled, List<GameEvent> ev)
    {
        State.Loser = loser;
        State.Phase = Phase.Finished;
        ev.Add(new GameOver(State.FinishOrderList.ToArray(), loser, stalled));
    }

    private void StartPlay(List<GameEvent> ev)
    {
        State.Phase = Phase.Playing;
        // Random first player among those dealt in (with nobody eliminated this is the same draw as
        // picking from every seat, so existing seeds play out unchanged).
        var dealtIn = State.PlayersList.Where(p => !p.IsEliminated).ToList();
        int first = dealtIn[_rng.Next(dealtIn.Count)].Seat;
        ev.Add(new PlayStarted(first));
        BeginTurn(first, ev);
    }

    private void AdvanceTurn(List<GameEvent> ev) =>
        BeginTurn(NextActiveSeat(State.CurrentSeat, State.Direction), ev);

    private void BeginTurn(int seat, List<GameEvent> ev)
    {
        State.TurnCount++;
        if (State.TurnCount > Rules.MaxTurns)
        {
            EndStalled(ev);
            return;
        }

        State.CurrentSeat = seat;
        ev.Add(new TurnStarted(seat));
    }

    /// <summary>Turn limit hit: rank remaining players by fewest cards; the most cards loses.</summary>
    private void EndStalled(List<GameEvent> ev)
    {
        var remaining = State.PlayersList
            .Where(p => !p.IsOut)
            .OrderBy(p => p.CardsLeft)
            .ThenBy(p => p.Seat)
            .ToList();

        for (int i = 0; i < remaining.Count - 1; i++)
        {
            remaining[i].IsOut = true;
            State.FinishOrderList.Add(remaining[i].Seat);
            ev.Add(new PlayerFinished(remaining[i].Seat, State.FinishOrderList.Count));
        }

        EndGame(remaining[^1].Seat, stalled: true, ev);
    }

    private int NextActiveSeat(int from, int direction)
    {
        int n = State.PlayersList.Count;
        int seat = from;
        for (int i = 0; i < n; i++)
        {
            seat = ((seat + direction) % n + n) % n;
            if (!State.PlayersList[seat].IsOut)
                return seat;
        }

        throw new InvalidOperationException("No active players left.");
    }

    private static List<Card> TakeCards(List<Card> from, IReadOnlyList<int> ids)
    {
        var taken = new List<Card>(ids.Count);
        foreach (var id in ids)
        {
            int index = from.FindIndex(c => c.Id == id);
            taken.Add(from[index]);
            from.RemoveAt(index);
        }

        return taken;
    }

    private static Card Pop(List<Card> list)
    {
        var card = list[^1];
        list.RemoveAt(list.Count - 1);
        return card;
    }
}
