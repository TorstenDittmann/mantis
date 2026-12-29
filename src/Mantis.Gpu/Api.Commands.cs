using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    // The driver clears a mapped buffer when it creates it, so the first chunk of a submission is only as
    // large as the previous one needed.
    private const uint StagingChunk = 4 * 1024 * 1024, SmallStagingChunk = 256 * 1024;
    private const int UniformChunk = 1024 * 1024, UniformPoolLimit = 8;
    // A slot pushed with fewer bytes than its block still binds this many, zero-filled.
    private const int UniformFloor = 256;

    private static readonly bool MetalPacing = OperatingSystem.IsMacOS() || OperatingSystem.IsIOS();

    public static nint AcquireGPUCommandBuffer(nint device)
    {
        var owner = Get<Device>(device);
        // Metal may return no drawable for a covered window. In that case acquisition
        // provides no back pressure, yet every frame still submits its world passes.
        // Wait only for the oldest of three submissions, leaving the others in flight.
        if (MetalPacing && owner.WindowSubmissions.Count >= 3)
        {
            ulong oldest = owner.WindowSubmissions.Dequeue();
            N.Wgpu.DevicePoll(owner.Handle, 1, &oldest);
        }
        var descriptor = N.CommandEncoderDescriptor.Init;
        var commands = new CommandBuffer(owner) { Encoder = W.DeviceCreateCommandEncoder(owner.Handle, &descriptor) };
        if (commands.Encoder == 0) return 0;
        commands.Timing = owner.Timing?.Take();
        return Handle(commands);
    }

    public static bool CancelGPUCommandBuffer(nint commandBuffer)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        foreach (var (_, texture) in commands.Presents) ReleaseTexture(texture);
        foreach (var handle in commands.PresentHandles) Free(handle);
        Finish(commands, submit: false);
        Free(commandBuffer);
        return true;
    }

    public static bool SubmitGPUCommandBuffer(nint commandBuffer) => SubmitGPUCommandBuffer(commandBuffer, out _);

    /// <summary>Submit the frame and present its window images. Reports the Stopwatch ticks spent in the
    /// present calls, 0 when the submit thread makes them.</summary>
    public static bool SubmitGPUCommandBuffer(nint commandBuffer, out long presentTicks) =>
        SubmitGPUCommandBuffer(commandBuffer, out presentTicks, out _);

    internal static bool SubmitGPUCommandBuffer(nint commandBuffer, out long presentTicks, out GPUTransfers transfers)
    {
        presentTicks = 0;
        var commands = Get<CommandBuffer>(commandBuffer);
        // Snapshot before handing ownership to the submit thread. Each chunk's used prefix
        // is written exactly once, including browser chunks already unmapped by Stage.
        transfers = commands.Transfers;
        foreach (var chunk in commands.Staging) transfers.Staging(chunk.Used, W.IsBrowser);
        if (commands.Uniforms != null) transfers.Uniforms(commands.UniformUsed);
        var device = commands.Device;
        if (SubmitThread && commands.Presents.Count > 0)
        {
            Free(commandBuffer);
            (device.Submitter ??= new()).Take(commands);
            // What goes wrong in this frame is reported with the next one.
            return TakeErrors(device);
        }
        Drain(device);
        bool ok = FinishAndPresent(commands, out presentTicks);
        Free(commandBuffer);
        return ok && TakeErrors(device);
    }

    private static bool Finish(CommandBuffer commands, bool submit)
    {
        var device = commands.Device;
        ulong staged = 0;
        foreach (var chunk in commands.Staging)
        {
            staged += chunk.Used;
            if (chunk.Memory != 0) W.UnmapUpload(chunk.Buffer, chunk.Memory, submit ? chunk.Used : 0);
        }
        if (staged != 0) device.StagingChunk = FirstStagingChunk(staged);
        bool ok = true;
        if (submit)
        {
            if (commands.Uniforms is { } uniforms) WriteUniforms(device, uniforms, commands.UniformUsed);
            var descriptor = N.CommandBufferDescriptor.Init;
            nint finished = W.CommandEncoderFinish(commands.Encoder, &descriptor);
            if (finished != 0)
            {
                if (MetalPacing && commands.WindowFrame)
                    device.WindowSubmissions.Enqueue(N.Wgpu.QueueSubmitForIndex(device.Queue, 1, &finished));
                else W.QueueSubmit(device.Queue, 1, &finished);
                W.CommandBufferRelease(finished);
                commands.Timing?.Submitted(device.Queue);
                commands.Timing = null;
            }
            else ok = Fail("wgpuCommandEncoderFinish failed.");
        }
        commands.Timing?.Cancel();
        commands.Timing = null;
        W.CommandEncoderRelease(commands.Encoder);
        foreach (var chunk in commands.Staging) ReturnStaging(device, chunk);
        foreach (var group in commands.Groups) W.BindGroupRelease(group);
        // The queue orders later writes to these buffers after this submission, so the next frame can fill them.
        if (commands.Uniforms != null) Recycle(device, commands.Uniforms);
        foreach (var chunk in commands.FilledUniforms) Recycle(device, chunk);
        commands.Uniforms = null;
        commands.FilledUniforms.Clear();
        commands.Staging.Clear();
        commands.Groups.Clear();
        commands.GroupCache.Clear();
        commands.VertexUniforms.Return(ref device.SpareVertex);
        commands.FragmentUniforms.Return(ref device.SpareFragment);
        return ok;
    }

    internal static uint FirstStagingChunk(ulong used) =>
        (uint)Math.Clamp(System.Numerics.BitOperations.RoundUpToPowerOf2(used), SmallStagingChunk, StagingChunk);

    // Reserve aligned space in this command buffer's mapped upload memory.
    private static (nint Buffer, nint Memory, uint Offset) Stage(CommandBuffer commands, uint size, uint alignment)
    {
        if (commands.Staging.Count > 0)
        {
            // Keep the end of every chunk, including row padding and gaps before aligned copies.
            var last = commands.Staging[^1];
            uint offset = checked(last.Used + (alignment - 1)) / alignment * alignment;
            if (offset <= last.Capacity && size <= last.Capacity - offset)
            {
                last.Used = offset + size;
                return (last.Buffer, last.Memory, offset);
            }
            // A browser fills chunks in WebAssembly memory, which never shrinks again. Hand over a full one right away
            // instead of keeping all of them until the frame ends.
            if (W.IsBrowser && last.Memory != 0)
            {
                W.UnmapUpload(last.Buffer, last.Memory, last.Used);
                last.Memory = 0;
            }
        }
        uint chunk = Math.Max(commands.Staging.Count == 0 ? commands.Device.StagingChunk : StagingChunk, checked(size + 255) & ~255u);
        var taken = TakeStaging(commands.Device, chunk);
        taken.Used = size;
        commands.Staging.Add(taken);
        return (taken.Buffer, taken.Memory, 0);
    }

    public static nint BeginGPUCopyPass(nint commandBuffer) => Handle(new CopyPass { Commands = Get<CommandBuffer>(commandBuffer) });

    public static void EndGPUCopyPass(nint copyPass) => Free(copyPass);

    internal static (uint RowBytes, uint Rows) Footprint(GPUTextureFormat format, uint width, uint height)
    {
        var (bytes, block) = TexelSize(format);
        return ((width + block - 1) / block * bytes, (height + block - 1) / block);
    }

    public static void UploadToGPUTexture(nint copyPass, in GPUTextureTransferInfo source, in GPUTextureRegion destination, bool cycle) =>
        UploadToGPUTexture(copyPass, Get<TransferBuffer>(source.TransferBuffer).Memory + source.Offset, source.PixelsPerRow, source.RowsPerLayer, destination);

    /// <summary>Copy tightly packed texels into a texture without a transfer buffer.</summary>
    public static void UploadToGPUTexture(nint copyPass, ReadOnlySpan<byte> source, in GPUTextureRegion destination)
    {
        var texture = Get<Texture>(destination.Texture);
        var (rowBytes, rows) = Footprint(texture.Format, destination.W, destination.H);
        if (source.Length < (long)rowBytes * rows * (texture.Volume ? Math.Max(1, destination.D) : 1))
            throw new ArgumentException("Expected every texel of the region.", nameof(source));
        fixed (byte* texels = source) UploadToGPUTexture(copyPass, texels, 0, 0, destination);
    }

    private static void UploadToGPUTexture(nint copyPass, byte* texels, uint pixelsPerRow, uint rowsPerLayer, in GPUTextureRegion destination)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var texture = Get<Texture>(destination.Texture);
        if (texture.ArrayView != 0)
            throw new NotSupportedException("Populate depth array layers with render passes or texture copies.");
        var (rowBytes, rows) = Footprint(texture.Format, destination.W, destination.H);
        var (sourceRowBytes, sourceRows) = Footprint(texture.Format,
            pixelsPerRow != 0 ? pixelsPerRow : destination.W, rowsPerLayer != 0 ? rowsPerLayer : destination.H);
        uint aligned = (rowBytes + 255) & ~255u;
        // A 3D texture copies D slices, each rows high in the source and in the staging copy.
        uint slices = texture.Volume ? Math.Max(1, destination.D) : 1;
        var (buffer, staged, offset) = Stage(commands, aligned * rows * slices, 256);
        var memory = (byte*)staged;
        for (uint slice = 0; slice < slices; slice++)
            for (uint row = 0; row < rows; row++)
                System.Buffer.MemoryCopy(texels + (slice * sourceRows + row) * sourceRowBytes,
                    memory + offset + (slice * rows + row) * aligned, rowBytes, rowBytes);
        var from = new N.TexelCopyBufferInfo
        {
            Buffer = buffer,
            Layout = new N.TexelCopyBufferLayout { Offset = offset, BytesPerRow = aligned, RowsPerImage = rows }
        };
        var to = new N.TexelCopyTextureInfo
        {
            Texture = texture.Handle,
            MipLevel = destination.MipLevel,
            Origin = new N.Origin3D { X = destination.X, Y = destination.Y, Z = texture.Volume ? destination.Z : 0 },
            Aspect = N.TextureAspect.All
        };
        // A compressed copy covers whole blocks, clipped only by the level's own size.
        var (_, block) = TexelSize(texture.Format);
        uint levelWidth = Math.Max(1, texture.Width >> (int)destination.MipLevel);
        uint levelHeight = Math.Max(1, texture.Height >> (int)destination.MipLevel);
        var size = new N.Extent3D
        {
            Width = block > 1 ? Math.Min((destination.W + block - 1) / block * block, (levelWidth + block - 1) / block * block) : destination.W,
            Height = block > 1 ? Math.Min((destination.H + block - 1) / block * block, (levelHeight + block - 1) / block * block) : destination.H,
            DepthOrArrayLayers = slices
        };
        W.CommandEncoderCopyBufferToTexture(commands.Encoder, &from, &to, &size);
        commands.Transfers.TextureUpload(rowBytes, rows, slices);
    }

    public static void UploadToGPUBuffer(nint copyPass, in GPUTransferBufferLocation source, in GPUBufferRegion destination, bool cycle) =>
        new ReadOnlySpan<byte>(Get<TransferBuffer>(source.TransferBuffer).Memory + source.Offset, checked((int)destination.Size))
            .CopyTo(StageGPUBuffer(copyPass, destination));

    /// <summary>
    /// Record a copy into a buffer without a transfer buffer. The caller fills the returned upload memory completely, and
    /// before it records the next copy. The memory can be slow to read.
    /// </summary>
    public static Span<byte> StageGPUBuffer(nint copyPass, in GPUBufferRegion destination)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var buffer = Get<Buffer>(destination.Buffer);
        uint size = (destination.Size + 3u) & ~3u;
        var (staging, staged, offset) = Stage(commands, size, 16);
        W.CommandEncoderCopyBufferToBuffer(commands.Encoder, staging, offset, buffer.Handle, buffer.Offset + destination.Offset, size);
        commands.Transfers.BufferUpload(destination.Size, size);
        // A chunk used before still holds its old bytes, and the copy covers whole words.
        new Span<byte>((byte*)staged + offset + destination.Size, (int)(size - destination.Size)).Clear();
        return new((byte*)staged + offset, checked((int)destination.Size));
    }

    public static void CopyGPUBufferToBuffer(nint copyPass, in GPUBufferLocation source, in GPUBufferLocation destination,
        uint size, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var (from, to) = (Get<Buffer>(source.Buffer), Get<Buffer>(destination.Buffer));
        uint aligned = (size + 3u) & ~3u;
        W.CommandEncoderCopyBufferToBuffer(commands.Encoder, from.Handle, from.Offset + source.Offset,
            to.Handle, to.Offset + destination.Offset, aligned);
        commands.Transfers.DeviceCopyBytes += aligned;
    }

    /// <summary>Copy tight rows from the start of a buffer. Their length must be a multiple of 256 bytes.</summary>
    public static void CopyGPUBufferToTexture(nint copyPass, nint source, in GPUTextureRegion destination)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var (buffer, texture) = (Get<Buffer>(source), Get<Texture>(destination.Texture));
        var (rowBytes, rows) = Footprint(texture.Format, destination.W, destination.H);
        if (rowBytes % 256 != 0) throw new ArgumentException("Expected rows of a multiple of 256 bytes.", nameof(destination));
        var from = new N.TexelCopyBufferInfo
        {
            Buffer = Whole(buffer), Layout = new N.TexelCopyBufferLayout { Offset = 0, BytesPerRow = rowBytes, RowsPerImage = rows }
        };
        var to = new N.TexelCopyTextureInfo
        {
            Texture = texture.Handle, MipLevel = destination.MipLevel,
            Origin = new N.Origin3D { X = destination.X, Y = destination.Y, Z = destination.Layer }, Aspect = N.TextureAspect.All
        };
        var size = new N.Extent3D { Width = destination.W, Height = destination.H, DepthOrArrayLayers = 1 };
        W.CommandEncoderCopyBufferToTexture(commands.Encoder, &from, &to, &size);
        commands.Transfers.DeviceCopyBytes += (long)rowBytes * rows;
    }

    public static void CopyGPUTextureToTexture(nint copyPass, in GPUTextureLocation source, in GPUTextureLocation destination,
        uint w, uint h, uint d, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var texture = Get<Texture>(source.Texture);
        var from = new N.TexelCopyTextureInfo
        {
            Texture = texture.Handle, MipLevel = source.MipLevel,
            Origin = new N.Origin3D { X = source.X, Y = source.Y, Z = source.Layer }, Aspect = N.TextureAspect.All
        };
        var to = new N.TexelCopyTextureInfo
        {
            Texture = Get<Texture>(destination.Texture).Handle, MipLevel = destination.MipLevel,
            Origin = new N.Origin3D { X = destination.X, Y = destination.Y, Z = destination.Layer }, Aspect = N.TextureAspect.All
        };
        var size = new N.Extent3D { Width = w, Height = h, DepthOrArrayLayers = Math.Max(d, 1) };
        W.CommandEncoderCopyTextureToTexture(commands.Encoder, &from, &to, &size);
        var (rowBytes, rows) = Footprint(texture.Format, w, h);
        commands.Transfers.DeviceCopyBytes += (long)rowBytes * rows * size.DepthOrArrayLayers;
    }

    // Native diagnostic path. Gather the instanceCount word of every indexed indirect command in a single mapping.
    internal static void DownloadGPUInstanceCounts(nint commandBuffer, ReadOnlySpan<GPUBufferBinding> arguments, nint destination)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var transfer = Get<TransferBuffer>(destination);
        uint bytes = checked((uint)arguments.Length * 4);
        if (bytes == 0 || transfer.Size < bytes) throw new ArgumentException("Expected space for every indirect count.");
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = bytes + 4;
        descriptor.Usage = N.BufferUsage.CopyDst | N.BufferUsage.MapRead;
        nint buffer = W.DeviceCreateBuffer(commands.Device.Handle, &descriptor);
        transfer.Pending.Add(new Readback(buffer, 0, bytes, bytes, 1));
        for (int i = 0; i < arguments.Length; i++)
            W.CommandEncoderCopyBufferToBuffer(commands.Encoder, Get<Buffer>(arguments[i].Buffer).Handle, arguments[i].Offset + 4, buffer, (uint)i * 4, 4);
        commands.Transfers.ReadbackBytes += bytes;
        MarkReadback(commands, buffer, bytes);
    }

    public static void DownloadFromGPUTexture(nint copyPass, in GPUTextureRegion source, in GPUTextureTransferInfo destination)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var texture = Get<Texture>(source.Texture);
        if (source.Layer != 0 && (texture.ArrayView == 0 || source.Layer >= texture.Layers))
            throw new ArgumentOutOfRangeException(nameof(source));
        var transfer = Get<TransferBuffer>(destination.TransferBuffer);
        var (rowBytes, rows) = Footprint(texture.Format, source.W, source.H);
        uint aligned = (rowBytes + 255) & ~255u;
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = aligned * rows + 4;
        descriptor.Usage = N.BufferUsage.CopyDst | N.BufferUsage.MapRead;
        nint buffer = W.DeviceCreateBuffer(commands.Device.Handle, &descriptor);
        var from = new N.TexelCopyTextureInfo
        {
            Texture = texture.Handle, MipLevel = source.MipLevel,
            Origin = new N.Origin3D { X = source.X, Y = source.Y, Z = source.Layer },
            Aspect = texture.Depth ? N.TextureAspect.DepthOnly : N.TextureAspect.All
        };
        var to = new N.TexelCopyBufferInfo
        {
            Buffer = buffer, Layout = new N.TexelCopyBufferLayout { Offset = 0, BytesPerRow = aligned, RowsPerImage = rows }
        };
        var size = new N.Extent3D { Width = source.W, Height = source.H, DepthOrArrayLayers = 1 };
        W.CommandEncoderCopyTextureToBuffer(commands.Encoder, &from, &to, &size);
        commands.Transfers.ReadbackBytes += (long)rowBytes * rows;
        MarkReadback(commands, buffer, aligned * rows);
        transfer.Pending.Add(new Readback(buffer, destination.Offset, rowBytes, aligned, rows));
    }

    // The device writes this behind every readback. Metal can give up on a command buffer, for example when its memory
    // is full, and wgpu-native reports nothing: the readback just keeps its zeros.
    private const uint ReadbackMark = 0x4B52414D;

    private static void MarkReadback(CommandBuffer commands, nint readback, uint offset)
    {
        var (staging, memory, at) = Stage(commands, 4, 4);
        *(uint*)(memory + at) = ReadbackMark;
        W.CommandEncoderCopyBufferToBuffer(commands.Encoder, staging, at, readback, offset, 4);
        commands.Transfers.ReadbackMarker();
    }

    public static void PushGPUVertexUniformData(nint commandBuffer, uint slotIndex, ReadOnlySpan<byte> data, uint length) =>
        PushUniforms(Get<CommandBuffer>(commandBuffer), false, slotIndex, data[..(int)length]);

    public static void PushGPUFragmentUniformData(nint commandBuffer, uint slotIndex, ReadOnlySpan<byte> data, uint length) =>
        PushUniforms(Get<CommandBuffer>(commandBuffer), true, slotIndex, data[..(int)length]);

    private static void PushUniforms(CommandBuffer commands, bool fragment, uint slot, ReadOnlySpan<byte> data)
    {
        var stage = fragment ? commands.FragmentUniforms : commands.VertexUniforms;
        ref var block = ref stage.Slots[slot];
        // Many draws in a row push the block they already have.
        if (!block.Data.Push(data)) return;
        block.Placed = null;
        stage.Version++;
    }

    // The dynamic offsets in a bind group all address the same buffer. Rolling to a new chunk
    // between two slots would read the first slot's offset from the wrong buffer.
    internal static bool LayoutUniformGroup(int used, int capacity, uint alignment, ReadOnlySpan<int> sizes,
        Span<uint> offsets, out int end)
    {
        end = used;
        for (int i = 0; i < sizes.Length; i++)
        {
            uint offset = ((uint)end + alignment - 1) / alignment * alignment;
            offsets[i] = offset;
            end = checked((int)offset + sizes[i]);
        }
        if (end <= capacity) return false;
        uint start = offsets[0];
        for (int i = 0; i < sizes.Length; i++) offsets[i] -= start;
        end -= (int)start;
        return true;
    }

    // Give every slot a place in the current buffer. A slot keeps the place it has until its data changes, so a
    // new material copies its own block and not the large lighting block beside it.
    private static void PlaceUniforms(CommandBuffer commands, Span<UniformSlot> slots, Span<uint> offsets)
    {
        Span<int> sizes = stackalloc int[slots.Length], pending = stackalloc int[slots.Length];
        Span<uint> places = stackalloc uint[slots.Length];
        int count = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].Placed != null && slots[i].Placed == commands.Uniforms && slots[i].PlacedSize == slots[i].Size) continue;
            sizes[count] = slots[i].Size;
            pending[count++] = i;
        }
        if (LayoutUniformGroup(commands.UniformUsed, commands.Uniforms?.Data.Length ?? 0, commands.Device.UniformAlignment,
            sizes[..count], places, out int end))
        {
            // The offsets of a group address one buffer, so every slot moves to the new one.
            for (count = 0; count < slots.Length; count++) (sizes[count], pending[count]) = (slots[count].Size, count);
            LayoutUniformGroup(0, int.MaxValue, commands.Device.UniformAlignment, sizes, places, out end);
            // Earlier draws keep the groups that reference the previous buffer.
            if (commands.Uniforms is { } filled)
            {
                WriteUniforms(commands.Device, filled, commands.UniformUsed);
                commands.Transfers.Uniforms(commands.UniformUsed);
                commands.FilledUniforms.Add(filled);
            }
            commands.Uniforms = TakeUniforms(commands.Device, Math.Max(UniformChunk, end));
        }
        for (int i = 0; i < count; i++)
        {
            ref var slot = ref slots[pending[i]];
            var destination = commands.Uniforms!.Data.AsSpan((int)places[i], sizes[i]);
            // A slot that hasn't been pushed in this encoder must read as zero even on reuse.
            var source = slot.Data.Bytes;
            source.CopyTo(destination);
            destination[source.Length..].Clear();
            (slot.Placed, slot.PlacedSize, slot.Offset) = (commands.Uniforms, sizes[i], places[i]);
        }
        for (int i = 0; i < slots.Length; i++) offsets[i] = slots[i].Offset;
        commands.UniformUsed = end;
    }

    private static void WriteUniforms(Device device, UniformChunkBuffer chunk, int used)
    {
        fixed (byte* data = chunk.Data)
            W.QueueWriteBuffer(device.Queue, chunk.Buffer, 0, data, (nuint)used);
    }

    private static UniformChunkBuffer TakeUniforms(Device device, int size)
    {
        lock (device.UniformPool)
            if (size == UniformChunk && device.UniformPool.TryPop(out var pooled)) return pooled;
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = (ulong)size;
        descriptor.Usage = N.BufferUsage.Uniform | N.BufferUsage.CopyDst;
        nint buffer = W.DeviceCreateBuffer(device.Handle, &descriptor);
        if (buffer == 0) throw new InvalidOperationException("Could not allocate uniform memory.");
        return new UniformChunkBuffer(buffer, new byte[size]);
    }

    private static void Recycle(Device device, UniformChunkBuffer chunk)
    {
        lock (device.UniformPool)
            if (chunk.Data.Length == UniformChunk && device.UniformPool.Count < UniformPoolLimit)
            {
                device.UniformPool.Push(chunk);
                return;
            }
        ReleaseUniforms(chunk);
    }

    private static void ReleaseUniforms(UniformChunkBuffer chunk)
    {
        foreach (var group in chunk.Groups.Values) W.BindGroupRelease(group);
        W.BufferRelease(chunk.Buffer);
    }

    private static N.LoadOp Load(GPULoadOp op) => op == GPULoadOp.Load ? N.LoadOp.Load : N.LoadOp.Clear;

    public static nint BeginGPURenderPass(nint commandBuffer, ReadOnlySpan<GPUColorTargetInfo> colorTargetInfos,
        uint numColorTargets, in GPUDepthStencilTargetInfo depthStencilTargetInfo) =>
        BeginRenderPass(commandBuffer, colorTargetInfos[..(int)numColorTargets], depthStencilTargetInfo, true);

    public static nint BeginGPURenderPass(nint commandBuffer, ReadOnlySpan<GPUColorTargetInfo> colorTargetInfos,
        uint numColorTargets, nint depthStencilTargetInfo) =>
        BeginRenderPass(commandBuffer, colorTargetInfos[..(int)numColorTargets], default, false);

    public static nint BeginGPURenderPass(nint commandBuffer, nint colorTargetInfos, uint numColorTargets,
        in GPUDepthStencilTargetInfo depthStencilTargetInfo) =>
        BeginRenderPass(commandBuffer, [], depthStencilTargetInfo, true);

    private static nint BeginRenderPass(nint commandBuffer, ReadOnlySpan<GPUColorTargetInfo> colors,
        in GPUDepthStencilTargetInfo depth, bool hasDepth)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var attachments = stackalloc N.RenderPassColorAttachment[Math.Max(colors.Length, 1)];
        uint samples = 1;
        for (int i = 0; i < colors.Length; i++)
        {
            var info = colors[i];
            var texture = Get<Texture>(info.Texture);
            samples = texture.Samples;
            attachments[i] = N.RenderPassColorAttachment.Init;
            attachments[i].View = texture.LevelView(info.MipLevel);
            attachments[i].LoadOp = Load(info.LoadOp);
            attachments[i].StoreOp = info.StoreOp is GPUStoreOp.Store or GPUStoreOp.ResolveAndStore ? N.StoreOp.Store : N.StoreOp.Discard;
            attachments[i].ClearValue = new N.Color { R = info.ClearColor.R, G = info.ClearColor.G, B = info.ClearColor.B, A = info.ClearColor.A };
            if (info.StoreOp is GPUStoreOp.Resolve or GPUStoreOp.ResolveAndStore && info.ResolveTexture != 0)
                attachments[i].ResolveTarget = Get<Texture>(info.ResolveTexture).LevelView(info.ResolveMipLevel);
        }
        var depthAttachment = N.RenderPassDepthStencilAttachment.Init;
        var descriptor = N.RenderPassDescriptor.Init;
        var writes = N.PassTimestampWrites.Init;
        if (commands.Timing?.Next(commands.TimingSlot) is { } query)
        {
            writes.QuerySet = commands.Timing.QuerySet;
            (writes.BeginningOfPassWriteIndex, writes.EndOfPassWriteIndex) = (query, query + 1);
            descriptor.TimestampWrites = &writes;
        }
        descriptor.ColorAttachmentCount = (nuint)colors.Length;
        descriptor.ColorAttachments = colors.Length > 0 ? attachments : null;
        if (hasDepth && depth.Texture != 0)
        {
            var texture = Get<Texture>(depth.Texture);
            samples = texture.Samples;
            depthAttachment.View = texture.DepthLayer(depth.Layer);
            depthAttachment.DepthLoadOp = Load(depth.LoadOp);
            depthAttachment.DepthStoreOp = depth.StoreOp == GPUStoreOp.Store ? N.StoreOp.Store : N.StoreOp.Discard;
            depthAttachment.DepthClearValue = depth.ClearDepth;
            descriptor.DepthStencilAttachment = &depthAttachment;
        }
        nint pass = W.CommandEncoderBeginRenderPass(commands.Encoder, &descriptor);
        if (pass == 0) { Fail("wgpuCommandEncoderBeginRenderPass failed."); return 0; }
        if (!commands.Device.IdlePasses.TryPop(out var state)) state = new RenderPass();
        (state.Commands, state.Handle, state.SampleCount) = (commands, pass, samples);
        return Handle(state);
    }

    public static void EndGPURenderPass(nint renderPass)
    {
        var pass = Get<RenderPass>(renderPass);
        W.RenderPassEncoderEnd(pass.Handle);
        W.RenderPassEncoderRelease(pass.Handle);
        Free(renderPass);
        var idle = pass.Commands.Device.IdlePasses;
        pass.Reset();
        idle.Push(pass);
    }

    public static void BindGPUGraphicsPipeline(nint renderPass, nint graphicsPipeline)
    {
        var pass = Get<RenderPass>(renderPass);
        var pipeline = Get<Pipeline>(graphicsPipeline);
        if (pass.Pipeline == pipeline) return;
        pass.Pipeline = pipeline;
        pass.Variant = null;
        pass.TexturesDirty = pass.BuffersDirty = true;
        pass.VertexVersion = pass.FragmentVersion = -1;
    }

    public static void BindGPUFragmentSamplers(nint renderPass, uint firstSlot, ReadOnlySpan<GPUTextureSamplerBinding> bindings,
        uint numBindings)
    {
        var pass = Get<RenderPass>(renderPass);
        bindings[..(int)numBindings].CopyTo(pass.FragmentTextures.AsSpan((int)firstSlot));
        pass.TexturesDirty = true;
    }

    public static void BindGPUVertexSamplers(nint renderPass, uint firstSlot, ReadOnlySpan<GPUTextureSamplerBinding> bindings,
        uint numBindings)
    {
        var pass = Get<RenderPass>(renderPass);
        bindings[..(int)numBindings].CopyTo(pass.VertexTextures.AsSpan((int)firstSlot));
        pass.TexturesDirty = true;
    }

    public static void BindGPUVertexBuffers(nint renderPass, uint firstSlot, ReadOnlySpan<GPUBufferBinding> bindings, uint numBindings)
    {
        var pass = Get<RenderPass>(renderPass);
        for (int i = 0; i < numBindings; i++)
        {
            ref var wanted = ref pass.VertexBuffers[firstSlot + i];
            if (wanted.Handle == bindings[i].Buffer && wanted.Offset == bindings[i].Offset) continue;
            wanted = (bindings[i].Buffer, Get<Buffer>(bindings[i].Buffer), bindings[i].Offset);
            pass.BuffersDirty = true;
        }
    }

    public static void BindGPUIndexBuffer(nint renderPass, in GPUBufferBinding binding, GPUIndexElementSize indexElementSize)
    {
        var pass = Get<RenderPass>(renderPass);
        ref var wanted = ref pass.IndexBuffer;
        if (wanted.Handle == binding.Buffer && wanted.Offset == binding.Offset && wanted.Size == indexElementSize) return;
        wanted = (binding.Buffer, Get<Buffer>(binding.Buffer), binding.Offset, indexElementSize);
        pass.BuffersDirty = true;
    }

    public static void SetGPUViewport(nint renderPass, in GPUViewport viewport)
    {
        var pass = Get<RenderPass>(renderPass);
        W.RenderPassEncoderSetViewport(pass.Handle, viewport.X, viewport.Y, viewport.W, viewport.H, viewport.MinDepth, viewport.MaxDepth);
    }

    public static void DrawGPUPrimitives(nint renderPass, uint numVertices, uint numInstances, uint firstVertex, uint firstInstance)
    {
        var pass = Get<RenderPass>(renderPass);
        if (!Flush(pass)) return;
        FlushBuffers(pass, direct: true);
        W.RenderPassEncoderDraw(pass.Handle, numVertices, numInstances, firstVertex + (uint)pass.BaseVertex, firstInstance + pass.BaseInstance);
    }

    public static void DrawGPUIndexedPrimitives(nint renderPass, uint numIndices, uint numInstances, uint firstIndex,
        int vertexOffset, uint firstInstance)
    {
        var pass = Get<RenderPass>(renderPass);
        if (!Flush(pass)) return;
        FlushBuffers(pass, direct: true);
        W.RenderPassEncoderDrawIndexed(pass.Handle, numIndices, numInstances, firstIndex + pass.BaseIndex, vertexOffset + pass.BaseVertex,
            firstInstance + pass.BaseInstance);
    }

    /// <summary>
    /// Draw with five 32-bit indexed arguments written by a preceding compute pass. Pass the start that they hold, from
    /// <see cref="GPUBufferElement"/>: the draw then finds its bound buffers inside the larger ones they share, which stay
    /// bound for the next draw.
    /// </summary>
    public static void DrawGPUIndexedPrimitivesIndirect(nint renderPass, nint arguments, uint offset, GPUIndirectStart start = default)
    {
        var pass = Get<RenderPass>(renderPass);
        var buffer = Get<Buffer>(arguments);
        if ((offset & 3) != 0 || (ulong)offset + 20 > buffer.Size) throw new ArgumentOutOfRangeException(nameof(offset));
        if (!Flush(pass)) return;
        FlushBuffers(pass, direct: false, start);
        W.RenderPassEncoderDrawIndexedIndirect(pass.Handle, buffer.Handle, offset);
    }

    // Bind the pipeline variant, textures and uniforms the next draw needs. False leaves the draw out: the device is
    // only planning which pipelines the frame needs.
    private static bool Flush(RenderPass pass)
    {
        var pipeline = pass.Pipeline ?? throw new InvalidOperationException("Draw without a pipeline.");
        var commands = pass.Commands;
        var device = commands.Device;
        if (device.Plan.Recording)
        {
            PlanVariant(pipeline, Signature(pipeline.Fragment, pass.FragmentTextures),
                VertexSignature(pass, pipeline));
            return false;
        }
        if (pass.TexturesDirty || pass.Variant == null)
        {
            var variant = Build(pipeline, Signature(pipeline.Fragment, pass.FragmentTextures),
                VertexSignature(pass, pipeline))
                ?? throw new InvalidOperationException($"Pipeline variant failed: {GetError()}");
            if (variant != pass.Variant)
            {
                W.RenderPassEncoderSetPipeline(pass.Handle, variant.Handle);
                if (variant.BuildNumber > 0)
                {
                    var builds = device.Pipelines.Builds;
                    int index = variant.BuildNumber - 1;
                    builds[index] = builds[index] with { Drawn = true };
                    variant.BuildNumber = 0;
                }
                pass.Variant = variant;
                pass.VertexVersion = pass.FragmentVersion = -1;
            }
            SetGroup(pass, 0,
                TextureGroup(commands, variant.VertexTextures, pass.VertexTextures, pipeline.Vertex,
                    pipeline.DrawsInstances && pass.InstanceLayout != GPUInstanceLayout.Full ? pass.Instances.Buffer : null), 0, null);
            SetGroup(pass, 2,
                TextureGroup(commands, variant.FragmentTextures, pass.FragmentTextures, pipeline.Fragment), 0, null);
            pass.TexturesDirty = false;
        }
        // Materials change the vertex block for most draws, while the much larger fragment block stays.
        if (pass.VertexVersion != commands.VertexUniforms.Version)
        {
            BindUniforms(pass, 1, pipeline.VertexUniforms, pipeline.Vertex.Uniforms, commands.VertexUniforms);
            pass.VertexVersion = commands.VertexUniforms.Version;
        }
        if (pass.FragmentVersion != commands.FragmentUniforms.Version)
        {
            BindUniforms(pass, 3, pipeline.FragmentUniforms, pipeline.Fragment.Uniforms, commands.FragmentUniforms);
            pass.FragmentVersion = commands.FragmentUniforms.Version;
        }
        return true;
    }

    // A pass keeps its groups when the pipeline changes, so only a different group needs a call.
    private static void SetGroup(RenderPass pass, uint index, nint group, uint count, uint* offsets)
    {
        var wanted = (group, count > 0 ? offsets[0] : 0, count > 1 ? offsets[1] : 0, count > 2 ? offsets[2] : 0, count > 3 ? offsets[3] : 0);
        ref var bound = ref pass.BoundGroups[index];
        if (bound == wanted) return;
        bound = wanted;
        W.RenderPassEncoderSetBindGroup(pass.Handle, index, group, count, offsets);
    }

    private static void BindUniforms(RenderPass pass, uint group, nint layout, uint count, UniformStage stage)
    {
        var commands = pass.Commands;
        if (count == 0)
        {
            SetGroup(pass, group, commands.Device.EmptyGroup, 0, null);
            return;
        }
        var offsets = stackalloc uint[(int)count];
        Span<nint> key = stackalloc nint[(int)count];
        var slots = stage.Slots.AsSpan(0, (int)count);
        for (int i = 0; i < count; i++) key[i] = slots[i].Size;
        PlaceUniforms(commands, slots, new Span<uint>(offsets, (int)count));
        var uniforms = commands.Uniforms!;
        var groups = uniforms.Groups.GetAlternateLookup<GroupItems>();
        var items = new GroupItems(layout, key);
        if (!groups.TryGetValue(items, out var bindGroup))
        {
            var entries = stackalloc N.BindGroupEntry[(int)count];
            for (int i = 0; i < count; i++)
            {
                entries[i] = N.BindGroupEntry.Init;
                entries[i].Binding = (uint)i;
                entries[i].Buffer = uniforms.Buffer;
                entries[i].Offset = 0;
                entries[i].Size = (ulong)slots[i].Size;
            }
            var descriptor = N.BindGroupDescriptor.Init;
            descriptor.Layout = layout;
            descriptor.EntryCount = count;
            descriptor.Entries = entries;
            bindGroup = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
            groups[items] = bindGroup;
        }
        SetGroup(pass, group, bindGroup, count, offsets);
    }

    private static nint TextureGroup(CommandBuffer commands, nint layout, GPUTextureSamplerBinding[] bindings, Shader shader,
        Buffer? instances = null)
    {
        uint count = shader.Samplers;
        var device = commands.Device;
        if (count == 0 && instances == null) return device.EmptyGroup;
        Span<nint> items = stackalloc nint[(int)count * 2 + (instances != null ? 1 : 0)];
        for (int i = 0; i < count; i++)
        {
            if (bindings[i].Texture == 0 || bindings[i].Sampler == 0)
                throw new InvalidOperationException($"Sampler slot {i} is unbound.");
            var texture = Get<Texture>(bindings[i].Texture);
            var sampler = Get<Sampler>(bindings[i].Sampler);
            items[2 * i] = (shader.DepthArrays & (1u << i)) == 0 ? texture.View : texture.ArrayView;
            // An unfilterable texture takes a nearest sampler with the same wrapping.
            items[2 * i + 1] = texture.Unfilterable && sampler.Filtering ? Unfiltered(device, sampler.Address) : sampler.Handle;
        }
        if (instances != null) items[^1] = Whole(instances);
        lock (device.TextureGroups)
        {
            var groups = device.TextureGroups.GetAlternateLookup<GroupItems>();
            if (groups.TryGetValue(new GroupItems(layout, items), out var group)) return group;
            group = CreateTextureGroup(device, layout, items);
            if (group == 0) return 0;
            var kept = new GroupKey(layout, items.ToArray());
            device.TextureGroups[kept] = group;
            for (int i = 0; i < count; i++)
            {
                Keep(Get<Texture>(bindings[i].Texture), device, kept);
                Keep(Get<Sampler>(bindings[i].Sampler), device, kept);
            }
            if (instances != null) Keep(instances, device, kept);
            return group;
        }
    }

    // Remember a group with something it names. Hold the lock on the device's groups.
    private static void Keep(Bindable item, Device device, GroupKey key)
    {
        item.GroupsOn = device;
        // A sampler outlives the textures it is bound with, so forget groups that went with those now and then.
        if (item.Groups is { Count: >= 256 } old && System.Numerics.BitOperations.IsPow2(old.Count))
            old.RemoveAll(kept => !device.TextureGroups.ContainsKey(kept));
        // One group can name a texture or a sampler in several slots.
        if (item.Groups is not { Count: > 0 } keys || !ReferenceEquals(keys[^1], key)) (item.Groups ??= []).Add(key);
    }

    private static nint CreateTextureGroup(Device device, nint layout, ReadOnlySpan<nint> items)
    {
        // The last of an odd number is a storage buffer.
        int count = items.Length;
        var entries = stackalloc N.BindGroupEntry[count];
        for (int i = 0; i < count; i++)
        {
            entries[i] = N.BindGroupEntry.Init;
            entries[i].Binding = (uint)i;
            if (i == count - 1 && i % 2 == 0) entries[i].Buffer = items[i];
            else if (i % 2 == 0) entries[i].TextureView = items[i];
            else entries[i].Sampler = items[i];
        }
        var descriptor = N.BindGroupDescriptor.Init;
        descriptor.Layout = layout;
        descriptor.EntryCount = (nuint)count;
        descriptor.Entries = entries;
        return W.DeviceCreateBindGroup(device.Handle, &descriptor);
    }

    private static nint Unfiltered(Device device, GPUSamplerAddressMode mode)
    {
        if (device.Unfiltered.TryGetValue(mode, out var sampler)) return sampler;
        var descriptor = N.SamplerDescriptor.Init;
        descriptor.AddressModeU = descriptor.AddressModeV = descriptor.AddressModeW = Address(mode);
        descriptor.MinFilter = descriptor.MagFilter = N.FilterMode.Nearest;
        descriptor.MipmapFilter = N.MipmapFilterMode.Nearest;
        sampler = W.DeviceCreateSampler(device.Handle, &descriptor);
        device.Unfiltered[mode] = sampler;
        return sampler;
    }
}
