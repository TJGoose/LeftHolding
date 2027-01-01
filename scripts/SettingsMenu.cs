using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Settings screen: General, Graphics, Audio and Controls tabs, in the wooden frame (<see cref="MenuPanel"/>).
/// Changes apply as soon as they're made and are saved when leaving the screen (Back, the close button
/// or Esc). "Reset Defaults" resets the tab that's showing.
/// </summary>
public partial class SettingsMenu : Control
{
    private const float LabelWidth = 250f;
    private const float ControlWidth = 300f;
    private const float TabRoundness = 0.22f;

    private static readonly (string Title, string Icon)[] Tabs =
    {
        ("General", "gear"),
        ("Graphics", "monitor"),
        ("Audio", "speaker"),
        ("Controls", "keyboard"),
    };

    private MenuPanel _panel = null!;
    private Control _pageHost = null!;
    private readonly List<Control> _pages = new();
    private readonly List<Button> _tabButtons = new();
    private int _current;
    private Button _back = null!;
    private Button _reset = null!;
    private OptionButton? _windowSize;
    private Vector2I[] _windowSizes = Array.Empty<Vector2I>();

    private readonly Dictionary<string, Button> _bindButtons = new();
    private string? _capturing;

    public event Action? BackPressed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _panel = new MenuPanel(MenuPanel.Kind.Tabs, "Settings", "gear");
        AddChild(_panel);
        _panel.ClosePressed += Leave;

        _pageHost = new Control();
        _panel.Content.AddChild(_pageHost);

        for (int i = 0; i < Tabs.Length; i++)
        {
            int index = i;
            var tab = MenuStyle.PillButton(Tabs[i].Title, Tabs[i].Icon, MenuStyle.NavyPill);
            tab.Pressed += () => ShowPage(index);
            _panel.TabColumn!.AddChild(tab);
            _tabButtons.Add(tab);
        }
        _panel.TabColumn!.Resized += SizeTabs;

        _back = MenuStyle.PillButton("Back", "back", MenuStyle.NavyPill);
        _back.Pressed += Leave;
        _panel.BottomLeft.AddChild(_back);

        _reset = MenuStyle.PillButton("Reset Defaults", "reset", MenuStyle.GreenPill, "Reset the settings on this tab");
        _reset.Pressed += RestoreDefaults;
        _panel.BottomRight.AddChild(_reset);

        _panel.Resized += SizeBottomButtons;
        SizeBottomButtons();

        BuildTabs();
        _back.GrabFocus();
    }

    private void SizeTabs()
    {
        var column = _panel.TabColumn!.Size;
        var size = new Vector2(column.X, Mathf.Min(column.Y * 0.15f, 96f));
        for (int i = 0; i < _tabButtons.Count; i++)
        {
            var tab = _tabButtons[i];
            MenuStyle.SizePillIn(tab, i == _current ? MenuStyle.GoldPill : MenuStyle.NavyPill, size, TabRoundness);
            // Tabs are narrow: smaller lettering and side margins than a full pill, text to the left.
            tab.Alignment = HorizontalAlignment.Left;
            tab.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(size.Y * 0.32f));
            tab.AddThemeConstantOverride("icon_max_width", Mathf.RoundToInt(size.Y * 0.44f));
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
            {
                var box = (StyleBoxFlat)tab.GetThemeStylebox(state);
                box.ContentMarginLeft = size.Y * 0.24f;
                box.ContentMarginRight = size.Y * 0.18f;
            }
        }
    }

    private void SizeBottomButtons()
    {
        float h = _panel.BottomButtonHeight;
        MenuStyle.SizePillIn(_back, MenuStyle.NavyPill, new Vector2(h * 2.9f, h));
        MenuStyle.SizePillIn(_reset, MenuStyle.GreenPill, new Vector2(h * 4.3f, h));
    }

    private void ShowPage(int index)
    {
        _current = Math.Clamp(index, 0, _pages.Count - 1);
        for (int i = 0; i < _pages.Count; i++)
            _pages[i].Visible = i == _current;
        SizeTabs();
        StopCapture();
    }

    // ---- tabs ---------------------------------------------------------------------------------

    private void BuildTabs()
    {
        foreach (var page in _pages)
        {
            _pageHost.RemoveChild(page);
            page.QueueFree();
        }
        _pages.Clear();

        _bindButtons.Clear();
        _capturing = null;

        BuildGeneral(Page("General"));
        BuildGraphics(Page("Graphics"));
        BuildAudio(Page("Audio"));
        BuildControls(Page("Controls"));

        ShowPage(_current);
    }

    private void BuildGeneral(VBoxContainer page)
    {
        Heading(page, "Gameplay");
        Row(page, "Game speed", Options(
                new[] { "Relaxed", "Normal", "Fast" }, (int)GameSettings.Speed,
                i => GameSettings.Speed = (GameSpeed)i),
            "How long computer players take to think, and how quickly cards move.");

        Heading(page, "Camera");
        Row(page, "Look sensitivity", Slider(0.25, 2.0, 0.05, GameSettings.LookSensitivity,
            v => $"{v:0.00}x", v => GameSettings.LookSensitivity = (float)v),
            "How far the view turns when you hold right mouse and drag.");
        Row(page, "Invert vertical look", Toggle(GameSettings.InvertLookY, on => GameSettings.InvertLookY = on));

        Heading(page, "On screen");
        Row(page, "Show game log", Toggle(GameSettings.ShowGameLog, on => GameSettings.ShowGameLog = on),
            "The list of moves in the bottom-left corner (click its header to open it).");
        Row(page, "Show controls reminder", Toggle(GameSettings.ShowControlsHint, on => GameSettings.ShowControlsHint = on));

    }

    private void BuildControls(VBoxContainer page)
    {
        Heading(page, "Keys");
        foreach (var binding in InputActions.Rebindable)
        {
            var button = new Button { Text = InputActions.KeyName(binding.Action), TooltipText = "Click, then press a key. Esc cancels." };
            string action = binding.Action;
            button.Pressed += () => StartCapture(action);
            _bindButtons[action] = button;
            Row(page, binding.Label, button);
        }

        // Fixed controls, shown so the list is complete.
        Heading(page, "Mouse");
        Row(page, "Select / flip cards", FixedValue("Left click"));
        Row(page, "Look around", FixedValue("Hold right mouse"));
    }

    private void BuildGraphics(VBoxContainer page)
    {
        Heading(page, "Display");

        _windowSizes = AvailableWindowSizes();
        _windowSize = Options(
            _windowSizes.Select(s => $"{s.X} x {s.Y}").ToArray(),
            Array.IndexOf(_windowSizes, GameSettings.WindowSize),
            i =>
            {
                GameSettings.WindowSize = _windowSizes[i];
                GameSettings.ApplyDisplay();
            });
        _windowSize.Disabled = GameSettings.DisplayMode != DisplayMode.Windowed;

        Row(page, "Display mode", Options(
                new[] { "Windowed", "Borderless fullscreen", "Fullscreen" }, (int)GameSettings.DisplayMode,
                i =>
                {
                    GameSettings.DisplayMode = (DisplayMode)i;
                    GameSettings.ApplyDisplay();
                    if (_windowSize is not null)
                        _windowSize.Disabled = GameSettings.DisplayMode != DisplayMode.Windowed;
                }),
            "Borderless fullscreen switches apps faster; Fullscreen can have slightly lower input lag.");
        Row(page, "Window size", _windowSize, "Only used in Windowed mode.");
        Row(page, "V-Sync", Toggle(GameSettings.VSync, on =>
            {
                GameSettings.VSync = on;
                GameSettings.ApplyRendering();
            }),
            "Stops screen tearing. Turn off only if you want the lowest input lag.");
        Row(page, "Frame rate limit", Options(
            GameSettings.FrameRateLimits.Select(f => f == 0 ? "Unlimited" : $"{f} fps").ToArray(),
            Array.IndexOf(GameSettings.FrameRateLimits, GameSettings.MaxFps),
            i =>
            {
                GameSettings.MaxFps = GameSettings.FrameRateLimits[i];
                GameSettings.ApplyRendering();
            }),
            "A card game doesn't need hundreds of frames a second; a limit keeps laptops cool and quiet.");
        Row(page, "Interface size", Options(
            GameSettings.UiScales.Select(s => $"{s * 100:0}%").ToArray(),
            Array.IndexOf(GameSettings.UiScales, GameSettings.UiScale),
            i =>
            {
                GameSettings.UiScale = GameSettings.UiScales[i];
                GameSettings.ApplyRendering();
            }),
            "Scales menus, buttons and on-screen text.");

        Heading(page, "Quality");
        Row(page, "Render scale", Options(
            GameSettings.RenderScales.Select(s => $"{s * 100:0}%").ToArray(),
            Array.IndexOf(GameSettings.RenderScales, GameSettings.RenderScale),
            i =>
            {
                GameSettings.RenderScale = GameSettings.RenderScales[i];
                GameSettings.ApplyRendering();
            }),
            "Draws the 3D scene at a lower resolution and scales it up. Lower is faster but softer.");
        Row(page, "Anti-aliasing", Options(
            new[] { "Off", "FXAA (fast)", "MSAA 2x", "MSAA 4x" }, (int)GameSettings.AntiAliasing,
            i =>
            {
                GameSettings.AntiAliasing = (AntiAliasing)i;
                GameSettings.ApplyRendering();
            }),
            "Smooths jagged edges on cards and the table.");
        Row(page, "Shadows", Options(
            new[] { "Off", "Low", "High" }, (int)GameSettings.Shadows,
            i =>
            {
                GameSettings.Shadows = (ShadowQuality)i;
                GameSettings.ApplyRendering();
            }),
            "Shadows from the lamp over the table.");

        Heading(page, "View");
        Row(page, "Field of view", Slider(50, 90, 1, GameSettings.FieldOfView,
            v => $"{v:0}°", v => GameSettings.FieldOfView = (float)v),
            "How wide the seated view is. Wider shows more of the table; narrower feels closer.");
        Row(page, "Brightness", Slider(0.5, 1.5, 0.05, GameSettings.Brightness,
            v => $"{v * 100:0}%", v => GameSettings.Brightness = (float)v));
    }

    private static void BuildAudio(VBoxContainer page)
    {
        var note = new Label
        {
            Text = "The turret's sounds play as sound effects. Music and ambience are coming later.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        MenuStyle.Colour(note, MenuStyle.NoteColour);
        note.AddThemeFontSizeOverride("font_size", 18);
        page.AddChild(note);

        Heading(page, "Volume");
        VolumeRow(page, "Master", GameSettings.Buses.Master);
        VolumeRow(page, "Music", GameSettings.Buses.Music);
        VolumeRow(page, "Sound effects", GameSettings.Buses.Effects,
            "Cards being dealt, played and burned.");
        VolumeRow(page, "Ambience", GameSettings.Buses.Ambience, "The room around the table.");

        Heading(page, "Behaviour");
        Row(page, "Mute when in the background", Toggle(GameSettings.MuteWhenUnfocused, on =>
            {
                GameSettings.MuteWhenUnfocused = on;
                GameSettings.ApplyAudio();
            }),
            "Silences the game while you're in another window.");
    }

    private static void VolumeRow(VBoxContainer page, string label, string bus, string? tooltip = null) =>
        Row(page, label, Slider(0, 1, 0.01, GameSettings.GetVolume(bus),
            v => $"{v * 100:0}%", v => GameSettings.SetVolume(bus, (float)v)), tooltip);

    private static Vector2I[] AvailableWindowSizes()
    {
        var screen = DisplayServer.ScreenGetSize(DisplayServer.WindowGetCurrentScreen());
        var sizes = GameSettings.CommonWindowSizes.Where(s => s.X <= screen.X && s.Y <= screen.Y).ToList();
        if (!sizes.Contains(GameSettings.WindowSize))
            sizes.Add(GameSettings.WindowSize);
        return sizes.OrderBy(s => s.X * s.Y).ToArray();
    }

    // ---- key rebinding -----------------------------------------------------------------------

    private void StartCapture(string action)
    {
        StopCapture();
        _capturing = action;
        _bindButtons[action].Text = "Press a key...";
    }

    private void StopCapture()
    {
        _capturing = null;
        foreach (var (action, button) in _bindButtons)
            button.Text = InputActions.KeyName(action);
    }

    public override void _Input(InputEvent @event)
    {
        if (_capturing is null)
            return;

        if (@event is InputEventMouseButton { Pressed: true })
        {
            // Clicking anywhere else cancels.
            StopCapture();
            return;
        }

        if (@event is not InputEventKey { Pressed: true, Echo: false } key)
            return;

        GetViewport().SetInputAsHandled();
        // Esc is reserved for leaving menus and the game.
        if (key.PhysicalKeycode != Key.Escape)
        {
            InputActions.Bind(_capturing, key.PhysicalKeycode);
            GameSettings.NotifyChanged();
        }

        StopCapture();
    }

    // ---- leaving -------------------------------------------------------------------------------

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    private void RestoreDefaults()
    {
        switch (_current)
        {
            case 0:
                GameSettings.ResetGeneral();
                break;
            case 1:
                GameSettings.ResetGraphics();
                GameSettings.ApplyDisplay();
                GameSettings.ApplyRendering();
                break;
            case 2:
                GameSettings.ResetAudio();
                GameSettings.ApplyAudio();
                break;
            case 3:
                InputActions.ResetToDefaults();
                break;
        }

        GameSettings.NotifyChanged();
        BuildTabs();
    }

    private void Leave()
    {
        GameSettings.Save();
        BackPressed?.Invoke();
    }

    // ---- building blocks ---------------------------------------------------------------------

    private VBoxContainer Page(string title)
    {
        var scroll = new ScrollContainer { Name = title, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _pageHost.AddChild(scroll);
        scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _pages.Add(scroll);

        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", 14); // room for the scroll bar
        scroll.AddChild(margin);

        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 10);
        margin.AddChild(list);

        var heading = new Label { Text = title };
        MenuStyle.Colour(heading, PageTitleColour);
        if (MenuStyle.DisplayFont is { } font)
            heading.AddThemeFontOverride("font", font);
        heading.AddThemeFontSizeOverride("font_size", 36);
        list.AddChild(heading);
        return list;
    }

    private static readonly Color PageTitleColour = new("#5a2e12");
    private static readonly Color RowFace = new("#f9e6c4");
    private static readonly Color RowBorder = new("#e2c293");

    private static void Heading(VBoxContainer page, string text)
    {
        if (page.GetChildCount() > 1)
            page.AddChild(MenuStyle.Gap(8f));

        var label = new Label { Text = text.ToUpperInvariant() };
        MenuStyle.Colour(label, MenuStyle.HeadingColour);
        if (MenuStyle.DisplayFont is { } font)
            label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", 20);
        page.AddChild(label);
        page.AddChild(new HSeparator());
    }

    /// <summary>A setting: a light rounded strip with its name on the left and its control on the right.</summary>
    private static void Row(VBoxContainer page, string text, Control control, string? tooltip = null)
    {
        var strip = new PanelContainer { TooltipText = tooltip ?? "", MouseFilter = MouseFilterEnum.Pass };
        var box = new StyleBoxFlat { BgColor = RowFace, BorderColor = RowBorder, AntiAliasing = true };
        box.SetBorderWidthAll(3);
        box.SetCornerRadiusAll(14);
        box.ContentMarginLeft = 16f;
        box.ContentMarginRight = 12f;
        box.ContentMarginTop = 6f;
        box.ContentMarginBottom = 6f;
        strip.AddThemeStyleboxOverride("panel", box);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        strip.AddChild(row);

        var label = new Label
        {
            Text = text,
            CustomMinimumSize = new Vector2(LabelWidth, 0f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            TooltipText = tooltip ?? "",
            MouseFilter = MouseFilterEnum.Pass,
        };
        row.AddChild(label);

        control.CustomMinimumSize = new Vector2(ControlWidth, 44f);
        control.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        control.TooltipText = tooltip ?? control.TooltipText;
        row.AddChild(control);
        page.AddChild(strip);
    }

    /// <summary>Drop-down. Edits notify <see cref="GameSettings.Changed"/> after <paramref name="onSelected"/>.</summary>
    private static OptionButton Options(string[] items, int selected, Action<int> onSelected)
    {
        var options = new OptionButton();
        foreach (var item in items)
            options.AddItem(item);
        options.Selected = Math.Max(selected, 0);
        options.ItemSelected += index =>
        {
            onSelected((int)index);
            GameSettings.NotifyChanged();
        };
        return options;
    }

    private static CheckButton Toggle(bool on, Action<bool> onToggled)
    {
        var toggle = new CheckButton { ButtonPressed = on, Text = on ? "On" : "Off" };
        toggle.Toggled += pressed =>
        {
            toggle.Text = pressed ? "On" : "Off";
            onToggled(pressed);
            GameSettings.NotifyChanged();
        };
        return toggle;
    }

    private static Control Slider(double min, double max, double step, double value,
        Func<double, string> format, Action<double> onChanged)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);

        var slider = new HSlider
        {
            MinValue = min,
            MaxValue = max,
            Step = step,
            Value = value,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        var readout = new Label
        {
            Text = format(value),
            CustomMinimumSize = new Vector2(80f, 0f),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        slider.ValueChanged += v =>
        {
            readout.Text = format(v);
            onChanged(v);
            GameSettings.NotifyChanged();
        };

        row.AddChild(slider);
        row.AddChild(readout);
        return row;
    }

    private static Label FixedValue(string text)
    {
        var label = new Label { Text = text, VerticalAlignment = VerticalAlignment.Center };
        MenuStyle.Colour(label, MenuStyle.NoteColour);
        return label;
    }
}
