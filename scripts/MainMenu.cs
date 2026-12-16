using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// Title screen: a light-blue cartoon sky (<see cref="MenuSky"/>), the "LEFT HOLDING" logo, the chipmunk
/// cast in poses around it, and chunky buttons (<see cref="MenuStyle.FancyButton"/>): Single Player,
/// Multi Player (coming soon), Settings. Art: assets/ui/menu/ (tools/blender/render_menu.py). Anything
/// missing is just left out (the logo falls back to plain text).
/// </summary>
public partial class MainMenu : Control
{
    /// <summary>
    /// The cast: image, where its feet go (fraction of the screen), height in pixels, whether to mirror
    /// it so it faces the middle, and its idle-bob phase.
    /// </summary>
    private static readonly (string File, Vector2 Feet, float Height, bool Mirror, float Phase)[] Cast =
    {
        ("chipmunk_peaches_point", new Vector2(0.15f, 0.56f), 320f, false, 0.0f),  // pointing at the title
        ("chipmunk_honey_cheer", new Vector2(0.86f, 0.56f), 320f, false, 0.6f),
        ("chipmunk_cocoa_cards", new Vector2(0.09f, 0.985f), 300f, true, 1.3f),
        ("chipmunk_chestnut_wave", new Vector2(0.25f, 0.985f), 280f, true, 2.1f),
        ("chipmunk_pebble_stack", new Vector2(0.84f, 0.985f), 320f, false, 2.8f),  // left holding the cards
    };

    /// <summary>Raised when Single Player is pressed.</summary>
    public event Action? SinglePlayerPressed;

    /// <summary>Raised when Settings is pressed.</summary>
    public event Action? SettingsPressed;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Theme = MenuStyle.CartoonTheme; // tooltips etc.
        AddChild(new MenuSky());

        AddLogo();

        float delay = 0.25f;
        foreach (var (file, feet, height, mirror, phase) in Cast)
        {
            MenuStyle.AddCharacter(this, file, feet, height, mirror, phase, delay);
            delay += 0.08f;
        }

        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 22);
        AddChild(column);
        MenuStyle.Place(column, new Vector2(0.5f, 0.47f), new Vector2(MenuStyle.FancyButtonWidth, 0f), alignTop: true);

        var singlePlayer = MenuStyle.FancyButton("Single Player");
        singlePlayer.Pressed += () => SinglePlayerPressed?.Invoke();
        column.AddChild(singlePlayer);

        // Not wired up yet.
        var multiPlayer = MenuStyle.FancyButton("Multi Player", "Coming soon");
        multiPlayer.Disabled = true;
        column.AddChild(multiPlayer);

        var settings = MenuStyle.FancyButton("Settings");
        settings.Pressed += () => SettingsPressed?.Invoke();
        column.AddChild(settings);

        singlePlayer.GrabFocus();
    }

    /// <summary>The title logo, dropping in with a bounce and then gently breathing.</summary>
    private void AddLogo()
    {
        const string path = MenuStyle.MenuArt + "logo.png";
        if (!ResourceLoader.Exists(path))
        {
            var title = MenuStyle.Title("LEFT HOLDING");
            AddChild(title);
            MenuStyle.Place(title, new Vector2(0.5f, 0.05f), new Vector2(900f, 140f), alignTop: true);
            return;
        }

        var texture = GD.Load<Texture2D>(path);
        const float width = 700f;
        float height = width * texture.GetHeight() / texture.GetWidth();
        var logo = new TextureRect
        {
            Texture = texture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(logo);
        MenuStyle.Place(logo, new Vector2(0.5f, 0.03f), new Vector2(width, height), alignTop: true);
        logo.PivotOffset = new Vector2(width / 2f, height / 2f);

        // Drop in from above with a bounce...
        float restTop = logo.OffsetTop;
        logo.OffsetTop -= 500f;
        logo.OffsetBottom -= 500f;
        var drop = CreateTween().SetParallel();
        drop.TweenProperty(logo, "offset_top", restTop, 0.7)
            .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);
        drop.TweenProperty(logo, "offset_bottom", restTop + height, 0.7)
            .SetTrans(Tween.TransitionType.Bounce).SetEase(Tween.EaseType.Out);

        // ...then breathe.
        drop.Chain().TweenCallback(Callable.From(() =>
        {
            var breathe = logo.CreateTween().SetLoops();
            breathe.TweenProperty(logo, "scale", new Vector2(1.03f, 1.03f), 1.4)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            breathe.TweenProperty(logo, "scale", Vector2.One, 1.4)
                .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        }));
    }
}
