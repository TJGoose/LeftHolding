using Godot;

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
    public static readonly AssetSpec Bomb = new(
        "PROP-BOMB", "res://assets/props/bomb.glb", new Vector3(0.12f, 0.12f, 0.12f),
        "BOMB",
        LabelOffset: new Vector3(0f, 0.2f, 0f),
        Sphere: true);

    /// <summary>Bomb beep (SFX-BOMB-BEEP). Until this exists a placeholder tone is generated in code.</summary>
    public const string BombBeepSound = "res://assets/audio/bomb_beep.wav";

    public static readonly AssetSpec Room = new(
        "ENV-ROOM", "res://assets/environment/room.glb", new Vector3(8f, 0.02f, 8f),
        "ROOM - floor/walls around the table. Origin at floor centre under the table.",
        LabelOffset: new Vector3(0f, 2.4f, -3.5f));

    public static readonly AssetSpec Table = new(
        "ENV-TABLE", "res://assets/environment/table.glb", new Vector3(1.9f, 0.75f, 1.9f),
        "TABLE - round, 1.9m diameter, playing surface at y = 0.75m. Origin at floor centre.",
        Round: true,
        LabelOffset: new Vector3(1.4f, 1.0f, -0.4f));

    public static readonly AssetSpec Lamp = new(
        "ENV-LAMP", "res://assets/environment/lamp.glb", new Vector3(0.35f, 0.25f, 0.35f),
        "LAMP - hangs above table centre. Origin at bottom of shade. Light is added in code.");

    public static readonly AssetSpec Chair = new(
        "PROP-CHAIR", "res://assets/environment/chair.glb", new Vector3(0.45f, 0.9f, 0.45f),
        "CHAIR - origin at floor centre, front faces +Z (toward table).");

    public static readonly AssetSpec Opponent = new(
        "CHAR-OPPONENT", "res://assets/characters/opponent.glb", new Vector3(0.5f, 1.25f, 0.4f),
        "OPPONENT - seated, origin at floor between feet, faces +Z (toward table). " +
        "Anims: idle, think, play_card, pick_up, burn_react, win, lose.");
}
