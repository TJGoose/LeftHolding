using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Title screen: plain grey background, game title, and Single Player / Multi Player / Settings,
/// all centred on screen. Placeholder styling until the art pass (see docs/asset-manifest.md: UI-MENU).
/// </summary>
public partial class MainMenu : Control
{
    private static readonly Color Background = new(0.42f, 0.42f, 0.44f);

    /// <summary>Raised when Single Player is pressed.</summary>
    public event Action? SinglePlayerPressed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var background = new ColorRect { Color = Background, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        // CenterContainer keeps its child centred horizontally and vertically at any window size.
        var centre = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(centre);
        centre.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 12);
        centre.AddChild(column);

        var title = new Label
        {
            Text = "LEFT HOLDING",
            HorizontalAlignment = HorizontalAlignment.Center,
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
        };
        title.AddThemeFontSizeOverride("font_size", 96);
        column.AddChild(title);

        // Gap between title and buttons.
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 48f), MouseFilter = MouseFilterEnum.Ignore });

        var singlePlayer = MenuButton("Single Player");
        singlePlayer.Pressed += () => SinglePlayerPressed?.Invoke();
        column.AddChild(singlePlayer);

        // Not wired up yet.
        column.AddChild(MenuButton("Multi Player", "Coming soon"));
        column.AddChild(MenuButton("Settings", "Coming soon"));

        singlePlayer.GrabFocus();
    }

    private static Button MenuButton(string text, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(320f, 56f),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            TooltipText = tooltip ?? "",
        };
        button.AddThemeFontSizeOverride("font_size", 28);
        return button;
    }
}
