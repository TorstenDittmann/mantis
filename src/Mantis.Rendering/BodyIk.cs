using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// An arm or leg: three bones that descend from each other, such as thigh, shin and foot. Bones between them
/// keep their animated pose. <paramref name="Pole"/> is the direction the knee or elbow points in the bind pose,
/// in rig space. The animated bend turns with the limb and takes precedence until the limb points well away from its
/// animated direction. For an arm, point the pole out, down and back. A pole straight along a
/// direction the limb reaches in leaves the bend ambiguous there.
/// </summary>
public sealed record IkLimb(string Name, string Upper, string Lower, string End, Vector3 Pole)
{
    /// <summary>The point that touches the target, such as the sole or palm, in the end bone's frame.</summary>
    public Vector3 Contact { get; init; }
    /// <summary>The end bone's axis that points out of the touched surface.</summary>
    public Vector3 Normal { get; init; } = Vector3.UnitY;
    /// <summary>The end bone's axis from heel to toe. Foot placement uses it.</summary>
    public Vector3 Forward { get; init; } = Vector3.UnitZ;
}

/// <summary>A world-space target for one limb's contact point.</summary>
public readonly record struct IkGoal(int Limb, Vector3 Position)
{
    /// <summary>The surface normal. The end bone tilts the shortest way to match it and keeps its animated heading.</summary>
    public Vector3? Normal { get; init; }
    /// <summary>The end bone's whole world rotation. Takes precedence over <see cref="Normal"/>.</summary>
    public Quaternion? Rotation { get; init; }
    /// <summary>A world direction for the knee or elbow, in place of the animated and bind directions.</summary>
    public Vector3? Pole { get; init; }
    /// <summary>How much <see cref="Pole"/> replaces the natural bend, on top of <see cref="Weight"/>.</summary>
    public float PoleWeight { get; init; } = 1;
    /// <summary>From the animated pose (0) to the target (1).</summary>
    public float Weight { get; init; } = 1;

    /// <summary>
    /// Layer this goal over another for the same limb, such as a ladder rung over planted ground. At full weight
    /// this goal wins, at zero the other shows through, and the blend between them is continuous.
    /// </summary>
    public IkGoal Over(in IkGoal below)
    {
        if (below.Limb != Limb) throw new ArgumentException("Expected goals for the same limb.", nameof(below));
        float total = 1 - (1 - Weight) * (1 - below.Weight);
        if (Weight == 0 || total == 0) return below;
        float t = MathF.Min(1, Weight / total);
        // Opposite directions cancel halfway. Keep this goal's there.
        static Vector3 Mix(Vector3 from, Vector3 to, float t) => Vector3.Lerp(from, to, t) is var v && v.LengthSquared() > 1e-8f ? v : to;
        return this with
        {
            Position = Vector3.Lerp(below.Position, Position, t),
            Rotation = Rotation is { } a && below.Rotation is { } b ? Quaternion.Slerp(b, a, t) : Rotation ?? (Normal == null ? below.Rotation : null),
            Normal = Normal is { } n && below.Normal is { } m ? Mix(m, n, t) : Normal ?? below.Normal,
            Pole = Pole is { } p && below.Pole is { } q ? Mix(q, p, t) : Pole ?? below.Pole,
            PoleWeight = MathF.Min(1, (Pole == null ? 0 : PoleWeight * t) + (below.Pole == null ? 0 : below.PoleWeight * (1 - t))),
            Weight = total
        };
    }
}

/// <summary>What one goal achieved, measured on the solved skeleton in world space.</summary>
/// <param name="Error">Distance from the contact point to the target, whatever the goal's weight.</param>
/// <param name="AngleError">Radians between the end bone and the requested normal or rotation. Zero if neither was given.</param>
/// <param name="Reachable">False if the limb had to stop short because the body could not bring the target within reach.</param>
public readonly record struct IkContact(int Limb, Vector3 Target, Vector3 Position, float Error, float AngleError,
    bool Reachable, float Weight);

/// <summary>
/// Full-body inverse kinematics on top of an animated pose. The hips move so the feet reach, the spine bends so
/// the hands reach, the hips help with what remains, then each limb is solved analytically. The result is a
/// continuous function of the pose and the goals, and a target beyond reach eases the limb toward straight
/// instead of snapping it. Keep one solver per character: it holds scratch buffers but no state between calls.
/// Scales on the solved bones and their ancestors must be uniform. See docs/animation.md#full-body-ik.
/// </summary>
public sealed class BodyIk
{
    // A limb reaches its target exactly up to this share of its length. Beyond it, extension eases toward full.
    private const float Exact = .97f;

    private readonly struct Chain(int upper, int lower, int end, IkLimb limb, bool[] spine)
    {
        public readonly int Upper = upper, Lower = lower, End = end;
        public readonly IkLimb Limb = limb;
        public readonly bool[] Spine = spine;
        public readonly bool OnSpine = spine.Contains(true);
    }

    private struct Target
    {
        public Vector3 Contact, End;
        // What the hips and spine aim for: between the animated end and the target by weight, so a fading
        // goal lets go of the body evenly instead of in its last few percent.
        public Vector3 Animated, Pull;
        public Quaternion Rotation;
        public float Weight, Reach;
    }

    private readonly SkinnedModel _model;
    private readonly int _pelvis;
    private readonly int[] _spine;
    private readonly Chain[] _limbs;
    private readonly Bone[] _local;
    private readonly Vector3[] _position;
    private readonly Quaternion[] _rotation;
    private readonly float[] _scale;
    private readonly Vector3[] _bent;
    private readonly Target[] _targets;
    private readonly IkContact[] _contacts;
    private readonly bool[] _used;
    private int _count;

    /// <param name="model">The rig the solver poses.</param>
    /// <param name="pelvis">The bone that carries the whole body. Every limb descends from it.</param>
    /// <param name="spine">Bones that may bend to help the hands, in any order. Leave empty to keep the torso still.</param>
    /// <param name="limbs">The limbs. Goals refer to them by index.</param>
    public BodyIk(SkinnedModel model, string pelvis, string[] spine, IkLimb[] limbs)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(spine);
        ArgumentNullException.ThrowIfNull(limbs);
        if (limbs.Length == 0) throw new ArgumentException("Expected at least one limb.", nameof(limbs));
        _model = model;
        _pelvis = model.FindBone(pelvis);
        _spine = [.. spine.Select(model.FindBone).Order()];
        if (_spine.Distinct().Count() != _spine.Length || _spine.Any(b => !Descends(b, _pelvis)))
            throw new ArgumentException("Expected distinct spine bones below the pelvis.", nameof(spine));
        _limbs = new Chain[limbs.Length];
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < limbs.Length; i++)
        {
            var l = limbs[i];
            if (l == null || string.IsNullOrWhiteSpace(l.Name) || !names.Add(l.Name))
                throw new ArgumentException("Expected uniquely named limbs.", nameof(limbs));
            int upper = model.FindBone(l.Upper), lower = model.FindBone(l.Lower), end = model.FindBone(l.End);
            if (!Descends(upper, _pelvis) || !Descends(lower, upper) || !Descends(end, lower))
                throw new ArgumentException($"Limb '{l.Name}' needs three bones that descend from each other and from the pelvis.", nameof(limbs));
            if (!SkinnedModel.Finite(l.Contact) || !Direction(l.Pole) || !Direction(l.Normal) || !Direction(l.Forward))
                throw new ArgumentException($"Limb '{l.Name}' needs a finite contact point and nonzero directions.", nameof(limbs));
            _limbs[i] = new(upper, lower, end, l with { Normal = Vector3.Normalize(l.Normal), Forward = Vector3.Normalize(l.Forward),
                Pole = Vector3.Normalize(l.Pole) }, [.. _spine.Select(s => Descends(upper, s))]);
        }
        for (int i = 0; i < _limbs.Length; i++)
            for (int j = 0; j < i; j++)
                if (Shares(_limbs[i], _limbs[j]) || Shares(_limbs[j], _limbs[i]))
                    throw new ArgumentException($"Limbs '{_limbs[j].Limb.Name}' and '{_limbs[i].Limb.Name}' overlap.", nameof(limbs));

        int bones = model.Bones.Count;
        _local = new Bone[bones];
        _position = new Vector3[bones];
        _rotation = new Quaternion[bones];
        _scale = new float[bones];
        _bent = new Vector3[_spine.Length];
        _targets = new Target[limbs.Length];
        _contacts = new IkContact[limbs.Length];
        _used = new bool[limbs.Length];
        for (int i = 0; i < bones; i++) _local[i] = model.Bones[i];
        Forward();
        for (int i = 0; i < _limbs.Length; i++)
        {
            ref readonly var c = ref _limbs[i];
            for (int b = c.End; b >= 0; b = model.Bones[b].Parent)
            {
                var s = model.Bones[b].Scale;
                if (!(s.X > 0) || MathF.Abs(s.Y - s.X) > 1e-3f * s.X || MathF.Abs(s.Z - s.X) > 1e-3f * s.X)
                    throw new ArgumentException($"Bone '{model.Bones[b].Name}' needs a positive uniform scale.", nameof(model));
            }
            if (!(Vector3.Distance(_position[c.Upper], _position[c.Lower]) > 1e-6f) ||
                !(Vector3.Distance(_position[c.Lower], _position[c.End]) > 1e-6f))
                throw new ArgumentException($"Limb '{c.Limb.Name}' has a segment without length.", nameof(limbs));
            // The pole follows the bone the limb hangs from.
            int parent = model.Bones[c.Upper].Parent;
            _limbs[i] = new(c.Upper, c.Lower, c.End, c.Limb with
                { Pole = Vector3.Transform(c.Limb.Pole, Quaternion.Inverse(_rotation[parent])) }, c.Spine);
        }

        bool Descends(int bone, int ancestor)
        {
            for (int p = model.Bones[bone].Parent; p >= 0; p = model.Bones[p].Parent)
                if (p == ancestor) return true;
            return false;
        }
        bool Shares(in Chain a, in Chain b) => a.Upper == b.Upper || Descends(a.Upper, b.Upper);
        static bool Direction(Vector3 v) => v.LengthSquared() is > 1e-12f and < float.PositiveInfinity;
    }

    public SkinnedModel Model => _model;
    public IReadOnlyList<IkLimb> Limbs => [.. _limbs.Select(c => c.Limb)];

    /// <summary>How far the hips may move, as a share of the longest limb.</summary>
    public float MaxHipShift { get; init => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = .5f;
    /// <summary>How far each spine bone may turn, in radians.</summary>
    public float MaxSpineTurn { get; init => field = value is >= 0 and <= MathF.PI ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = .45f;

    /// <summary>What the last solve achieved, one entry per goal in the order given.</summary>
    public ReadOnlySpan<IkContact> Contacts => _contacts.AsSpan(0, _count);
    /// <summary>How far the last solve moved the hips, in rig space.</summary>
    public Vector3 HipShift { get; private set; }

    public int Limb(string name)
    {
        for (int i = 0; i < _limbs.Length; i++)
            if (_limbs[i].Limb.Name == name) return i;
        throw new KeyNotFoundException($"Unknown limb '{name}'.");
    }

    internal IkLimb Definition(int limb) => _limbs[limb].Limb;

    /// <summary>Where a limb's contact point is in a pose, and the end bone's rotation, both in world space.</summary>
    public JointPose ContactPose(ReadOnlySpan<Bone> local, int limb, in Matrix4x4 placement)
    {
        if ((uint)limb >= _limbs.Length) throw new ArgumentOutOfRangeException(nameof(limb));
        Load(local);
        var (rotation, _) = Similarity(placement);
        return new(Vector3.Transform(ContactOf(limb), placement), Quaternion.Normalize(rotation * _rotation[_limbs[limb].End]));
    }

    /// <summary>Solve an animator's current pose and write it to a pose of the same rig.</summary>
    public void Solve(Animator animator, SkinPose pose, in Matrix4x4 placement, ReadOnlySpan<IkGoal> goals)
    {
        ArgumentNullException.ThrowIfNull(animator);
        ArgumentNullException.ThrowIfNull(pose);
        if (animator.Graph.Model != _model || pose.Model != _model) throw new ArgumentException("The animator and pose must use the solver's rig.");
        animator.Evaluate(_local);
        Run(placement, goals);
        pose.SetLocal(_local);
    }

    /// <summary>Solve local transforms, one per bone, and write them to a pose. The input is unchanged.</summary>
    public void Solve(ReadOnlySpan<Bone> local, SkinPose pose, in Matrix4x4 placement, ReadOnlySpan<IkGoal> goals)
    {
        ArgumentNullException.ThrowIfNull(pose);
        if (pose.Model != _model) throw new ArgumentException("The pose belongs to another rig.", nameof(pose));
        Load(local);
        Run(placement, goals);
        pose.SetLocal(_local);
    }

    /// <summary>Solve local transforms in place, one per bone, without deforming anything.</summary>
    public void Solve(Span<Bone> local, in Matrix4x4 placement, ReadOnlySpan<IkGoal> goals)
    {
        Load(local);
        Run(placement, goals);
        _local.CopyTo(local);
    }

    private void Load(ReadOnlySpan<Bone> local)
    {
        if (local.Length != _local.Length) throw new ArgumentException("Expected one transform per bone.", nameof(local));
        local.CopyTo(_local);
        Forward();
    }

    private void Run(in Matrix4x4 placement, ReadOnlySpan<IkGoal> goals)
    {
        var (placed, scale) = Similarity(placement);
        if (!Matrix4x4.Invert(placement, out var inverse)) throw new ArgumentException("Expected an invertible placement.", nameof(placement));
        var unplaced = Quaternion.Inverse(placed);
        Array.Clear(_used);
        foreach (ref readonly var g in goals)
        {
            if ((uint)g.Limb >= _limbs.Length || _used[g.Limb]) throw new ArgumentException("Expected at most one goal for each known limb.", nameof(goals));
            _used[g.Limb] = true;
            if (!SkinnedModel.Finite(g.Position) || !(g.Weight is >= 0 and <= 1) || !(g.PoleWeight is >= 0 and <= 1) ||
                g.Normal is { } n && !(n.LengthSquared() is > 1e-12f and < float.PositiveInfinity) ||
                g.Rotation is { } r && !(r.LengthSquared() is > 1e-12f and < float.PositiveInfinity) ||
                g.Pole is { } p && !(p.LengthSquared() is > 1e-12f and < float.PositiveInfinity))
                throw new ArgumentException("Expected finite goals with nonzero directions and weights from 0 to 1.", nameof(goals));
        }
        Forward();
        _count = goals.Length;
        HipShift = default;

        // Limb lengths do not change below, so they are measured on the animated pose.
        float longest = 0;
        for (int i = 0; i < goals.Length; i++)
        {
            ref readonly var c = ref _limbs[goals[i].Limb];
            ref var t = ref _targets[i];
            t.Weight = goals[i].Weight;
            t.Reach = Vector3.Distance(_position[c.Upper], _position[c.Lower]) + Vector3.Distance(_position[c.Lower], _position[c.End]);
            t.Contact = Vector3.Transform(goals[i].Position, inverse);
            t.Animated = _position[c.End];
            longest = MathF.Max(longest, t.Reach);
            Aim(goals[i], ref t);
        }

        void Aim(in IkGoal goal, ref Target t)
        {
            ref readonly var c = ref _limbs[goal.Limb];
            var current = _rotation[c.End];
            t.Rotation = goal.Rotation is { } r ? Quaternion.Normalize(unplaced * Quaternion.Normalize(r))
                : goal.Normal is { } n ? Quaternion.Normalize(Arc(Vector3.Transform(c.Limb.Normal, current),
                    Vector3.Normalize(Vector3.Transform(n, unplaced))) * current)
                : current;
            t.End = t.Contact - Vector3.Transform(c.Limb.Contact * _scale[c.End], t.Rotation);
            t.Pull = Vector3.Lerp(t.Animated, t.End, t.Weight);
        }

        // Feet decide where the hips can be. Then the spine leans toward the hands, and the hips help with
        // whatever is left while still keeping the feet in reach.
        float limit = MaxHipShift * longest;
        MoveHips(goals, limit, feetOnly: true);
        if (_spine.Length > 0 && BendSpine(goals))
            for (int i = 0; i < goals.Length; i++)
                if (goals[i].Rotation == null) Aim(goals[i], ref _targets[i]);
        MoveHips(goals, limit, feetOnly: false);

        for (int i = 0; i < goals.Length; i++) SolveLimb(goals[i], _targets[i], unplaced);

        for (int i = 0; i < goals.Length; i++)
        {
            ref readonly var g = ref goals[i];
            ref readonly var c = ref _limbs[g.Limb];
            ref readonly var t = ref _targets[i];
            var at = Vector3.Transform(ContactOf(g.Limb), placement);
            float angle = g.Rotation != null ? Angle(_rotation[c.End], t.Rotation)
                : g.Normal is { } n ? Between(Vector3.Transform(c.Limb.Normal, _rotation[c.End]), Vector3.Transform(Vector3.Normalize(n), unplaced))
                : 0;
            float distance = Vector3.Distance(_position[c.Upper], t.End);
            float shortest = MathF.Abs(Vector3.Distance(_position[c.Upper], _position[c.Lower]) - Vector3.Distance(_position[c.Lower], _position[c.End]));
            // Allow the last iterations of the hips to land within rounding of the exact range.
            bool reachable = distance <= t.Reach * (Exact + 1e-3f) && distance >= shortest;
            _contacts[i] = new(g.Limb, g.Position, at, Vector3.Distance(at, g.Position), angle, reachable, g.Weight);
        }
    }

    // Project the hips onto the region where every limb reaches, one limb at a time.
    private void MoveHips(ReadOnlySpan<IkGoal> goals, float limit, bool feetOnly)
    {
        var shift = HipShift;
        for (int pass = 0; pass < 24; pass++)
        {
            // Hands first, so the feet have the last word.
            for (int group = feetOnly ? 1 : 0; group < 2; group++)
                for (int i = 0; i < goals.Length; i++)
                {
                    ref readonly var c = ref _limbs[goals[i].Limb];
                    if (c.OnSpine != (group == 0)) continue;
                    ref readonly var t = ref _targets[i];
                    var d = t.Pull - (_position[c.Upper] - HipShift + shift);
                    float length = d.Length(), excess = length - t.Reach * Exact;
                    if (excess > 0) shift += d * (excess / length * t.Weight);
                }
            float moved = shift.Length();
            if (moved > limit) shift *= limit / moved;
        }
        var move = shift - HipShift;
        if (move == Vector3.Zero) return;
        HipShift = shift;
        int parent = _local[_pelvis].Parent;
        var local = parent < 0 ? move : Vector3.Transform(move, Quaternion.Inverse(_rotation[parent])) / _scale[parent];
        _local[_pelvis] = _local[_pelvis] with { Translation = _local[_pelvis].Translation + local };
        Forward();
    }

    private bool BendSpine(ReadOnlySpan<IkGoal> goals)
    {
        Array.Clear(_bent);
        bool any = false;
        for (int pass = 0; pass < 8; pass++)
        {
            bool turned = false;
            for (int s = _spine.Length - 1; s >= 0; s--)
            {
                int bone = _spine[s];
                var turn = Vector3.Zero;
                int hands = 0;
                for (int i = 0; i < goals.Length; i++)
                {
                    ref readonly var c = ref _limbs[goals[i].Limb];
                    if (!c.Spine[s]) continue;
                    hands++;
                    ref readonly var t = ref _targets[i];
                    var d = t.Pull - _position[c.Upper];
                    float length = d.Length(), excess = length - t.Reach * Exact;
                    if (excess <= 0) continue;
                    // The small rotation that carries the shoulder along the missing distance.
                    var arm = _position[c.Upper] - _position[bone];
                    float lever = arm.LengthSquared();
                    if (lever > 1e-8f * t.Reach * t.Reach) turn += Vector3.Cross(arm, d * (excess / length * t.Weight)) / lever;
                }
                if (turn == Vector3.Zero) continue;
                var total = _bent[s] + turn / hands;
                float angle = total.Length();
                if (angle > MaxSpineTurn) total *= MaxSpineTurn / angle;
                // Turns stay small, so treating their sum as one rotation vector keeps the limit simple.
                var step = total - _bent[s];
                _bent[s] = total;
                float size = step.Length();
                if (size < 1e-7f) continue;
                Turn(bone, Quaternion.CreateFromAxisAngle(step / size, size));
                Forward();
                turned = any = true;
            }
            if (!turned) break;
        }
        return any;
    }

    private void SolveLimb(in IkGoal goal, in Target t, Quaternion unplaced)
    {
        if (t.Weight == 0) return;
        ref readonly var c = ref _limbs[goal.Limb];
        Vector3 root = _position[c.Upper], joint = _position[c.Lower], end = _position[c.End];
        var endRotation = _rotation[c.End];
        float upper = Vector3.Distance(root, joint), lower = Vector3.Distance(joint, end);

        // Ease the last few percent of extension, so a target that leaves reach slows the limb down
        // instead of locking the knee between two ticks.
        var offset = t.End - root;
        float distance = offset.Length(), exact = t.Reach * Exact, slack = t.Reach - exact;
        if (distance > exact) offset *= (exact + slack * (1 - MathF.Exp((exact - distance) / slack))) / distance;
        var wanted = Vector3.Lerp(end, root + offset, t.Weight);

        // Carry the animated bend along with the limb. The farther the limb turns from its animated direction
        // the less that bend says, so the limb's own pole takes over.
        var from = Unit(end - root, -Vector3.UnitY);
        var to = Unit(wanted - root, from);
        int parent = _local[c.Upper].Parent;
        var pole = Vector3.Transform(c.Limb.Pole, _rotation[parent]);
        var bend = (joint - root) / upper;
        bend -= from * Vector3.Dot(bend, from);
        var before = bend + Reject(pole, from) * .05f;
        float apart = Math.Clamp((1 - Vector3.Dot(from, to)) * .5f, 0, 1), near = 1 - apart * apart;
        var after = Vector3.Transform(Unit(before, Vector3.Zero), Arc(from, to)) * near + Reject(pole, to) * (1 - near);
        if (goal.Pole is { } forced)
            after = Vector3.Lerp(Unit(after, pole), Vector3.Normalize(Vector3.Transform(forced, unplaced)), t.Weight * goal.PoleWeight);

        var solved = TwoBonePose.Solve(root, wanted, after, upper, lower);
        var hingeBefore = Hinge(from, before);
        var hingeAfter = Hinge(to, after);
        Turn(c.Upper, Between(joint - root, hingeBefore, solved.Joint - root, hingeAfter));
        Forward();
        Turn(c.Lower, Between(_position[c.End] - _position[c.Lower], hingeAfter, solved.End - _position[c.Lower], hingeAfter));
        Forward();
        var turned = goal.Rotation == null && goal.Normal == null ? endRotation : Quaternion.Slerp(endRotation, t.Rotation, t.Weight);
        Turn(c.End, Quaternion.Normalize(turned) * Quaternion.Inverse(_rotation[c.End]));
        Forward();
    }

    private Vector3 ContactOf(int limb)
    {
        ref readonly var c = ref _limbs[limb];
        return _position[c.End] + Vector3.Transform(c.Limb.Contact * _scale[c.End], _rotation[c.End]);
    }

    // Apply a rig-space rotation to a bone about its own joint.
    private void Turn(int bone, Quaternion delta)
    {
        int parent = _local[bone].Parent;
        var world = delta * _rotation[bone];
        _local[bone] = _local[bone] with { Rotation = Quaternion.Normalize(parent < 0 ? world : Quaternion.Inverse(_rotation[parent]) * world) };
    }

    private void Forward()
    {
        for (int i = 0; i < _local.Length; i++)
        {
            ref readonly var b = ref _local[i];
            if (b.Parent < 0) (_position[i], _rotation[i], _scale[i]) = (b.Translation, b.Rotation, b.Scale.X);
            else
            {
                _position[i] = _position[b.Parent] + Vector3.Transform(b.Translation * _scale[b.Parent], _rotation[b.Parent]);
                _rotation[i] = Quaternion.Normalize(_rotation[b.Parent] * b.Rotation);
                _scale[i] = _scale[b.Parent] * b.Scale.X;
            }
        }
    }

    internal static (Quaternion Rotation, float Scale) Similarity(in Matrix4x4 m)
    {
        Vector3 x = m.GetRow(0).AsVector3(), y = m.GetRow(1).AsVector3(), z = m.GetRow(2).AsVector3();
        float s = x.Length(), tolerance = 1e-3f * s;
        if (!SkinnedModel.Finite(m) || !(s > 0) || MathF.Abs(y.Length() - s) > tolerance || MathF.Abs(z.Length() - s) > tolerance ||
            Vector3.Distance(Vector3.Cross(x, y) / s, z) > 3 * tolerance)
            throw new ArgumentException("Expected a placement made of a rotation, a uniform positive scale and a translation.", "placement");
        var r = new Matrix4x4(x.X / s, x.Y / s, x.Z / s, 0, y.X / s, y.Y / s, y.Z / s, 0, z.X / s, z.Y / s, z.Z / s, 0, 0, 0, 0, 1);
        return (Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(r)), s);
    }

    /// <summary>The shortest rotation between two unit vectors. Opposite vectors turn about any perpendicular.</summary>
    internal static Quaternion Arc(Vector3 from, Vector3 to)
    {
        float dot = Vector3.Dot(from, to);
        if (dot < -.99999f)
            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(Perpendicular(from)), MathF.PI);
        return Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), 1 + dot));
    }

    internal static float Angle(Quaternion a, Quaternion b)
    {
        // The vector part of the difference stays accurate at small angles, where a dot product does not.
        var d = a * Quaternion.Inverse(b);
        return 2 * MathF.Atan2(new Vector3(d.X, d.Y, d.Z).Length(), MathF.Abs(d.W));
    }

    private static float Between(Vector3 a, Vector3 b) => MathF.Atan2(Vector3.Cross(a, b).Length(), Vector3.Dot(a, b));

    // The rotation that takes one segment and its hinge axis to another.
    private static Quaternion Between(Vector3 fromSegment, Vector3 fromHinge, Vector3 toSegment, Vector3 toHinge) =>
        Quaternion.Normalize(Basis(toSegment, toHinge) * Quaternion.Inverse(Basis(fromSegment, fromHinge)));

    private static Quaternion Basis(Vector3 segment, Vector3 hinge)
    {
        var y = Vector3.Normalize(segment);
        var x = Vector3.Normalize(hinge - y * Vector3.Dot(hinge, y));
        var z = Vector3.Cross(x, y);
        return Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1));
    }

    private static Vector3 Hinge(Vector3 axis, Vector3 bend)
    {
        var hinge = Vector3.Cross(axis, bend);
        // The same fallback as TwoBonePose for a pole along the limb.
        return hinge.LengthSquared() > 1e-10f ? Vector3.Normalize(hinge) : Vector3.Normalize(Vector3.Cross(axis, Perpendicular(axis)));
    }

    private static Vector3 Perpendicular(Vector3 v) => Vector3.Cross(v, MathF.Abs(v.X) < .8f ? Vector3.UnitX : Vector3.UnitZ);
    private static Vector3 Reject(Vector3 v, Vector3 axis) => v - axis * Vector3.Dot(v, axis);
    private static Vector3 Unit(Vector3 v, Vector3 fallback) => v.LengthSquared() > 1e-12f ? Vector3.Normalize(v) : fallback;
}
