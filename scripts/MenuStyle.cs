using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The cartoon look shared by every menu screen (docs/art-direction.md, UI): light-blue sky
/// (<see cref="MenuSky"/>), a cream card with a thick dark outline to hold the content, a chunky
/// yellow title, yellow block buttons, and a <see cref="Theme"/> that styles every other control the
/// menus use (labels, toggles, drop-downs, sliders, tabs, scroll bars). Posed chipmunks can stand
/// around the edges (<see cref="AddCharacter"/>). Fonts: Archivo Black for titles and buttons, Fira Sans
/// SemiBold for text (both SIL OFL, assets/ui/fonts/).
/// </summary>
public static class MenuStyle
{
    public const string MenuArt = "res://assets/ui/menu/";

    public static readonly Color Ink = new("#2b1a10");
    public static readonly Color Cream = new("#fff8e8");
    public static readonly Color Yellow = new("#ffd23f");
    public static readonly Color YellowHover = new("#ffe27a");
    public static readonly Color YellowPressed = new("#f5b92e");
    public static readonly Color Orange = new("#e8792b");
    public static readonly Color DisabledFace = new("#bcd3df");
    public static readonly Color DisabledInk = new("#6f8794");

    /// <summary>Section headings inside the card.</summary>
    public static readonly Color HeadingColour = new("#c0571c");

    /// <summary>Notes and secondary text inside the card.</summary>
    public static readonly Color NoteColour = new("#7a6656");

    private const string DisplayFontPath = "res://assets/ui/fonts/ArchivoBlack-Regular.ttf";
    private const string BodyFontPath = "res://assets/ui/fonts/FiraSans-SemiBold.ttf";

    private static FontFile? _displayFont;
    private static FontFile? _bodyFont;
    private static Theme? _theme;

    /// <summary>Archivo Black, or null (Godot's default font) if the file is missing.</summary>
    public static FontFile? DisplayFont =>
        _displayFont ??= ResourceLoader.Exists(DisplayFontPath) ? GD.Load<FontFile>(DisplayFontPath) : null;

    /// <summary>Fira Sans SemiBold, or null (Godot's default font) if the file is missing.</summary>
    public static FontFile? BodyFont =>
        _bodyFont ??= ResourceLoader.Exists(BodyFontPath) ? GD.Load<FontFile>(BodyFontPath) : null;

    // ---- screens --------------------------------------------------------------------------------

    /// <summary>
    /// Sky background, a chunky <paramref name="title"/> at the top, and a cream card in the middle.
    /// Returns the card's column to put content in. Applies <see cref="CartoonTheme"/> to the screen.
    /// </summary>
    public static VBoxContainer BuildScreen(Control screen, string title, float titleSize = 64f)
    {
        screen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        screen.Theme = CartoonTheme;

        var sky = new MenuSky { RayCentre = new Vector2(0.5f, 0.06f) };
        screen.AddChild(sky);

        var centre = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        screen.AddChild(centre);
        centre.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var stack = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        stack.AddThemeConstantOverride("separation", 10);
        centre.AddChild(stack);

        stack.AddChild(Title(title, (int)titleSize));

        var card = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        card.AddThemeStyleboxOverride("panel", Card());
        stack.AddChild(card);

        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 12);
        card.AddChild(column);
        return column;
    }

    /// <summary>Big yellow title with a thick dark outline, in the logo's font.</summary>
    public static Label Title(string text, int size = 96)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
        };
        if (DisplayFont is { } font)
            label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", Yellow);
        label.AddThemeColorOverride("font_outline_color", Ink);
        label.AddThemeConstantOverride("outline_size", Mathf.Max(8, size / 6));
        label.AddThemeColorOverride("font_shadow_color", Orange);
        label.AddThemeConstantOverride("shadow_offset_x", Mathf.Max(3, size / 16));
        label.AddThemeConstantOverride("shadow_offset_y", Mathf.Max(4, size / 12));
        label.AddThemeConstantOverride("shadow_outline_size", Mathf.Max(8, size / 6));
        return label;
    }

    /// <summary>Centred text line inside the card (dark ink).</summary>
    public static Label Caption(string text, int size = 24)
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

    /// <summary>Text in a colour (headings, notes). Use this rather than Modulate, which would darken it.</summary>
    public static void Colour(Label label, Color colour) => label.AddThemeColorOverride("font_color", colour);

    public static Control Gap(float height) =>
        new Control { CustomMinimumSize = new Vector2(0f, height), MouseFilter = Control.MouseFilterEnum.Ignore };

    // ---- buttons --------------------------------------------------------------------------------

    public const float FancyButtonWidth = 380f;
    private const float FancyButtonHeight = 78f;

    /// <summary>
    /// The big main-menu button: sunny yellow, thick dark outline, rounded, with a solid edge under it
    /// so it looks like a pressable block. Hover: brighter, grows with a wobble; pressed: sinks onto its
    /// edge. Disabled: washed-out blue-grey (tooltip says why). Styled by overrides, so it looks the same
    /// on any screen.
    /// </summary>
    public static Button FancyButton(string text, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(FancyButtonWidth, FancyButtonHeight),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TooltipText = tooltip ?? "",
        };
        ApplyBlockStyle(button, edge: 8f, radius: 26, fontSize: 30);
        AddHoverWobble(button);
        return button;
    }

    // ---- title screen pills ----------------------------------------------------------------------

    /// <summary>Colours for a title-screen pill: face (normal / hover / pressed), rim, the edge under it,
    /// and the dark outline round the white lettering.</summary>
    public sealed record PillColours(Color Face, Color Hover, Color Pressed, Color Rim, Color Edge, Color TextOutline);

    /// <summary>Gold: the main action (Single Player).</summary>
    public static readonly PillColours GoldPill = new(
        new Color("#f9b10f"), new Color("#ffc53a"), new Color("#e39b06"),
        new Color("#ffe06a"), new Color("#a85a06"), new Color("#6b3505"));

    /// <summary>Red: the close button on the sub-menu frames.</summary>
    public static readonly PillColours RedPill = new(
        new Color("#e0352b"), new Color("#f04a3e"), new Color("#c42a21"),
        new Color("#f6d9a8"), new Color("#6e1a12"), new Color("#5a120c"));

    /// <summary>Green: Reset Defaults.</summary>
    public static readonly PillColours GreenPill = new(
        new Color("#4cae2a"), new Color("#5fc236"), new Color("#3d9521"),
        new Color("#a6e26a"), new Color("#27610f"), new Color("#1d4a0b"));

    /// <summary>Navy: everything else on the title screen.</summary>
    public static readonly PillColours NavyPill = new(
        new Color("#34476b"), new Color("#41598a"), new Color("#2a3a58"),
        new Color("#22304a"), new Color("#141c2e"), new Color("#141c2e"));

    /// <summary>
    /// A rounded title-screen button with an icon on the left and white lettering, as in the title screen
    /// art. Size it with <see cref="SizePill"/> (the lettering and icon follow its height).
    /// </summary>
    public static Button PillButton(string text, string icon, PillColours colours, string? tooltip = null)
    {
        var button = new Button
        {
            Text = text,
            Icon = LoadIcon(icon),
            IconAlignment = HorizontalAlignment.Left,
            ExpandIcon = true,
            TooltipText = tooltip ?? "",
            FocusMode = Control.FocusModeEnum.All,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        if (DisplayFont is { } font)
            button.AddThemeFontOverride("font", font);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            button.AddThemeColorOverride(state, Colors.White);
        button.AddThemeColorOverride("font_disabled_color", new Color(1f, 1f, 1f, 0.55f));
        foreach (var state in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color", "icon_focus_color" })
            button.AddThemeColorOverride(state, Colors.White);
        button.AddThemeColorOverride("icon_disabled_color", new Color(1f, 1f, 1f, 0.5f));
        StylePill(button, colours, 80f);
        AddHoverWobble(button);
        return button;
    }

    /// <summary>Resizes a pill (position and size in pixels); corners, edge, lettering and icon follow.</summary>
    public static void SizePill(Button button, PillColours colours, Rect2 rect)
    {
        button.Position = rect.Position;
        button.Size = rect.Size;
        StylePill(button, colours, rect.Size.Y);
    }

    /// <summary>A pill of <paramref name="height"/> inside a container (Back, Start game, tabs): sets its
    /// minimum size and styles it. <paramref name="roundness"/> 0.5 = full pill, less = rounded rectangle.</summary>
    public static void SizePillIn(Button button, PillColours colours, Vector2 size, float roundness = 0.5f)
    {
        button.CustomMinimumSize = size;
        StylePill(button, colours, size.Y, roundness);
    }

    /// <summary>Styles a pill for <paramref name="height"/>: corners, rim, edge, lettering and icon size.</summary>
    public static void StylePill(Button button, PillColours colours, float height, float roundness = 0.5f)
    {
        int radius = Mathf.RoundToInt(height * roundness);
        button.AddThemeColorOverride("font_outline_color", colours.TextOutline);
        float edge = Mathf.Max(4f, height * 0.08f);
        int rim = Mathf.Max(3, Mathf.RoundToInt(height * 0.065f));
        StyleBoxFlat Face(Color face, float e, float sunk)
        {
            var box = Block(face, e, radius, sunk, colours.Rim, rim, colours.Edge);
            box.ContentMarginLeft = height * 0.42f;
            box.ContentMarginRight = height * 0.42f;
            return box;
        }
        button.AddThemeStyleboxOverride("normal", Face(colours.Face, edge, 0f));
        button.AddThemeStyleboxOverride("hover", Face(colours.Hover, edge, 0f));
        button.AddThemeStyleboxOverride("pressed", Face(colours.Pressed, 2f, edge - 2f));
        button.AddThemeStyleboxOverride("hover_pressed", Face(colours.Pressed, 2f, edge - 2f));
        var disabled = Face(colours.Face.Darkened(0.15f), edge, 0f);
        disabled.BgColor = new Color(disabled.BgColor, 0.85f);
        button.AddThemeStyleboxOverride("disabled", disabled);
        button.AddThemeStyleboxOverride("focus", FocusRing(radius + 6, edge));
        button.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(height * 0.36f));
        button.AddThemeConstantOverride("outline_size", Mathf.Max(4, Mathf.RoundToInt(height * 0.09f)));
        button.AddThemeConstantOverride("icon_max_width", Mathf.RoundToInt(height * 0.52f));
        button.AddThemeConstantOverride("h_separation", Mathf.RoundToInt(height * 0.2f));
    }

    /// <summary>A round icon button: navy by default (the title screen's quit and about buttons).</summary>
    public static Button RoundIconButton(string icon, string tooltip, PillColours? colours = null)
    {
        var button = new Button
        {
            Icon = LoadIcon(icon),
            IconAlignment = HorizontalAlignment.Center,
            ExpandIcon = true,
            TooltipText = tooltip,
            CustomMinimumSize = new Vector2(64f, 64f),
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        foreach (var state in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color", "icon_focus_color" })
            button.AddThemeColorOverride(state, Colors.White);
        StylePill(button, colours ?? NavyPill, 64f);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            var box = (StyleBoxFlat)button.GetThemeStylebox(state);
            box.ContentMarginLeft = box.ContentMarginRight = 15f;
            box.ContentMarginTop = 15f + Mathf.Max(0f, -box.ExpandMarginTop);
            box.ContentMarginBottom = 15f;
        }
        button.AddThemeConstantOverride("icon_max_width", 34);
        AddHoverWobble(button);
        return button;
    }

    /// <summary>One of the white menu icons (assets/ui/menu/icons/), or null if missing.</summary>
    public static Texture2D? Icon(string name) => LoadIcon(name);

    private static Texture2D? LoadIcon(string name) => LoadTexture(MenuArt + "icons/" + name + ".png");

    private static readonly System.Collections.Generic.Dictionary<string, Texture2D?> Textures = new();

    /// <summary>
    /// A menu image, or null if the file isn't there. Normally the imported texture; if Godot hasn't
    /// imported the file yet (new art pulled in while the editor was closed, and the game started from
    /// Rider), it reads the image file itself so the menus still show it. Exported builds always have the
    /// imported one. Cached, so each file is read once.
    /// </summary>
    public static Texture2D? LoadTexture(string path)
    {
        if (Textures.TryGetValue(path, out var cached))
            return cached;

        Texture2D? texture = null;
        if (ResourceLoader.Exists(path))
        {
            texture = GD.Load<Texture2D>(path);
        }
        else if (FileAccess.FileExists(path))
        {
            GD.PushWarning($"{path} isn't imported yet (open the project in the Godot editor once); reading the file directly.");
            var image = Image.LoadFromFile(ProjectSettings.GlobalizePath(path));
            if (image != null && !image.IsEmpty())
                texture = ImageTexture.CreateFromImage(image);
        }

        Textures[path] = texture;
        return texture;
    }

    /// <summary>A smaller block button for sub-menus (Start game, Back, Restore defaults...).</summary>
    public static Button MenuButton(string text, string? tooltip = null, float width = 300f)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 60f),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            TooltipText = tooltip ?? "",
        };
        ApplyBlockStyle(button, edge: 6f, radius: 20, fontSize: 24);
        AddHoverWobble(button);
        return button;
    }

    private static void ApplyBlockStyle(Button button, float edge, int radius, int fontSize)
    {
        button.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        button.AddThemeStyleboxOverride("normal", Block(Yellow, edge, radius));
        button.AddThemeStyleboxOverride("hover", Block(YellowHover, edge, radius));
        button.AddThemeStyleboxOverride("pressed", Block(YellowPressed, 2f, radius, sunk: edge - 2f));
        button.AddThemeStyleboxOverride("hover_pressed", Block(YellowPressed, 2f, radius, sunk: edge - 2f));
        button.AddThemeStyleboxOverride("disabled", Block(DisabledFace, edge, radius, border: DisabledInk));
        button.AddThemeStyleboxOverride("focus", FocusRing(radius + 6, edge));
        if (DisplayFont is { } font)
            button.AddThemeFontOverride("font", font);
        button.AddThemeFontSizeOverride("font_size", fontSize);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            button.AddThemeColorOverride(state, Ink);
        button.AddThemeColorOverride("font_disabled_color", DisabledInk);
        // A soft white halo under the letters reads as a printed label.
        button.AddThemeColorOverride("font_outline_color", new Color(1f, 1f, 1f, 0.45f));
        button.AddThemeConstantOverride("outline_size", 6);
    }

    /// <summary>Grows and wobbles on hover (from the centre); settles back when the mouse leaves.</summary>
    public static void AddHoverWobble(Button button)
    {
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
    }

    // ---- style boxes ------------------------------------------------------------------------------

    /// <param name="edge">Height of the dark block edge under the button (its "thickness").</param>
    /// <param name="sunk">How far the face is pushed down when pressed (it sits on a thinner edge).</param>
    /// <param name="edgeColour">Colour of that edge (default: the border's).</param>
    public static StyleBoxFlat Block(Color face, float edge, int radius = 22, float sunk = 0f, Color? border = null,
        int borderWidth = 5, Color? edgeColour = null)
    {
        var ink = border ?? Ink;
        var box = new StyleBoxFlat
        {
            BgColor = face,
            BorderColor = ink,
            ShadowColor = edgeColour ?? ink,
            ShadowSize = 0,
            ShadowOffset = new Vector2(0f, edge),
            ExpandMarginTop = -sunk,
            ExpandMarginBottom = sunk,
            ContentMarginLeft = 14f,
            ContentMarginRight = 14f,
            ContentMarginTop = 6f + sunk,
            ContentMarginBottom = 6f - Mathf.Min(sunk, 6f),
            AntiAliasing = true,
        };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(radius);
        return box;
    }

    private static StyleBoxFlat FocusRing(int radius, float edge)
    {
        var ring = new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = Colors.White,
            ExpandMarginLeft = 7f,
            ExpandMarginTop = 7f,
            ExpandMarginRight = 7f,
            ExpandMarginBottom = 7f + edge,
        };
        ring.SetBorderWidthAll(4);
        ring.SetCornerRadiusAll(radius);
        return ring;
    }

    /// <summary>The cream content card: thick outline, rounded, sitting on a dark edge.</summary>
    private static StyleBoxFlat Card()
    {
        var card = Block(Cream, edge: 10f, radius: 30, borderWidth: 6);
        card.ContentMarginLeft = 36f;
        card.ContentMarginRight = 36f;
        card.ContentMarginTop = 26f;
        card.ContentMarginBottom = 30f;
        return card;
    }

    private static StyleBoxFlat Flat(Color face, int radius, int border = 3, Color? borderColour = null)
    {
        var box = new StyleBoxFlat { BgColor = face, BorderColor = borderColour ?? Ink, AntiAliasing = true };
        box.SetBorderWidthAll(border);
        box.SetCornerRadiusAll(radius);
        box.ContentMarginLeft = 12f;
        box.ContentMarginRight = 12f;
        box.ContentMarginTop = 4f;
        box.ContentMarginBottom = 4f;
        return box;
    }

    // ---- theme for everything else ---------------------------------------------------------------

    /// <summary>
    /// Styles the ordinary controls on the menu screens, so screens can keep using plain Godot controls:
    /// labels, buttons (incl. toggle buttons, where "pressed" = selected), drop-downs and their pop-ups,
    /// on/off switches, sliders, tabs, scroll bars, separators and tooltips.
    /// </summary>
    public static Theme CartoonTheme => _theme ??= BuildTheme();

    private static Theme BuildTheme()
    {
        var theme = new Theme { DefaultFontSize = 22 };
        if (BodyFont is { } body)
            theme.DefaultFont = body;

        theme.SetColor("font_color", "Label", Ink);

        // Buttons (step +/-, player count toggles, key bindings) and drop-downs.
        foreach (var type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, Block(Yellow, 5f, 16, borderWidth: 4));
            theme.SetStylebox("hover", type, Block(YellowHover, 5f, 16, borderWidth: 4));
            // Pressed doubles as "selected" for toggle buttons: orange and sunk.
            theme.SetStylebox("pressed", type, Block(Orange, 1f, 16, sunk: 4f, borderWidth: 4));
            theme.SetStylebox("hover_pressed", type, Block(Orange, 1f, 16, sunk: 4f, borderWidth: 4));
            theme.SetStylebox("disabled", type, Block(DisabledFace, 5f, 16, border: DisabledInk, borderWidth: 4));
            theme.SetStylebox("focus", type, FocusRing(20, 5f));
            foreach (var state in new[] { "font_color", "font_hover_color", "font_focus_color" })
                theme.SetColor(state, type, Ink);
            theme.SetColor("font_pressed_color", type, Cream);
            theme.SetColor("font_hover_pressed_color", type, Cream);
            theme.SetColor("font_disabled_color", type, DisabledInk);
            if (DisplayFont is { } display)
                theme.SetFont("font", type, display);
        }
        theme.SetIcon("arrow", "OptionButton", ArrowIcon());

        // Drop-down lists.
        var popup = Flat(Cream, 14, 4);
        popup.ContentMarginTop = 8f;
        popup.ContentMarginBottom = 8f;
        theme.SetStylebox("panel", "PopupMenu", popup);
        theme.SetStylebox("hover", "PopupMenu", Flat(YellowHover, 10, 0));
        theme.SetColor("font_color", "PopupMenu", Ink);
        theme.SetColor("font_hover_color", "PopupMenu", Ink);
        theme.SetConstant("v_separation", "PopupMenu", 8);

        // On/off switches: label in ink, a cartoon pill switch drawn in code.
        theme.SetStylebox("normal", "CheckButton", new StyleBoxEmpty());
        theme.SetStylebox("hover", "CheckButton", new StyleBoxEmpty());
        theme.SetStylebox("pressed", "CheckButton", new StyleBoxEmpty());
        theme.SetStylebox("hover_pressed", "CheckButton", new StyleBoxEmpty());
        theme.SetStylebox("focus", "CheckButton", new StyleBoxEmpty());
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" })
            theme.SetColor(state, "CheckButton", Ink);
        theme.SetIcon("checked", "CheckButton", SwitchIcon(on: true));
        theme.SetIcon("unchecked", "CheckButton", SwitchIcon(on: false));
        theme.SetIcon("checked_disabled", "CheckButton", SwitchIcon(on: true));
        theme.SetIcon("unchecked_disabled", "CheckButton", SwitchIcon(on: false));

        // Sliders: a cream groove with a yellow fill and a round yellow knob.
        var groove = Flat(Cream, 8, 3);
        groove.ContentMarginTop = 5f;
        groove.ContentMarginBottom = 5f;
        theme.SetStylebox("slider", "HSlider", groove);
        var fill = Flat(Yellow, 8, 3);
        fill.ContentMarginTop = 5f;
        fill.ContentMarginBottom = 5f;
        theme.SetStylebox("grabber_area", "HSlider", fill);
        theme.SetStylebox("grabber_area_highlight", "HSlider", fill);
        theme.SetIcon("grabber", "HSlider", KnobIcon(YellowPressed));
        theme.SetIcon("grabber_highlight", "HSlider", KnobIcon(YellowHover));

        // Tabs: yellow block for the open tab, pale blue for the others, on a white panel.
        var tabOpen = Flat(Yellow, 14, 4);
        tabOpen.CornerRadiusBottomLeft = 0;
        tabOpen.CornerRadiusBottomRight = 0;
        tabOpen.ContentMarginLeft = 22f;
        tabOpen.ContentMarginRight = 22f;
        tabOpen.ContentMarginTop = 8f;
        tabOpen.ContentMarginBottom = 8f;
        var tabClosed = (StyleBoxFlat)tabOpen.Duplicate();
        tabClosed.BgColor = new Color("#d6eefa");
        var tabHover = (StyleBoxFlat)tabOpen.Duplicate();
        tabHover.BgColor = YellowHover;
        theme.SetStylebox("tab_selected", "TabContainer", tabOpen);
        theme.SetStylebox("tab_unselected", "TabContainer", tabClosed);
        theme.SetStylebox("tab_hovered", "TabContainer", tabHover);
        theme.SetStylebox("tab_focus", "TabContainer", new StyleBoxEmpty());
        var tabPanel = Flat(Colors.White, 16, 4);
        tabPanel.CornerRadiusTopLeft = 0;
        theme.SetStylebox("panel", "TabContainer", tabPanel);
        foreach (var state in new[] { "font_selected_color", "font_unselected_color", "font_hovered_color" })
            theme.SetColor(state, "TabContainer", Ink);
        if (DisplayFont is { } tabFont)
            theme.SetFont("font", "TabContainer", tabFont);

        // Scroll bars.
        var track = Flat(new Color("#eef6fb"), 8, 0);
        track.ContentMarginLeft = 6f;
        track.ContentMarginRight = 6f;
        theme.SetStylebox("scroll", "VScrollBar", track);
        theme.SetStylebox("grabber", "VScrollBar", Flat(Yellow, 8, 3));
        theme.SetStylebox("grabber_highlight", "VScrollBar", Flat(YellowHover, 8, 3));
        theme.SetStylebox("grabber_pressed", "VScrollBar", Flat(YellowPressed, 8, 3));

        // Separators under section headings.
        var line = new StyleBoxLine { Color = new Color(Ink, 0.25f), Thickness = 3 };
        theme.SetStylebox("separator", "HSeparator", line);

        // Tooltips.
        theme.SetStylebox("panel", "TooltipPanel", Flat(Cream, 10, 3));
        theme.SetColor("font_color", "TooltipLabel", Ink);

        return theme;
    }

    /// <summary>A pill-shaped on/off switch (yellow with the knob right when on, pale when off).</summary>
    private static ImageTexture SwitchIcon(bool on)
    {
        const int w = 72, h = 38;
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var track = on ? Yellow : new Color("#d6dde2");
        float r = h / 2f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Distance from the pill's centre line, for an outline and soft edge.
                float cx = Mathf.Clamp(x + 0.5f, r, w - r);
                float d = new Vector2(x + 0.5f - cx, y + 0.5f - r).Length();
                var knobCentre = new Vector2(on ? w - r : r, r);
                float k = new Vector2(x + 0.5f, y + 0.5f).DistanceTo(knobCentre);
                Color c;
                if (d > r)
                    continue;
                if (d > r - 3.5f)
                    c = Ink;
                else if (k < r - 6f)
                    c = k > r - 9f ? Ink : Colors.White;
                else
                    c = track;
                c.A *= Mathf.Clamp(r - d, 0f, 1f); // anti-aliased rim
                image.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Chunky down-pointing triangle in ink, for drop-downs.</summary>
    private static ImageTexture ArrowIcon()
    {
        const int w = 20, h = 14;
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (int y = 0; y < h; y++)
        {
            float half = (w / 2f) * (1f - (y + 0.5f) / h);
            for (int x = 0; x < w; x++)
            {
                float edge = half - Mathf.Abs(x + 0.5f - w / 2f);
                if (edge <= 0f)
                    continue;
                var c = Ink;
                c.A = Mathf.Clamp(edge, 0f, 1f);
                image.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Round slider knob with a dark outline.</summary>
    private static ImageTexture KnobIcon(Color face)
    {
        const int size = 30;
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = new Vector2(x + 0.5f - r, y + 0.5f - r).Length();
                if (d > r)
                    continue;
                var c = d > r - 3.5f ? Ink : face;
                c.A *= Mathf.Clamp(r - d, 0f, 1f);
                image.SetPixel(x, y, c);
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    // ---- characters around the edges ---------------------------------------------------------------

    /// <summary>
    /// A posed chipmunk (assets/ui/menu/chipmunk_&lt;file&gt;.png) standing with its feet at
    /// <paramref name="feet"/> (fraction of the screen). It pops up after <paramref name="delay"/>, then
    /// sways and bobs; <paramref name="phase"/> puts it out of step with the others. Skipped if missing.
    /// </summary>
    public static void AddCharacter(Control screen, string file, Vector2 feet, float height, bool mirror,
        float phase = 0f, float delay = 0.2f)
    {
        string path = MenuArt + file + ".png";
        if (LoadTexture(path) is not { } texture)
            return;

        float width = height * texture.GetWidth() / texture.GetHeight();
        var character = new TextureRect
        {
            Texture = texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            FlipH = mirror,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            // Pivot at the feet, so it sways and squashes from the ground up.
            PivotOffset = new Vector2(width / 2f, height),
            Scale = Vector2.Zero,
        };
        screen.AddChild(character);
        Place(character, feet, new Vector2(width, height), alignTop: false);

        // Pop in; then idle, out of step with the others.
        var pop = character.CreateTween();
        pop.TweenInterval(delay);
        pop.TweenProperty(character, "scale", Vector2.One, 0.45)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        pop.TweenInterval(phase * 0.4);
        pop.TweenCallback(Callable.From(() => StartIdle(character)));
    }

    /// <summary>A gentle sway, and a little squash-and-stretch bounce on a different beat.</summary>
    public static void StartIdle(TextureRect character)
    {
        float sway = Mathf.DegToRad(2.5f);
        var idle = character.CreateTween().SetLoops();
        idle.TweenProperty(character, "rotation", sway, 1.1)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        idle.TweenProperty(character, "rotation", -sway, 1.1)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);

        var bounce = character.CreateTween().SetLoops();
        bounce.TweenProperty(character, "scale", new Vector2(1.03f, 0.97f), 0.5)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        bounce.TweenProperty(character, "scale", new Vector2(0.98f, 1.03f), 0.5)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        bounce.TweenProperty(character, "scale", Vector2.One, 0.4)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
    }

    /// <summary>
    /// Pins a control to a point given as a fraction of the screen: its top-centre there
    /// (<paramref name="alignTop"/>) or its bottom-centre (for characters standing on that point).
    /// </summary>
    public static void Place(Control control, Vector2 point, Vector2 size, bool alignTop)
    {
        control.AnchorLeft = point.X;
        control.AnchorRight = point.X;
        control.AnchorTop = point.Y;
        control.AnchorBottom = point.Y;
        control.OffsetLeft = -size.X / 2f;
        control.OffsetRight = size.X / 2f;
        control.OffsetTop = alignTop ? 0f : -size.Y;
        control.OffsetBottom = alignTop ? size.Y : 0f;
        control.GrowHorizontal = Control.GrowDirection.Both;
        control.GrowVertical = alignTop ? Control.GrowDirection.End : Control.GrowDirection.Begin;
    }
}
