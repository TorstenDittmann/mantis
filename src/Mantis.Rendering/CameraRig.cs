using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// What a camera follows this tick: the subject's position, and optionally a point to keep in view,
/// such as a locked-on enemy. Derive both from game state.
/// </summary>
public readonly record struct CameraFocus(Vector3 Position, Vector3? AimAt = null);

/// <summary>
/// Speed curve of a <see cref="CameraDirector"/> blend or a <see cref="TimelineKey{T}"/>. In and Out are quadratic.
/// The others are the curves of the same name in <see cref="Easing"/>.
/// </summary>
public enum CameraEase
{
    Linear, Smooth, In, Out, Smoother, InOut, InCubic, OutCubic, InOutCubic, InExpo, OutExpo, InOutExpo,
    InBack, OutBack, InOutBack, InElastic, OutElastic, InOutElastic, InBounce, OutBounce, InOutBounce
}

/// <summary>
/// Reusable camera settings. A <see cref="CameraDirector"/> runs a rig against a <see cref="CameraFocus"/>
/// on every tick. The follow constraint places the eye: it orbits the pivot at <see cref="Distance"/>, or
/// stays at <see cref="Eye"/> for a fixed camera. The aim constraint turns the camera toward the pivot or
/// toward <see cref="CameraFocus.AimAt"/>. Collision avoidance pulls an orbiting eye in front of obstacles.
/// Angles are radians and times are seconds.
/// </summary>
public sealed record CameraRig
{
    /// <summary>The widest aspect ratio the near-plane clearance protects, an ultrawide 21:9 display.</summary>
    public const float WidestAspect = 2.4f;

    /// <summary>Added to the focus position to get the pivot the camera orbits and aims at, such as head height.</summary>
    public Vector3 PivotOffset { get; init; } = new(0, 1.5f, 0);
    /// <summary>Orbit radius from the pivot. Zero puts the eye at the pivot for a first-person view.</summary>
    public float Distance { get; init; } = 4;
    /// <summary>Camera-space right and up offset of the orbit, for an over-the-shoulder view.</summary>
    public Vector2 Shoulder { get; init; }
    /// <summary>A fixed eye position in world space. The rig then only aims, like a security camera.</summary>
    public Vector3? Eye { get; init; }
    /// <summary>Vertical field of view.</summary>
    public float FieldOfView { get; init; } = 1;
    public float Roll { get; init; }
    /// <summary>Lowest and highest orbit elevation. Positive pitch raises the eye and looks down.</summary>
    public float MinPitch { get; init; } = -1.2f;
    public float MaxPitch { get; init; } = 1.35f;
    /// <summary>Time for the pivot to cover half the distance to a moving focus. Zero follows rigidly.</summary>
    public float FollowHalfLife { get; init; } = .06f;
    /// <summary>Time for the aim to turn halfway toward <see cref="CameraFocus.AimAt"/>, or toward the pivot of a fixed eye.</summary>
    public float AimHalfLife { get; init; } = .1f;
    /// <summary>
    /// Sphere kept clear around the eye. The director never uses less than <see cref="NearClearance"/>,
    /// so the near plane stays out of walls. Zero still protects the near plane.
    /// </summary>
    public float Radius { get; init; } = .2f;
    /// <summary>
    /// Time for an eye that an obstacle pulled in to recover half of the way back out. The eye moves in
    /// at once, so a wall never clips, and out slowly, so passing posts and grazed edges do not pump the view.
    /// </summary>
    public float RecoverHalfLife { get; init; } = .2f;
    public float Near { get; init; } = .05f;
    public float Far { get; init; } = 500;

    /// <summary>A third-person camera orbiting <paramref name="distance"/> behind a pivot at head height.</summary>
    public static CameraRig Orbit(float distance, float height = 1.5f) =>
        new() { Distance = distance, PivotOffset = new(0, height, 0) };

    /// <summary>An over-the-shoulder camera: an orbit shifted right by <paramref name="side"/>, left when negative.</summary>
    public static CameraRig OverShoulder(float distance = 2.2f, float side = .5f, float height = 1.6f) =>
        new() { Distance = distance, PivotOffset = new(0, height, 0), Shoulder = new(side, .1f) };

    /// <summary>A first-person camera at eye height. Input turns it like an orbit.</summary>
    public static CameraRig FirstPerson(float height = 1.6f) =>
        new() { Distance = 0, PivotOffset = new(0, height, 0), FollowHalfLife = 0, FieldOfView = 1.2f };

    /// <summary>A camera fixed at <paramref name="eye"/> that keeps its subject in frame.</summary>
    public static CameraRig Fixed(Vector3 eye, float fieldOfView = .9f) => new() { Eye = eye, FieldOfView = fieldOfView };

    /// <summary>Radius of the sphere that encloses the near plane around the eye at the given aspect ratio.</summary>
    public static float NearPlaneRadius(float fieldOfView, float near, float aspect)
    {
        float y = MathF.Tan(fieldOfView / 2), x = y * aspect;
        return near * MathF.Sqrt(1 + x * x + y * y);
    }

    /// <summary>The clearance the director keeps around the eye: Radius, or the near plane at up to 21:9.</summary>
    public float NearClearance => MathF.Max(Radius, NearPlaneRadius(FieldOfView, Near, WidestAspect) * 1.01f);

    internal void Validate()
    {
        if (!Finite(PivotOffset) || Eye is { } eye && !Finite(eye) || !float.IsFinite(Shoulder.X) || !float.IsFinite(Shoulder.Y))
            throw new ArgumentException("A camera rig needs finite offsets and eye.");
        if (!(Distance >= 0) || !float.IsFinite(Distance))
            throw new ArgumentOutOfRangeException(nameof(Distance), "Expected a finite distance of zero or more.");
        if (!(FieldOfView is > 0 and < 3.1f))
            throw new ArgumentOutOfRangeException(nameof(FieldOfView), "Expected a field of view between 0 and 3.1 radians.");
        if (!float.IsFinite(Roll)) throw new ArgumentOutOfRangeException(nameof(Roll));
        if (!(MinPitch >= -1.55f && MinPitch <= MaxPitch && MaxPitch <= 1.55f))
            throw new ArgumentOutOfRangeException(nameof(MinPitch), "Expected -1.55 <= MinPitch <= MaxPitch <= 1.55.");
        if (!(FollowHalfLife >= 0 && AimHalfLife >= 0 && RecoverHalfLife >= 0)
            || !float.IsFinite(FollowHalfLife + AimHalfLife + RecoverHalfLife))
            throw new ArgumentOutOfRangeException(nameof(FollowHalfLife), "Expected finite half-lives of zero or more.");
        if (!(Radius >= 0) || !float.IsFinite(Radius)) throw new ArgumentOutOfRangeException(nameof(Radius));
        if (!(Near > 0 && Far > Near) || !float.IsFinite(Far))
            throw new ArgumentOutOfRangeException(nameof(Near), "Expected 0 < Near < Far.");
    }

    internal static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
