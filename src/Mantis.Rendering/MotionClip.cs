using System.Numerics;

namespace Mantis.Rendering;

public enum TrackPath { Translation, Rotation, Scale }
public enum Interpolation { Step, Linear, CubicSpline }

/// <summary>
/// A local transform channel with times in seconds. Translation and scale use XYZ with W=0.
/// Rotation uses XYZW. Cubic keys contain incoming tangent, value, outgoing tangent in that order.
/// </summary>
public sealed class BoneTrack
{
    private readonly float[] _times;
    private readonly Vector4[] _values;
    private readonly Interpolation _interpolation;
    /// <summary>Index of the bone this channel moves, in <see cref="SkinnedModel.Bones"/>.</summary>
    public int Bone { get; }
    /// <summary>The part of the bone's local transform this channel sets.</summary>
    public TrackPath Path { get; }
    internal float End => _times[^1];
    internal IReadOnlyList<float> Times => _times;

    public BoneTrack(int bone, TrackPath path, Interpolation interpolation, float[] times, Vector4[] values)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bone);
        if (!Enum.IsDefined(path)) throw new ArgumentOutOfRangeException(nameof(path));
        if (!Enum.IsDefined(interpolation)) throw new ArgumentOutOfRangeException(nameof(interpolation));
        ArgumentNullException.ThrowIfNull(times);
        ArgumentNullException.ThrowIfNull(values);
        bool cubic = interpolation == Interpolation.CubicSpline;
        Check(times, values.Length, cubic ? 3 : 1);

        Bone = bone;
        Path = path;
        _interpolation = interpolation;
        _times = times.ToArray();
        _values = values.ToArray();
        for (int i = 0; i < _values.Length; i++)
        {
            var v = _values[i];
            if (!Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v)) || path != TrackPath.Rotation && v.W != 0)
                throw new ArgumentException("Expected finite XYZW rotations or XYZ values with W=0.", nameof(values));
            if (path != TrackPath.Rotation || cubic && i % 3 != 1) continue;
            if (!(v.LengthSquared() > 0 && float.IsFinite(v.LengthSquared())))
                throw new ArgumentException("Expected a nonzero rotation quaternion.", nameof(values));
            _values[i] = Vector4.Normalize(v);
        }
    }

    /// <summary>Key times as clips accept them, for both kinds of track.</summary>
    internal static void Check(float[] times, int values, int perKey)
    {
        if (times.Length == 0 || times.LongLength * perKey != values)
            throw new ArgumentException("Expected one value per key or three per cubic key.", nameof(values));
        for (int i = 0; i < times.Length; i++)
            if (!float.IsFinite(times[i]) || times[i] < 0 || i > 0 && times[i] <= times[i - 1])
                throw new ArgumentException("Key times must be finite, nonnegative and strictly increasing.", nameof(times));
    }

    /// <summary>The key at or before a time that lies between the first and the last.</summary>
    internal static int Key(float[] times, float time)
    {
        int lo = 0, hi = times.Length - 1;
        while (hi - lo > 1)
        {
            int mid = lo + (hi - lo) / 2;
            if (time < times[mid]) hi = mid;
            else lo = mid;
        }
        return lo;
    }

    internal void Apply(Span<Bone> pose, float time)
    {
        var value = Sample(time);
        ref var bone = ref pose[Bone];
        bone = Path switch
        {
            TrackPath.Rotation => bone with { Rotation = value.AsQuaternion() },
            TrackPath.Translation => bone with { Translation = value.AsVector3() },
            _ => bone with { Scale = value.AsVector3() }
        };
    }

    private Vector4 Sample(float time)
    {
        bool cubic = _interpolation == Interpolation.CubicSpline;
        if (time <= _times[0]) return _values[cubic ? 1 : 0];
        if (time >= End) return _values[cubic ? ^2 : ^1];
        int lo = Key(_times, time), hi = lo + 1;
        var a = _values[cubic ? 3 * lo + 1 : lo];
        if (_interpolation == Interpolation.Step || time == _times[lo]) return a;
        var b = _values[cubic ? 3 * hi + 1 : hi];
        float span = _times[hi] - _times[lo], t = (time - _times[lo]) / span;
        if (cubic)
        {
            // Tangents are derivatives per second. Preserve the authored quaternion signs.
            var slope = (1 - t) * _values[3 * lo + 2] - t * _values[3 * hi];
            var value = Vector4.Lerp(a, b, t * t * (3 - 2 * t)) + span * t * (1 - t) * slope;
            if (Path != TrackPath.Rotation) return value;
            // A zero-length cubic rotation is undefined. Fall back to the shortest arc.
            if (value.LengthSquared() > 0 && float.IsFinite(value.LengthSquared()))
                return Vector4.Normalize(value);
        }
        return Path == TrackPath.Rotation
            ? Quaternion.Normalize(Quaternion.Slerp(a.AsQuaternion(), b.AsQuaternion(), t)).AsVector4()
            : Vector4.Lerp(a, b, t);
    }
}

/// <summary>
/// The weight of one shape of a rig over time, in seconds. Cubic keys contain incoming tangent, value, outgoing
/// tangent in that order.
/// </summary>
public sealed class MorphTrack
{
    private readonly float[] _times, _values;
    private readonly Interpolation _interpolation;
    /// <summary>Index of the shape this channel sets, in <see cref="SkinnedModel.Morphs"/>.</summary>
    public int Morph { get; }
    internal float End => _times[^1];
    internal IReadOnlyList<float> Times => _times;

    public MorphTrack(int morph, Interpolation interpolation, float[] times, float[] values)
        : this(morph, interpolation, times?.ToArray()!, values?.ToArray()!, validate: true) { }

    private MorphTrack(int morph, Interpolation interpolation, float[] times, float[] values, bool validate)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(morph);
        if (!Enum.IsDefined(interpolation)) throw new ArgumentOutOfRangeException(nameof(interpolation));
        ArgumentNullException.ThrowIfNull(times);
        ArgumentNullException.ThrowIfNull(values);
        if (validate)
        {
            BoneTrack.Check(times, values.Length, interpolation == Interpolation.CubicSpline ? 3 : 1);
            foreach (float value in values)
                if (!float.IsFinite(value)) throw new ArgumentException("Expected finite weights.", nameof(values));
        }
        (Morph, _interpolation, _times, _values) = (morph, interpolation, times, values);
    }

    /// <summary>The same keys for a shape at another index, such as the same name on another rig.</summary>
    internal MorphTrack For(int morph) => morph == Morph ? this : new(morph, _interpolation, _times, _values, validate: false);

    internal float Sample(float time)
    {
        bool cubic = _interpolation == Interpolation.CubicSpline;
        if (time <= _times[0]) return _values[cubic ? 1 : 0];
        if (time >= End) return _values[cubic ? ^2 : ^1];
        int lo = BoneTrack.Key(_times, time), hi = lo + 1;
        float a = _values[cubic ? 3 * lo + 1 : lo];
        if (_interpolation == Interpolation.Step || time == _times[lo]) return a;
        float b = _values[cubic ? 3 * hi + 1 : hi];
        float span = _times[hi] - _times[lo], t = (time - _times[lo]) / span;
        if (!cubic) return float.Lerp(a, b, t);
        // Tangents are derivatives per second.
        float slope = (1 - t) * _values[3 * lo + 2] - t * _values[3 * hi];
        return float.Lerp(a, b, t * t * (3 - 2 * t)) + span * t * (1 - t) * slope;
    }
}

/// <summary>Immutable channels that share a clock. Short channels hold their final key.</summary>
public sealed class MotionClip
{
    private readonly BoneTrack[] _tracks;
    private readonly MorphTrack[] _morphs;
    public string Name { get; }
    public float Duration { get; }
    /// <summary>Ground travel taken out of the tracks by <see cref="RootMotion.Extract"/>, or null.</summary>
    public RootMotion? Root { get; internal init; }
    // -1 without a channel of the kind.
    internal int LastBone { get; } = -1;
    internal int LastMorph { get; } = -1;
    /// <summary>The clip's channels, at most one per bone and path. Bones without a channel are not animated.</summary>
    public IReadOnlyList<BoneTrack> Tracks { get; }
    /// <summary>The clip's shape weights, at most one channel per shape. Shapes without a channel are not animated.</summary>
    public IReadOnlyList<MorphTrack> Morphs { get; }

    /// <summary>A clip needs at least one channel of either kind. An expression or a spoken line may move no bone.</summary>
    public MotionClip(string name, BoneTrack[] tracks, params MorphTrack[] morphs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(tracks);
        ArgumentNullException.ThrowIfNull(morphs);
        if (tracks.Length == 0 && morphs.Length == 0) throw new ArgumentException("Expected at least one channel.", nameof(tracks));
        var channels = new HashSet<(int, TrackPath)>();
        foreach (var track in tracks)
        {
            if (track == null || !channels.Add((track.Bone, track.Path)))
                throw new ArgumentException("Expected one channel per animated bone and path.", nameof(tracks));
            Duration = MathF.Max(Duration, track.End);
            LastBone = Math.Max(LastBone, track.Bone);
        }
        var shapes = new HashSet<int>();
        foreach (var track in morphs)
        {
            if (track == null || !shapes.Add(track.Morph))
                throw new ArgumentException("Expected one channel per animated shape.", nameof(morphs));
            Duration = MathF.Max(Duration, track.End);
            LastMorph = Math.Max(LastMorph, track.Morph);
        }
        Name = name;
        _tracks = tracks.ToArray();
        _morphs = morphs.ToArray();
        Tracks = Array.AsReadOnly(_tracks);
        Morphs = Array.AsReadOnly(_morphs);
    }

    /// <summary>
    /// Write the clip at an absolute time over local transforms in <see cref="SkinnedModel.Bones"/> order. Only the
    /// channels in <see cref="Tracks"/> change, so a clip can be laid over another. Start from a copy of the rig's
    /// bones for the pose that <see cref="SkinPose.Sample"/> gives. Looping wraps negative times too. Otherwise
    /// endpoints clamp.
    /// </summary>
    public void Sample(Span<Bone> pose, float seconds, bool loop = true)
    {
        if (pose.Length <= LastBone) throw new ArgumentException("Expected one transform per bone of the rig.", nameof(pose));
        seconds = Wrap(seconds, loop);
        foreach (var track in _tracks) track.Apply(pose, seconds);
    }

    /// <summary>
    /// Write the clip's bones and shape weights at an absolute time. Like the transforms, only the weights of the
    /// channels in <see cref="Morphs"/> change. Start them from <see cref="SkinnedModel.MorphDefaults"/>.
    /// </summary>
    public void Sample(Span<Bone> pose, Span<float> morphs, float seconds, bool loop = true)
    {
        Sample(pose, seconds, loop);
        SampleMorphs(morphs, seconds, loop);
    }

    /// <summary>
    /// Write only the shape weights at an absolute time, in <see cref="SkinnedModel.Morphs"/> order, such as laying
    /// a spoken line over an expression.
    /// </summary>
    public void SampleMorphs(Span<float> morphs, float seconds, bool loop = true)
    {
        if (morphs.Length <= LastMorph) throw new ArgumentException("Expected one weight per shape of the rig.", nameof(morphs));
        seconds = Wrap(seconds, loop);
        foreach (var track in _morphs) morphs[track.Morph] = track.Sample(seconds);
    }

    private float Wrap(float seconds, bool loop)
    {
        if (!float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (loop && Duration > 0)
        {
            seconds %= Duration;
            if (seconds < 0) seconds += Duration;
        }
        return seconds;
    }

    /// <summary>Every key time of the tracks and a regular grid, from zero to the duration.</summary>
    internal float[] KeyTimes(float keysPerSecond)
    {
        if (!(keysPerSecond > 0 && keysPerSecond <= 1000)) throw new ArgumentOutOfRangeException(nameof(keysPerSecond));
        int grid = Math.Max(1, (int)MathF.Ceiling(Duration * keysPerSecond));
        var sorted = _tracks.SelectMany(t => t.Times).Concat(Enumerable.Range(0, grid).Select(i => Duration * i / grid)).Order();
        var times = new List<float> { 0 };
        // Drop near-duplicates. The last key is exactly the duration.
        foreach (float t in sorted)
            if (t - times[^1] > 1e-4f && Duration - t > 1e-4f) times.Add(t);
        if (Duration > 0) times.Add(Duration);
        return [.. times];
    }
}
