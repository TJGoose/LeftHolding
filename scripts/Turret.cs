using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The ceiling sentry turret (PROP-TURRET). It swivels to aim at whoever's turn it
/// is (servo whirr + ratchet clicks), and at the end shoots the player left holding cards.
/// Presentation only; GameDirector drives it from game events.
///
/// Model: res://assets/props/turret.glb with nodes TurretMount > TurretSwivel (yaw) > TurretGun (pitch),
/// barrel along +Z, origin at the ceiling point. Without the file, a grey placeholder with the same
/// structure is built.
/// </summary>
public partial class Turret : Node3D
{
    private const string SwivelNodeName = "TurretSwivel";
    private const string GunNodeName = "TurretGun";

    /// <summary>
    /// Distance from the gun's pivot to the muzzle, along the barrel, in the gun's own units (the model's
    /// root node scales it down to ~0.43 m in the world).
    /// </summary>
    private const float MuzzleDistance = 0.72f;

    private const float RecoilDistance = 0.07f;

    private Node3D _swivel = null!;
    private Node3D _gun = null!;
    private Vector3 _gunRest;
    private AudioStreamPlayer3D _servo = null!;
    private AudioStreamPlayer3D _click = null!;
    private AudioStreamPlayer3D _stop = null!;
    private Tween? _servoFade;
    private AudioStreamPlayer3D _shot = null!;
    private OmniLight3D _muzzleFlash = null!;
    private Tween? _aim;
    private float _yaw;
    private float _pitch;

    /// <summary>World position of the muzzle tip.</summary>
    public Vector3 MuzzlePosition => _gun.GlobalTransform * new Vector3(0f, 0f, MuzzleDistance);

    /// <summary>World position of the gun's pivot (what it rotates around).</summary>
    public Vector3 PivotPosition => _gun.GlobalPosition;

    public override void _Ready()
    {
        if (ResourceLoader.Exists(AssetManifest.Turret.Path))
        {
            var model = GD.Load<PackedScene>(AssetManifest.Turret.Path).Instantiate<Node3D>();
            AddChild(model);
            _swivel = model.FindChild(SwivelNodeName, true, false) as Node3D ?? model;
            _gun = _swivel.FindChild(GunNodeName, true, false) as Node3D ?? _swivel;
        }
        else
        {
            BuildPlaceholder();
        }

        _gunRest = _gun.Position;
        HideFromOverheadAndShadows(this);

        _muzzleFlash = new OmniLight3D
        {
            LightColor = new Color(1f, 0.78f, 0.4f),
            OmniRange = 2.5f,
            LightEnergy = 0f,
            Position = new Vector3(0f, 0f, MuzzleDistance + 0.05f),
        };
        _gun.AddChild(_muzzleFlash);

        _servo = Sound(AssetManifest.TurretServoSound);
        _click = Sound(AssetManifest.TurretClickSound);
        _stop = Sound(AssetManifest.TurretStopSound);
        _shot = Sound(AssetManifest.TurretShotSound);
        _shot.VolumeDb = 3f;
    }

    /// <summary>
    /// Swivels and tilts so the barrel points at <paramref name="target"/> (world space), taking the
    /// short way round. Plays the servo whirr and a few ratchet clicks while it moves.
    /// </summary>
    public void AimAt(Vector3 target, double seconds)
    {
        var d = target - PivotPosition;
        float horizontal = new Vector2(d.X, d.Z).Length();
        // Barrel is +Z: yaw about Y turns +Z towards the target; pitch about X dips it (positive = down).
        float yaw = Mathf.Atan2(d.X, d.Z);
        float pitch = Mathf.Atan2(-d.Y, Mathf.Max(horizontal, 0.001f));

        float turn = Mathf.Wrap(yaw - _yaw, -Mathf.Pi, Mathf.Pi);
        if (Mathf.Abs(turn) < 0.01f && Mathf.Abs(pitch - _pitch) < 0.01f)
            return;

        _yaw += turn;
        _pitch = pitch;
        _aim?.Kill();

        if (seconds <= 0)
        {
            _swivel.Rotation = new Vector3(0f, _yaw, 0f);
            _gun.Rotation = new Vector3(_pitch, 0f, 0f);
            return;
        }

        _aim = CreateTween().SetParallel();
        _aim.TweenProperty(_swivel, "rotation:y", _yaw, seconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
        _aim.TweenProperty(_gun, "rotation:x", _pitch, seconds)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);

        // Servo drone (slightly varied each time) for the length of the move, a few gear ticks, and a
        // clunk as it stops.
        _servoFade?.Kill();
        _servo.VolumeDb = 0f;
        _servo.PitchScale = 0.95f + GD.Randf() * 0.1f;
        _servo.Play();
        int clicks = Math.Clamp((int)(Mathf.Abs(turn) / 0.8f) + 1, 1, 3);
        for (int i = 1; i <= clicks; i++)
            _aim.TweenCallback(Callable.From(() => _click.Play())).SetDelay(seconds * i / (clicks + 1));
        _aim.TweenCallback(Callable.From(StopServo)).SetDelay(seconds);
    }

    /// <summary>Turret has arrived: the drone fades out quickly under the stop clunk.</summary>
    private void StopServo()
    {
        _stop.Play();
        _servoFade?.Kill();
        _servoFade = CreateTween();
        _servoFade.TweenProperty(_servo, "volume_db", -40f, 0.08);
        _servoFade.TweenCallback(Callable.From(() => _servo.Stop()));
    }

    /// <summary>Bang: muzzle flash, recoil and the shot sound. Effects on the target are up to the caller.</summary>
    public void Fire()
    {
        _shot.Play();

        _muzzleFlash.LightEnergy = 14f;
        CreateTween().TweenProperty(_muzzleFlash, "light_energy", 0f, 0.25);

        var back = _gunRest - _gun.Transform.Basis.Z.Normalized() * RecoilDistance;
        var recoil = CreateTween();
        recoil.TweenProperty(_gun, "position", back, 0.05);
        recoil.TweenProperty(_gun, "position", _gunRest, 0.4)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// It hangs between the overhead camera and the table, so that view doesn't draw it; and it casts
    /// no shadow, so the lamp above it doesn't leave the middle of the table dark.
    /// </summary>
    private static void HideFromOverheadAndShadows(Node node)
    {
        if (node is GeometryInstance3D geometry)
        {
            geometry.Layers = SeatedCamera.OverheadHiddenLayer;
            geometry.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        foreach (var child in node.GetChildren())
            HideFromOverheadAndShadows(child);
    }

    private AudioStreamPlayer3D Sound(string path)
    {
        var player = new AudioStreamPlayer3D
        {
            Stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null,
            Bus = GameSettings.Buses.Effects,
        };
        AddChild(player);
        return player;
    }

    /// <summary>Grey stand-in with the same moving parts, used until turret.glb exists.</summary>
    private void BuildPlaceholder()
    {
        var grey = new StandardMaterial3D { AlbedoColor = new Color(0.5f, 0.5f, 0.52f) };

        _swivel = new Node3D { Name = SwivelNodeName };
        AddChild(_swivel);
        _swivel.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.35f, 0.1f) },
            Position = new Vector3(0f, -0.25f, 0f),
            MaterialOverride = grey,
        });

        _gun = new Node3D { Name = GunNodeName, Position = new Vector3(0f, -0.47f, 0f) };
        _swivel.AddChild(_gun);
        _gun.AddChild(new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.1f, 0.1f, MuzzleDistance) },
            Position = new Vector3(0f, 0f, MuzzleDistance / 2f),
            MaterialOverride = grey,
        });

        AddChild(new Label3D
        {
            Text = "[PROP-TURRET]",
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            FontSize = 24,
            PixelSize = 0.0012f,
            OutlineSize = 8,
            Position = new Vector3(0f, 0.08f, 0f),
        });
    }
}
