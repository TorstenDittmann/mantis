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
        if (times.Length == 0 || times.LongLength * (cubic ? 3 : 1) != values.Length)
            throw new ArgumentException("Expected one value per key or three per cubic key.", nameof(values));
        for (int i = 0; i < times.Length; i++)
            if (!float.IsFinite(times[i]) || times[i] < 0 || i > 0 && times[i] <= times[i - 1])
                throw new ArgumentException("Key times must be finite, nonnegative and strictly increasing.", nameof(times));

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
        int lo = 0, hi = _times.Length - 1;
        while (hi - lo > 1)
        {
            int mid = lo + (hi - lo) / 2;
            if (time < _times[mid]) hi = mid;
            else lo = mid;
        }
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

/// <summary>Immutable channels that share a clock. Short channels hold their final key.</summary>
public sealed class MotionClip
{
    private readonly BoneTrack[] _tracks;
    public string Name { get; }
    public float Duration { get; }
    /// <summary>Ground travel taken out of the tracks by <see cref="RootMotion.Extract"/>, or null.</summary>
    public RootMotion? Root { get; internal init; }
    internal int LastBone { get; }
    /// <summary>The clip's channels, at most one per bone and path. Bones without a channel are not animated.</summary>
    public IReadOnlyList<BoneTrack> Tracks { get; }

    public MotionClip(string name, BoneTrack[] tracks)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(tracks);
        if (tracks.Length == 0) throw new ArgumentException("Expected at least one channel.", nameof(tracks));
        var channels = new HashSet<(int, TrackPath)>();
        foreach (var track in tracks)
        {
            if (track == null || !channels.Add((track.Bone, track.Path)))
                throw new ArgumentException("Expected one channel per animated bone and path.", nameof(tracks));
            Duration = MathF.Max(Duration, track.End);
            LastBone = Math.Max(LastBone, track.Bone);
        }
        Name = name;
        _tracks = tracks.ToArray();
        Tracks = Array.AsReadOnly(_tracks);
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
        if (!float.IsFinite(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (loop && Duration > 0)
        {
            seconds %= Duration;
            if (seconds < 0) seconds += Duration;
        }
        foreach (var track in _tracks) track.Apply(pose, seconds);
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
