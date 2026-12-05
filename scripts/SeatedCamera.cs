using Godot;

namespace LeftHolding.Game;

/// <summary>First-person seated camera at seat 0. Hold right mouse to look around (clamped).</summary>
public partial class SeatedCamera : Camera3D
{
    private const float Sensitivity = 0.004f;
    private const float MaxYaw = 1.0f;
    private const float MinPitch = -1.1f;
    private const float MaxPitch = 0.25f;
    private float _yaw;
    private float _pitch = -0.62f;

    public override void _Ready()
    {
        Current = true;
        Fov = 60f;
        Position = new Vector3(0f, 1.22f, 1.12f);
        ApplyRotation();
    }

    /// <summary>Moves the camera to the seat for the current table size and resets the view.</summary>
    public void SitAt(Vector3 position, float restPitch)
    {
        Position = position;
        _yaw = 0f;
        _pitch = restPitch;
        ApplyRotation();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion && Input.IsMouseButtonPressed(MouseButton.Right))
        {
            _yaw = Mathf.Clamp(_yaw - motion.Relative.X * Sensitivity, -MaxYaw, MaxYaw);
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * Sensitivity, MinPitch, MaxPitch);
            ApplyRotation();
        }
    }

    private void ApplyRotation() => Rotation = new Vector3(_pitch, _yaw, 0f);
}
