namespace LeftHolding.Core;

/// <summary>Something a player asks to do. Validated and applied by <see cref="GameEngine"/>.</summary>
public abstract record GameAction(int Seat);

/// <summary>Setup: choose which cards from the dealt hand go face-up.</summary>
public sealed record ChooseFaceUp(int Seat, IReadOnlyList<int> CardIds) : GameAction(Seat);

/// <summary>Play one or more cards with the same face from the hand (or from face-up once the hand is empty).</summary>
public sealed record PlayCards(int Seat, IReadOnlyList<int> CardIds) : GameAction(Seat);

/// <summary>Flip a face-down card blind (only once hand and face-up are empty).</summary>
public sealed record PlayFaceDown(int Seat, int Index) : GameAction(Seat);

/// <summary>Take the whole play pile into your hand.</summary>
public sealed record PickUpPile(int Seat) : GameAction(Seat);
