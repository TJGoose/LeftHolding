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
    private readonly System.Collections.Generic.List<OmniLight3D> _shadowLights = new();

    /// <summary>Number of players for the first game. Set before adding to the tree.</summary>
    public int Players { get; set; } = 3;

    /// <summary>Rules for this table (incl. chosen deck). Set before adding to the tree.</summary>
    public RuleSet Rules { get; set; } = RuleSet.Default;

    /// <summary>Raised when the player confirms they want to leave the game.</summary>
    public event Action? QuitToMenuRequested;

    public override void _Ready()
    {
        // The tavern's own environment and lights (TavernLayout, from Meshy's scene).
        _environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = TavernLayout.BackgroundColour,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = TavernLayout.AmbientColour,
            AmbientLightEnergy = TavernLayout.AmbientEnergy,
            AdjustmentEnabled = true, // for the Brightness setting
        };
        AddChild(new WorldEnvironment { Environment = _environment });

        foreach (var light in TavernLayout.Lights)
        {
            var omni = new OmniLight3D
            {
                Name = light.Name,
                Position = light.Position,
                LightColor = light.Colour,
                LightEnergy = light.Energy,
                OmniRange = light.Range,
                ShadowEnabled = light.Shadow,
            };
            AddChild(omni);
            if (light.Shadow)
                _shadowLights.Add(omni);
        }

        // The chandelier hangs off to one side, so add an unseen light over the table for the cards.
        // In the new setup it leaves the chipmunks out (it bleached their faces); they get their own key.
        _lamp = new OmniLight3D
        {
            Position = new Vector3(0f, 1.97f, 0f),
            OmniRange = 4f,
            LightEnergy = 1.3f,
            LightColor = new Color(1f, 0.9f, 0.76f),
            ShadowEnabled = true,
        };
        AddChild(_lamp);
        _shadowLights.Add(_lamp);

        // Key light for the chipmunks: from the middle of the table, a little above their faces, so every
        // opponent is lit from the front and above (the way you look at them) and shades away from it.
        var key = new OmniLight3D
        {
            Name = "Character key",
            Position = new Vector3(0f, 1.55f, 0f),
            OmniRange = 4.5f,
            OmniAttenuation = 0.8f,
            LightEnergy = 1.1f,
            LightColor = new Color(1f, 0.87f, 0.72f),
            LightCullMask = Lighting.CharacterLayer,
            ShadowEnabled = true,
        };
        key.AddToGroup(Lighting.NewLightsGroup);
        AddChild(key);
        _shadowLights.Add(key);

        // The tavern isn't cel-shaded: Meshy painted it in a cartoon style already.
        var room = Placeholder.Spawn(AssetManifest.Room);
        AddChild(room);
        // The ceiling, bar canopy and chandelier are grouped under "OverheadHidden" (tools/blender/tavern.py):
        // the Tab overhead view looks down from above ceiling height, so it doesn't draw them.
        if (room.FindChild("OverheadHidden", true, false) is { } overhead)
            SetLayers(overhead, SeatedCamera.OverheadHiddenLayer);

        // Table size is set from the player count chosen on the setup screen, and stays for this game.
        float tableScale = TableLayout.RadiusFor(Players) * 2f / TableLayout.AuthoredTableDiameter;
        var table = Placeholder.Spawn(AssetManifest.Table, scale: new Vector3(tableScale, 1f, tableScale));
        AddChild(table);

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
        ApplyLighting();
        Lighting.Changed += ApplyLighting;
    }

    /// <summary>Old or new lighting (<see cref="Lighting.Classic"/>, F3 to compare).</summary>
    private void ApplyLighting()
    {
        bool classic = Lighting.Classic;
        GetTree().SetGroup(Lighting.NewLightsGroup, "visible", !classic);
        _lamp.LightCullMask = classic ? 0xFFFFF : Lighting.AllButCharacters;

        // Tone mapping: AgX rolls bright warm colours off gently instead of clipping them to cream.
        _environment.TonemapMode = classic ? Godot.Environment.ToneMapper.Linear : Godot.Environment.ToneMapper.Agx;
        _environment.TonemapExposure = classic ? 1f : 1.2f;
        // A little less flat ambient light, so shadows keep their shape.
        _environment.AmbientLightEnergy = TavernLayout.AmbientEnergy * (classic ? 1f : 0.75f);
        // Soft contact shadows where things meet (chipmunks on stools, cards on the table).
        _environment.SsaoEnabled = !classic;
        _environment.SsaoRadius = 0.6f;
        _environment.SsaoIntensity = 1.6f;
        _environment.SsaoDetail = 0.5f;
        // Final grade (Brightness stays the player's setting).
        _environment.AdjustmentContrast = classic ? 1f : 1.06f;
        _environment.AdjustmentSaturation = classic ? 1f : 1.12f;
    }

    private void ApplySettings()
    {
        _environment.AdjustmentBrightness = GameSettings.Brightness;
        foreach (var light in _shadowLights)
            light.ShadowEnabled = GameSettings.Shadows != ShadowQuality.Off;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputActions.ToggleLightingCompare))
        {
            GetViewport().SetInputAsHandled();
            Lighting.Toggle();
            ShowLightingLabel();
            return;
        }

        if (!@event.IsActionPressed("ui_cancel") || _quitDialog.Visible)
            return;

        GetViewport().SetInputAsHandled();
        GetTree().Paused = true;
        _quitDialog.PopupCentered();
    }

    /// <summary>Puts every mesh under <paramref name="node"/> on <paramref name="layers"/> (lights untouched).</summary>
    private static void SetLayers(Node node, uint layers)
    {
        if (node is GeometryInstance3D geometry)
            geometry.Layers = layers;
        foreach (var child in node.GetChildren())
            SetLayers(child, layers);
    }

    /// <summary>Says which lighting is on for a couple of seconds after F3.</summary>
    private void ShowLightingLabel()
    {
        _lightingLabel?.QueueFree();
        var layer = new CanvasLayer { Layer = 50 };
        var label = new Label
        {
            Text = Lighting.Classic ? "Lighting: old" : "Lighting: new",
            Position = new Vector2(16f, 16f),
        };
        label.AddThemeFontSizeOverride("font_size", 22);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        layer.AddChild(label);
        AddChild(layer);
        _lightingLabel = layer;
        GetTree().CreateTimer(2.0).Timeout += () =>
        {
            if (IsInstanceValid(layer))
                layer.QueueFree();
        };
    }

    private CanvasLayer? _lightingLabel;

    public override void _ExitTree()
    {
        GameSettings.Changed -= ApplySettings;
        Lighting.Changed -= ApplyLighting;
        // Never leave the tree paused behind us (e.g. the menu would stop responding).
        GetTree().Paused = false;
    }

    private void OnQuitConfirmed()
    {
        GetTree().Paused = false;
        QuitToMenuRequested?.Invoke();
    }
}
