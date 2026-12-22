namespace Mantis.Rendering;

/// <summary>
/// One camera shot from <paramref name="Start"/> until the next shot. <paramref name="Camera"/> returns the pose at a
/// timeline tick, which may lie between two ticks. Null means the game's own live camera. The function must depend on
/// the tick alone, so that a seek shows the same frame.
/// </summary>
public sealed record TimelineShot(int Start, Func<double, CameraPose>? Camera)
{
    /// <summary>Ticks to move here from the previous shot, which keeps running meanwhile. Zero cuts.</summary>
    public int Blend { get; init; }
    public CameraEase Ease { get; init; } = CameraEase.Smooth;

    /// <summary>A camera that stands still.</summary>
    public static TimelineShot Still(int start, CameraPose pose) => new(start, _ => pose);

    /// <summary>A camera that moves along keys. Their ticks count from the start of the timeline.</summary>
    public static TimelineShot Move(int start, params TimelineKey<CameraPose>[] keys) => new(start, TimelineCurve.Of(keys).At);

    /// <summary>Return to the game's own camera, moving there over <paramref name="blend"/> ticks or cutting.</summary>
    public static TimelineShot Live(int start, int blend = 0) => new(start, null) { Blend = blend };
}

/// <summary>
/// The camera work of a cinematic timeline. The live camera shows before the first shot and after the timeline.
/// <see cref="TimelinePlayer.Direct"/> puts it on screen.
/// </summary>
public sealed class TimelineShots
{
    private static readonly TimelineShot Gameplay = TimelineShot.Live(0);
    private readonly TimelineShot[] _shots;

    public TimelineShots(params TimelineShot[] shots)
    {
        ArgumentNullException.ThrowIfNull(shots);
        _shots = [.. shots];
        for (int i = 0; i < _shots.Length; i++)
        {
            var shot = _shots[i] ?? throw new ArgumentException($"Shot {i} is null.", nameof(shots));
            if (shot.Start < 0 || i > 0 && shot.Start <= _shots[i - 1].Start)
                throw new ArgumentException("Expected shots at nonnegative, increasing ticks.", nameof(shots));
            if (shot.Blend < 0 || !Enum.IsDefined(shot.Ease))
                throw new ArgumentException($"Shot {i} needs a blend of zero or more ticks and a known ease.", nameof(shots));
            if (i > 0 && shot.Start < (long)_shots[i - 1].Start + _shots[i - 1].Blend)
                throw new ArgumentException($"Shot {i} starts before the blend into the shot ahead of it has finished.", nameof(shots));
        }
        Shots = Array.AsReadOnly(_shots);
    }

    public IReadOnlyList<TimelineShot> Shots { get; }

    /// <summary>The shot at a tick, or -1 before the first one.</summary>
    public int IndexAt(double tick)
    {
        int index = _shots.Length - 1;
        while (index >= 0 && _shots[index].Start > tick) index--;
        return index;
    }

    /// <summary>The camera at a tick, given the pose of the game's live camera at the same moment.</summary>
    public CameraPose At(double tick, CameraPose live)
    {
        int index = IndexAt(tick);
        if (index < 0) return live;
        var shot = _shots[index];
        var pose = shot.Camera?.Invoke(tick) ?? live;
        double age = tick - shot.Start;
        if (age >= shot.Blend) return pose;
        var from = (index > 0 ? _shots[index - 1] : Gameplay).Camera?.Invoke(tick) ?? live;
        return CameraDirector.Mix(from, pose, CameraDirector.Ease(shot.Ease, (float)(age / shot.Blend)));
    }

    /// <summary>Whether a shot that cuts starts after <paramref name="from"/> and no later than <paramref name="to"/>.</summary>
    internal bool CutsBetween(int from, int to)
    {
        for (int i = 0; i < _shots.Length; i++)
            if (_shots[i].Blend == 0 && _shots[i].Start > from && _shots[i].Start <= to
                // Live to live is not a change of camera.
                && (_shots[i].Camera != null || i > 0 && _shots[i - 1].Camera != null)) return true;
        return false;
    }

    /// <summary>Whether the timeline controls any part of the camera at a tick.</summary>
    internal bool Directs(int tick)
    {
        int index = IndexAt(tick);
        if (index < 0) return false;
        return _shots[index].Camera != null
            || index > 0 && _shots[index - 1].Camera != null && tick < _shots[index].Start + _shots[index].Blend;
    }
}
