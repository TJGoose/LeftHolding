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

        _confirm = new Button { Text = "Confirm face-up cards" };
        _confirm.Pressed += () => ConfirmPressed?.Invoke();
        buttons.AddChild(_confirm);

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
