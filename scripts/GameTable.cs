using System;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// The 3D table scene: room, table, lights, camera, HUD and game director (which hangs the turret). Built in code.
/// Escape asks "Are you sure you want to quit?" and, on Yes, raises <see cref="QuitToMenuRequested"/>.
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
            BackgroundColor = new Color(0.16f, 0.1f, 0.06f),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            // Warm wood-glow ambient: inside the tree bar.
            AmbientLightColor = new Color(0.62f, 0.48f, 0.36f),
            AmbientLightEnergy = 0.6f,
            AdjustmentEnabled = true, // for the Brightness setting
        };
        AddChild(new WorldEnvironment { Environment = _environment });

        // Soft fill from the windows' side (no shadows, so the walls don't block it).
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-60f, 30f, 0f),
            LightEnergy = 0.3f,
            LightColor = new Color(0.85f, 0.92f, 1f),
        });

        // Main light over the table, just under the beam the turret hangs from (the turret casts no
        // shadow, so the table stays lit; the beam is above the light, so it casts none either).
        _lamp = new OmniLight3D
        {
            Position = new Vector3(0f, 1.97f, 0f),
            OmniRange = 5f,
            LightEnergy = 1.7f,
            LightColor = new Color(1f, 0.92f, 0.8f),
            ShadowEnabled = true,
        };
        AddChild(_lamp);

        // The two lanterns hanging from the beam: warm, no shadows.
        foreach (var position in AssetManifest.LanternLights)
        {
            AddChild(new OmniLight3D
            {
                Position = position,
                OmniRange = 3f,
                LightEnergy = 0.7f,
                LightColor = new Color(1f, 0.78f, 0.45f),
            });
        }

        // The tree bar. The beam and lanterns hang between the overhead camera and the table, so
        // that view doesn't draw them.
        var room = Placeholder.Spawn(AssetManifest.Room);
        AddChild(room);
        ToonStyle.Apply(room);
        foreach (string name in AssetManifest.RoomOverheadHidden)
        {
            if (room.FindChild(name, true, false) is Node hanging)
                SetRenderLayers(hanging, SeatedCamera.OverheadHiddenLayer);
        }

        // Table size is set from the player count chosen on the setup screen, and stays for this game.
        float tableScale = TableLayout.RadiusFor(Players) * 2f / TableLayout.AuthoredTableDiameter;
        var table = Placeholder.Spawn(AssetManifest.Table, scale: new Vector3(tableScale, 1f, tableScale));
        AddChild(table);
        ToonStyle.Apply(table);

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
        GetTree().Paused = true;
        _quitDialog.PopupCentered();
    }

    /// <summary>
    /// Puts every mesh under <paramref name="node"/> on the given render layers. Also turns off their
    /// shadows: they hang right next to the main light, so their shadows would be huge.
    /// </summary>
    private static void SetRenderLayers(Node node, uint layers)
    {
        if (node is VisualInstance3D visual)
            visual.Layers = layers;
        if (node is GeometryInstance3D geometry)
            geometry.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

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
