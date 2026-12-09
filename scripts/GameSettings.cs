using System;
using System.Collections.Generic;
using Godot;

namespace LeftHolding.Game;

public enum GameSpeed { Relaxed, Normal, Fast }

public enum DisplayMode { Windowed, BorderlessFullscreen, ExclusiveFullscreen }

public enum AntiAliasing { Off, Fxaa, Msaa2X, Msaa4X }

public enum ShadowQuality { Off, Low, High }

/// <summary>
/// Player settings, saved to user://settings.cfg (on Windows: %APPDATA%\Godot\app_userdata\Left Holding).
///
/// Engine-wide settings (window, rendering, audio buses) are applied here. Settings that live on
/// in-game nodes (camera FOV, brightness, game speed, HUD visibility) are read by those nodes, which
/// listen to <see cref="Changed"/> so they pick up edits made while they exist.
/// </summary>
public static class GameSettings
{
    private const string FilePath = "user://settings.cfg";

    /// <summary>
    /// Audio bus names. Every sound player should route to one of these (e.g. AudioStreamPlayer3D.Bus = Buses.Effects)
    /// so the volume sliders control it. The buses are created at startup if they don't exist.
    /// </summary>
    public static class Buses
    {
        public const string Master = "Master";
        public const string Music = "Music";
        public const string Effects = "Effects";
        public const string Ambience = "Ambience";
    }

    public static readonly string[] VolumeBuses = { Buses.Master, Buses.Music, Buses.Effects, Buses.Ambience };

    public static readonly Vector2I[] CommonWindowSizes =
    {
        new(1280, 720), new(1366, 768), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160),
    };

    public static readonly int[] FrameRateLimits = { 0, 30, 60, 90, 120, 144, 165, 240 };
    public static readonly float[] RenderScales = { 0.5f, 0.67f, 0.75f, 0.85f, 1f };
    public static readonly float[] UiScales = { 0.75f, 0.9f, 1f, 1.15f, 1.3f, 1.5f };

    // ---- General ----
    public static GameSpeed Speed { get; set; }
    public static bool ConfirmQuit { get; set; }
    public static float LookSensitivity { get; set; }
    public static bool InvertLookY { get; set; }
    public static bool ShowGameLog { get; set; }
    public static bool ShowControlsHint { get; set; }

    // ---- Graphics ----
    public static DisplayMode DisplayMode { get; set; }
    public static Vector2I WindowSize { get; set; }
    public static bool VSync { get; set; }

    /// <summary>0 = unlimited.</summary>
    public static int MaxFps { get; set; }

    public static float UiScale { get; set; }
    public static float RenderScale { get; set; }
    public static AntiAliasing AntiAliasing { get; set; }
    public static ShadowQuality Shadows { get; set; }
    public static float FieldOfView { get; set; }
    public static float Brightness { get; set; }

    // ---- Audio ----
    private static readonly Dictionary<string, float> Volumes = new();
    private static bool _windowUnfocused;
    public static bool MuteWhenUnfocused { get; set; }

    /// <summary>Raised after any setting changes, so live nodes can re-read what they use.</summary>
    public static event Action? Changed;

    /// <summary>Multiplier for bot thinking time and card movement.</summary>
    public static double SpeedFactor => Speed switch
    {
        GameSpeed.Relaxed => 1.6,
        GameSpeed.Fast => 0.55,
        _ => 1.0,
    };

    static GameSettings()
    {
        ResetGeneral();
        ResetGraphics();
        ResetAudio();
    }

    public static void ResetGeneral()
    {
        Speed = GameSpeed.Normal;
        ConfirmQuit = true;
        LookSensitivity = 1f;
        InvertLookY = false;
        ShowGameLog = true;
        ShowControlsHint = true;
    }

    public static void ResetGraphics()
    {
        DisplayMode = DisplayMode.Windowed;
        WindowSize = new Vector2I(1600, 900);
        VSync = true;
        MaxFps = 0;
        UiScale = 1f;
        RenderScale = 1f;
        AntiAliasing = AntiAliasing.Msaa2X;
        Shadows = ShadowQuality.High;
        FieldOfView = 60f;
        Brightness = 1f;
    }

    public static void ResetAudio()
    {
        foreach (var bus in VolumeBuses)
            Volumes[bus] = bus == Buses.Master ? 0.8f : 1f;
        MuteWhenUnfocused = true;
    }

    public static float GetVolume(string bus) => Volumes.TryGetValue(bus, out var volume) ? volume : 1f;

    public static void SetVolume(string bus, float volume)
    {
        Volumes[bus] = Mathf.Clamp(volume, 0f, 1f);
        ApplyAudio();
    }

    /// <summary>Called by <see cref="Main"/> when the game window gains or loses focus.</summary>
    public static void SetWindowUnfocused(bool unfocused)
    {
        _windowUnfocused = unfocused;
        ApplyAudio();
    }

    public static void NotifyChanged() => Changed?.Invoke();

    // ---- load / save --------------------------------------------------------------------------

    /// <summary>Loads saved settings (defaults if there are none) and applies everything.</summary>
    public static void Load()
    {
        var file = new ConfigFile();
        if (file.Load(FilePath) == Error.Ok)
        {
            Speed = GetEnum(file, "general", "speed", Speed);
            ConfirmQuit = file.GetValue("general", "confirm_quit", ConfirmQuit).AsBool();
            LookSensitivity = Mathf.Clamp(file.GetValue("general", "look_sensitivity", LookSensitivity).AsSingle(), 0.25f, 2f);
            InvertLookY = file.GetValue("general", "invert_look_y", InvertLookY).AsBool();
            ShowGameLog = file.GetValue("general", "show_game_log", ShowGameLog).AsBool();
            ShowControlsHint = file.GetValue("general", "show_controls_hint", ShowControlsHint).AsBool();

            foreach (var binding in InputActions.Rebindable)
            {
                long key = file.GetValue("controls", binding.Action, (long)binding.DefaultKey).AsInt64();
                InputActions.Bind(binding.Action, (Key)key);
            }

            DisplayMode = GetEnum(file, "graphics", "display_mode", DisplayMode);
            WindowSize = file.GetValue("graphics", "window_size", WindowSize).AsVector2I();
            VSync = file.GetValue("graphics", "vsync", VSync).AsBool();
            MaxFps = Math.Max(0, file.GetValue("graphics", "max_fps", MaxFps).AsInt32());
            UiScale = Mathf.Clamp(file.GetValue("graphics", "ui_scale", UiScale).AsSingle(), 0.5f, 2f);
            RenderScale = Mathf.Clamp(file.GetValue("graphics", "render_scale", RenderScale).AsSingle(), 0.25f, 1f);
            AntiAliasing = GetEnum(file, "graphics", "anti_aliasing", AntiAliasing);
            Shadows = GetEnum(file, "graphics", "shadows", Shadows);
            FieldOfView = Mathf.Clamp(file.GetValue("graphics", "field_of_view", FieldOfView).AsSingle(), 50f, 90f);
            Brightness = Mathf.Clamp(file.GetValue("graphics", "brightness", Brightness).AsSingle(), 0.5f, 1.5f);

            foreach (var bus in VolumeBuses)
                Volumes[bus] = Mathf.Clamp(file.GetValue("audio", bus.ToLowerInvariant(), GetVolume(bus)).AsSingle(), 0f, 1f);
            MuteWhenUnfocused = file.GetValue("audio", "mute_when_unfocused", MuteWhenUnfocused).AsBool();
        }

        ApplyDisplay();
        ApplyRendering();
        ApplyAudio();
        NotifyChanged();
    }

    public static void Save()
    {
        var file = new ConfigFile();

        file.SetValue("general", "speed", Speed.ToString());
        file.SetValue("general", "confirm_quit", ConfirmQuit);
        file.SetValue("general", "look_sensitivity", LookSensitivity);
        file.SetValue("general", "invert_look_y", InvertLookY);
        file.SetValue("general", "show_game_log", ShowGameLog);
        file.SetValue("general", "show_controls_hint", ShowControlsHint);

        foreach (var binding in InputActions.Rebindable)
            file.SetValue("controls", binding.Action, (long)InputActions.GetKey(binding.Action));

        file.SetValue("graphics", "display_mode", DisplayMode.ToString());
        file.SetValue("graphics", "window_size", WindowSize);
        file.SetValue("graphics", "vsync", VSync);
        file.SetValue("graphics", "max_fps", MaxFps);
        file.SetValue("graphics", "ui_scale", UiScale);
        file.SetValue("graphics", "render_scale", RenderScale);
        file.SetValue("graphics", "anti_aliasing", AntiAliasing.ToString());
        file.SetValue("graphics", "shadows", Shadows.ToString());
        file.SetValue("graphics", "field_of_view", FieldOfView);
        file.SetValue("graphics", "brightness", Brightness);

        foreach (var bus in VolumeBuses)
            file.SetValue("audio", bus.ToLowerInvariant(), GetVolume(bus));
        file.SetValue("audio", "mute_when_unfocused", MuteWhenUnfocused);

        var error = file.Save(FilePath);
        if (error != Error.Ok)
            GD.PushWarning($"Couldn't save settings to {FilePath}: {error}");
    }

    private static T GetEnum<T>(ConfigFile file, string section, string key, T fallback) where T : struct, Enum =>
        Enum.TryParse<T>(file.GetValue(section, key, fallback.ToString()).AsString(), out var value) ? value : fallback;

    // ---- apply --------------------------------------------------------------------------------

    private static Window? Root => (Engine.GetMainLoop() as SceneTree)?.Root;

    /// <summary>Window mode and size. Only call when those change: it re-centres a windowed game.</summary>
    public static void ApplyDisplay()
    {
        // The editor's embedded Game tab owns its own window; leave it alone there.
        if (Engine.IsEmbeddedInEditor())
            return;

        switch (DisplayMode)
        {
            case DisplayMode.BorderlessFullscreen:
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
                break;

            case DisplayMode.ExclusiveFullscreen:
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.ExclusiveFullscreen);
                break;

            default:
                DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                var usable = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
                var size = new Vector2I(Math.Min(WindowSize.X, usable.Size.X), Math.Min(WindowSize.Y, usable.Size.Y));
                DisplayServer.WindowSetSize(size);
                DisplayServer.WindowSetPosition(usable.Position + (usable.Size - size) / 2);
                break;
        }
    }

    /// <summary>V-Sync, frame cap, UI scale, render scale, anti-aliasing, shadow resolution.</summary>
    public static void ApplyRendering()
    {
        DisplayServer.WindowSetVsyncMode(VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        Engine.MaxFps = MaxFps;

        if (Root is not { } root)
            return;

        root.ContentScaleFactor = UiScale;
        root.Scaling3DScale = RenderScale;
        root.Msaa3D = AntiAliasing switch
        {
            AntiAliasing.Msaa2X => Viewport.Msaa.Msaa2X,
            AntiAliasing.Msaa4X => Viewport.Msaa.Msaa4X,
            _ => Viewport.Msaa.Disabled,
        };
        root.ScreenSpaceAA = AntiAliasing == AntiAliasing.Fxaa
            ? Viewport.ScreenSpaceAAEnum.Fxaa
            : Viewport.ScreenSpaceAAEnum.Disabled;
        // Lights switch their shadows off themselves for ShadowQuality.Off (see GameTable).
        root.PositionalShadowAtlasSize = Shadows == ShadowQuality.High ? 4096 : 2048;
    }

    public static void ApplyAudio()
    {
        EnsureBuses();
        foreach (var bus in VolumeBuses)
        {
            int index = AudioServer.GetBusIndex(bus);
            float volume = GetVolume(bus);
            bool muted = volume <= 0.001f || (bus == Buses.Master && MuteWhenUnfocused && _windowUnfocused);
            AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Mathf.Max(volume, 0.0001f)));
            AudioServer.SetBusMute(index, muted);
        }
    }

    private static void EnsureBuses()
    {
        foreach (var bus in VolumeBuses)
        {
            if (AudioServer.GetBusIndex(bus) != -1)
                continue;

            AudioServer.AddBus();
            int index = AudioServer.BusCount - 1;
            AudioServer.SetBusName(index, bus);
            AudioServer.SetBusSend(index, Buses.Master);
        }
    }
}
