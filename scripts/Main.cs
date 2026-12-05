using Godot;

namespace LeftHolding.Game;

/// <summary>App root: shows the main menu, then swaps it for the game table.</summary>
public partial class Main : Node
{
    private Node? _current;

    public override void _Ready() => ShowMainMenu();

    private void ShowMainMenu()
    {
        var menu = new MainMenu();
        menu.SinglePlayerPressed += StartSinglePlayer;
        SwitchTo(menu);
    }

    private void StartSinglePlayer()
    {
        var table = new GameTable { Players = 3 };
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
