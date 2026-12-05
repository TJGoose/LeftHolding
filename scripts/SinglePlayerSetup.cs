using System;
using System.Collections.Generic;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// Shown between Single Player and the table: number of players and deck size.
/// The deck starts at the recommended size for the player count and can only be raised, in steps
/// of the larger recommended decks (RuleSet.DeckOptions). Changing the player count resets it.
/// Later: bot difficulty, house rules, etc.
/// </summary>
public partial class SinglePlayerSetup : Control
{
    private const int DefaultPlayers = 3;

    private int _players = DefaultPlayers;
    private IReadOnlyList<DeckSpec> _deckOptions = Array.Empty<DeckSpec>();
    private int _deckIndex;

    private Label _playersSummary = null!;
    private Label _deckCount = null!;
    private Label _deckNote = null!;
    private Label _deckContents = null!;
    private Label _estimate = null!;
    private Button _fewerCards = null!;
    private Button _moreCards = null!;

    /// <summary>Raised with the chosen player count and deck when Start game is pressed.</summary>
    public event Action<int, DeckSpec>? StartPressed;

    public event Action? BackPressed;

    private DeckSpec Deck => _deckOptions[_deckIndex];

    public override void _Ready()
    {
        var column = MenuStyle.BuildScreen(this);

        column.AddChild(MenuStyle.Title("SINGLE PLAYER", 72));
        column.AddChild(MenuStyle.Gap(32f));

        // ---- players ----
        column.AddChild(MenuStyle.Caption("Players at the table"));

        // One toggle button per player count; a ButtonGroup keeps exactly one pressed.
        var playerRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        playerRow.AddThemeConstantOverride("separation", 8);
        column.AddChild(playerRow);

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
            playerRow.AddChild(option);
        }

        _playersSummary = MenuStyle.Caption("", 20);
        column.AddChild(_playersSummary);
        column.AddChild(MenuStyle.Gap(24f));

        // ---- deck ----
        column.AddChild(MenuStyle.Caption("Cards in deck"));

        var deckRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        deckRow.AddThemeConstantOverride("separation", 12);
        column.AddChild(deckRow);

        _fewerCards = StepButton("-");
        _fewerCards.Pressed += () => StepDeck(-1);
        deckRow.AddChild(_fewerCards);

        _deckCount = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(110f, 56f),
        };
        _deckCount.AddThemeFontSizeOverride("font_size", 40);
        deckRow.AddChild(_deckCount);

        _moreCards = StepButton("+");
        _moreCards.Pressed += () => StepDeck(+1);
        deckRow.AddChild(_moreCards);

        _deckNote = MenuStyle.Caption("", 20);
        column.AddChild(_deckNote);
        _deckContents = MenuStyle.Caption("", 18);
        column.AddChild(_deckContents);
        _estimate = MenuStyle.Caption("", 18);
        column.AddChild(_estimate);

        column.AddChild(MenuStyle.Gap(32f));

        // ---- start / back ----
        var start = MenuStyle.MenuButton("Start game");
        start.Pressed += () => StartPressed?.Invoke(_players, Deck);
        column.AddChild(start);

        var back = MenuStyle.MenuButton("Back");
        back.Pressed += () => BackPressed?.Invoke();
        column.AddChild(back);

        SetPlayers(_players);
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
        _playersSummary.Text = $"You and {bots} computer {(bots == 1 ? "opponent" : "opponents")}";

        // New player count: back to that count's recommended deck.
        _deckOptions = RuleSet.DeckOptions(players);
        _deckIndex = 0;
        RefreshDeck();
    }

    private void StepDeck(int step)
    {
        _deckIndex = Math.Clamp(_deckIndex + step, 0, _deckOptions.Count - 1);
        RefreshDeck();
    }

    private void RefreshDeck()
    {
        var deck = Deck;
        int extra = deck.Size - _deckOptions[0].Size;

        _deckCount.Text = deck.Size.ToString();
        _deckNote.Text = extra == 0 ? "(recommended)" : $"(+{extra} over recommended)";
        _deckContents.Text =
            $"Numbers 1-{deck.Ranks}, {deck.CopiesPerRank} of each  +  {deck.EachPower} of each power card";
        _estimate.Text = GameLengthEstimate.Describe(_players, deck);

        _fewerCards.Disabled = _deckIndex == 0;
        _moreCards.Disabled = _deckIndex == _deckOptions.Count - 1;
    }

    private static Button StepButton(string text)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(56f, 56f) };
        button.AddThemeFontSizeOverride("font_size", 32);
        return button;
    }
}
