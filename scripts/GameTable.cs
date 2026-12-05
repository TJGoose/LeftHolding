using Godot;

namespace LeftHolding.Game;

/// <summary>The 3D table scene: room, table, lights, camera, HUD and game director. Built in code.</summary>
public partial class GameTable : Node3D
{
    /// <summary>Number of players for the first game. Set before adding to the tree.</summary>
    public int Players { get; set; } = 3;

    public override void _Ready()
    {
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.06f, 0.06f, 0.07f),
                AmbientLightSource = Godot.Environment.AmbientSource.Color,
                AmbientLightColor = new Color(0.4f, 0.4f, 0.44f),
                AmbientLightEnergy = 0.6f,
            },
        });

        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-60f, 30f, 0f), LightEnergy = 0.35f });
        AddChild(new OmniLight3D
        {
            Position = new Vector3(0f, 1.85f, 0f),
            OmniRange = 4f,
            LightEnergy = 1.6f,
            ShadowEnabled = true,
        });

        AddChild(Placeholder.Spawn(AssetManifest.Room));
        AddChild(Placeholder.Spawn(AssetManifest.Table));

        var lamp = Placeholder.Spawn(AssetManifest.Lamp);
        lamp.Position = new Vector3(0f, 1.9f, 0f);
        AddChild(lamp);

        var camera = new SeatedCamera();
        AddChild(camera);

        var hud = new Hud();
        AddChild(hud);

        var director = new GameDirector { Camera = camera, Hud = hud };
        AddChild(director);
        director.NewGame(Players, GameDirector.NewSeed());
    }
}
