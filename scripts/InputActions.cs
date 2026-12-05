using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Game-specific input actions, registered in code at startup so a future Settings screen
/// can rebind them with InputMap.ActionEraseEvents / ActionAddEvent.
/// </summary>
public static class InputActions
{
    /// <summary>Raise / lower the local player's hand. Default: Space.</summary>
    public const string ToggleHand = "toggle_hand";

    /// <summary>Switch between the seated and overhead views. Default: Tab.</summary>
    public const string ToggleOverhead = "toggle_overhead";

    public static void Register()
    {
        Add(ToggleHand, Key.Space);
        Add(ToggleOverhead, Key.Tab);
    }

    private static void Add(string action, Key key)
    {
        if (InputMap.HasAction(action))
            return;

        InputMap.AddAction(action);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
    }
}
