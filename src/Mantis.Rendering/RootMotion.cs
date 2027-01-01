using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// A walk over the ground: a horizontal move in the character's own frame (X is its left, Y its +Z front)
/// followed by a left turn in radians. Turns add up, so a full pirouette is 2π rather than zero.
/// </summary>
public readonly record struct RootStep(Vector2 Move, float Turn)
{
    /// <summary>The single step that equals this one followed by another in the turned frame.</summary>
    public RootStep Then(RootStep next) => new(Move + Rotate(next.Move, Turn), Turn + next.Turn);

    /// <summary>The step that returns to the start.</summary>
    public RootStep Inverse() => new(Rotate(-Move, -Turn), -Turn);

    /// <summary>The world XZ velocity that covers this step in the given time from a heading.</summary>
    public Vector2 Velocity(float yaw, float seconds = Physics3D.TickSeconds)
    {
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        return Rotate(Move, yaw) / seconds;
    }

    /// <summary>Rotate an XZ vector like <see cref="Matrix4x4.CreateRotationY(float)"/> does.</summary>
    internal static Vector2 Rotate(Vector2 v, float yaw)
    {
        var (sin, cos) = MathF.SinCos(yaw);
        return new(v.X * cos + v.Y * sin, v.Y * cos - v.X * sin);
    }
}

/// <summary>How the ground travel of a clip is divided between the root and the pose.</summary>
public enum RootCurve
{
    /// <summary>The root follows every horizontal move and turn of the motion bone.</summary>
    Exact,
    /// <summary>
    /// The root moves and turns at a constant rate along an arc, and the pose keeps the sway around it. Use it when the
    /// travel is on the hips, so a collision box does not shake with each step.
    /// </summary>
    Uniform
}

/// <summary>
/// The ground travel that <see cref="Extract"/> took out of a clip. The clip then plays in place, and an
/// <see cref="Animator"/> reports the travel of each update. See docs/animation.md#root-motion.
/// </summary>
public sealed class RootMotion
{
    private readonly float[] _times;
    private readonly RootStep[] _path;

    /// <summary>Travel of one whole cycle.</summary>
    public RootStep Cycle => _path[^1];
    public float Duration => _times[^1];

    private RootMotion(float[] times, RootStep[] path)
    {
        _times = times;
        _path = path;
    }

    /// <summary>Travel from the start of the clip, clamped to its ends.</summary>
    public RootStep At(float seconds)
    {
        if (!float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (seconds <= _times[0]) return _path[0];
        if (seconds >= _times[^1]) return _path[^1];
        int hi = Array.BinarySearch(_times, seconds);
        if (hi >= 0) return _path[hi];
        hi = ~hi;
        float t = (seconds - _times[hi - 1]) / (_times[hi] - _times[hi - 1]);
        var (a, b) = (_path[hi - 1], _path[hi]);
        return new(Vector2.Lerp(a.Move, b.Move, t), float.Lerp(a.Turn, b.Turn, t));
    }

    /// <summary>
    /// Travel between two unwrapped normalized times, where 1 is one cycle. Crossing the end of a cycle
    /// continues from where that cycle arrived. A step backward in time returns the opposite travel.
    /// </summary>
    public RootStep Between(double from, double to)
    {
        if (!double.IsFinite(from) || !double.IsFinite(to) || Math.Abs(to - from) > 1e6)
            throw new ArgumentOutOfRangeException(nameof(to));
        if (to < from) return Between(to, from).Inverse();
        double first = Math.Floor(from), last = Math.Floor(to);
        var end = At((float)((to - last) * Duration));
        var step = At((float)((from - first) * Duration)).Inverse();
        // Beyond 2^53 adding one to the absolute time can round back to the same double.
        int cycles = (int)(last - first);
        for (int cycle = 0; cycle < cycles; cycle++) step = step.Then(Cycle);
        return step.Then(end);
    }

    /// <summary>
    /// The share of the clip's straight travel that is behind it at a normalized time, from 0 at the start to 1 at the end. A jump
    /// clip can pace a navigation link with it, whatever the width of the gap. See <see cref="NavCrowd.Follow"/>.
    /// </summary>
    public float Share(float time)
    {
        var way = Cycle.Move;
        float length = way.X * way.X + way.Y * way.Y;
        if (length < 1e-8f) throw new InvalidOperationException("The clip does not travel.");
        var at = At(Math.Clamp(time, 0, 1) * Duration).Move;
        return (at.X * way.X + at.Y * way.Y) / length;
    }

    /// <summary>
    /// Steer one interval of a travelling clip toward a contact. Target is the remaining displacement
    /// in the body's current local XZ plane. Recompute it from the actual motor position each tick.
    /// Pace the correction by straight travel, cap it in metres per step and keep the authored turn.
    /// </summary>
    public RootStep Approach(float from, float to, Vector2 target, float maxCorrection)
    {
        if (!(from >= 0 && from <= 1)) throw new ArgumentOutOfRangeException(nameof(from));
        if (!(to >= from && to <= 1)) throw new ArgumentOutOfRangeException(nameof(to));
        if (!float.IsFinite(target.X) || !float.IsFinite(target.Y)) throw new ArgumentOutOfRangeException(nameof(target));
        if (!float.IsFinite(maxCorrection) || maxCorrection < 0) throw new ArgumentOutOfRangeException(nameof(maxCorrection));
        if (from == to) return default;
        var step = Between(from, to);
        float start = Share(from);
        float weight = to == 1 ? 1 : start >= 1 ? 0 : Math.Clamp((Share(to) - start) / (1 - start), 0, 1);
        var correction = (target - Between(from, 1).Move) * weight;
        float length = correction.Length();
        if (length > maxCorrection) correction *= maxCorrection / length;
        return step with { Move = step.Move + correction };
    }

    internal RootMotion Scaled(float scale) => new(_times, [.. _path.Select(p => p with { Move = p.Move * scale })]);

    /// <summary>
    /// Move the horizontal travel and the turn of one bone out of a clip. Returns the clip playing in place
    /// with its <see cref="MotionClip.Root"/> set. Playing it at a placement that follows the travel shows
    /// the original motion. Height, pitch and roll stay in the pose. Only this bone and its descendants
    /// are moved, so choose the bone that carries the whole body.
    /// </summary>
    public static MotionClip Extract(SkinnedModel model, MotionClip clip, string bone,
        RootCurve curve = RootCurve.Exact, float keysPerSecond = 60)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(clip);
        if (!Enum.IsDefined(curve)) throw new ArgumentOutOfRangeException(nameof(curve));
        if (clip.LastBone >= model.Bones.Count) throw new ArgumentException("The clip belongs to another rig.", nameof(clip));
        if (clip.Root != null) throw new ArgumentException($"Clip '{clip.Name}' already has its root motion extracted.", nameof(clip));
        int index = model.FindBone(bone);
        var skeleton = new RigSpace(model);
        var times = clip.KeyTimes(keysPerSecond);
        var rest = skeleton.Rest;
        var poses = new (Quaternion Rotation, Vector3 Position)[times.Length];
        var frames = new RootStep[times.Length];
        var parents = new (Quaternion Rotation, Vector3 Position, float Scale)[times.Length];
        var local = new Bone[model.Bones.Count];
        var space = new JointSpace(local.Length);
        float turn = 0;
        for (int k = 0; k < times.Length; k++)
        {
            model.Reset(local);
            clip.Sample(local, times[k], loop: false);
            skeleton.Evaluate(local, space);
            poses[k] = (space.Rotation[index], space.Position[index]);
            int parent = model.Bones[index].Parent;
            parents[k] = parent < 0 ? (Quaternion.Identity, Vector3.Zero, 1)
                : (space.Rotation[parent], space.Position[parent], skeleton.Scale[parent]);
            turn = RigSpace.Unwrap(RigSpace.Heading(space.Rotation[index], rest.Rotation[index]), turn);
            var at = new Vector2(poses[k].Position.X, poses[k].Position.Z);
            var from = new Vector2(rest.Position[index].X, rest.Position[index].Z);
            frames[k] = new(at - RootStep.Rotate(from, turn), turn);
        }
        // Travel is relative to the first frame, which stays in the pose.
        var start = frames[0].Inverse();
        var path = new RootStep[times.Length];
        for (int k = 0; k < times.Length; k++) path[k] = Relative(frames[k], start);
        if (curve == RootCurve.Uniform)
        {
            var total = path[^1];
            // Constant speed at a constant turn rate follows an arc. Find the forward velocity whose arc
            // ends at the clip's travel. Whole turns that also travel have none and take a straight line.
            var (a, b) = Arc(total.Turn);
            float determinant = a * a + b * b;
            bool straight = determinant < 1e-4f;
            var forward = straight ? total.Move
                : new Vector2(total.Move.X * a - total.Move.Y * b, total.Move.Y * a + total.Move.X * b) / determinant;
            for (int k = 0; k < times.Length; k++)
            {
                float t = times[^1] > 0 ? times[k] / times[^1] : 0;
                (a, b) = straight ? (1, 0) : Arc(total.Turn * t);
                path[k] = new(new Vector2(forward.X * a + forward.Y * b, forward.Y * a - forward.X * b) * t, total.Turn * t);
            }
        }

        var translation = new Vector4[times.Length];
        var rotation = new Vector4[times.Length];
        for (int k = 0; k < times.Length; k++)
        {
            var back = path[k].Inverse();
            var spin = Quaternion.CreateFromAxisAngle(Vector3.UnitY, back.Turn);
            var position = Vector3.Transform(poses[k].Position, spin) + new Vector3(back.Move.X, 0, back.Move.Y);
            var (r, p, s) = parents[k];
            var inverse = Quaternion.Conjugate(r);
            translation[k] = new(Vector3.Transform(position - p, inverse) / s, 0);
            rotation[k] = RigSpace.Near(inverse * spin * poses[k].Rotation, k > 0 ? rotation[k - 1] : default);
        }
        BoneTrack[] tracks =
        [
            .. clip.Tracks.Where(t => t.Bone != index || t.Path == TrackPath.Scale),
            new(index, TrackPath.Translation, Interpolation.Linear, times, translation),
            new(index, TrackPath.Rotation, Interpolation.Linear, times, rotation)
        ];
        return new MotionClip(clip.Name, tracks, [.. clip.Morphs]) { Root = new RootMotion(times, path) };
    }

    // The mean cosine and sine of the headings from zero to an angle.
    private static (float Cos, float Sin) Arc(float angle) => MathF.Abs(angle) < 1e-3f
        ? (1 - angle * angle / 6, angle / 2) : (MathF.Sin(angle) / angle, (1 - MathF.Cos(angle)) / angle);

    // The frame that maps the first pose onto the current one: current ∘ start⁻¹, both about the rig origin.
    private static RootStep Relative(RootStep current, RootStep startInverse) => current.Then(startInverse);
}

/// <summary>What a character did with one step of root motion.</summary>
/// <param name="Contact">The contact from <see cref="CharacterMotor.Traverse"/>.</param>
/// <param name="Requested">World XZ distance the animation asked for.</param>
/// <param name="Moved">World XZ distance covered, including a platform's.</param>
public readonly record struct RootContact(PhysicsContact Contact, Vector2 Requested, Vector2 Moved);

public static class RootMotionPhysics
{
    /// <summary>
    /// Walk a character by a step of root motion from its current heading, with the same walls, platforms,
    /// ramps and stairs as <see cref="CharacterMotor.Traverse"/>. The motor takes the animation's speed at
    /// once instead of accelerating to it. Add <see cref="RootStep.Turn"/> to the heading afterwards.
    /// </summary>
    public static RootContact Follow(this CharacterMotor motor, RootStep step, float yaw, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms = default, ReadOnlySpan<WalkRamp> ramps = default, float stepHeight = 0,
        float gravity = 9.81f, float seconds = Physics3D.TickSeconds, Terrain? terrain = null)
    {
        ArgumentNullException.ThrowIfNull(motor);
        if (!float.IsFinite(yaw)) throw new ArgumentOutOfRangeException(nameof(yaw));
        var velocity = step.Velocity(yaw, seconds);
        var before = motor.Feet;
        var contact = motor.Traverse(velocity, solids, platforms, ramps, stepHeight, acceleration: 1e9f, gravity: gravity, seconds: seconds, terrain: terrain);
        var moved = motor.Feet - before;
        return new(contact, velocity * seconds, new(moved.X, moved.Z));
    }
}
