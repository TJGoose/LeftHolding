using System;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// The 3D table scene: room, table, lights, camera, HUD and game director. Built in code.
/// Escape asks "Are you sure you want to quit?" and, on Yes, raises <see cref="QuitToMenuRequested"/>
/// (or leaves straight away if "Ask before leaving a game" is off in Settings).
/// The game is paused while the question is open.
/// </summary>
public partial class GameTable : Node3D
{
    private ConfirmationDialog _quitDialog = null!;
    private Godot.Environment _environment = null!;
    private OmniLight3D _lamp = null!;

    /// <summary>Number of players for the first game. Set before adding to the tree.</summary>
    public int Players { get; set; } = 3;

    /// <summary>Rules for this table (incl. chosen deck). Set before adding to the tree.</summary>
    public RuleSet Rules { get; set; } = RuleSet.Default;

    /// <summary>Raised when the player confirms they want to leave the game.</summary>
    public event Action? QuitToMenuRequested;

    public override void _Ready()
    {
        _environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color(0.06f, 0.06f, 0.07f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color(0.4f, 0.4f, 0.44f),
            AmbientLightEnergy = 0.6f,
            AdjustmentEnabled = true, // for the Brightness setting
        };
        AddChild(new WorldEnvironment { Environment = _environment });

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-60f, 30f, 0f), LightEnergy = 0.35f });
        _lamp = new OmniLight3D
        {
            Position = new Vector3(0f, 1.85f, 0f),
            OmniRange = 4f,
            LightEnergy = 1.6f,
            ShadowEnabled = true,
        };
        AddChild(_lamp);

        AddChild(Placeholder.Spawn(AssetManifest.Room));
        // Table size is set from the player count chosen on the setup screen, and stays for this game.
        float tableScale = TableLayout.RadiusFor(Players) * 2f / TableLayout.AuthoredTableDiameter;
        AddChild(Placeholder.Spawn(AssetManifest.Table, scale: new Vector3(tableScale, 1f, tableScale)));

        var lamp = Placeholder.Spawn(AssetManifest.Lamp);
        lamp.Position = new Vector3(0f, 1.9f, 0f);
        AddChild(lamp);
        // The lamp hangs between the overhead camera and the table, so hide it from that view.
        SetRenderLayers(lamp, SeatedCamera.OverheadHiddenLayer);

        var camera = new SeatedCamera();
        AddChild(camera);

        var hud = new Hud();
        AddChild(hud);

        hud.MainMenuPressed += () => QuitToMenuRequested?.Invoke();

        var director = new GameDirector { Camera = camera, Hud = hud };
        AddChild(director);
        director.NewGame(Players, GameDirector.NewSeed(), Rules);

        _quitDialog = new ConfirmationDialog
        {
            Title = "Quit",
            DialogText = "Are you sure you want to quit?",
            OkButtonText = "Yes",
            CancelButtonText = "No",
            ProcessMode = ProcessModeEnum.Always, // keeps working while the game is paused
        };
        _quitDialog.Confirmed += OnQuitConfirmed;
        _quitDialog.Canceled += () => GetTree().Paused = false;
        AddChild(_quitDialog);

        ApplySettings();
        GameSettings.Changed += ApplySettings;
    }

    private void ApplySettings()
    {
        _environment.AdjustmentBrightness = GameSettings.Brightness;
        _lamp.ShadowEnabled = GameSettings.Shadows != ShadowQuality.Off;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel") || _quitDialog.Visible)
            return;

        GetViewport().SetInputAsHandled();
        if (!GameSettings.ConfirmQuit)
        {
            QuitToMenuRequested?.Invoke();
            return;
        }

        GetTree().Paused = true;
        _quitDialog.PopupCentered();
    }

    /// <summary>Puts every visible mesh/label under <paramref name="node"/> on the given render layers.</summary>
    private static void SetRenderLayers(Node node, uint layers)
    {
        if (node is VisualInstance3D visual)
            visual.Layers = layers;

        foreach (var child in node.GetChildren())
            SetRenderLayers(child, layers);
    }

    public override void _ExitTree()
    {
        GameSettings.Changed -= ApplySettings;
        // Never leave the tree paused behind us (e.g. the menu would stop responding).
        GetTree().Paused = false;
    }

    private void OnQuitConfirmed()
    {
        GetTree().Paused = false;
        QuitToMenuRequested?.Invoke();
    }
}
