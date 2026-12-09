using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Settings screen: General, Graphics and Audio tabs. Changes apply as soon as they're made and are
/// saved when leaving the screen (Back or Esc). "Restore defaults" resets the tab that's showing.
/// Built in code like the other menus; placeholder look until the art pass (UI-MENU).
/// </summary>
public partial class SettingsMenu : Control
{
    private const float LabelWidth = 380f;
    private const float ControlWidth = 360f;

    private static readonly Color HeadingColour = new(0.95f, 0.85f, 0.55f);
    private static readonly Color NoteColour = new(0.82f, 0.82f, 0.84f);

    private TabContainer _tabs = null!;
    private OptionButton? _windowSize;
    private Vector2I[] _windowSizes = Array.Empty<Vector2I>();

    private readonly Dictionary<string, Button> _bindButtons = new();
    private string? _capturing;

    public event Action? BackPressed;

    public override void _Ready()
    {
        Theme = new Theme { DefaultFontSize = 22 };

        var column = MenuStyle.BuildScreen(this);
        column.AddChild(MenuStyle.Title("SETTINGS", 72));
        column.AddChild(MenuStyle.Gap(12f));

        _tabs = new TabContainer { CustomMinimumSize = new Vector2(LabelWidth + ControlWidth + 120f, 540f) };
        _tabs.AddThemeFontSizeOverride("font_size", 24);
        column.AddChild(_tabs);
        BuildTabs();

        column.AddChild(MenuStyle.Gap(12f));

        var buttons = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        buttons.AddThemeConstantOverride("separation", 16);
        column.AddChild(buttons);

        var reset = MenuStyle.MenuButton("Restore defaults", "Reset the settings on this tab");
        reset.Pressed += RestoreDefaults;
        buttons.AddChild(reset);

        var back = MenuStyle.MenuButton("Back");
        back.Pressed += Leave;
        buttons.AddChild(back);

        back.GrabFocus();
    }

    // ---- tabs ---------------------------------------------------------------------------------

    private void BuildTabs()
    {
        int current = Math.Max(_tabs.CurrentTab, 0);
        foreach (var child in _tabs.GetChildren())
        {
            _tabs.RemoveChild(child);
            child.QueueFree();
        }

        _bindButtons.Clear();
        _capturing = null;

        BuildGeneral(Page("General"));
        BuildGraphics(Page("Graphics"));
        BuildAudio(Page("Audio"));

        _tabs.CurrentTab = Math.Min(current, _tabs.GetTabCount() - 1);
    }

    private void BuildGeneral(VBoxContainer page)
    {
        Heading(page, "Gameplay");
        Row(page, "Game speed", Options(
                new[] { "Relaxed", "Normal", "Fast" }, (int)GameSettings.Speed,
                i => GameSettings.Speed = (GameSpeed)i),
            "How long computer players take to think, and how quickly cards move.");
        Row(page, "Ask before leaving a game", Toggle(GameSettings.ConfirmQuit, on => GameSettings.ConfirmQuit = on),
            "Esc asks \"Are you sure?\" before going back to the main menu.");

        Heading(page, "Camera");
        Row(page, "Look sensitivity", Slider(0.25, 2.0, 0.05, GameSettings.LookSensitivity,
            v => $"{v:0.00}x", v => GameSettings.LookSensitivity = (float)v),
            "How far the view turns when you hold right mouse and drag.");
        Row(page, "Invert vertical look", Toggle(GameSettings.InvertLookY, on => GameSettings.InvertLookY = on));

        Heading(page, "On screen");
        Row(page, "Show game log", Toggle(GameSettings.ShowGameLog, on => GameSettings.ShowGameLog = on),
            "The running list of moves in the top-left corner.");
        Row(page, "Show controls reminder", Toggle(GameSettings.ShowControlsHint, on => GameSettings.ShowControlsHint = on));

        Heading(page, "Controls");
        foreach (var binding in InputActions.Rebindable)
        {
            var button = new Button { Text = InputActions.KeyName(binding.Action), TooltipText = "Click, then press a key. Esc cancels." };
            string action = binding.Action;
            button.Pressed += () => StartCapture(action);
            _bindButtons[action] = button;
            Row(page, binding.Label, button);
        }

        // Fixed controls, shown so the list is complete.
        Row(page, "Select / flip cards", FixedValue("Left click"));
        Row(page, "Look around", FixedValue("Hold right mouse"));
        Row(page, "Leave game", FixedValue("Esc"));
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
            Text = "There's no sound in the game yet. These levels are ready for when it arrives.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Modulate = NoteColour,
        };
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
        switch (_tabs.CurrentTab)
        {
            case 0:
                GameSettings.ResetGeneral();
                InputActions.ResetToDefaults();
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
        _tabs.AddChild(scroll);

        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            margin.AddThemeConstantOverride($"margin_{side}", 24);
        scroll.AddChild(margin);

        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 10);
        margin.AddChild(list);
        return list;
    }

    private static void Heading(VBoxContainer page, string text)
    {
        if (page.GetChildCount() > 0)
            page.AddChild(MenuStyle.Gap(8f));

        var label = new Label { Text = text.ToUpperInvariant(), Modulate = HeadingColour };
        label.AddThemeFontSizeOverride("font_size", 20);
        page.AddChild(label);
        page.AddChild(new HSeparator());
    }

    private static void Row(VBoxContainer page, string text, Control control, string? tooltip = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);

        var label = new Label
        {
            Text = text,
            CustomMinimumSize = new Vector2(LabelWidth, 0f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            TooltipText = tooltip ?? "",
            MouseFilter = MouseFilterEnum.Pass,
        };
        row.AddChild(label);

        control.CustomMinimumSize = new Vector2(ControlWidth, 44f);
        control.TooltipText = tooltip ?? control.TooltipText;
        row.AddChild(control);
        page.AddChild(row);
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

    private static Label FixedValue(string text) => new()
    {
        Text = text,
        VerticalAlignment = VerticalAlignment.Center,
        Modulate = NoteColour,
    };
}
