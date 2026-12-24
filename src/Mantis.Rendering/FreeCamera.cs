using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A camera that a player flies, for a photo mode or to watch a replay. It belongs to the presentation: move it while the
/// simulation stands still, and draw <see cref="Pose"/>. Angles are radians.
/// </summary>
public sealed class FreeCamera
{
    public const float TickSeconds = 1f / 60, MaxPitch = 1.5f, MinFieldOfView = .1f, MaxFieldOfView = 2;
    private Vector3 _eye, _eyeBefore, _speed, _home;
    private float _yaw, _pitch, _roll, _field, _yawBefore, _pitchBefore, _rollBefore, _fieldBefore;

    /// <summary>Start where another camera is, usually the one of the game.</summary>
    public FreeCamera(CameraPose start) => Place(start);

    /// <summary>Units per second at full input.</summary>
    public float Speed { get; set; } = 6;
    /// <summary>Seconds in which the camera covers half of the way to a new speed. Zero moves at once.</summary>
    public float HalfLife { get; set; } = .06f;
    /// <summary>Farthest distance from where it started, so players stay near the scene. Infinite by default.</summary>
    public float Range { get; set; } = float.PositiveInfinity;
    /// <summary>
    /// Limits each move, for example to keep the camera out of walls: gets the old and the wanted place and returns the
    /// one to use. Null flies through everything.
    /// </summary>
    public Func<Vector3, Vector3, Vector3>? Constrain { get; set; }

    public Vector3 Eye => _eye;
    public float Yaw => _yaw;
    public float Pitch => _pitch;
    public float Roll => _roll;
    public float FieldOfView => _field;

    /// <summary>Jump to a pose, and measure <see cref="Range"/> from there.</summary>
    public void Place(CameraPose pose)
    {
        var forward = pose.Target - pose.Eye;
        if (!CameraRig.Finite(pose.Eye) || !CameraRig.Finite(pose.Target) || forward.LengthSquared() < 1e-10f || !float.IsFinite(pose.Roll))
            throw new ArgumentOutOfRangeException(nameof(pose), "Expected a finite camera pose with a viewing direction.");
        forward = Vector3.Normalize(forward);
        _eye = _eyeBefore = _home = pose.Eye;
        _speed = default;
        _yaw = _yawBefore = MathF.Atan2(-forward.X, -forward.Z);
        _pitch = _pitchBefore = Math.Clamp(MathF.Asin(Math.Clamp(forward.Y, -1, 1)), -MaxPitch, MaxPitch);
        _roll = _rollBefore = pose.Roll;
        _field = _fieldBefore = Math.Clamp(pose.FieldOfView, MinFieldOfView, MaxFieldOfView);
    }

    /// <summary>Fly for one tick.</summary>
    /// <param name="move">Right, up and forward, each from -1 to 1. Forward follows the view, and up is the world's.</param>
    /// <param name="yaw">Turn to the right.</param>
    /// <param name="pitch">Turn up.</param>
    /// <param name="roll">Tilt.</param>
    /// <param name="zoom">Above zero narrows the view, by this share of itself.</param>
    public void Move(Vector3 move, float yaw = 0, float pitch = 0, float roll = 0, float zoom = 0)
    {
        if (!CameraRig.Finite(move) || !float.IsFinite(yaw + pitch + roll + zoom))
            throw new ArgumentOutOfRangeException(nameof(move), "Expected finite input.");
        (_eyeBefore, _yawBefore, _pitchBefore, _rollBefore, _fieldBefore) = (_eye, _yaw, _pitch, _roll, _field);
        _yaw -= yaw;
        // Keep the angle small without a jump between the last tick and this one.
        if (MathF.Abs(_yaw) > MathF.Tau)
        {
            float turn = MathF.CopySign(MathF.Tau, _yaw);
            _yaw -= turn;
            _yawBefore -= turn;
        }
        _pitch = Math.Clamp(_pitch + pitch, -MaxPitch, MaxPitch);
        _roll = Math.Clamp(_roll + roll, -MathF.PI, MathF.PI);
        _field = Math.Clamp(_field * MathF.Exp(-zoom), MinFieldOfView, MaxFieldOfView);
        var forward = Forward(_yaw, _pitch);
        var right = new Vector3(MathF.Cos(_yaw), 0, -MathF.Sin(_yaw));
        var wanted = right * move.X + Vector3.UnitY * move.Y + forward * move.Z;
        float length = wanted.Length();
        if (length > 1) wanted /= length;
        _speed = Vector3.Lerp(_speed, wanted * Speed, HalfLife <= 0 ? 1 : 1 - MathF.Pow(2, -TickSeconds / HalfLife));
        var next = _eye + _speed * TickSeconds;
        var away = next - _home;
        if (away.Length() > Range) next = _home + Vector3.Normalize(away) * Range;
        _eye = Constrain?.Invoke(_eye, next) ?? next;
    }

    /// <summary>The camera part of the way through the last <see cref="Move"/>.</summary>
    public CameraPose Pose(float blend = 1)
    {
        blend = Math.Clamp(blend, 0, 1);
        var eye = Vector3.Lerp(_eyeBefore, _eye, blend);
        var forward = Forward(float.Lerp(_yawBefore, _yaw, blend), float.Lerp(_pitchBefore, _pitch, blend));
        return new(eye, eye + forward, float.Lerp(_fieldBefore, _field, blend), float.Lerp(_rollBefore, _roll, blend));
    }

    private static Vector3 Forward(float yaw, float pitch)
    {
        float c = MathF.Cos(pitch);
        return new(-MathF.Sin(yaw) * c, MathF.Sin(pitch), -MathF.Cos(yaw) * c);
    }
}
