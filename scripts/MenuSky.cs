using System;
using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The main menu's backdrop, drawn in code: a light-blue sky gradient, soft sun rays turning slowly
/// behind the title, and puffy cartoon clouds drifting across. Fills its parent; ignores the mouse.
/// </summary>
public partial class MenuSky : Control
{
    public static readonly Color SkyTop = new("#7cc8f0");
    public static readonly Color SkyBottom = new("#d2effc");

    private const int RayCount = 18;
    private const float RaySpeed = 0.04f; // radians per second
    private static readonly Color RayColour = new(1f, 1f, 1f, 0.13f);
    private static readonly Color CloudColour = new(1f, 1f, 1f, 0.92f);
    private static readonly Color CloudShade = new(0.78f, 0.9f, 0.98f, 0.92f);

    /// <summary>Where the rays come from, as a fraction of the screen (behind the title).</summary>
    public Vector2 RayCentre { get; set; } = new(0.5f, 0.24f);

    private readonly List<Cloud> _clouds = new();
    private float _rayAngle;

    private sealed class Cloud
    {
        public float X;      // pixels
        public float Y;      // fraction of the screen height
        public float Scale;
        public float Speed;  // pixels per second
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var random = new Random(3);
        float[] heights = { 0.09f, 0.2f, 0.33f, 0.52f, 0.7f, 0.86f };
        foreach (float y in heights)
        {
            _clouds.Add(new Cloud
            {
                X = (float)random.NextDouble() * 1600f,
                Y = y,
                Scale = 0.6f + (float)random.NextDouble() * 0.7f,
                Speed = 6f + (float)random.NextDouble() * 10f,
            });
        }
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _rayAngle = (_rayAngle + RaySpeed * dt) % Mathf.Tau;
        float width = Size.X;
        foreach (var cloud in _clouds)
        {
            cloud.X += cloud.Speed * dt;
            if (cloud.X > width + 220f * cloud.Scale)
                cloud.X = -220f * cloud.Scale;
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;

        // Sky gradient (a few horizontal bands are plenty smooth at this size).
        const int bands = 48;
        for (int i = 0; i < bands; i++)
        {
            float y0 = size.Y * i / bands;
            float y1 = size.Y * (i + 1) / bands;
            DrawRect(new Rect2(0f, y0, size.X, y1 - y0 + 1f), SkyTop.Lerp(SkyBottom, (i + 0.5f) / bands));
        }

        // Sun rays: alternating soft wedges.
        var centre = RayCentre * size;
        float reach = size.Length();
        for (int i = 0; i < RayCount; i++)
        {
            float a0 = _rayAngle + Mathf.Tau * i / RayCount;
            float a1 = a0 + Mathf.Tau / RayCount * 0.5f;
            DrawColoredPolygon(new[]
            {
                centre,
                centre + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * reach,
                centre + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * reach,
            }, RayColour);
        }

        foreach (var cloud in _clouds)
            DrawCloud(new Vector2(cloud.X, cloud.Y * size.Y), cloud.Scale);
    }

    /// <summary>A puffy cartoon cloud: overlapping circles on a flat base, with a soft shadow underneath.</summary>
    private void DrawCloud(Vector2 at, float scale)
    {
        (float x, float y, float r)[] puffs =
        {
            (-70f, 10f, 34f), (-30f, -14f, 46f), (24f, -22f, 54f), (74f, 0f, 38f), (104f, 14f, 26f),
        };

        // Shade first, nudged down, then the white on top.
        foreach (var (x, y, r) in puffs)
            DrawCircle(at + new Vector2(x, y + 8f) * scale, r * scale, CloudShade);
        DrawRect(new Rect2(at + new Vector2(-96f, 8f) * scale, new Vector2(214f, 34f) * scale), CloudShade);

        foreach (var (x, y, r) in puffs)
            DrawCircle(at + new Vector2(x, y) * scale, r * scale, CloudColour);
        DrawRect(new Rect2(at + new Vector2(-96f, 0f) * scale, new Vector2(214f, 34f) * scale), CloudColour);
    }
}
