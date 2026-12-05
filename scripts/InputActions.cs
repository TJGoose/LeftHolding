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

    public static void Register()
    {
        if (InputMap.HasAction(ToggleHand))
            return;

        InputMap.AddAction(ToggleHand);
        InputMap.ActionAddEvent(ToggleHand, new InputEventKey { PhysicalKeycode = Key.Space });
    }
}
