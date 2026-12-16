using System.Collections.Generic;
using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// A playing card: a thin slab with rounded corners, the face art on top (+Y) and the back underneath.
/// Art: assets/cards/ (tools/textures/cards.py), see <see cref="AssetManifest.CardFacePath"/>.
///
/// Hidden cards never carry their value: unless the local player may see the card,
/// <see cref="SetState"/> puts the blank CARD-FACE-HIDDEN art on the face, so nothing can leak even if
/// the camera looks underneath or from any angle. Without the card art, the old placeholder is used
/// (value printed as text, likewise only when revealed).
///
/// Selected cards get a yellow rim and playable ones a green rim, drawn just outside the card's edge.
/// </summary>
public partial class CardView : Node3D
{
    /// <summary>Cards are 10% bigger than a real 63 x 88 mm card, so they read better from the seat.</summary>
    public const float SizeScale = 1.1f;

    public const float Width = 0.063f * SizeScale;
    public const float Length = 0.088f * SizeScale;
    public const float Thickness = 0.002f;

    /// <summary>Corner radius; matches the art (tools/textures/cards.py: 32 px of 504).</summary>
    public const float CornerRadius = 0.004f * SizeScale;

    /// <summary>How far the selected/playable rim sticks out past the card's edge.</summary>
    private const float RimWidth = 0.0035f;

    private static readonly Color EdgeColor = new("#2b1a10");
    private static readonly Color SelectedRim = new("#ffd23f");
    private static readonly Color PlayableRim = new("#5fd16f");
    private static readonly Color SelectedTint = new(1f, 0.96f, 0.82f);

    /// <summary>Too low to play: the face is greyed a little under the red cross.</summary>
    private static readonly Color BlockedTint = new(0.72f, 0.72f, 0.74f);

    private static readonly Color CrossRed = new("#d8343a");
    private static readonly Color CrossInk = new("#2b1a10");

    // Placeholder look, used only when the card art is missing.
    private static readonly Color NumberColor = new(0.86f, 0.86f, 0.84f);
    private static readonly Color PowerColor = new(0.62f, 0.62f, 0.66f);
    private static readonly Color SelectedColor = new(0.95f, 0.85f, 0.45f);
    private static readonly Color PlayableColor = new(0.78f, 0.92f, 0.78f);

    private static readonly Dictionary<string, Texture2D?> Textures = new();
    private static Mesh? _cardMesh;
    private static Mesh? _rimMesh;
    private static StandardMaterial3D? _crossMaterial;
    private static StandardMaterial3D? _backMaterial;
    private static StandardMaterial3D? _edgeMaterial;

    private StandardMaterial3D _faceMaterial = null!;
    private Texture2D? _faceTexture;
    private StandardMaterial3D _rimMaterial = null!;
    private MeshInstance3D _rim = null!;
    private MeshInstance3D _cross = null!;

    // Placeholder only.
    private Label3D? _faceText;
    private string _text = "";
    private Color _baseColor;

    private Tween? _tween;
    private CollisionShape3D _hitArea = null!;
    private bool _focused;

    public int CardId { get; private set; }

    public static CardView Create(Card card)
    {
        var view = new CardView { CardId = card.Id, Name = $"Card{card.Id}" };
        view._faceTexture = LoadTexture(AssetManifest.CardFacePath(card));
        var hidden = LoadTexture(AssetManifest.CardHiddenFacePath);

        if (view._faceTexture is not null && hidden is not null)
            view.BuildArtCard();
        else
            view.BuildPlaceholder(card);

        // Selected / playable rim, just outside the card's edge, in the card's middle plane.
        view._rimMaterial = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            AlbedoColor = SelectedRim,
        };
        view._rim = new MeshInstance3D
        {
            Mesh = _rimMesh ??= BuildRimMesh(),
            MaterialOverride = view._rimMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false,
        };
        view.AddChild(view._rim);

        // Red cross over the face when the card is too low to play. Just above the face, one-sided,
        // so it only shows from the face side.
        view._cross = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(Width * 0.86f, Length * 0.86f) },
            MaterialOverride = _crossMaterial ??= new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoTexture = CrossTexture(),
                TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmaps,
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0f, Thickness / 2f + 0.0004f, 0f),
            RotationDegrees = new Vector3(-90f, 0f, 0f),
            Visible = false,
        };
        view.AddChild(view._cross);

        // Click target for the director's ray cast.
        var area = new Area3D();
        view._hitArea = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Width, 0.01f, Length) } };
        area.AddChild(view._hitArea);
        view.AddChild(area);

        return view;
    }

    private void BuildArtCard()
    {
        _backMaterial ??= ArtMaterial(LoadTexture(AssetManifest.CardBackPath));
        _edgeMaterial ??= new StandardMaterial3D { AlbedoColor = EdgeColor, Roughness = 1f };

        // Starts hidden; SetState reveals it if the local player may see it.
        _faceMaterial = ArtMaterial(LoadTexture(AssetManifest.CardHiddenFacePath));

        var mesh = new MeshInstance3D { Mesh = _cardMesh ??= BuildCardMesh() };
        mesh.SetSurfaceOverrideMaterial(0, _faceMaterial);
        mesh.SetSurfaceOverrideMaterial(1, _backMaterial);
        mesh.SetSurfaceOverrideMaterial(2, _edgeMaterial);
        AddChild(mesh);
    }

    /// <summary>Printed card art: matte, a little self-lit so it stays readable in the shadows.</summary>
    private static StandardMaterial3D ArtMaterial(Texture2D? texture) => new()
    {
        AlbedoTexture = texture,
        Roughness = 1f,
        SpecularMode = BaseMaterial3D.SpecularModeEnum.Disabled,
        EmissionEnabled = true,
        Emission = new Color(0.22f, 0.22f, 0.22f),
        EmissionTexture = texture,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
        // Each side is its own surface with the other side's surface behind it, so drawing both
        // sides of each is safe (no face art can show through the back).
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
    };

    /// <summary>The old grey slab with the value as text, for when the card art is missing.</summary>
    private void BuildPlaceholder(Card card)
    {
        _text = FaceText(card);
        _baseColor = card.IsPower ? PowerColor : NumberColor;
        _faceMaterial = new StandardMaterial3D { AlbedoColor = _baseColor, Roughness = 0.8f };

        AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Width, Thickness, Length) },
            MaterialOverride = _faceMaterial,
        });

        _faceText = new Label3D
        {
            FontSize = card.IsPower ? 26 : 72,
            PixelSize = 0.0005f,
            Modulate = Colors.Black,
            OutlineSize = 0,
            DoubleSided = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0f, Thickness / 2f + 0.0005f, 0f),
            RotationDegrees = new Vector3(-90f, 0f, 0f),
        };
        AddChild(_faceText);
    }

    /// <summary>
    /// While focused (hovered), the card is lifted toward the camera, so its click area is stretched
    /// back over the near edge, where it was resting; otherwise moving off the old spot would drop the
    /// focus and the card would flicker up and down.
    /// </summary>
    public void SetFocused(bool focused)
    {
        if (_focused == focused)
            return;

        _focused = focused;
        var box = (BoxShape3D)_hitArea.Shape;
        box.Size = focused ? new Vector3(Width * 1.1f, 0.02f, Length * 1.7f) : new Vector3(Width, 0.01f, Length);
        _hitArea.Position = focused ? new Vector3(0f, 0f, Length * 0.35f) : Vector3.Zero;
    }

    /// <param name="revealed">The local player may see this card's face. Otherwise the face shows nothing.</param>
    /// <param name="blocked">
    /// This card is in the set you play from, but it's too low for the pile right now: red cross
    /// (shown on every player's turn).
    /// </param>
    public void SetState(bool revealed, bool selected, bool playable, bool blocked = false)
    {
        _cross.Visible = blocked && revealed;
        _rim.Visible = selected || playable;
        _rimMaterial.AlbedoColor = selected ? SelectedRim : PlayableRim;

        if (_faceText is not null)
        {
            _faceText.Text = revealed ? _text : "";
            _faceMaterial.AlbedoColor = selected ? SelectedColor : playable ? PlayableColor : _baseColor;
            return;
        }

        var texture = revealed ? _faceTexture : LoadTexture(AssetManifest.CardHiddenFacePath);
        _faceMaterial.AlbedoTexture = texture;
        _faceMaterial.EmissionTexture = texture;
        _faceMaterial.AlbedoColor = selected ? SelectedTint : blocked && revealed ? BlockedTint : Colors.White;
    }

    /// <summary>A chunky cartoon X: red strokes with a dark outline and rounded ends, transparent elsewhere.</summary>
    private static ImageTexture CrossTexture()
    {
        const int w = 128, h = 178;
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var a1 = new Vector2(16f, 22f);
        var b1 = new Vector2(w - 16f, h - 22f);
        var a2 = new Vector2(w - 16f, 22f);
        var b2 = new Vector2(16f, h - 22f);
        const float red = 11f, ink = 16f;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(DistanceToSegment(p, a1, b1), DistanceToSegment(p, a2, b2));
                if (d > ink)
                    continue;
                var c = d > red ? CrossInk : CrossRed;
                c.A = Mathf.Clamp(ink - d, 0f, 1f); // soft outer edge
                if (d > red - 1f && d <= red)
                    c = CrossRed.Lerp(CrossInk, d - (red - 1f)); // blend red into the outline
                image.SetPixel(x, y, c);
            }
        }

        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }

    private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0f, 1f);
        return p.DistanceTo(a + ab * t);
    }

    public void MoveTo(Transform3D target, double seconds)
    {
        _tween?.Kill();
        if (seconds <= 0)
        {
            GlobalTransform = target;
            return;
        }

        _tween = CreateTween();
        _tween.TweenProperty(this, "global_transform", target, seconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
    }

    private static Texture2D? LoadTexture(string path)
    {
        if (!Textures.TryGetValue(path, out var texture))
        {
            texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
            Textures[path] = texture;
        }

        return texture;
    }

    private static string FaceText(Card card) => card.Power switch
    {
        PowerKind.Reset => "RESET",
        PowerKind.SeeThrough => "SEE\nTHRU",
        PowerKind.Reverse => "REVERSE",
        PowerKind.Burn => "BURN",
        _ => card.Rank!.Value.ToString(),
    };

    // ---- meshes ---------------------------------------------------------------------------------

    /// <summary>
    /// Outline of a rounded rectangle in the card's X/Z plane, going round the card once.
    /// </summary>
    private static List<Vector2> RoundedOutline(float width, float length, float radius, int cornerSegments = 6)
    {
        var points = new List<Vector2>();
        float hx = width / 2f - radius;
        float hz = length / 2f - radius;
        // Corner centres, in order round the card, with the angle each corner's arc starts at.
        (float x, float z, float start)[] corners =
        {
            (hx, hz, 0f), (-hx, hz, Mathf.Pi / 2f), (-hx, -hz, Mathf.Pi), (hx, -hz, Mathf.Pi * 1.5f),
        };
        foreach (var (x, z, start) in corners)
        {
            for (int i = 0; i <= cornerSegments; i++)
            {
                float a = start + Mathf.Pi / 2f * i / cornerSegments;
                points.Add(new Vector2(x + Mathf.Cos(a) * radius, z + Mathf.Sin(a) * radius));
            }
        }

        return points;
    }

    /// <summary>
    /// The card: surface 0 = face (top, +Y, UV top of the image at -Z, the far edge for its owner),
    /// surface 1 = back (bottom, mirrored so it reads correctly when the card is flipped over),
    /// surface 2 = the edge.
    /// </summary>
    private static Mesh BuildCardMesh()
    {
        var outline = RoundedOutline(Width, Length, CornerRadius);
        float top = Thickness / 2f;
        var mesh = new ArrayMesh();

        Vector2 FaceUv(Vector2 p) => new(p.X / Width + 0.5f, p.Y / Length + 0.5f);
        Vector2 BackUv(Vector2 p) => new(0.5f - p.X / Width, p.Y / Length + 0.5f);

        AddCap(mesh, outline, top, Vector3.Up, FaceUv);
        AddCap(mesh, outline, -top, Vector3.Down, BackUv);

        var edge = new SurfaceTool();
        edge.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < outline.Count; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Count];
            var normal = new Vector3(b.Y - a.Y, 0f, a.X - b.X).Normalized();
            var a0 = new Vector3(a.X, -top, a.Y);
            var a1 = new Vector3(a.X, top, a.Y);
            var b0 = new Vector3(b.X, -top, b.Y);
            var b1 = new Vector3(b.X, top, b.Y);
            foreach (var v in new[] { a0, a1, b1, a0, b1, b0 })
            {
                edge.SetNormal(normal);
                edge.AddVertex(v);
            }
        }
        edge.Commit(mesh);
        return mesh;
    }

    /// <summary>A flat cap (triangle fan from the centre; the outline is convex) as a new surface.</summary>
    private static void AddCap(ArrayMesh mesh, List<Vector2> outline, float y, Vector3 normal,
        System.Func<Vector2, Vector2> uv)
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < outline.Count; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Count];
            foreach (var p in new[] { Vector2.Zero, a, b })
            {
                tool.SetNormal(normal);
                tool.SetUV(uv(p));
                tool.AddVertex(new Vector3(p.X, y, p.Y));
            }
        }
        tool.Commit(mesh);
    }

    /// <summary>A flat rounded ring around the card's edge (in its middle plane), for the selection rim.</summary>
    private static Mesh BuildRimMesh()
    {
        var inner = RoundedOutline(Width - 0.0005f, Length - 0.0005f, CornerRadius);
        var outer = RoundedOutline(Width + RimWidth * 2f, Length + RimWidth * 2f, CornerRadius + RimWidth);
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < inner.Count; i++)
        {
            int j = (i + 1) % inner.Count;
            var i0 = new Vector3(inner[i].X, 0f, inner[i].Y);
            var i1 = new Vector3(inner[j].X, 0f, inner[j].Y);
            var o0 = new Vector3(outer[i].X, 0f, outer[i].Y);
            var o1 = new Vector3(outer[j].X, 0f, outer[j].Y);
            foreach (var v in new[] { i0, o0, o1, i0, o1, i1 })
            {
                tool.SetNormal(Vector3.Up);
                tool.AddVertex(v);
            }
        }

        return tool.Commit();
    }
}
