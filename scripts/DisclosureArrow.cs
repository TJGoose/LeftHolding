using Godot;

namespace LeftHolding.Game;

/// <summary>Small triangle drawn in code (fonts may not have arrow glyphs). Points up or down.</summary>
public partial class DisclosureArrow : Control
{
    private bool _pointsUp = true;

    public bool PointsUp
    {
        get => _pointsUp;
        set
        {
            _pointsUp = value;
            QueueRedraw();
        }
    }

    public Color Colour { get; set; } = new(0.9f, 0.9f, 0.9f);

    public override void _Draw()
    {
        var s = Size;
        Vector2[] points = _pointsUp
            ? new[] { new Vector2(s.X / 2f, 0f), new Vector2(s.X, s.Y), new Vector2(0f, s.Y) }
            : new[] { new Vector2(0f, 0f), new Vector2(s.X, 0f), new Vector2(s.X / 2f, s.Y) };
        DrawColoredPolygon(points, Colour);
    }
}
