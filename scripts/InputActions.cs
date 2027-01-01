using System.Linq;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Game-specific input actions, registered in code at startup. Keyboard actions listed in
/// <see cref="Rebindable"/> can be changed on the Settings screen (saved by <see cref="GameSettings"/>).
/// Bindings use physical keys, so they sit in the same place on any keyboard layout.
/// </summary>
public static class InputActions
{
    /// <summary>Raise / lower the local player's hand. Default: Space.</summary>
    public const string ToggleHand = "toggle_hand";

    /// <summary>Switch between the seated and overhead views. Default: Tab.</summary>
    public const string ToggleOverhead = "toggle_overhead";

    /// <summary>Developer tool: the free-look admin camera above the table. F2, not shown in Settings.</summary>
    public const string ToggleAdminCamera = "toggle_admin_camera";

    /// <summary>Developer tool: switch between the old and new lighting to compare. F3, not shown in Settings.</summary>
    public const string ToggleLightingCompare = "toggle_lighting_compare";

    public sealed record Binding(string Action, string Label, Key DefaultKey);

    /// <summary>Actions shown on the Settings screen, in display order.</summary>
    public static readonly Binding[] Rebindable =
    {
        new(ToggleHand, "Raise / lower hand", Key.Space),
        new(ToggleOverhead, "Overhead view", Key.Tab),
    };

    public static void Register()
    {
        foreach (var binding in Rebindable)
        {
            if (InputMap.HasAction(binding.Action))
                continue;

            InputMap.AddAction(binding.Action);
            SetKey(binding.Action, binding.DefaultKey);
        }

        if (!InputMap.HasAction(ToggleAdminCamera))
        {
            InputMap.AddAction(ToggleAdminCamera);
            SetKey(ToggleAdminCamera, Key.F2);
        }

        if (!InputMap.HasAction(ToggleLightingCompare))
        {
            InputMap.AddAction(ToggleLightingCompare);
            SetKey(ToggleLightingCompare, Key.F3);
        }
    }

    /// <summary>The physical key bound to <paramref name="action"/>, or <see cref="Key.None"/>.</summary>
    public static Key GetKey(string action) =>
        InputMap.ActionGetEvents(action).OfType<InputEventKey>().Select(e => e.PhysicalKeycode).FirstOrDefault(Key.None);

    /// <summary>Key name as printed on the player's keyboard, e.g. "Space".</summary>
    public static string KeyName(string action)
    {
        var key = GetKey(action);
        if (key == Key.None)
            return "Unbound";

        var layoutKey = DisplayServer.KeyboardGetKeycodeFromPhysical(key);
        return OS.GetKeycodeString(layoutKey == Key.None ? key : layoutKey);
    }

    /// <summary>
    /// Binds <paramref name="key"/> to <paramref name="action"/>. If another rebindable action already
    /// uses that key, the two swap keys so nothing ends up with a double binding.
    /// </summary>
    public static void Bind(string action, Key key)
    {
        var previous = GetKey(action);
        foreach (var other in Rebindable)
        {
            if (other.Action != action && key != Key.None && GetKey(other.Action) == key)
                SetKey(other.Action, previous);
        }

        SetKey(action, key);
    }

    public static void ResetToDefaults()
    {
        foreach (var binding in Rebindable)
            SetKey(binding.Action, binding.DefaultKey);
    }

    private static void SetKey(string action, Key key)
    {
        InputMap.ActionEraseEvents(action);
        if (key != Key.None)
            InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }
}
