using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>Find the highest walkable surface near a point. Usually a lambda around <see cref="Physics3D.FindGround"/>.</summary>
public delegate bool GroundQuery(Vector3 point, float up, float down, out GroundHit hit);

/// <summary>Distances are in world units and assume metres. Scale them for other units.</summary>
public sealed record FootSettings
{
    public static FootSettings Default { get; } = new();

    /// <summary>How far above and below the character's feet to look for ground.</summary>
    public float Up { get; init; } = .35f;
    public float Down { get; init; } = .5f;
    /// <summary>Distance from the contact point to the heel and to the toe. Both are probed.</summary>
    public float Heel { get; init; } = .08f;
    public float Toe { get; init; } = .12f;
    /// <summary>A foot is planted while the animation holds it no higher than this above the character's ground.</summary>
    public float ContactHeight { get; init; } = .025f;
    /// <summary>How far the animation may drag a planted foot before it steps to catch up.</summary>
    public float MaxDrift { get; init; } = .22f;
    /// <summary>How far the body may turn over a planted foot before it steps, in radians.</summary>
    public float MaxTwist { get; init; } = .6f;
    /// <summary>Steepest ground the sole tilts to, in radians.</summary>
    public float MaxTilt { get; init; } = .7f;
    /// <summary>A swinging foot rises for ground it will be over this many seconds from now.</summary>
    public float LookAhead { get; init; } = .1f;
    /// <summary>Time constant that absorbs changes of ground and of planting.</summary>
    public float Ease { get; init; } = .05f;
    /// <summary>Time constant that absorbs a step up or down of the whole character.</summary>
    public float BodyEase { get; init; } = .09f;
    /// <summary>A vertical speed above this, in units per second, counts as such a step.</summary>
    public float StepSpeed { get; init; } = 2.5f;
    /// <summary>Seconds and height of a catch-up step.</summary>
    public float StepTime { get; init; } = .22f;
    public float StepLift { get; init; } = .05f;
    /// <summary>Seconds to return the feet to the animation when the character leaves the ground.</summary>
    public float Blend { get; init; } = .12f;

    internal void Validate()
    {
        foreach (float v in new[] { Up, Down, Heel, Toe, ContactHeight, MaxDrift, MaxTwist, MaxTilt, LookAhead, StepLift })
            if (!(v >= 0 && float.IsFinite(v))) throw new ArgumentException("Expected finite nonnegative foot settings.");
        foreach (float v in new[] { Ease, BodyEase, StepSpeed, StepTime, Blend })
            if (!(v > 0 && float.IsFinite(v))) throw new ArgumentException("Expected finite positive foot times and speeds.");
        if (MaxTilt >= MathF.PI / 2) throw new ArgumentException("Expected a tilt below 90 degrees.");
    }
}

/// <summary>Where a foot stands after the last update.</summary>
/// <param name="Planted">The foot holds its place on the ground.</param>
/// <param name="Supported">Ground was found under the foot.</param>
/// <param name="Gap">Height of the goal above the ground under it. Negative while the foot still eases up onto a step.</param>
/// <param name="Drift">Distance from the planted position to where the animation wants the foot.</param>
public readonly record struct FootContact(bool Planted, bool Supported, GroundHit Ground, float Gap, float Drift);

/// <summary>
/// Turns an animated stride on flat ground into foot goals on real ground. A foot that the animation holds down is
/// locked where it landed, so it neither slides nor turns with the body. A swinging foot keeps its animated
/// height above the ground under it and rises early for a step ahead. Advance it once per fixed tick, then pass the
/// goals to <see cref="BodyIk"/> with <see cref="Placement"/>. See docs/animation.md#foot-placement.
/// </summary>
public sealed class FootPlanter
{
    private const uint Magic = 0x3150464d; // "MFP1"
    // A foot whose animated height grows faster than this is leaving the ground, in units per second.
    private const float RiseSpeed = .1f;

    private struct Foot
    {
        public bool Planted, Supported, Seen;
        // While planted: the contact point and heading held in the world.
        public Vector3 Lock;
        public float Heading;
        // A plane under the foot.
        public Vector3 Point, Normal, Velocity;
        // Differences between the last output and the current target, which decay to nothing.
        public Vector3 Offset;
        public Quaternion Turn;
        public Vector3 Last;
        public float Step;
    }

    private readonly BodyIk _ik;
    private readonly int[] _limbs;
    private readonly FootSettings _settings;
    private readonly Foot[] _feet;
    private readonly IkGoal[] _goals;
    private readonly FootContact[] _contacts;
    private float _rise, _lastHeight, _weight;
    private bool _grounded, _started;

    public FootPlanter(BodyIk ik, string[] feet, FootSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(ik);
        ArgumentNullException.ThrowIfNull(feet);
        if (feet.Length == 0 || feet.Distinct().Count() != feet.Length) throw new ArgumentException("Expected distinct feet.", nameof(feet));
        _ik = ik;
        _limbs = [.. feet.Select(ik.Limb)];
        _settings = settings ?? FootSettings.Default;
        _settings.Validate();
        _feet = new Foot[feet.Length];
        _goals = new IkGoal[feet.Length];
        _contacts = new FootContact[feet.Length];
        Reset();
    }

    /// <summary>The character's placement with steps smoothed out. Solve and draw with this one.</summary>
    public Matrix4x4 Placement { get; private set; } = Matrix4x4.Identity;
    public ReadOnlySpan<FootContact> Contacts => _contacts;
    /// <summary>The goals of the last update, one per foot.</summary>
    public ReadOnlySpan<IkGoal> Goals => _goals;

    /// <summary>Forget the ground and the locks, such as after a teleport.</summary>
    public void Reset()
    {
        Array.Fill(_feet, new Foot { Turn = Quaternion.Identity, Normal = Vector3.UnitY });
        Array.Clear(_contacts);
        _rise = _lastHeight = _weight = 0;
        _grounded = _started = false;
    }

    /// <summary>
    /// Advance by one tick. <paramref name="local"/> is the animated pose and <paramref name="placement"/> puts the
    /// rig's origin on the character's feet, with Y up. While <paramref name="grounded"/> is false the feet
    /// return to the animation.
    /// </summary>
    public ReadOnlySpan<IkGoal> Update(ReadOnlySpan<Bone> local, in Matrix4x4 placement, GroundQuery ground, bool grounded, float seconds)
    {
        ArgumentNullException.ThrowIfNull(ground);
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        var s = _settings;
        float height = placement.M42;
        // The controller steps up a stair within one tick. The body follows over several.
        if (grounded && _grounded && MathF.Abs(height - _lastHeight) > s.StepSpeed * seconds) _rise += _lastHeight - height;
        _rise *= MathF.Exp(-seconds / s.BodyEase);
        float before = _lastHeight;
        _lastHeight = height;
        // Landing takes the feet over at once and moves what they had not blended yet into the easing, so a
        // foot can lock on its first tick.
        bool landed = grounded && _weight < 1;
        float blended = Smooth(_weight);
        _weight = grounded ? 1 : _started ? MathF.Max(0, _weight - seconds / s.Blend) : 0;
        _started = true;
        _grounded = grounded;
        var placed = placement;
        placed.M42 += _rise;
        Placement = placed;

        float keep = MathF.Exp(-seconds / s.Ease);
        for (int i = 0; i < _feet.Length; i++)
        {
            ref var f = ref _feet[i];
            var pose = _ik.ContactPose(local, _limbs[i], placement);
            var limb = _ik.Definition(_limbs[i]);
            float lift = pose.Position.Y - height;
            var forward = Vector3.Transform(limb.Forward, pose.Rotation);
            float heading = MathF.Atan2(forward.X, forward.Z);
            // The animation lifts the foot before it clears the contact height. Let go then, not when it is already far ahead.
            bool rising = f.Seen && lift - (f.Last.Y - before) > RiseSpeed * seconds;
            bool lifted = lift > 1.5f * s.ContactHeight || rising && lift > .2f * s.ContactHeight;
            var velocity = f.Seen ? (pose.Position - f.Last) / seconds : default;
            if (!f.Seen)
            {
                f.Lock = pose.Position;
                f.Heading = heading;
            }

            // A platform carries the ground and a planted foot.
            var carried = f.Velocity * seconds;
            f.Point += carried;
            f.Lock += carried;
            var (oldPosition, oldTurn) = Target(f, pose, heading, lift);

            if (landed && f.Seen)
            {
                var animated = pose.Position + Vector3.UnitY * _rise;
                f.Offset = (oldPosition + f.Offset - animated) * blended;
                f.Turn = Quaternion.Slerp(Quaternion.Identity, Quaternion.Normalize(f.Turn * oldTurn * Quaternion.Inverse(pose.Rotation)), blended);
                (oldPosition, oldTurn) = (animated, pose.Rotation);
                f.Planted = false;
            }

            // The old plane still holds here, so any difference from the new one is a real step.
            f.Step = MathF.Max(0, f.Step - seconds);
            bool planted = f.Planted;
            float drift = Flat(pose.Position - f.Lock).Length(), twist = MathF.Abs(Wrap(heading - f.Heading));
            if (planted)
            {
                bool over = drift > s.MaxDrift || twist > s.MaxTwist;
                // Two feet do not catch up at once unless one is far off.
                bool far = drift > 1.5f * s.MaxDrift || twist > 1.5f * s.MaxTwist;
                bool step = over && (far || !Stepping(i));
                if (!grounded || !f.Supported || lifted || step)
                {
                    planted = false;
                    if (step && grounded && f.Supported && !lifted) f.Step = s.StepTime;
                }
            }
            else if (grounded && f.Step == 0 && !rising && lift <= s.ContactHeight)
            {
                planted = true;
                // Hold the foot where it is, not where the animation would like it.
                f.Lock = pose.Position + Flat(f.Offset);
                f.Heading = heading;
            }
            f.Planted = planted;
            Support(ref f, planted ? f.Lock : pose.Position, planted ? default : velocity, planted ? f.Heading : heading, height, ground);
            if (!f.Supported) f.Planted = planted = false;

            var (position, turn) = Target(f, pose, heading, lift);
            if (f.Seen)
            {
                f.Offset += oldPosition - position;
                f.Turn = Quaternion.Normalize(f.Turn * oldTurn * Quaternion.Inverse(turn));
            }
            f.Offset *= keep;
            f.Turn = Quaternion.Slerp(Quaternion.Identity, f.Turn, keep);
            f.Seen = true;
            f.Last = pose.Position;

            var at = position + f.Offset;
            if (f.Step > 0) at.Y += s.StepLift * MathF.Sin(MathF.PI * f.Step / s.StepTime);
            _goals[i] = new(_limbs[i], at)
            {
                Rotation = Quaternion.Normalize(f.Turn * turn),
                Weight = Smooth(_weight)
            };
            _contacts[i] = new(planted, f.Supported,
                f.Supported ? new(Height(f, at), f.Normal, f.Velocity) : default,
                f.Supported ? at.Y - Height(f, at) : 0, planted ? Flat(pose.Position - f.Lock).Length() : 0);
        }
        return _goals;
    }

    private bool Stepping(int except)
    {
        for (int i = 0; i < _feet.Length; i++)
            if (i != except && (!_feet[i].Planted || _feet[i].Step > 0)) return true;
        return false;
    }

    // The goal under the foot's current mode, before easing.
    private (Vector3 Position, Quaternion Rotation) Target(in Foot f, in JointPose pose, float heading, float lift)
    {
        if (!f.Supported) return (pose.Position + Vector3.UnitY * _rise, pose.Rotation);
        var position = f.Planted ? f.Lock : pose.Position;
        position.Y = Height(f, position) + (f.Planted ? 0 : lift);
        var tilt = BodyIk.Arc(Vector3.UnitY, f.Normal);
        float angle = 2 * MathF.Acos(MathF.Min(1, MathF.Abs(tilt.W)));
        if (angle > _settings.MaxTilt) tilt = Quaternion.Slerp(Quaternion.Identity, tilt, _settings.MaxTilt / angle);
        var rotation = f.Planted
            ? Quaternion.CreateFromAxisAngle(Vector3.UnitY, Wrap(f.Heading - heading)) * pose.Rotation : pose.Rotation;
        return (position, Quaternion.Normalize(tilt * rotation));
    }

    // Choose the surface that holds the foot highest: heel, toe or, for a swinging foot, what comes next.
    private void Support(ref Foot f, Vector3 at, Vector3 velocity, float heading, float height, GroundQuery ground)
    {
        var s = _settings;
        var toe = new Vector3(MathF.Sin(heading), 0, MathF.Cos(heading));
        bool found = false;
        var point = Vector3.Zero;
        GroundHit best = default;
        float highest = float.NegativeInfinity;
        void Probe(Vector3 p, bool ahead = false)
        {
            p.Y = height;
            if (!ground(p, s.Up, s.Down, out var hit)) return;
            if (!(hit.Normal.Y > 0) || !float.IsFinite(hit.Height)) throw new InvalidOperationException("Expected finite ground that faces up.");
            // The height this surface gives the contact point if the sole lies on it.
            float here = hit.Height + ((p.X - at.X) * hit.Normal.X + (p.Z - at.Z) * hit.Normal.Z) / hit.Normal.Y;
            // Prefer the surface under the middle when they agree, such as along one ramp. A distant
            // surface may only raise the foot onto something the body can stand on.
            if (found && here <= highest + 1e-4f || ahead && here > height + s.Up) return;
            found = true;
            highest = here;
            best = hit;
            point = p with { Y = hit.Height };
        }
        Probe(at);
        Probe(at + toe * s.Toe);
        Probe(at - toe * s.Heel);
        // Ground ahead only matters if there is ground here to leave.
        if (found && velocity != default) Probe(at + Flat(velocity) * s.LookAhead, true);
        f.Supported = found;
        if (!found)
        {
            f.Velocity = default;
            return;
        }
        (f.Point, f.Normal, f.Velocity) = (point, Vector3.Normalize(best.Normal), best.Velocity);
    }

    private static float Height(in Foot f, Vector3 at) =>
        f.Point.Y - ((at.X - f.Point.X) * f.Normal.X + (at.Z - f.Point.Z) * f.Normal.Z) / f.Normal.Y;
    private static Vector3 Flat(Vector3 v) => v with { Y = 0 };
    private static float Smooth(float t) => t * t * (3 - 2 * t);
    private static float Wrap(float angle) => MathF.IEEERemainder(angle, MathF.Tau);

    /// <summary>Save the locks and easing, such as from <c>ICheckpointableGame</c>.</summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Magic);
            w.Write(_feet.Length);
            foreach (float v in new[] { _rise, _lastHeight, _weight }) w.Write(v);
            w.Write(_grounded);
            w.Write(_started);
            foreach (var f in _feet)
            {
                w.Write(f.Planted);
                w.Write(f.Supported);
                w.Write(f.Seen);
                foreach (var v in new[] { f.Lock, f.Point, f.Normal, f.Velocity, f.Offset, f.Last })
                {
                    w.Write(v.X);
                    w.Write(v.Y);
                    w.Write(v.Z);
                }
                foreach (float v in new[] { f.Heading, f.Step, f.Turn.X, f.Turn.Y, f.Turn.Z, f.Turn.W }) w.Write(v);
            }
        }
        return stream.ToArray();
    }

    /// <summary>Resume from a snapshot. The next update continues exactly. Goals and contacts are not part of it.</summary>
    public void Restore(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        float Next()
        {
            float v = r.ReadSingle();
            return float.IsFinite(v) ? v : throw new InvalidDataException("Invalid foot state.");
        }
        Vector3 Vector() => new(Next(), Next(), Next());
        try
        {
            if (r.ReadUInt32() != Magic || r.ReadInt32() != _feet.Length)
                throw new InvalidDataException("Not a snapshot of these feet.");
            float rise = Next(), last = Next(), weight = Next();
            bool grounded = r.ReadBoolean(), started = r.ReadBoolean();
            var feet = new Foot[_feet.Length];
            for (int i = 0; i < feet.Length; i++)
            {
                ref var f = ref feet[i];
                (f.Planted, f.Supported, f.Seen) = (r.ReadBoolean(), r.ReadBoolean(), r.ReadBoolean());
                f.Lock = Vector();
                f.Point = Vector();
                f.Normal = Vector();
                f.Velocity = Vector();
                f.Offset = Vector();
                f.Last = Vector();
                f.Heading = Next();
                f.Step = Next();
                f.Turn = new(Next(), Next(), Next(), Next());
                if (!(f.Normal.Y > 0) || !(f.Turn.LengthSquared() > .5f) || !(f.Step >= 0)) throw new InvalidDataException("Invalid foot state.");
            }
            if (!(weight is >= 0 and <= 1) || r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Invalid foot state.");
            feet.CopyTo(_feet, 0);
            (_rise, _lastHeight, _weight, _grounded, _started) = (rise, last, weight, grounded, started);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("Truncated foot snapshot.");
        }
    }
}
