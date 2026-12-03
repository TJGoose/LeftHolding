namespace LeftHolding.Core;

/// <summary>How Reverse behaves when only two players remain.</summary>
public enum TwoPlayerReverse
{
    /// <summary>The player who played Reverse goes again.</summary>
    PlayAgain,

    /// <summary>Reverse has no effect.</summary>
    NoEffect,
}

/// <summary>Deck composition: number ranks 1..Ranks, copies of each, and copies of each power card.</summary>
public sealed record DeckSpec(int Ranks, int CopiesPerRank, int EachPower)
{
    public int Size => Ranks * CopiesPerRank + EachPower * Enum.GetValues<PowerKind>().Length;
}

/// <summary>
/// All tunable rules. Defaults follow docs/deck-proposal (v0.2).
/// Create variants with <c>RuleSet.Default with { ... }</c>.
/// </summary>
public sealed record RuleSet
{
    public const int MinPlayers = 2;
    public const int MaxPlayers = 6;

    public static RuleSet Default { get; } = new();

    public int HandSize { get; init; } = 3;
    public int FaceUpCount { get; init; } = 3;
    public int FaceDownCount { get; init; } = 3;

    public bool FourOfAKindBurns { get; init; } = true;
    public bool BurnGivesAnotherTurn { get; init; } = true;
    public TwoPlayerReverse TwoPlayerReverseRule { get; init; } = TwoPlayerReverse.PlayAgain;

    /// <summary>If false, you may only pick up the pile when you have no legal play.</summary>
    public bool AllowVoluntaryPickup { get; init; } = false;

    /// <summary>
    /// Safety net against endless pick-up loops. When exceeded, the game ends and remaining
    /// players are ranked by fewest cards left.
    /// </summary>
    public int MaxTurns { get; init; } = 2000;

    /// <summary>Deck to use for a given player count.</summary>
    public Func<int, DeckSpec> DeckFor { get; init; } = DefaultDeck;

    public static DeckSpec DefaultDeck(int players) => players switch
    {
        2 or 3 => new DeckSpec(Ranks: 10, CopiesPerRank: 4, EachPower: 3), // 52
        4 => new DeckSpec(10, 5, 4), // 66
        5 => new DeckSpec(10, 6, 4), // 76
        6 => new DeckSpec(10, 6, 5), // 80
        _ => throw new ArgumentOutOfRangeException(nameof(players), players, "2-6 players supported."),
    };
}
