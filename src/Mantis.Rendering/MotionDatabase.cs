using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Mantis.Rendering;

/// <summary>A clip that motion matching may play. A clip that loops continues at its start. Any other ends.</summary>
public readonly record struct MotionSource(string Clip, bool Loop = false);

/// <summary>
/// What motion matching compares: where the feet are, how the feet and hips move, and where the body goes and faces
/// next. Each group is scaled by its spread over the database, so a weight of 1 gives groups an equal say.
/// </summary>
public sealed record MotionFeatures(string Hips, params string[] Feet)
{
    /// <summary>Seconds ahead at which the path is compared.</summary>
    public float[] Horizons { get; init; } = [.2f, .4f, .7f, 1];
    /// <summary>Frames per second that a search can choose from.</summary>
    public float Rate { get; init; } = 30;
    public float FootPosition { get; init; } = .75f;
    public float FootVelocity { get; init; } = 1;
    public float HipVelocity { get; init; } = 1;
    public float PathPosition { get; init; } = 1.5f;
    public float PathFacing { get; init; } = 1.5f;
    /// <summary>Seconds at the end of a clip that does not loop where a search never starts.</summary>
    public float Tail { get; init; } = .25f;
}

/// <summary>The cheapest frame of a search.</summary>
/// <param name="Frame">Index of the frame, or -1 when nothing was cheaper than the limit.</param>
/// <param name="Cost">Squared weighted distance.</param>
/// <param name="Compared">Frames whose features were read. The rest were ruled out by bounds.</param>
public readonly record struct MotionMatch(int Frame, float Cost, int Compared);

/// <summary>
/// Searchable features of clips whose travel was taken out by <see cref="RootMotion.Extract"/>. Build it once per rig
/// and share it between characters. Each character plays it through a <see cref="MotionMatcher"/>.
/// See docs/motion-matching.md.
/// </summary>
public sealed class MotionDatabase
{
    private const int Small = 16, Large = 4; // Frames per small box, and small boxes per large box.

    internal readonly record struct Source(MotionClip Clip, bool Loop, int First, int Count);

    // Features of all frames in clip order, padded to whole vectors.
    private readonly Vector128<float>[] _values;
    private readonly Vector128<float>[] _smallMin, _smallMax, _largeMin, _largeMax;
    private readonly bool[] _entry;
    private readonly float[] _mean, _scale;
    private readonly int _stride, _pathStart;
    internal readonly Source[] Sources;
    internal readonly float[] Horizons;
    internal readonly float Rate;

    public SkinnedModel Model { get; }
    public MotionFeatures Features { get; }
    /// <summary>Frames that a search can choose from, including the ends of clips where it never starts.</summary>
    public int Frames { get; }
    /// <summary>Numbers compared per frame.</summary>
    public int Dimensions { get; }
    /// <summary>Memory of the features and their bounds. The clips' own keys come on top.</summary>
    public long Bytes => 16L * (_values.Length + 2 * (_smallMin.Length + _largeMin.Length)) + _entry.Length;

    public MotionDatabase(SkinnedModel model, MotionFeatures features, params MotionSource[] sources)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(features.Horizons);
        ArgumentNullException.ThrowIfNull(features.Feet);
        if (sources.Length == 0) throw new ArgumentException("Expected at least one clip.", nameof(sources));
        if (!(features.Rate is >= 5 and <= 120)) throw new ArgumentException("Expected 5 to 120 frames per second.", nameof(features));
        if (!(features.Tail >= 0 && float.IsFinite(features.Tail))) throw new ArgumentException("Expected a finite tail.", nameof(features));
        Horizons = [.. features.Horizons];
        for (int i = 0; i < Horizons.Length; i++)
            if (!(Horizons[i] > (i == 0 ? 0 : Horizons[i - 1]) && float.IsFinite(Horizons[i])))
                throw new ArgumentException("Horizons must be positive and increasing.", nameof(features));
        if (Horizons.Length == 0 || features.Feet.Length == 0) throw new ArgumentException("Expected at least one horizon and one foot.", nameof(features));
        Model = model;
        Features = features with { Horizons = [.. Horizons], Feet = [.. features.Feet] };
        Rate = features.Rate;

        Sources = new Source[sources.Length];
        for (int s = 0; s < sources.Length; s++)
        {
            string name = sources[s].Clip;
            var clip = model.Clips.FirstOrDefault(c => c.Name == name) ?? throw new ArgumentException($"Unknown motion clip '{name}'.", nameof(sources));
            if (clip.Root == null) throw new ArgumentException($"Clip '{name}' needs RootMotion.Extract first.", nameof(sources));
            int count = Math.Max(1, (int)MathF.Floor(clip.Duration * Rate + (sources[s].Loop ? -1e-3f : 1e-3f)) + 1);
            Sources[s] = new(clip, sources[s].Loop, Frames, count);
            Frames += count;
        }

        int[] feet = [.. features.Feet.Select(model.FindBone)];
        int hips = model.FindBone(features.Hips);
        int[] velocityBones = [.. feet, hips];
        _pathStart = 6 * feet.Length + 3;
        Dimensions = _pathStart + 4 * Horizons.Length;
        _stride = (Dimensions + 3) / 4;
        _values = new Vector128<float>[Frames * _stride];
        _entry = new bool[Frames];
        var raw = new float[Frames * Dimensions];
        var space = new RigSpace(model);
        var (now, next) = (new JointSpace(model.Bones.Count), new JointSpace(model.Bones.Count));
        var local = new Bone[model.Bones.Count];
        foreach (var source in Sources)
        {
            // Velocities compare two poses a sixtieth of a second apart, in the frame of the first.
            const float Step = 1 / 60f;
            for (int i = 0; i < source.Count; i++)
            {
                float time = i / Rate, from = source.Loop ? time : MathF.Max(0, MathF.Min(time, source.Clip.Duration - Step));
                Pose(source, time, local, space, now);
                var row = raw.AsSpan((source.First + i) * Dimensions, Dimensions);
                int d = 0;
                foreach (int foot in feet) Put(row, ref d, now.Position[foot]);
                if (from != time) Pose(source, from, local, space, now);
                Pose(source, from + Step, local, space, next);
                var step = Travel(source, from, from + Step);
                foreach (int bone in velocityBones)
                {
                    var p = next.Position[bone];
                    var moved = RootStep.Rotate(new(p.X, p.Z), step.Turn) + step.Move;
                    Put(row, ref d, (new Vector3(moved.X, p.Y, moved.Y) - now.Position[bone]) / Step);
                }
                foreach (float horizon in Horizons)
                {
                    var path = Travel(source, time, time + horizon);
                    PutPath(row, ref d, new(path.Move, path.Turn));
                }
                _entry[source.First + i] = source.Loop || time <= source.Clip.Duration - features.Tail;
            }
        }
        if (!_entry.Contains(true)) throw new ArgumentException("Every clip is shorter than the tail.", nameof(sources));

        // Scale whole groups, so a foot's height does not count as much as its stride.
        _mean = new float[Dimensions];
        _scale = new float[Dimensions];
        for (int d = 0; d < Dimensions; d++)
        {
            double sum = 0;
            for (int f = 0; f < Frames; f++) sum += raw[f * Dimensions + d];
            _mean[d] = (float)(sum / Frames);
        }
        int at = 0;
        foreach (var _ in feet) Scale(3, features.FootPosition);
        foreach (var _ in feet) Scale(3, features.FootVelocity);
        Scale(3, features.HipVelocity);
        foreach (var _ in Horizons)
        {
            // Later points of the path spread further, so each horizon is scaled on its own.
            Scale(2, features.PathPosition / MathF.Sqrt(Horizons.Length));
            Scale(2, features.PathFacing / MathF.Sqrt(Horizons.Length));
        }
        void Scale(int size, float weight)
        {
            if (!(weight >= 0 && float.IsFinite(weight))) throw new ArgumentException("Weights must be finite and not negative.", nameof(features));
            double variance = 0;
            for (int f = 0; f < Frames; f++)
                for (int d = at; d < at + size; d++) variance += Math.Pow(raw[f * Dimensions + d] - _mean[d], 2);
            float spread = MathF.Sqrt((float)(variance / Frames));
            for (int end = at + size; at < end; at++) _scale[at] = spread > 1e-4f ? weight / spread : 0;
        }
        for (int f = 0; f < Frames; f++) Normalize(raw.AsSpan(f * Dimensions, Dimensions), Row(f));

        (_smallMin, _smallMax) = Boxes(Small);
        (_largeMin, _largeMax) = Boxes(Small * Large);
    }

    private (Vector128<float>[] Min, Vector128<float>[] Max) Boxes(int size)
    {
        int count = (Frames + size - 1) / size;
        var min = new Vector128<float>[count * _stride];
        var max = new Vector128<float>[count * _stride];
        Array.Fill(min, Vector128.Create(float.PositiveInfinity));
        Array.Fill(max, Vector128.Create(float.NegativeInfinity));
        for (int f = 0; f < Frames; f++)
        {
            if (!_entry[f]) continue;
            for (int v = 0; v < _stride; v++)
            {
                int box = f / size * _stride + v;
                min[box] = Vector128.Min(min[box], _values[f * _stride + v]);
                max[box] = Vector128.Max(max[box], _values[f * _stride + v]);
            }
        }
        return (min, max);
    }

    private static void Put(Span<float> row, ref int d, Vector3 v) => (row[d++], row[d++], row[d++]) = (v.X, v.Y, v.Z);

    private static void PutPath(Span<float> row, ref int d, MotionTarget target)
    {
        var (sin, cos) = MathF.SinCos(target.Turn);
        (row[d++], row[d++], row[d++], row[d++]) = (target.Position.X, target.Position.Y, sin, cos);
    }

    private Span<Vector128<float>> Row(int frame) => _values.AsSpan(frame * _stride, _stride);

    private void Normalize(ReadOnlySpan<float> raw, Span<Vector128<float>> output)
    {
        var values = MemoryMarshal.Cast<Vector128<float>, float>(output);
        for (int d = 0; d < raw.Length; d++) values[d] = (raw[d] - _mean[d]) * _scale[d];
    }

    internal void Pose(in Source source, float time, Bone[] local)
    {
        Model.Reset(local);
        if (source.Loop && source.Clip.Duration > 0) time -= MathF.Floor(time / source.Clip.Duration) * source.Clip.Duration;
        source.Clip.Sample(local, time, loop: false);
    }

    private void Pose(in Source source, float time, Bone[] local, RigSpace space, JointSpace pose)
    {
        Pose(source, time, local);
        space.Evaluate(local, pose);
    }

    /// <summary>Travel between two times. After the end of a clip that does not loop, its last pace goes on.</summary>
    internal static RootStep Travel(in Source source, float from, float to)
    {
        var root = source.Clip.Root!;
        float duration = root.Duration;
        if (!(duration > 0)) return default;
        if (source.Loop) return root.Between(from / duration, to / duration);
        var step = root.At(from).Inverse().Then(root.At(to));
        float beyond = to - MathF.Max(from, duration);
        if (beyond <= 0) return step;
        float window = MathF.Min(.05f, duration);
        var pace = root.At(duration - window).Inverse().Then(root.At(duration));
        float rate = 1 / window;
        // Short steps follow the arc of a turn.
        const float Slice = 1 / 30f;
        // Bound the work like RootMotion.Between. At large times a float can stop advancing by Slice.
        if (beyond > 1_000_000 * Slice) throw new ArgumentOutOfRangeException(nameof(to), "Too many steps beyond the clip.");
        for (float t = 0; t < beyond; t += Slice)
        {
            float s = MathF.Min(Slice, beyond - t) * rate;
            step = step.Then(new(pace.Move * s, pace.Turn * s));
        }
        return step;
    }

    internal (int Source, float Time) Locate(int frame)
    {
        int s = Sources.Length - 1;
        while (Sources[s].First > frame) s--;
        return (s, (frame - Sources[s].First) / Rate);
    }

    internal int FrameAt(int source, float time)
    {
        ref readonly var s = ref Sources[source];
        int frame = (int)MathF.Round(time * Rate);
        return s.First + (s.Loop ? frame % s.Count : Math.Min(frame, s.Count - 1));
    }

    /// <summary>
    /// Fill a query with the pose features of a frame and a wished path. Its length is <see cref="QueryLength"/>.
    /// </summary>
    internal void Query(int frame, ReadOnlySpan<MotionTarget> path, Span<Vector128<float>> query)
    {
        Row(frame).CopyTo(query);
        var values = MemoryMarshal.Cast<Vector128<float>, float>(query);
        Span<float> raw = stackalloc float[4];
        int d = _pathStart;
        foreach (var target in path)
        {
            int at = 0;
            PutPath(raw, ref at, target);
            for (int i = 0; i < 4; i++, d++) values[d] = (raw[i] - _mean[d]) * _scale[d];
        }
    }

    internal int QueryLength => _stride;

    internal float Cost(int frame, ReadOnlySpan<Vector128<float>> query)
    {
        var sum = Vector128<float>.Zero;
        var row = Row(frame);
        for (int v = 0; v < query.Length; v++)
        {
            var d = row[v] - query[v];
            sum += d * d;
        }
        return Vector128.Sum(sum);
    }

    /// <summary>
    /// The frame whose features are closest to a query, if its cost is below a limit. Equal costs choose the first
    /// frame. Boxes around runs of frames rule out most of them, which never changes the result.
    /// </summary>
    internal MotionMatch Search(ReadOnlySpan<Vector128<float>> query, float limit)
    {
        int best = -1, compared = 0, boxes = _smallMin.Length / _stride;
        for (int large = 0; large * Large < boxes; large++)
        {
            if (Distance(_largeMin, _largeMax, large, query, limit) >= limit) continue;
            for (int small = large * Large; small < Math.Min(boxes, (large + 1) * Large); small++)
            {
                if (Distance(_smallMin, _smallMax, small, query, limit) >= limit) continue;
                for (int f = small * Small; f < Math.Min(Frames, (small + 1) * Small); f++)
                {
                    if (!_entry[f]) continue;
                    compared++;
                    float cost = Cost(f, query);
                    if (cost >= limit) continue;
                    (best, limit) = (f, cost);
                }
            }
        }
        return new(best, limit, compared);
    }

    // The squared distance from a query to a box, or any value of at least the limit when it is further.
    private float Distance(Vector128<float>[] min, Vector128<float>[] max, int box, ReadOnlySpan<Vector128<float>> query, float limit)
    {
        var sum = Vector128<float>.Zero;
        int at = box * _stride;
        for (int v = 0; v < query.Length; v++)
        {
            var d = query[v] - Vector128.Min(Vector128.Max(query[v], min[at + v]), max[at + v]);
            sum += d * d;
        }
        // Rounding must not rule out a frame that is as close as its box. A box without entries is infinitely far.
        float distance = Vector128.Sum(sum);
        return float.IsNaN(distance) ? limit : distance * .9999f;
    }
}
