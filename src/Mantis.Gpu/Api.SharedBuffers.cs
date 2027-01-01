using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    // Chunks double from the first size to the last, so a small game holds little and a large one few chunks.
    private const uint FirstSharedChunk = 4 * 1024 * 1024, LastSharedChunk = 64 * 1024 * 1024;
    // Larger buffers gain little from a neighbour.
    private const uint SharedLimit = 8 * 1024 * 1024;

    /// <summary>
    /// One GPU buffer that holds many small ones. Every draw that names another vertex or index buffer costs the CPU
    /// several native calls, twice: when it is recorded and when the commands are checked. Buffers in one chunk are told
    /// apart by the draw's own first index, base vertex and first instance instead.
    /// </summary>
    internal sealed class SharedChunk
    {
        public nint Handle;
        public uint Size;
        public GPUBufferUsageFlags Usage;
        // Free bytes by their start, never two that touch.
        public readonly List<(uint Start, uint Size)> Free = [];
        public int Parts;

        // Different strides leave many small alignment gaps. Remember how large the first
        // gaps can be so the next mesh need not visit them all. A smaller part still gets first fit.
        private int _gaps;
        private uint _largestGap;

        public bool Take(uint size, uint stride, out uint start)
        {
            if (size <= _largestGap)
            {
                _gaps = 0;
                _largestGap = 0;
            }
            // Only entries strictly before the chosen one survive a split unchanged.
            for (int i = _gaps; i < Free.Count; i++)
            {
                var (first, room) = Free[i];
                start = (first + stride - 1) / stride * stride;
                uint before = start - first;
                if (before > room || room - before < size)
                {
                    _largestGap = Math.Max(_largestGap, room);
                    _gaps = i + 1;
                    continue;
                }
                uint after = room - before - size;
                if (before != 0 && after != 0)
                {
                    Free[i] = (first, before);
                    Free.Insert(i + 1, (start + size, after));
                }
                else if (before != 0) Free[i] = (first, before);
                else if (after != 0) Free[i] = (start + size, after);
                else Free.RemoveAt(i);
                Parts++;
                return true;
            }
            start = 0;
            return false;
        }

        public void Give(uint start, uint size)
        {
            _gaps = 0;
            _largestGap = 0;
            Parts--;
            int low = 0, high = Free.Count;
            // Returning parts in reverse order extends the free tail.
            if (high > 0 && start + size == Free[high - 1].Start) low = high - 1;
            else while (low < high)
            {
                int middle = (low + high) / 2;
                if (Free[middle].Start < start) low = middle + 1;
                else high = middle;
            }
            bool joinsNext = low < Free.Count && start + size == Free[low].Start;
            bool joinsLast = low > 0 && Free[low - 1].Start + Free[low - 1].Size == start;
            if (joinsLast && joinsNext)
            {
                Free[low - 1] = (Free[low - 1].Start, Free[low - 1].Size + size + Free[low].Size);
                Free.RemoveAt(low);
            }
            else if (joinsLast) Free[low - 1] = (Free[low - 1].Start, Free[low - 1].Size + size);
            else if (joinsNext) Free[low] = (start, size + Free[low].Size);
            else Free.Insert(low, (start, size));
        }

        public bool Empty => Parts == 0;
    }

    // Vertices are 4-byte aligned in every layout, but 16-bit indices alone need not be.
    private static uint SharedStride(uint stride) => (stride & 3) == 0 ? stride : stride * 2;

    private static Buffer? ShareBuffer(Device device, uint size, GPUBufferUsageFlags usage, uint stride)
    {
        if (size == 0 || size > SharedLimit || (usage & ~(GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Index)) != 0) return null;
        stride = SharedStride(stride);
        lock (device.SharedChunks)
        {
            uint next = FirstSharedChunk;
            foreach (var chunk in device.SharedChunks)
            {
                if (chunk.Usage != usage) continue;
                if (chunk.Take(size, stride, out uint start)) return new() { Handle = chunk.Handle, Size = size, Offset = start, Shared = chunk };
                next = Math.Min(Math.Max(next, chunk.Size * 2), LastSharedChunk);
            }
            while (next < size * 2) next *= 2;
            var descriptor = N.BufferDescriptor.Init;
            descriptor.Size = next;
            descriptor.Usage = N.BufferUsage.CopyDst | N.BufferUsage.CopySrc |
                ((usage & GPUBufferUsageFlags.Index) != 0 ? N.BufferUsage.Index : N.BufferUsage.Vertex);
            nint handle = PopScopes(device, PushScopes(device) ? W.DeviceCreateBuffer(device.Handle, &descriptor) : 0, W.BufferRelease);
            if (handle == 0) return null;
            var added = new SharedChunk { Handle = handle, Size = next, Usage = usage };
            added.Free.Add((0, next));
            device.SharedChunks.Add(added);
            added.Take(size, stride, out uint first);
            return new() { Handle = handle, Size = size, Offset = first, Shared = added };
        }
    }

    // The queue runs copies and draws in order, so what earlier frames still draw may be overwritten by a later copy.
    private static void ReturnShared(Device device, Buffer buffer)
    {
        lock (device.SharedChunks)
        {
            var chunk = buffer.Shared!;
            chunk.Give((uint)buffer.Offset, (uint)buffer.Size);
            // Keep the last chunk of a kind, since a scene change usually fills it again.
            if (!chunk.Empty) return;
            foreach (var other in device.SharedChunks)
                if (other != chunk && other.Usage == chunk.Usage)
                {
                    device.SharedChunks.Remove(chunk);
                    W.BufferRelease(chunk.Handle);
                    return;
                }
        }
    }

    private static void ReleaseShared(Device device)
    {
        foreach (var chunk in device.SharedChunks) W.BufferRelease(chunk.Handle);
        device.SharedChunks.Clear();
    }

    /// <summary>How many buffers are parts of larger ones, how many larger ones hold them, and their bytes with the free room.</summary>
    public static (int Parts, int Chunks, long Bytes) GPUSharedBuffers(nint device)
    {
        var owner = Get<Device>(device);
        lock (owner.SharedChunks)
        {
            var (parts, bytes) = (0, 0L);
            foreach (var chunk in owner.SharedChunks) (parts, bytes) = (parts + chunk.Parts, bytes + chunk.Size);
            return (parts, owner.SharedChunks.Count, bytes);
        }
    }

    /// <summary>True when the buffer is a part of a larger one. Compute passes cannot bind it.</summary>
    public static bool IsGPUBufferShared(nint buffer) => Get<Buffer>(buffer).Shared != null;

    /// <summary>Where a buffer starts inside the larger one that it shares, in elements, or 0 for one of its own.</summary>
    public static uint GPUBufferElement(nint buffer, uint stride)
    {
        var part = Get<Buffer>(buffer);
        return part.Shared != null && part.Offset % stride == 0 ? (uint)(part.Offset / stride) : 0;
    }

    private static nint Whole(Buffer buffer) => buffer.Shared == null ? buffer.Handle
        : throw new InvalidOperationException("A shader cannot read a buffer created with a stride as storage.");

    // Bind the vertex and index buffers that the next draw reads. A direct draw reaches into a shared chunk through its
    // own offsets, so the chunk stays bound from one mesh to the next. The arguments of an indirect one are already on
    // the GPU, so its caller says where they start.
    private static void FlushBuffers(RenderPass pass, bool direct, GPUIndirectStart start = default)
    {
        if (!pass.BuffersDirty && pass.BuffersDirect == direct && pass.BuffersStart == start) return;
        pass.BuffersDirty = false;
        pass.BuffersDirect = direct;
        pass.BuffersStart = start;
        var pipeline = pass.Pipeline!;
        long vertex = direct ? Base(pass, pipeline, GPUVertexInputRate.Vertex) : 0;
        long instance = direct ? Base(pass, pipeline, GPUVertexInputRate.Instance) : 0;
        pass.BaseVertex = (int)vertex;
        pass.BaseInstance = (uint)instance;
        foreach (ref readonly var description in pipeline.Buffers.AsSpan())
        {
            uint slot = description.Slot;
            ref var wanted = ref pass.VertexBuffers[slot];
            if (wanted.Buffer is not { } buffer) continue;
            bool perVertex = description.InputRate == GPUVertexInputRate.Vertex;
            nint handle = buffer.Handle;
            ulong offset = (perVertex ? vertex : instance) != 0 ? 0 : buffer.Offset + wanted.Offset;
            if ((perVertex ? start.Vertex : start.Instance) is > 0 and var first)
                offset = Before(offset, (ulong)first * Stride(pass, pipeline, description));
            ref var bound = ref pass.BoundVertexBuffers[slot];
            if (bound == (handle, offset)) continue;
            bound = (handle, offset);
            W.RenderPassEncoderSetVertexBuffer(pass.Handle, slot, handle, offset, (buffer.Shared?.Size ?? buffer.Size) - offset);
        }
        pass.BaseIndex = 0;
        if (pass.IndexBuffer.Buffer is { } indices)
        {
            uint size = pass.IndexBuffer.Size == GPUIndexElementSize.IndexElementSize32Bit ? 4u : 2u;
            ulong offset = indices.Offset + pass.IndexBuffer.Offset;
            if (direct && indices.Shared != null && offset % size == 0)
            {
                pass.BaseIndex = (uint)(offset / size);
                offset = 0;
            }
            offset = Before(offset, (ulong)start.Index * size);
            var bound = (indices.Handle, offset, pass.IndexBuffer.Size);
            if (pass.BoundIndexBuffer == bound) return;
            pass.BoundIndexBuffer = bound;
            W.RenderPassEncoderSetIndexBuffer(pass.Handle, indices.Handle, size == 4 ? N.IndexFormat.Uint32 : N.IndexFormat.Uint16,
                offset, (indices.Shared?.Size ?? indices.Size) - offset);
        }
    }

    private static uint Stride(RenderPass pass, Pipeline pipeline, in GPUVertexBufferDescription description) =>
        pipeline.DrawsVertices && HoldsVertices(description) ? (uint)GPUVertexSize(pass.Layout)
        : pipeline.DrawsInstances && HoldsInstances(description) ? (uint)GPUInstanceSize(pass.InstanceLayout) : description.Pitch;

    private static ulong Before(ulong offset, ulong skipped) => offset >= skipped ? offset - skipped
        : throw new InvalidOperationException("An indirect draw starts after the beginning of a bound buffer.");

    // The element at which every buffer of one step rate starts inside its chunk or at its offset, or 0 when they do not
    // agree.
    private static long Base(RenderPass pass, Pipeline pipeline, GPUVertexInputRate rate)
    {
        long common = -1;
        foreach (ref readonly var description in pipeline.Buffers.AsSpan())
        {
            if (description.InputRate != rate) continue;
            ref var wanted = ref pass.VertexBuffers[description.Slot];
            if (wanted.Buffer is not { } buffer) return 0;
            uint stride = Stride(pass, pipeline, description);
            ulong offset = buffer.Offset + wanted.Offset;
            if (stride == 0 || offset % stride != 0) return 0;
            long first = (long)(offset / stride);
            if (common >= 0 && common != first) return 0;
            common = first;
        }
        return Math.Max(common, 0);
    }
}
