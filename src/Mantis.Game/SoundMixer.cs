using System.Buffers.Binary;

namespace Mantis.Game;

/// <summary>
/// What <see cref="AudioPlayer"/> drives: voices in numbered slots and the bus layout. The shared
/// <see cref="SoundMixer"/> implements it, so desktop and browser hosts produce the same samples.
/// </summary>
public interface IAudioHost
{
    /// <summary>Replace the voice in slot. Offset is a frame inside the clip. Return false if it cannot play.</summary>
    bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset);
    /// <summary>Retarget a playing voice. Return false when the slot has finished or stopped.</summary>
    bool Update(int slot, VoiceMix mix);
    /// <summary>Fade a voice out over the next block and free its slot.</summary>
    void Stop(int slot);
    /// <summary>Copy the buses and their effect settings.</summary>
    void Configure(AudioMixer settings);
}

/// <summary>An error the mixer survived: what was silenced and why.</summary>
public readonly record struct AudioFault(string Source, Exception Error);

/// <summary>
/// Mixes voices to interleaved stereo at a fixed output rate, such as the device's 44.1 or 48 kHz.
/// Each voice resamples its clip with cubic interpolation, ramps gain, pitch and its low-pass
/// cutoff across each block, and feeds a bus. Buses run their effects, then feed their output bus
/// up to the master. Not thread-safe: hosts call it from one thread or under one lock, and it never
/// allocates while mixing.
/// </summary>
public sealed class SoundMixer : IAudioHost
{
    /// <summary>Frames per internal block. Gains and pitch ramp to each new target across one block.</summary>
    public const int BlockFrames = 512;
    public const int MaxBuses = 32;
    private const int StreamChunk = 128, FilterStep = 32;

    private sealed class Voice
    {
        public SoundClip? Clip;
        public float[]? Data;
        public SoundCursor? Cursor;
        public float[] Window = [];
        public int WindowFrames, CursorFrame;
        public bool StreamEnded;
        public int Channels, Frames, LoopStart, LoopEnd, Bus;
        public double Position, Ratio;
        public bool Loop, Ending, Filtering, Wrapped;
        public float Left, Right, TargetLeft, TargetRight, Pitch, TargetPitch, Cutoff, TargetCutoff;
        public float S1L, S2L, S1R, S2R;
    }

    private sealed class BusState
    {
        public readonly float[] Buffer = new float[BlockFrames * 2];
        public bool HasInput;
        public int Output = -1;
        public float Volume = 1, TargetVolume = 1;
        public readonly List<AudioEffect> Sources = [];
        public readonly List<EffectProcessor> Processors = [];

        // Clear only the buses used in this block, once before the first voice, child or effect.
        public Span<float> BeginMix(int frames)
        {
            var samples = Buffer.AsSpan(0, 2 * frames);
            if (!HasInput) samples.Clear();
            HasInput = true;
            return samples;
        }
    }

    private readonly Voice[] _voices;
    private readonly List<BusState> _buses = [new()];
    private readonly float[] _scratch = new float[BlockFrames * 2];
    private readonly Queue<AudioFault> _faults = [];
    private int _faultCount;
    private bool _enabled = true;
    private const int KeptFaults = 8;

    public SoundMixer(int sampleRate, int slots = AudioPlayer.SlotCount)
    {
        if (sampleRate is < 8000 or > 192_000) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (slots is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(slots));
        SampleRate = sampleRate;
        _voices = new Voice[slots];
        for (int i = 0; i < slots; i++) _voices[i] = new();
        // Until the first Configure, the master bus guards the output like the default layout does.
        var limiter = new Limiter();
        _buses[0].Sources.Add(limiter);
        _buses[0].Processors.Add(limiter.Create(sampleRate));
        _buses[0].Processors[0].Configure(limiter);
    }

    public int SampleRate { get; }
    public int Slots => _voices.Length;
    public int ClipsStarted { get; private set; }
    public int LoopsStarted { get; private set; }
    public long FramesMixed { get; private set; }
    /// <summary>Voices that stopped because their clip failed to decode while playing.</summary>
    public int DecodeErrors { get; private set; }
    /// <summary>
    /// Errors the mixer survived by silencing a voice, bypassing an effect or stopping a recording. Safe to read
    /// without the lock. <see cref="TryTakeFault"/> returns the details of the first few.
    /// </summary>
    public int Faults => Volatile.Read(ref _faultCount);

    /// <summary>Take the oldest unread fault. It keeps at most eight, so a repeating error cannot fill memory.</summary>
    public bool TryTakeFault(out AudioFault fault) => _faults.TryDequeue(out fault);

    private void Fault(string source, Exception error)
    {
        if (_faults.Count < KeptFaults) _faults.Enqueue(new(source, error));
        Volatile.Write(ref _faultCount, _faultCount + 1);
    }

    /// <summary>Voices currently playing or fading out.</summary>
    public int ActiveVoices
    {
        get
        {
            int count = 0;
            foreach (var voice in _voices) if (voice.Clip != null) count++;
            return count;
        }
    }

    /// <summary>The bus layout, for receipts and tests.</summary>
    public int BusCount => _buses.Count;

    /// <summary>False silences everything and makes Start return false, such as while muted.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            if (!value) Stop();
        }
    }

    /// <summary>Receives the final mix of every block, such as to save a run's sound to a WAV file.</summary>
    public WaveRecorder? Capture { get; set; }

    public bool Start(int slot, SoundClip clip, bool loop, VoiceMix mix, int offset)
    {
        ArgumentNullException.ThrowIfNull(clip);
        CheckPitch(mix.Pitch);
        if ((uint)offset >= (uint)clip.Frames) throw new ArgumentOutOfRangeException(nameof(offset), "Expected an offset inside the clip.");
        if (!_enabled || (uint)slot >= (uint)_voices.Length) return false;
        var voice = _voices[slot];
        float[]? window = voice.Window;
        voice.Clip = null;
        voice.Cursor = null;
        voice.Data = null;
        voice.Channels = clip.Channels;
        voice.Frames = clip.Frames;
        voice.LoopStart = clip.LoopStart;
        voice.LoopEnd = clip.LoopEnd;
        voice.Ratio = (double)clip.Rate / SampleRate;
        voice.Loop = loop;
        voice.Ending = false;
        voice.Wrapped = false;
        voice.Left = voice.TargetLeft = mix.Left;
        voice.Right = voice.TargetRight = mix.Right;
        voice.Pitch = voice.TargetPitch = mix.Pitch;
        voice.Bus = mix.Bus;
        voice.S1L = voice.S2L = voice.S1R = voice.S2R = 0;
        float cutoff = Cutoff(mix.Cutoff);
        voice.Filtering = cutoff > 0;
        voice.Cutoff = voice.TargetCutoff = voice.Filtering ? cutoff : Open;
        if (clip.Streamed)
        {
            // Room for one chunk at the highest pitch, plus the interpolation neighbors.
            int capacity = (int)Math.Ceiling(StreamChunk * 8 * voice.Ratio) + 8;
            if (window.Length < capacity * clip.Channels) window = new float[capacity * clip.Channels];
            voice.Window = window;
            // Start one frame early, so interpolation sees the same neighbor as an in-memory clip.
            int lead = offset > 0 ? 1 : 0;
            voice.Cursor = clip.OpenStream();
            voice.Cursor.Seek(offset - lead);
            voice.CursorFrame = offset - lead;
            voice.WindowFrames = 0;
            voice.StreamEnded = false;
            voice.Position = lead;
        }
        else
        {
            voice.Data = clip.Samples;
            voice.Position = offset;
        }
        voice.Clip = clip;
        ClipsStarted++;
        if (loop) LoopsStarted++;
        return true;
    }

    public bool Update(int slot, VoiceMix mix)
    {
        CheckPitch(mix.Pitch);
        if ((uint)slot >= (uint)_voices.Length) return false;
        var voice = _voices[slot];
        if (voice.Clip == null || voice.Ending) return false;
        voice.TargetLeft = mix.Left;
        voice.TargetRight = mix.Right;
        voice.TargetPitch = mix.Pitch;
        voice.Bus = mix.Bus;
        float cutoff = Cutoff(mix.Cutoff);
        if (cutoff > 0)
        {
            if (!voice.Filtering)
            {
                voice.Filtering = true;
                voice.Cutoff = Open;
                voice.S1L = voice.S2L = voice.S1R = voice.S2R = 0;
            }
            voice.TargetCutoff = cutoff;
        }
        else voice.TargetCutoff = Open;
        return true;
    }

    public void Stop(int slot)
    {
        if ((uint)slot >= (uint)_voices.Length) return;
        var voice = _voices[slot];
        if (voice.Clip == null) return;
        voice.TargetLeft = voice.TargetRight = 0;
        voice.Ending = true;
    }

    /// <summary>Fade out every loop while playback holds a tick. The next played tick restarts them.</summary>
    public void HoldLoops()
    {
        foreach (var voice in _voices)
            if (voice is { Clip: not null, Loop: true })
            {
                voice.TargetLeft = voice.TargetRight = 0;
                voice.Ending = true;
            }
    }

    /// <summary>Silence every voice and effect tail at once, such as after a seek.</summary>
    public void Stop()
    {
        foreach (var voice in _voices) Free(voice);
        foreach (var bus in _buses)
            foreach (var processor in bus.Processors) processor.Reset();
    }

    public void Configure(AudioMixer settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var buses = settings.Buses;
        if (buses.Count > MaxBuses) throw new InvalidOperationException($"At most {MaxBuses} buses.");
        while (_buses.Count < buses.Count) _buses.Add(new());
        if (_buses.Count > buses.Count) _buses.RemoveRange(buses.Count, _buses.Count - buses.Count);
        for (int i = 0; i < buses.Count; i++)
        {
            var bus = buses[i];
            var state = _buses[i];
            state.Output = bus.Output?.Index ?? -1;
            state.TargetVolume = bus.Volume;
            if (bus.Effects.Count > AudioBus.MaxEffects)
                throw new InvalidOperationException($"Bus '{bus.Name}' has more than {AudioBus.MaxEffects} effects.");
            for (int j = 0; j < bus.Effects.Count; j++)
            {
                var effect = bus.Effects[j] ?? throw new InvalidOperationException($"Bus '{bus.Name}' has a null effect.");
                if (j == state.Sources.Count)
                {
                    state.Sources.Add(effect);
                    state.Processors.Add(effect.Create(SampleRate));
                }
                else if (!ReferenceEquals(state.Sources[j], effect))
                {
                    state.Sources[j] = effect;
                    state.Processors[j] = effect.Create(SampleRate);
                }
                state.Processors[j].Configure(effect);
            }
            int extra = state.Sources.Count - bus.Effects.Count;
            if (extra > 0)
            {
                state.Sources.RemoveRange(bus.Effects.Count, extra);
                state.Processors.RemoveRange(bus.Effects.Count, extra);
            }
        }
    }

    /// <summary>
    /// Mix the next frames into interleaved stereo. Returns false when no voice played, although
    /// effect tails can still sound. An error in a voice, an effect or the recording never leaves this
    /// method, because an exception on the audio thread would end the game. See <see cref="Faults"/>.
    /// </summary>
    public bool Mix(Span<float> output)
    {
        if (output.Length % 2 != 0) throw new ArgumentException("Expected interleaved stereo.", nameof(output));
        bool active = false;
        while (!output.IsEmpty)
        {
            int frames = Math.Min(output.Length / 2, BlockFrames);
            var block = output[..(2 * frames)];
            try { active |= MixBlock(block, frames); }
            catch (Exception e)
            {
                block.Clear();
                Fault("mixer", e);
            }
            try { Capture?.Write(block); }
            catch (Exception e)
            {
                // Such as a full disk. The owner still disposes the recorder it created.
                Capture = null;
                Fault("recording", e);
            }
            FramesMixed += frames;
            output = output[(2 * frames)..];
        }
        return active;
    }

    private bool MixBlock(Span<float> output, int frames)
    {
        foreach (var bus in _buses) bus.HasInput = false;
        bool active = false;
        foreach (var voice in _voices)
        {
            if (voice.Clip == null) continue;
            active = true;
            var scratch = _scratch.AsSpan(0, 2 * frames);
            int produced;
            try
            {
                produced = voice.Data != null ? RenderMemory(voice, scratch, frames) : RenderStream(voice, scratch, frames);
                if (voice.Filtering) Filter(voice, scratch, frames);
            }
            catch (Exception e)
            {
                // A damaged stream stops its own voice and leaves the rest of the mix alone.
                DecodeErrors++;
                Free(voice);
                Fault("voice", e);
                continue;
            }
            var target = _buses[(uint)voice.Bus < (uint)_buses.Count ? voice.Bus : 0].BeginMix(frames);
            float left = voice.Left, right = voice.Right;
            float dl = (voice.TargetLeft - left) / frames, dr = (voice.TargetRight - right) / frames;
            for (int i = 0; i < produced; i++)
            {
                target[2 * i] += scratch[2 * i] * left;
                target[2 * i + 1] += scratch[2 * i + 1] * right;
                left += dl;
                right += dr;
            }
            voice.Left = voice.TargetLeft;
            voice.Right = voice.TargetRight;
            voice.Pitch = voice.TargetPitch;
            if (produced < frames || voice.Ending) Free(voice);
        }

        // Children always follow their output bus, so one pass from the end reaches the master last.
        for (int b = _buses.Count - 1; b >= 0; b--)
        {
            var bus = _buses[b];
            // Effects can ring out on silence. An empty dry bus only needs to finish its volume ramp.
            if (b != 0 && !bus.HasInput && bus.Processors.Count == 0)
            {
                bus.Volume = bus.TargetVolume;
                continue;
            }
            var buffer = bus.BeginMix(frames);
            for (int e = 0; e < bus.Processors.Count; e++)
            {
                if (!bus.Sources[e].Enabled) continue;
                // A failed effect passes the sound it received through and stays bypassed until the game replaces it.
                var dry = _scratch.AsSpan(0, 2 * frames);
                buffer.CopyTo(dry);
                try { bus.Processors[e].Process(buffer, frames); }
                catch (Exception error)
                {
                    dry.CopyTo(buffer);
                    bus.Processors[e] = BypassProcessor.Instance;
                    Fault($"{bus.Sources[e].GetType().Name} effect on bus {b}", error);
                }
            }
            float volume = bus.Volume, step = (bus.TargetVolume - volume) / frames;
            if (volume != 1 || step != 0)
                for (int i = 0; i < frames; i++, volume += step)
                {
                    buffer[2 * i] *= volume;
                    buffer[2 * i + 1] *= volume;
                }
            bus.Volume = bus.TargetVolume;
            if (b == 0) break;
            int parent = (uint)bus.Output < (uint)b ? bus.Output : 0;
            var into = _buses[parent].BeginMix(frames);
            for (int i = 0; i < 2 * frames; i++) into[i] += buffer[i];
        }
        var master = _buses[0].Buffer;
        for (int i = 0; i < 2 * frames; i++)
        {
            float value = master[i];
            output[i] = float.IsFinite(value) ? Math.Clamp(value, -1, 1) : 0;
        }
        return active;
    }

    private static void Free(Voice voice)
    {
        voice.Clip = null;
        voice.Data = null;
        voice.Cursor = null;
    }

    private const float Open = -1;

    // Cutoffs at or above this fraction of the output rate are treated as an open filter.
    private float Cutoff(float hz)
    {
        if (!(float.IsFinite(hz) && hz >= 0)) throw new ArgumentOutOfRangeException(nameof(hz), "Cutoff must be finite and not negative.");
        return hz <= 0 || hz >= .45f * SampleRate ? 0 : Math.Max(hz, 10);
    }

    private static void CheckPitch(float pitch)
    {
        if (!(pitch is >= SpatialSound.MinPitch and <= SpatialSound.MaxPitch)) throw new ArgumentOutOfRangeException(nameof(pitch));
    }

    private static float Hermite(float a, float b, float c, float d, float t)
    {
        float c1 = .5f * (c - a), c2 = a - 2.5f * b + 2 * c - .5f * d, c3 = .5f * (d - a) + 1.5f * (b - c);
        return ((c3 * t + c2) * t + c1) * t + b;
    }

    // Resample an in-memory clip. Returns the frames produced before a one-shot ran out.
    private static int RenderMemory(Voice voice, Span<float> scratch, int frames)
    {
        var data = voice.Data!;
        int channels = voice.Channels, limit = voice.Loop ? voice.LoopEnd : voice.Frames;
        int loopStart = voice.LoopStart, loopLength = voice.LoopEnd - voice.LoopStart;
        bool loop = voice.Loop, wrapped = voice.Wrapped;
        double position = voice.Position, ratio = voice.Ratio;
        float pitch = voice.Pitch, dp = (voice.TargetPitch - pitch) / frames;

        // After the first wrap, the frame before the loop start is the loop's last frame.
        int Wrap(int i) => i < limit ? wrapped && i < loopStart ? i + loopLength : i
            : loop ? loopStart + (i - loopStart) % loopLength : -1;
        float Sample(int i, int c)
        {
            if (i < 0) return 0;
            int j = Wrap(i);
            return j < 0 ? 0 : data[j * channels + c];
        }

        for (int n = 0; n < frames; n++)
        {
            int index = (int)position;
            float t = (float)(position - index);
            if (index >= 1 && index + 2 < limit && !(wrapped && index - 1 < loopStart))
            {
                int at = index * channels;
                if (channels == 1)
                    scratch[2 * n] = scratch[2 * n + 1] = Hermite(data[at - 1], data[at], data[at + 1], data[at + 2], t);
                else
                {
                    scratch[2 * n] = Hermite(data[at - 2], data[at], data[at + 2], data[at + 4], t);
                    scratch[2 * n + 1] = Hermite(data[at - 1], data[at + 1], data[at + 3], data[at + 5], t);
                }
            }
            else
            {
                for (int c = 0; c < channels; c++)
                    scratch[2 * n + c] = Hermite(Sample(index - 1, c), Sample(index, c), Sample(index + 1, c), Sample(index + 2, c), t);
                if (channels == 1) scratch[2 * n + 1] = scratch[2 * n];
            }
            pitch += dp;
            position += pitch * ratio;
            if (position >= limit)
            {
                if (!loop)
                {
                    scratch[(2 * n + 2)..].Clear();
                    voice.Position = position;
                    return n + 1;
                }
                position = loopStart + (position - loopStart) % loopLength;
                wrapped = voice.Wrapped = true;
            }
        }
        voice.Position = position;
        return frames;
    }

    // Resample a streamed clip through the voice's window of decoded frames, a chunk at a time.
    private static int RenderStream(Voice voice, Span<float> scratch, int frames)
    {
        int channels = voice.Channels;
        float pitch = voice.Pitch, dp = (voice.TargetPitch - pitch) / frames;
        for (int done = 0; done < frames;)
        {
            int chunk = Math.Min(StreamChunk, frames - done);
            Refill(voice, (int)Math.Ceiling(chunk * SpatialSound.MaxPitch * voice.Ratio) + 4);
            var window = voice.Window;
            int limit = voice.WindowFrames;
            double position = voice.Position, ratio = voice.Ratio;
            for (int n = done; n < done + chunk; n++)
            {
                int index = (int)position;
                float t = (float)(position - index);
                if (voice.StreamEnded && index >= limit)
                {
                    scratch[(2 * n)..].Clear();
                    voice.Position = position;
                    return n;
                }
                for (int c = 0; c < channels; c++)
                {
                    float a = index >= 1 && index - 1 < limit ? window[(index - 1) * channels + c] : 0;
                    float b = index < limit ? window[index * channels + c] : 0;
                    float d1 = index + 1 < limit ? window[(index + 1) * channels + c] : 0;
                    float d2 = index + 2 < limit ? window[(index + 2) * channels + c] : 0;
                    scratch[2 * n + c] = Hermite(a, b, d1, d2, t);
                }
                if (channels == 1) scratch[2 * n + 1] = scratch[2 * n];
                pitch += dp;
                position += pitch * ratio;
            }
            voice.Position = position;
            done += chunk;
        }
        return frames;
    }

    // Keep decoded frames from just before the position through ahead frames after it.
    private static void Refill(Voice voice, int ahead)
    {
        int channels = voice.Channels, capacity = voice.Window.Length / channels;
        int keep = Math.Max(0, (int)voice.Position - 1);
        if (keep > 0 && (int)voice.Position + ahead > capacity)
        {
            int remaining = Math.Max(0, voice.WindowFrames - keep);
            voice.Window.AsSpan(keep * channels, remaining * channels).CopyTo(voice.Window);
            voice.WindowFrames = remaining;
            voice.Position -= keep;
        }
        int wanted = Math.Min(capacity, (int)voice.Position + ahead);
        int stalls = 0;
        while (voice.WindowFrames < wanted && !voice.StreamEnded)
        {
            int room = wanted - voice.WindowFrames;
            if (voice.Loop) room = Math.Min(room, voice.LoopEnd - voice.CursorFrame);
            int got = room > 0 ? voice.Cursor!.Read(voice.Window.AsSpan(voice.WindowFrames * channels), room) : 0;
            voice.WindowFrames += got;
            voice.CursorFrame += got;
            if (voice.Loop && (voice.CursorFrame >= voice.LoopEnd || got == 0))
            {
                // A file shorter than its header claims would spin here. Give up after a few empty seeks.
                if (got == 0 && ++stalls > 2)
                {
                    voice.StreamEnded = true;
                    break;
                }
                voice.Cursor!.Seek(voice.LoopStart);
                voice.CursorFrame = voice.LoopStart;
            }
            else if (got == 0 || voice.CursorFrame >= voice.Frames) voice.StreamEnded = true;
        }
    }

    // A two-pole state-variable low-pass (Simper's trapezoidal form), stable while its cutoff moves.
    private void Filter(Voice voice, Span<float> scratch, int frames)
    {
        float nyquistish = .45f * SampleRate;
        float from = voice.Cutoff < 0 ? nyquistish : voice.Cutoff;
        float to = voice.TargetCutoff < 0 ? nyquistish : voice.TargetCutoff;
        float s1l = voice.S1L, s2l = voice.S2L, s1r = voice.S1R, s2r = voice.S2R;
        const float k = 1.41421356f;
        for (int start = 0; start < frames; start += FilterStep)
        {
            float cutoff = from * MathF.Pow(to / from, (start + FilterStep / 2f) / frames);
            float g = MathF.Tan(MathF.PI * Math.Min(cutoff, nyquistish) / SampleRate);
            float a1 = 1 / (1 + g * (g + k)), a2 = g * a1, a3 = g * a2;
            int end = Math.Min(frames, start + FilterStep);
            for (int i = start; i < end; i++)
            {
                float v3 = scratch[2 * i] - s2l, v1 = a1 * s1l + a2 * v3, v2 = s2l + a2 * s1l + a3 * v3;
                s1l = 2 * v1 - s1l;
                s2l = 2 * v2 - s2l;
                scratch[2 * i] = v2;
                v3 = scratch[2 * i + 1] - s2r;
                v1 = a1 * s1r + a2 * v3;
                v2 = s2r + a2 * s1r + a3 * v3;
                s1r = 2 * v1 - s1r;
                s2r = 2 * v2 - s2r;
                scratch[2 * i + 1] = v2;
            }
        }
        voice.S1L = MathF.Abs(s1l) < 1e-20f ? 0 : s1l;
        voice.S2L = MathF.Abs(s2l) < 1e-20f ? 0 : s2l;
        voice.S1R = MathF.Abs(s1r) < 1e-20f ? 0 : s1r;
        voice.S2R = MathF.Abs(s2r) < 1e-20f ? 0 : s2r;
        voice.Cutoff = voice.TargetCutoff;
        // Once a released filter has opened fully, stop filtering.
        if (voice.TargetCutoff < 0) voice.Filtering = false;
    }
}

/// <summary>Writes interleaved 32-bit float stereo to a WAV stream. Dispose to finish the header.</summary>
public sealed class WaveRecorder : IDisposable
{
    private readonly Stream _stream;
    private readonly bool _own;
    private readonly byte[] _buffer = new byte[SoundMixer.BlockFrames * 2 * sizeof(float)];
    private long _frames;
    private bool _closed;

    public WaveRecorder(Stream stream, int sampleRate, bool leaveOpen = false)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (!stream.CanSeek || !stream.CanWrite) throw new ArgumentException("Expected a writable, seekable stream.", nameof(stream));
        _stream = stream;
        _own = !leaveOpen;
        SampleRate = sampleRate;
        WriteHeader();
    }

    /// <summary>Create a new WAV file. Fails if the file exists.</summary>
    public static WaveRecorder Create(string path, int sampleRate) =>
        new(new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read, 1 << 16), sampleRate);

    public int SampleRate { get; }
    public long Frames => _frames;

    public void Write(ReadOnlySpan<float> stereo)
    {
        if (_closed) return;
        while (!stereo.IsEmpty)
        {
            int count = Math.Min(stereo.Length, _buffer.Length / sizeof(float));
            for (int i = 0; i < count; i++) BinaryPrimitives.WriteSingleLittleEndian(_buffer.AsSpan(4 * i), stereo[i]);
            _stream.Write(_buffer, 0, count * sizeof(float));
            _frames += count / 2;
            stereo = stereo[count..];
        }
    }

    private void WriteHeader()
    {
        Span<byte> header = stackalloc byte[44];
        long data = Math.Min(_frames * 8, uint.MaxValue - 36);
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32LittleEndian(header[4..], (uint)(36 + data));
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteUInt16LittleEndian(header[20..], 3);
        BinaryPrimitives.WriteUInt16LittleEndian(header[22..], 2);
        BinaryPrimitives.WriteUInt32LittleEndian(header[24..], (uint)SampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(header[28..], (uint)SampleRate * 8);
        BinaryPrimitives.WriteUInt16LittleEndian(header[32..], 8);
        BinaryPrimitives.WriteUInt16LittleEndian(header[34..], 32);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteUInt32LittleEndian(header[40..], (uint)data);
        _stream.Write(header);
    }

    public void Dispose()
    {
        if (_closed) return;
        _closed = true;
        long end = _stream.Position;
        _stream.Position = 0;
        WriteHeader();
        _stream.Position = end;
        _stream.Flush();
        if (_own) _stream.Dispose();
    }
}
