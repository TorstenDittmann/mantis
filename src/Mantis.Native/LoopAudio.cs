using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Native;

/// <summary>
/// Sound for a game that owns its main loop, without implementing <see cref="Game"/>. During each tick the game
/// sets <see cref="Listener"/>, calls <see cref="Play"/> for one-shots and fills <see cref="Loops"/> with the
/// loops that should be audible, then calls <see cref="EndTick"/>. The same <see cref="AudioPlayer"/> as the
/// generated hosts places, filters, prioritises and steals voices, and <see cref="NativeAudio"/> opens the device
/// on the first voice and hands commands to its callback under the device's lock. A <see cref="LoopHost"/>
/// creates one as <see cref="LoopHost.Audio"/>. Headless audio never opens a device or decodes a clip.
/// Use it on the thread that runs the loop.
/// </summary>
public sealed class LoopAudio : IDisposable
{
    private readonly NativeAudio? _device;
    private readonly VirtualVoices? _voices;
    private readonly AudioPlayer _player;
    private readonly List<SpatialSound> _sounds = [];
    private readonly string? _tracePath;
    private bool _muted, _held, _disposed;
    private long _ticks;
    private int _rumbles;
    internal Func<Rumble, bool>? RumbleTarget;

    /// <summary>
    /// Audio for <paramref name="options"/>' tick rate. Headless audio, such as for a dedicated server, a test or
    /// an offscreen capture, runs every command against a model of the voices that reads only clip headers.
    /// <see cref="LoopOptions.Mute"/>, <see cref="LoopOptions.RecordAudio"/> and <see cref="LoopOptions.AudioTrace"/>
    /// apply here.
    /// </summary>
    public LoopAudio(LoopOptions options, bool headless = false)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        if (headless && options.RecordAudio != null)
            throw new ArgumentException("Headless audio mixes nothing to record. Drop --record-audio or open a window.");
        Headless = headless;
        TicksPerSecond = options.TicksPerSecond;
        _tracePath = options.AudioTrace;
        if (!headless) _device = new NativeAudio();
        // Headless runs and traces answer from a model clocked by ticks, so the same calls give the same
        // commands whether a device plays them or not.
        if (headless || _tracePath != null) _voices = new VirtualVoices(_device, _tracePath != null);
        _player = new AudioPlayer(_voices ?? (IAudioHost)_device!);
        try
        {
            if (options.RecordAudio != null) Record(options.RecordAudio);
            Muted = options.Mute;
        }
        catch
        {
            _device?.Dispose();
            throw;
        }
    }

    public bool Headless { get; }
    public int TicksPerSecond { get; }

    /// <summary>Buses, effects, group volumes, the voice limit and the speed of sound. Change it at any time.</summary>
    public AudioMixer Mixer { get; } = new();

    /// <summary>Where the game hears from. Set it each tick before <see cref="EndTick"/>.</summary>
    public AudioListener Listener { get; set; } = new(Vector3.Zero, Vector3.UnitX);

    /// <summary>
    /// The loops that should be audible after this tick, keyed by stable names, as for <see cref="Game.Loops"/>.
    /// Fill it every tick. <see cref="EndTick"/> keeps the voices of the keys it holds, stops the rest and clears it.
    /// </summary>
    public AudioLoops Loops { get; } = new();

    /// <summary>One-shots that replaced a playing voice.</summary>
    public int Stolen => _player.Stolen;
    /// <summary>One-shots rejected by an emitter cap or by the global voice limit.</summary>
    public int Dropped => _player.Dropped;
    /// <summary>One-shots rejected by an emitter cap, included in Dropped.</summary>
    public int EmitterDrops => _player.EmitterDrops;
    /// <summary>The audio driver once a voice opened the device, such as pulseaudio or dummy. Null headless or without a device.</summary>
    public string? Driver => _device?.Driver;
    /// <summary>Errors that silenced a voice, bypassed an effect or stopped a recording instead of ending the game.</summary>
    public int Faults => _device?.Faults ?? 0;
    internal NativeAudio? Device => _device;
    /// <summary>The device's mixing rate. Zero headless.</summary>
    public int SampleRate => _device?.SampleRate ?? 0;

    /// <summary>
    /// Silence every voice and refuse new ones. Loops come back on the first tick after unmuting, from their start
    /// offset. One-shots played while muted are lost, as in the generated hosts.
    /// </summary>
    public bool Muted
    {
        get => _muted;
        set
        {
            if (_muted == value) return;
            _muted = value;
            if (_device != null && _device.Muted != value) _device.ToggleMute();
            _voices?.SetMuted(value);
        }
    }

    public void ToggleMute() => Muted = !Muted;

    /// <summary>Queue a one-shot for this tick. It starts at <see cref="EndTick"/>, in the order played.</summary>
    public void Play(SpatialSound sound)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(sound.Clip);
        _sounds.Add(sound);
    }

    /// <summary>
    /// Rumble the gamepad the player used last. Returns false headless, without a pad or when the pad has no motors.
    /// Traced runs record each request.
    /// </summary>
    public bool Rumble(Rumble rumble)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!(rumble.Strong is >= 0 and <= 1 && rumble.Weak is >= 0 and <= 1 && rumble.Milliseconds >= 0))
            throw new ArgumentOutOfRangeException(nameof(rumble), "Use intensities from 0 to 1 and a duration that is not negative.");
        _rumbles++;
        _voices?.Rumble(rumble);
        return RumbleTarget?.Invoke(rumble) ?? false;
    }

    /// <summary>
    /// Finish a tick: retarget playing voices to <see cref="Listener"/>, keep exactly the keys in <see cref="Loops"/>
    /// and start the queued one-shots. Then clear both for the next tick. Call it once after each simulated tick.
    /// </summary>
    public void EndTick()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _voices?.Advance(1.0 / TicksPerSecond);
        try
        {
            _player.Advance(Mixer, Listener, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_sounds), Loops);
        }
        finally
        {
            _sounds.Clear();
            Loops.Clear();
        }
        _held = false;
        _ticks++;
    }

    /// <summary>
    /// Fade out every loop while the game holds a tick, such as when paused or on a finished round. The next
    /// <see cref="EndTick"/> starts the loops it names again. One-shots play out. Call it each frame the hold lasts.
    /// Drops anything queued for the held tick.
    /// </summary>
    public void Hold()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sounds.Clear();
        Loops.Clear();
        if (_held) return;
        _held = true;
        _device?.HoldLoops();
        _voices?.HoldLoops();
    }

    /// <summary>Silence every voice and effect tail at once, such as after a seek, a respawn or a level change.</summary>
    public void Stop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _sounds.Clear();
        Loops.Clear();
        _device?.Stop();
        _voices?.Stop();
    }

    /// <summary>Write everything the device plays from now on to a new 32-bit float stereo WAV file.</summary>
    public void Record(string path)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_device == null) throw new InvalidOperationException("Headless audio mixes nothing to record.");
        _device.Record(path);
    }

    public void StopRecording() => _device?.StopRecording();

    /// <summary>Counters for receipts and tests. A traced run adds a hash of every voice command.</summary>
    public JsonObject Report()
    {
        var report = new JsonObject
        {
            ["headless"] = Headless, ["driver"] = Driver, ["sampleRate"] = SampleRate, ["muted"] = Muted, ["ticks"] = _ticks,
            ["clipsQueued"] = _device?.ClipsQueued ?? 0, ["loopsStarted"] = _device?.LoopsStarted ?? 0,
            ["underruns"] = _device?.Underruns ?? 0, ["faults"] = Faults,
            ["stolen"] = Stolen, ["dropped"] = Dropped, ["rumbles"] = _rumbles
        };
        if (_voices is { Logging: true } voices)
        {
            report["commands"] = voices.Commands;
            report["commandHash"] = voices.CommandHash.ToString("x16", CultureInfo.InvariantCulture);
            report["starts"] = voices.Starts;
            report["loopStarts"] = voices.LoopStarts;
            report["decoded"] = voices.Decoded;
        }
        return report;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_tracePath != null && _voices != null)
        {
            var trace = Report();
            trace["log"] = _voices.Log.DeepClone();
            File.WriteAllText(_tracePath, trace.ToJsonString() + Environment.NewLine);
        }
        _device?.Dispose();
    }
}

/// <summary>
/// Follows voices by their clip lengths and the tick clock instead of a device, and forwards each command to
/// the device when there is one. A one-shot ends once its frames have played at its pitch. It never reads
/// samples, so headless runs never decode. With logging it records each start, stop and hold and hashes every
/// command, rounded, so a headless and a windowed run of the same input can be compared.
/// </summary>
internal sealed class VirtualVoices(IAudioHost? device, bool logging) : IAudioHost
{
    private record struct Voice(bool Active, bool Loop, double Remaining, float Pitch, int Frames);
    private readonly Voice[] _voices = new Voice[AudioPlayer.SlotCount];
    private bool _muted;
    private ulong _hash = 14695981039346656037;

    public bool Logging => logging;
    public JsonArray Log { get; } = [];
    public int Commands { get; private set; }
    public int Starts { get; private set; }
    public int LoopStarts { get; private set; }
    /// <summary>Clips whose samples are in memory, which headless runs keep at zero.</summary>
    public int Decoded => _decoded.Count(clip => clip.IsDecoded);
    public ulong CommandHash => _hash;
    private readonly HashSet<SoundClip> _decoded = new(ReferenceEqualityComparer.Instance);

    public void SetMuted(bool muted)
    {
        _muted = muted;
        if (muted) Clear("mute");
        else Note("unmute");
    }

    public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
    {
        if (_muted || (uint)slot >= (uint)_voices.Length) return false;
        device?.Start(slot, clip, loop, mix, offset);
        _voices[slot] = new(true, loop, (double)(clip.Frames - offset) / clip.Rate, mix.Pitch, clip.Frames);
        if (logging)
        {
            _decoded.Add(clip);
            Starts++;
            if (loop) LoopStarts++;
            Mix("start", slot, mix, clip.Frames, clip.Rate, offset, loop ? 1 : 0);
            Log.Add((JsonNode)new JsonArray("start", slot, clip.Frames, clip.Rate, loop, offset, R(mix.Left), R(mix.Right),
                R(mix.Pitch), mix.Bus, R(mix.Cutoff)));
        }
        return true;
    }

    public bool Update(int slot, VoiceMix mix)
    {
        if ((uint)slot >= (uint)_voices.Length || !_voices[slot].Active) return false;
        device?.Update(slot, mix);
        _voices[slot].Pitch = mix.Pitch;
        if (logging) Mix("update", slot, mix);
        return true;
    }

    public void Stop(int slot)
    {
        device?.Stop(slot);
        if ((uint)slot >= (uint)_voices.Length || !_voices[slot].Active) return;
        if (logging)
        {
            Mix("stop", slot, default);
            Log.Add((JsonNode)new JsonArray("stop", slot, _voices[slot].Frames));
        }
        _voices[slot] = default;
    }

    public void Configure(AudioMixer settings) => device?.Configure(settings);

    /// <summary>Let a tick of time pass: one-shots that reach their end are over.</summary>
    public void Advance(double seconds)
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            ref var voice = ref _voices[i];
            if (!voice.Active || voice.Loop) continue;
            voice.Remaining -= seconds * voice.Pitch;
            if (voice.Remaining <= 0) voice = default;
        }
    }

    public void HoldLoops()
    {
        for (int i = 0; i < _voices.Length; i++)
            if (_voices[i] is { Active: true, Loop: true }) _voices[i] = default;
        Note("hold");
    }

    public void Stop() => Clear("stop all");

    public void Rumble(Rumble rumble)
    {
        if (!logging) return;
        Hash($"rumble {R(rumble.Strong)} {R(rumble.Weak)} {rumble.Milliseconds}");
        Log.Add((JsonNode)new JsonArray("rumble", R(rumble.Strong), R(rumble.Weak), rumble.Milliseconds));
    }

    private void Clear(string reason)
    {
        Array.Clear(_voices);
        Note(reason);
    }

    private void Note(string what)
    {
        if (!logging) return;
        Hash(what);
        Log.Add((JsonNode)new JsonArray(what));
    }

    private void Mix(string what, int slot, VoiceMix mix, params int[] extra)
    {
        Commands++;
        Hash(string.Create(CultureInfo.InvariantCulture,
            $"{what} {slot} {R(mix.Left)} {R(mix.Right)} {R(mix.Pitch)} {mix.Bus} {R(mix.Cutoff)} {string.Join(' ', extra)}"));
    }

    private void Hash(string text)
    {
        foreach (char c in text) _hash = (_hash ^ c) * 1099511628211;
        _hash = (_hash ^ '\n') * 1099511628211;
    }

    private static double R(float value) => Math.Round(value, 3);
}
