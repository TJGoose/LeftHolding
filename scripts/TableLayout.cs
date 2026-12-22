using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Where everything sits on the table, for 2-6 players. Seat 0 is the local player at +Z.
/// Each seat has a local frame: origin on the table edge, -Z pointing at the table centre, +X to the seat's right.
/// The table size depends on the player count (fewer players = smaller table, so the middle is closer).
/// It's fixed for the whole game; players getting out doesn't change it.
/// </summary>
public sealed class TableLayout
{
    public const float TableTop = 0.75f;

    /// <summary>Diameter the table model is authored at; it's scaled in X/Z to <see cref="TableDiameter"/>.</summary>
    public const float AuthoredTableDiameter = 1.9f;

    private const float CardY = CardView.Thickness / 2f;
    private const float EyeHeight = 1.22f;

    private static readonly Basis FaceUpBasis = Basis.Identity;
    private static readonly Basis FaceDownBasis = new(Vector3.Forward, Mathf.Pi);

    public TableLayout(int players)
    {
        Players = players;
        TableRadius = RadiusFor(players);
    }

    public int Players { get; }

    /// <summary>Radius of the table top in metres.</summary>
    public float TableRadius { get; }

    public float TableDiameter => TableRadius * 2f;

    /// <summary>Where each seat's cards start: just inside the table edge.</summary>
    private float EdgeRadius => TableRadius - 0.05f;

    /// <summary>Where the chipmunks (and their stools) stand: their fronts just behind the table edge.</summary>
    public float CharacterRadius => TableRadius + 0.3f;

    /// <summary>Height of the stool the chipmunks stand on, which lifts their faces to about eye height.</summary>
    public const float StoolHeight = 0.45f;

    public float ChairRadius => TableRadius + 0.4f;

    /// <summary>Table radius per player count. Tuned so seats' card rows don't overlap the piles.</summary>
    public static float RadiusFor(int players) => players switch
    {
        <= 2 => 0.65f,
        3 => 0.7f,
        4 => 0.8f,
        5 => 0.9f,
        _ => 0.95f,
    };

    /// <summary>Seated eye position for the local player (seat 0).</summary>
    public Vector3 CameraPosition => new(0f, EyeHeight, EdgeRadius + 0.22f);

    /// <summary>
    /// Overhead view: high above the table looking (almost) straight down, your seat at the bottom
    /// of the screen. A slight tilt keeps it from feeling flat. Height fits the whole table top plus
    /// a small margin inside the camera's 60° vertical field of view (the screen is wider than tall,
    /// so the sides have more room).
    /// </summary>
    public Transform3D OverheadCamera
    {
        get
        {
            float tilt = Mathf.DegToRad(8f);
            float halfFov = Mathf.DegToRad(30f);
            float height = (TableRadius + 0.03f) / Mathf.Tan(halfFov);
            var position = new Vector3(0f, TableTop + height, height * Mathf.Tan(tilt));
            var basis = Basis.FromEuler(new Vector3(-(Mathf.Pi / 2f - tilt), 0f, 0f));
            return new Transform3D(basis, position);
        }
    }

    /// <summary>Resting downward pitch (radians, negative = down): aims a little below the table centre.</summary>
    public float CameraRestPitch => -(Mathf.Atan((EyeHeight - TableTop) / CameraPosition.Z) + 0.22f);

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

    /// <summary>Where the turret hangs from: under the tavern's chandelier, past the far side of the table
    /// (its gun pivots ~0.47 m lower).</summary>
    public static readonly Vector3 TurretMount = TavernLayout.TurretMount;

    /// <summary>
    /// A chipmunk's face, in its own frame (origin between its feet, +Z toward the table):
    /// the nose is ~0.6 m up and ~0.23 m forward (measured on the rigged model, standing).
    /// </summary>
    public static readonly Vector3 ChipmunkFaceSpot = new(0f, 0.6f, 0.23f);

    /// <summary>
    /// How far a shot chipmunk tips forward from its feet: with its "lose" animation (head and arms
    /// flopped forward) this lands its face on the table edge, arms hanging down the stump
    /// (checked in Blender with the real table and stool).
    /// </summary>
    public const float SlumpDegrees = 15f;

    /// <summary>A chipmunk standing on its stool at a seat, front (+Z) facing the table.</summary>
    public Transform3D CharacterSpot(int seat) =>
        SeatProp(seat, CharacterRadius).Translated(new Vector3(0f, StoolHeight, 0f));

    public Transform3D DrawPile(int index) =>
        new(FaceDownBasis, new Vector3(-0.22f, TableTop + CardY + index * CardView.Thickness, 0f));

    /// <summary>How many cards from the top of the play pile fan out when it's hovered.</summary>
    public const int PileFanCount = 4;

    /// <summary>Spacing between fanned pile cards.</summary>
    private const float PileFanSpacing = 0.075f;

    /// <param name="fanSlot">
    /// -1 normally. When the pile is hovered, the top <see cref="PileFanCount"/> cards get a slot
    /// (0 = oldest of them, <paramref name="fanCount"/>-1 = top card) and fan out in a row toward the
    /// local player, lifted, tilted toward the camera and enlarged, so you can see what's under a See-through.
    /// </param>
    public Transform3D PlayPile(int index, int cardId, int fanSlot = -1, int fanCount = 0)
    {
        if (fanSlot >= 0 && fanCount > 0)
        {
            var position = new Vector3(
                (fanSlot - (fanCount - 1) / 2f) * PileFanSpacing,
                TableTop + 0.07f + fanSlot * 0.002f,
                0.06f);
            var basis = ShowToLocalPlayer.Scaled(Vector3.One * 1.3f);
            return new Transform3D(basis, position);
        }

        float jitter = Mathf.DegToRad((cardId * 37 % 21) - 10);
        return new Transform3D(new Basis(Vector3.Up, jitter) * FaceUpBasis,
            new Vector3(0f, TableTop + CardY + index * CardView.Thickness, 0f));
    }

    /// <summary>
    /// Invisible hover zone over the pile and the space its fan opens into, so the fan stays open while
    /// the pointer is anywhere over it (the cards themselves move away from where they were).
    /// </summary>
    public Transform3D PileHoverZone => new(Basis.Identity, new Vector3(0f, TableTop + 0.01f, 0.03f));

    public static Vector3 PileHoverZoneSize => new(PileFanCount * PileFanSpacing + 0.06f, 0.02f, 0.2f);

    public Transform3D BurnPile(int index) =>
        new(new Basis(Vector3.Up, Mathf.Pi / 2f) * FaceDownBasis,
            new Vector3(0.24f, TableTop + CardY + index * CardView.Thickness, 0f));

    // ---- per seat --------------------------------------------------------------------------

    /// <summary>How much a focused (hovered) card in the hand grows.</summary>
    private const float HandFocusScale = 1.25f;

    /// <summary>How much a focused card on the table (your face-up / face-down row) grows.</summary>
    private const float TableFocusScale = 1.12f;

    /// <summary>Opponents' face-up cards are further away, so they zoom more and lift higher.</summary>
    private const float OpponentFocusScale = 1.6f;

    /// <param name="focused">Hovered: lifts a little off the table and grows slightly.</param>
    public Transform3D FaceDown(int seat, int index, bool focused = false) =>
        InSeat(seat,
            new Vector3(RowX(index, 3, 0.075f), CardY + (focused ? 0.02f : 0f), -0.24f),
            focused ? FaceDownBasis.Scaled(Vector3.One * TableFocusScale) : FaceDownBasis);

    /// <summary>Tilt (toward the local player) of cards held up for a closer look: fanned pile, opponents' face-ups.</summary>
    private static readonly Basis ShowToLocalPlayer = new(Vector3.Right, Mathf.DegToRad(40f));

    /// <param name="focused">
    /// Hovered: lifts off the table and grows. Opponents' cards (further away) zoom more and turn to face
    /// the local player, the same way as the fanned pile, so they read the right way up.
    /// </param>
    public Transform3D FaceUp(int seat, int index, bool focused = false)
    {
        var rest = new Vector3(RowX(index, 3, 0.075f), CardY + 0.004f, -0.255f);

        if (!focused)
            return InSeat(seat, rest, FaceUpBasis);

        if (seat == 0)
            return InSeat(seat, rest + new Vector3(0f, 0.02f, 0f), FaceUpBasis.Scaled(Vector3.One * TableFocusScale));

        // Opponent: stay over its spot, lift, and face seat 0 (seat 0's frame is the world frame).
        var spot = InSeat(seat, rest, FaceUpBasis).Origin;
        return new Transform3D(ShowToLocalPlayer.Scaled(Vector3.One * OpponentFocusScale), spot + new Vector3(0f, 0.06f, 0f));
    }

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
    /// <param name="focusedIndex">
    /// Index of the hovered card (raised hand only), or -1. It rises, comes toward the camera and grows;
    /// its neighbours slide apart so it isn't covered.
    /// </param>
    public Transform3D LocalHand(int seat, int index, int count, bool selected, bool lowered, int focusedIndex = -1)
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
        var basis = new Basis(Vector3.Right, Mathf.DegToRad(55f));

        if (focusedIndex >= 0 && focusedIndex < count)
        {
            if (index == focusedIndex)
            {
                // Up and toward the player (+Z in the seat frame), in front of its neighbours.
                local += new Vector3(0f, 0.035f, 0.035f);
                basis = basis.Scaled(Vector3.One * HandFocusScale);
            }
            else
            {
                // Make room: push neighbours away from the focused card, more when the hand is crowded.
                float push = Mathf.Max(0f, CardView.Width * 0.7f - spacing) + spacing * 0.15f;
                local.X += Mathf.Sign(index - focusedIndex) * push;
            }
        }

        return InSeat(seat, local, basis);
    }

    private Transform3D InSeat(int seat, Vector3 local, Basis basis) =>
        SeatFrame(seat) * new Transform3D(basis, local);

    private static float RowX(int index, int count, float spacing) =>
        (index - (count - 1) / 2f) * spacing;
}
