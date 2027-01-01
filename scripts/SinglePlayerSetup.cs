using System;
using System.Collections.Generic;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// Shown between Single Player and the table: number of players up top; deck size and the same-rank
/// burn rule under a collapsed "advanced options" section (recommended values apply if left closed).
/// The deck starts at the recommended size for the player count and can only be raised, in steps
/// of the larger recommended decks (RuleSet.DeckOptions). Changing the player count resets it.
/// The burn rule defaults to the deck's copies per rank (Off, or 4 up to that), and resets with the deck.
/// Later: bot difficulty, house rules, etc. Shown in the single-parchment wooden frame (<see cref="MenuPanel"/>).
/// </summary>
public partial class SinglePlayerSetup : Control
{
    private const int DefaultPlayers = 3;

    private int _players = DefaultPlayers;
    private IReadOnlyList<DeckSpec> _deckOptions = Array.Empty<DeckSpec>();
    private int _deckIndex;
    private IReadOnlyList<int> _burnOptions = Array.Empty<int>();
    private int _burnIndex;

    private Label _playersSummary = null!;
    private Button _advancedToggle = null!;
    private VBoxContainer _advanced = null!;
    private Label _deckCount = null!;
    private Label _deckNote = null!;
    private Button _fewerCards = null!;
    private Button _moreCards = null!;
    private Label _burnValue = null!;
    private Label _burnNote = null!;
    private Button _shorterRun = null!;
    private Button _longerRun = null!;

    /// <summary>Raised with the chosen player count and rules when Start game is pressed.</summary>
    public event Action<int, RuleSet>? StartPressed;

    public event Action? BackPressed;

    private DeckSpec Deck => _deckOptions[_deckIndex];

    private int BurnRun => _burnOptions[_burnIndex];

    private RuleSet Rules => RuleSet.Default.WithDeck(Deck) with { SameRankBurnLength = BurnRun };

    private MenuPanel _panel = null!;
    private Button _start = null!;
    private Button _back = null!;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _panel = new MenuPanel(MenuPanel.Kind.Single, "Single Player", "cards");
        AddChild(_panel);
        _panel.ClosePressed += () => BackPressed?.Invoke();

        // The parchment scrolls if the advanced options don't fit.
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _panel.Content.AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 12);
        scroll.AddChild(column);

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
        MenuStyle.Colour(_playersSummary, MenuStyle.NoteColour);
        column.AddChild(_playersSummary);
        column.AddChild(MenuStyle.Gap(16f));

        // ---- advanced options (collapsed by default) ----
        _advancedToggle = MenuStyle.MenuButton("Show advanced options", width: 340f);
        _advancedToggle.AddThemeFontSizeOverride("font_size", 20);
        _advancedToggle.CustomMinimumSize = new Vector2(340f, 48f);
        _advancedToggle.Pressed += ToggleAdvanced;
        column.AddChild(_advancedToggle);

        _advanced = new VBoxContainer
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _advanced.AddThemeConstantOverride("separation", 12);
        column.AddChild(_advanced);
        _advanced.AddChild(MenuStyle.Gap(8f));

        // ---- deck ----
        _advanced.AddChild(MenuStyle.Caption("Cards in deck"));

        var deckRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        deckRow.AddThemeConstantOverride("separation", 12);
        _advanced.AddChild(deckRow);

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
        MenuStyle.Colour(_deckNote, MenuStyle.NoteColour);
        _advanced.AddChild(_deckNote);
        _advanced.AddChild(MenuStyle.Gap(16f));

        // ---- same-rank burn ----
        _advanced.AddChild(MenuStyle.Caption("Burn the pile on"));

        var burnRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        burnRow.AddThemeConstantOverride("separation", 12);
        _advanced.AddChild(burnRow);

        _shorterRun = StepButton("-");
        _shorterRun.Pressed += () => StepBurn(-1);
        burnRow.AddChild(_shorterRun);

        _burnValue = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(220f, 56f),
        };
        _burnValue.AddThemeFontSizeOverride("font_size", 32);
        burnRow.AddChild(_burnValue);

        _longerRun = StepButton("+");
        _longerRun.Pressed += () => StepBurn(+1);
        burnRow.AddChild(_longerRun);

        _burnNote = MenuStyle.Caption("", 18);
        MenuStyle.Colour(_burnNote, MenuStyle.NoteColour);
        _advanced.AddChild(_burnNote);

        _advanced.AddChild(MenuStyle.Gap(24f));

        // ---- start / back, under the frame ----
        _start = MenuStyle.PillButton("Start game", "play", MenuStyle.GoldPill);
        _start.Pressed += () => StartPressed?.Invoke(_players, Rules);
        _panel.BottomRight.AddChild(_start);

        _back = MenuStyle.PillButton("Back", "back", MenuStyle.NavyPill);
        _back.Pressed += () => BackPressed?.Invoke();
        _panel.BottomLeft.AddChild(_back);

        _panel.Resized += SizeBottomButtons;
        SizeBottomButtons();

        SetPlayers(_players);
        _start.GrabFocus();
    }

    private void SizeBottomButtons()
    {
        float h = _panel.BottomButtonHeight;
        MenuStyle.SizePillIn(_back, MenuStyle.NavyPill, new Vector2(h * 2.9f, h));
        MenuStyle.SizePillIn(_start, MenuStyle.GoldPill, new Vector2(h * 3.9f, h));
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

    private void ToggleAdvanced()
    {
        _advanced.Visible = !_advanced.Visible;
        _advancedToggle.Text = _advanced.Visible ? "Hide advanced options" : "Show advanced options";
    }

    private void StepDeck(int step)
    {
        _deckIndex = Math.Clamp(_deckIndex + step, 0, _deckOptions.Count - 1);
        RefreshDeck();
    }

    private void StepBurn(int step)
    {
        _burnIndex = Math.Clamp(_burnIndex + step, 0, _burnOptions.Count - 1);
        RefreshBurn();
    }

    private void RefreshDeck()
    {
        var deck = Deck;
        int extra = deck.Size - _deckOptions[0].Size;

        _deckCount.Text = deck.Size.ToString();
        _deckNote.Text = extra == 0 ? "(recommended)" : $"(+{extra} over recommended)";

        _fewerCards.Disabled = _deckIndex == 0;
        _moreCards.Disabled = _deckIndex == _deckOptions.Count - 1;

        // New deck: burn rule back to its recommended value (all copies of a rank in a row).
        _burnOptions = RuleSet.SameRankBurnOptions(deck);
        _burnIndex = _burnOptions.Count - 1;
        RefreshBurn();
    }

    private void RefreshBurn()
    {
        int run = BurnRun;
        bool recommended = _burnIndex == _burnOptions.Count - 1;

        _burnValue.Text = run == 0 ? "Off" : $"{run} of a kind";
        _burnNote.Text = run == 0
            ? "Only Burn cards clear the pile"
            : $"{run} of the same number in a row burns the pile" + (recommended ? "  (recommended)" : "");

        _shorterRun.Disabled = _burnIndex == 0;
        _longerRun.Disabled = recommended;
    }

    private static Button StepButton(string text)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(56f, 56f) };
        button.AddThemeFontSizeOverride("font_size", 32);
        return button;
    }
}
