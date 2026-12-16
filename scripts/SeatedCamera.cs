using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The local player's camera. Two views:
/// - Seated (default): first person at seat 0. Hold right mouse to look around (clamped).
/// Field of view, look sensitivity and vertical invert come from <see cref="GameSettings"/>.
/// - Overhead: looking down on the whole table, your seat at the bottom of the screen.
/// Tab (<see cref="InputActions.ToggleOverhead"/>) switches between them with a short glide.
///
/// The overhead view can't reveal anything: hidden cards (opponents' hands, face-down cards,
/// draw and burn piles) are rendered with blank faces, so there is nothing to see from any angle.
/// </summary>
public partial class SeatedCamera : Camera3D
{
    private const float Sensitivity = 0.004f;
    private const float MaxYaw = 1.0f;
    private const float MinPitch = -1.1f;
    private const float MaxPitch = 0.25f;
    private const double GlideSeconds = 0.45;

    /// <summary>
    /// Render layer for things that would block the overhead view (the hanging turret). The overhead
    /// camera doesn't draw this layer; lights on it still light the scene.
    /// </summary>
    public const uint OverheadHiddenLayer = 1u << 1;

    private const uint AllLayers = 0xFFFFF;

    private float _yaw;
    private float _pitch = -0.62f;
    private Vector3 _seatPosition = new(0f, 1.22f, 1.12f);
    private Transform3D _overheadTransform = Transform3D.Identity;
    private Tween? _glide;
    private readonly Random _shakeRandom = new();
    private float _shakeAmount;
    private double _shakeTotal;
    private double _shakeLeft;

    public bool IsOverhead { get; private set; }

    public override void _Ready()
    {
        Current = true;
        Fov = GameSettings.FieldOfView;
        Transform = SeatedTransform();
        GameSettings.Changed += OnSettingsChanged;
    }

    public override void _ExitTree() => GameSettings.Changed -= OnSettingsChanged;

    private void OnSettingsChanged() => Fov = GameSettings.FieldOfView;

    /// <summary>Jolts the view for <paramref name="seconds"/>, fading out (used for the turret's shot).</summary>
    public void Shake(float amount, double seconds)
    {
        _shakeAmount = amount;
        _shakeTotal = seconds;
        _shakeLeft = seconds;
    }

    public override void _Process(double delta)
    {
        if (_shakeLeft <= 0)
            return;

        _shakeLeft -= delta;
        float strength = (float)Math.Max(0.0, _shakeLeft / _shakeTotal) * _shakeAmount;
        HOffset = ((float)_shakeRandom.NextDouble() * 2f - 1f) * strength;
        VOffset = ((float)_shakeRandom.NextDouble() * 2f - 1f) * strength;
        if (_shakeLeft <= 0)
        {
            HOffset = 0f;
            VOffset = 0f;
        }
    }

    /// <summary>Sets both views for the current table size and returns to the seated view.</summary>
    public void SitAt(Vector3 seatPosition, float restPitch, Transform3D overhead)
    {
        _shakeLeft = 0;
        HOffset = 0f;
        VOffset = 0f;
        _glide?.Kill();
        _seatPosition = seatPosition;
        _overheadTransform = overhead;
        _yaw = 0f;
        _pitch = restPitch;
        IsOverhead = false;
        CullMask = AllLayers;
        Transform = SeatedTransform();
    }

    public void SetOverhead(bool overhead)
    {
        if (IsOverhead == overhead)
            return;

        IsOverhead = overhead;
        CullMask = overhead ? AllLayers & ~OverheadHiddenLayer : AllLayers;
        _glide?.Kill();
        _glide = CreateTween();
        _glide.TweenProperty(this, "transform", overhead ? _overheadTransform : SeatedTransform(), GlideSeconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.InOut);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputActions.ToggleOverhead))
        {
            GetViewport().SetInputAsHandled();
            SetOverhead(!IsOverhead);
            return;
        }

        // Look-around only applies to the seated view.
        if (!IsOverhead && @event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Right))
        {
            _glide?.Kill();
            float sensitivity = Sensitivity * GameSettings.LookSensitivity;
            float vertical = GameSettings.InvertLookY ? -1f : 1f;
            _yaw = Mathf.Clamp(_yaw - motion.Relative.X * sensitivity, -MaxYaw, MaxYaw);
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * sensitivity * vertical, MinPitch, MaxPitch);
            Transform = SeatedTransform();
        }
    }

    private Transform3D SeatedTransform() =>
        new(Basis.FromEuler(new Vector3(_pitch, _yaw, 0f)), _seatPosition);
}
