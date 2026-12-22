using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A value at a tick. <paramref name="Ease"/> shapes the way from this key to the next one.</summary>
public readonly record struct TimelineKey<T>(int Tick, T Value, CameraEase Ease = CameraEase.Smooth)
{
    /// <summary>Keep the value until the next key and then jump to it.</summary>
    public bool Hold { get; init; }
}

/// <summary>
/// A value that changes over a cinematic timeline: light, fog, a title's opacity, a door's angle, a character's mark or
/// a camera move. Holds the first key before it and the last key after it. Immutable, so any tick samples the same
/// value in any order. Create one with <see cref="TimelineCurve"/>.
/// </summary>
public sealed class TimelineCurve<T> where T : struct
{
    private readonly TimelineKey<T>[] _keys;
    private readonly Func<T, T, float, T> _blend;

    /// <summary>A curve of any type. <paramref name="blend"/> returns the value part of the way from the first to the second.</summary>
    public TimelineCurve(Func<T, T, float, T> blend, params TimelineKey<T>[] keys)
    {
        ArgumentNullException.ThrowIfNull(blend);
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Length == 0) throw new ArgumentException("Expected at least one key.", nameof(keys));
        for (int i = 0; i < keys.Length; i++)
        {
            if (keys[i].Tick < 0 || i > 0 && keys[i].Tick <= keys[i - 1].Tick)
                throw new ArgumentException("Expected keys at nonnegative, increasing ticks.", nameof(keys));
            if (!Enum.IsDefined(keys[i].Ease)) throw new ArgumentException($"Key {i} has an unknown ease.", nameof(keys));
        }
        _blend = blend;
        _keys = [.. keys];
        Keys = Array.AsReadOnly(_keys);
    }

    public IReadOnlyList<TimelineKey<T>> Keys { get; }

    /// <summary>The value at a tick, which may lie between two ticks.</summary>
    public T At(double tick)
    {
        if (double.IsNaN(tick)) throw new ArgumentOutOfRangeException(nameof(tick));
        if (tick <= _keys[0].Tick) return _keys[0].Value;
        if (tick >= _keys[^1].Tick) return _keys[^1].Value;
        int lo = 0, hi = _keys.Length - 1;
        while (hi - lo > 1)
        {
            int mid = lo + (hi - lo) / 2;
            if (tick < _keys[mid].Tick) hi = mid;
            else lo = mid;
        }
        var from = _keys[lo];
        var to = _keys[hi];
        if (from.Hold || tick == from.Tick) return from.Value;
        return _blend(from.Value, to.Value, CameraDirector.Ease(from.Ease, (float)((tick - from.Tick) / (to.Tick - from.Tick))));
    }
}

/// <summary>Curves for the common value types.</summary>
public static class TimelineCurve
{
    public static TimelineCurve<float> Of(params TimelineKey<float>[] keys) => new(float.Lerp, keys);
    public static TimelineCurve<Vector2> Of(params TimelineKey<Vector2>[] keys) => new(Vector2.Lerp, keys);
    public static TimelineCurve<Vector3> Of(params TimelineKey<Vector3>[] keys) => new(Vector3.Lerp, keys);
    public static TimelineCurve<Vector4> Of(params TimelineKey<Vector4>[] keys) => new(Vector4.Lerp, keys);
    /// <summary>A place and direction, such as a character's marks. Turns take the shorter arc.</summary>
    public static TimelineCurve<JointPose> Of(params TimelineKey<JointPose>[] keys) => new(JointPose.Lerp, keys);
    /// <summary>A camera move. The eye and the target each travel in a straight line between keys.</summary>
    public static TimelineCurve<CameraPose> Of(params TimelineKey<CameraPose>[] keys) => new(CameraPose.Lerp, keys);
}
