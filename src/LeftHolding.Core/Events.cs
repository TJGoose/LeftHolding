namespace LeftHolding.Core;

public enum BurnReason
{
    BurnCard,

    /// <summary>Enough cards of the same rank in a row (see RuleSet.SameRankBurnLength).</summary>
    SameRankRun,
}

/// <summary>
/// Something that happened. The engine emits events in order; the presentation layer animates
/// them and the network layer sends them. Call <see cref="RedactFor"/> before showing an event
/// to a particular seat so hidden information stays hidden.
/// </summary>
public abstract record GameEvent
{
    public virtual GameEvent RedactFor(int viewerSeat) => this;
}

/// <param name="PlayerCount">Seats at the table, including any eliminated in earlier rounds.</param>
/// <param name="Eliminated">Seats shot in earlier rounds of the match: dealt nothing, never take a turn.</param>
public sealed record GameStarted(int PlayerCount, int DeckSize, IReadOnlyList<int>? Eliminated = null) : GameEvent
{
    /// <summary>Players dealt in this round.</summary>
    public int PlayersIn => PlayerCount - (Eliminated?.Count ?? 0);
}

/// <summary>Initial deal. <see cref="Hand"/> is null when redacted for another seat.</summary>
public sealed record CardsDealt(int Seat, int HandCount, int FaceDownCount, IReadOnlyList<Card>? Hand) : GameEvent
{
    public override GameEvent RedactFor(int viewerSeat) => viewerSeat == Seat ? this : this with { Hand = null };
}

public sealed record FaceUpChosen(int Seat, IReadOnlyList<Card> Cards) : GameEvent;

public sealed record PlayStarted(int FirstSeat) : GameEvent;

public sealed record TurnStarted(int Seat) : GameEvent;

public sealed record CardsPlayed(int Seat, IReadOnlyList<Card> Cards, CardSource From) : GameEvent;

/// <summary>A face-down card was flipped. Followed by CardsPlayed or PilePickedUp.</summary>
public sealed record FaceDownRevealed(int Seat, int Index, Card Card) : GameEvent;

public sealed record PilePickedUp(int Seat, IReadOnlyList<Card> Cards) : GameEvent;

/// <param name="RunLength">For <see cref="BurnReason.SameRankRun"/>: how many in a row triggered it; otherwise 0.</param>
public sealed record PileBurned(int Seat, BurnReason Reason, int Count, int RunLength = 0) : GameEvent;

public sealed record DirectionReversed(int NewDirection) : GameEvent;

public sealed record ExtraTurn(int Seat) : GameEvent;

/// <summary>Cards drawn from the draw pile. <see cref="Cards"/> is null when redacted for another seat.</summary>
public sealed record CardsDrawn(int Seat, int Count, IReadOnlyList<Card>? Cards) : GameEvent
{
    public override GameEvent RedactFor(int viewerSeat) => viewerSeat == Seat ? this : this with { Cards = null };
}

public sealed record PlayerFinished(int Seat, int Place) : GameEvent;

/// <summary>
/// End of a round (one game). <paramref name="Stalled"/> is true when the turn limit ended it.
/// In a <see cref="Match"/> the loser is then eliminated (see <see cref="PlayerEliminated"/>).
/// </summary>
public sealed record GameOver(IReadOnlyList<int> FinishOrder, int Loser, bool Stalled) : GameEvent;

// ---- match (rounds until one player is left), see Match ----------------------------------------

/// <summary>A new round of a match is about to be dealt, to <paramref name="Alive"/> only.</summary>
public sealed record RoundStarted(int Round, IReadOnlyList<int> Alive) : GameEvent;

/// <summary>The loser of a round is shot and out of the match. <paramref name="PlayersLeft"/> are still in.</summary>
public sealed record PlayerEliminated(int Seat, int Round, int PlayersLeft) : GameEvent;

/// <summary>
/// One player left: the match is won. <paramref name="Eliminated"/> lists seats in the order they
/// were shot, so the final standings are the winner, then Eliminated from last to first.
/// </summary>
public sealed record MatchOver(int Winner, IReadOnlyList<int> Eliminated) : GameEvent;
