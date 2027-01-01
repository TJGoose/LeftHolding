using System;
using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Gives imported cartoon models (the chipmunks) their look in game. The .glb files carry plain colours
/// and baked textures (tools/blender/export_assets.py); this swaps them for cel-shaded materials and
/// turns the "Outline" surfaces (the inverted hull) into flat dark outlines. Matched by material name.
/// Used on the chipmunks and the stools. Not used on the turret, which is
/// deliberately realistic. Emissive materials (bulbs, lanterns, window sky) are left as they are.
/// </summary>
public static class ToonStyle
{
    public const string OutlineMaterialName = "Outline";

    private static StandardMaterial3D? _outline;

    /// <summary>Cel-shaded materials made so far, restyled when <see cref="Lighting"/> switches.</summary>
    private static readonly List<WeakReference<StandardMaterial3D>> Made = new();

    static ToonStyle() => Lighting.Changed += Restyle;

    private static StandardMaterial3D Outline => _outline ??= new StandardMaterial3D
    {
        ResourceName = OutlineMaterialName,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(0.106f, 0.071f, 0.047f),
        // The hull's faces point inwards, so back-face culling shows only its far side: a rim
        // around the silhouette.
        CullMode = BaseMaterial3D.CullModeEnum.Back,
    };

    /// <summary>
    /// Applies the cartoon look to every mesh under <paramref name="root"/>. With
    /// <paramref name="character"/> the meshes go on <see cref="Lighting.CharacterLayer"/> (chipmunks:
    /// lit by their own key and rim lights, not by the card lamp).
    /// </summary>
    public static void Apply(Node root, bool character = false)
    {
        if (character && root is GeometryInstance3D geometry)
            geometry.Layers = Lighting.CharacterLayer;

        if (root is MeshInstance3D mesh && mesh.Mesh is not null)
        {
            for (int i = 0; i < mesh.Mesh.GetSurfaceCount(); i++)
            {
                if (mesh.GetActiveMaterial(i) is not StandardMaterial3D source)
                    continue;

                if (source.ResourceName == OutlineMaterialName)
                {
                    mesh.SetSurfaceOverrideMaterial(i, Outline);
                    continue;
                }

                // Self-lit parts (light bulbs, lantern glass, window sky) keep their glow as they are.
                if (source.EmissionEnabled)
                    continue;

                bool vertexColours = mesh.Mesh is ArrayMesh arrays &&
                                     (arrays.SurfaceGetFormat(i) & Mesh.ArrayFormat.FormatColor) != 0;
                mesh.SetSurfaceOverrideMaterial(i, Toon(source, vertexColours));
            }
        }

        foreach (var child in root.GetChildren())
            Apply(child, character);
    }

    /// <summary>
    /// Cel-shaded copy: toon diffuse (hard light/shadow bands), no specular, a little emission in the
    /// same colour so shadows never go muddy (kept low, or it washes the colours out), and a soft rim
    /// highlight on the edges facing a light from behind. Keeps the material's name and
    /// texture (faces are swapped later by <see cref="ChipmunkFace"/>).
    /// </summary>
    private static StandardMaterial3D Toon(StandardMaterial3D source, bool vertexColours)
    {
        var toon = (StandardMaterial3D)source.Duplicate();
        toon.ResourceName = source.ResourceName;

        // The chipmunk's eyes are drawn flat (no light or shadow), so the whites stay white and the pupils
        // dark in any light.
        if (source.ResourceName.Contains("Eyes"))
        {
            toon.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            toon.EmissionEnabled = false;
            return toon;
        }

        toon.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.Toon;
        toon.SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled;
        toon.Metallic = 0f;
        toon.Roughness = 1f;

        // Parts coloured per vertex (none on the current chipmunk: its muzzle colours are baked into a
        // texture by tools/blender/chipmunk_v5.py). Use the colours; emission can't follow them.
        if (vertexColours)
        {
            toon.VertexColorUseAsAlbedo = true;
            toon.EmissionEnabled = false;
            return toon;
        }

        toon.EmissionEnabled = true;
        toon.EmissionEnergyMultiplier = 1f;
        // Emission texture = the albedo texture, so tinted textures keep their tint.
        if (toon.AlbedoTexture is not null)
            toon.EmissionTexture = toon.AlbedoTexture;
        Style(toon);
        Made.Add(new WeakReference<StandardMaterial3D>(toon));

        return toon;
    }

    /// <summary>The parts of the look that depend on the <see cref="Lighting"/> setup.</summary>
    private static void Style(StandardMaterial3D toon)
    {
        toon.Emission = toon.AlbedoColor * Lighting.ToonEmission;
        toon.RimEnabled = !Lighting.Classic;
        toon.Rim = 0.35f;
        toon.RimTint = 0.6f; // mostly the fur's own colour, a little white
    }

    private static void Restyle()
    {
        Made.RemoveAll(reference => !reference.TryGetTarget(out var material) ||
                                    !GodotObject.IsInstanceValid(material));
        foreach (var reference in Made)
            if (reference.TryGetTarget(out var material))
                Style(material);
    }
}
