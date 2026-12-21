using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Changes a chipmunk's expression by swapping the baked face textures on its muzzle (mouth) and eyes.
/// Textures: res://assets/characters/textures/muzzle_&lt;mouth&gt;.png and eye_&lt;eyes&gt;.png
/// (made by tools/blender/export_assets.py). Call after <see cref="ToonStyle.Apply"/>, which gives each
/// chipmunk its own material instances, so changing one face doesn't change the others.
/// </summary>
public static class ChipmunkFace
{
    /// <summary>Big open grin: relief, just after the turret moves off you.</summary>
    public const string Happy = "happy";
    /// <summary>The default face.</summary>
    public const string Smile = "smile";
    public const string Nervous = "nervous";
    public const string Shocked = "shocked";
    public const string Dead = "dead";

    public const string EyesOpen = "open";
    public const string EyesDead = "dead";

    private const string TextureDir = "res://assets/characters/textures/";
    private const string MuzzlePrefix = "muzzle_";
    private const string EyePrefix = "eye_";

    private static readonly Dictionary<string, Texture2D?> Cache = new();

    /// <summary>Sets the mouth (happy / smile / nervous / shocked / dead) and optionally the eyes (open / dead).</summary>
    public static void Set(Node chipmunk, string mouth, string? eyes = null)
    {
        var mouthTexture = Load(MuzzlePrefix + mouth);
        var eyeTexture = eyes is null ? null : Load(EyePrefix + eyes);
        Apply(chipmunk, mouthTexture, eyeTexture);
    }

    private static void Apply(Node node, Texture2D? mouth, Texture2D? eyes)
    {
        if (node is MeshInstance3D mesh && mesh.Mesh is not null)
        {
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.GetSurfaceOverrideMaterial(i) is not StandardMaterial3D material)
                    continue;

                string name = material.ResourceName ?? "";
                if (mouth is not null && name.StartsWith(MuzzlePrefix))
                    SetTexture(material, mouth);
                else if (eyes is not null && name.StartsWith(EyePrefix))
                    SetTexture(material, eyes);
            }
        }

        foreach (var child in node.GetChildren())
            Apply(child, mouth, eyes);
    }

    private static void SetTexture(StandardMaterial3D material, Texture2D texture)
    {
        material.AlbedoTexture = texture;
        if (material.EmissionEnabled)
            material.EmissionTexture = texture;
    }

    private static Texture2D? Load(string name)
    {
        if (Cache.TryGetValue(name, out var cached))
            return cached;

        string path = TextureDir + name + ".png";
        var texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
        Cache[name] = texture;
        return texture;
    }
}
