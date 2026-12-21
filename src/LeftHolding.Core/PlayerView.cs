namespace LeftHolding.Core;

/// <summary>Public information about one seat.</summary>
public sealed record SeatView(
    int Seat,
    int HandCount,
    IReadOnlyList<Card> FaceUp,
    int FaceDownCount,
    bool IsOut,
    bool HasChosenFaceUp,
    bool IsEliminated = false);

/// <summary>
/// Everything one seat is allowed to know. Bots, the local UI and (later) remote clients
/// only ever see this, never <see cref="GameState"/>.
/// </summary>
public sealed record PlayerView(
    int Seat,
    Phase Phase,
    int CurrentSeat,
    int Direction,
    IReadOnlyList<Card> Hand,
    IReadOnlyList<Card> FaceUp,
    int FaceDownCount,
    bool HasChosenFaceUp,
    IReadOnlyList<SeatView> Seats,
    IReadOnlyList<Card> PlayPile,
    int PileValue,
    int DrawPileCount,
    int BurnPileCount,
    int ActiveCount,
    IReadOnlyList<int> FinishOrder,
    RuleSet Rules)
{
    public bool IsMyTurn => Phase == Phase.Playing && CurrentSeat == Seat;

    public CardSource? ActiveSource =>
        Hand.Count > 0 ? CardSource.Hand
        : FaceUp.Count > 0 ? CardSource.FaceUp
        : FaceDownCount > 0 ? CardSource.FaceDown
        : (CardSource?)null;
}
