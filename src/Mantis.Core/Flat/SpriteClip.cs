namespace Mantis.Core;

public enum ClipDirection { Forward, Reverse, PingPong, PingPongReverse }

/// <summary>One picture of a clip: which picture of the sheet, how long it shows, and the events that happen when it appears.</summary>
public readonly record struct ClipFrame(int Picture, int Milliseconds, params string[] Events);

/// <summary>
/// A named animation made of pictures, without the image, so a headless run can play it. Assets.Sheet reads clips from the
/// tags of an Aseprite file.
/// </summary>
public sealed class SpriteClip
{
    private readonly ClipFrame[] _frames;

    /// <param name="name">What code calls the clip.</param>
    /// <param name="frames">The pictures in the order of the file.</param>
    /// <param name="direction">In which order they show.</param>
    /// <param name="repeat">How many times the clip plays, or 0 to go on forever.</param>
    public SpriteClip(string name, IEnumerable<ClipFrame> frames, ClipDirection direction = ClipDirection.Forward, int repeat = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentOutOfRangeException.ThrowIfNegative(repeat);
        if (!Enum.IsDefined(direction)) throw new ArgumentOutOfRangeException(nameof(direction));
        var given = frames.Select(f => f with { Events = f.Events ?? [] }).ToList();
        if (given.Count == 0) throw new ArgumentException($"Clip '{name}' has no pictures.", nameof(frames));
        foreach (var frame in given)
            if (frame.Picture < 0 || frame.Milliseconds is < 1 or > 600_000) throw new ArgumentOutOfRangeException(nameof(frames), $"Clip '{name}': a picture shows for 1 to 600,000 ms.");
        (Name, Direction, Repeat) = (name, direction, repeat);
        // Aseprite counts one way of a ping-pong as one repeat, and the picture at the turn shows once.
        bool pong = direction is ClipDirection.PingPong or ClipDirection.PingPongReverse;
        if (direction is ClipDirection.Reverse or ClipDirection.PingPongReverse) given.Reverse();
        var way = given.ToArray();
        if (pong && way.Length > 1)
        {
            var back = way.Reverse().Skip(1).ToArray();
            if (repeat == 0) given.AddRange(back.SkipLast(1));
            else
                for (int i = 1; i < repeat; i++) given.AddRange(i % 2 == 1 ? back : way.Skip(1));
            Plays = repeat == 0 ? 0 : 1;
        }
        else Plays = repeat;
        _frames = [.. given];
        foreach (var frame in _frames) Milliseconds += frame.Milliseconds;
    }

    public string Name { get; }
    public ClipDirection Direction { get; }
    public int Repeat { get; }
    /// <summary>The pictures in the order they show, once through.</summary>
    public ReadOnlySpan<ClipFrame> Frames => _frames;
    /// <summary>How often <see cref="Frames"/> plays, or 0 for forever.</summary>
    internal int Plays { get; }
    /// <summary>The length of <see cref="Frames"/>.</summary>
    public long Milliseconds { get; }
}

/// <summary>Where a <see cref="SpritePlayer"/> is, for saves and replays.</summary>
public readonly record struct SpritePlayerState(string? Clip, int Index, long Time, int Played, bool Finished, bool Started);

/// <summary>
/// Plays the clips of a sheet in ticks. It counts in whole units, so it never drifts and replays exactly. Events that ran in the
/// latest step are in <see cref="Events"/>, such as "step" for a sound or "hit" for the picture where a sword lands.
/// </summary>
public sealed class SpritePlayer
{
    // A tick is 50 units and a millisecond 3, because 60 ticks make a second.
    private const int TickUnits = 50, MillisecondUnits = 3;
    private readonly IReadOnlyDictionary<string, SpriteClip> _clips;
    private readonly List<string> _events = [];
    private int _index, _played;
    private long _time;
    private bool _started;

    public SpritePlayer(IReadOnlyDictionary<string, SpriteClip> clips)
    {
        ArgumentNullException.ThrowIfNull(clips);
        _clips = clips;
    }

    public SpriteClip? Clip { get; private set; }
    /// <summary>Whether a clip with a number of repeats has shown its last picture for its whole time. The picture stays.</summary>
    public bool Finished { get; private set; }
    /// <summary>The picture of the sheet to draw.</summary>
    public int Picture => Clip == null ? 0 : Clip.Frames[_index].Picture;
    /// <summary>What happened in the latest step, in order.</summary>
    public IReadOnlyList<string> Events => _events;

    public bool Happened(string name) => _events.Contains(name);

    /// <summary>
    /// Show a clip. One that already plays goes on, so this can run every tick, unless <paramref name="restart"/> is set.
    /// </summary>
    public void Play(string clip, bool restart = false)
    {
        if (!_clips.TryGetValue(clip, out var found))
            throw new KeyNotFoundException($"There is no clip '{clip}'. The sheet has: {string.Join(", ", _clips.Keys.Order(StringComparer.Ordinal))}.");
        if (found == Clip && !restart) return;
        (Clip, _index, _time, _played, Finished, _started) = (found, 0, 0, 0, false, false);
    }

    /// <summary>Advance by one tick, or by less or more of one with a speed such as 0.5.</summary>
    public void Step(float speed = 1)
    {
        if (!(speed >= 0) || speed > 64) throw new ArgumentOutOfRangeException(nameof(speed), "Expected 0 to 64.");
        _events.Clear();
        if (Clip == null || Finished) return;
        // The first picture appears with the first step after Play.
        if (!_started)
        {
            _started = true;
            _events.AddRange(Clip.Frames[_index].Events);
        }
        else _time += (long)(TickUnits * 1024 * speed);
        while (true)
        {
            long length = (long)Clip.Frames[_index].Milliseconds * MillisecondUnits * 1024;
            if (_time < length) return;
            if (_index + 1 == Clip.Frames.Length && Clip.Plays != 0 && ++_played >= Clip.Plays)
            {
                Finished = true;
                return;
            }
            _time -= length;
            _index = (_index + 1) % Clip.Frames.Length;
            _events.AddRange(Clip.Frames[_index].Events);
        }
    }

    public SpritePlayerState State
    {
        get => new(Clip?.Name, _index, _time, _played, Finished, _started);
        set
        {
            Clip = value.Clip == null ? null : _clips[value.Clip];
            if (Clip != null && (uint)value.Index >= (uint)Clip.Frames.Length) throw new ArgumentOutOfRangeException(nameof(value));
            (_index, _time, _played, Finished, _started) = (value.Index, value.Time, value.Played, value.Finished, value.Started);
            _events.Clear();
        }
    }
}
