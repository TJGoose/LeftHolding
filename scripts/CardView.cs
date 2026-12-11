using Godot;
using LeftHolding.Core;

namespace LeftHolding.Game;

/// <summary>
/// Placeholder card: a thin grey slab with its value printed on the face and "BACK" underneath.
/// Face is +Y in local space. The face text is only filled in when the local player is allowed
/// to see the card, so hidden cards can't leak even if the camera looks underneath.
/// Replace with real card art later (see docs/asset-manifest.md: CARD-FACE / CARD-BACK).
/// </summary>
public partial class CardView : Node3D
{
    public const float Width = 0.063f;
    public const float Length = 0.088f;
    public const float Thickness = 0.002f;

    private static readonly Color NumberColor = new(0.86f, 0.86f, 0.84f);
    private static readonly Color PowerColor = new(0.62f, 0.62f, 0.66f);
    private static readonly Color SelectedColor = new(0.95f, 0.85f, 0.45f);
    private static readonly Color PlayableColor = new(0.78f, 0.92f, 0.78f);

    private Label3D _face = null!;
    private StandardMaterial3D _material = null!;
    private Color _baseColor;
    private string _text = "";
    private Tween? _tween;
    private CollisionShape3D _hitArea = null!;
    private bool _focused;

    public int CardId { get; private set; }

    public static CardView Create(Card card)
    {
        var view = new CardView { CardId = card.Id, Name = $"Card{card.Id}" };
        view._text = FaceText(card);
        view._baseColor = card.IsPower ? PowerColor : NumberColor;
        view._material = new StandardMaterial3D { AlbedoColor = view._baseColor, Roughness = 0.8f };

        view.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Width, Thickness, Length) },
            MaterialOverride = view._material,
        });

        view._face = new Label3D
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
        view.AddChild(view._face);

        view.AddChild(new Label3D
        {
            Text = "BACK",
            FontSize = 20,
            PixelSize = 0.0005f,
            Modulate = new Color(0.25f, 0.25f, 0.25f),
            OutlineSize = 0,
            DoubleSided = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0f, -(Thickness / 2f + 0.0005f), 0f),
            RotationDegrees = new Vector3(90f, 0f, 0f),
        });

        // Click target for the director's ray cast.
        var area = new Area3D();
        view._hitArea = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(Width, 0.01f, Length) } };
        area.AddChild(view._hitArea);
        view.AddChild(area);

        return view;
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

    public void SetState(bool revealed, bool selected, bool playable)
    {
        _face.Text = revealed ? _text : "";
        _material.AlbedoColor = selected ? SelectedColor : playable ? PlayableColor : _baseColor;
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

    private static string FaceText(Card card) => card.Power switch
    {
        PowerKind.Reset => "RESET",
        PowerKind.SeeThrough => "SEE\nTHRU",
        PowerKind.Reverse => "REVERSE",
        PowerKind.Burn => "BURN",
        _ => card.Rank!.Value.ToString(),
    };
}
