using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The chipmunk's expressions. For now the chipmunk (assets/characters/chipmunk.glb) has one face, the
/// startled expression as Meshy made it, so this does nothing; the game still says which face it wants
/// (smile by default, nervous while targeted, happy just after the turret moves off, shocked / dead), ready
/// for when the faces come back.
/// </summary>
public static class ChipmunkFace
{
    /// <summary>Big open grin: relief, just after the turret moves off you.</summary>
    public const string Happy = "happy";
    /// <summary>The default face.</summary>
    public const string Smile = "smile";
    public const string Nervous = "nervous";
    public const string Shocked = "shocked";
    public const string Dead = "dead";

    public const string EyesOpen = "open";
    public const string EyesDead = "dead";

    /// <summary>Sets the face (happy / smile / nervous / shocked / dead) and optionally the eyes (open / dead).
    /// No effect yet: the model has only its startled face.</summary>
    public static void Set(Node chipmunk, string expression, string? eyes = null)
    {
    }
}
