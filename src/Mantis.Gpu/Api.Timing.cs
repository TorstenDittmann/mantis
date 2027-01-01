using System.Diagnostics;
using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;

namespace Mantis.Gpu;

// GPU time per render pass from WebGPU timestamp queries. A host names a slot before it begins
// passes, and each pass then writes a timestamp at its start and end. The results reach the CPU
// a few frames later through a mapped buffer, so reading them never waits for the GPU.
//
// A second command buffer reads the timestamps back, and is submitted only once the GPU has finished
// the frame. On Metal, reading them within the frame's own command buffer returned an old or empty end for
// its last pass. See https://github.com/gfx-rs/wgpu/issues/11237.
//
// wgpu-native exposes no timestamp period, and backends differ in what one tick means. Rather
// than assume nanoseconds, the host calibrates: the first pass of each frame starts on the GPU a
// steady distance after the CPU submitted it, so over a second the GPU ticks between two frames
// match the CPU time between their submissions.
//
// In the browser the page reads the timestamps back by itself (PassTimes in gpu.js), and C# asks whether they are
// there. WebGPU defines them in nanoseconds, so nothing is calibrated. Browsers may round them, to about 0.1 ms in
// Chrome, so a short pass can measure exactly 0.
public static unsafe partial class Api
{
    /// <summary>Slots a host can attribute passes to, from 0.</summary>
    public const int GPUTimingSlotCount = 16;
    private const int TimedPassLimit = 1024;
    // Up to three frames wait for the GPU, and a frame's readback then queues behind the ones submitted meanwhile.
    private const int TimingFramesInFlight = 8;

    private sealed class Timing
    {
        public readonly TimingFrame[] Frames = new TimingFrame[TimingFramesInFlight];
        public readonly ulong[] LatestTicks = new ulong[GPUTimingSlotCount];
        public readonly ulong[] LatestOverlaps = new ulong[GPUTimingSlotCount];
        public long Source = -1;
        public long SourceTick;
        public int Planned;
        public int Submitted, Complete;
        public readonly long[] Incomplete = new long[GPUTimingSlotCount];
        public long Read;
        // Only meaningful if every timestamp in this result was written.
        public ulong? LatestBetween;
        public bool Have;
        public long LatestSubmit;
        // Calibration: CPU submit time and first GPU tick of recent frames, oldest first.
        public readonly Queue<(long Cpu, ulong Gpu)> Samples = new();
        public ulong LastGpu;
        public double TickNanoseconds;
        // Results by the frame number the host gave, oldest first, until it takes them.
        public readonly Queue<(long Frame, ulong[] Ticks)> Done = new();
        public readonly Stack<ulong[]> Spare = new();

        // At most eight frames. Snapshot ready states once, preserving buffer order for equal submit times.
        public int Ready(Span<int> indices)
        {
            int count = 0;
            for (int i = 0; i < Frames.Length; i++)
            {
                var frame = Frames[i];
                if (frame.State is not (TimingFrame.Mapped or TimingFrame.Failed)) continue;
                int at = count++;
                while (at > 0 && Frames[indices[at - 1]].SubmittedAt > frame.SubmittedAt)
                {
                    indices[at] = indices[at - 1];
                    at--;
                }
                indices[at] = i;
            }
            return count;
        }

        public TimingFrame? Take()
        {
            foreach (var frame in Frames)
                if (frame.State == TimingFrame.Free)
                {
                    frame.State = TimingFrame.Recording;
                    frame.Count = 0;
                    frame.NextTraceSlot = -1;
                    frame.SplitTrace = false;
                    frame.Number = -1;
                    frame.Tick = frame.Planned = 0;
                    return frame;
                }
            return null;
        }
    }

    private sealed class TimingFrame
    {
        public const int Free = 0, Recording = 1, Drawing = 2, Drawn = 3, Mapping = 4, Mapped = 5, Failed = 6;
        public nint QuerySet, Resolved, Readback;
        public readonly int[] Slots = new int[TimedPassLimit];
        public readonly int[] TraceSlots = new int[TimedPassLimit];
        public int NextTraceSlot;
        public bool SplitTrace;
        public int Count;
        public long Number = -1;
        public long Tick;
        public int Planned;
        // The newest timestamp this buffer has ever held. Anything up to it was not written since.
        public ulong Newest;
        // The browser's copy of the timestamps.
        private ulong[]? _taken;
        public long SubmittedAt;
        public volatile int State;
        public GCHandle Self;

        // The first of two query indices for the next pass, or null when the pass is not timed.
        public uint? Next(int slot)
        {
            if (slot < 0 || Count >= TimedPassLimit) return null;
            Slots[Count] = slot;
            TraceSlots[Count] = NextTraceSlot >= 0 ? NextTraceSlot : slot;
            NextTraceSlot = -1;
            return (uint)(2 * Count++);
        }

        // The frame is on its way to the GPU. Its timestamps are read once that is done.
        public void Submitted(nint queue)
        {
            if (Count == 0) { State = Free; return; }
            SubmittedAt = Stopwatch.GetTimestamp();
            if (N.Gpu.IsBrowser)
            {
                State = Mapping;
                N.Browser.PassTimesRead(QuerySet, 16 * Count);
                return;
            }
            State = Drawing;
            N.Wgpu.QueueOnSubmittedWorkDone(queue, new N.QueueWorkDoneCallbackInfo
            {
                Mode = N.CallbackMode.AllowSpontaneous,
                Callback = (nint)(delegate* unmanaged<N.QueueWorkDoneStatus, N.StringView, void*, void*, void>)&TimingDrawn,
                Userdata1 = (void*)GCHandle.ToIntPtr(Self)
            });
        }

        // Copy a drawn frame's timestamps to the buffer the CPU reads.
        public void ReadBack(nint device, nint queue)
        {
            var encoding = N.CommandEncoderDescriptor.Init;
            nint encoder = N.Wgpu.DeviceCreateCommandEncoder(device, &encoding);
            if (encoder == 0) { State = Failed; return; }
            N.Wgpu.CommandEncoderResolveQuerySet(encoder, QuerySet, 0, (uint)(2 * Count), Resolved, 0);
            N.Wgpu.CommandEncoderCopyBufferToBuffer(encoder, Resolved, 0, Readback, 0, (ulong)(16 * Count));
            var finishing = N.CommandBufferDescriptor.Init;
            nint finished = N.Wgpu.CommandEncoderFinish(encoder, &finishing);
            N.Wgpu.CommandEncoderRelease(encoder);
            if (finished == 0) { State = Failed; return; }
            N.Wgpu.QueueSubmit(queue, 1, &finished);
            N.Wgpu.CommandBufferRelease(finished);
            State = Mapping;
            N.Wgpu.BufferMapAsync(Readback, N.MapMode.Read, 0, (nuint)(16 * Count), new N.BufferMapCallbackInfo
            {
                Mode = N.CallbackMode.AllowSpontaneous,
                Callback = (nint)(delegate* unmanaged<N.MapAsyncStatus, N.StringView, void*, void*, void>)&TimingMapped,
                Userdata1 = (void*)GCHandle.ToIntPtr(Self)
            });
        }

        // The timestamps of a mapped frame, until Unmap.
        public ReadOnlySpan<ulong> Ticks()
        {
            if (N.Gpu.IsBrowser)
            {
                _taken ??= new ulong[2 * TimedPassLimit];
                fixed (ulong* target = _taken)
                    return N.Browser.PassTimesTake(QuerySet, (nint)target, 16 * Count) ? _taken.AsSpan(0, 2 * Count) : default;
            }
            var ticks = N.Wgpu.BufferGetConstMappedRange(Readback, 0, (nuint)(16 * Count));
            return ticks == null ? default : new(ticks, 2 * Count);
        }

        public void Unmap()
        {
            if (!N.Gpu.IsBrowser) N.Wgpu.BufferUnmap(Readback);
        }

        // A command buffer that was cancelled or failed to finish wrote nothing worth reading.
        public void Cancel()
        {
            Count = 0;
            State = Free;
        }
    }

    // Runs inside a poll or a submission, so it only notes the state. Submitting from here could re-enter wgpu.
    [UnmanagedCallersOnly]
    private static void TimingDrawn(N.QueueWorkDoneStatus status, N.StringView message, void* user, void* _)
    {
        if (GCHandle.FromIntPtr((nint)user).Target is TimingFrame frame)
            frame.State = status == N.QueueWorkDoneStatus.Success ? TimingFrame.Drawn : TimingFrame.Failed;
    }

    [UnmanagedCallersOnly]
    private static void TimingMapped(N.MapAsyncStatus status, N.StringView message, void* user, void* _)
    {
        if (GCHandle.FromIntPtr((nint)user).Target is TimingFrame frame)
            frame.State = status == N.MapAsyncStatus.Success ? TimingFrame.Mapped : TimingFrame.Failed;
    }

    /// <summary>True when the device can time render passes. Browsers and adapters may leave it out.</summary>
    public static bool GPUSupportsTimestamps(nint device) => Get<Device>(device).Timestamps;

    /// <summary>Start or stop timing render passes. Returns false when the device cannot.</summary>
    public static bool EnableGPUTimings(nint device, bool enabled)
    {
        var owner = Get<Device>(device);
        if (!enabled) { ReleaseTiming(owner); return true; }
        if (!GPUSupportsTimestamps(device)) return false;
        if (owner.Timing != null) return true;
        var timing = new Timing();
        for (int i = 0; i < timing.Frames.Length; i++)
        {
            var frame = new TimingFrame();
            if (N.Gpu.IsBrowser)
            {
                frame.QuerySet = N.Browser.PassTimesCreate(TimedPassLimit);
                timing.Frames[i] = frame;
                continue;
            }
            var query = N.QuerySetDescriptor.Init;
            query.Type = N.QueryType.Timestamp;
            query.Count = 2 * TimedPassLimit;
            frame.QuerySet = N.Wgpu.DeviceCreateQuerySet(owner.Handle, &query);
            var resolved = N.BufferDescriptor.Init;
            resolved.Size = 16 * TimedPassLimit;
            resolved.Usage = N.BufferUsage.QueryResolve | N.BufferUsage.CopySrc;
            frame.Resolved = N.Wgpu.DeviceCreateBuffer(owner.Handle, &resolved);
            var readback = N.BufferDescriptor.Init;
            readback.Size = 16 * TimedPassLimit;
            readback.Usage = N.BufferUsage.MapRead | N.BufferUsage.CopyDst;
            frame.Readback = N.Wgpu.DeviceCreateBuffer(owner.Handle, &readback);
            frame.Self = GCHandle.Alloc(frame, GCHandleType.Weak);
            timing.Frames[i] = frame;
            if (frame.QuerySet == 0 || frame.Resolved == 0 || frame.Readback == 0)
            {
                owner.Timing = timing;
                ReleaseTiming(owner);
                return Fail("Could not create timestamp queries.");
            }
        }
        if (N.Gpu.IsBrowser) timing.TickNanoseconds = 1;
        owner.Timing = timing;
        return true;
    }

    /// <summary>Attribute the render passes this command buffer begins from now on to a slot, or -1 for none.</summary>
    public static void SetGPUTimingSlot(nint commandBuffer, int slot)
    {
        if (slot >= GPUTimingSlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
        Get<CommandBuffer>(commandBuffer).TimingSlot = slot;
    }

    // Attribute just the next pass to a finer slot in the numbered trace. The stage totals, overlap and
    // missing-timestamp counts keep using the original slot, with no additional queries or readbacks.
    internal static void TraceNextGPUPass(nint commandBuffer, int slot)
    {
        if ((uint)slot >= GPUTimingSlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
        if (Get<CommandBuffer>(commandBuffer).Timing is not { } timing) return;
        timing.NextTraceSlot = slot;
        timing.SplitTrace = true;
    }

    /// <summary>Number the frame a command buffer draws, so <see cref="TakeGPUFrameTicks"/> can say whose times it returns.</summary>
    public static void SetGPUTimingFrame(nint commandBuffer, long frame) => SetGPUTimingFrame(commandBuffer, frame, 0, 0);

    internal static void SetGPUTimingFrame(nint commandBuffer, long frame, long tick, int planned)
    {
        if (Get<CommandBuffer>(commandBuffer).Timing is { } timing)
            (timing.Number, timing.Tick, timing.Planned) = (frame, tick, planned);
    }

    /// <summary>
    /// Take the next numbered frame's GPU ticks per slot, oldest first, without waiting. Returns false when none has
    /// arrived. A frame drawn while every timing buffer was in flight never arrives. The tick length is zero until a
    /// second of frames has calibrated it.
    /// </summary>
    public static bool TakeGPUFrameTicks(nint device, Span<ulong> ticks, out long frame, out double tickNanoseconds)
    {
        var owner = Get<Device>(device);
        (frame, tickNanoseconds) = (-1, 0);
        if (owner.Timing is not { } timing) return false;
        if (timing.Done.Count == 0)
        {
            Poll(owner, timing);
            Collect(owner, timing);
        }
        tickNanoseconds = timing.TickNanoseconds;
        if (!timing.Done.TryDequeue(out var done)) return false;
        done.Ticks.CopyTo(ticks);
        frame = done.Frame;
        timing.Spare.Push(done.Ticks);
        return true;
    }

    /// <summary>The calibrated length of one GPU timestamp tick in nanoseconds, or zero before calibration.</summary>
    public static double GetGPUTickNanoseconds(nint device) => Get<Device>(device).Timing?.TickNanoseconds ?? 0;

    /// <summary>
    /// GPU milliseconds in the most recent result and the calibrated timestamp tick in nanoseconds.
    /// Absent or incomplete slots are NaN. False until results arrive and the tick is calibrated.
    /// </summary>
    public static bool TryGetGPUTimings(nint device, Span<double> milliseconds, out double tickNanoseconds) =>
        TryGetGPUTimings(device, milliseconds, default, out tickNanoseconds);

    /// <summary>
    /// The same, and how many milliseconds each slot's passes ran while earlier passes had not ended. The slot's own time
    /// leaves that out.
    /// </summary>
    public static bool TryGetGPUTimings(nint device, Span<double> milliseconds, Span<double> overlapped, out double tickNanoseconds)
    {
        var owner = Get<Device>(device);
        tickNanoseconds = 0;
        if (owner.Timing is not { } timing) return false;
        Poll(owner, timing);
        Collect(owner, timing);
        tickNanoseconds = timing.TickNanoseconds;
        if (!timing.Have || timing.TickNanoseconds <= 0) return false;
        for (int i = 0; i < Math.Min(milliseconds.Length, GPUTimingSlotCount); i++)
            milliseconds[i] = (timing.Complete & (1 << i)) != 0 ? timing.LatestTicks[i] * timing.TickNanoseconds / 1e6 : double.NaN;
        for (int i = 0; i < Math.Min(overlapped.Length, GPUTimingSlotCount); i++)
            overlapped[i] = (timing.Complete & (1 << i)) != 0 ? timing.LatestOverlaps[i] * timing.TickNanoseconds / 1e6 : double.NaN;
        return true;
    }

    internal static (long Source, long Tick, int Planned, int Submitted) TimingSource(nint device) =>
        Get<Device>(device).Timing is { } t ? (t.Source, t.SourceTick, t.Planned, t.Submitted) : (-1, 0, 0, 0);

    internal static (int Submitted, int Complete) TimingMasks(ReadOnlySpan<int> slots, ReadOnlySpan<int> missing)
    {
        int submitted = 0, complete = 0;
        foreach (int slot in slots)
        {
            submitted |= 1 << slot;
            if (missing[slot] == 0) complete |= 1 << slot;
        }
        return (submitted, complete);
    }

    /// <summary>Idle milliseconds between passes in the latest result. NaN if incomplete or uncalibrated.</summary>
    public static double GetGPUTimeBetweenPasses(nint device) =>
        Get<Device>(device).Timing is { LatestBetween: { } between, TickNanoseconds: > 0 and var tick } ? between * tick / 1e6 : double.NaN;

    /// <summary>Share of the frames read so far, from 0 to 1, in which a pass of the slot lacked a timestamp.</summary>
    public static double GetGPUTimingLoss(nint device, int slot) =>
        Get<Device>(device).Timing is { Read: > 0 } timing ? (double)timing.Incomplete[slot] / timing.Read : 0;

    /// <summary>Frames whose timestamps were read so far, including those that lacked some.</summary>
    public static long GetGPUTimedFrames(nint device) => Get<Device>(device).Timing?.Read ?? 0;

    // Learn which readbacks arrived, without waiting.
    private static void Poll(Device device, Timing timing)
    {
        if (!N.Gpu.IsBrowser)
        {
            N.Wgpu.DevicePoll(device.Handle, 0, null);
            N.Wgpu.InstanceProcessEvents(device.Instance);
            return;
        }
        foreach (var frame in timing.Frames)
            if (frame.State == TimingFrame.Mapping) frame.State = N.Browser.PassTimesState(frame.QuerySet);
    }

    // Ask for the timestamps of every frame the GPU has finished.
    private static void ReadBackDrawn(Device device, Timing timing)
    {
        foreach (var frame in timing.Frames)
            if (frame.State == TimingFrame.Drawn) frame.ReadBack(device.Handle, device.Queue);
    }

    // Read every mapped frame, oldest submission first, and keep the newest as the result.
    private static void Collect(Device device, Timing timing)
    {
        ReadBackDrawn(device, timing);
        Span<int> ready = stackalloc int[TimingFramesInFlight];
        int count = timing.Ready(ready);
        if (count == 0) return;
        Span<ulong> sums = stackalloc ulong[GPUTimingSlotCount], overlaps = stackalloc ulong[GPUTimingSlotCount];
        Span<int> missing = stackalloc int[GPUTimingSlotCount];
        foreach (int index in ready[..count])
        {
            var frame = timing.Frames[index];
            if (frame.State == TimingFrame.Failed) { frame.State = TimingFrame.Free; continue; }
            var ticks = frame.Ticks();
            if (!ticks.IsEmpty && frame.SubmittedAt > timing.LatestSubmit)
            {
                ulong first = ExclusiveTicks(ticks, frame.Slots.AsSpan(0, frame.Count), sums,
                    overlaps, frame.Newest, missing);
                bool whole = AllWritten(ticks, ref frame.Newest);
                // Never carry a stage forward from a different frame, even for partial Metal results.
                (timing.Source, timing.SourceTick, timing.Planned) = (frame.Number, frame.Tick, frame.Planned);
                (timing.Submitted, timing.Complete) = TimingMasks(frame.Slots.AsSpan(0, frame.Count), missing);
                timing.Read++;
                for (int slot = 0; slot < GPUTimingSlotCount; slot++)
                {
                    if (missing[slot] > 0) { timing.Incomplete[slot]++; continue; }
                    (timing.LatestTicks[slot], timing.LatestOverlaps[slot]) = (sums[slot], overlaps[slot]);
                }
                timing.Have = true;
                timing.LatestBetween = whole ? IdleTicks(ticks) : null;
                // For the same reason a frame's own total needs all of them.
                if (frame.Number >= 0 && whole)
                {
                    // A host that never takes results reuses the oldest.
                    var ticksOf = timing.Done.Count >= 2 * TimingFramesInFlight ? timing.Done.Dequeue().Ticks
                        : timing.Spare.TryPop(out var spare) ? spare : new ulong[GPUTimingSlotCount];
                    if (frame.SplitTrace)
                        ExclusiveTicks(ticks, frame.TraceSlots.AsSpan(0, frame.Count), ticksOf);
                    else sums.CopyTo(ticksOf);
                    timing.Done.Enqueue((frame.Number, ticksOf));
                }
                timing.LatestSubmit = frame.SubmittedAt;
                if (first != ulong.MaxValue && !N.Gpu.IsBrowser) Calibrate(timing, frame.SubmittedAt, first);
            }
            frame.Unmap();
            frame.State = TimingFrame.Free;
        }
    }

    /// <summary>
    /// Sum each slot's GPU ticks from begin and end timestamps of passes in submission order, and return the
    /// first begin, or ulong.MaxValue when no pass reported. A pass counts only the time after the previous
    /// pass ended: tile-based GPUs such as Apple's start a pass's vertex work while earlier passes still
    /// shade, so plain end minus begin counts the wait for each dependency again. A chain of small
    /// post-processing passes then adds up to several frames. A timestamp the GPU did not write in this frame
    /// holds an older value and adds nothing. <paramref name="overlaps"/> gets the ticks each slot's passes ran before
    /// the previous pass ended. <paramref name="missing"/> gets how many of each slot's passes lack a timestamp, or hold
    /// one no newer than <paramref name="newest"/>, the newest value of the buffer before this frame. Those add nothing.
    /// </summary>
    internal static ulong ExclusiveTicks(ReadOnlySpan<ulong> ticks, ReadOnlySpan<int> slots, Span<ulong> sums,
        Span<ulong> overlaps = default, ulong newest = 0, Span<int> missing = default)
    {
        sums.Clear();
        overlaps.Clear();
        missing.Clear();
        ulong first = ulong.MaxValue, done = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ulong begin = ticks[2 * i], end = ticks[2 * i + 1];
            if (begin <= newest || end < begin)
            {
                if (!missing.IsEmpty) missing[slots[i]]++;
                continue;
            }
            // No pass begins before the first one, so an earlier begin is an older frame's.
            bool stale = first != ulong.MaxValue && begin < first;
            first = Math.Min(first, begin);
            ulong start = Math.Max(begin, done);
            if (end > start) sums[slots[i]] += end - start;
            if (!overlaps.IsEmpty && !stale) overlaps[slots[i]] += Math.Min(end, start) - begin;
            done = Math.Max(done, end);
        }
        return first;
    }

    /// <summary>
    /// Ticks from the first begin to the last end that no pass covers, from begin and end timestamps of passes in
    /// submission order. Copies, barriers and waits run there.
    /// </summary>
    internal static ulong IdleTicks(ReadOnlySpan<ulong> ticks)
    {
        ulong idle = 0, done = ulong.MaxValue;
        for (int i = 0; i + 1 < ticks.Length; i += 2)
        {
            if (ticks[i] > done) idle += ticks[i] - done;
            done = done == ulong.MaxValue ? ticks[i + 1] : Math.Max(done, ticks[i + 1]);
        }
        return idle;
    }

    /// <summary>
    /// True when the GPU wrote every timestamp since the query buffer was last used. Metal sometimes leaves a pass's
    /// out, and the buffer then still holds zero or an older frame's value. Updates the buffer's newest value.
    /// </summary>
    internal static bool AllWritten(ReadOnlySpan<ulong> ticks, ref ulong newest)
    {
        bool whole = true;
        ulong last = newest;
        for (int i = 0; i < ticks.Length; i++)
        {
            if (ticks[i] <= newest || (i & 1) == 1 && ticks[i] < ticks[i - 1]) whole = false;
            last = Math.Max(last, ticks[i]);
        }
        newest = last;
        return whole;
    }

    private static void Calibrate(Timing timing, long cpu, ulong gpu)
    {
        var samples = timing.Samples;
        // Queue.Last would walk up to three seconds of samples on every frame.
        if (gpu <= timing.LastGpu) samples.Clear();
        timing.LastGpu = gpu;
        samples.Enqueue((cpu, gpu));
        long window = 3 * Stopwatch.Frequency;
        while (samples.Count > 2 && cpu - samples.Peek().Cpu > window) samples.Dequeue();
        var (oldCpu, oldGpu) = samples.Peek();
        double seconds = (double)(cpu - oldCpu) / Stopwatch.Frequency;
        if (seconds >= .5 && gpu > oldGpu) timing.TickNanoseconds = seconds * 1e9 / (gpu - oldGpu);
    }

    private static void ReleaseTiming(Device device)
    {
        if (device.Timing is not { } timing) return;
        Drain(device);
        if (N.Gpu.IsBrowser)
        {
            // Readbacks still on their way end by themselves.
            device.Timing = null;
            foreach (var frame in timing.Frames) N.Browser.PassTimesRelease(frame.QuerySet);
            return;
        }
        // Let pending callbacks report back before their frames' handles go away.
        for (int i = 0; i < 1000 && timing.Frames.Any(f => f?.State is TimingFrame.Drawing or TimingFrame.Mapping); i++)
        {
            N.Wgpu.DevicePoll(device.Handle, 1, null);
            N.Wgpu.InstanceProcessEvents(device.Instance);
        }
        device.Timing = null;
        foreach (var frame in timing.Frames)
        {
            if (frame == null) continue;
            if (frame.State == TimingFrame.Mapped) N.Wgpu.BufferUnmap(frame.Readback);
            if (frame.QuerySet != 0) N.Wgpu.QuerySetRelease(frame.QuerySet);
            if (frame.Resolved != 0) N.Wgpu.BufferRelease(frame.Resolved);
            if (frame.Readback != 0) N.Wgpu.BufferRelease(frame.Readback);
            if (frame.Self.IsAllocated) frame.Self.Free();
        }
    }
}
