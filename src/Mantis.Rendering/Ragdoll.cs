using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// One rigid part of a ragdoll. It follows a bone and hangs from the part of the nearest bone above it. Give the
/// shapes, axes and directions in rig space, as they lie in the bind pose. The joint is a ball unless
/// <paramref name="Axis"/> makes it a hinge. The topmost part has no joint.
/// </summary>
public sealed record RagdollPart(string Bone, params RigidShape[] Shapes)
{
    /// <summary>Makes the joint a hinge about this rig-space axis, such as +X for a knee that faces +Z.</summary>
    public Vector3? Axis { get; init; }
    /// <summary>Hinge limits in radians from the bind pose.</summary>
    public float Lower { get; init; }
    public float Upper { get; init; }
    /// <summary>How far a ball joint swings from the middle of its cone, in radians.</summary>
    public float Swing { get; init; } = .5f;
    /// <summary>How far a ball joint twists either way from the bind pose, in radians.</summary>
    public float Twist { get; init; } = .3f;
    /// <summary>The direction this part has in the bind pose. The default points from the joint to the center of mass.</summary>
    public Vector3? Along { get; init; }
    /// <summary>The middle of the cone. The default is the bind direction. Lean a thigh forward and an arm out.</summary>
    public Vector3? Cone { get; init; }

    /// <summary>A part with one box around the line between two rig-space points.</summary>
    public static RagdollPart Limb(string bone, Vector3 from, Vector3 to, float halfWidth, float halfDepth, float density = 1)
    {
        var along = to - from;
        float length = along.Length();
        if (!(length > 0) || !float.IsFinite(length)) throw new ArgumentException("Expected two different points.", nameof(to));
        return new(bone, RigidShape.Box(new(halfWidth, .5f * length, halfDepth), .5f * (from + to), RigSpace.Arc(Vector3.UnitY, along), density));
    }
}

/// <summary>Times in seconds. Muscle torques are multiples of what holds a limb out level against 9.81 units/s².</summary>
public sealed record RagdollSettings
{
    public static RagdollSettings Default { get; } = new();

    /// <summary>The body holds its pose at first and goes limp over this time.</summary>
    public float BraceTime { get; init; } = .5f;
    /// <summary>Muscle torque at the moment of the fall.</summary>
    public float Brace { get; init; } = 2;
    /// <summary>How quickly the braced muscles pull toward the pose, in hertz.</summary>
    public float BraceHertz { get; init; } = 4;
    /// <summary>Torque with which a limp joint still resists motion. It keeps the limbs from flopping forever.</summary>
    public float Limp { get; init; } = .25f;
    /// <summary>The most that <see cref="Ragdoll.Push"/> speeds up one part at the point it hits, in units per second.</summary>
    public float PushSpeed { get; init; } = 5;
    /// <summary>The body counts as still while no part moves faster than this, in units per second.</summary>
    public float StillSpeed { get; init; } = .25f;
    /// <summary>Time to blend from the lying pose into the animation after <see cref="Ragdoll.Rise"/>.</summary>
    public float RiseTime { get; init; } = .5f;

    internal void Validate()
    {
        foreach (float v in new[] { Brace, BraceHertz, Limp, StillSpeed })
            if (!(v >= 0 && float.IsFinite(v))) throw new ArgumentException("Expected finite nonnegative ragdoll settings.");
        foreach (float v in new[] { BraceTime, RiseTime, PushSpeed })
            if (!(v > 0 && float.IsFinite(v))) throw new ArgumentException("Expected finite positive ragdoll times and push speed.");
    }
}

public enum RagdollMode
{
    /// <summary>The animation owns the pose. The parts are out of the physics world.</summary>
    Animated,
    /// <summary>Physics owns the pose. The parts collide.</summary>
    Limp,
    /// <summary>The pose blends from where the body lay to the animation. The parts are out of the physics world.</summary>
    Rising
}

/// <summary>How the body lies.</summary>
/// <param name="Hips">World position of the topmost part.</param>
/// <param name="Facing">The level direction that the character faces after getting up. It faces its feet when it
/// lies on its back and away from them when it lies on its front.</param>
/// <param name="Yaw">The heading of <paramref name="Facing"/>, where zero faces +Z.</param>
/// <param name="FaceUp">Whether it lies on its back, to pick the matching clip.</param>
/// <param name="Still">For how long nothing has moved, in seconds.</param>
public readonly record struct RagdollRest(Vector3 Hips, Vector3 Facing, float Yaw, bool FaceUp, float Still);

/// <summary>
/// Hands a character's pose to rigid bodies on an impact and back to its animation afterward. The parts only
/// collide while the character is limp. Before and after, the game's own collider is the only authority and
/// nothing that the pose does can move the world. Each tick, call <see cref="Apply"/> to layer the ragdoll over the
/// animated pose, then any IK, then <see cref="Track"/> with the pose that is shown. See docs/animation.md#ragdolls.
/// </summary>
public sealed class Ragdoll
{
    private const uint Magic = 0x3147524d; // "MRG1"
    // Time to ease bones between parts, and any animated stretch, into the ragdoll's fixed proportions.
    private const float SettleTime = .15f;

    private readonly struct Part(int bone, int parent, int body, int joint, Vector3 offset, float torque)
    {
        public readonly int Bone = bone, Parent = parent, Body = body, Joint = joint;
        // From the parent part's origin, in its frame.
        public readonly Vector3 Offset = offset;
        // Holds everything below the joint out level.
        public readonly float Torque = torque;
    }

    private readonly SkinnedModel _model;
    private readonly RigidWorld _world;
    private readonly RagdollSettings _settings;
    private readonly RigSpace _space;
    private readonly JointSpace _pose;
    private readonly Part[] _parts;
    // Each bone's part or -1, and whether a part hangs below the bone.
    private readonly int[] _partOf;
    private readonly bool[] _carries;
    private readonly bool[] _aboveRoot;
    private readonly Bone[] _shown, _from;
    // Where the muscles pull each part, relative to the part above.
    private readonly Quaternion[] _aim;
    private readonly JointPose[] _now, _before;
    private readonly Quaternion _toRig;
    private JointPose _lay;
    private int _tracked;
    private bool _bracing;
    private float _still, _seconds = Physics3D.TickSeconds;

    /// <summary>
    /// Adds one disabled body per part and one joint per part below the topmost to the world. The game may share
    /// the world with its other bodies, or give the ragdoll a world of its own when the fall is only for show.
    /// </summary>
    public Ragdoll(RigidWorld world, SkinnedModel model, RagdollPart[] parts, RagdollSettings? settings = null, float friction = .6f)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(parts);
        if (parts.Length == 0 || parts.Any(p => p is null || p.Shapes is not { Length: > 0 })) throw new ArgumentException("Expected parts with shapes.", nameof(parts));
        _settings = settings ?? RagdollSettings.Default;
        _settings.Validate();
        (_world, _model) = (world, model);
        _space = new(model);
        int bones = model.Bones.Count;
        _pose = new(bones);
        _shown = [.. model.Bones];
        _from = [.. model.Bones];
        _aim = new Quaternion[parts.Length];
        Array.Fill(_aim, Quaternion.Identity);
        _partOf = new int[bones];
        _carries = new bool[bones];
        _aboveRoot = new bool[bones];
        _parts = new Part[parts.Length];
        _now = new JointPose[parts.Length];
        _before = new JointPose[parts.Length];

        Array.Fill(_partOf, -1);
        var ordered = parts.Select(p => (Bone: model.FindBone(p.Bone), Part: p)).OrderBy(p => p.Bone).ToArray();
        for (int i = 0; i < ordered.Length; i++)
        {
            if (_partOf[ordered[i].Bone] >= 0) throw new ArgumentException($"Bone '{ordered[i].Part.Bone}' has two parts.", nameof(parts));
            _partOf[ordered[i].Bone] = i;
        }
        var parents = new int[ordered.Length];
        for (int i = 0; i < ordered.Length; i++)
        {
            int up = model.Bones[ordered[i].Bone].Parent;
            for (; up >= 0 && _partOf[up] < 0; up = model.Bones[up].Parent)
                if (i == 0) _aboveRoot[up] = true;
                else _carries[up] = true;
            parents[i] = up < 0 ? -1 : _partOf[up];
            if (i > 0 && up < 0) throw new ArgumentException("Every part must descend from the topmost one.", nameof(parts));
        }

        // Every runtime builds the same bodies, even if it rounds the rig's bind pose differently.
        var rest = ordered.Select(p => Snap(new(_space.Rest.Position[p.Bone], _space.Rest.Rotation[p.Bone]), 16384)).ToArray();
        var bodies = new int[ordered.Length];
        for (int i = 0; i < ordered.Length; i++)
        {
            var at = rest[i];
            var toBone = RigidMath.Conjugate(at.Rotation);
            var shapes = ordered[i].Part.Shapes.Select(s =>
            {
                var place = RigidMath.Rotate(toBone, s.Position - at.Position);
                return s.Hull is null ? RigidShape.Sphere(s.Radius, place, s.Density)
                    : RigidShape.Convex(s.Hull, place, RigidMath.Multiply(toBone, s.Rotation), s.Density);
            }).ToArray();
            bodies[i] = world.Add(RigidMotion.Dynamic, shapes, at.Position, at.Rotation, friction);
        }
        for (int i = 0; i < ordered.Length; i++)
        {
            var (bone, part) = ordered[i];
            int parent = parents[i], joint = -1;
            var anchor = rest[i].Position;
            var offset = Vector3.Zero;
            float moment = 0;
            if (parent >= 0)
            {
                for (int k = i; k < ordered.Length; k++)
                    if (model.Descends(ordered[k].Bone, bone))
                    {
                        // A limb that folds back still counts at its full reach.
                        var state = world[bodies[k]];
                        moment += state.Mass * RigidMath.Length(state.CenterOfMass - anchor);
                    }
                offset = RigidMath.Rotate(RigidMath.Conjugate(rest[parent].Rotation), anchor - rest[parent].Position);
                var along = part.Along ?? world[bodies[i]].CenterOfMass - anchor;
                joint = part.Axis is { } axis ? world.AddHinge(bodies[parent], bodies[i], anchor, axis, part.Lower, part.Upper)
                    : world.AddBall(bodies[parent], bodies[i], anchor, along, part.Swing, -part.Twist, part.Twist, part.Cone);
                // Neighbors overlap at the joints by design: siblings, and a part with its grandparent.
                if (parents[parent] >= 0) world.Ignore(bodies[i], bodies[parents[parent]]);
                for (int k = 0; k < i; k++)
                    if (parents[k] == parent) world.Ignore(bodies[i], bodies[k]);
            }
            _parts[i] = new(bone, parent, bodies[i], joint, offset, 9.81f * moment);
        }
        foreach (int body in bodies) world.SetEnabled(body, false);
        _toRig = RigidMath.Conjugate(rest[0].Rotation);
        Bodies = Array.AsReadOnly(bodies);
    }

    public RagdollMode Mode { get; private set; }

    /// <summary>Seconds in the current mode.</summary>
    public float Time { get; private set; }

    /// <summary>The body ids in the world, from the topmost part down in bone order.</summary>
    public IReadOnlyList<int> Bodies { get; }

    public int Body(string bone)
    {
        int part = _partOf[_model.FindBone(bone)];
        return part >= 0 ? _parts[part].Body : throw new KeyNotFoundException($"Bone '{bone}' has no part.");
    }

    /// <summary>How the body lies now. It only means something while limp.</summary>
    public RagdollRest Rest
    {
        get
        {
            var body = _world[_parts[0].Body];
            var turn = RigidMath.Multiply(body.Orientation, _toRig);
            Vector3 front = RigidMath.Rotate(turn, Vector3.UnitZ), head = RigidMath.Rotate(turn, Vector3.UnitY);
            bool faceUp = front.Y > 0;
            // Lying on the back, the chest comes up toward the feet. Leaning back or sitting, the front says the same.
            var facing = RigidMath.Normalize((faceUp ? front - head : front + head) with { Y = 0 });
            if (facing == Vector3.Zero) facing = Vector3.UnitZ;
            return new(body.Position, facing, RigidMath.Atan2(facing.X, facing.Z), faceUp, _still);
        }
    }

    /// <summary>Return to the animation at once and forget the last pose, such as after a respawn or a teleport.</summary>
    public void Reset()
    {
        Leave();
        Mode = RagdollMode.Animated;
        Time = _still = 0;
        _tracked = 0;
        _model.Reset(_shown);
        _lay = default;
    }

    /// <summary>
    /// Go limp. The parts enter the world in the pose and at the speed of the last two <see cref="Track"/> calls,
    /// also in the middle of getting up. Does nothing while already limp.
    /// </summary>
    public void Fall()
    {
        if (Mode == RagdollMode.Limp) return;
        if (_tracked == 0) throw new InvalidOperationException("Track the shown pose before the fall.");
        // Animation rounds differently between runtimes. Start from a millimetre grid and portable arithmetic, so
        // that the same fall plays out everywhere unless a value happens to lie on the edge between two steps.
        Span<JointPose> start = stackalloc JointPose[_parts.Length], earlier = stackalloc JointPose[_parts.Length];
        Chain(_now, start);
        Chain(_tracked > 1 ? _before : _now, earlier);
        for (int i = 0; i < _parts.Length; i++)
        {
            int body = _parts[i].Body, up = _parts[i].Parent;
            var (at, was) = (start[i], earlier[i]);
            _world.SetPose(body, at.Position, at.Rotation);
            var center = RigidMath.Rotate(RigidMath.Conjugate(at.Rotation), _world[body].CenterOfMass - at.Position);
            var moved = at.Position + RigidMath.Rotate(at.Rotation, center) - was.Position - RigidMath.Rotate(was.Rotation, center);
            var q = RigidMath.Multiply(at.Rotation, RigidMath.Conjugate(was.Rotation));
            float rate = 1 / _seconds;
            if (up >= 0)
            {
                _aim[i] = RigidMath.Multiply(RigidMath.Conjugate(start[up].Rotation), at.Rotation);
                // A pose blended for show may reach into a stair or a wall, where a body could get stuck. Start on
                // this side of it, and the joint draws the part along the surface into place.
                var middle = _world[body].CenterOfMass;
                if (_world.CastStatic(_world[_parts[up].Body].CenterOfMass, middle, out var wall))
                    _world.SetPose(body, at.Position + wall.Point + wall.Normal * RigidWorld.SpeculativeDistance - middle, at.Rotation);
            }
            _world.SetVelocity(body, moved * rate, new Vector3(q.X, q.Y, q.Z) * (q.W < 0 ? -2 * rate : 2 * rate));
            _world.SetEnabled(body, true);
        }
        _shown.CopyTo(_from, 0);
        Mode = RagdollMode.Limp;
        Time = _still = 0;
        _bracing = true;
        Drive();

        void Chain(JointPose[] poses, Span<JointPose> chain)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                chain[i] = Snap(poses[i], 1024);
                if (_parts[i].Parent is var up and >= 0)
                    chain[i] = chain[i] with { Position = chain[up].Position + RigidMath.Rotate(chain[up].Rotation, _parts[i].Offset) };
            }
        }
    }

    /// <summary>
    /// Hit the part nearest to a world point. Pass on what the character's own collider took. A light part gives way
    /// at <see cref="RagdollSettings.PushSpeed"/> and hands the rest to the part above it. What is left at the top
    /// moves the whole body. The impulses always add up to the given one.
    /// </summary>
    public void Push(Vector3 impulse, Vector3 point)
    {
        if (Mode != RagdollMode.Limp) throw new InvalidOperationException("Only a limp body can be pushed. Call Fall first.");
        if (!Finite(impulse) || !Finite(point)) throw new ArgumentOutOfRangeException(nameof(impulse), "Expected finite vectors.");
        int part = 0;
        float best = float.PositiveInfinity, mass = 0;
        for (int i = 0; i < _parts.Length; i++)
        {
            var state = _world[_parts[i].Body];
            var apart = state.CenterOfMass - point;
            float distance = RigidMath.Dot(apart, apart);
            mass += state.Mass;
            if (distance < best) (best, part) = (distance, i);
        }
        for (; part >= 0 && impulse != Vector3.Zero; part = _parts[part].Parent)
        {
            int body = _parts[part].Body;
            var before = SpeedAt(body, point);
            _world.ApplyImpulse(body, impulse, point);
            float gained = RigidMath.Length(SpeedAt(body, point) - before);
            if (gained <= _settings.PushSpeed) return;
            // Impulses add up, so take back what was too much.
            impulse = RigidMath.Scale(impulse, 1 - _settings.PushSpeed / gained);
            _world.ApplyImpulse(body, -impulse, point);
            // The joint is where the part above feels it.
            point = _world[body].Position;
        }
        foreach (var p in _parts)
        {
            var state = _world[p.Body];
            _world.ApplyImpulse(p.Body, RigidMath.Scale(impulse, state.Mass / mass), state.CenterOfMass);
        }

        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        Vector3 SpeedAt(int body, Vector3 at)
        {
            var state = _world[body];
            return state.Velocity + RigidMath.Cross(state.AngularVelocity, at - state.CenterOfMass);
        }
    }

    /// <summary>
    /// Point the muscles at another pose while they still brace, such as the current frame of a flailing clip.
    /// Without it they hold the pose of the fall. Takes local transforms, one per bone.
    /// </summary>
    public void Aim(ReadOnlySpan<Bone> local)
    {
        Check(local);
        if (Mode != RagdollMode.Limp || !_bracing) return;
        _space.Evaluate(local, _pose);
        for (int i = 0; i < _parts.Length; i++)
            if (_parts[i].Parent is var up and >= 0)
                _aim[i] = Snap(new(default, Quaternion.Conjugate(_pose.Rotation[_parts[up].Bone]) * _pose.Rotation[_parts[i].Bone]), 1024).Rotation;
        Drive();
    }

    /// <summary>
    /// Leave the world and blend into the animation over <see cref="RagdollSettings.RiseTime"/>. Move the
    /// character's collider to a free place first, such as from <see cref="Physics3D.FindStanding"/>. The blend is
    /// only for show, so the collider stands there from this tick on. A <see cref="Fall"/> may interrupt it at any time.
    /// </summary>
    public void Rise()
    {
        if (Mode != RagdollMode.Limp) throw new InvalidOperationException("Only a limp body can rise.");
        _shown.CopyTo(_from, 0);
        var body = _world[_parts[0].Body];
        _lay = new(body.Position, body.Orientation);
        Leave();
        Mode = RagdollMode.Rising;
        Time = _still = 0;
    }

    /// <summary>
    /// Layer the ragdoll over an animated pose, given as one local transform per bone. While animated it changes
    /// nothing. Call it after the world's step. It only reads the world, so drawing may repeat it.
    /// </summary>
    public void Apply(Span<Bone> local, in Matrix4x4 placement)
    {
        Check(local);
        if (Mode == RagdollMode.Animated) return;
        var placed = Rigid(placement);
        int root = _parts[0].Bone;
        if (Mode == RagdollMode.Rising)
        {
            float t = Smooth(Time / _settings.RiseTime);
            _space.Evaluate(local, _pose);
            for (int i = 0; i < local.Length; i++)
                if (i != root && !_aboveRoot[i]) local[i] = Mix(_from[i], local[i], t, _model.Bones[i].Rotation);
            var stands = Child(placed, _pose.Position[root], _pose.Rotation[root]);
            Place(local, root, placed, new(Vector3.Lerp(_lay.Position, stands.Position, t), Quaternion.Slerp(_lay.Rotation, stands.Rotation, t)));
            return;
        }

        float settled = Smooth(Time / SettleTime);
        for (int i = 0; i < local.Length; i++)
        {
            int part = _partOf[i];
            var rest = _model.Bones[i];
            // Bones that carry a part are fixed to the part above, as in the bind pose.
            if (_carries[i]) local[i] = Mix(_from[i], rest, settled, rest.Rotation);
            else if (part > 0) local[i] = local[i] with { Translation = Vector3.Lerp(_from[i].Translation, rest.Translation, settled) };
            if (part < 0)
            {
                Extend(local, i);
                continue;
            }
            var body = _world[_parts[part].Body];
            if (part == 0)
            {
                Extend(local, i);
                Place(local, i, placed, new(body.Position, body.Orientation));
            }
            else
            {
                // Take only the turn from the body, so a strained joint never shows as a stretched limb.
                var parent = _pose.Rotation[rest.Parent];
                local[i] = local[i] with
                {
                    Rotation = Quaternion.Normalize(Quaternion.Conjugate(parent) * Quaternion.Conjugate(placed.Rotation) * body.Orientation)
                };
            }
            Extend(local, i);
        }
    }

    /// <summary>
    /// Finish the tick with the pose that is shown, after <see cref="Apply"/> and any IK. This advances
    /// <see cref="Time"/> and relaxes the muscles. The next fall starts from this pose and its speed.
    /// </summary>
    public void Track(ReadOnlySpan<Bone> shown, in Matrix4x4 placement, float seconds = Physics3D.TickSeconds)
    {
        Check(shown);
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        var placed = Rigid(placement);
        shown.CopyTo(_shown);
        _seconds = seconds;
        Time += seconds;
        if (Mode == RagdollMode.Rising && Time >= _settings.RiseTime)
        {
            Mode = RagdollMode.Animated;
            Time = 0;
        }
        _now.CopyTo(_before, 0);
        _space.Evaluate(shown, _pose);
        for (int i = 0; i < _parts.Length; i++)
        {
            ref readonly var part = ref _parts[i];
            var rotation = Quaternion.Normalize(placed.Rotation * _pose.Rotation[part.Bone]);
            // Bodies keep the bind pose's proportions, so the joints start without a gap.
            _now[i] = new(i == 0 ? Child(placed, _pose.Position[part.Bone], Quaternion.Identity).Position
                : _now[part.Parent].Position + Vector3.Transform(part.Offset, _now[part.Parent].Rotation), rotation);
        }
        _tracked = Math.Min(2, _tracked + 1);
        if (Mode != RagdollMode.Limp) return;
        // Compare poses, because a limb pinched against its limit can have a speed without going anywhere.
        float reach = _settings.StillSpeed * seconds;
        bool still = true;
        for (int i = 0; i < _parts.Length; i++)
            still &= Vector3.DistanceSquared(_now[i].Position, _before[i].Position) <= reach * reach;
        _still = still ? _still + seconds : 0;
        if (_bracing) Drive();
    }

    /// <summary>
    /// Save the mode, times and poses. The bodies are in <see cref="RigidWorld.Save"/>. Restore both together, into
    /// a ragdoll that was built the same way.
    /// </summary>
    public byte[] Capture()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            w.Write(Magic);
            w.Write(_shown.Length);
            w.Write(_parts.Length);
            w.Write((int)Mode);
            foreach (float v in new[] { Time, _still, _seconds }) w.Write(v);
            w.Write(_bracing);
            w.Write(_tracked);
            foreach (var pose in new[] { _lay }.Concat(_now).Concat(_before))
            {
                Write(pose.Position);
                Write(pose.Rotation);
            }
            foreach (var q in _aim) Write(q);
            foreach (var b in _shown.Concat(_from))
            {
                Write(b.Translation);
                Write(b.Rotation);
                Write(b.Scale);
            }
            void Write<T>(T value) where T : unmanaged => w.Write(MemoryMarshal.AsBytes([value]));
        }
        return stream.ToArray();
    }

    public void Restore(ReadOnlySpan<byte> data)
    {
        int size = 8 * 4 + 1 + (1 + 2 * _parts.Length) * 28 + _parts.Length * 16 + 2 * _shown.Length * 40;
        if (data.Length != size) throw new InvalidDataException("The snapshot belongs to another ragdoll.");
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        if (r.ReadUInt32() != Magic || r.ReadInt32() != _shown.Length || r.ReadInt32() != _parts.Length)
            throw new InvalidDataException("Not a snapshot of this ragdoll.");
        int mode = r.ReadInt32();
        float time = r.ReadSingle(), still = r.ReadSingle(), seconds = r.ReadSingle();
        bool bracing = r.ReadBoolean();
        int tracked = r.ReadInt32();
        if (mode is < 0 or > 2 || !(time >= 0 && float.IsFinite(time)) || !(still >= 0 && float.IsFinite(still)) ||
            !(seconds > 0 && float.IsFinite(seconds)) || tracked is < 0 or > 2)
            throw new InvalidDataException("Invalid ragdoll state.");
        // Only the header can be wrong for a snapshot of the right size, so check the values before keeping any.
        for (int at = 8 * 4 + 1; at < size; at += 4)
            if (!float.IsFinite(MemoryMarshal.Read<float>(data[at..]))) throw new InvalidDataException("Nonfinite ragdoll pose.");
        (Mode, Time, _still, _seconds, _bracing, _tracked) = ((RagdollMode)mode, time, still, seconds, bracing, tracked);
        _lay = Pose();
        foreach (var poses in new[] { _now, _before })
            for (int i = 0; i < poses.Length; i++) poses[i] = Pose();
        for (int i = 0; i < _aim.Length; i++) _aim[i] = Read<Quaternion>();
        foreach (var bones in new[] { _shown, _from })
            for (int i = 0; i < bones.Length; i++)
                bones[i] = _model.Bones[i] with { Translation = Read<Vector3>(), Rotation = Read<Quaternion>(), Scale = Read<Vector3>() };

        JointPose Pose() => new(Read<Vector3>(), Read<Quaternion>());
        T Read<T>() where T : unmanaged
        {
            T value = default;
            r.ReadExactly(MemoryMarshal.AsBytes(new Span<T>(ref value)));
            return value;
        }
    }

    private void Leave()
    {
        foreach (var part in _parts)
        {
            _world.SetEnabled(part.Body, false);
            if (part.Joint >= 0) _world.DriveJoint(part.Joint, Quaternion.Identity, 0, 0, 0);
        }
        _bracing = false;
    }

    private void Drive()
    {
        float limp = Smooth(Time / _settings.BraceTime);
        // At the end the drive only resists motion and stays the same, so the body can sleep.
        _bracing = limp < 1;
        for (int i = 1; i < _parts.Length; i++)
        {
            ref readonly var part = ref _parts[i];
            _world.DriveJoint(part.Joint, _aim[i], _settings.BraceHertz * (1 - limp), 1,
                part.Torque * (_settings.Brace + (_settings.Limp - _settings.Brace) * limp));
        }
    }

    private void Check(ReadOnlySpan<Bone> local)
    {
        if (local.Length != _shown.Length) throw new ArgumentException("Expected one transform per bone.", nameof(local));
    }

    private static JointPose Rigid(in Matrix4x4 m)
    {
        Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33);
        if (!SkinnedModel.Finite(m) || (Vector3.Cross(x, y) - z).LengthSquared() > 1e-6f || MathF.Abs(x.LengthSquared() - 1) > 1e-3f ||
            MathF.Abs(y.LengthSquared() - 1) > 1e-3f || MathF.Abs(Vector3.Dot(x, y)) > 1e-3f)
            throw new ArgumentException("Expected a placement that only turns and moves. Scale the rig's root bone instead.", nameof(m));
        return new(m.Translation, Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m)));
    }

    // Rig-space rotation and position of one bone from its parent's.
    private void Extend(ReadOnlySpan<Bone> local, int i)
    {
        ref readonly var b = ref local[i];
        var parent = b.Parent < 0 ? Quaternion.Identity : _pose.Rotation[b.Parent];
        _pose.Rotation[i] = Quaternion.Normalize(parent * b.Rotation);
        _pose.Position[i] = b.Parent < 0 ? b.Translation
            : _pose.Position[b.Parent] + Vector3.Transform(b.Translation * _space.Scale[b.Parent], parent);
    }

    // Put a bone at a world pose. Its parent's rig-space pose must be up to date.
    private void Place(Span<Bone> local, int i, JointPose placed, JointPose world)
    {
        var unplaced = Quaternion.Conjugate(placed.Rotation);
        var rotation = unplaced * world.Rotation;
        var position = Vector3.Transform(world.Position - placed.Position, unplaced);
        if (local[i].Parent is var up and >= 0)
        {
            var turn = Quaternion.Conjugate(_pose.Rotation[up]);
            (rotation, position) = (turn * rotation, Vector3.Transform(position - _pose.Position[up], turn) / _space.Scale[up]);
        }
        local[i] = local[i] with { Rotation = Quaternion.Normalize(rotation), Translation = position };
    }

    private static JointPose Snap(JointPose pose, float steps)
    {
        var (p, q) = (pose.Position, pose.Rotation);
        float Round(float v) => MathF.Round(v * steps) / steps;
        return new(new(Round(p.X), Round(p.Y), Round(p.Z)),
            RigidMath.Normalize(new Quaternion(Round(q.X), Round(q.Y), Round(q.Z), Round(q.W))));
    }

    private static JointPose Child(JointPose parent, Vector3 position, Quaternion rotation) =>
        new(parent.Position + Vector3.Transform(position, parent.Rotation), Quaternion.Normalize(parent.Rotation * rotation));

    // Turn by way of the bind pose rather than the shortest way. Both ends lie within a half turn of it, so the
    // path never flips while the animation moves, and a joint does not bend through its limits.
    private static Bone Mix(in Bone a, in Bone b, float t, Quaternion bind)
    {
        if (t == 0) return a;
        if (t == 1) return b;
        var from = a.Rotation * MathF.CopySign(1, Quaternion.Dot(a.Rotation, bind));
        var to = b.Rotation * MathF.CopySign(1, Quaternion.Dot(b.Rotation, bind));
        float dot = Math.Clamp(Quaternion.Dot(from, to), -1, 1), angle = MathF.Acos(dot), sin = MathF.Sin(angle);
        var rotation = sin < 1e-3f ? Quaternion.Lerp(from, to, t)
            : from * (MathF.Sin((1 - t) * angle) / sin) + to * (MathF.Sin(t * angle) / sin);
        return b with
        {
            Translation = Vector3.Lerp(a.Translation, b.Translation, t),
            Rotation = Quaternion.Normalize(rotation),
            Scale = Vector3.Lerp(a.Scale, b.Scale, t)
        };
    }

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
