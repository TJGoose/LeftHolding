using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>Bare-bones debug HUD. Real UI comes with the art pass.</summary>
public partial class Hud : CanvasLayer
{
    private Label _status = null!;
    private Label _hint = null!;
    private Label _error = null!;
    private RichTextLabel _log = null!;
    private HBoxContainer _playRow = null!;
    private Button _play = null!;
    private Button _pickUp = null!;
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

        _log = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(460f, 240f),
            ScrollFollowing = true,
            BbcodeEnabled = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(_log);

        panel.AddChild(new Label { Text = "Left click: select / flip cards.  Space: raise / lower hand.  Right drag: look around.  Esc: quit." });

        // These stand on their own under the player's hand (same spot; only one shows at a time).
        // Positioned by GameDirector.
        _confirm = CreateHandButton("Confirm face-up cards");
        _confirm.Pressed += () => ConfirmPressed?.Invoke();
        _confirm.Visible = false;
        AddChild(_confirm);

        // During play: Play selected and Pick up pile side by side.
        _playRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _playRow.AddThemeConstantOverride("separation", 16);
        AddChild(_playRow);

        _play = CreateHandButton("Play selected");
        _play.Pressed += () => PlayPressed?.Invoke();
        _playRow.AddChild(_play);

        _pickUp = CreateHandButton("Pick up pile");
        _pickUp.Pressed += () => PickUpPressed?.Invoke();
        _playRow.AddChild(_pickUp);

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

    public void SetHint(string text) => _hint.Text = text;

    public void ShowError(string text) => _error.Text = text;

    public void ClearError() => _error.Text = "";

    public void Log(string line) => _log.AppendText(line + "\n");

    public void ClearLog() => _log.Clear();

    /// <param name="play">Play selected is clickable.</param>
    /// <param name="pickUp">Pick up pile is clickable.</param>
    /// <param name="showPlay">Play selected and Pick up pile are shown under the hand.</param>
    /// <param name="showGameOver">Play again and Main menu are shown under the hand.</param>
    public void SetButtons(bool play, bool pickUp, bool showPlay, bool confirm, bool showConfirm, bool showGameOver)
    {
        _gameOverRow.Visible = showGameOver;
        _play.Disabled = !play;
        _pickUp.Disabled = !pickUp;
        _playRow.Visible = showPlay && !showConfirm;
        _confirm.Disabled = !confirm;
        _confirm.Visible = showConfirm;
    }
}
