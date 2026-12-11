using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The running list of moves, as a small panel in the bottom-left corner. Closed by default: just a
/// "Game log" header bar with an arrow. Clicking the bar opens the log upward (arrow flips).
/// Placeholder styling until the art pass (docs/asset-manifest.md: UI-HUD).
/// </summary>
public partial class GameLogPanel : PanelContainer
{
    private const float PanelWidth = 320f;
    private const float Margin = 16f;
    private const float HeaderHeight = 32f;
    private const float BodyHeight = 200f;
    private const float Padding = 6f;
    private const float Separation = 4f;

    private RichTextLabel _log = null!;
    private DisclosureArrow _arrow = null!;
    private bool _open;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        var style = new StyleBoxFlat { BgColor = new Color(0.08f, 0.08f, 0.1f, 0.75f) };
        style.SetCornerRadiusAll(8);
        style.SetContentMarginAll(Padding);
        AddThemeStyleboxOverride("panel", style);

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", (int)Separation);
        AddChild(column);

        var header = new Button
        {
            Text = "Game log",
            Flat = true,
            Alignment = HorizontalAlignment.Left,
            FocusMode = FocusModeEnum.None, // so Space / Tab don't toggle it
            CustomMinimumSize = new Vector2(0f, HeaderHeight),
            TooltipText = "Show / hide the list of moves",
        };
        header.Pressed += Toggle;
        column.AddChild(header);

        // Arrow pinned to the right end of the header bar.
        _arrow = new DisclosureArrow { MouseFilter = MouseFilterEnum.Ignore, PointsUp = true };
        header.AddChild(_arrow);
        _arrow.AnchorLeft = 1f;
        _arrow.AnchorRight = 1f;
        _arrow.AnchorTop = 0.5f;
        _arrow.AnchorBottom = 0.5f;
        _arrow.OffsetLeft = -26f;
        _arrow.OffsetRight = -12f;
        _arrow.OffsetTop = -6f;
        _arrow.OffsetBottom = 6f;

        _log = new RichTextLabel
        {
            CustomMinimumSize = new Vector2(0f, BodyHeight),
            ScrollFollowing = true,
            BbcodeEnabled = false,
            Visible = false,
            MouseFilter = MouseFilterEnum.Stop, // lets the mouse wheel scroll it while open
        };
        column.AddChild(_log);

        Fit();
    }

    public void Append(string line) => _log.AppendText(line + "\n");

    public void Clear() => _log.Clear();

    private void Toggle()
    {
        _open = !_open;
        _log.Visible = _open;
        _arrow.PointsUp = !_open; // closed: "open upward"; open: "close"
        Fit();
    }

    /// <summary>
    /// Pins the panel to the bottom-left corner with a margin, sized for its current state.
    /// Offsets are set explicitly (a container doesn't shrink back on its own when content hides).
    /// </summary>
    private void Fit()
    {
        float height = Padding * 2f + HeaderHeight + (_open ? Separation + BodyHeight : 0f);

        AnchorLeft = 0f;
        AnchorRight = 0f;
        AnchorTop = 1f;
        AnchorBottom = 1f;
        GrowHorizontal = GrowDirection.End;
        GrowVertical = GrowDirection.Begin;
        OffsetLeft = Margin;
        OffsetRight = Margin + PanelWidth;
        OffsetBottom = -Margin;
        OffsetTop = -Margin - height;
    }
}
