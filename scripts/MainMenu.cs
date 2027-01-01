using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Title screen, laid out like the developer's art (art-source/menu/mockup.png): the scene behind
/// (background.jpg, scaled to cover the window), the chipmunk standing on the rock on the left, the wooden
/// "Left Holding" sign top right, and under it the buttons: Single Player (gold), Multi Player (coming
/// soon) and Settings (navy). Bottom left: quit and about. Art: assets/ui/menu/ (tools/textures/menu_art.py).
///
/// Everything is placed as a fraction of the window, so it keeps the same layout at any size; the
/// background crops at the edges rather than stretching. Missing art is left out (the sign falls back to
/// plain text, the background to the cartoon sky).
/// </summary>
public partial class MainMenu : Control
{
    // Layout, as fractions of the window (measured off the mockup).
    private const float ChipmunkFeetX = 0.255f;
    private const float ChipmunkFeetY = 0.865f;
    private const float ChipmunkHeight = 0.74f;   // of the window height
    private const float SignCentreX = 0.745f;
    private const float SignTop = 0.035f;
    private const float SignMaxWidth = 0.44f;     // of the window width
    private const float SignMaxHeight = 0.38f;    // of the window height
    private const float ButtonsCentreX = 0.745f;
    private const float ButtonWidth = 0.32f;      // of the window width
    private const float ButtonHeight = 0.112f;    // of the window height
    private static readonly float[] ButtonCentresY = { 0.515f, 0.645f, 0.77f };

    private TextureRect? _chipmunk;
    private Control? _sign;
    private readonly (Button Button, MenuStyle.PillColours Colours)[] _pills = new (Button, MenuStyle.PillColours)[3];
    private HBoxContainer _corner = null!;
    private Control? _about;

    /// <summary>Raised when Single Player is pressed.</summary>
    public event Action? SinglePlayerPressed;

    /// <summary>Raised when Settings is pressed.</summary>
    public event Action? SettingsPressed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = MenuStyle.CartoonTheme; // tooltips, the about panel

        AddBackground();
        AddChipmunk();
        AddSign();

        var singlePlayer = MenuStyle.PillButton("Single Player", "play", MenuStyle.GoldPill);
        singlePlayer.Pressed += () => SinglePlayerPressed?.Invoke();
        // Not wired up yet.
        var multiPlayer = MenuStyle.PillButton("Multi Player", "group", MenuStyle.NavyPill, "Coming soon");
        multiPlayer.Disabled = true;
        var settings = MenuStyle.PillButton("Settings", "gear", MenuStyle.NavyPill);
        settings.Pressed += () => SettingsPressed?.Invoke();
        _pills[0] = (singlePlayer, MenuStyle.GoldPill);
        _pills[1] = (multiPlayer, MenuStyle.NavyPill);
        _pills[2] = (settings, MenuStyle.NavyPill);
        for (int i = 0; i < _pills.Length; i++)
        {
            var button = _pills[i].Button;
            AddChild(button);
            PopIn(button, 0.35 + 0.08 * i);
        }

        _corner = new HBoxContainer();
        _corner.AddThemeConstantOverride("separation", 18);
        AddChild(_corner);
        var quit = MenuStyle.RoundIconButton("power", "Quit");
        quit.Pressed += () => GetTree().Quit();
        var about = MenuStyle.RoundIconButton("info", "About");
        about.Pressed += ShowAbout;
        _corner.AddChild(quit);
        _corner.AddChild(about);

        Resized += Layout;
        Layout();
        singlePlayer.GrabFocus();
    }

    private void AddBackground()
    {
        const string path = MenuStyle.MenuArt + "background.jpg";
        if (MenuStyle.LoadTexture(path) == null)
        {
            AddChild(new MenuSky());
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

    /// <summary>The chipmunk on the rock: pops up, then breathes (a slow squash and stretch from the feet).</summary>
    private void AddChipmunk()
    {
        const string path = MenuStyle.MenuArt + "chipmunk_hero.png";
        if (MenuStyle.LoadTexture(path) == null)
            return;

        _chipmunk = new TextureRect
        {
            Texture = MenuStyle.LoadTexture(path),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
            Scale = Vector2.Zero,
        };
        AddChild(_chipmunk);

        var pop = _chipmunk.CreateTween();
        pop.TweenInterval(0.15);
        pop.TweenProperty(_chipmunk, "scale", Vector2.One, 0.5)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        pop.TweenCallback(Callable.From(() =>
        {
            var breathe = _chipmunk.CreateTween().SetLoops();
            breathe.TweenProperty(_chipmunk, "scale", new Vector2(1.012f, 0.985f), 1.3)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            breathe.TweenProperty(_chipmunk, "scale", new Vector2(0.992f, 1.015f), 1.3)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }));
    }

    /// <summary>The wooden sign: drops in with a bounce, then gently breathes.</summary>
    private void AddSign()
    {
        const string path = MenuStyle.MenuArt + "title_sign.png";
        if (MenuStyle.LoadTexture(path) != null)
        {
            _sign = new TextureRect
            {
                Texture = MenuStyle.LoadTexture(path),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = MouseFilterEnum.Ignore,
            };
        }
        else
        {
            _sign = MenuStyle.Title("LEFT HOLDING");
        }
        AddChild(_sign);

        _sign.Scale = new Vector2(0.3f, 0.3f);
        _sign.Modulate = new Color(1f, 1f, 1f, 0f);
        var drop = _sign.CreateTween().SetParallel();
        drop.TweenProperty(_sign, "scale", Vector2.One, 0.7).SetTrans(Tween.TransitionType.Elastic).SetEase(Tween.EaseType.Out);
        drop.TweenProperty(_sign, "modulate:a", 1f, 0.25);
        drop.Chain().TweenCallback(Callable.From(() =>
        {
            var breathe = _sign.CreateTween().SetLoops();
            breathe.TweenProperty(_sign, "scale", new Vector2(1.025f, 1.025f), 1.4)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            breathe.TweenProperty(_sign, "scale", Vector2.One, 1.4)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }));
    }

    private static void PopIn(Control control, double delay)
    {
        control.Modulate = new Color(1f, 1f, 1f, 0f);
        var pop = control.CreateTween();
        pop.TweenInterval(delay);
        pop.TweenProperty(control, "modulate:a", 1f, 0.3);
    }

    /// <summary>Places everything for the current window size.</summary>
    private void Layout()
    {
        var size = Size;
        if (size.X < 1f || size.Y < 1f)
            return;

        if (_chipmunk?.Texture is { } chipmunk)
        {
            float h = size.Y * ChipmunkHeight;
            float w = h * chipmunk.GetWidth() / chipmunk.GetHeight();
            _chipmunk.Position = new Vector2(size.X * ChipmunkFeetX - w / 2f, size.Y * ChipmunkFeetY - h);
            _chipmunk.Size = new Vector2(w, h);
            _chipmunk.PivotOffset = new Vector2(w / 2f, h); // squash from the feet
        }

        if (_sign is TextureRect { Texture: { } sign })
        {
            float w = size.X * SignMaxWidth;
            float h = w * sign.GetHeight() / sign.GetWidth();
            if (h > size.Y * SignMaxHeight)
            {
                h = size.Y * SignMaxHeight;
                w = h * sign.GetWidth() / sign.GetHeight();
            }
            _sign.Position = new Vector2(size.X * SignCentreX - w / 2f, size.Y * SignTop);
            _sign.Size = new Vector2(w, h);
            _sign.PivotOffset = new Vector2(w / 2f, h / 2f);
        }
        else if (_sign != null)
        {
            var box = new Vector2(size.X * SignMaxWidth, size.Y * SignMaxHeight);
            _sign.Position = new Vector2(size.X * SignCentreX - box.X / 2f, size.Y * SignTop);
            _sign.Size = box;
            _sign.PivotOffset = box / 2f;
        }

        var pill = new Vector2(size.X * ButtonWidth, size.Y * ButtonHeight);
        for (int i = 0; i < _pills.Length; i++)
        {
            var centre = new Vector2(size.X * ButtonsCentreX, size.Y * ButtonCentresY[i]);
            MenuStyle.SizePill(_pills[i].Button, _pills[i].Colours, new Rect2(centre - pill / 2f, pill));
        }

        _corner.Position = new Vector2(size.X * 0.025f, size.Y - 64f - size.Y * 0.035f);
    }

    /// <summary>A small panel over the menu: what the game is, and the credits the licences ask for.</summary>
    private void ShowAbout()
    {
        if (_about != null)
            return;

        var shade = new ColorRect { Color = new Color(0f, 0f, 0f, 0.45f) };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _about = shade;

        var card = new PanelContainer();
        card.AddThemeStyleboxOverride("panel", MenuStyle.Block(MenuStyle.Cream, edge: 10f, radius: 30, borderWidth: 6));
        shade.AddChild(card);
        MenuStyle.Place(card, new Vector2(0.5f, 0.2f), new Vector2(640f, 0f), alignTop: true);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 12);
        card.AddChild(column);

        var title = MenuStyle.Title("Left Holding", 48);
        column.AddChild(title);
        foreach (var line in new[]
                 {
                     "A cartoon card game where the last one holding cards loses.",
                     "Made with the Godot Engine (MIT licence).",
                     "Fonts: Archivo Black and Fira Sans (SIL Open Font License).",
                 })
        {
            var label = MenuStyle.Caption(line, 22);
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(label);
        }

        var close = MenuStyle.MenuButton("Close");
        close.Pressed += () =>
        {
            shade.QueueFree();
            _about = null;
        };
        column.AddChild(close);
        close.GrabFocus();
    }
}
