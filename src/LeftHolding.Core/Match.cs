namespace LeftHolding.Core;

/// <summary>
/// A match: rounds of the game at the same table until one player is left. Each round's loser (left
/// holding the cards) is eliminated; the next round is reshuffled and dealt to the survivors only.
/// Seat numbers never change, so eliminated seats stay at the table (they just sit the rounds out).
///
/// Deck per round: round 1 uses the match's rules as given (including a deck raised on the setup
/// screen); later rounds use the standard deck for the players left (<see cref="RuleSet.DefaultDeck"/>).
/// Who starts each round follows the usual rule (random among the players dealt in).
///
/// Like <see cref="GameEngine"/>, a match changes only through its methods, and each returns the
/// events describing what happened. Use <see cref="Engine"/> for the current round.
/// </summary>
public sealed class Match
{
    private readonly List<int> _eliminated = new();

    public Match(int players, int seed, RuleSet? rules = null)
    {
        if (players < RuleSet.MinPlayers || players > RuleSet.MaxPlayers)
            throw new ArgumentOutOfRangeException(nameof(players), players, "2-6 players supported.");
        Players = players;
        Seed = seed;
        Rules = rules ?? RuleSet.Default;
    }

    /// <summary>Seats at the table, for the whole match.</summary>
    public int Players { get; }

    public int Seed { get; }

    /// <summary>The rules chosen for the match (round 1 is played with exactly these).</summary>
    public RuleSet Rules { get; }

    /// <summary>The round being played, from 1. 0 before the first round is dealt.</summary>
    public int Round { get; private set; }

    /// <summary>The current round's engine (null before the first round).</summary>
    public GameEngine? Engine { get; private set; }

    /// <summary>Seats shot so far, in order.</summary>
    public IReadOnlyList<int> Eliminated => _eliminated;

    public bool IsEliminated(int seat) => _eliminated.Contains(seat);

    /// <summary>Seats still in the match, lowest first.</summary>
    public IReadOnlyList<int> Alive => Enumerable.Range(0, Players).Where(s => !_eliminated.Contains(s)).ToArray();

    public bool IsOver => Players - _eliminated.Count <= 1;

    /// <summary>The last player standing, once the match is over.</summary>
    public int? Winner => IsOver ? Alive.Single() : null;

    /// <summary>True when the current round has been played out but <see cref="EndRound"/> hasn't been called.</summary>
    public bool RoundFinished => Engine?.State.Phase == Phase.Finished && !_roundEnded;

    private bool _roundEnded = true;

    /// <summary>Rules for a round: as chosen for round 1, then the standard deck for the players left.</summary>
    public RuleSet RulesForRound(int round) =>
        round <= 1 ? Rules : Rules with { DeckFor = RuleSet.DefaultDeck };

    /// <summary>Seed for a round: round 1 uses the match seed, so a one-round match plays like a plain game.</summary>
    public int SeedForRound(int round) => unchecked(Seed + (round - 1) * 7919);

    /// <summary>Reshuffles and deals the next round to the players still in.</summary>
    public GameEngine StartNextRound(out IReadOnlyList<GameEvent> events)
    {
        if (IsOver)
            throw new InvalidOperationException("The match is over.");
        if (!_roundEnded)
            throw new InvalidOperationException("Finish the current round first (EndRound).");

        Round++;
        _roundEnded = false;
        var engine = GameEngine.Start(Players, SeedForRound(Round), RulesForRound(Round), _eliminated, out var dealt);
        Engine = engine;

        var ev = new List<GameEvent> { new RoundStarted(Round, Alive) };
        ev.AddRange(dealt);
        events = ev;
        return engine;
    }

    /// <summary>
    /// After a round's <see cref="GameOver"/>: eliminates the loser. Returns <see cref="PlayerEliminated"/>,
    /// then <see cref="MatchOver"/> if only one player is left.
    /// </summary>
    public IReadOnlyList<GameEvent> EndRound()
    {
        if (Engine is null || Engine.State.Phase != Phase.Finished || _roundEnded)
            throw new InvalidOperationException("No finished round to end.");

        int loser = Engine.State.Loser!.Value;
        _eliminated.Add(loser);
        _roundEnded = true;

        var ev = new List<GameEvent> { new PlayerEliminated(loser, Round, Players - _eliminated.Count) };
        if (IsOver)
            ev.Add(new MatchOver(Winner!.Value, _eliminated.ToArray()));
        return ev;
    }

    /// <summary>Final places once the match is over: the winner first, then the last shot ... the first shot.</summary>
    public IReadOnlyList<int> Standings =>
        IsOver ? new[] { Winner!.Value }.Concat(Enumerable.Reverse(_eliminated)).ToArray() : Array.Empty<int>();
}
