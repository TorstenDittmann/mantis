namespace Mantis.Rendering;

/// <summary>
/// Something that happens at one tick of a <see cref="Timeline"/>. The game reads cues from
/// <see cref="TimelinePlayer.Cues"/> and acts on them, for example by opening a gate or emitting an event.
/// </summary>
/// <param name="Tick">Ticks after the start of the timeline.</param>
/// <param name="Name">What happens.</param>
/// <param name="Target">What it happens to, or null.</param>
public readonly record struct TimelineCue(int Tick, string Name, string? Target = null)
{
    /// <summary>
    /// The cue only matters to someone watching, such as a footstep. Skipping past it drops it. A cue without this
    /// flag still arrives when it is skipped, once and in order.
    /// </summary>
    public bool Cosmetic { get; init; }
}

/// <summary>
/// The length, cues and skip points of a cutscene, in ticks of 1/60 second from its start. Shots, clips and curves live
/// in <see cref="TimelineShots"/>, <see cref="TimelineTrack{T}"/> and <see cref="TimelineCurve{T}"/> fields beside it.
/// Immutable, so games can share one. A <see cref="TimelinePlayer"/> plays it. See docs/timeline.md.
/// </summary>
public sealed class Timeline
{
    public const int TicksPerSecond = 60;
    private readonly TimelineCue[] _cues;
    private readonly int[] _skipPoints;

    /// <param name="length">Ticks until control returns to the game.</param>
    /// <param name="cues">In order of their ticks. Cues on one tick keep the order given here.</param>
    /// <param name="skipPoints">
    /// Ticks where a skip stops, such as the start of each scene. A skip after the last one goes to the end.
    /// </param>
    public Timeline(int length, IEnumerable<TimelineCue>? cues = null, IEnumerable<int>? skipPoints = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(length, 1);
        Length = length;
        _cues = [.. cues ?? []];
        for (int i = 0; i < _cues.Length; i++)
        {
            if (string.IsNullOrEmpty(_cues[i].Name)) throw new ArgumentException($"Cue {i} has no name.", nameof(cues));
            if (_cues[i].Tick < 0 || _cues[i].Tick > length)
                throw new ArgumentException($"Cue '{_cues[i].Name}' at tick {_cues[i].Tick} lies outside the {length} ticks of the timeline.", nameof(cues));
            if (i > 0 && _cues[i].Tick < _cues[i - 1].Tick)
                throw new ArgumentException($"Cue '{_cues[i].Name}' is earlier than the cue ahead of it. List cues in order.", nameof(cues));
        }
        _skipPoints = [.. skipPoints ?? []];
        for (int i = 0; i < _skipPoints.Length; i++)
            if (_skipPoints[i] < 1 || _skipPoints[i] >= length || i > 0 && _skipPoints[i] <= _skipPoints[i - 1])
                throw new ArgumentException("Expected increasing skip points inside the timeline.", nameof(skipPoints));
        Cues = Array.AsReadOnly(_cues);
        SkipPoints = Array.AsReadOnly(_skipPoints);
    }

    public int Length { get; }
    public IReadOnlyList<TimelineCue> Cues { get; }
    public IReadOnlyList<int> SkipPoints { get; }

    /// <summary>Where a skip from a tick lands: the next skip point, or the end.</summary>
    public int SkipTarget(int tick)
    {
        foreach (int point in _skipPoints)
            if (point > tick) return point;
        return Length;
    }

    internal ReadOnlySpan<TimelineCue> CueSpan => _cues;

    // A seek can land on several cues at once. Find the first of them.
    internal int FirstCueAfter(int tick)
    {
        int low = 0, high = _cues.Length;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (_cues[middle].Tick <= tick) low = middle + 1;
            else high = middle;
        }
        return low;
    }
}
