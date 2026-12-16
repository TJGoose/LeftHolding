using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// One entry per asset the game needs. While <see cref="Path"/> doesn't exist, a labelled grey
/// placeholder is spawned instead. Drop your finished .glb at that path and it is used automatically.
/// Keep docs/asset-manifest.md in sync with this file.
/// </summary>
/// <param name="Round">Placeholder is a cylinder instead of a box.</param>
/// <param name="LabelOffset">Where the placeholder label floats, relative to the origin. Defaults to just above the block.</param>
/// <param name="Sphere">Placeholder is a sphere instead of a box.</param>
public sealed record AssetSpec(
    string Id,
    string Path,
    Vector3 PlaceholderSize,
    string Description,
    bool Round = false,
    Vector3? LabelOffset = null,
    bool Sphere = false);

public static class AssetManifest
{
    /// <summary>
    /// Ceiling sentry turret. Built by <see cref="Turret"/> (which has its own placeholder), not
    /// <see cref="Placeholder"/>. Nodes TurretMount &gt; TurretSwivel (yaw) &gt; TurretGun (pitch, barrel +Z).
    /// </summary>
    public static readonly AssetSpec Turret = new(
        "PROP-TURRET", "res://assets/props/turret.glb", new Vector3(0.45f, 0.7f, 0.45f),
        "TURRET - hangs from the ceiling over the table centre. Origin at the ceiling point.");

    /// <summary>Servo whirr while the turret turns (SFX-TURRET-SERVO).</summary>
    public const string TurretServoSound = "res://assets/audio/turret_servo.wav";

    /// <summary>Clunk when the turret stops turning (SFX-TURRET-STOP).</summary>
    public const string TurretStopSound = "res://assets/audio/turret_stop.wav";

    /// <summary>Gear tick while the turret turns (SFX-TURRET-CLICK).</summary>
    public const string TurretClickSound = "res://assets/audio/turret_click.wav";

    /// <summary>The shot at the end (SFX-TURRET-SHOT).</summary>
    public const string TurretShotSound = "res://assets/audio/turret_shot.wav";

    /// <summary>Red splatter over the screen when you're shot (UI-SPLATTER). 1600x900, transparent.</summary>
    public const string SplatterTexture = "res://assets/ui/splatter.png";

    public static readonly AssetSpec Room = new(
        "ENV-ROOM", "res://assets/environment/room.glb", new Vector3(8f, 0.02f, 8f),
        "ROOM - the tree bar. Origin at floor centre under the table. Nodes: Room, Beam, Lanterns.",
        LabelOffset: new Vector3(0f, 2.4f, -3.5f));

    /// <summary>Nodes in room.glb that hang between the overhead camera and the table (hidden in that view).</summary>
    public static readonly string[] RoomOverheadHidden = { "Beam", "Lanterns" };

    /// <summary>Where the lanterns' glow is (lights are added there): x = +-0.8, y = 1.8, z = 0.</summary>
    public static readonly Vector3[] LanternLights = { new(-0.8f, 1.8f, 0f), new(0.8f, 1.8f, 0f) };

    public static readonly AssetSpec Table = new(
        "ENV-TABLE", "res://assets/environment/table.glb", new Vector3(1.9f, 0.75f, 1.9f),
        "TABLE - tree stump, 1.9m diameter, playing surface at y = 0.75m. Origin at floor centre.",
        Round: true,
        LabelOffset: new Vector3(1.4f, 1.0f, -0.4f));

    public static readonly AssetSpec Lamp = new(
        "ENV-LAMP", "res://assets/environment/lamp.glb", new Vector3(0.35f, 0.25f, 0.35f),
        "LAMP - not placed: the turret hangs over the table centre; the room has lanterns instead.");

    public static readonly AssetSpec Stool = new(
        "PROP-STOOL", "res://assets/environment/stool.glb", new Vector3(0.4f, 0.45f, 0.4f),
        "STOOL - a chipmunk stands on it. 0.45 m high, origin at floor centre.",
        Round: true,
        // Behind the stool (away from the table), so the chipmunk hides it from your seat.
        LabelOffset: new Vector3(0f, 0.25f, -0.4f));

    public static readonly AssetSpec Chair = new(
        "PROP-CHAIR", "res://assets/environment/chair.glb", new Vector3(0.45f, 0.9f, 0.45f),
        "CHAIR - your seat (a mushroom stool for now). Origin at floor centre, front faces +Z (toward table).");

    /// <summary>
    /// The chipmunk opponents, one per seat (seat 1 gets the first...). Standing on a stool
    /// (<see cref="Stool"/>), origin between the feet, facing +Z (the table). Face textures are swapped by <see cref="ChipmunkFace"/>.
    /// </summary>
    public static readonly AssetSpec[] Opponents =
    {
        Chipmunk("chestnut", "Chestnut, acorn cap"),
        Chipmunk("honey", "Honey, red neckerchief"),
        Chipmunk("cocoa", "Cocoa, round glasses"),
        Chipmunk("peaches", "Peaches, flower"),
        Chipmunk("pebble", "Pebble, striped beanie"),
    };

    /// <summary>The opponent model for a seat (seats 1..5).</summary>
    public static AssetSpec OpponentFor(int seat) => Opponents[(seat - 1 + Opponents.Length) % Opponents.Length];

    private static AssetSpec Chipmunk(string variant, string who) => new(
        $"CHAR-CHIPMUNK-{variant.ToUpperInvariant()}", $"res://assets/characters/chipmunk_{variant}.glb",
        new Vector3(0.45f, 1.0f, 0.4f),
        $"CHIPMUNK - {who}. Stands on a stool, origin between feet, faces +Z (toward table).");

    // ---- cards (tools/textures/cards.py) -----------------------------------------------------------

    private const string CardDir = "res://assets/cards/";

    /// <summary>CARD-BACK: the shared back.</summary>
    public const string CardBackPath = CardDir + "back.png";

    /// <summary>CARD-FACE-HIDDEN: shown on the face side of any card the local player may not see.</summary>
    public const string CardHiddenFacePath = CardDir + "face_hidden.png";

    /// <summary>CARD-FACE-1..10 / CARD-FACE-&lt;POWER&gt; for a card.</summary>
    public static string CardFacePath(Card card) => card.Power switch
    {
        PowerKind.Reset => CardDir + "face_reset.png",
        PowerKind.SeeThrough => CardDir + "face_seethrough.png",
        PowerKind.Reverse => CardDir + "face_reverse.png",
        PowerKind.Burn => CardDir + "face_burn.png",
        _ => CardDir + $"face_{card.Rank!.Value:00}.png",
    };
}
