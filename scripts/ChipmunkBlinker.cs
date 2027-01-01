using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Added to a chipmunk by <see cref="ChipmunkFace"/>: blinks every 2.5-6 s (game time, so it stops while
/// paused), a quick close and open of the Blink morph target. Not while dead.
/// </summary>
public partial class ChipmunkBlinker : Node
{
    private double _wait = 1.0 + GD.Randf() * 4.0;

    public override void _Process(double delta)
    {
        _wait -= delta;
        if (_wait > 0)
            return;
        _wait = 2.5 + GD.Randf() * 3.5;

        var chipmunk = GetParent();
        if (chipmunk == null || ChipmunkFace.Current(chipmunk) == ChipmunkFace.Dead)
            return;

        foreach (var mesh in ChipmunkFace.FaceMeshes(chipmunk))
        {
            if (mesh.FindBlendShapeByName(ChipmunkFace.Blink) < 0)
                continue;
            var blink = mesh.CreateTween();
            blink.TweenProperty(mesh, $"blend_shapes/{ChipmunkFace.Blink}", 1f, 0.07);
            blink.TweenProperty(mesh, $"blend_shapes/{ChipmunkFace.Blink}", 0f, 0.1);
        }
    }
}
