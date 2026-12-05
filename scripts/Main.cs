using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>App root: main menu → single player setup → game table, one screen at a time.</summary>
public partial class Main : Node
{
    private Node? _current;

    public override void _Ready()
    {
        InputActions.Register();
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        var menu = new MainMenu();
        menu.SinglePlayerPressed += ShowSinglePlayerSetup;
        SwitchTo(menu);
    }

    private void ShowSinglePlayerSetup()
    {
        var setup = new SinglePlayerSetup();
        setup.StartPressed += StartSinglePlayer;
        setup.BackPressed += ShowMainMenu;
        SwitchTo(setup);
    }

    private void StartSinglePlayer(int players, DeckSpec deck)
    {
        var table = new GameTable { Players = players, Rules = RuleSet.Default.WithDeck(deck) };
        table.QuitToMenuRequested += ShowMainMenu;
        SwitchTo(table);
    }

    private void SwitchTo(Node screen)
    {
        _current?.QueueFree();
        _current = screen;
        AddChild(screen);
    }
}
