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
    private Button _play = null!;
    private Button _pickUp = null!;
    private Button _confirm = null!;
    private SpinBox _players = null!;

    public event Action? PlayPressed;
    public event Action? PickUpPressed;
    public event Action? ConfirmPressed;
    public event Action<int>? NewGamePressed;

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

        var buttons = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        panel.AddChild(buttons);

        _play = new Button { Text = "Play selected" };
        _play.Pressed += () => PlayPressed?.Invoke();
        buttons.AddChild(_play);

        _pickUp = new Button { Text = "Pick up pile" };
        _pickUp.Pressed += () => PickUpPressed?.Invoke();
        buttons.AddChild(_pickUp);


        buttons.AddChild(new Label { Text = "   Players:" });
        _players = new SpinBox { MinValue = 2, MaxValue = 6, Value = 3 };
        buttons.AddChild(_players);

        var newGame = new Button { Text = "New game" };
        newGame.Pressed += () => NewGamePressed?.Invoke((int)_players.Value);
        buttons.AddChild(newGame);

        _log = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(460f, 240f),
            ScrollFollowing = true,
            BbcodeEnabled = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        panel.AddChild(_log);

        panel.AddChild(new Label { Text = "Left click: select / flip cards.  Right drag: look around." });

        // Stands on its own under the player's hand during setup; positioned by GameDirector.
        _confirm = CreateConfirmButton();
        _confirm.Pressed += () => ConfirmPressed?.Invoke();
        AddChild(_confirm);
    }

    /// <summary>Centres the confirm button horizontally on <paramref name="screenPoint"/>, with its top edge there.</summary>
    public void PlaceConfirmButton(Vector2 screenPoint)
    {
        var viewport = GetViewport().GetVisibleRect().Size;
        var size = _confirm.Size;
        float x = Mathf.Clamp(screenPoint.X - size.X / 2f, 8f, viewport.X - size.X - 8f);
        float y = Mathf.Clamp(screenPoint.Y, 8f, viewport.Y - size.Y - 8f);
        _confirm.Position = new Vector2(x, y);
    }

    /// <summary>Greyed out while disabled; bright once the click is allowed.</summary>
    private static Button CreateConfirmButton()
    {
        var button = new Button
        {
            Text = "Confirm face-up cards",
            CustomMinimumSize = new Vector2(300f, 52f),
            Disabled = true,
            Visible = false,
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

    public void SetButtons(bool play, bool pickUp, bool confirm, bool showConfirm)
    {
        _play.Disabled = !play;
        _pickUp.Disabled = !pickUp;
        _confirm.Disabled = !confirm;
        _confirm.Visible = showConfirm;
        _play.Visible = !showConfirm;
        _pickUp.Visible = !showConfirm;
    }
}
