using System;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// Shown between Single Player and the table. Currently: number of players.
/// Later: bot difficulty, house rules, etc.
/// </summary>
public partial class SinglePlayerSetup : Control
{
    private const int DefaultPlayers = 3;

    private int _players = DefaultPlayers;
    private Label _summary = null!;

    /// <summary>Raised with the chosen player count when Start game is pressed.</summary>
    public event Action<int>? StartPressed;

    public event Action? BackPressed;

    public override void _Ready()
    {
        var column = MenuStyle.BuildScreen(this);

        column.AddChild(MenuStyle.Title("SINGLE PLAYER", 72));
        column.AddChild(MenuStyle.Gap(40f));

        column.AddChild(MenuStyle.Caption("Players at the table"));

        // One toggle button per player count; a ButtonGroup keeps exactly one pressed.
        var row = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        row.AddThemeConstantOverride("separation", 8);
        column.AddChild(row);

        var group = new ButtonGroup();
        for (int count = RuleSet.MinPlayers; count <= RuleSet.MaxPlayers; count++)
        {
            int players = count;
            var option = new Button
            {
                Text = players.ToString(),
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = players == _players,
                CustomMinimumSize = new Vector2(64f, 56f),
            };
            option.AddThemeFontSizeOverride("font_size", 28);
            option.Pressed += () => SetPlayers(players);
            row.AddChild(option);
        }

        _summary = MenuStyle.Caption("", 20);
        column.AddChild(_summary);
        SetPlayers(_players);

        column.AddChild(MenuStyle.Gap(40f));

        var start = MenuStyle.MenuButton("Start game");
        start.Pressed += () => StartPressed?.Invoke(_players);
        column.AddChild(start);

        var back = MenuStyle.MenuButton("Back");
        back.Pressed += () => BackPressed?.Invoke();
        column.AddChild(back);

        start.GrabFocus();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            BackPressed?.Invoke();
        }
    }

    private void SetPlayers(int players)
    {
        _players = players;
        int bots = players - 1;
        _summary.Text = $"You and {bots} computer {(bots == 1 ? "opponent" : "opponents")}";
    }
}
