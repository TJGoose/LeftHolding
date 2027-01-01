using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The sub-menu screen from the developer's art (art-source/menu/settings_mockup.png): the title screen's
/// scene behind, a wooden frame in front (assets/ui/menu/pane_tabs.png or pane_single.png) with the
/// screen's name and icon on its plaque, a red close button on its top-right corner, and pill buttons
/// under it. Screens fill in <see cref="Content"/> (the parchment), <see cref="TabColumn"/> (the dark wood
/// column of the tabbed frame) and <see cref="BottomLeft"/> / <see cref="BottomRight"/>.
///
/// The frame keeps its shape and is fitted to the window; the pieces are placed over it from where they
/// sit in the frame image (the Rect2s below, in the image's pixels). Without the art it falls back to the
/// sky and a cream card.
/// </summary>
public partial class MenuPanel : Control
{
    /// <summary>Tabs: wide frame with the tab column. Single: wide frame, one parchment. Portrait: a tall frame
    /// (frame_9.png stretched as a nine-patch, plaque laid on top), for a column of controls.</summary>
    public enum Kind { Tabs, Single, Portrait }

    private const string TabsPane = MenuStyle.MenuArt + "pane_tabs.png";
    private const string SinglePane = MenuStyle.MenuArt + "pane_single.png";
    private static readonly Vector2 PaneSize = new(1536f, 1024f);

    // Where things are in the frame images (pixels of the 1536 x 1024 art).
    private static readonly Rect2 TabsParchment = new(484f, 218f, 946f, 708f);
    private static readonly Rect2 TabsColumn = new(108f, 228f, 356f, 690f);
    private static readonly Rect2 TabsPlaque = new(470f, 40f, 600f, 116f);
    private static readonly Vector2 TabsCorner = new(1462f, 172f);
    private static readonly Rect2 SingleParchment = new(190f, 215f, 1156f, 712f);
    private static readonly Rect2 SinglePlaque = new(500f, 40f, 530f, 116f);
    private static readonly Vector2 SingleCorner = new(1372f, 172f);

    // The portrait frame (frame_9.png / frame_plaque.png, tools/textures/menu_art.py), in their pixels.
    private const string PortraitFrame = MenuStyle.MenuArt + "frame_9.png";
    private const string PortraitPlaque = MenuStyle.MenuArt + "frame_plaque.png";
    private const int PortraitMargin = 230;                       // nine-patch margins, every side
    private const float PortraitWidth = 1150f;                    // drawn this wide (texture px), then scaled
    private const float PortraitAspect = 0.83f;                   // frame width / height on screen
    private static readonly Vector4 PortraitParchmentInset = new(70f, 100f, 70f, 82f);   // left, top, right, bottom
    private const float PlaqueRise = 115f;                        // how far the plaque sticks up over the frame
    private static readonly Rect2 PortraitPlaqueText = new(145f, 40f, 530f, 116f);       // in frame_plaque.png (text sits a little low: the letters look high when centred)
    private static readonly Vector2 PortraitCornerInset = new(44f, 57f);                 // from the top-right

    private readonly Kind _kind;
    private readonly string _title;
    private readonly string _icon;

    private TextureRect? _pane;
    private NinePatchRect? _frame;
    private TextureRect? _plaque;
    private Control? _fallbackCard;
    private HBoxContainer _titleRow = null!;
    private Label _titleLabel = null!;
    private TextureRect _titleIcon = null!;
    private Button _close = null!;

    /// <summary>The parchment: put the screen's controls in here.</summary>
    public MarginContainer Content { get; private set; } = null!;

    /// <summary>The dark wood column of the tabbed frame (tab buttons go here). Null for the single frame.</summary>
    public VBoxContainer? TabColumn { get; private set; }

    /// <summary>Under the frame, left (Back).</summary>
    public HBoxContainer BottomLeft { get; private set; } = null!;

    /// <summary>Under the frame, right (Reset Defaults, Start game).</summary>
    public HBoxContainer BottomRight { get; private set; } = null!;

    /// <summary>The red close button on the frame's corner.</summary>
    public event Action? ClosePressed;

    /// <summary>Size of the frame on screen, as a fraction of the frame image (for scaling its contents).</summary>
    public float FrameScale { get; private set; } = 1f;

    public MenuPanel(Kind kind, string title, string icon)
    {
        _kind = kind;
        _title = title;
        _icon = icon;
    }

    public MenuPanel() : this(Kind.Single, "", "gear")
    {
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = MenuStyle.CartoonTheme;
        MouseFilter = MouseFilterEnum.Ignore;

        AddBackground();

        string panePath = _kind == Kind.Tabs ? TabsPane : SinglePane;
        if (_kind == Kind.Portrait && MenuStyle.LoadTexture(PortraitFrame) != null && MenuStyle.LoadTexture(PortraitPlaque) != null)
        {
            _frame = new NinePatchRect
            {
                Texture = MenuStyle.LoadTexture(PortraitFrame),
                PatchMarginLeft = PortraitMargin,
                PatchMarginTop = PortraitMargin,
                PatchMarginRight = PortraitMargin,
                PatchMarginBottom = PortraitMargin,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(_frame);
            _plaque = new TextureRect
            {
                Texture = MenuStyle.LoadTexture(PortraitPlaque),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(_plaque);
        }
        else if (_kind != Kind.Portrait && MenuStyle.LoadTexture(panePath) != null)
        {
            _pane = new TextureRect
            {
                Texture = MenuStyle.LoadTexture(panePath),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            AddChild(_pane);
        }
        if (_pane == null && _frame == null)
        {
            _fallbackCard = new Panel { MouseFilter = MouseFilterEnum.Ignore };
            _fallbackCard.AddThemeStyleboxOverride("panel", MenuStyle.Block(MenuStyle.Cream, edge: 10f, radius: 30, borderWidth: 6));
            AddChild(_fallbackCard);
        }

        _titleRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_titleRow);
        _titleIcon = new TextureRect
        {
            Texture = MenuStyle.Icon(_icon),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SelfModulate = MenuStyle.Yellow,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _titleRow.AddChild(_titleIcon);
        _titleLabel = new Label { Text = _title, VerticalAlignment = VerticalAlignment.Center };
        if (MenuStyle.DisplayFont is { } font)
            _titleLabel.AddThemeFontOverride("font", font);
        _titleLabel.AddThemeColorOverride("font_color", MenuStyle.Cream);
        _titleLabel.AddThemeColorOverride("font_outline_color", MenuStyle.Ink);
        _titleLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.35f));
        _titleRow.AddChild(_titleLabel);

        Content = new MarginContainer();
        AddChild(Content);

        if (_kind == Kind.Tabs)
        {
            TabColumn = new VBoxContainer();
            AddChild(TabColumn);
        }

        BottomLeft = new HBoxContainer();
        BottomLeft.AddThemeConstantOverride("separation", 16);
        AddChild(BottomLeft);
        BottomRight = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        BottomRight.AddThemeConstantOverride("separation", 16);
        AddChild(BottomRight);

        _close = MenuStyle.RoundIconButton("close", "Close", MenuStyle.RedPill);
        _close.Pressed += () => ClosePressed?.Invoke();
        AddChild(_close);
        _close.Resized += Layout;

        Resized += Layout;
        Layout();
    }

    private void AddBackground()
    {
        const string path = MenuStyle.MenuArt + "background.jpg";
        if (MenuStyle.LoadTexture(path) == null)
        {
            AddChild(new MenuSky { RayCentre = new Vector2(0.5f, 0.06f) });
            return;
        }

        var background = new TextureRect
        {
            Texture = MenuStyle.LoadTexture(path),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void Layout()
    {
        var size = Size;
        if (size.X < 1f || size.Y < 1f)
            return;

        if (_kind == Kind.Portrait)
        {
            LayoutPortrait(size);
            return;
        }

        // The frame: as big as fits in 86% x 80% of the window, near the top (the buttons go under it).
        float scale = Mathf.Min(size.X * 0.86f / PaneSize.X, size.Y * 0.8f / PaneSize.Y);
        FrameScale = scale;
        var frameSize = PaneSize * scale;
        var origin = new Vector2((size.X - frameSize.X) / 2f, size.Y * 0.025f);
        Rect2 Map(Rect2 r) => new(origin + r.Position * scale, r.Size * scale);

        if (_pane != null)
        {
            _pane.Position = origin;
            _pane.Size = frameSize;
        }

        bool tabs = _kind == Kind.Tabs;
        var parchment = Map(tabs ? TabsParchment : SingleParchment);
        if (_fallbackCard != null)
        {
            _fallbackCard.Position = parchment.Position - new Vector2(20f, 20f);
            _fallbackCard.Size = parchment.Size + new Vector2(40f, 40f);
        }

        PlaceTitle(Map(tabs ? TabsPlaque : SinglePlaque));

        Content.Position = parchment.Position;
        Content.Size = parchment.Size;
        int margin = Mathf.RoundToInt(28f * scale / 0.7f);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            Content.AddThemeConstantOverride($"margin_{side}", margin);

        if (TabColumn != null)
        {
            var column = Map(TabsColumn);
            TabColumn.Position = column.Position;
            TabColumn.Size = column.Size;
            TabColumn.AddThemeConstantOverride("separation", Mathf.RoundToInt(column.Size.Y * 0.035f));
        }

        var corner = origin + (tabs ? TabsCorner : SingleCorner) * scale;
        _close.Position = corner - _close.Size / 2f;

        // Under the frame: Back on the left, the rest on the right, lined up with the frame's edges.
        float buttonsTop = origin.Y + frameSize.Y + size.Y * 0.015f;
        float inset = frameSize.X * 0.06f;
        BottomLeft.Position = new Vector2(origin.X + inset, buttonsTop);
        BottomRight.Position = new Vector2(origin.X + frameSize.X - inset - BottomRight.Size.X, buttonsTop);
        BottomRight.Resized -= Layout;
        BottomRight.Resized += Layout;
    }

    /// <summary>The screen's name and icon, as big as the plaque allows: 62% of its height, smaller if the
    /// name is long.</summary>
    private void PlaceTitle(Rect2 plaque)
    {
        _titleRow.Position = plaque.Position;
        _titleRow.Size = plaque.Size;
        float iconSize = plaque.Size.Y * 0.7f;
        float gap = plaque.Size.Y * 0.15f;
        float room = plaque.Size.X * 0.9f - iconSize - gap;
        int titleSize = Mathf.RoundToInt(plaque.Size.Y * 0.62f);
        var titleFont = _titleLabel.GetThemeFont("font");
        while (titleSize > 12 && titleFont.GetStringSize(_title, HorizontalAlignment.Left, -1, titleSize).X > room)
            titleSize--;
        _titleLabel.AddThemeFontSizeOverride("font_size", titleSize);
        _titleLabel.AddThemeConstantOverride("outline_size", Mathf.Max(4, titleSize / 7));
        _titleLabel.AddThemeConstantOverride("shadow_offset_y", Mathf.Max(2, titleSize / 14));
        _titleIcon.CustomMinimumSize = new Vector2(iconSize, iconSize);
        _titleRow.AddThemeConstantOverride("separation", Mathf.RoundToInt(gap));
    }

    /// <summary>The tall frame: 93% of the window high (plaque included), PortraitAspect wide, centred.
    /// The nine-patch is drawn at PortraitWidth texture pixels and scaled, so its corners keep their look.</summary>
    private void LayoutPortrait(Vector2 size)
    {
        float total = size.Y * 0.93f;
        // total = frame height + plaque rise; frame width = aspect * frame height; scale = width / PortraitWidth.
        float frameHeight = total / (1f + PlaqueRise * PortraitAspect / PortraitWidth);
        float frameWidth = Mathf.Min(frameHeight * PortraitAspect, size.X * 0.92f);
        float scale = frameWidth / PortraitWidth;
        FrameScale = scale;
        var origin = new Vector2((size.X - frameWidth) / 2f, size.Y * 0.035f + PlaqueRise * scale);
        var frameSize = new Vector2(frameWidth, frameHeight);

        if (_frame != null && _plaque?.Texture is { } plaqueTexture)
        {
            _frame.Position = origin;
            _frame.Scale = new Vector2(scale, scale);
            _frame.Size = frameSize / scale;
            var plaqueSize = plaqueTexture.GetSize() * scale;
            _plaque.Position = new Vector2(origin.X + (frameWidth - plaqueSize.X) / 2f, origin.Y - PlaqueRise * scale);
            _plaque.Size = plaqueSize;
            PlaceTitle(new Rect2(_plaque.Position + PortraitPlaqueText.Position * scale, PortraitPlaqueText.Size * scale));
        }
        else
        {
            PlaceTitle(new Rect2(origin - new Vector2(0f, 90f), new Vector2(frameWidth, 80f)));
        }

        var inset = PortraitParchmentInset * scale;
        var parchment = new Rect2(origin + new Vector2(inset.X, inset.Y),
            frameSize - new Vector2(inset.X + inset.Z, inset.Y + inset.W));
        if (_fallbackCard != null)
        {
            _fallbackCard.Position = parchment.Position - new Vector2(20f, 20f);
            _fallbackCard.Size = parchment.Size + new Vector2(40f, 40f);
        }
        Content.Position = parchment.Position;
        Content.Size = parchment.Size;
        int margin = Mathf.RoundToInt(18f * scale / 0.62f);
        foreach (var side in new[] { "left", "right", "top", "bottom" })
            Content.AddThemeConstantOverride($"margin_{side}", margin);

        var corner = origin + new Vector2(frameWidth - PortraitCornerInset.X * scale, PortraitCornerInset.Y * scale);
        _close.Position = corner - _close.Size / 2f;
        BottomLeft.Visible = BottomLeft.GetChildCount() > 0;
        BottomRight.Visible = BottomRight.GetChildCount() > 0;
    }

    /// <summary>The height pill buttons under the frame should have, for the current window.</summary>
    public float BottomButtonHeight => Mathf.Clamp(Size.Y * 0.09f, 56f, 110f);
}
