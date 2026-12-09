using Godot;

namespace LeftHolding.Game;

/// <summary>Spawns the real asset if it exists, otherwise a grey block labelled with what belongs there.</summary>
public static class Placeholder
{
    private static StandardMaterial3D? _grey;

    private static StandardMaterial3D Grey => _grey ??= new StandardMaterial3D
    {
        AlbedoColor = new Color(0.5f, 0.5f, 0.52f),
        Roughness = 0.9f,
    };

    /// <param name="note">Extra line for the label, e.g. "seat 3".</param>
    /// <param name="scale">Scales the model (real or placeholder) but not the label.</param>
    public static Node3D Spawn(AssetSpec spec, string? note = null, Vector3? scale = null)
    {
        var root = new Node3D { Name = spec.Id };

        if (ResourceLoader.Exists(spec.Path))
        {
            var real = GD.Load<PackedScene>(spec.Path).Instantiate<Node3D>();
            real.Scale = scale ?? Vector3.One;
            root.AddChild(real);
            return root;
        }

        var size = spec.PlaceholderSize;

        Mesh mesh = spec.Sphere
            ? new SphereMesh { Radius = size.X / 2f, Height = size.Y }
            : spec.Round
                ? new CylinderMesh { TopRadius = size.X / 2f, BottomRadius = size.X / 2f, Height = size.Y }
                : new BoxMesh { Size = size };

        root.AddChild(new MeshInstance3D
        {
            Mesh = mesh,
            MaterialOverride = Grey,
            Position = new Vector3(0f, size.Y / 2f, 0f),
            Scale = scale ?? Vector3.One,
        });

        string text = $"[{spec.Id}]\n{spec.Description}";
        if (note is not null)
            text += $"\n{note}";

        root.AddChild(new Label3D
        {
            Text = text,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 24,
            PixelSize = 0.0012f,
            OutlineSize = 8,
            Width = 700f,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Position = spec.LabelOffset ?? new Vector3(0f, size.Y + 0.12f, 0f),
        });

        return root;
    }
}
