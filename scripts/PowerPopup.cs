using System;
using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Centre-screen notice when a power card (or four of a kind) takes effect, or another player picks up:
/// a big title and one line of detail, in an accent colour (gold by default; red for pickups). Popups queue and show one after another, each long enough to read.
/// GameDirector holds bot turns back until the current popup has been read
/// (<see cref="SecondsUntilRead"/>), so the queue stays in step with the game.
/// Clicks pass straight through.
/// </summary>
public partial class PowerPopup : CenterContainer
{
    private const double PopInSeconds = 0.15;
    private const double HoldSeconds = 1.4;
    private const double FadeSeconds = 0.45;
    private const double TotalSeconds = PopInSeconds + HoldSeconds + FadeSeconds;

    /// <summary>Time from appearing until it starts to fade, i.e. the time it's fully readable.</summary>
    private const double ReadSeconds = PopInSeconds + HoldSeconds;

    public static readonly Color Gold = new(0.98f, 0.78f, 0.25f);
    public static readonly Color Red = new(1f, 0.32f, 0.28f);

    private readonly Queue<(string Title, string Detail, Color Accent)> _queue = new();
    private StyleBoxFlat _box = null!;
    private Label _title = null!;
    private Label _detail = null!;
    private Tween? _tween;

    /// <summary>
    /// Seconds until every popup currently showing or queued has been fully readable for its hold
    /// time (fading out doesn't count). Zero when nothing is pending.
    /// </summary>
    public double SecondsUntilRead
    {
        get
        {
            double current = _tween is not null && _tween.IsValid()
                ? Math.Max(0.0, ReadSeconds - _tween.GetTotalElapsedTime())
                : 0.0;
            // Each queued popup waits for the current one to finish fading, then needs its own read time.
            double queued = _queue.Count == 0 ? 0.0 : (current > 0.0 ? FadeSeconds : 0.0) +
                                                     (_queue.Count - 1) * TotalSeconds + ReadSeconds;
            return current + queued;
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Fill the screen but centre a little above the middle: nearer the pile, and clear of
        // the Pick up pile button in the exact centre.
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -240f;
        Visible = false;

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        _box = new StyleBoxFlat { BgColor = new Color(0.08f, 0.08f, 0.1f, 0.85f) };
        _box.SetCornerRadiusAll(14);
        _box.SetContentMarginAll(22f);
        _box.BorderColor = Gold;
        _box.SetBorderWidthAll(3);
        panel.AddThemeStyleboxOverride("panel", _box);
        AddChild(panel);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);

        _title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontSizeOverride("font_size", 64);
        _title.AddThemeColorOverride("font_color", Gold);
        column.AddChild(_title);

        _detail = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _detail.AddThemeFontSizeOverride("font_size", 26);
        column.AddChild(_detail);
    }

    /// <summary>Queues a popup; it shows straight away if nothing else is showing.</summary>
    /// <param name="accent">Border and title colour; defaults to <see cref="Gold"/>.</param>
    public void Pop(string title, string detail, Color? accent = null)
    {
        _queue.Enqueue((title, detail, accent ?? Gold));
        if (_tween is null || !_tween.IsValid())
            ShowNext();
    }

    /// <summary>Drops everything showing or queued (e.g. new game).</summary>
    public void Clear()
    {
        _queue.Clear();
        _tween?.Kill();
        _tween = null;
        Visible = false;
    }

    private void ShowNext()
    {
        _tween = null;
        if (_queue.Count == 0)
        {
            Visible = false;
            return;
        }

        var (title, detail, accent) = _queue.Dequeue();
        _title.Text = title;
        _box.BorderColor = accent;
        _title.AddThemeColorOverride("font_color", accent);
        _detail.Text = detail;

        Visible = true;
        PivotOffset = Size / 2f;
        Scale = new Vector2(0.7f, 0.7f);
        Modulate = new Color(1f, 1f, 1f, 0f);

        _tween = CreateTween();
        _tween.TweenProperty(this, "scale", Vector2.One, PopInSeconds)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _tween.Parallel().TweenProperty(this, "modulate:a", 1f, PopInSeconds);
        _tween.TweenInterval(HoldSeconds);
        _tween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        _tween.TweenCallback(Callable.From(ShowNext));
    }
}
