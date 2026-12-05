using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Short centre-screen notice when a power card (or four of a kind) takes effect: a big title and
/// one line of detail. Pops in, holds, fades out in under a second so it's gone before the next
/// player's turn lands. A new popup replaces the current one immediately rather than queueing.
/// Clicks pass straight through it.
/// </summary>
public partial class PowerPopup : CenterContainer
{
    // Total ≈ 0.95 s. A bot turn is ~1.05 s (GameDirector.BotThinkSeconds + MoveSeconds).
    private const double PopInSeconds = 0.12;
    private const double HoldSeconds = 0.45;
    private const double FadeSeconds = 0.38;

    private Label _title = null!;
    private Label _detail = null!;
    private Tween? _tween;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // Fill the screen but centre a little above the middle: nearer the pile, and clear of
        // the Pick up pile button in the exact centre.
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -240f;
        Visible = false;

        var panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        var box = new StyleBoxFlat { BgColor = new Color(0.08f, 0.08f, 0.1f, 0.85f) };
        box.SetCornerRadiusAll(14);
        box.SetContentMarginAll(22f);
        box.BorderColor = new Color(0.98f, 0.78f, 0.25f);
        box.SetBorderWidthAll(3);
        panel.AddThemeStyleboxOverride("panel", box);
        AddChild(panel);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);

        _title = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _title.AddThemeFontSizeOverride("font_size", 64);
        _title.AddThemeColorOverride("font_color", new Color(0.98f, 0.78f, 0.25f));
        column.AddChild(_title);

        _detail = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        _detail.AddThemeFontSizeOverride("font_size", 26);
        column.AddChild(_detail);
    }

    public void Pop(string title, string detail)
    {
        _title.Text = title;
        _detail.Text = detail;

        _tween?.Kill();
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
        _tween.TweenCallback(Callable.From(() => { Visible = false; }));
    }
}
