namespace Mantis.Rendering;

/// <summary>
/// Something that plays from <paramref name="Start"/> for <paramref name="Length"/> ticks, such as a
/// <see cref="MotionClip"/>, a sound or an effect. It is active at Start and no longer at <see cref="End"/>.
/// </summary>
public readonly record struct TimelineClip<T>(T Item, int Start, int Length)
{
    /// <summary>Seconds into the item where the clip begins.</summary>
    public float Offset { get; init; }
    /// <summary>Seconds of the item that pass per second of the timeline.</summary>
    public float Speed { get; init; } = 1;
    /// <summary>Repeat the item when it is shorter than the clip. Otherwise it holds its end.</summary>
    public bool Loop { get; init; }
    /// <summary>Ticks over which the weight rises from 0 to 1 after the start.</summary>
    public int FadeIn { get; init; }
    /// <summary>Ticks over which the weight falls from 1 to 0 before the end.</summary>
    public int FadeOut { get; init; }

    /// <summary>The first tick after the clip.</summary>
    public int End => Start + Length;
}

/// <summary>
/// An active clip at one moment. <paramref name="Seconds"/> is the absolute time in the item before any looping,
/// <paramref name="Weight"/> the fade from 0 to 1 and <paramref name="Index"/> the clip's place in its track.
/// </summary>
public readonly record struct TimelineSample<T>(T Item, float Seconds, float Weight, bool Loop, int Index);

/// <summary>
/// Clips of one kind on a cinematic timeline, in ticks from its start. Clips may overlap, and the later one lies over
/// the earlier one. A track is immutable and keeps no position, so sampling any tick in any order gives the same
/// result. Read it through <see cref="TimelinePlayer.Sample{T}"/>. See docs/timeline.md.
/// </summary>
public sealed class TimelineTrack<T>
{
    private readonly TimelineClip<T>[] _clips;
    // Ends can be out of order when clips overlap. Each entry includes the latest end up to that clip.
    private readonly int[]? _latestEnds;

    public TimelineTrack(params TimelineClip<T>[] clips)
    {
        ArgumentNullException.ThrowIfNull(clips);
        _clips = [.. clips];
        if (clips.Length > 16) _latestEnds = new int[clips.Length];
        for (int i = 0; i < _clips.Length; i++)
        {
            var clip = _clips[i];
            if (clip.Item is null) throw new ArgumentException($"Clip {i} has no item.", nameof(clips));
            if (clip.Start < 0 || clip.Length < 1 || clip.Length > int.MaxValue - clip.Start)
                throw new ArgumentException($"Clip {i} needs a start of zero or more and a length of at least one tick.", nameof(clips));
            if (i > 0 && clip.Start < _clips[i - 1].Start)
                throw new ArgumentException($"Clip {i} starts before the clip ahead of it. List clips in order.", nameof(clips));
            if (clip.FadeIn < 0 || clip.FadeOut < 0 || (long)clip.FadeIn + clip.FadeOut > clip.Length)
                throw new ArgumentException($"The fades of clip {i} must fit in its {clip.Length} ticks.", nameof(clips));
            if (!(clip.Offset >= 0 && float.IsFinite(clip.Offset)) || !(clip.Speed > 0 && float.IsFinite(clip.Speed)))
                throw new ArgumentException($"Clip {i} needs a finite offset of zero or more and a positive speed.", nameof(clips));
            End = Math.Max(End, clip.End);
            if (_latestEnds != null) _latestEnds[i] = End;
        }
        Clips = Array.AsReadOnly(_clips);
    }

    public IReadOnlyList<TimelineClip<T>> Clips { get; }
    /// <summary>The tick when the last clip has ended.</summary>
    public int End { get; }

    /// <summary>The clips active at a tick, which may lie between two ticks, in track order.</summary>
    public Active At(double tick)
    {
        int first = 0;
        if (_latestEnds != null)
        {
            int high = _latestEnds.Length;
            while (first < high)
            {
                int middle = first + (high - first) / 2;
                if (_latestEnds[middle] <= tick) first = middle + 1;
                else high = middle;
            }
        }
        return new(_clips, tick, first);
    }

    /// <summary>Enumerates active clips without allocating.</summary>
    public struct Active
    {
        private readonly TimelineClip<T>[]? _clips;
        private readonly double _tick;
        private int _index;

        internal Active(TimelineClip<T>[]? clips, double tick, int first)
        {
            _clips = clips;
            _tick = tick;
            _index = first - 1;
        }

        public readonly Active GetEnumerator() => this;

        public bool MoveNext()
        {
            while (_clips != null && ++_index < _clips.Length)
            {
                if (_clips[_index].Start > _tick) return false;
                if (_tick < _clips[_index].End) return true;
            }
            return false;
        }

        public readonly TimelineSample<T> Current
        {
            get
            {
                var clip = _clips![_index];
                double age = _tick - clip.Start;
                float weight = 1;
                if (age < clip.FadeIn) weight = (float)(age / clip.FadeIn);
                else if (clip.End - _tick < clip.FadeOut) weight = (float)((clip.End - _tick) / clip.FadeOut);
                return new(clip.Item, clip.Offset + (float)(age / Timeline.TicksPerSecond * clip.Speed),
                    CameraDirector.Ease(CameraEase.Smooth, weight), clip.Loop, _index);
            }
        }
    }
}
