using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>App root: main menu → single player setup / settings → game table, one screen at a time.</summary>
public partial class Main : Node
{
    private Node? _current;

    public override void _Ready()
    {
        InputActions.Register();
        GameSettings.Load();
        ShowMainMenu();
    }

    private void ShowMainMenu()
    {
        var menu = new MainMenu();
        menu.SinglePlayerPressed += ShowSinglePlayerSetup;
        menu.SettingsPressed += ShowSettings;
        SwitchTo(menu);
    }

    private void ShowSettings()
    {
        var settings = new SettingsMenu();
        settings.BackPressed += ShowMainMenu;
        SwitchTo(settings);
    }

    private void ShowSinglePlayerSetup()
    {
        var setup = new SinglePlayerSetup();
        setup.StartPressed += StartSinglePlayer;
        setup.BackPressed += ShowMainMenu;
        SwitchTo(setup);
    }

    private void StartSinglePlayer(int players, RuleSet rules)
    {
        var table = new GameTable { Players = players, Rules = rules };
        table.QuitToMenuRequested += ShowMainMenu;
        SwitchTo(table);
    }

    public override void _Notification(int what)
    {
        // For the "Mute when in the background" setting.
        if (what == NotificationApplicationFocusOut)
            GameSettings.SetWindowUnfocused(true);
        else if (what == NotificationApplicationFocusIn)
            GameSettings.SetWindowUnfocused(false);
    }

    private void SwitchTo(Node screen)
    {
        _current?.QueueFree();
        _current = screen;
        AddChild(screen);
    }
}
