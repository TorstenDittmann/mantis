namespace Mantis.Game;

public sealed partial class AudioPlayer
{
    // A sound that started in play, and where its time stood then. Pace counts seconds of the game's slowed time.
    private readonly record struct Heard(string? Key, SpatialSound Sound, int Tick, double Pace, int End)
    {
        // Seconds into the clip at a later tick.
        public double At(int tick, double pace) => Sound.StartOffset
            + (AudioMixer.KeepsSpeed(Sound) ? (tick - Tick) / (double)Game.TicksPerSecond : pace - Pace) * Sound.Pitch;
    }

    private const int MostHeard = 1024;
    private readonly List<Heard> _heard = [];
    private readonly AudioLoops _placed = new();
    // Seconds of slowed time since the run started, for each recent tick, at the tick modulo the length.
    private double[] _paces = [];
    private double _pace;
    private int _run = -1, _tick, _last, _cuts;
    private TimeMode _mode;
    // Going back silenced the voices that are still due at the tick where it ends.
    private bool _resume;

    /// <summary>
    /// Follow a session, once after each <see cref="GameSession.Step"/> or StepCommand that returned true. It does the same
    /// as <see cref="Advance(Game)"/>, and in an <see cref="IRewindableGame"/> also what time does: a rewind is silent apart
    /// from <see cref="IRewindableGame.TimeLoops"/>, and afterwards every loop and every sound that was still playing at that
    /// tick goes on from where it was. A slow replay slows the sound down.
    /// </summary>
    public void Advance(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var game = session.Game;
        if (game is not IRewindableGame rewindable)
        {
            Advance(game);
            return;
        }
        var time = game.TimeControl;
        var settings = game.Audio;
        if (_run != time.Run)
        {
            _heard.Clear();
            int kept = rewindable.Rewinding.Ticks + 2;
            if (_paces.Length != kept) _paces = new double[kept];
            Array.Clear(_paces);
            (_run, _pace, _tick, _cuts, _mode) = (time.Run, 0, game.Tick - 1, time.Cuts, TimeMode.Play);
            (_last, _resume) = (_tick, false);
        }
        settings.Replaying = time.Mode == TimeMode.Replay ? time.Speed : 1;
        _wanted.Clear();
        if (time.Mode is TimeMode.Rewind or TimeMode.Hold)
        {
            if (time.Mode == TimeMode.Rewind && _mode != TimeMode.Rewind)
            {
                StopVoices();
                _resume = true;
            }
            _mode = time.Mode;
            rewindable.TimeLoops(_wanted);
            Retarget(settings, game.Listener, _wanted);
            return;
        }

        bool jumped = _cuts != time.Cuts;
        // A slow replay shows one tick for several host ticks. Its sounds run on by themselves.
        if (!jumped && !_resume && _mode == time.Mode && _tick == game.Tick) return;
        (_mode, _tick, _cuts) = (time.Mode, game.Tick, time.Cuts);
        if (jumped)
        {
            StopVoices();
            AdvanceLoops(settings, game.Listener, _wanted);
        }
        game.Loops(_wanted);
        if (session.Played) Hear(game, settings);
        double pace = _paces[_tick % _paces.Length];
        _placed.Clear();
        for (int i = 0; i < _wanted.Count; i++)
        {
            var (key, sound) = _wanted[i];
            int known = _heard.FindLastIndex(h => h.Key == key && h.Tick <= _tick && _tick < h.End);
            _placed.Add(key, known < 0 ? sound : sound with { StartOffset = (float)Math.Max(0, _heard[known].At(_tick, pace)) });
        }
        Retarget(settings, game.Listener, _placed);
        if (jumped || _resume)
            foreach (var heard in _heard)
            {
                if (heard.Key != null || heard.Tick >= _tick) continue;
                double at = heard.At(_tick, pace);
                if (at < heard.Sound.Clip.Duration) StartOneShot(settings, game.Listener, heard.Sound with { StartOffset = (float)at });
            }
        _resume = false;
        foreach (var item in game.Events)
        {
            if (game.SpatialSoundFor(item) is not { } sound) continue;
            StartOneShot(settings, game.Listener, sound);
            if (session.Played && _heard.Count < MostHeard) _heard.Add(new(null, sound, _tick, pace, int.MaxValue));
        }
    }

    // Note the time and the loops of a new tick, and forget what a rewind undid.
    private void Hear(Game game, AudioMixer settings)
    {
        if (_tick <= _last)
        {
            _heard.RemoveAll(h => h.Tick >= _tick);
            for (int i = 0; i < _heard.Count; i++)
                if (_heard[i].Key != null && _heard[i].End >= _tick) _heard[i] = _heard[i] with { End = int.MaxValue };
            _pace = _paces[(_tick - 1) % _paces.Length];
        }
        _last = _tick;
        _paces[_tick % _paces.Length] = _pace += settings.Speed / Game.TicksPerSecond;
        // Drop what even the longest way back cannot reach.
        int oldest = _tick - _paces.Length;
        if (_tick % 64 == 0 || _heard.Count == MostHeard)
            _heard.RemoveAll(h => h.Key != null ? h.End <= oldest
                : h.Tick <= oldest && h.At(oldest, _paces[(_tick + 1) % _paces.Length]) >= h.Sound.Clip.Duration);
        for (int i = 0; i < _heard.Count; i++)
        {
            var h = _heard[i];
            if (h.Key == null || h.End != int.MaxValue) continue;
            bool on = false;
            for (int n = 0; n < _wanted.Count && !on; n++)
                on = _wanted[n].Key == h.Key && ReferenceEquals(_wanted[n].Sound.Clip, h.Sound.Clip);
            if (!on) _heard[i] = h with { End = _tick };
        }
        for (int n = 0; n < _wanted.Count; n++)
        {
            var (key, sound) = _wanted[n];
            if (_heard.FindIndex(h => h.Key == key && h.End == int.MaxValue) < 0) _heard.Add(new(key, sound, _tick, _pace, int.MaxValue));
        }
    }

    private void StopVoices()
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            if (_voices[i].Order == 0) continue;
            _host.Stop(i);
            _voices[i] = default;
        }
    }
}
