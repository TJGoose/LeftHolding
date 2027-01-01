using System;
using Godot;

namespace LeftHolding.Game;

/// <summary>
/// The local player's camera. Two views:
/// - Seated (default): first person at seat 0. Hold right mouse to look around (clamped).
/// Field of view, look sensitivity and vertical invert come from <see cref="GameSettings"/>.
/// - Overhead: looking down on the whole table, your seat at the bottom of the screen.
/// Tab (<see cref="InputActions.ToggleOverhead"/>) switches between them with a short glide.
/// - Admin (developer tool, F2, <see cref="InputActions.ToggleAdminCamera"/>): above the table centre;
///   hold right mouse to turn a full 360 and look up or down, mouse wheel to rise or sink. F2 again
///   glides back to the view you came from. Not shown in Settings.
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
    private const float AdminMaxPitch = 1.45f;
    private const float AdminMinHeight = 0.9f;
    private const float AdminMaxHeight = 2.3f;   // just under the tavern's low ceiling
    private const float AdminHeightStep = 0.15f;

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

    private float _adminYaw;
    private float _adminPitch;
    private float _adminHeight = 1.7f;

    public bool IsOverhead { get; private set; }

    /// <summary>The developer's free-look view above the table is on.</summary>
    public bool IsAdmin { get; private set; }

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
        IsAdmin = false;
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

    public void SetAdmin(bool admin)
    {
        if (IsAdmin == admin)
            return;

        IsAdmin = admin;
        if (admin)
        {
            // Start looking the way the seat does, so the glide is short.
            _adminYaw = _yaw;
            _adminPitch = 0f;
        }

        CullMask = !admin && IsOverhead ? AllLayers & ~OverheadHiddenLayer : AllLayers;
        Glide(admin ? AdminTransform() : IsOverhead ? _overheadTransform : SeatedTransform());
    }

    private void Glide(Transform3D target)
    {
        _glide?.Kill();
        _glide = CreateTween();
        _glide.TweenProperty(this, "transform", target, GlideSeconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.InOut);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed(InputActions.ToggleAdminCamera))
        {
            GetViewport().SetInputAsHandled();
            SetAdmin(!IsAdmin);
            return;
        }

        if (IsAdmin)
        {
            AdminInput(@event);
            return;
        }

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

    private void AdminInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Right))
        {
            float sensitivity = Sensitivity * GameSettings.LookSensitivity;
            float vertical = GameSettings.InvertLookY ? -1f : 1f;
            _adminYaw = Mathf.Wrap(_adminYaw - motion.Relative.X * sensitivity, -Mathf.Pi, Mathf.Pi);
            _adminPitch = Mathf.Clamp(_adminPitch - motion.Relative.Y * sensitivity * vertical, -AdminMaxPitch, AdminMaxPitch);
        }
        else if (@event is InputEventMouseButton { Pressed: true } wheel &&
                 wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            float step = wheel.ButtonIndex == MouseButton.WheelUp ? AdminHeightStep : -AdminHeightStep;
            _adminHeight = Mathf.Clamp(_adminHeight + step, AdminMinHeight, AdminMaxHeight);
        }
        else
        {
            return;
        }

        _glide?.Kill();
        Transform = AdminTransform();
        GetViewport().SetInputAsHandled();
    }

    private Transform3D AdminTransform() =>
        new(Basis.FromEuler(new Vector3(_adminPitch, _adminYaw, 0f)), new Vector3(0f, _adminHeight, 0f));

    private Transform3D SeatedTransform() =>
        new(Basis.FromEuler(new Vector3(_pitch, _yaw, 0f)), _seatPosition);
}
