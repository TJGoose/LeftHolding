using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The bomb: passed to whoever just finished their turn, and set off on the player left holding cards.
/// Purely presentation; nothing in the rules depends on it.
///
/// While armed it beeps (with a red blink), faster as the play pile grows. The rate never goes back
/// down: it follows the biggest pile seen this game, so pickups and burns don't calm it. It's silent
/// only until the first card of the game is played. <see cref="GoFrantic"/> is the final countdown, then
/// <see cref="Explode"/>. Model and sound are placeholders (docs/asset-manifest.md: PROP-BOMB,
/// SFX-BOMB-BEEP).
/// </summary>
public partial class Bomb : Node3D
{
    // Beep interval: SlowestBeep at a 1-card pile, down to FastestBeep at PileForFastest cards
    // (using the biggest pile so far this game).
    private const double SlowestBeep = 1.6;
    private const double FastestBeep = 0.22;
    private const int PileForFastest = 20;
    private const double FranticBeep = 0.09;

    private const float ArcHeight = 0.25f;

    private AudioStreamPlayer3D _beeper = null!;
    private OmniLight3D _blink = null!;
    private Tween? _move;
    private Tween? _blinkTween;
    private Transform3D _from;
    private Transform3D _to;

    private bool _armed;
    private bool _frantic;
    /// <summary>Biggest play pile seen this game; drives the beep rate.</summary>
    private int _peakPileSize;
    private double _sinceBeep;

    public override void _Ready()
    {
        AddChild(Placeholder.Spawn(AssetManifest.Bomb));

        _blink = new OmniLight3D
        {
            LightColor = new Color(1f, 0.15f, 0.1f),
            OmniRange = 0.5f,
            LightEnergy = 0f,
            Position = new Vector3(0f, AssetManifest.Bomb.PlaceholderSize.Y + 0.02f, 0f),
        };
        AddChild(_blink);

        _beeper = new AudioStreamPlayer3D { Stream = BeepSound.Load(), Bus = GameSettings.Buses.Effects };
        AddChild(_beeper);
    }

    /// <summary>Seconds between beeps right now; infinite when silent.</summary>
    public double BeepInterval
    {
        get
        {
            if (_frantic)
                return FranticBeep;
            if (!_armed || _peakPileSize <= 0)
                return double.PositiveInfinity;

            double t = Math.Min(1.0, (_peakPileSize - 1) / (double)(PileForFastest - 1));
            return SlowestBeep + (FastestBeep - SlowestBeep) * t;
        }
    }

    /// <summary>Starts (or stops) the pile-driven beeping. Also makes the bomb visible again.</summary>
    public void Arm(bool armed)
    {
        _armed = armed;
        _frantic = false;
        _sinceBeep = 0;
        Visible = true;
    }

    /// <summary>Reports the current pile size. Only a bigger pile than before speeds the beeping up.</summary>
    public void SetPileSize(int cards) => _peakPileSize = Math.Max(_peakPileSize, cards);

    /// <summary>Final countdown: rapid beeps regardless of the pile.</summary>
    public void GoFrantic()
    {
        _armed = true;
        _frantic = true;
    }

    /// <summary>Stops beeping and disappears. Flash/shake/reactions are handled by GameDirector.</summary>
    public void Explode()
    {
        _armed = false;
        _frantic = false;
        _move?.Kill();
        Visible = false;
    }

    /// <summary>Glides to <paramref name="target"/> in a little arc (jumps there if seconds is 0).</summary>
    public void MoveTo(Transform3D target, double seconds)
    {
        _move?.Kill();
        if (seconds <= 0)
        {
            GlobalTransform = target;
            return;
        }

        _from = GlobalTransform;
        _to = target;
        _move = CreateTween();
        _move.TweenMethod(Callable.From<float>(ArcStep), 0f, 1f, seconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
    }

    public override void _Process(double delta)
    {
        double interval = BeepInterval;
        if (double.IsInfinity(interval) || !Visible)
        {
            _sinceBeep = 0;
            return;
        }

        _sinceBeep += delta;
        if (_sinceBeep >= interval)
        {
            _sinceBeep = 0;
            Beep();
        }
    }

    private void Beep()
    {
        _beeper.Play();

        _blinkTween?.Kill();
        _blink.LightEnergy = 2.5f;
        _blinkTween = CreateTween();
        _blinkTween.TweenProperty(_blink, "light_energy", 0f, 0.15);
    }

    private void ArcStep(float t)
    {
        var position = _from.Origin.Lerp(_to.Origin, t) + Vector3.Up * (ArcHeight * 4f * t * (1f - t));
        GlobalTransform = new Transform3D(_from.Basis.Slerp(_to.Basis, t), position);
    }
}

/// <summary>
/// The bomb's beep. Uses the hand-made sound at <see cref="AssetManifest.BombBeepSound"/> if it
/// exists; otherwise a plain placeholder tone generated in code (a short sine blip), the audio
/// equivalent of a grey box.
/// </summary>
public static class BeepSound
{
    private const int MixRate = 22050;
    private const double Seconds = 0.07;
    private const double Frequency = 1760.0;
    private const double Volume = 0.35;

    public static AudioStream Load()
    {
        if (ResourceLoader.Exists(AssetManifest.BombBeepSound))
            return GD.Load<AudioStream>(AssetManifest.BombBeepSound);

        int samples = (int)(MixRate * Seconds);
        var data = new byte[samples * 2];
        for (int i = 0; i < samples; i++)
        {
            // Short fade in/out so it doesn't click.
            double envelope = Math.Min(1.0, Math.Min(i / (MixRate * 0.005), (samples - i) / (MixRate * 0.01)));
            short sample = (short)(Math.Sin(2.0 * Math.PI * Frequency * i / MixRate) * Volume * envelope * short.MaxValue);
            data[2 * i] = (byte)(sample & 0xFF);
            data[2 * i + 1] = (byte)((sample >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = MixRate,
            Stereo = false,
            Data = data,
        };
    }
}
