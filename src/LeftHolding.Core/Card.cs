namespace LeftHolding.Core;

/// <summary>The standalone power cards. Each can be played on anything.</summary>
public enum PowerKind
{
    /// <summary>Resets the pile value to 0, so anything can follow.</summary>
    Reset,

    /// <summary>Transparent: the pile keeps the value of the card underneath.</summary>
    SeeThrough,

    /// <summary>Reverses the direction of play (transparent for value).</summary>
    Reverse,

    /// <summary>Burns the pile; the player goes again.</summary>
    Burn,
}

/// <summary>Where a player is currently playing from.</summary>
public enum CardSource
{
    Hand,
    FaceUp,
    FaceDown,
}

/// <summary>
/// One physical card. Number cards have a <see cref="Rank"/>; power cards have a <see cref="Power"/>.
/// There are no suits. <see cref="Id"/> is unique within a game and is how the presentation
/// and network layers track a card.
/// </summary>
public sealed record Card(int Id, int? Rank, PowerKind? Power)
{
    public bool IsPower => Power.HasValue;

    public static Card Number(int id, int rank) => new(id, rank, null);

    public static Card OfPower(int id, PowerKind power) => new(id, null, power);

    /// <summary>Cards with the same face can be played together.</summary>
    public bool SameFaceAs(Card other) => Rank == other.Rank && Power == other.Power;

    public override string ToString() => Power is { } p ? p.ToString() : Rank!.Value.ToString();
}
