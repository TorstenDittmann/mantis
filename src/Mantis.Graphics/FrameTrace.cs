using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>What a frame's wall-clock time went to. Every moment of a frame counts in exactly one phase.</summary>
public enum FramePhase
{
    /// <summary>Outside the engine's own phases: the host's loop, and in a browser the page and the wait for its next animation frame.</summary>
    Host,
    /// <summary>Collecting window and gamepad events.</summary>
    Events,
    /// <summary>Stepping the simulation, with sound and rumble for its events.</summary>
    Simulation,
    /// <summary>The game building its scene.</summary>
    Scene,
    /// <summary>All of a game-owned loop's work between LoopHost.BeginFrame and Present, unless the game enters other phases.</summary>
    Game,
    /// <summary>Target, light and shadow setup before recording.</summary>
    Prepare,
    /// <summary>Preparing and recording uploads.</summary>
    Upload,
    /// <summary>Recording render passes.</summary>
    Record,
    /// <summary>Asking the window for its next image, which blocks while every image is queued or on screen.</summary>
    Acquire,
    /// <summary>Finishing the command buffer and handing it to the queue.</summary>
    Submit,
    /// <summary>The present call.</summary>
    Present,
    /// <summary>Blocked on earlier GPU work: the queue limit of a macOS window, and the idle wait of offscreen frames.</summary>
    QueueWait,
    /// <summary>Sleeping for the frame rate cap or before asking a lost window again.</summary>
    Pace,
    /// <summary>Bookkeeping after the submission, such as storing new pipelines, and writing captures.</summary>
    Finish
}

/// <summary>
/// A bounded record of a host's frames for explaining stutter: the latest frames, and the frames around the slowest
/// ones since the host opened. Windowed hosts always keep it, because it costs a few timestamps per frame. It never
/// waits for the GPU. <see cref="Detailed"/> adds GPU times and pose changes. See docs/frame-traces.md.
/// </summary>
public sealed class FrameTrace
{
    /// <summary>The latest frames kept.</summary>
    public const int Recent = 256;
    /// <summary>The slow moments kept, and the frames kept on each side of one.</summary>
    public const int Moments = 8, Around = 8;
    // GPU results trail their frame by at most this many frames, so a slow moment is copied out this much later.
    private const int GpuDelay = 12;
    // FrameStage occupies slots 1 through 14. Only detailed half-resolution traces split the two passes.
    internal const int FogMarch = 0, FogResolve = 15;

    internal enum Result : byte { Presented, Offscreen, Missed, Skipped, Held }

    [InlineArray(PhaseCount)] internal struct PhaseTicks { private long _first; }
    [InlineArray(GPUTimingSlotCount)] internal struct StageTicks { private ulong _first; }
    private const int PhaseCount = (int)FramePhase.Finish + 1;

    /// <summary>What the host knows about a frame when it ends.</summary>
    internal struct Facts
    {
        public Result Result;
        public long PresentedAt;
        public int Compiled, DrawCalls;
        public long UploadedBytes;
        public double CompileMs;
        public string[]? CompiledNames;
        public float Scale;
    }

    internal struct Entry
    {
        public long Id, Start, End, Interval, Tick, GcPause, Jit, Allocated;
        public int Steps, Dropped, Gen0, Gen1, Gen2;
        public float Blend;
        public bool Counted, Posed, CameraChanged, WorldChanged, GpuKnown;
        public Facts Facts;
        public PhaseTicks Phases;
        public StageTicks Gpu;
        public readonly long Ticks => End - Start;
    }

    private sealed class Moment
    {
        public long Peak, Ticks;
        public bool Copied;
        public int Count;
        public readonly Entry[] Frames = new Entry[2 * Around + 1];
    }

    private readonly Entry[] _ring = new Entry[Recent];
    private readonly List<Moment> _moments = [];
    private readonly Histogram _frames = new(), _intervals = new();
    private readonly double[] _phaseTotals = new double[PhaseCount];
    private readonly long[] _results = new long[5];
    private Entry _now;
    private FramePhase _phase;
    private long _entered, _marks, _steps, _dropped, _lastPresent, _skippedDraws;
    private long _posed, _cameraChanges, _worldChanges, _poseChanges, _repeats;
    private double _gpuTickNs, _gpuTotal;
    private long _gpuFrames, _overhead, _worstOverhead, _frameOverhead, _counted;
    private bool _afterLoss;
    private ulong _camera, _world;
    private long _gcPause, _jit, _allocated;
    private int _gen0, _gen1, _gen2;

    internal FrameTrace(long now)
    {
        _now.Start = _entered = now;
        SampleRuntime(ref _now);
    }

    /// <summary>
    /// Also time render passes on the GPU, where the device can, and compare each frame's camera and object
    /// transforms to the last one's. Off by default. Timestamps come back later without a wait, but reading and
    /// hashing cost some CPU time, which the trace reports as overhead.
    /// </summary>
    public bool Detailed { get; set; }

    /// <summary>The frame being recorded, counted from 0. The first covers everything up to the end of the first draw.</summary>
    public long Frame => _now.Id;
    internal long CurrentTick => _now.Tick;

    /// <summary>
    /// Time from now on belongs to <paramref name="phase"/>. Hosts mark their own phases. A game with its own loop
    /// can split its time into <see cref="FramePhase.Simulation"/> and <see cref="FramePhase.Scene"/>.
    /// </summary>
    public void Enter(FramePhase phase) => Enter(phase, Stopwatch.GetTimestamp());

    internal void Enter(FramePhase phase, long now)
    {
        _now.Phases[(int)_phase] += now - _entered;
        _entered = now;
        _phase = phase;
        _marks++;
    }

    /// <summary>
    /// Report simulation steps taken for this frame. <paramref name="tick"/> is the tick reached, and
    /// <paramref name="dropped"/> counts ticks the clock owed that the host left out.
    /// </summary>
    public void Stepped(long tick, int steps, int dropped = 0)
    {
        _now.Tick = tick;
        _now.Steps += steps;
        _now.Dropped += dropped;
        _steps += steps;
        _dropped += dropped;
    }

    /// <summary>How far between the previous and the current tick this frame is drawn.</summary>
    public void Blended(float blend) => _now.Blend = blend;

    /// <summary>Count a refresh for which the host drew nothing because the device was behind.</summary>
    public void SkippedDraw() => _skippedDraws++;

    // Time that a call spent on something its own phase does not cover, such as the present inside a submission.
    internal void Move(FramePhase from, FramePhase to, long ticks)
    {
        _now.Phases[(int)from] -= ticks;
        _now.Phases[(int)to] += ticks;
    }

    internal void Overhead(long ticks) => _frameOverhead += ticks;

    internal void Pose(ulong camera, ulong world)
    {
        _now.Posed = true;
        // The first frame has nothing to differ from.
        if (_posed > 0) (_now.CameraChanged, _now.WorldChanged) = (camera != _camera, world != _world);
        (_camera, _world) = (camera, world);
    }

    internal void End(in Facts facts) => End(facts, Stopwatch.GetTimestamp());

    internal void End(in Facts facts, long now)
    {
        Enter(FramePhase.Host, now);
        _now.End = now;
        _now.Facts = facts;
        SampleRuntime(ref _now);
        _results[(int)facts.Result]++;
        bool shown = facts.Result is Result.Presented or Result.Offscreen;
        // The first frame holds the load, and one after a hidden window holds the time without frames.
        _now.Counted = shown && _now.Id > 0 && !_afterLoss;
        if (shown)
        {
            long at = facts.PresentedAt != 0 ? facts.PresentedAt : now;
            if (_now.Counted && _lastPresent != 0) _now.Interval = at - _lastPresent;
            _lastPresent = at;
            if (_now.Posed)
            {
                if (_posed++ > 0)
                {
                    if (_now.CameraChanged) _cameraChanges++;
                    if (_now.WorldChanged) _worldChanges++;
                    if (_now.CameraChanged || _now.WorldChanged) _poseChanges++;
                    else _repeats++;
                }
            }
        }
        _afterLoss = facts.Result is Result.Missed or Result.Skipped;
        if (_now.Counted)
        {
            _counted++;
            _frames.Add(Ms(_now.Ticks));
            if (_now.Interval > 0) _intervals.Add(Ms(_now.Interval));
            for (int i = 0; i < PhaseCount; i++) _phaseTotals[i] += _now.Phases[i];
        }
        lock (_ring) _ring[_now.Id % Recent] = _now;
        if (_now.Counted) Rank(_now.Id, _now.Ticks);
        foreach (var moment in _moments)
            if (!moment.Copied && _now.Id >= moment.Peak + Around + GpuDelay) Copy(moment);

        long id = _now.Id + 1;
        float blend = _now.Blend;
        long tick = _now.Tick;
        _now = new() { Id = id, Start = now, Tick = tick, Blend = blend };
        long spent = Stopwatch.GetTimestamp() - now + _frameOverhead;
        _frameOverhead = 0;
        if (spent < 0) return; // Tests pass their own clock.
        _overhead += spent;
        // The first frame compiles this code and hashes everything once.
        if (id > 1) _worstOverhead = Math.Max(_worstOverhead, spent);
    }

    // GPU ticks per stage of an earlier frame. They reach the ring before a slow moment is copied from it.
    internal void Gpu(long id, ReadOnlySpan<ulong> ticks, double tickNs)
    {
        _gpuTickNs = tickNs;
        if (id < 0) return;
        ref var frame = ref _ring[id % Recent];
        ulong sum = 0;
        lock (_ring)
        {
            if (frame.Id != id || frame.End == 0 || frame.GpuKnown) return;
            frame.GpuKnown = true;
            for (int i = 0; i < GPUTimingSlotCount; i++) sum += frame.Gpu[i] = ticks[i];
        }
        if (!frame.Counted) return;
        _gpuTotal += sum;
        _gpuFrames++;
    }

    private void SampleRuntime(ref Entry frame)
    {
        long pause = GC.GetTotalPauseDuration().Ticks, jit = System.Runtime.JitInfo.GetCompilationTime(true).Ticks;
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        frame.GcPause = pause - _gcPause;
        frame.Jit = jit - _jit;
        frame.Allocated = allocated - _allocated;
        (frame.Gen0, frame.Gen1, frame.Gen2) = Collections(gen0 - _gen0, gen1 - _gen1, gen2 - _gen2);
        (_gcPause, _jit, _allocated, _gen0, _gen1, _gen2) = (pause, jit, allocated, gen0, gen1, gen2);
    }

    /// <summary>Names each collection once, by its oldest generation. A collection of an older generation usually
    /// counts in the younger ones too, but the browser's runtime can count it only in the older one.</summary>
    internal static (int Gen0, int Gen1, int Gen2) Collections(int gen0, int gen1, int gen2) =>
        (Math.Max(0, gen0 - gen1), Math.Max(0, gen1 - gen2), gen2);

    private void Rank(long id, long ticks)
    {
        // A slow frame near another belongs to the same moment, which follows its slowest frame.
        foreach (var near in _moments)
        {
            if (id - near.Peak > Around) continue;
            if (ticks > near.Ticks) (near.Peak, near.Ticks, near.Copied) = (id, ticks, false);
            return;
        }
        Moment slot;
        if (_moments.Count < Moments) _moments.Add(slot = new());
        else
        {
            slot = _moments[0];
            foreach (var moment in _moments) if (moment.Ticks < slot.Ticks) slot = moment;
            if (ticks <= slot.Ticks) return;
        }
        (slot.Peak, slot.Ticks, slot.Copied) = (id, ticks, false);
    }

    private void Copy(Moment moment)
    {
        moment.Count = 0;
        for (long id = Math.Max(0, moment.Peak - Around); id <= moment.Peak + Around; id++)
            if (Find(id) is { } frame) moment.Frames[moment.Count++] = frame;
        moment.Copied = _now.Id >= moment.Peak + Around + GpuDelay;
    }

    private Entry? Find(long id)
    {
        lock (_ring) return _ring[id % Recent] is { End: not 0 } frame && frame.Id == id ? frame : null;
    }

    private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
    private static double SpanMs(long ticks) => ticks / (double)TimeSpan.TicksPerMillisecond;
    private double GpuMs(in Entry frame)
    {
        ulong sum = 0;
        for (int i = 0; i < GPUTimingSlotCount; i++) sum += frame.Gpu[i];
        return sum * _gpuTickNs / 1e6;
    }

    /// <summary>
    /// The kind of delay that explains most of a slow frame's time over the median: cold (pipelines or code compiled
    /// at first use), cpu, gpu, synchronization, pacing or outside. It is none for a frame under 1.5 times the median,
    /// and unresolved when no kind explains half. The second value names the largest part.
    /// </summary>
    internal (string Cause, string? Part) Explain(ReadOnlySpan<Entry> window, int index)
    {
        ref readonly var frame = ref window[index];
        double median = _frames.At(.5), ms = Ms(frame.Ticks), over = ms - median;
        if (!frame.Counted) return ("none", null);
        if (ms < 1.5 * median) return ("none", null);
        double compile = frame.Facts.CompileMs, jit = SpanMs(frame.Jit), pause = SpanMs(frame.GcPause);
        if (compile + jit >= over / 2) return ("cold", compile >= jit ? "pipelineCompile" : "jit");
        if (pause >= over / 2) return ("cpu", "garbageCollection");
        double cpu = 0, wait = 0, pace = 0, outside = 0, most = 0;
        FramePhase top = 0, topWait = FramePhase.Acquire;
        double mostWait = 0;
        for (int i = 0; i < PhaseCount; i++)
        {
            // Compare to the phase's average, so work that every frame does explains nothing.
            double extra = Math.Max(0, Ms(frame.Phases[i]) - (_counted == 0 ? 0 : _phaseTotals[i] * 1000 / Stopwatch.Frequency / _counted));
            switch ((FramePhase)i)
            {
                case FramePhase.Acquire or FramePhase.Present or FramePhase.QueueWait:
                    wait += extra;
                    if (extra > mostWait) (mostWait, topWait) = (extra, (FramePhase)i);
                    break;
                case FramePhase.Pace: pace += extra; break;
                case FramePhase.Host: outside += extra; break;
                default:
                    cpu += extra;
                    if (extra > most) (most, top) = (extra, (FramePhase)i);
                    break;
            }
        }
        if (wait >= over / 2)
        {
            // A wait is the GPU's doing when this frame or one still queued before it took that long to execute.
            double typical = _gpuFrames == 0 ? 0 : _gpuTotal / _gpuFrames * _gpuTickNs / 1e6, busiest = 0;
            for (int i = Math.Max(0, index - 3); i <= index; i++)
                if (window[i].GpuKnown) busiest = Math.Max(busiest, GpuMs(window[i]));
            return (busiest - typical >= over / 2 ? "gpu" : "synchronization", Name(topWait));
        }
        if (cpu >= over / 2) return ("cpu", Name(top));
        if (pace >= over / 2) return ("pacing", Name(FramePhase.Pace));
        if (outside >= over / 2) return ("outside", Name(FramePhase.Host));
        return ("unresolved", null);
    }

    // Reuse the JSON keys across frames. Slot zero and unused slots keep their numeric names.
    private static readonly string[] PhaseNames = Enumerable.Range(0, PhaseCount)
        .Select(i => JsonNamingPolicy.CamelCase.ConvertName(((FramePhase)i).ToString())).ToArray();
    private static readonly string[] ResultNames = Enum.GetNames<Result>().Select(JsonNamingPolicy.CamelCase.ConvertName).ToArray();
    private static readonly string[] StageNames = Enumerable.Range(0, GPUTimingSlotCount)
        .Select(i => JsonNamingPolicy.CamelCase.ConvertName(((FrameStage)i).ToString())).ToArray();
    private static string Name(FramePhase phase) => PhaseNames[(int)phase];
    private static string Name(Result result) => ResultNames[(int)result];
    internal static string Name(FrameStage stage) => StageNames[(int)stage];

    /// <summary>The summary fields of the trace, without its frames, into the current JSON object.</summary>
    internal void WriteSummary(Utf8JsonWriter json)
    {
        json.WriteNumber("frames", _now.Id);
        json.WriteNumber("presented", _results[(int)Result.Presented]);
        json.WriteNumber("offscreen", _results[(int)Result.Offscreen]);
        json.WriteNumber("missed", _results[(int)Result.Missed]);
        json.WriteNumber("skipped", _results[(int)Result.Skipped]);
        json.WriteNumber("held", _results[(int)Result.Held]);
        json.WriteNumber("skippedDraws", _skippedDraws);
        json.WriteNumber("ticks", _steps);
        json.WriteNumber("droppedTicks", _dropped);
        _frames.Write(json, "frameMs");
        _intervals.Write(json, "presentIntervalMs");
        json.WriteStartObject("phaseMs");
        for (int i = 0; i < PhaseCount; i++)
            if (_phaseTotals[i] > 0) Number(json, Name((FramePhase)i), _phaseTotals[i] * 1000 / Stopwatch.Frequency / _counted);
        json.WriteEndObject();
        if (_gpuFrames > 0 && _gpuTickNs > 0) Number(json, "gpuMs", _gpuTotal / _gpuFrames * _gpuTickNs / 1e6);
        else json.WriteNull("gpuMs");
        if (_posed > 0)
        {
            json.WriteStartObject("poses");
            json.WriteNumber("frames", _posed);
            // The first frame shows a new pose too.
            json.WriteNumber("unique", _poseChanges + 1);
            json.WriteNumber("repeated", _repeats);
            json.WriteNumber("cameraChanges", _cameraChanges);
            json.WriteNumber("worldChanges", _worldChanges);
            json.WriteEndObject();
        }
        else json.WriteNull("poses");
        json.WriteStartObject("overhead");
        Number(json, "meanMs", _now.Id == 0 ? 0 : Ms(_overhead) / _now.Id + MarkMs * _marks / _now.Id);
        Number(json, "maxMs", Ms(_worstOverhead));
        json.WriteEndObject();
    }

    // The cost of one Enter call on this machine, measured when first asked.
    private static double MarkMs => _markMs ??= MeasureMark();
    private static double? _markMs;

    private static double MeasureMark()
    {
        const int calls = 10_000;
        var scratch = new FrameTrace(Stopwatch.GetTimestamp());
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < calls; i++) scratch.Enter(FramePhase.Host);
        return Stopwatch.GetElapsedTime(start).TotalMilliseconds / calls;
    }

    /// <summary>The slowest moments, slowest first, as a JSON array named slowest. Without frames, each names only its peak and cause.</summary>
    internal void WriteSlowest(Utf8JsonWriter json, bool frames)
    {
        json.WriteStartArray("slowest");
        foreach (var moment in _moments.OrderByDescending(m => m.Ticks))
        {
            if (!moment.Copied) Copy(moment);
            var window = moment.Frames.AsSpan(0, moment.Count);
            int peak = 0;
            while (peak < window.Length && window[peak].Id != moment.Peak) peak++;
            if (peak == window.Length) continue;
            var (cause, part) = Explain(window, peak);
            json.WriteStartObject();
            json.WriteNumber("frame", moment.Peak);
            json.WriteNumber("tick", window[peak].Tick);
            Number(json, "ms", Ms(moment.Ticks));
            json.WriteString("cause", cause);
            if (part == null) json.WriteNull("part"); else json.WriteString("part", part);
            if (frames)
            {
                json.WriteStartArray("frames");
                foreach (ref readonly var frame in window) Write(json, frame);
                json.WriteEndArray();
            }
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }

    /// <summary>
    /// The latest <paramref name="count"/> frames, oldest first, as a JSON array named recentFrames, for example for
    /// a crash report. The frame in progress is not included. It works on any thread, also while another one draws and
    /// after the host is disposed.
    /// </summary>
    public void WriteRecent(Utf8JsonWriter json, int count = 60)
    {
        json.WriteStartArray("recentFrames");
        long end = Volatile.Read(ref _now.Id);
        for (long id = Math.Max(0, end - Math.Clamp(count, 0, Recent)); id < end; id++)
            if (Find(id) is { } frame) Write(json, frame);
        json.WriteEndArray();
    }

    private void Write(Utf8JsonWriter json, in Entry frame)
    {
        json.WriteStartObject();
        json.WriteNumber("frame", frame.Id);
        json.WriteNumber("tick", frame.Tick);
        json.WriteNumber("steps", frame.Steps);
        if (frame.Dropped > 0) json.WriteNumber("droppedTicks", frame.Dropped);
        Number(json, "blend", frame.Blend);
        json.WriteString("result", Name(frame.Facts.Result));
        Number(json, "ms", Ms(frame.Ticks));
        if (frame.Interval > 0) Number(json, "presentIntervalMs", Ms(frame.Interval)); else json.WriteNull("presentIntervalMs");
        json.WriteStartObject("phaseMs");
        for (int i = 0; i < PhaseCount; i++)
            if (Ms(frame.Phases[i]) >= .0005) Number(json, Name((FramePhase)i), Ms(frame.Phases[i]));
        json.WriteEndObject();
        json.WriteNumber("compiled", frame.Facts.Compiled);
        Number(json, "compileMs", frame.Facts.CompileMs);
        if (frame.Facts.CompiledNames is { } names)
        {
            json.WriteStartArray("pipelines");
            foreach (string name in names) json.WriteStringValue(name);
            json.WriteEndArray();
        }
        Number(json, "jitMs", SpanMs(frame.Jit));
        Number(json, "gcPauseMs", SpanMs(frame.GcPause));
        json.WriteStartArray("collections");
        json.WriteNumberValue(frame.Gen0);
        json.WriteNumberValue(frame.Gen1);
        json.WriteNumberValue(frame.Gen2);
        json.WriteEndArray();
        json.WriteNumber("allocatedBytes", frame.Allocated);
        json.WriteNumber("uploadedBytes", frame.Facts.UploadedBytes);
        json.WriteNumber("drawCalls", frame.Facts.DrawCalls);
        Number(json, "renderScale", frame.Facts.Scale);
        if (frame.Posed)
        {
            json.WriteBoolean("cameraChanged", frame.CameraChanged);
            json.WriteBoolean("worldChanged", frame.WorldChanged);
        }
        if (frame.GpuKnown && _gpuTickNs > 0)
        {
            Number(json, "gpuMs", GpuMs(frame));
            json.WriteStartObject("gpuStageMs");
            ulong march = frame.Gpu[FogMarch], resolve = frame.Gpu[FogResolve];
            for (int i = 1; i < FogResolve; i++)
            {
                ulong ticks = frame.Gpu[i];
                if (i == (int)FrameStage.Atmosphere) ticks += march + resolve;
                if (ticks > 0) Number(json, Name((FrameStage)i), ticks * _gpuTickNs / 1e6);
            }
            json.WriteEndObject();
            if (march + resolve > 0)
            {
                json.WriteStartObject("fogGpuMs");
                Number(json, "march", march * _gpuTickNs / 1e6);
                Number(json, "resolve", resolve * _gpuTickNs / 1e6);
                json.WriteEndObject();
            }
        }
        else json.WriteNull("gpuMs");
        json.WriteEndObject();
    }

    private static void Number(Utf8JsonWriter json, string name, double value) => json.WriteNumber(name, Math.Round(value, 3));

    /// <summary>Counts of durations in buckets about 1% wide, so percentiles of a session of any length fit in a few kilobytes.</summary>
    internal sealed class Histogram
    {
        private const double Floor = .001;
        private const int PerOctave = 64;
        private readonly int[] _buckets = new int[PerOctave * 28];
        private int _count;
        private double _worst, _sum;

        public void Add(double ms)
        {
            _count++;
            _sum += ms;
            _worst = Math.Max(_worst, ms);
            _buckets[Math.Clamp((int)(Math.Log2(Math.Max(ms, Floor) / Floor) * PerOctave), 0, _buckets.Length - 1)]++;
        }

        public double At(double quantile)
        {
            long rank = Math.Max(1, (long)Math.Ceiling(quantile * _count)), seen = 0;
            for (int i = 0; i < _buckets.Length; i++)
                if ((seen += _buckets[i]) >= rank) return Math.Min(_worst, Floor * Math.Pow(2, (i + .5) / PerOctave));
            return _worst;
        }

        public void Write(Utf8JsonWriter json, string name)
        {
            if (_count == 0) { json.WriteNull(name); return; }
            json.WriteStartObject(name);
            json.WriteNumber("count", _count);
            Number(json, "mean", _sum / _count);
            Number(json, "median", At(.5));
            Number(json, "p95", At(.95));
            Number(json, "p99", At(.99));
            Number(json, "worst", _worst);
            json.WriteEndObject();
        }
    }
}

/// <summary>Hashes what a scene shows, so a trace can tell whether a frame moved anything.</summary>
internal sealed class PoseHash
{
    // Arrays that did not change keep their hash, so only moving objects cost time.
    private readonly ConditionalWeakTable<Array, StrongBox<(ulong Revision, ulong Hash)>> _known = [];

    /// <summary>The camera, and the transforms, skins and moved vertices of everything outside the overlay.</summary>
    public (ulong Camera, ulong World) Of(Scene scene)
    {
        var camera = scene.ViewProjection;
        ulong world = Seed;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Passes == RenderPass.Overlay || batch.Instances.Length == 0) continue;
            world = Mix(world, Known(batch.Instances, batch.InstanceRevision));
            if (batch.Mesh.Skin is { } skin) world = Mix(world, Hash<System.Numerics.Matrix4x4>(skin.Palette) ^ (skin.Morphs ? Hash<float>(skin.MorphWeights) : 0));
            // Vertices without a CPU copy never change, so which ones they are is enough.
            world = Mix(world, batch.Mesh.CpuCopyDropped ? (ulong)RuntimeHelpers.GetHashCode(batch.Mesh.VertexStore)
                : Known(batch.Mesh.Vertices, batch.Mesh.VertexRevision));
        }
        ulong view = Hash<System.Numerics.Matrix4x4>(new(ref camera));
        foreach (var pane in scene.Panes)
        {
            var (paneCamera, paneWorld) = Of(pane.Scene);
            (view, world) = (Mix(view, paneCamera), Mix(world, paneWorld));
        }
        return (view, world);
    }

    private ulong Known<T>(T[] values, ulong revision) where T : struct
    {
        var known = _known.GetValue(values, static _ => new((ulong.MaxValue, 0)));
        if (known.Value.Revision != revision) known.Value = (revision, Hash<T>(values));
        return known.Value.Hash;
    }

    private const ulong Seed = 14695981039346656037;

    private static ulong Mix(ulong hash, ulong value) => ulong.RotateLeft((hash ^ value) * 0x9E3779B97F4A7C15, 29);

    private static ulong Hash<T>(ReadOnlySpan<T> values) where T : struct
    {
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(values);
        ulong hash = Mix(Seed, (ulong)bytes.Length);
        foreach (ulong word in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, ulong>(bytes)) hash = Mix(hash, word);
        for (int i = bytes.Length & ~7; i < bytes.Length; i++) hash = Mix(hash, bytes[i]);
        return hash;
    }
}

public partial class GpuHost
{
    private readonly FrameTrace _trace;
    private PoseHash? _poses;
    private int _tracedCompiles, _tracedBuilds;
    private double _tracedCompileMs;
    private long _presentedAt;

    /// <summary>
    /// Where each frame's time went, for explaining stutter. Windowed hosts record every frame. Offscreen hosts record
    /// only while <see cref="FrameTrace.Detailed"/> or <see cref="ProfileFrames"/> is set.
    /// </summary>
    public FrameTrace Trace => _trace;

    private bool Tracing => _window != null || _trace.Detailed || ProfileFrames;

    private void TracePose(Scene scene)
    {
        if (!_trace.Detailed) return;
        long start = Stopwatch.GetTimestamp();
        var (camera, world) = (_poses ??= new()).Of(scene);
        _trace.Pose(camera, world);
        _trace.Overhead(Stopwatch.GetTimestamp() - start);
    }

    private void EndTrace(FrameTrace.Result result)
    {
        if (!Tracing) return;
        var (compiled, compileMs) = GetGPUPipelineCompiles(_device);
        // Pipelines built ahead of use are not this frame's doing.
        string[]? names = compiled == _tracedCompiles ? null
            : [.. BuiltPipelines.Skip(_tracedBuilds).Where(b => !b.Prepared).Select(b => b.Name)];
        _tracedBuilds = BuiltPipelines.Count;
        _trace.End(new()
        {
            CompiledNames = names,
            Result = result, PresentedAt = result == FrameTrace.Result.Presented ? _presentedAt : 0,
            Compiled = compiled - _tracedCompiles, CompileMs = compileMs - _tracedCompileMs,
            UploadedBytes = UploadedBytes, DrawCalls = DrawCalls, Scale = RenderScale
        });
        (_tracedCompiles, _tracedCompileMs) = (compiled, compileMs);
        // Afterwards, because a device may already have finished this very frame. The cost counts in the next one.
        if (_gpuTiming && _trace.Detailed)
        {
            long start = Stopwatch.GetTimestamp();
            Span<ulong> ticks = stackalloc ulong[GPUTimingSlotCount];
            while (TakeGPUFrameTicks(_device, ticks, out long frame, out double tickNs)) _trace.Gpu(frame, ticks, tickNs);
            _trace.Overhead(Stopwatch.GetTimestamp() - start);
        }
    }

    /// <summary>
    /// The trace's percentiles, average phases and slowest frames with their likely causes, as a JSON object named
    /// pacing. It is short enough for a receipt.
    /// </summary>
    public void WritePacing(Utf8JsonWriter json)
    {
        json.WriteStartObject("pacing");
        WriteTraceFacts(json);
        _trace.WriteSummary(json);
        _trace.WriteSlowest(json, frames: false);
        json.WriteEndObject();
    }

    /// <summary>The whole trace as JSON: what <see cref="WritePacing"/> writes, and the frames around each of the slowest ones.</summary>
    public string TraceJson()
    {
        var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer, new() { Indented = false }))
        {
            json.WriteStartObject();
            json.WriteString("format", "mantis-frame-trace/1");
            json.WriteString("driver", Driver);
            json.WriteString("quality", Quality);
            json.WriteNumber("width", Width);
            json.WriteNumber("height", Height);
            WriteTraceFacts(json);
            _trace.WriteSummary(json);
            WritePipelines(json);
            WriteStartup(json);
            _trace.WriteSlowest(json, frames: true);
            _trace.WriteRecent(json, FrameTrace.Recent);
            json.WriteEndObject();
        }
        return System.Text.Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    // How the frames were paced, and what this host cannot measure.
    private void WriteTraceFacts(Utf8JsonWriter json)
    {
        bool browser = OperatingSystem.IsBrowser();
        Number(json, "refreshHz", _window?.RefreshRate);
        if (_window != null && !browser) json.WriteBoolean("vsync", Vsync); else json.WriteNull("vsync");
        Number(json, "maxFps", MaxFrameRate > 0 ? MaxFrameRate : null);
        json.WriteString("presentTiming", _window == null ? "none" : "estimated");
        string gpu = browser || _gpuTimingTried && !_gpuTiming ? "unsupported" : !_trace.Detailed || !_gpuTiming ? "off"
            : GetGPUTickNanoseconds(_device) > 0 ? "timestamps" : "calibrating";
        json.WriteString("gpuTiming", gpu);
        json.WriteStartObject("unsupported");
        json.WriteString("actualPresentMs", _window == null ? "An offscreen host presents nothing."
            : browser ? "A page is not told when the display showed a frame. Intervals are between the ends of draws."
            : "wgpu-native does not report when the display showed a frame. Intervals are between returns of the present call.");
        if (_window != null && _window.RefreshRate == null)
            json.WriteString("refreshHz", browser ? "A page is not told the display's refresh rate." : "The window system reported no refresh rate.");
        if (gpu == "unsupported")
            json.WriteString("gpuMs", browser ? "The browser host does not request timestamp queries." : "This device has no timestamp queries.");
        if (browser)
        {
            json.WriteString("acquireAndPresent", "The page's compositor presents after the draw, outside the frame's own phases.");
            json.WriteString("compileMs", "The browser compiles pipelines on its own threads. Frames that waited for one count as held.");
        }
        json.WriteEndObject();
    }
}
