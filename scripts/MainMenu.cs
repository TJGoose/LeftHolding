using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>Title screen: game title and Single Player / Multi Player / Settings, centred on a grey background.</summary>
public partial class MainMenu : Control
{
    /// <summary>Raised when Single Player is pressed.</summary>
    public event Action? SinglePlayerPressed;

    /// <summary>Raised when Settings is pressed.</summary>
    public event Action? SettingsPressed;

    public override void _Ready()
    {
        var column = MenuStyle.BuildScreen(this);

        column.AddChild(MenuStyle.Title("LEFT HOLDING"));
        column.AddChild(MenuStyle.Gap(48f));

        var singlePlayer = MenuStyle.MenuButton("Single Player");
        singlePlayer.Pressed += () => SinglePlayerPressed?.Invoke();
        column.AddChild(singlePlayer);

        // Not wired up yet.
        column.AddChild(MenuStyle.MenuButton("Multi Player", "Coming soon"));

        var settings = MenuStyle.MenuButton("Settings");
        settings.Pressed += () => SettingsPressed?.Invoke();
        column.AddChild(settings);

        singlePlayer.GrabFocus();
    }
}
