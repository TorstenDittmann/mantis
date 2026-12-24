using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A bone of the source rig and the bone of the target rig that plays the same role.</summary>
public readonly record struct BonePair(string Source, string Target);

/// <summary>
/// Three source bones of an arm or a leg. A retarget turns the target's limb to point the way the source's
/// does, which absorbs different bind poses such as a T-pose and an A-pose.
/// </summary>
public sealed record RetargetLimb(string Upper, string Lower, string End)
{
    /// <summary>
    /// Solve the limb so that its end travels the source's path at the target's size. Set it for legs. A
    /// foot that holds still in the source then holds still at its own height on the target.
    /// </summary>
    public bool Plant { get; init; }
}

/// <summary>How two skeletons correspond. All names are bones of the source, except the second of each pair.</summary>
public sealed record RetargetMap(string Hips, params RetargetLimb[] Limbs)
{
    /// <summary>The bone that carries ground travel, when it is not the hips.</summary>
    public string? Root { get; init; }
    /// <summary>Corresponding bones. Null pairs every bone whose name is unique and equal in both rigs.</summary>
    public BonePair[]? Bones { get; init; }
    /// <summary>
    /// Target distance per source distance. Null uses the length of the planted limbs, or the height of
    /// the hips when there are none.
    /// </summary>
    public float? Scale { get; init; }
    /// <summary>
    /// The most a clip may lower the hips so that the planted limbs reach, as a fraction of their length.
    /// </summary>
    public float MaxHipDrop { get; init; } = .1f;
}

/// <summary>What a retarget had to give up, in target units.</summary>
/// <param name="Clip">Name of the clip.</param>
/// <param name="HipDrop">Distance the hips were lowered for the whole clip.</param>
/// <param name="FootError">Largest distance between a planted limb's end and its path.</param>
/// <param name="Keys">Keys per track.</param>
public readonly record struct RetargetReport(string Clip, float HipDrop, float FootError, int Keys);

/// <summary>
/// Converts clips of one skeleton into clips of another with different proportions. The result is ordinary
/// clips, so it costs nothing extra to play. Both rigs are Y up, face +Z and stand on the same ground
/// height in their bind poses. See docs/animation.md#retarget-clips.
/// </summary>
public sealed class Retargeter
{
    // A leg is never pulled fully straight, where the knee would snap.
    private const float Reach = .9995f;

    private readonly record struct Limb(int SourceUpper, int SourceEnd, int Upper, int Lower, int End, bool Plant, float Length);

    private readonly SkinnedModel _source, _target;
    private readonly RigSpace _sourceSpace, _targetSpace;
    private readonly int[] _from; // Source bone of each target bone, or -1.
    private readonly Quaternion[] _aligned; // Target bind rotations turned to the source's limb directions.
    private readonly Limb[] _limbs;
    private readonly int _hips, _targetHips, _root = -1, _targetRoot = -1;
    private readonly float _maxDrop;

    /// <summary>
    /// Target distance per source distance. Multiply gameplay speeds and blend space positions by it.
    /// </summary>
    public float Scale { get; }

    public Retargeter(SkinnedModel source, SkinnedModel target, RetargetMap map)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(map.Limbs);
        (_source, _target) = (source, target);
        _sourceSpace = new(source);
        _targetSpace = new(target);

        _from = new int[target.Bones.Count];
        Array.Fill(_from, -1);
        var to = new int[source.Bones.Count];
        Array.Fill(to, -1);
        foreach (var (s, t) in map.Bones?.Select(p => (source.FindBone(p.Source), target.FindBone(p.Target))) ?? SameNames(source, target))
        {
            if (_from[t] >= 0 || to[s] >= 0)
                throw new ArgumentException($"Bone '{source.Bones[s].Name}' or '{target.Bones[t].Name}' is paired twice.", nameof(map));
            (_from[t], to[s]) = (s, t);
        }
        (int Source, int Target) Pair(string name)
        {
            int s = source.FindBone(name);
            return to[s] >= 0 ? (s, to[s]) : throw new ArgumentException($"Bone '{name}' has no counterpart in the target rig.", nameof(map));
        }

        (_hips, _targetHips) = Pair(map.Hips);
        if (map.Root != null)
        {
            _root = source.FindBone(map.Root);
            _targetRoot = to[_root];
            if (_root == _hips) throw new ArgumentException("Leave Root null when the hips carry the travel.", nameof(map));
        }

        var (rs, rt) = (_sourceSpace.Rest, _targetSpace.Rest);
        var align = new Quaternion?[_from.Length];
        _limbs = new Limb[map.Limbs.Length];
        for (int i = 0; i < _limbs.Length; i++)
        {
            var limb = map.Limbs[i] ?? throw new ArgumentException("Expected limbs.", nameof(map));
            var (upper, lower, end) = (Pair(limb.Upper), Pair(limb.Lower), Pair(limb.End));
            if (!source.Descends(lower.Source, upper.Source) || !source.Descends(end.Source, lower.Source) ||
                !target.Descends(lower.Target, upper.Target) || !target.Descends(end.Target, lower.Target))
                throw new ArgumentException($"Limb '{limb.Upper}' needs each bone to descend from the one before it in both rigs.", nameof(map));
            if (limb.Plant && !target.Descends(upper.Target, _targetHips))
                throw new ArgumentException($"Planted limb '{limb.Upper}' must descend from the hips.", nameof(map));
            var thigh = Direction(rs, upper.Source, lower.Source, rt, upper.Target, lower.Target);
            var shin = Direction(rs, lower.Source, end.Source, rt, lower.Target, end.Target);
            if (align[upper.Target] != null || align[lower.Target] != null || align[end.Target] != null)
                throw new ArgumentException($"Limb '{limb.Upper}' shares a bone with another limb.", nameof(map));
            align[upper.Target] = thigh;
            align[lower.Target] = shin;
            // A foot keeps its own bind orientation, which is flat on the ground. A hand follows the forearm.
            align[end.Target] = limb.Plant ? Quaternion.Identity : shin;
            _limbs[i] = new(upper.Source, end.Source, upper.Target, lower.Target, end.Target, limb.Plant,
                Length(rt, upper.Target, lower.Target, end.Target));
        }

        _aligned = new Quaternion[_from.Length];
        var inherited = new Quaternion[_from.Length];
        for (int t = 0; t < _from.Length; t++)
        {
            int parent = target.Bones[t].Parent;
            inherited[t] = align[t] ?? (parent < 0 ? Quaternion.Identity : inherited[parent]);
            _aligned[t] = Quaternion.Normalize(inherited[t] * rt.Rotation[t]);
        }

        if (map.Scale is { } given) Scale = given;
        else
        {
            float a = 0, b = 0;
            for (int i = 0; i < _limbs.Length; i++)
            {
                if (!_limbs[i].Plant) continue;
                a += Length(rs, _limbs[i].SourceUpper, source.FindBone(map.Limbs[i].Lower), _limbs[i].SourceEnd);
                b += _limbs[i].Length;
            }
            Scale = a > 0 ? b / a : rt.Position[_targetHips].Y / rs.Position[_hips].Y;
        }
        if (!(Scale > 0 && float.IsFinite(Scale))) throw new ArgumentException("Expected a positive finite scale.", nameof(map));
        if (!(map.MaxHipDrop >= 0 && map.MaxHipDrop < 1)) throw new ArgumentException("MaxHipDrop ranges from 0 to below 1.", nameof(map));
        _maxDrop = map.MaxHipDrop;
    }

    /// <summary>
    /// The target rig with the named source clips, or all of them, added to its own. Clips keep their
    /// names. Extracted <see cref="MotionClip.Root"/> travel is scaled with them.
    /// </summary>
    public SkinnedModel Apply(out RetargetReport[] reports, params string[] clips)
    {
        ArgumentNullException.ThrowIfNull(clips);
        var chosen = clips.Length == 0 ? _source.Clips : clips.Select(name => _source.Clips.FirstOrDefault(c => c.Name == name)
            ?? throw new ArgumentException($"Unknown motion clip '{name}'.", nameof(clips)));
        var results = chosen.Select(c => (Clip: Retarget(c, out var report), Report: report)).ToArray();
        reports = [.. results.Select(r => r.Report)];
        MotionClip[] all = [.. _target.Clips, .. results.Select(r => r.Clip)];
        return _target.Parts.Count == 0 ? new([.. _target.Bones], all) { Diagnostics = _target.Diagnostics }
            : new SkinnedModel([.. _target.Parts], [.. _target.Bones], all) { Diagnostics = _target.Diagnostics };
    }

    /// <summary>Convert one clip of the source rig. The keys include the source's own and a regular grid.</summary>
    public MotionClip Retarget(MotionClip clip, out RetargetReport report, float keysPerSecond = 60)
    {
        ArgumentNullException.ThrowIfNull(clip);
        if (clip.LastBone >= _source.Bones.Count || clip.LastMorph >= _source.Morphs.Count) throw new ArgumentException("The clip belongs to another rig.", nameof(clip));
        var times = clip.KeyTimes(keysPerSecond);
        var local = new Bone[_source.Bones.Count];
        var poses = new JointSpace[times.Length];
        var turns = new float[times.Length];
        int heading = _root >= 0 ? _root : _hips;
        for (int k = 0; k < times.Length; k++)
        {
            _source.Reset(local);
            clip.Sample(local, times[k], loop: false);
            _sourceSpace.Evaluate(local, poses[k] = new(local.Length));
            turns[k] = RigSpace.Unwrap(RigSpace.Heading(poses[k].Rotation[heading], _sourceSpace.Rest.Rotation[heading]),
                k > 0 ? turns[k - 1] : 0);
        }
        // Hips twist with every stride. Only their net turn over the clip changes where the body faces.
        if (_root < 0 && times[^1] > 0)
            for (int k = 1; k < times.Length; k++) turns[k] = float.Lerp(turns[0], turns[^1], times[k] / times[^1]);

        // Lower the hips by one distance for the whole clip, so the correction adds no motion of its own.
        var pose = new JointSpace(_from.Length);
        float drop = 0;
        for (int k = 0; k < times.Length; k++)
        {
            Forward(poses[k], turns[k], 0, pose);
            foreach (var limb in _limbs)
                if (limb.Plant) drop = MathF.Max(drop, Drop(limb, pose.Position[limb.Upper], Foot(limb, poses[k], turns[k])));
        }

        var rotations = new Vector4[_from.Length][];
        var hips = new Vector4[times.Length];
        var root = new Vector4[times.Length];
        for (int t = 0; t < _from.Length; t++)
            if (_from[t] >= 0) rotations[t] = new Vector4[times.Length];
        float error = 0;
        for (int k = 0; k < times.Length; k++)
        {
            Forward(poses[k], turns[k], drop, pose);
            foreach (var limb in _limbs)
                if (limb.Plant) error = MathF.Max(error, Solve(limb, Foot(limb, poses[k], turns[k]), turns[k], pose));
            for (int t = 0; t < _from.Length; t++)
            {
                if (_from[t] < 0) continue;
                int parent = _target.Bones[t].Parent;
                var inverse = parent < 0 ? Quaternion.Identity : Quaternion.Conjugate(pose.Rotation[parent]);
                rotations[t][k] = RigSpace.Near(inverse * pose.Rotation[t], k > 0 ? rotations[t][k - 1] : default);
            }
            hips[k] = Local(_targetHips, pose);
            if (_targetRoot >= 0) root[k] = Local(_targetRoot, pose);
        }

        var tracks = new List<BoneTrack> { new(_targetHips, TrackPath.Translation, Interpolation.Linear, times, hips) };
        if (_targetRoot >= 0) tracks.Add(new(_targetRoot, TrackPath.Translation, Interpolation.Linear, times, root));
        for (int t = 0; t < _from.Length; t++)
            if (_from[t] >= 0) tracks.Add(new(t, TrackPath.Rotation, Interpolation.Linear, times, rotations[t]));
        report = new(clip.Name, drop, error, times.Length);
        // Faces of both rigs share their expressions by name. Shapes the target lacks have nothing to move.
        var morphs = new List<MorphTrack>();
        foreach (var track in clip.Morphs)
        {
            int morph = -1;
            for (int i = 0; i < _target.Morphs.Count && morph < 0; i++)
                if (_target.Morphs[i] == _source.Morphs[track.Morph]) morph = i;
            if (morph >= 0) morphs.Add(track.For(morph));
        }
        return new MotionClip(clip.Name, [.. tracks], [.. morphs]) { Root = clip.Root?.Scaled(Scale) };
    }

    private static IEnumerable<(int, int)> SameNames(SkinnedModel source, SkinnedModel target)
    {
        static Dictionary<string, int> Unique(SkinnedModel model) => model.Bones.Select((b, i) => (b.Name, i))
            .GroupBy(b => b.Name, StringComparer.Ordinal).Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().i, StringComparer.Ordinal);
        var names = Unique(source);
        return Unique(target).Where(t => names.ContainsKey(t.Key)).Select(t => (names[t.Key], t.Value)).ToArray();
    }

    private static Quaternion Direction(JointSpace source, int a, int b, JointSpace target, int c, int d)
    {
        var from = target.Position[d] - target.Position[c];
        var to = source.Position[b] - source.Position[a];
        if (from.LengthSquared() < 1e-12f || to.LengthSquared() < 1e-12f)
            throw new ArgumentException("Limb bones must not coincide in the bind pose.");
        return RigSpace.Arc(from, to);
    }

    private static float Length(JointSpace rest, int upper, int lower, int end) =>
        Vector3.Distance(rest.Position[upper], rest.Position[lower]) + Vector3.Distance(rest.Position[lower], rest.Position[end]);

    // A source position at the target's size. The bind offsets differ by a constant that turns with the body.
    private Vector3 Place(Vector3 source, float turn, Vector3 sourceRest, Vector3 targetRest)
    {
        var offset = targetRest - sourceRest * Scale;
        var flat = RootStep.Rotate(new(offset.X, offset.Z), turn);
        return source * Scale + new Vector3(flat.X, offset.Y, flat.Y);
    }

    // Feet keep their stance width relative to the hip joints and their own height above the ground.
    private Vector3 Foot(Limb limb, JointSpace source, float turn)
    {
        var (rs, rt) = (_sourceSpace.Rest, _targetSpace.Rest);
        return Place(source.Position[limb.SourceEnd], turn,
            rs.Position[limb.SourceUpper] with { Y = rs.Position[limb.SourceEnd].Y },
            rt.Position[limb.Upper] with { Y = rt.Position[limb.End].Y });
    }

    private float Drop(Limb limb, Vector3 joint, Vector3 foot)
    {
        float reach = limb.Length * Reach, height = joint.Y - foot.Y;
        float flat = new Vector2(joint.X - foot.X, joint.Z - foot.Z).LengthSquared();
        if (height <= 0 || height * height + flat <= reach * reach) return 0;
        // A foot too far to the side cannot be reached at any height. Lowering the hips still brings it closer.
        return MathF.Min(limb.Length * _maxDrop, height - MathF.Sqrt(MathF.Max(0, reach * reach - flat)));
    }

    private void Forward(JointSpace source, float turn, float drop, JointSpace pose)
    {
        var (rs, rt) = (_sourceSpace.Rest, _targetSpace.Rest);
        for (int t = 0; t < _from.Length; t++)
        {
            var bone = _target.Bones[t];
            var parentRotation = bone.Parent < 0 ? Quaternion.Identity : pose.Rotation[bone.Parent];
            int s = _from[t];
            pose.Rotation[t] = s < 0
                ? Quaternion.Normalize(parentRotation * bone.Rotation)
                // The source bone's turn since its bind pose, in rig space, so local axes may differ.
                : Quaternion.Normalize(source.Rotation[s] * Quaternion.Conjugate(rs.Rotation[s]) * _aligned[t]);
            if (t == _targetHips)
                pose.Position[t] = Place(source.Position[_hips], turn, rs.Position[_hips], rt.Position[t]) - Vector3.UnitY * drop;
            else if (t == _targetRoot)
                pose.Position[t] = Place(source.Position[_root], turn, rs.Position[_root], rt.Position[t]);
            else
                pose.Position[t] = bone.Parent < 0 ? bone.Translation : pose.Position[bone.Parent] +
                    Vector3.Transform(bone.Translation * _targetSpace.Scale[bone.Parent], parentRotation);
        }
    }

    // Move the end of a limb to its target without changing its orientation. Returns the remaining distance.
    private float Solve(Limb limb, Vector3 target, float turn, JointSpace pose)
    {
        var (joint, knee, foot) = (pose.Position[limb.Upper], pose.Position[limb.Lower], pose.Position[limb.End]);
        var orientation = pose.Rotation[limb.End];
        float upper = Vector3.Distance(joint, knee), lower = Vector3.Distance(knee, foot);
        var axis = foot - joint;
        axis = axis.LengthSquared() > 0 ? Vector3.Normalize(axis) : -Vector3.UnitY;
        var bend = knee - joint;
        bend -= axis * Vector3.Dot(bend, axis);
        // A straight leg has no bend to keep, so it leans toward the front.
        var front = Vector3.Transform(Vector3.UnitZ, Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn));
        bend += front * (1e-3f * (upper + lower));
        var goal = target - joint;
        float reach = (upper + lower) * Reach;
        if (goal.Length() > reach) goal *= reach / goal.Length();
        var solved = TwoBonePose.Solve(joint, joint + goal, bend, upper, lower);
        Rotate(limb.Upper, RigSpace.Arc(knee - joint, solved.Joint - joint), pose);
        Rotate(limb.Lower, RigSpace.Arc(pose.Position[limb.End] - pose.Position[limb.Lower], solved.End - pose.Position[limb.Lower]), pose);
        Rotate(limb.End, Quaternion.Normalize(orientation * Quaternion.Conjugate(pose.Rotation[limb.End])), pose);
        return Vector3.Distance(pose.Position[limb.End], target);
    }

    private void Rotate(int bone, Quaternion turn, JointSpace pose)
    {
        var pivot = pose.Position[bone];
        for (int i = bone; i < _from.Length; i++)
        {
            if (i != bone && !_target.Descends(i, bone)) continue;
            pose.Rotation[i] = Quaternion.Normalize(turn * pose.Rotation[i]);
            pose.Position[i] = pivot + Vector3.Transform(pose.Position[i] - pivot, turn);
        }
    }

    private Vector4 Local(int bone, JointSpace pose)
    {
        int parent = _target.Bones[bone].Parent;
        return parent < 0 ? new(pose.Position[bone], 0) : new(Vector3.Transform(pose.Position[bone] - pose.Position[parent],
            Quaternion.Conjugate(pose.Rotation[parent])) / _targetSpace.Scale[parent], 0);
    }
}

/// <summary>Rig-space joint rotations and positions of one pose.</summary>
internal sealed class JointSpace(int bones)
{
    public readonly Quaternion[] Rotation = new Quaternion[bones];
    public readonly Vector3[] Position = new Vector3[bones];
}

/// <summary>Joint rotations and positions without matrices. Bones with children need a uniform bind scale.</summary>
internal sealed class RigSpace
{
    private readonly SkinnedModel _model;
    /// <summary>Accumulated bind scale of each bone. Scale tracks are ignored.</summary>
    public readonly float[] Scale;
    public readonly JointSpace Rest;

    public RigSpace(SkinnedModel model)
    {
        _model = model;
        var bones = model.Bones;
        Scale = new float[bones.Count];
        for (int i = 0; i < Scale.Length; i++)
        {
            var (parent, s) = (bones[i].Parent, bones[i].Scale);
            Scale[i] = s.X * (parent < 0 ? 1 : Scale[parent]);
            if (parent < 0) continue;
            var p = bones[parent].Scale;
            if (!(p.X > 0) || MathF.Abs(p.X - p.Y) > 1e-3f * p.X || MathF.Abs(p.X - p.Z) > 1e-3f * p.X)
                throw new ArgumentException($"Bone '{bones[parent].Name}' needs a positive uniform bind scale.", nameof(model));
        }
        Rest = new(bones.Count);
        Evaluate([.. bones], Rest);
    }

    public void Evaluate(ReadOnlySpan<Bone> local, JointSpace pose)
    {
        for (int i = 0; i < local.Length; i++)
        {
            ref readonly var b = ref local[i];
            if (b.Parent < 0)
            {
                pose.Rotation[i] = b.Rotation;
                pose.Position[i] = b.Translation;
                continue;
            }
            var parent = pose.Rotation[b.Parent];
            pose.Rotation[i] = Quaternion.Normalize(parent * b.Rotation);
            pose.Position[i] = pose.Position[b.Parent] + Vector3.Transform(b.Translation * Scale[b.Parent], parent);
        }
    }

    /// <summary>The turn about +Y in a rotation since the bind pose, from -π to π.</summary>
    public static float Heading(Quaternion pose, Quaternion rest)
    {
        var q = pose * Quaternion.Conjugate(rest);
        return q.Y == 0 && q.W == 0 ? 0 : MathF.IEEERemainder(2 * MathF.Atan2(q.Y, q.W), MathF.Tau);
    }

    /// <summary>The equivalent angle nearest to the previous one.</summary>
    public static float Unwrap(float angle, float previous) => previous + MathF.IEEERemainder(angle - previous, MathF.Tau);

    /// <summary>A normalized key in the hemisphere of the previous one, so linear keys take the short way.</summary>
    public static Vector4 Near(Quaternion rotation, Vector4 previous)
    {
        var q = Quaternion.Normalize(rotation).AsVector4();
        return Vector4.Dot(q, previous) < 0 ? -q : q;
    }

    /// <summary>The shortest rotation from one direction to another.</summary>
    public static Quaternion Arc(Vector3 from, Vector3 to)
    {
        if (from.LengthSquared() < 1e-16f || to.LengthSquared() < 1e-16f) return Quaternion.Identity;
        from = Vector3.Normalize(from);
        to = Vector3.Normalize(to);
        float dot = Vector3.Dot(from, to);
        if (dot < -.99999f)
        {
            var side = Vector3.Cross(from, MathF.Abs(from.X) < .8f ? Vector3.UnitX : Vector3.UnitZ);
            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(side), MathF.PI);
        }
        return Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), 1 + dot));
    }
}
