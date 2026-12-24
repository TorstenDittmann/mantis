using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>One rig of a saved <see cref="CameraDirector"/>.</summary>
public sealed record CameraRunState(CameraRig Rig, float Yaw, float Pitch, Vector3 Pivot, Vector3 Aim, float Reach, CameraPose Pose);

/// <summary>Everything a <see cref="CameraDirector"/> remembers, for a checkpoint. Save the fields as they are.</summary>
public sealed record CameraDirectorState(CameraRunState Active, CameraRunState? From, CameraPose Frozen, float BlendTime,
    float BlendSeconds, CameraEase Ease, CameraFocus Focus, int Shot, CameraPose Pose, CameraPose PreviousPose);

/// <summary>
/// Runs <see cref="CameraRig"/>s on the fixed tick: smoothing, aim, collision avoidance, blends and cuts.
/// Keep one director in game state, change it in OnReset and OnTick, and read it in Draw:
/// <code>
/// // OnTick
/// camera.Turn(look.X, look.Y);
/// camera.Tick(new CameraFocus(player.Position, lockedOn?.Position));
/// // Draw
/// camera.Apply(scene, aspect, blend);
/// </code>
/// Every change derives from ticks and their inputs, so a replay produces the same camera. A cut
/// advances <see cref="Shot"/>, which <see cref="Apply"/> copies to <see cref="Scene.CameraShot"/>, so
/// temporal anti-aliasing and motion blur start over instead of smearing the previous shot.
/// </summary>
public sealed class CameraDirector
{
    public const float TickSeconds = 1f / 60;

    private Run _active;
    private Run? _from;
    private CameraPose _frozen;
    private float _blendTime, _blendSeconds;
    private CameraEase _ease;
    private CameraFocus _focus;

    /// <summary>Start on <paramref name="rig"/> facing <paramref name="yaw"/>, with the eye <paramref name="pitch"/> above the pivot.</summary>
    public CameraDirector(CameraRig rig, CameraFocus focus, float yaw = 0, float pitch = .25f, CameraProbe? obstacles = null)
    {
        ArgumentNullException.ThrowIfNull(rig);
        rig.Validate();
        Check(focus);
        if (!float.IsFinite(yaw) || !float.IsFinite(pitch)) throw new ArgumentOutOfRangeException(nameof(yaw));
        Obstacles = obstacles;
        _focus = focus;
        _active = new Run(rig, yaw, pitch);
        _active.Snap(focus, Obstacles);
        Pose = PreviousPose = _active.Pose;
    }

    /// <summary>Obstacles that orbiting rigs avoid. Null turns collision avoidance off.</summary>
    public CameraProbe? Obstacles { get; set; }
    /// <summary>The rig in control, or being blended to.</summary>
    public CameraRig Rig => _active.Rig;
    /// <summary>Starts at zero and increases on every cut.</summary>
    public int Shot { get; private set; }
    /// <summary>The camera after the last tick, and the one before it.</summary>
    public CameraPose Pose { get; private set; }
    public CameraPose PreviousPose { get; private set; }
    /// <summary>Orbit direction of the active rig. Yaw zero puts the eye on the pivot's +Z side, looking toward -Z.</summary>
    public float Yaw => _active.Yaw;
    public float Pitch => _active.Pitch;
    /// <summary>Distance from the pivot to the eye after collision avoidance. Fade the subject out when it gets small.</summary>
    public float Reach => _active.Reach;
    /// <summary>Whether an obstacle holds the eye closer than the rig's distance.</summary>
    public bool Obstructed => _active.Reach < _active.Rig.Distance - 1e-4f;
    public bool Blending => _blendSeconds > 0;
    /// <summary>Progress of the current blend from 0 to 1, or 1 when no blend runs.</summary>
    public float BlendProgress => Blending ? Math.Clamp(_blendTime / _blendSeconds, 0, 1) : 1;

    /// <summary>Turn the orbit by player input. Pitch stays within the rig's limits. A fixed eye or an aim target ignores it.</summary>
    public void Turn(float yaw, float pitch)
    {
        if (!float.IsFinite(yaw) || !float.IsFinite(pitch)) throw new ArgumentOutOfRangeException(nameof(yaw));
        _active.Look(_active.Yaw + yaw, _active.Pitch + pitch);
    }

    /// <summary>Set the orbit direction, for example behind the subject on respawn.</summary>
    public void Look(float yaw, float pitch)
    {
        if (!float.IsFinite(yaw) || !float.IsFinite(pitch)) throw new ArgumentOutOfRangeException(nameof(yaw));
        _active.Look(yaw, pitch);
    }

    /// <summary>
    /// Advance one tick toward <paramref name="focus"/>. Call it once per tick, from OnTick.
    /// </summary>
    public void Tick(CameraFocus focus, float seconds = TickSeconds)
    {
        Check(focus);
        if (!(seconds > 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        _focus = focus;
        PreviousPose = Pose;
        _active.Step(focus, Obstacles, seconds);
        if (!Blending)
        {
            Pose = _active.Pose;
            return;
        }
        _from?.Step(focus, Obstacles, seconds);
        _blendTime += seconds;
        // Allow for rounding in the sum of tick lengths.
        if (_blendTime >= _blendSeconds - 1e-4f)
        {
            _blendSeconds = 0;
            _from = null;
            Pose = _active.Pose;
            return;
        }
        Pose = Mix(_from?.Pose ?? _frozen, _active.Pose, Ease(_ease, _blendTime / _blendSeconds));
    }

    /// <summary>
    /// Cut to <paramref name="rig"/> now: a new shot with no smoothing from the old one. The pose is ready
    /// at once, so a cut may replace this tick's <see cref="Tick"/>. A null rig keeps the current rig,
    /// for a respawn or teleport. The new rig keeps the current orbit direction; call Look to change it.
    /// </summary>
    public void Cut(CameraRig? rig, CameraFocus focus)
    {
        Check(focus);
        rig ??= _active.Rig;
        rig.Validate();
        _focus = focus;
        _active = new Run(rig, _active.Yaw, _active.Pitch);
        _active.Snap(focus, Obstacles);
        _from = null;
        _blendSeconds = _blendTime = 0;
        Shot++;
        Pose = PreviousPose = _active.Pose;
    }

    /// <summary>
    /// Move to <paramref name="rig"/> over <paramref name="seconds"/>. Both rigs keep following the focus
    /// while they blend, so a moving subject stays in frame. A blend is a camera move, not a cut, and keeps
    /// the shot. Starting a blend during another blends from the current mixed pose. Cut instead of
    /// blending when a wall lies between the two cameras: the straight path between them would cross it.
    /// </summary>
    public void Blend(CameraRig rig, float seconds, CameraEase ease = CameraEase.Smooth)
    {
        ArgumentNullException.ThrowIfNull(rig);
        rig.Validate();
        if (!(seconds >= 0) || !float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (Blending)
        {
            _frozen = Pose;
            _from = null;
        }
        else _from = _active;
        _active = new Run(rig, _active.Yaw, _active.Pitch);
        _active.Snap(_focus, Obstacles);
        _ease = ease;
        _blendTime = 0;
        _blendSeconds = seconds;
        if (seconds == 0)
        {
            _from = null;
            Pose = _active.Pose;
        }
    }

    /// <summary>
    /// Show <paramref name="pose"/> for this tick instead of the active rig, for a scripted shot. Call it after
    /// <see cref="Tick"/>. The rig keeps following its focus underneath, and the next Tick shows it again.
    /// <paramref name="cut"/> starts a new shot. <see cref="TimelinePlayer.Direct"/> calls this for a cutscene.
    /// </summary>
    public void Show(CameraPose pose, bool cut = false)
    {
        if (!CameraRig.Finite(pose.Eye) || !CameraRig.Finite(pose.Target) || !float.IsFinite(pose.Roll)
            || !(pose.FieldOfView is > 0 and < MathF.PI) || Vector3.DistanceSquared(pose.Eye, pose.Target) < 1e-10f)
            throw new ArgumentOutOfRangeException(nameof(pose), "Expected a finite camera pose with a viewing direction and a field of view.");
        Pose = pose;
        if (!cut) return;
        PreviousPose = pose;
        Shot++;
    }

    public CameraDirectorState Capture() => new(_active.Capture(), _from?.Capture(), _frozen, _blendTime, _blendSeconds, _ease,
        _focus, Shot, Pose, PreviousPose);

    /// <summary>Continue from a saved state. <see cref="Obstacles"/> stay as they are.</summary>
    public void Restore(CameraDirectorState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        state.Active.Rig.Validate();
        state.From?.Rig.Validate();
        Check(state.Focus);
        _active = Run.From(state.Active);
        _from = state.From is { } from ? Run.From(from) : null;
        (_frozen, _blendTime, _blendSeconds, _ease, _focus) = (state.Frozen, state.BlendTime, state.BlendSeconds, state.Ease, state.Focus);
        (Shot, Pose, PreviousPose) = (state.Shot, state.Pose, state.PreviousPose);
    }

    /// <summary>The camera part of the way from the previous tick to the last one, for interpolated Draw.</summary>
    public CameraPose PoseAt(float blend) =>
        blend >= 1 ? Pose : blend <= 0 ? PreviousPose : CameraPose.Lerp(PreviousPose, Pose, blend);

    /// <summary>
    /// Point the scene's camera: ViewProjection from <see cref="PoseAt"/>, <see cref="Scene.CameraShot"/>
    /// from <see cref="Shot"/>, and the eye in Lighting when the scene is lit. Returns the pose it drew.
    /// </summary>
    public CameraPose Apply(Scene scene, float aspect, float blend = 1) => Point(scene, aspect, PoseAt(blend));

    /// <summary>
    /// Point the scene's camera with a shake on top. The rig underneath does not feel it, so aim and collision
    /// avoidance stay steady. <paramref name="amount"/> is the player's setting, from 0, off, to 1.
    /// </summary>
    public CameraPose Apply(Scene scene, float aspect, float blend, CameraShake shake, float amount = 1)
    {
        ArgumentNullException.ThrowIfNull(shake);
        return Point(scene, aspect, shake.Apply(PoseAt(blend), blend, amount));
    }

    private CameraPose Point(Scene scene, float aspect, CameraPose pose)
    {
        ArgumentNullException.ThrowIfNull(scene);
        scene.ViewProjection = pose.ViewProjection(aspect, Rig.Near, Rig.Far);
        scene.CameraShot = Shot;
        if (scene.Lighting is { } lighting)
            scene.Lighting = lighting with { EyeTime = new Vector4(pose.Eye, lighting.EyeTime.W) };
        return pose;
    }

    internal static float Ease(CameraEase ease, float t)
    {
        t = Math.Clamp(t, 0, 1);
        return ease switch
        {
            CameraEase.Smooth => t * t * (3 - 2 * t),
            CameraEase.In => t * t,
            CameraEase.Out => t * (2 - t),
            CameraEase.Smoother => Easing.Smoother(t),
            CameraEase.InOut => Easing.InOutQuad(t),
            CameraEase.InCubic => Easing.InCubic(t),
            CameraEase.OutCubic => Easing.OutCubic(t),
            CameraEase.InOutCubic => Easing.InOutCubic(t),
            CameraEase.InExpo => Easing.InExpo(t),
            CameraEase.OutExpo => Easing.OutExpo(t),
            CameraEase.InOutExpo => Easing.InOutExpo(t),
            CameraEase.InBack => Easing.InBack(t),
            CameraEase.OutBack => Easing.OutBack(t),
            CameraEase.InOutBack => Easing.InOutBack(t),
            CameraEase.InElastic => Easing.InElastic(t),
            CameraEase.OutElastic => Easing.OutElastic(t),
            CameraEase.InOutElastic => Easing.InOutElastic(t),
            CameraEase.InBounce => Easing.InBounce(t),
            CameraEase.OutBounce => Easing.OutBounce(t),
            CameraEase.InOutBounce => Easing.InOutBounce(t),
            _ => t
        };
    }

    // Move the eye in a straight line and turn the view direction, so the aim does not swing through
    // the space between two distant targets.
    internal static CameraPose Mix(CameraPose from, CameraPose to, float amount)
    {
        var a = Direction(from);
        var b = Direction(to);
        var turn = Vector3.Lerp(a, b, amount);
        var forward = turn.LengthSquared() > 1e-8f ? Vector3.Normalize(turn) : b;
        var eye = Vector3.Lerp(from.Eye, to.Eye, amount);
        return new CameraPose(eye, eye + forward, float.Lerp(from.FieldOfView, to.FieldOfView, amount),
            float.Lerp(from.Roll, to.Roll, amount));
    }

    private static Vector3 Direction(CameraPose pose) => Vector3.Normalize(pose.Target - pose.Eye);

    private static void Check(CameraFocus focus)
    {
        if (!CameraRig.Finite(focus.Position) || focus.AimAt is { } aim && !CameraRig.Finite(aim))
            throw new ArgumentOutOfRangeException(nameof(focus), "A camera focus needs finite positions.");
    }

    private static float Damp(float halfLife, float seconds) =>
        halfLife <= 0 ? 1 : 1 - MathF.Pow(2, -seconds / halfLife);

    private static Vector3 Back(float yaw, float pitch)
    {
        float c = MathF.Cos(pitch);
        return new(MathF.Sin(yaw) * c, MathF.Sin(pitch), MathF.Cos(yaw) * c);
    }

    // Yaw and pitch of the eye side for a view looking along forward.
    private static (float Yaw, float Pitch) Angles(Vector3 forward)
    {
        var back = -Vector3.Normalize(forward);
        return (MathF.Atan2(back.X, back.Z), MathF.Asin(Math.Clamp(back.Y, -1, 1)));
    }

    private static float Wrap(float angle)
    {
        angle %= MathF.Tau;
        return angle > MathF.PI ? angle - MathF.Tau : angle < -MathF.PI ? angle + MathF.Tau : angle;
    }

    // Gap kept between a shoulder offset and the obstacle that shortened it.
    private const float Skin = .01f;

    /// <summary>One rig's smoothed state.</summary>
    private sealed class Run(CameraRig rig, float yaw, float pitch)
    {
        public readonly CameraRig Rig = rig;
        public float Yaw = Wrap(yaw), Pitch = Math.Clamp(pitch, rig.MinPitch, rig.MaxPitch);
        public Vector3 Pivot, Aim;
        public float Reach;
        public CameraPose Pose;

        public CameraRunState Capture() => new(Rig, Yaw, Pitch, Pivot, Aim, Reach, Pose);

        public static Run From(CameraRunState s) =>
            new(s.Rig, 0, 0) { Yaw = s.Yaw, Pitch = s.Pitch, Pivot = s.Pivot, Aim = s.Aim, Reach = s.Reach, Pose = s.Pose };

        public void Look(float yaw, float pitch)
        {
            Yaw = Wrap(yaw);
            Pitch = Math.Clamp(pitch, Rig.MinPitch, Rig.MaxPitch);
        }

        public void Snap(CameraFocus focus, CameraProbe? probe)
        {
            Pivot = focus.Position + Rig.PivotOffset;
            Aim = focus.AimAt ?? Pivot;
            if (Rig.Eye is null && focus.AimAt is { } target && Vector3.DistanceSquared(target, Pivot) > 1e-8f)
            {
                var (y, p) = Angles(target - Pivot);
                Look(y, p);
            }
            Evaluate(probe, 1, snap: true);
        }

        public void Step(CameraFocus focus, CameraProbe? probe, float seconds)
        {
            Pivot = Vector3.Lerp(Pivot, focus.Position + Rig.PivotOffset, Damp(Rig.FollowHalfLife, seconds));
            float aim = Damp(Rig.AimHalfLife, seconds);
            Aim = Vector3.Lerp(Aim, focus.AimAt ?? Pivot, aim);
            // An orbit keeps a locked target in view by turning toward it around the pivot.
            if (Rig.Eye is null && focus.AimAt is { } target && Vector3.DistanceSquared(target, Pivot) > 1e-8f)
            {
                var (y, p) = Angles(target - Pivot);
                Look(Yaw + Wrap(y - Yaw) * aim, float.Lerp(Pitch, p, aim));
            }
            Evaluate(probe, Damp(Rig.RecoverHalfLife, seconds), snap: false);
        }

        private void Evaluate(CameraProbe? probe, float recover, bool snap)
        {
            if (Rig.Eye is { } fixedEye)
            {
                var toward = Aim - fixedEye;
                var forward = toward.LengthSquared() > 1e-8f ? Vector3.Normalize(toward)
                    : Pose.Target != Pose.Eye ? Direction(Pose) : -Back(Yaw, Pitch);
                (Yaw, Pitch) = Angles(forward);
                Reach = 0;
                Pose = new CameraPose(fixedEye, fixedEye + forward, Rig.FieldOfView, Rig.Roll);
                return;
            }
            var back = Back(Yaw, Pitch);
            var right = Vector3.Normalize(Vector3.Cross(-back, Vector3.UnitY));
            var up = Vector3.Cross(right, -back);
            float radius = Rig.NearClearance;
            var origin = Pivot;
            var shoulder = right * Rig.Shoulder.X + up * Rig.Shoulder.Y;
            float side = shoulder.Length();
            if (side > 1e-6f)
            {
                var direction = shoulder / side;
                // Stop a skin short of contact. A sweep that starts touching a wall would flip
                // between free and blocked on rounding from tick to tick.
                origin += direction * (probe is null ? side : Math.Clamp(probe(origin, direction, side, radius + Skin), 0, side));
            }
            float free = Rig.Distance;
            if (probe is not null && free > 0) free = Math.Clamp(probe(origin, back, free, radius), 0, free);
            // Pull in at once so the eye never enters a wall; ease back out to avoid pumping.
            Reach = snap ? free : MathF.Min(free, float.Lerp(Reach, free, recover));
            var eye = origin + back * Reach;
            Pose = new CameraPose(eye, eye - back * MathF.Max(Rig.Distance, 1), Rig.FieldOfView, Rig.Roll);
        }
    }
}
