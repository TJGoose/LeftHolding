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

    /// <summary>
    /// How many cards of the same rank in a row on top of the pile burn it.
    /// Null (default) = the deck's copies per rank (4 for 52 cards, 5 for 66, 6 for 76/80).
    /// 0 = off. See <see cref="SameRankBurnOptions"/> for the allowed values.
    /// </summary>
    public int? SameRankBurnLength { get; init; }

    /// <summary>Lowest run length offered (shorter runs burn too often).</summary>
    public const int MinSameRankBurnLength = 4;

    /// <summary>
    /// The run length actually used with a given deck. A chosen length longer than the deck allows
    /// (e.g. 6 chosen for an 80-card match, then a later round uses the 52-card deck) becomes
    /// "all the copies".
    /// </summary>
    public int EffectiveSameRankBurnLength(DeckSpec deck) => SameRankBurnLength switch
    {
        null => deck.CopiesPerRank,
        0 => 0,
        { } length => Math.Min(length, deck.CopiesPerRank),
    };

    /// <summary>
    /// Allowed values for <see cref="SameRankBurnLength"/> with a deck: 0 (off), then 4 up to the
    /// copies per rank (a longer run can't happen). The last entry is the recommended value.
    /// </summary>
    public static IReadOnlyList<int> SameRankBurnOptions(DeckSpec deck) =>
        new[] { 0 }
            .Concat(Enumerable.Range(MinSameRankBurnLength, Math.Max(0, deck.CopiesPerRank - MinSameRankBurnLength + 1)))
            .ToArray();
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

    /// <summary>
    /// Decks a game with <paramref name="players"/> may use: the recommended deck for that count,
    /// then each larger recommended deck up to the one for <see cref="MaxPlayers"/>. Never smaller
    /// than recommended. Ordered smallest first; the first entry is the recommended deck.
    /// </summary>
    public static IReadOnlyList<DeckSpec> DeckOptions(int players)
    {
        var recommended = DefaultDeck(players);
        return Enumerable.Range(MinPlayers, MaxPlayers - MinPlayers + 1)
            .Select(DefaultDeck)
            .Where(deck => deck.Size >= recommended.Size)
            .DistinctBy(deck => deck.Size)
            .OrderBy(deck => deck.Size)
            .ToArray();
    }

    /// <summary>The default rules with a specific deck, whatever the player count.</summary>
    public RuleSet WithDeck(DeckSpec deck) => this with { DeckFor = _ => deck };

    public static DeckSpec DefaultDeck(int players) => players switch
    {
        2 or 3 => new DeckSpec(Ranks: 10, CopiesPerRank: 4, EachPower: 3), // 52
        4 => new DeckSpec(10, 5, 4), // 66
        5 => new DeckSpec(10, 6, 4), // 76
        6 => new DeckSpec(10, 6, 5), // 80
        _ => throw new ArgumentOutOfRangeException(nameof(players), players, "2-6 players supported."),
    };
}
