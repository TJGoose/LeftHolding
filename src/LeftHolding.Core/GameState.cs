namespace LeftHolding.Core;

public enum Phase
{
    /// <summary>Everyone picks which 3 of their 6 dealt cards go face-up.</summary>
    ChoosingFaceUp,
    Playing,
    Finished,
}

public sealed class PlayerState
{
    internal PlayerState(int seat) => Seat = seat;

    public int Seat { get; }

    internal List<Card> HandList { get; } = new();
    internal List<Card> FaceUpList { get; } = new();
    internal List<Card> FaceDownList { get; } = new();

    public IReadOnlyList<Card> Hand => HandList;
    public IReadOnlyList<Card> FaceUp => FaceUpList;
    public IReadOnlyList<Card> FaceDown => FaceDownList;

    public bool HasChosenFaceUp { get; internal set; }

    /// <summary>Not playing (any more) this round: got rid of all their cards, or eliminated.</summary>
    public bool IsOut { get; internal set; }

    /// <summary>
    /// Shot in an earlier round of the match: dealt nothing this round and never takes a turn.
    /// Always also <see cref="IsOut"/>, but never in the finish order.
    /// </summary>
    public bool IsEliminated { get; internal set; }

    public int CardsLeft => HandList.Count + FaceUpList.Count + FaceDownList.Count;

    /// <summary>Hand first, then face-up, then face-down. Null when the player has no cards.</summary>
    public CardSource? ActiveSource =>
        HandList.Count > 0 ? CardSource.Hand
        : FaceUpList.Count > 0 ? CardSource.FaceUp
        : FaceDownList.Count > 0 ? CardSource.FaceDown
        : (CardSource?)null;

    internal List<Card> ListFor(CardSource source) => source switch
    {
        CardSource.Hand => HandList,
        CardSource.FaceUp => FaceUpList,
        CardSource.FaceDown => FaceDownList,
        _ => throw new ArgumentOutOfRangeException(nameof(source)),
    };
}

/// <summary>
/// Full authoritative game state. Only <see cref="GameEngine"/> mutates it.
/// Never hand this to bots, UI decisions or remote players: use <see cref="GameEngine.ViewFor"/>.
/// </summary>
public sealed class GameState
{
    /// <param name="eliminated">Seats shot in earlier rounds of a match (see <see cref="Match"/>).</param>
    internal GameState(RuleSet rules, int playerCount, int seed, IReadOnlyCollection<int>? eliminated = null)
    {
        Rules = rules;
        Seed = seed;
        for (int seat = 0; seat < playerCount; seat++)
        {
            bool gone = eliminated?.Contains(seat) == true;
            PlayersList.Add(new PlayerState(seat)
            {
                IsEliminated = gone,
                IsOut = gone,
                HasChosenFaceUp = gone,
            });
        }

        // The deck suits the players actually dealt in.
        Deck = rules.DeckFor(PlayersList.Count(p => !p.IsEliminated));
        SameRankBurnLength = rules.EffectiveSameRankBurnLength(Deck);
    }

    public RuleSet Rules { get; }
    public int Seed { get; }

    /// <summary>The deck this game was dealt from.</summary>
    public DeckSpec Deck { get; }

    /// <summary>Cards of the same rank in a row that burn the pile in this game; 0 = off.</summary>
    public int SameRankBurnLength { get; }

    internal List<PlayerState> PlayersList { get; } = new();
    internal List<Card> DrawPileList { get; } = new();
    internal List<Card> PlayPileList { get; } = new();
    internal List<Card> BurnPileList { get; } = new();
    internal List<int> FinishOrderList { get; } = new();

    public IReadOnlyList<PlayerState> Players => PlayersList;

    /// <summary>Seats dealt in this round (not eliminated in an earlier round of the match).</summary>
    public int PlayersIn => PlayersList.Count(p => !p.IsEliminated);

    /// <summary>Top of the draw pile is the last element.</summary>
    public IReadOnlyList<Card> DrawPile => DrawPileList;

    /// <summary>Top of the play pile is the last element.</summary>
    public IReadOnlyList<Card> PlayPile => PlayPileList;

    public IReadOnlyList<Card> BurnPile => BurnPileList;

    /// <summary>Seats in the order they got rid of all their cards (winners first).</summary>
    public IReadOnlyList<int> FinishOrder => FinishOrderList;

    public Phase Phase { get; internal set; } = Phase.ChoosingFaceUp;
    public int CurrentSeat { get; internal set; }

    /// <summary>+1 or -1.</summary>
    public int Direction { get; internal set; } = 1;

    /// <summary>The seat left holding cards. Set when the game is finished.</summary>
    public int? Loser { get; internal set; }

    public int TurnCount { get; internal set; }

    public int ActiveCount => PlayersList.Count(p => !p.IsOut);

    public int PileValue => PlayRules.PileValue(PlayPileList);

    /// <summary>Every card in the game, wherever it is. Constant for a whole game.</summary>
    public int TotalCards =>
        DrawPileList.Count + PlayPileList.Count + BurnPileList.Count + PlayersList.Sum(p => p.CardsLeft);

    /// <summary>All cards, wherever they currently are.</summary>
    public IEnumerable<Card> AllCards()
    {
        foreach (var c in DrawPileList) yield return c;
        foreach (var c in PlayPileList) yield return c;
        foreach (var c in BurnPileList) yield return c;
        foreach (var p in PlayersList)
        {
            foreach (var c in p.HandList) yield return c;
            foreach (var c in p.FaceUpList) yield return c;
            foreach (var c in p.FaceDownList) yield return c;
        }
    }
}
