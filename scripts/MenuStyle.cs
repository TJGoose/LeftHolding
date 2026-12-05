using Godot;

namespace LeftHolding.Game;

/// <summary>Shared placeholder look for menu screens until the art pass (docs/asset-manifest.md: UI-MENU).</summary>
public static class MenuStyle
{
    public static readonly Color Background = new(0.42f, 0.42f, 0.44f);

    /// <summary>Full-screen grey background plus a centred column to put content in.</summary>
    public static VBoxContainer BuildScreen(Control screen)
    {
        screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var background = new ColorRect { Color = Background, MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(background);
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var centre = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(centre);
        centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 12);
        centre.AddChild(column);
        return column;
    }

    public static Label Title(string text, int size = 96)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        };
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    public static Label Caption(string text, int size = 24) => Title(text, size);

    public static Control Gap(float height) =>
        new Control { CustomMinimumSize = new Vector2(0f, height), MouseFilter = Control.MouseFilterEnum.Ignore };

    public static Button MenuButton(string text, string? tooltip = null, float width = 320f)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 56f),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TooltipText = tooltip ?? "",
        };
        button.AddThemeFontSizeOverride("font_size", 28);
        return button;
    }
}
