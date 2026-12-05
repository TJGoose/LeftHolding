using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Title screen: plain grey background, game title, and Single Player / Multi Player / Settings.
/// Placeholder styling until the art pass (see docs/asset-manifest.md: UI-MENU).
/// </summary>
public partial class MainMenu : Control
{
    private static readonly Color Background = new(0.42f, 0.42f, 0.44f);

    /// <summary>Raised when Single Player is pressed.</summary>
    public event Action? SinglePlayerPressed;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);

        var background = new ColorRect { Color = Background, MouseFilter = MouseFilterEnum.Ignore };
        background.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(background);

        var layout = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        layout.SetAnchorsPreset(LayoutPreset.FullRect);
        layout.AddThemeConstantOverride("separation", 16);
        AddChild(layout);

        // Title near the top.
        layout.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 80f), MouseFilter = MouseFilterEnum.Ignore });
        var title = new Label
        {
            Text = "LEFT HOLDING",
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        title.AddThemeFontSizeOverride("font_size", 96);
        layout.AddChild(title);

        // Push the buttons down into the middle of the screen.
        layout.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        var buttons = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        buttons.AddThemeConstantOverride("separation", 12);
        layout.AddChild(buttons);

        var singlePlayer = MenuButton("Single Player");
        singlePlayer.Pressed += () => SinglePlayerPressed?.Invoke();
        buttons.AddChild(singlePlayer);

        // Not wired up yet.
        buttons.AddChild(MenuButton("Multi Player", "Coming soon"));
        buttons.AddChild(MenuButton("Settings", "Coming soon"));

        layout.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        singlePlayer.GrabFocus();
    }

    private static Button MenuButton(string text, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(320f, 56f),
            TooltipText = tooltip ?? "",
        };
        button.AddThemeFontSizeOverride("font_size", 28);
        return button;
    }
}
