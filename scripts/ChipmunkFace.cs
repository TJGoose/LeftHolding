using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The chipmunk's expressions, from the face morph targets on assets/characters/chipmunk.glb (the
/// developer's v5 model): Happy is the neutral face (every target at 0); Grin, Worried and Dead each turn
/// one target up (OpenGrin, Worried, Dead). The targets sit on several face meshes (lids, eyeballs, brows,
/// muzzle, teeth, tongue, X-eyes), so every mesh that has a target by that name is set. Changes blend over
/// a moment. While alive the chipmunk also blinks now and then (the Blink target).
///
/// When the game uses which: Happy by default; Grin just after the turret moves off it; Worried after it
/// picks up the pile (and while watching someone get shot); Dead when shot.
/// </summary>
public static class ChipmunkFace
{
    public const string Happy = "happy";
    public const string Grin = "grin";
    public const string Worried = "worried";
    public const string Dead = "dead";

    private const double BlendSeconds = 0.18;

    /// <summary>Expression -> the morph target it turns up (Happy: none).</summary>
    private static readonly Dictionary<string, string> Targets = new()
    {
        [Grin] = "OpenGrin",
        [Worried] = "Worried",
        [Dead] = "Dead",
    };

    internal const string Blink = "Blink";
    private const string CurrentMeta = "lh_face";

    /// <summary>Blends to an expression. Models without face targets (old ones, placeholders) are left alone.</summary>
    public static void Set(Node chipmunk, string expression)
    {
        var meshes = FaceMeshes(chipmunk);
        if (meshes.Count == 0)
            return;

        chipmunk.SetMeta(CurrentMeta, expression);
        Targets.TryGetValue(expression, out var wanted);
        foreach (var mesh in meshes)
        {
            foreach (var target in Targets.Values)
            {
                if (mesh.FindBlendShapeByName(target) < 0)
                    continue;
                float to = target == wanted ? 1f : 0f;
                mesh.CreateTween().TweenProperty(mesh, $"blend_shapes/{target}", to, BlendSeconds)
                    .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            }
        }

        if (expression == Dead)
            SetBlink(meshes, 0f);
        else
            EnsureBlinking(chipmunk);
    }

    /// <summary>The expression last set (Happy if none).</summary>
    public static string Current(Node chipmunk) =>
        chipmunk.HasMeta(CurrentMeta) ? chipmunk.GetMeta(CurrentMeta).AsString() : Happy;

    internal static List<MeshInstance3D> FaceMeshes(Node root)
    {
        var found = new List<MeshInstance3D>();
        Collect(root, found);
        return found;

        static void Collect(Node node, List<MeshInstance3D> into)
        {
            if (node is MeshInstance3D { Mesh: ArrayMesh mesh } instance && mesh.GetBlendShapeCount() > 0)
                into.Add(instance);
            foreach (var child in node.GetChildren())
                Collect(child, into);
        }
    }

    private static void SetBlink(List<MeshInstance3D> meshes, float value)
    {
        foreach (var mesh in meshes)
        {
            if (mesh.FindBlendShapeByName(Blink) >= 0)
                mesh.Set($"blend_shapes/{Blink}", value);
        }
    }

    private static void EnsureBlinking(Node chipmunk)
    {
        if (chipmunk.GetNodeOrNull<ChipmunkBlinker>(nameof(ChipmunkBlinker)) == null)
            chipmunk.AddChild(new ChipmunkBlinker { Name = nameof(ChipmunkBlinker) });
    }
}
