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

    // ---- fancy buttons (main menu) ---------------------------------------------------------------

    public const float FancyButtonWidth = 380f;
    private const float FancyButtonHeight = 78f;
    private const string FancyFontPath = "res://assets/ui/fonts/ArchivoBlack-Regular.ttf";

    private static readonly Color Ink = new("#2b1a10");
    private static FontFile? _fancyFont;

    /// <summary>Archivo Black (SIL OFL), or null to keep Godot's default font if the file is missing.</summary>
    public static FontFile? FancyFont =>
        _fancyFont ??= ResourceLoader.Exists(FancyFontPath) ? GD.Load<FontFile>(FancyFontPath) : null;

    /// <summary>
    /// Chunky cartoon button: sunny yellow, thick dark outline, rounded, with a solid drop "edge" under it
    /// so it looks like a pressable block. Hover: brighter and it grows with a wobble; pressed: it sinks
    /// onto its edge. Disabled: washed-out blue-grey (tooltip says why).
    /// </summary>
    public static Button FancyButton(string text, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(FancyButtonWidth, FancyButtonHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TooltipText = tooltip ?? "",
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };

        button.AddThemeStyleboxOverride("normal", Block(new Color("#ffd23f"), edge: 8f));
        button.AddThemeStyleboxOverride("hover", Block(new Color("#ffe27a"), edge: 8f));
        button.AddThemeStyleboxOverride("pressed", Block(new Color("#f5b92e"), edge: 2f, sunk: 6f));
        button.AddThemeStyleboxOverride("hover_pressed", Block(new Color("#f5b92e"), edge: 2f, sunk: 6f));
        button.AddThemeStyleboxOverride("disabled", Block(new Color("#bcd3df"), edge: 8f, border: new Color("#6f8794")));
        button.AddThemeStyleboxOverride("focus", new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = Colors.White,
            BorderWidthLeft = 4, BorderWidthTop = 4, BorderWidthRight = 4, BorderWidthBottom = 4,
            CornerRadiusTopLeft = 32, CornerRadiusTopRight = 32, CornerRadiusBottomLeft = 32, CornerRadiusBottomRight = 32,
            ExpandMarginLeft = 7f, ExpandMarginTop = 7f, ExpandMarginRight = 7f, ExpandMarginBottom = 15f,
        });

        if (FancyFont is { } font)
            button.AddThemeFontOverride("font", font);
        button.AddThemeFontSizeOverride("font_size", 30);
        button.AddThemeColorOverride("font_color", Ink);
        button.AddThemeColorOverride("font_hover_color", Ink);
        button.AddThemeColorOverride("font_pressed_color", Ink);
        button.AddThemeColorOverride("font_hover_pressed_color", Ink);
        button.AddThemeColorOverride("font_focus_color", Ink);
        button.AddThemeColorOverride("font_disabled_color", new Color("#6f8794"));
        // A soft white highlight under the letters reads as a printed label.
        button.AddThemeColorOverride("font_outline_color", new Color(1f, 1f, 1f, 0.45f));
        button.AddThemeConstantOverride("outline_size", 6);

        // Grow and wobble on hover (from the centre).
        button.Resized += () => button.PivotOffset = button.Size / 2f;
        Tween? hover = null;
        button.MouseEntered += () =>
        {
            if (button.Disabled)
                return;
            hover?.Kill();
            hover = button.CreateTween();
            hover.TweenProperty(button, "scale", new Vector2(1.07f, 1.07f), 0.18)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            hover.Parallel().TweenProperty(button, "rotation", Mathf.DegToRad(-1.5f), 0.09);
            hover.TweenProperty(button, "rotation", Mathf.DegToRad(1.2f), 0.1);
            hover.TweenProperty(button, "rotation", 0f, 0.12);
        };
        button.MouseExited += () =>
        {
            hover?.Kill();
            hover = button.CreateTween().SetParallel();
            hover.TweenProperty(button, "scale", Vector2.One, 0.15);
            hover.TweenProperty(button, "rotation", 0f, 0.15);
        };

        return button;
    }

    /// <param name="edge">Height of the dark block edge under the button (its "thickness").</param>
    /// <param name="sunk">How far the face is pushed down when pressed (it sits on a thinner edge).</param>
    private static StyleBoxFlat Block(Color face, float edge, float sunk = 0f, Color? border = null)
    {
        var ink = border ?? Ink;
        return new StyleBoxFlat
        {
            BgColor = face,
            BorderColor = ink,
            BorderWidthLeft = 5, BorderWidthTop = 5, BorderWidthRight = 5, BorderWidthBottom = 5,
            CornerRadiusTopLeft = 26, CornerRadiusTopRight = 26, CornerRadiusBottomLeft = 26, CornerRadiusBottomRight = 26,
            // The block edge is a hard shadow straight down.
            ShadowColor = ink,
            ShadowSize = 0,
            ShadowOffset = new Vector2(0f, edge),
            // Pressed: the face moves down by `sunk` (the box draws lower, the text follows).
            ExpandMarginTop = -sunk,
            ExpandMarginBottom = sunk,
            ContentMarginTop = 6f + sunk,
            ContentMarginBottom = 6f - Mathf.Min(sunk, 6f),
            AntiAliasing = true,
        };
    }
}
