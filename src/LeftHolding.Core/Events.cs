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

public sealed record GameStarted(int PlayerCount, int DeckSize) : GameEvent;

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

/// <summary><paramref name="Stalled"/> is true when the turn limit ended the game.</summary>
public sealed record GameOver(IReadOnlyList<int> FinishOrder, int Loser, bool Stalled) : GameEvent;
