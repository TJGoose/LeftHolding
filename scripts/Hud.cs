using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>Bare-bones debug HUD. Real UI comes with the art pass.</summary>
public partial class Hud : CanvasLayer
{
    private Label _status = null!;
    private Label _hint = null!;
    private Label _error = null!;
    private GameLogPanel _logPanel = null!;
    private Label _controls = null!;
    private HBoxContainer _playRow = null!;
    private Button _play = null!;
    private Button _pickUp = null!;
    private Tween? _pickUpPulse;
    private PowerPopup _powerPopup = null!;
    private ColorRect _whiteFlash = null!;
    private TextureRect _splatter = null!;
    private Tween? _splatterTween;
    private Button _confirm = null!;
    private HBoxContainer _gameOverRow = null!;

    public event Action? PlayPressed;
    public event Action? PickUpPressed;
    public event Action? ConfirmPressed;
    public event Action? PlayAgainPressed;
    public event Action? MainMenuPressed;

    public override void _Ready()
    {
        var panel = new VBoxContainer { Position = new Vector2(16f, 16f), MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddThemeConstantOverride("separation", 6);
        AddChild(panel);

        _status = new Label();
        _hint = new Label();
        _error = new Label { Modulate = new Color(1f, 0.45f, 0.4f) };
        panel.AddChild(_status);
        panel.AddChild(_hint);
        panel.AddChild(_error);

        _controls = new Label();
        panel.AddChild(_controls);

        // Game log: collapsible panel in the bottom-left corner, closed by default.
        _logPanel = new GameLogPanel();
        AddChild(_logPanel);

        // These stand on their own under the player's hand (same spot; only one shows at a time).
        // Positioned by GameDirector.
        _confirm = CreateHandButton("Confirm face-up cards");
        _confirm.Pressed += () => ConfirmPressed?.Invoke();
        _confirm.Visible = false;
        AddChild(_confirm);

        // During play: Play selected under the hand.
        _playRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _playRow.AddThemeConstantOverride("separation", 16);
        AddChild(_playRow);

        _play = CreateHandButton("Play selected");
        _play.Pressed += () => PlayPressed?.Invoke();
        _playRow.AddChild(_play);

        _powerPopup = new PowerPopup();
        AddChild(_powerPopup);

        // Pick up pile only appears when you have to: big, centre screen, pulsing red.
        _pickUp = CreatePickUpButton();
        _pickUp.Pressed += () => PickUpPressed?.Invoke();
        AddChild(_pickUp);
        CentreOnScreen(_pickUp, _pickUp.CustomMinimumSize);

        // After the game: Play again and Main menu.
        _gameOverRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _gameOverRow.AddThemeConstantOverride("separation", 16);
        AddChild(_gameOverRow);

        var playAgain = CreateHandButton("Play again");
        playAgain.Disabled = false;
        playAgain.Pressed += () => PlayAgainPressed?.Invoke();
        _gameOverRow.AddChild(playAgain);

        var mainMenu = CreateHandButton("Main menu");
        mainMenu.Disabled = false;
        mainMenu.Pressed += () => MainMenuPressed?.Invoke();
        _gameOverRow.AddChild(mainMenu);

        // Full-screen overlays for the turret's shot; added last so they cover everything.
        _splatter = new TextureRect
        {
            Texture = ResourceLoader.Exists(AssetManifest.SplatterTexture)
                ? GD.Load<Texture2D>(AssetManifest.SplatterTexture)
                : null,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            Modulate = new Color(1f, 1f, 1f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(_splatter);
        _splatter.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _whiteFlash = Overlay(Colors.White);

        ApplySettings();
        GameSettings.Changed += ApplySettings;
    }

    public override void _ExitTree() => GameSettings.Changed -= ApplySettings;

    /// <summary>Bright flash for the shot.</summary>
    public void FlashWhite()
    {
        var tween = CreateTween();
        tween.TweenProperty(_whiteFlash, "modulate:a", 0.9f, 0.05);
        tween.TweenProperty(_whiteFlash, "modulate:a", 0f, 0.6);
    }

    /// <summary>
    /// You were shot: red cartoon splatter (UI-SPLATTER) slaps onto the screen, slides down as it
    /// drips, then fades. Takes about 3.5 s. Without the texture, a plain red flash.
    /// </summary>
    public void Splatter()
    {
        if (_splatter.Texture is null)
        {
            var red = Overlay(new Color(0.8f, 0.05f, 0.1f));
            var flash = CreateTween();
            flash.TweenProperty(red, "modulate:a", 0.85f, 0.05);
            flash.TweenInterval(1.0);
            flash.TweenProperty(red, "modulate:a", 0f, 1.5);
            flash.TweenCallback(Callable.From(red.QueueFree));
            return;
        }

        var size = GetViewport().GetVisibleRect().Size;
        _splatter.PivotOffset = size / 2f;
        _splatter.Position = Vector2.Zero;
        _splatter.Scale = new Vector2(1.12f, 1.12f);
        _splatter.Modulate = Colors.White;

        _splatterTween?.Kill();
        var tween = _splatterTween = CreateTween().SetParallel();
        // Splat: lands slightly big and settles.
        tween.TweenProperty(_splatter, "scale", Vector2.One, 0.18)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        // Drips: the whole splat slides slowly down the screen...
        tween.TweenProperty(_splatter, "position:y", size.Y * 0.08f, 3.4)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        // ...and fades after a moment.
        tween.TweenProperty(_splatter, "modulate:a", 0f, 1.8).SetDelay(1.6);
    }

    /// <summary>Removes any splatter still on screen (new game).</summary>
    public void ClearSplatter()
    {
        _splatterTween?.Kill();
        _splatter.Modulate = new Color(1f, 1f, 1f, 0f);
        _splatter.Position = Vector2.Zero;
        _splatter.Scale = Vector2.One;
    }

    private ColorRect Overlay(Color colour)
    {
        var rect = new ColorRect
        {
            Color = colour,
            Modulate = new Color(1f, 1f, 1f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        AddChild(rect);
        rect.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return rect;
    }

    /// <summary>Game log / controls reminder visibility, and key names in the reminder.</summary>
    private void ApplySettings()
    {
        _logPanel.Visible = GameSettings.ShowGameLog;
        _controls.Visible = GameSettings.ShowControlsHint;
        _controls.Text =
            $"Left click: select / flip cards.  {InputActions.KeyName(InputActions.ToggleHand)}: raise / lower hand.  " +
            $"{InputActions.KeyName(InputActions.ToggleOverhead)}: overhead view.  Right drag: look around.  Esc: quit.";
    }

    /// <summary>
    /// Centres the under-hand buttons (Confirm, or Play selected + Pick up pile) horizontally on
    /// <paramref name="screenPoint"/>, with their top edge there.
    /// </summary>
    public void PlaceHandButtons(Vector2 screenPoint)
    {
        Place(_confirm, screenPoint);
        Place(_playRow, screenPoint);
        Place(_gameOverRow, screenPoint);
    }

    private void Place(Control control, Vector2 screenPoint)
    {
        var viewport = GetViewport().GetVisibleRect().Size;
        var size = control.Size;
        float x = Mathf.Clamp(screenPoint.X - size.X / 2f, 8f, viewport.X - size.X - 8f);
        float y = Mathf.Clamp(screenPoint.Y, 8f, viewport.Y - size.Y - 8f);
        control.Position = new Vector2(x, y);
    }

    /// <summary>Greyed out while disabled; bright once the click is allowed.</summary>
    private static Button CreateHandButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(300f, 52f),
            Disabled = true,
            // No keyboard focus, so Space toggles the hand instead of re-pressing the last button clicked.
            FocusMode = Control.FocusModeEnum.None,
        };
        button.AddThemeFontSizeOverride("font_size", 22);

        var bright = new Color(0.98f, 0.78f, 0.25f);
        button.AddThemeStyleboxOverride("normal", Box(bright));
        button.AddThemeStyleboxOverride("hover", Box(bright.Lightened(0.2f)));
        button.AddThemeStyleboxOverride("pressed", Box(bright.Darkened(0.15f)));
        button.AddThemeStyleboxOverride("focus", Box(bright, border: Colors.White));
        button.AddThemeStyleboxOverride("disabled", Box(new Color(0.35f, 0.35f, 0.36f, 0.85f)));

        var dark = new Color(0.1f, 0.1f, 0.1f);
        button.AddThemeColorOverride("font_color", dark);
        button.AddThemeColorOverride("font_hover_color", dark);
        button.AddThemeColorOverride("font_pressed_color", dark);
        button.AddThemeColorOverride("font_focus_color", dark);
        button.AddThemeColorOverride("font_disabled_color", new Color(0.6f, 0.6f, 0.6f));
        return button;
    }

    /// <summary>
    /// Pins a control's centre to the screen centre at a fixed size. Offsets are set explicitly and it
    /// grows in both directions, so it stays centred even before Godot has computed its size
    /// (a plain Center preset on a not-yet-sized control leaves its top-left corner at the centre).
    /// Pivot is the middle so scale animations grow evenly.
    /// </summary>
    private static void CentreOnScreen(Control control, Vector2 size)
    {
        control.AnchorLeft = 0.5f;
        control.AnchorRight = 0.5f;
        control.AnchorTop = 0.5f;
        control.AnchorBottom = 0.5f;
        control.OffsetLeft = -size.X / 2f;
        control.OffsetRight = size.X / 2f;
        control.OffsetTop = -size.Y / 2f;
        control.OffsetBottom = size.Y / 2f;
        control.GrowHorizontal = Control.GrowDirection.Both;
        control.GrowVertical = Control.GrowDirection.Both;
        control.PivotOffset = size / 2f;
    }

    private void SetPickUpVisible(bool visible)
    {
        if (_pickUp.Visible == visible)
            return;

        _pickUp.Visible = visible;
        _pickUpPulse?.Kill();
        _pickUpPulse = null;
        _pickUp.Scale = Vector2.One;
        _pickUp.Modulate = Colors.White;

        if (!visible)
            return;

        // Gentle grow-and-brighten pulse, looping until hidden.
        const double half = 0.45;
        _pickUpPulse = CreateTween().SetLoops();
        _pickUpPulse.TweenProperty(_pickUp, "scale", new Vector2(1.08f, 1.08f), half)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _pickUpPulse.Parallel().TweenProperty(_pickUp, "modulate", new Color(1.35f, 1.15f, 1.15f), half);
        _pickUpPulse.TweenProperty(_pickUp, "scale", Vector2.One, half)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _pickUpPulse.Parallel().TweenProperty(_pickUp, "modulate", Colors.White, half);
    }

    private static Button CreatePickUpButton()
    {
        var button = new Button
        {
            Text = "PICK UP PILE",
            CustomMinimumSize = new Vector2(480f, 120f),
            FocusMode = Control.FocusModeEnum.None,
            Visible = false,
        };
        button.AddThemeFontSizeOverride("font_size", 48);

        var red = new Color(0.82f, 0.12f, 0.1f);
        button.AddThemeStyleboxOverride("normal", Box(red, border: new Color(1f, 0.75f, 0.7f)));
        button.AddThemeStyleboxOverride("hover", Box(red.Lightened(0.15f), border: Colors.White));
        button.AddThemeStyleboxOverride("pressed", Box(red.Darkened(0.2f), border: Colors.White));

        foreach (var name in new[] { "font_color", "font_hover_color", "font_pressed_color" })
            button.AddThemeColorOverride(name, Colors.White);
        button.AddThemeConstantOverride("outline_size", 6);
        button.AddThemeColorOverride("font_outline_color", new Color(0.3f, 0f, 0f));
        return button;
    }

    private static StyleBoxFlat Box(Color fill, Color? border = null)
    {
        var box = new StyleBoxFlat { BgColor = fill };
        box.SetCornerRadiusAll(8);
        box.SetContentMarginAll(10f);
        if (border is { } colour)
        {
            box.BorderColor = colour;
            box.SetBorderWidthAll(2);
        }

        return box;
    }

    public void SetStatus(string text) => _status.Text = text;

    /// <summary>Queues a centre-screen notice for a power card effect; each shows in turn and fades by itself.</summary>
    public void ShowPowerPopup(string title, string detail, Color? accent = null) => _powerPopup.Pop(title, detail, accent);

    public void ClearPowerPopups() => _powerPopup.Clear();

    /// <summary>Seconds until the showing/queued power popups have all been readable long enough.</summary>
    public double PowerPopupSecondsUntilRead => _powerPopup.SecondsUntilRead;

    public void SetHint(string text) => _hint.Text = text;

    public void ShowError(string text) => _error.Text = text;

    public void ClearError() => _error.Text = "";

    public void Log(string line) => _logPanel.Append(line);

    public void ClearLog() => _logPanel.Clear();

    /// <param name="play">Play selected is clickable.</param>
    /// <param name="pickUp">Pick up pile is clickable.</param>
    /// <param name="showPlay">Play selected and Pick up pile are shown under the hand.</param>
    /// <param name="showGameOver">Play again and Main menu are shown under the hand.</param>
    public void SetButtons(bool play, bool pickUp, bool showPlay, bool confirm, bool showConfirm, bool showGameOver)
    {
        _gameOverRow.Visible = showGameOver;
        _play.Disabled = !play;
        SetPickUpVisible(pickUp && showPlay && !showConfirm);
        _playRow.Visible = showPlay && !showConfirm;
        _confirm.Disabled = !confirm;
        _confirm.Visible = showConfirm;
    }
}
