using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Where everything sits on the table, for 2-6 players. Seat 0 is the local player at +Z.
/// Each seat has a local frame: origin on the table edge, -Z pointing at the table centre, +X to the seat's right.
/// </summary>
public sealed class TableLayout
{
    public const float TableTop = 0.75f;
    private const float EdgeRadius = 0.9f;
    private const float CardY = CardView.Thickness / 2f;

    private static readonly Basis FaceUpBasis = Basis.Identity;
    private static readonly Basis FaceDownBasis = new(Vector3.Forward, Mathf.Pi);

    public TableLayout(int players) => Players = players;

    public int Players { get; }

    public float SeatAngle(int seat) => Mathf.Tau * seat / Players;

    public Transform3D SeatFrame(int seat)
    {
        float angle = SeatAngle(seat);
        var position = new Vector3(Mathf.Sin(angle) * EdgeRadius, TableTop, Mathf.Cos(angle) * EdgeRadius);
        var towardCentre = new Vector3(-position.X, 0f, -position.Z).Normalized();
        return new Transform3D(Basis.LookingAt(towardCentre, Vector3.Up), position);
    }

    /// <summary>Floor-level transform for a chair/character at the given distance from centre, front (+Z) facing the table.</summary>
    public Transform3D SeatProp(int seat, float radius)
    {
        float angle = SeatAngle(seat);
        var position = new Vector3(Mathf.Sin(angle) * radius, 0f, Mathf.Cos(angle) * radius);
        var towardCentre = new Vector3(-position.X, 0f, -position.Z).Normalized();
        return new Transform3D(Basis.LookingAt(towardCentre, Vector3.Up, true), position);
    }

    // ---- piles (world space) ---------------------------------------------------------------

    public Transform3D DrawPile(int index) =>
        new(FaceDownBasis, new Vector3(-0.22f, TableTop + CardY + index * CardView.Thickness, 0f));

    public Transform3D PlayPile(int index, int cardId)
    {
        float jitter = Mathf.DegToRad((cardId * 37 % 21) - 10);
        return new Transform3D(new Basis(Vector3.Up, jitter) * FaceUpBasis,
            new Vector3(0f, TableTop + CardY + index * CardView.Thickness, 0f));
    }

    public Transform3D BurnPile(int index) =>
        new(new Basis(Vector3.Up, Mathf.Pi / 2f) * FaceDownBasis,
            new Vector3(0.24f, TableTop + CardY + index * CardView.Thickness, 0f));

    // ---- per seat --------------------------------------------------------------------------

    public Transform3D FaceDown(int seat, int index) =>
        InSeat(seat, new Vector3(RowX(index, 3, 0.075f), CardY, -0.24f), FaceDownBasis);

    public Transform3D FaceUp(int seat, int index) =>
        InSeat(seat, new Vector3(RowX(index, 3, 0.075f), CardY + 0.004f, -0.255f), FaceUpBasis);

    /// <summary>Opponents hold cards upright, faces toward themselves.</summary>
    public Transform3D OpponentHand(int seat, int index, int count)
    {
        float spacing = Mathf.Min(0.04f, 0.35f / Mathf.Max(count, 1));
        var local = new Vector3(RowX(index, count, spacing), 0.1f, -0.06f + index * 0.001f);
        return InSeat(seat, local, new Basis(Vector3.Right, Mathf.Pi / 2f));
    }

    /// <summary>
    /// The local player's hand. Raised: fanned near the table edge, tilted toward the camera.
    /// Lowered: face down, flat on the table just in front of the player.
    /// </summary>
    public Transform3D LocalHand(int seat, int index, int count, bool selected, bool lowered)
    {
        if (lowered)
        {
            float flatSpacing = Mathf.Min(0.07f, 0.5f / Mathf.Max(count, 1));
            var flat = new Vector3(RowX(index, count, flatSpacing), CardY + index * CardView.Thickness, -0.09f);
            return InSeat(seat, flat, FaceDownBasis);
        }

        float spacing = Mathf.Min(0.07f, 0.62f / Mathf.Max(count, 1));
        var local = new Vector3(
            RowX(index, count, spacing),
            0.07f + index * 0.0008f + (selected ? 0.025f : 0f),
            -0.14f + index * 0.0015f);
        return InSeat(seat, local, new Basis(Vector3.Right, Mathf.DegToRad(55f)));
    }

    private Transform3D InSeat(int seat, Vector3 local, Basis basis) =>
        SeatFrame(seat) * new Transform3D(basis, local);

    private static float RowX(int index, int count, float spacing) =>
        (index - (count - 1) / 2f) * spacing;
}
