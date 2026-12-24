using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>
/// Listens to a whole run without a sound device. It passes every voice on to the mixer that the hosts use, and
/// remembers which clips start over and over, where the mix clips and where nothing sounds.
/// </summary>
internal sealed class PlaytestSound : IAudioHost
{
    private const int Rate = 48_000, FramesPerTick = Rate / Game.TicksPerSecond;
    // A machine gun fires every six ticks. Nothing that is meant starts again within two.
    private const int LoopGap = 5, LoopStarts = 5, ShotGap = 2, ShotStarts = 10;
    private const float Silent = .001f;
    private const int QuietTicks = 20 * Game.TicksPerSecond;

    private sealed class Streak
    {
        public string Name = "";
        public int First, Last, Starts;
        public float Seconds;
        public bool Loop;
    }

    private readonly Game _game;
    private readonly SoundMixer _mixer = new(Rate);
    private readonly AudioPlayer _player;
    private readonly float[] _tick = new float[2 * FramesPerTick];
    private readonly Dictionary<(int Slot, int Frames, int Rate, int Channels), Streak> _running = [];
    private readonly List<Streak> _restarts = [];
    private readonly List<(int From, int To)> _quiet = [];
    private int _clippedTicks, _worstClipped, _worstTick, _firstClipped = -1, _silentSince = -1, _last;
    private float _peak;
    private bool _heard;

    public PlaytestSound(Game game)
    {
        _game = game;
        _player = new(this);
    }

    /// <summary>What the game took to name its sounds in the last tick, without mixing them.</summary>
    public double CallMs { get; private set; }

    public void Advance()
    {
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        _player.Advance(_game);
        CallMs = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _mixer.Mix(_tick);
        Hear(_game.Tick, _tick);
    }

    internal void Hear(int tick, ReadOnlySpan<float> stereo)
    {
        float peak = 0;
        int full = 0;
        foreach (float sample in stereo)
        {
            float level = Math.Abs(sample);
            peak = Math.Max(peak, level);
            // The mixer cuts at one, so a sample exactly there was louder.
            if (level >= 1) full++;
        }
        _peak = Math.Max(_peak, peak);
        _last = tick;
        if (full >= 8)
        {
            _clippedTicks++;
            if (_firstClipped < 0) _firstClipped = tick;
            if (full > _worstClipped) (_worstClipped, _worstTick) = (full, tick);
        }
        if (peak >= Silent)
        {
            if (_silentSince >= 0 && tick - _silentSince >= QuietTicks) _quiet.Add((_silentSince, tick));
            _silentSince = -1;
            _heard = true;
        }
        else if (_silentSince < 0) _silentSince = tick;
    }

    public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
    {
        Started(_game.Tick, loop ? slot : -1, clip);
        return _mixer.Start(slot, clip, loop, mix, offset);
    }

    public bool Update(int slot, VoiceMix mix) => _mixer.Update(slot, mix);
    public void Stop(int slot) => _mixer.Stop(slot);
    public void Configure(AudioMixer settings) => _mixer.Configure(settings);

    // A game that loads its clip on every call hands over a new object each time, so compare what the clip holds.
    private void Started(int tick, int slot, SoundClip clip)
    {
        bool loop = slot >= 0;
        var key = (slot, clip.Frames, clip.Rate, clip.Channels);
        if (_running.TryGetValue(key, out var streak))
        {
            if (tick == streak.Last) return;
            if (tick - streak.Last <= (loop ? LoopGap : ShotGap))
            {
                streak.Last = tick;
                if (++streak.Starts == (loop ? LoopStarts : ShotStarts)) Name(streak, clip);
                return;
            }
            Close(streak);
        }
        _running[key] = new() { First = tick, Last = tick, Starts = 1, Seconds = clip.Duration, Loop = loop };
    }

    private void Name(Streak streak, SoundClip clip)
    {
        bool Same(SoundClip? other) => other != null && other.Frames == clip.Frames && other.Rate == clip.Rate && other.Channels == clip.Channels;
        if (streak.Loop)
        {
            var loops = new AudioLoops();
            _game.Loops(loops);
            for (int i = 0; i < loops.Count; i++)
                if (Same(loops[i].Sound.Clip)) streak.Name = loops[i].Key;
        }
        else
            foreach (var item in _game.Events)
                if (Same(_game.SpatialSoundFor(item)?.Clip)) streak.Name = item.Kind;
    }

    private void Close(Streak streak)
    {
        // A clip that is over before it starts again is only a fast sound.
        double gap = (double)(streak.Last - streak.First) / Math.Max(1, streak.Starts - 1) / Game.TicksPerSecond;
        if (streak.Starts >= (streak.Loop ? LoopStarts : ShotStarts) && streak.Seconds > 2 * gap) _restarts.Add(streak);
    }

    public JsonObject Finish(List<PlaytestFault> faults)
    {
        foreach (var streak in _running.Values) Close(streak);
        _running.Clear();
        foreach (var group in _restarts.GroupBy(r => (r.Name, r.Loop)))
        {
            var worst = group.MaxBy(r => r.Starts)!;
            string what = worst.Loop ? $"The loop \"{worst.Name}\"" : $"The sound of the event \"{worst.Name}\"";
            faults.Add(new("soundRestarts", PlaytestFault.Fault, worst.First,
                $"{what} started {worst.Starts} times between ticks {worst.First} and {worst.Last}, so only its beginning is ever heard, as a buzz.",
                worst.Loop
                    ? "Return the same SoundClip object from Loops on every tick. Load it once and keep it in a field. A new clip under the same key restarts the voice."
                    : "Emit the event once when the sound should begin, not on every tick. For a sound that goes on, use Loops.",
                new()
                {
                    ["sound"] = worst.Name, ["loop"] = worst.Loop, ["starts"] = worst.Starts,
                    ["clipSeconds"] = PlaytestFault.Round(worst.Seconds), ["times"] = group.Count()
                }, worst.Last));
        }
        while (_mixer.TryTakeFault(out var broken))
            if (!faults.Exists(f => f.Code == "soundFails"))
                faults.Add(new("soundFails", PlaytestFault.Fault, null, $"A sound failed to play ({broken.Source}): {broken.Error.Message}",
                    "Check the sound file or effect that the message names.", new() { ["failures"] = _mixer.Faults }));
        if (_clippedTicks >= 3)
            faults.Add(new("soundClips", _clippedTicks >= Game.TicksPerSecond ? PlaytestFault.Fault : PlaytestFault.Warning, _worstTick,
                $"The mix is too loud and gets cut off in {_clippedTicks} ticks, first at tick {_firstClipped}. That sounds like crackling.",
                "Lower the volumes of the sounds that play at that tick, or put a limiter on Audio.Master. See docs/audio.md.",
                new() { ["ticks"] = _clippedTicks, ["firstTick"] = _firstClipped, ["worstTickSamples"] = _worstClipped }));
        if (_silentSince >= 0 && _last - _silentSince >= QuietTicks) _quiet.Add((_silentSince, _last));
        if (!_heard)
            faults.Add(new("noSound", PlaytestFault.Note, null, "The game made no sound during the whole run.",
                "If it should have sound, override SoundFor, SpatialSoundFor or Loops. See docs/audio.md."));
        else if (_quiet.Count > 0)
        {
            var (from, to) = _quiet.MaxBy(q => q.To - q.From);
            faults.Add(new("silence", PlaytestFault.Note, from, $"Nothing sounds for {(to - from) / Game.TicksPerSecond} seconds.",
                "Add a quiet loop such as wind or a room tone, if the silence is not meant.", new() { ["stretches"] = _quiet.Count }, to));
        }
        return new()
        {
            ["clipsStarted"] = _mixer.ClipsStarted, ["loopsStarted"] = _mixer.LoopsStarted, ["peak"] = PlaytestFault.Round(_peak, 3),
            ["clippedTicks"] = _clippedTicks
        };
    }
}
