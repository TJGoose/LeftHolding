using Godot;

namespace LeftHolding.Game;

/// <summary>Cartoon gore effects for the ending. Bright red, quick, over the top (docs/art-direction.md).</summary>
public static class Gore
{
    private static readonly Color Red = new(0.84f, 0.07f, 0.12f);

    /// <summary>
    /// A one-shot burst of red blobs from <paramref name="where"/>, thrown mostly along
    /// <paramref name="direction"/> (away from the shot), falling under gravity. Frees itself.
    /// </summary>
    public static void Splash(Node parent, Vector3 where, Vector3 direction)
    {
        var particles = new CpuParticles3D
        {
            Emitting = false,
            OneShot = true,
            Amount = 70,
            Lifetime = 1.4,
            Explosiveness = 0.95f,
            Direction = direction.Normalized(),
            Spread = 55f,
            InitialVelocityMin = 1.5f,
            InitialVelocityMax = 4.0f,
            Gravity = new Vector3(0f, -9.8f, 0f),
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.8f,
            Mesh = new SphereMesh
            {
                Radius = 0.018f,
                Height = 0.036f,
                RadialSegments = 8,
                Rings = 4,
                Material = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    AlbedoColor = Red,
                },
            },
        };
        parent.AddChild(particles);
        particles.GlobalPosition = where;
        particles.Emitting = true;
        particles.Finished += particles.QueueFree;
    }
}
