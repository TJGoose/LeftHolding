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

    private static StandardMaterial3D Outline => _outline ??= new StandardMaterial3D
    {
        ResourceName = OutlineMaterialName,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        AlbedoColor = new Color(0.106f, 0.071f, 0.047f),
        // The hull's faces point inwards, so back-face culling shows only its far side: a rim
        // around the silhouette.
        CullMode = BaseMaterial3D.CullModeEnum.Back,
    };

    /// <summary>Applies the cartoon look to every mesh under <paramref name="root"/>.</summary>
    public static void Apply(Node root)
    {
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
            Apply(child);
    }

    /// <summary>
    /// Cel-shaded copy: toon diffuse (hard light/shadow bands), no specular, plus some emission in the
    /// same colour so the cartoon colours stay bright even in shadow. Keeps the material's name and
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

        // Parts coloured per vertex (the chipmunk's muzzle, lip line and mouth): use those colours. Emission
        // can't follow vertex colours, so instead of the 35% glow the textured parts get, they're made 35%
        // brighter, so the muzzle matches the fur round it. The colours are sRGB (like the textures).
        if (vertexColours)
        {
            toon.VertexColorUseAsAlbedo = true;
            toon.VertexColorIsSrgb = true;
            toon.AlbedoColor = new Color(1.35f, 1.35f, 1.35f);
            toon.EmissionEnabled = false;
            return toon;
        }

        toon.EmissionEnabled = true;
        toon.EmissionEnergyMultiplier = 1f;
        // Emission colour x texture, so tinted textures (e.g. the darker ceiling wood) keep their tint.
        toon.Emission = toon.AlbedoColor * 0.35f;
        if (toon.AlbedoTexture is not null)
            toon.EmissionTexture = toon.AlbedoTexture;

        return toon;
    }
}
