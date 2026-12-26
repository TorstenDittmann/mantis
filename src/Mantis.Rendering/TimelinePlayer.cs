using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>Where a <see cref="TimelinePlayer"/> stands, for a checkpoint. Save it as plain integers.</summary>
/// <param name="Tick">The tick reached, or -1 before the first <see cref="TimelinePlayer.Advance"/>.</param>
/// <param name="Delivered">The last tick whose cues that matter to the game have been handed out.</param>
/// <param name="Target">Where the next Advance jumps to, or -1.</param>
/// <param name="Paused">Whether the timeline is held.</param>
public readonly record struct TimelinePosition(int Tick, int Delivered, int Target, bool Paused)
{
    /// <summary>How far the picture is behind the tick, from 0 up to but excluding 1. Only slow motion makes it more than 0.</summary>
    public double Lag { get; init; }
}

/// <summary>
/// Plays a <see cref="Rendering.Timeline"/> on the fixed tick, and pauses, seeks and skips it. Keep one in game state:
/// <code>
/// // OnTick
/// if (input == GameInput.Use) cutscene.Skip();
/// cutscene.Advance();
/// foreach (var cue in cutscene.Cues) Handle(cue);
/// if (!cutscene.Playing) MovePlayer(input);
/// camera.Tick(focus);
/// cutscene.Direct(camera, Shots);
/// </code>
/// Requests take effect in the next Advance, so they may come from input, from a cue or from a menu. Everything
/// derives from ticks and those requests, so a replay plays the same cutscene.
/// </summary>
public sealed class TimelinePlayer
{
    private readonly List<TimelineCue> _cues = [];
    private int _nextCue;
    private int _tick, _previous, _delivered = -1, _target = -1;
    // Under a slowed clock the shown moment trails the tick by less than one.
    private double _lag, _previousLag;
    private float _rate = 1;
    // The camera that shows a scripted shot since the last Direct.
    private CameraDirector? _directed;
    // Handover: another timeline or none has taken over since then. Restored: so has another moment.
    private bool _jumped, _handover, _restored;

    /// <summary>The timeline that plays or played last, or null.</summary>
    public Timeline? Timeline { get; private set; }
    /// <summary>
    /// True from <see cref="Play"/> until the end is reached. Withhold control from the player while it is true. On the
    /// tick that reaches the end it is already false.
    /// </summary>
    public bool Playing { get; private set; }
    /// <summary>True on the one tick that reached the end, by playing or by a skip.</summary>
    public bool Ended { get; private set; }
    /// <summary>Hold the timeline where it is. Seeks and skips still work.</summary>
    public bool Paused { get; set; }
    /// <summary>Ticks since the start of the timeline. Stays at the length after the end.</summary>
    public int Tick => Math.Max(0, _tick);
    /// <summary>Whether the last Advance arrived by a seek or a skip instead of playing on.</summary>
    public bool Jumped => _jumped;
    /// <summary>
    /// Increases with every <see cref="Play"/>, seek and skip. Something that runs on its own once started, such as a
    /// voice, has to start again when this changes.
    /// </summary>
    public int Jumps { get; private set; }

    /// <summary>
    /// What the last <see cref="Advance"/> reached, in order. After a jump forward this first lists every skipped cue
    /// that is not cosmetic, so the game ends up in the same state as after watching.
    /// </summary>
    public ReadOnlySpan<TimelineCue> Cues => CollectionsMarshal.AsSpan(_cues);

    /// <summary>Start a timeline from its beginning. The next <see cref="Advance"/> reaches tick 0.</summary>
    public void Play(Timeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        Timeline = timeline;
        Jumps++;
        _tick = _previous = _delivered = _target = -1;
        _nextCue = 0;
        Playing = true;
        Paused = Ended = _jumped = false;
        _handover = true;
        (_lag, _previousLag, _rate) = (0, 0, 1);
        _cues.Clear();
    }

    /// <summary>Drop the timeline without delivering the rest of its cues, for example on a reset.</summary>
    public void Stop()
    {
        Timeline = null;
        _tick = _previous = 0;
        _delivered = _target = -1;
        _handover = true;
        Playing = Paused = Ended = _jumped = false;
        (_lag, _previousLag, _rate) = (0, 0, 1);
        _cues.Clear();
    }

    /// <summary>Jump to the next skip point, or to the end, on the next <see cref="Advance"/>. False when nothing plays.</summary>
    public bool Skip()
    {
        if (!Playing) return false;
        _target = Timeline!.SkipTarget(_tick);
        return true;
    }

    /// <summary>
    /// Jump to a tick on the next <see cref="Advance"/>. A cue that is not cosmetic arrives only once per
    /// <see cref="Play"/>, so going back and playing on does not repeat its effect on the game.
    /// </summary>
    public void Seek(int tick)
    {
        if (!Playing) throw new InvalidOperationException("Only a playing timeline can seek.");
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(tick, Timeline!.Length);
        _target = tick;
    }

    /// <summary>Move on by one tick, or make the requested jump. Call it once in every tick of the game.</summary>
    public void Advance() => Advance(1, 0, 1);

    /// <summary>
    /// Move on with a clock, which may run in slow motion or stand still. Advance the clock first, and call this once in
    /// every tick of the game too. Cues arrive on the clock's whole ticks, and shots, curves and clips move between them.
    /// </summary>
    public void Advance(GameClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        Advance(clock.Ticks, clock.WholeTicks - clock.Time, clock.Rate);
    }

    /// <summary>The clock's speed in the last Advance: 1 at normal speed. Sounds use it to stay in step.</summary>
    public float Rate => _rate;

    private void Advance(int ticks, double lag, float rate)
    {
        _cues.Clear();
        _previous = _tick;
        _previousLag = _lag;
        _jumped = Ended = false;
        if (!Playing) return;
        if (_target >= 0)
        {
            _jumped = true;
            Jumps++;
            _tick = _target;
            _target = -1;
            _lag = 0;
        }
        else if (Paused) return;
        else
        {
            // Nothing has been shown before the first tick, so there is nothing to trail behind.
            _tick = Math.Min(Timeline!.Length, _tick + ticks);
            _lag = _tick <= 0 ? 0 : _tick == _previous ? Math.Min(_lag, lag) : lag;
            _rate = rate;
            if (_tick == _previous) return;
        }

        // Advancing or skipping visits only newly reached cues. Landing on the same tick or going
        // back can replay cosmetic cues there, even if gameplay already reached a later tick.
        if (_jumped && _tick <= _previous) _nextCue = Timeline!.FirstCueAfter(_tick - 1);
        var cues = Timeline!.CueSpan;
        while (_nextCue < cues.Length && cues[_nextCue].Tick <= _tick)
        {
            var cue = cues[_nextCue++];
            if (cue.Cosmetic ? !_jumped || cue.Tick == _tick : cue.Tick > _delivered) _cues.Add(cue);
        }
        _delivered = Math.Max(_delivered, _tick);
        if (_tick < Timeline.Length) return;
        Playing = Paused = false;
        Ended = true;
    }

    /// <summary>
    /// The timeline's moment part of the way from the previous tick of the game to the last one, for an interpolated
    /// Draw. A jump and a pause do not blend.
    /// </summary>
    public double At(float blend)
    {
        double to = Tick - _lag, from = _previous - _previousLag;
        return _jumped || from >= to || _previous < 0 ? to : from + (to - from) * Math.Clamp(blend, 0, 1);
    }

    /// <summary>The active clips of a track at the last tick, or part of the way to it. None unless the timeline plays.</summary>
    public TimelineTrack<T>.Active Sample<T>(TimelineTrack<T> track, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(track);
        return Playing && _tick >= 0 ? track.At(At(blend)) : default;
    }

    /// <summary>
    /// Put the shots on screen through the game's camera. Call it on every tick, after the director's own
    /// <see cref="CameraDirector.Tick"/>, which keeps the live camera ready to take over. A cut, a seek or a skip starts
    /// a new <see cref="CameraDirector.Shot"/>. Outside the timeline this leaves the live camera alone.
    /// </summary>
    public void Direct(CameraDirector camera, TimelineShots shots)
    {
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(shots);
        bool directs = Playing && _tick >= 0 && shots.Directs(_tick), did = ReferenceEquals(_directed, camera);
        // An end without a live shot leaves the timeline's camera abruptly, which is a cut too.
        bool cut = did && (_handover || !directs && !ReturnedLive(shots))
            || (directs || did) && (_restored || _jumped || shots.CutsBetween(_previous, _tick));
        if (directs || cut) camera.Show(directs ? shots.At(Shown(shots), camera.Pose) : camera.Pose, cut);
        _directed = directs ? camera : null;
        _handover = _restored = false;
    }

    // A new shot begins on its tick, even while the shown moment still trails behind it.
    private double Shown(TimelineShots shots) => _lag == 0 ? _tick : Math.Max(_tick - _lag, shots.Shots[shots.IndexAt(_tick)].Start);

    private bool ReturnedLive(TimelineShots shots)
    {
        int index = shots.IndexAt(_tick);
        return index >= 0 && shots.Shots[index] is { Camera: null } live && _tick >= live.Start + live.Blend;
    }

    /// <summary>The position to save in a checkpoint after a tick.</summary>
    public TimelinePosition Capture() => new(_tick, _delivered, _target, Paused) { Lag = _lag };

    /// <summary>
    /// Continue a timeline from a saved position. Cues of that tick were handled before the checkpoint and do not
    /// return. Pass null for a player that had none.
    /// </summary>
    public void Restore(Timeline? timeline, TimelinePosition position)
    {
        Stop();
        // The camera shows another moment, so the next shot must not blend from it.
        _restored = true;
        if (timeline is null) return;
        int length = timeline.Length;
        if (position.Tick < -1 || position.Tick > length || position.Delivered < position.Tick || position.Delivered > length
            || position.Target < -1 || position.Target > length || !(position.Lag is >= 0 and < 1))
            throw new ArgumentOutOfRangeException(nameof(position), $"{position} does not fit a timeline of {length} ticks.");
        Timeline = timeline;
        (_tick, _delivered, _target, Paused) = position;
        _nextCue = timeline.FirstCueAfter(_tick);
        _previous = _tick;
        _previousLag = _lag = position.Lag;
        Playing = _tick < length;
    }
}
