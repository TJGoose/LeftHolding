using System.Collections.Generic;
using System.Linq;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Changes a chipmunk's expression by blending between its three faces.
///
/// The chipmunk (assets/characters/chipmunk.glb, tools/blender/meshy_chipmunk.py) is the startled face with
/// two blend shapes, "neutral" and "cheerful"; startled is what's left when both are 0. Each face also has
/// its own colour texture on the same UVs (assets/characters/chipmunk_faces/), so the fur material is swapped
/// for <see cref="BlendShader"/>, which mixes the three textures with the same weights as the blend shapes.
/// Any mix works; changes ease over <see cref="EaseSeconds"/>. "dead_eyes" (closed lids with an X) is a
/// separate blend shape, switched on with <see cref="EyesDead"/>.
///
/// Call after <see cref="ToonStyle.Apply"/>: each chipmunk gets its own material, so one face doesn't change
/// the others. The outline shell has the same blend shapes and follows the face.
/// </summary>
public static class ChipmunkFace
{
    /// <summary>Big open grin: relief, just after the turret moves off you.</summary>
    public const string Happy = "happy";
    /// <summary>The default face (neutral).</summary>
    public const string Smile = "smile";
    public const string Nervous = "nervous";
    public const string Shocked = "shocked";
    public const string Dead = "dead";

    public const string EyesOpen = "open";
    public const string EyesDead = "dead";

    private const string FaceDir = "res://assets/characters/chipmunk_faces/";
    private const string FurMaterial = "chipmunk_fur";
    private const string NeutralShape = "neutral";
    private const string CheerfulShape = "cheerful";
    private const string DeadEyesShape = "dead_eyes";
    private const string WeightsMeta = "face_weights";
    private const string TweenMeta = "face_tween";
    private const double EaseSeconds = 0.2;

    /// <summary>(neutral, cheerful) weight for each expression; startled = 1 - both.</summary>
    private static readonly Dictionary<string, Vector2> Weights = new()
    {
        [Smile] = new Vector2(1f, 0f),
        [Happy] = new Vector2(0f, 1f),
        [Nervous] = new Vector2(0f, 0f),
        [Shocked] = new Vector2(0f, 0f),
        [Dead] = new Vector2(0f, 0f),
    };

    private const string BlendShader = @"
shader_type spatial;
render_mode diffuse_toon, specular_disabled;

uniform sampler2D face_startled : source_color, filter_linear_mipmap;
uniform sampler2D face_neutral : source_color, filter_linear_mipmap;
uniform sampler2D face_cheerful : source_color, filter_linear_mipmap;
uniform sampler2D normal_map : hint_normal, filter_linear_mipmap;
uniform bool use_normal_map = false;
uniform float w_neutral = 1.0;
uniform float w_cheerful = 0.0;
uniform float glow = 0.35;

void fragment() {
    float w_startled = clamp(1.0 - w_neutral - w_cheerful, 0.0, 1.0);
    vec3 colour = texture(face_startled, UV).rgb * w_startled
        + texture(face_neutral, UV).rgb * w_neutral
        + texture(face_cheerful, UV).rgb * w_cheerful;
    ALBEDO = colour;
    if (use_normal_map) {
        NORMAL_MAP = texture(normal_map, UV).rgb;
    }
    ROUGHNESS = 1.0;
    METALLIC = 0.0;
    // Same cartoon glow as ToonStyle: colours stay bright in shadow.
    EMISSION = colour * glow;
}
";

    private static Shader? _shader;
    private static readonly Dictionary<string, Texture2D?> Textures = new();

    /// <summary>Sets the face (happy / smile / nervous / shocked / dead) and optionally the eyes (open / dead).</summary>
    public static void Set(Node chipmunk, string expression, string? eyes = null)
    {
        var meshes = Meshes(chipmunk)
            .Where(m => m.Mesh is not null && m.FindBlendShapeByName(NeutralShape) >= 0)
            .ToList();
        if (meshes.Count == 0)
            return;

        var materials = BlendMaterials(meshes);
        var target = Weights.TryGetValue(expression, out var w) ? w : Weights[Smile];

        if (chipmunk.HasMeta(TweenMeta) && chipmunk.GetMeta(TweenMeta).AsGodotObject() is Tween running
            && running.IsValid())
            running.Kill();

        if (!chipmunk.HasMeta(WeightsMeta))
        {
            Apply(chipmunk, meshes, materials, target);   // first time: no easing
        }
        else
        {
            var from = chipmunk.GetMeta(WeightsMeta).AsVector2();
            var tween = chipmunk.CreateTween();
            tween.TweenMethod(Callable.From<float>(t => Apply(chipmunk, meshes, materials, from.Lerp(target, t))),
                    0f, 1f, EaseSeconds)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            chipmunk.SetMeta(TweenMeta, tween);
        }

        if (eyes is not null)
        {
            foreach (var mesh in meshes)
            {
                int dead = mesh.FindBlendShapeByName(DeadEyesShape);
                if (dead >= 0)
                    mesh.SetBlendShapeValue(dead, eyes == EyesDead ? 1f : 0f);
            }
        }
    }

    private static void Apply(Node chipmunk, List<MeshInstance3D> meshes, List<ShaderMaterial> materials, Vector2 weights)
    {
        if (!GodotObject.IsInstanceValid(chipmunk))
            return;

        foreach (var mesh in meshes)
        {
            if (!GodotObject.IsInstanceValid(mesh))
                continue;
            mesh.SetBlendShapeValue(mesh.FindBlendShapeByName(NeutralShape), weights.X);
            int cheerful = mesh.FindBlendShapeByName(CheerfulShape);
            if (cheerful >= 0)
                mesh.SetBlendShapeValue(cheerful, weights.Y);
        }
        foreach (var material in materials)
        {
            material.SetShaderParameter("w_neutral", weights.X);
            material.SetShaderParameter("w_cheerful", weights.Y);
        }
        chipmunk.SetMeta(WeightsMeta, weights);
    }

    /// <summary>The chipmunk's fur materials as face-blending shader materials (made once per chipmunk).</summary>
    private static List<ShaderMaterial> BlendMaterials(List<MeshInstance3D> meshes)
    {
        var result = new List<ShaderMaterial>();
        foreach (var mesh in meshes)
        {
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                var current = mesh.GetSurfaceOverrideMaterial(i) ?? mesh.Mesh.SurfaceGetMaterial(i);
                if (current is ShaderMaterial already && already.ResourceName == FurMaterial)
                {
                    result.Add(already);
                    continue;
                }
                if (current is not StandardMaterial3D fur || fur.ResourceName != FurMaterial)
                    continue;

                _shader ??= new Shader { Code = BlendShader };
                var blend = new ShaderMaterial { Shader = _shader, ResourceName = FurMaterial };
                blend.SetShaderParameter("face_startled", Texture("startled") ?? fur.AlbedoTexture);
                blend.SetShaderParameter("face_neutral", Texture("neutral") ?? fur.AlbedoTexture);
                blend.SetShaderParameter("face_cheerful", Texture("cheerful") ?? fur.AlbedoTexture);
                if (fur.NormalTexture is not null)
                {
                    blend.SetShaderParameter("normal_map", fur.NormalTexture);
                    blend.SetShaderParameter("use_normal_map", true);
                }
                mesh.SetSurfaceOverrideMaterial(i, blend);
                result.Add(blend);
            }
        }
        return result;
    }

    private static IEnumerable<MeshInstance3D> Meshes(Node node)
    {
        if (node is MeshInstance3D mesh)
            yield return mesh;
        foreach (var child in node.GetChildren())
        {
            foreach (var inner in Meshes(child))
                yield return inner;
        }
    }

    private static Texture2D? Texture(string face)
    {
        if (Textures.TryGetValue(face, out var cached))
            return cached;

        string path = FaceDir + face + ".jpg";
        var texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        if (texture is null)
            GD.PushWarning($"Chipmunk face texture missing: {path}");
        Textures[face] = texture;
        return texture;
    }
}
