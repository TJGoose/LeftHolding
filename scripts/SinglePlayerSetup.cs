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

    private static readonly Color CaptionInk = new("#4a2810");
    private static readonly Color BoxFace = new("#f9e6c4");
    private static readonly Color BoxBorder = new("#e2c293");
    private static readonly Color ValueFace = new("#fff6e3");
    private static readonly Color ValueBorder = new("#c9a46e");

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _panel = new MenuPanel(MenuPanel.Kind.Portrait, "Single Player", "cards");
        AddChild(_panel);
        _panel.ClosePressed += () => BackPressed?.Invoke();

        // The parchment: the options (scrolling if the advanced ones don't fit), then Start game and Back.
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 10);
        _panel.Content.AddChild(page);

        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        page.AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(column);

        // ---- players ----
        column.AddChild(Caption("Players at the table", 28));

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
                CustomMinimumSize = new Vector2(64f, 54f),
            };
            option.AddThemeFontSizeOverride("font_size", 28);
            option.Pressed += () => SetPlayers(players);
            playerRow.AddChild(option);
        }

        _playersSummary = MenuStyle.Caption("", 20);
        MenuStyle.Colour(_playersSummary, MenuStyle.NoteColour);
        column.AddChild(_playersSummary);

        // ---- advanced options (collapsed by default) ----
        _advancedToggle = MenuStyle.MenuButton("Show advanced options", width: 400f);
        _advancedToggle.AddThemeFontSizeOverride("font_size", 20);
        _advancedToggle.CustomMinimumSize = new Vector2(400f, 48f);
        _advancedToggle.Icon = MenuStyle.Icon("chevron_down");
        _advancedToggle.IconAlignment = HorizontalAlignment.Right;
        _advancedToggle.ExpandIcon = true;
        _advancedToggle.AddThemeConstantOverride("icon_max_width", 20);
        foreach (var state in new[] { "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color", "icon_focus_color" })
            _advancedToggle.AddThemeColorOverride(state, MenuStyle.Ink);
        _advancedToggle.Pressed += ToggleAdvanced;
        column.AddChild(_advancedToggle);

        _advanced = new VBoxContainer
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _advanced.AddThemeConstantOverride("separation", 10);
        column.AddChild(_advanced);

        // ---- deck ----
        var deckBox = Section(_advanced, "Cards in deck");
        var deckRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        deckRow.AddThemeConstantOverride("separation", 12);
        deckBox.AddChild(deckRow);

        _fewerCards = StepButton("-");
        _fewerCards.Pressed += () => StepDeck(-1);
        deckRow.AddChild(_fewerCards);
        _deckCount = ValueLabel(150f, 36);
        deckRow.AddChild(Boxed(_deckCount));
        _moreCards = StepButton("+");
        _moreCards.Pressed += () => StepDeck(+1);
        deckRow.AddChild(_moreCards);

        _deckNote = MenuStyle.Caption("", 18);
        MenuStyle.Colour(_deckNote, MenuStyle.NoteColour);
        deckBox.AddChild(_deckNote);

        // ---- same-rank burn ----
        var burnBox = Section(_advanced, "Burn the pile on");
        var burnRow = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        burnRow.AddThemeConstantOverride("separation", 12);
        burnBox.AddChild(burnRow);

        _shorterRun = StepButton("-");
        _shorterRun.Pressed += () => StepBurn(-1);
        burnRow.AddChild(_shorterRun);
        _burnValue = ValueLabel(250f, 30);
        burnRow.AddChild(Boxed(_burnValue));
        _longerRun = StepButton("+");
        _longerRun.Pressed += () => StepBurn(+1);
        burnRow.AddChild(_longerRun);

        // Wraps onto a second line if it must: it needs the box's full width, or it wraps after every letter.
        _burnNote = MenuStyle.Caption("", 17);
        _burnNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _burnNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MenuStyle.Colour(_burnNote, MenuStyle.NoteColour);
        burnBox.AddChild(_burnNote);

        // ---- start / back, always in view at the bottom of the parchment ----
        _start = MenuStyle.PillButton("Start game", "play", MenuStyle.GoldPill);
        _start.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _start.Pressed += () => StartPressed?.Invoke(_players, Rules);
        page.AddChild(_start);

        _back = MenuStyle.PillButton("Back", "back", MenuStyle.NavyPill);
        _back.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _back.Pressed += () => BackPressed?.Invoke();
        page.AddChild(_back);

        _panel.Content.Resized += SizeButtons;
        SizeButtons();

        SetPlayers(_players);
        _start.GrabFocus();
    }

    /// <summary>Start game and Back: three-quarters of the parchment wide.</summary>
    private void SizeButtons()
    {
        float width = Mathf.Max(_panel.Content.Size.X * 0.75f, 300f);
        MenuStyle.SizePillIn(_start, MenuStyle.GoldPill, new Vector2(width, 64f));
        MenuStyle.SizePillIn(_back, MenuStyle.NavyPill, new Vector2(width, 56f));
    }

    private static Label Caption(string text, int size)
    {
        var label = MenuStyle.Caption(text, size);
        MenuStyle.Colour(label, CaptionInk);
        return label;
    }

    /// <summary>A light rounded box on the parchment, holding one option, with its caption on top.</summary>
    private static VBoxContainer Section(VBoxContainer parent, string caption)
    {
        var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var style = new StyleBoxFlat { BgColor = BoxFace, BorderColor = BoxBorder, AntiAliasing = true };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(18);
        style.ContentMarginLeft = style.ContentMarginRight = 14f;
        style.ContentMarginTop = 8f;
        style.ContentMarginBottom = 10f;
        box.AddThemeStyleboxOverride("panel", style);
        parent.AddChild(box);

        var inner = new VBoxContainer();
        inner.AddThemeConstantOverride("separation", 6);
        box.AddChild(inner);
        inner.AddChild(Caption(caption, 24));
        return inner;
    }

    private static Label ValueLabel(float width, int fontSize)
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(width, 0f),
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        MenuStyle.Colour(label, MenuStyle.Ink);
        return label;
    }

    /// <summary>The value between - and +, in a cream rounded box.</summary>
    private static PanelContainer Boxed(Label value)
    {
        var box = new PanelContainer { CustomMinimumSize = new Vector2(0f, 54f) };
        var style = new StyleBoxFlat { BgColor = ValueFace, BorderColor = ValueBorder, AntiAliasing = true };
        style.SetBorderWidthAll(3);
        style.SetCornerRadiusAll(14);
        style.ContentMarginLeft = style.ContentMarginRight = 8f;
        box.AddThemeStyleboxOverride("panel", style);
        box.AddChild(value);
        return box;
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
        _advancedToggle.Icon = MenuStyle.Icon(_advanced.Visible ? "chevron_up" : "chevron_down");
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
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(56f, 50f) };
        button.AddThemeFontSizeOverride("font_size", 32);
        return button;
    }
}
