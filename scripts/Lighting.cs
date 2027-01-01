using System;

namespace LeftHolding.Game;

/// <summary>
/// The table's lighting setup. <see cref="Classic"/> switches back to the old look (flat, self-lit
/// chipmunks, linear tone mapping) so the two can be compared in game: F3 (developer key, not in Settings).
/// The comparison switch is temporary; once the new look is agreed, the classic path can go.
/// </summary>
public static class Lighting
{
    /// <summary>
    /// Visual layer for the chipmunks. The table lamp leaves this layer out (it's for the cards) and each
    /// chipmunk's key and rim lights (GameDirector) light only this layer.
    /// </summary>
    public const uint CharacterLayer = 1u << 2;

    /// <summary>Every visual layer except the chipmunks'.</summary>
    public const uint AllButCharacters = 0xFFFFF & ~CharacterLayer;

    /// <summary>Node group for the lights that only exist in the new setup (hidden when classic).</summary>
    public const string NewLightsGroup = "new_lighting";

    /// <summary>True: the old lighting. False (default): per-chipmunk key/rim lights, AgX tone mapping, less self-glow, a dimmer room.</summary>
    public static bool Classic { get; private set; }

    /// <summary>Raised when <see cref="Classic"/> changes. Static: node subscribers unsubscribe in _ExitTree.</summary>
    public static event Action? Changed;

    public static void Toggle()
    {
        Classic = !Classic;
        Changed?.Invoke();
    }

    /// <summary>How much of its own colour a cel-shaded material glows with (light-independent).</summary>
    public static float ToonEmission => Classic ? 0.35f : 0.10f;
}
