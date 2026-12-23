using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    // Chunks past this much are released instead of kept, so a loading screen's uploads do not stay in memory.
    private const long StagingKept = 32 * 1024 * 1024;

    /// <summary>
    /// Upload memory that goes back and forth between the CPU and the GPU. A new mapped buffer is allocated and cleared
    /// by the driver, which costs more than most frames' uploads, so a chunk is mapped again once its submission is done.
    /// The browser keeps its uploads in its own shadow and never reuses one.
    /// </summary>
    private sealed class StagingChunkBuffer
    {
        public nint Buffer, Memory;
        public uint Capacity, Used;
        public Device Device = null!;
        public GCHandle Self;
    }

    private static StagingChunkBuffer TakeStaging(Device device, uint size)
    {
        lock (device.StagingPool)
        {
            foreach (var failed in device.StagingFailed) DropStaging(failed);
            device.StagingFailed.Clear();
            int best = -1;
            for (int i = 0; i < device.StagingPool.Count; i++)
                if (device.StagingPool[i].Capacity >= size && (best < 0 || device.StagingPool[i].Capacity < device.StagingPool[best].Capacity))
                    best = i;
            if (best >= 0)
            {
                var kept = device.StagingPool[best];
                device.StagingPool.RemoveAt(best);
                kept.Memory = W.MapUpload(kept.Buffer, kept.Capacity);
                if (kept.Memory != 0) return kept;
                DropStaging(kept);
            }
        }
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = size;
        descriptor.Usage = N.BufferUsage.CopySrc | N.BufferUsage.MapWrite;
        descriptor.MappedAtCreation = 1;
        nint created = W.DeviceCreateBuffer(device.Handle, &descriptor);
        if (created == 0) throw new InvalidOperationException("Could not allocate upload memory.");
        return new() { Buffer = created, Memory = W.MapUpload(created, size), Capacity = size, Device = device };
    }

    // The chunk is unmapped, and the commands that read it are submitted or were thrown away.
    private static void ReturnStaging(Device device, StagingChunkBuffer chunk)
    {
        chunk.Memory = 0;
        chunk.Used = 0;
        if (!chunk.Self.IsAllocated)
        {
            lock (device.StagingPool)
            {
                if (W.IsBrowser || device.StagingBytes + chunk.Capacity > StagingKept)
                {
                    W.BufferRelease(chunk.Buffer);
                    return;
                }
                device.StagingBytes += chunk.Capacity;
            }
            chunk.Self = GCHandle.Alloc(chunk);
        }
        Interlocked.Increment(ref device.StagingMapping);
        N.Wgpu.BufferMapAsync(chunk.Buffer, N.MapMode.Write, 0, chunk.Capacity, new N.BufferMapCallbackInfo
        {
            Mode = N.CallbackMode.AllowSpontaneous,
            Callback = (nint)(delegate* unmanaged<N.MapAsyncStatus, N.StringView, void*, void*, void>)&StagingMapped,
            Userdata1 = (void*)GCHandle.ToIntPtr(chunk.Self)
        });
    }

    // Runs inside a poll or a submission, on whichever thread made it. Releasing from here could re-enter wgpu.
    [UnmanagedCallersOnly]
    private static void StagingMapped(N.MapAsyncStatus status, N.StringView message, void* user, void* _)
    {
        if (GCHandle.FromIntPtr((nint)user).Target is not StagingChunkBuffer chunk) return;
        var device = chunk.Device;
        lock (device.StagingPool) (status == N.MapAsyncStatus.Success ? device.StagingPool : device.StagingFailed).Add(chunk);
        Interlocked.Decrement(ref device.StagingMapping);
    }

    private static void DropStaging(StagingChunkBuffer chunk)
    {
        lock (chunk.Device.StagingPool) chunk.Device.StagingBytes -= chunk.Capacity;
        W.BufferRelease(chunk.Buffer);
        chunk.Self.Free();
    }

    private static void ReleaseStaging(Device device)
    {
        // Let pending callbacks report back before their chunks' handles go away.
        for (int i = 0; i < 1000 && Volatile.Read(ref device.StagingMapping) != 0; i++)
        {
            N.Wgpu.DevicePoll(device.Handle, 1, null);
            N.Wgpu.InstanceProcessEvents(device.Instance);
        }
        foreach (var chunk in device.StagingPool.Concat(device.StagingFailed).ToArray()) DropStaging(chunk);
        device.StagingPool.Clear();
        device.StagingFailed.Clear();
    }
}
