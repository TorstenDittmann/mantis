using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    private const uint StagingChunk = 4 * 1024 * 1024;
    private const int UniformChunk = 1024 * 1024;
    // A slot pushed with fewer bytes than its block still binds this many, zero-filled.
    private const int UniformFloor = 256;

    public static nint AcquireGPUCommandBuffer(nint device)
    {
        var owner = Get<Device>(device);
        // Metal may return no drawable for a covered window. In that case acquisition
        // provides no back pressure, yet every frame still submits its world passes.
        // Wait only for the oldest of three submissions, leaving the others in flight.
        if (OperatingSystem.IsMacOS() && owner.WindowSubmissions.Count >= 3)
        {
            ulong oldest = owner.WindowSubmissions.Dequeue();
            N.Wgpu.DevicePoll(owner.Handle, 1, &oldest);
        }
        var descriptor = N.CommandEncoderDescriptor.Init;
        var commands = new CommandBuffer { Device = owner, Encoder = W.DeviceCreateCommandEncoder(owner.Handle, &descriptor) };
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

    public static bool SubmitGPUCommandBuffer(nint commandBuffer)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var device = commands.Device;
        bool ok = Finish(commands, submit: true);
        foreach (var (window, texture) in commands.Presents)
        {
            if (ok) W.SurfacePresent(window.Surface);
            ReleaseTexture(texture);
        }
        foreach (var handle in commands.PresentHandles) Free(handle);
        Free(commandBuffer);
        return ok && TakeErrors(device);
    }

    private static bool Finish(CommandBuffer commands, bool submit)
    {
        var device = commands.Device;
        foreach (var chunk in commands.Staging)
            W.UnmapUpload(chunk.Buffer, chunk.Memory, submit ? chunk.Used : 0);
        bool ok = true;
        if (submit)
        {
            if (commands.UniformBuffer != 0 && commands.UniformUsed > 0)
                fixed (byte* data = commands.UniformData)
                    W.QueueWriteBuffer(device.Queue, commands.UniformBuffer, 0, data, (nuint)commands.UniformUsed);
            commands.Timing?.Resolve(commands.Encoder);
            var descriptor = N.CommandBufferDescriptor.Init;
            nint finished = W.CommandEncoderFinish(commands.Encoder, &descriptor);
            if (finished != 0)
            {
                if (OperatingSystem.IsMacOS() && commands.WindowFrame)
                    device.WindowSubmissions.Enqueue(N.Wgpu.QueueSubmitForIndex(device.Queue, 1, &finished));
                else W.QueueSubmit(device.Queue, 1, &finished);
                W.CommandBufferRelease(finished);
                commands.Timing?.Submitted();
                commands.Timing = null;
            }
            else ok = Fail("wgpuCommandEncoderFinish failed.");
        }
        commands.Timing?.Cancel();
        commands.Timing = null;
        W.CommandEncoderRelease(commands.Encoder);
        foreach (var chunk in commands.Staging) W.BufferRelease(chunk.Buffer);
        foreach (var group in commands.Groups) W.BindGroupRelease(group);
        if (commands.UniformBuffer != 0) W.BufferRelease(commands.UniformBuffer);
        foreach (var buffer in commands.Released) W.BufferRelease(buffer);
        commands.Staging.Clear();
        commands.Groups.Clear();
        commands.GroupCache.Clear();
        return ok;
    }

    // Reserve aligned space in this command buffer's mapped upload memory.
    private static (nint Buffer, nint Memory, uint Offset) Stage(CommandBuffer commands, uint size, uint alignment)
    {
        if (commands.Staging.Count > 0)
        {
            // Keep the end of every chunk, including row padding and gaps before aligned copies.
            ref var last = ref CollectionsMarshal.AsSpan(commands.Staging)[^1];
            uint offset = checked(last.Used + (alignment - 1)) / alignment * alignment;
            if (offset <= last.Capacity && size <= last.Capacity - offset)
            {
                last.Used = offset + size;
                return (last.Buffer, last.Memory, offset);
            }
        }
        uint chunk = Math.Max(StagingChunk, checked(size + 255) & ~255u);
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = chunk;
        descriptor.Usage = N.BufferUsage.CopySrc | N.BufferUsage.MapWrite;
        descriptor.MappedAtCreation = 1;
        nint created = W.DeviceCreateBuffer(commands.Device.Handle, &descriptor);
        if (created == 0) throw new InvalidOperationException("Could not allocate upload memory.");
        nint mapped = W.MapUpload(created, chunk);
        commands.Staging.Add((created, mapped, chunk, size));
        return (created, mapped, 0);
    }

    public static nint BeginGPUCopyPass(nint commandBuffer) => Handle(new CopyPass { Commands = Get<CommandBuffer>(commandBuffer) });

    public static void EndGPUCopyPass(nint copyPass) => Free(copyPass);

    private static (uint RowBytes, uint Rows) Footprint(GPUTextureFormat format, uint width, uint height)
    {
        var (bytes, block) = TexelSize(format);
        return ((width + block - 1) / block * bytes, (height + block - 1) / block);
    }

    public static void UploadToGPUTexture(nint copyPass, in GPUTextureTransferInfo source, in GPUTextureRegion destination, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var transfer = Get<TransferBuffer>(source.TransferBuffer);
        var texture = Get<Texture>(destination.Texture);
        if (texture.ArrayView != 0)
            throw new NotSupportedException("Populate depth array layers with render passes or texture copies.");
        var (rowBytes, rows) = Footprint(texture.Format, destination.W, destination.H);
        var (sourceRowBytes, sourceRows) = Footprint(texture.Format,
            source.PixelsPerRow != 0 ? source.PixelsPerRow : destination.W, source.RowsPerLayer != 0 ? source.RowsPerLayer : destination.H);
        uint aligned = (rowBytes + 255) & ~255u;
        // A 3D texture copies D slices, each rows high in the source and in the staging copy.
        uint slices = texture.Volume ? Math.Max(1, destination.D) : 1;
        var (buffer, staged, offset) = Stage(commands, aligned * rows * slices, 256);
        var memory = (byte*)staged;
        for (uint slice = 0; slice < slices; slice++)
            for (uint row = 0; row < rows; row++)
                System.Buffer.MemoryCopy(transfer.Memory + source.Offset + (slice * sourceRows + row) * sourceRowBytes,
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
    }

    public static void UploadToGPUBuffer(nint copyPass, in GPUTransferBufferLocation source, in GPUBufferRegion destination, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var transfer = Get<TransferBuffer>(source.TransferBuffer);
        var buffer = Get<Buffer>(destination.Buffer);
        uint size = (destination.Size + 3u) & ~3u;
        var (staging, staged, offset) = Stage(commands, size, 16);
        var memory = (byte*)staged;
        System.Buffer.MemoryCopy(transfer.Memory + source.Offset, memory + offset, destination.Size, destination.Size);
        W.CommandEncoderCopyBufferToBuffer(commands.Encoder, staging, offset, buffer.Handle, destination.Offset, size);
    }

    public static void CopyGPUBufferToBuffer(nint copyPass, in GPUBufferLocation source, in GPUBufferLocation destination,
        uint size, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        W.CommandEncoderCopyBufferToBuffer(commands.Encoder, Get<Buffer>(source.Buffer).Handle, source.Offset,
            Get<Buffer>(destination.Buffer).Handle, destination.Offset, (size + 3u) & ~3u);
    }

    public static void CopyGPUTextureToTexture(nint copyPass, in GPUTextureLocation source, in GPUTextureLocation destination,
        uint w, uint h, uint d, bool cycle)
    {
        var commands = Get<CopyPass>(copyPass).Commands;
        var from = new N.TexelCopyTextureInfo
        {
            Texture = Get<Texture>(source.Texture).Handle, MipLevel = source.MipLevel,
            Origin = new N.Origin3D { X = source.X, Y = source.Y, Z = source.Layer }, Aspect = N.TextureAspect.All
        };
        var to = new N.TexelCopyTextureInfo
        {
            Texture = Get<Texture>(destination.Texture).Handle, MipLevel = destination.MipLevel,
            Origin = new N.Origin3D { X = destination.X, Y = destination.Y, Z = destination.Layer }, Aspect = N.TextureAspect.All
        };
        var size = new N.Extent3D { Width = w, Height = h, DepthOrArrayLayers = Math.Max(d, 1) };
        W.CommandEncoderCopyTextureToTexture(commands.Encoder, &from, &to, &size);
    }

    // Native diagnostic path. Gather the instanceCount word of every indexed indirect command in a single mapping.
    internal static void DownloadGPUInstanceCounts(nint commandBuffer, ReadOnlySpan<nint> arguments, nint destination)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var transfer = Get<TransferBuffer>(destination);
        uint bytes = checked((uint)arguments.Length * 4);
        if (bytes == 0 || transfer.Size < bytes) throw new ArgumentException("Expected space for every indirect count.");
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = bytes;
        descriptor.Usage = N.BufferUsage.CopyDst | N.BufferUsage.MapRead;
        nint buffer = W.DeviceCreateBuffer(commands.Device.Handle, &descriptor);
        transfer.Pending.Add(new Readback(buffer, 0, bytes, bytes, 1));
        for (int i = 0; i < arguments.Length; i++)
            W.CommandEncoderCopyBufferToBuffer(commands.Encoder, Get<Buffer>(arguments[i]).Handle, 4, buffer, (uint)i * 4, 4);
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
        descriptor.Size = aligned * rows;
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
        transfer.Pending.Add(new Readback(buffer, destination.Offset, rowBytes, aligned, rows));
    }

    public static void PushGPUVertexUniformData(nint commandBuffer, uint slotIndex, ReadOnlySpan<byte> data, uint length) =>
        PushUniforms(Get<CommandBuffer>(commandBuffer), false, slotIndex, data[..(int)length]);

    public static void PushGPUFragmentUniformData(nint commandBuffer, uint slotIndex, ReadOnlySpan<byte> data, uint length) =>
        PushUniforms(Get<CommandBuffer>(commandBuffer), true, slotIndex, data[..(int)length]);

    private static void PushUniforms(CommandBuffer commands, bool fragment, uint slot, ReadOnlySpan<byte> data)
    {
        var slots = fragment ? commands.FragmentUniforms : commands.VertexUniforms;
        var lengths = fragment ? commands.FragmentLengths : commands.VertexLengths;
        if (slots[slot] == null || slots[slot].Length < data.Length) slots[slot] = new byte[Math.Max(data.Length, UniformFloor)];
        data.CopyTo(slots[slot]);
        slots[slot].AsSpan(data.Length).Clear();
        lengths[slot] = Math.Max(lengths[slot], data.Length);
        commands.UniformVersion++;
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

    private static void ReserveUniformGroup(CommandBuffer commands, byte[][] slots, ReadOnlySpan<int> sizes, Span<uint> offsets)
    {
        if (LayoutUniformGroup(commands.UniformUsed, commands.UniformData.Length, commands.Device.UniformAlignment,
            sizes, offsets, out int end))
        {
            // Start a fresh buffer. Earlier draws keep the groups that reference the previous one.
            if (commands.UniformBuffer != 0)
            {
                fixed (byte* bytes = commands.UniformData)
                    W.QueueWriteBuffer(commands.Device.Queue, commands.UniformBuffer, 0, bytes, (nuint)commands.UniformUsed);
                commands.Released.Add(commands.UniformBuffer);
            }
            int size = Math.Max(UniformChunk, end);
            var descriptor = N.BufferDescriptor.Init;
            descriptor.Size = (ulong)size;
            descriptor.Usage = N.BufferUsage.Uniform | N.BufferUsage.CopyDst;
            commands.UniformBuffer = W.DeviceCreateBuffer(commands.Device.Handle, &descriptor);
            commands.UniformData = new byte[size];
            commands.GroupCache.Clear();
        }
        for (int i = 0; i < sizes.Length; i++)
        {
            var destination = commands.UniformData.AsSpan((int)offsets[i], sizes[i]);
            var source = slots[i].AsSpan(0, Math.Min(slots[i].Length, sizes[i]));
            source.CopyTo(destination);
            destination[source.Length..].Clear();
        }
        commands.UniformUsed = end;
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
        return Handle(new RenderPass { Commands = commands, Handle = pass, SampleCount = samples });
    }

    public static void EndGPURenderPass(nint renderPass)
    {
        var pass = Get<RenderPass>(renderPass);
        W.RenderPassEncoderEnd(pass.Handle);
        W.RenderPassEncoderRelease(pass.Handle);
        Free(renderPass);
    }

    public static void BindGPUGraphicsPipeline(nint renderPass, nint graphicsPipeline)
    {
        var pass = Get<RenderPass>(renderPass);
        var pipeline = Get<Pipeline>(graphicsPipeline);
        if (pass.Pipeline == pipeline) return;
        pass.Pipeline = pipeline;
        pass.Variant = null;
        pass.TexturesDirty = true;
        pass.UniformVersion = -1;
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
            var buffer = Get<Buffer>(bindings[i].Buffer);
            W.RenderPassEncoderSetVertexBuffer(pass.Handle, firstSlot + (uint)i, buffer.Handle, bindings[i].Offset,
                buffer.Size - bindings[i].Offset);
        }
    }

    public static void BindGPUIndexBuffer(nint renderPass, in GPUBufferBinding binding, GPUIndexElementSize indexElementSize)
    {
        var pass = Get<RenderPass>(renderPass);
        var buffer = Get<Buffer>(binding.Buffer);
        W.RenderPassEncoderSetIndexBuffer(pass.Handle, buffer.Handle,
            indexElementSize == GPUIndexElementSize.IndexElementSize32Bit ? N.IndexFormat.Uint32 : N.IndexFormat.Uint16,
            binding.Offset, buffer.Size - binding.Offset);
    }

    public static void SetGPUViewport(nint renderPass, in GPUViewport viewport)
    {
        var pass = Get<RenderPass>(renderPass);
        W.RenderPassEncoderSetViewport(pass.Handle, viewport.X, viewport.Y, viewport.W, viewport.H, viewport.MinDepth, viewport.MaxDepth);
    }

    public static void DrawGPUPrimitives(nint renderPass, uint numVertices, uint numInstances, uint firstVertex, uint firstInstance)
    {
        var pass = Get<RenderPass>(renderPass);
        Flush(pass);
        W.RenderPassEncoderDraw(pass.Handle, numVertices, numInstances, firstVertex, firstInstance);
    }

    public static void DrawGPUIndexedPrimitives(nint renderPass, uint numIndices, uint numInstances, uint firstIndex,
        int vertexOffset, uint firstInstance)
    {
        var pass = Get<RenderPass>(renderPass);
        Flush(pass);
        W.RenderPassEncoderDrawIndexed(pass.Handle, numIndices, numInstances, firstIndex, vertexOffset, firstInstance);
    }

    /// <summary>Draw with five 32-bit indexed arguments written by a preceding compute pass.</summary>
    public static void DrawGPUIndexedPrimitivesIndirect(nint renderPass, nint arguments, uint offset)
    {
        var pass = Get<RenderPass>(renderPass);
        var buffer = Get<Buffer>(arguments);
        if ((offset & 3) != 0 || (ulong)offset + 20 > buffer.Size) throw new ArgumentOutOfRangeException(nameof(offset));
        Flush(pass);
        W.RenderPassEncoderDrawIndexedIndirect(pass.Handle, buffer.Handle, offset);
    }

    // Bind the pipeline variant, textures and uniforms the next draw needs.
    private static void Flush(RenderPass pass)
    {
        var pipeline = pass.Pipeline ?? throw new InvalidOperationException("Draw without a pipeline.");
        var commands = pass.Commands;
        var device = commands.Device;
        if (pass.TexturesDirty || pass.Variant == null)
        {
            var variant = Build(pipeline, Signature(pipeline.Fragment, pass.FragmentTextures),
                Signature(pipeline.Vertex, pass.VertexTextures))
                ?? throw new InvalidOperationException($"Pipeline variant failed: {GetError()}");
            if (variant != pass.Variant)
            {
                W.RenderPassEncoderSetPipeline(pass.Handle, variant.Handle);
                pass.Variant = variant;
                pass.UniformVersion = -1;
            }
            W.RenderPassEncoderSetBindGroup(pass.Handle, 0,
                TextureGroup(commands, variant.VertexTextures, pass.VertexTextures, pipeline.Vertex), 0, null);
            W.RenderPassEncoderSetBindGroup(pass.Handle, 2,
                TextureGroup(commands, variant.FragmentTextures, pass.FragmentTextures, pipeline.Fragment), 0, null);
            pass.TexturesDirty = false;
        }
        if (pass.UniformVersion != commands.UniformVersion)
        {
            BindUniforms(pass, 1, pipeline.VertexUniforms, pipeline.Vertex.Uniforms, commands.VertexUniforms, commands.VertexLengths);
            BindUniforms(pass, 3, pipeline.FragmentUniforms, pipeline.Fragment.Uniforms, commands.FragmentUniforms, commands.FragmentLengths);
            pass.UniformVersion = commands.UniformVersion;
        }
    }

    private static void BindUniforms(RenderPass pass, uint group, nint layout, uint count, byte[][] slots, int[] lengths)
    {
        var commands = pass.Commands;
        if (count == 0)
        {
            W.RenderPassEncoderSetBindGroup(pass.Handle, group, commands.Device.EmptyGroup, 0, null);
            return;
        }
        var offsets = stackalloc uint[(int)count];
        Span<nint> key = stackalloc nint[(int)count + 1];
        Span<int> sizes = stackalloc int[(int)count];
        for (int i = 0; i < count; i++)
        {
            int length = Math.Max(lengths[i], UniformFloor);
            sizes[i] = (length + 15) & ~15;
            slots[i] ??= new byte[UniformFloor];
            key[i] = sizes[i];
        }
        ReserveUniformGroup(commands, slots, sizes, new Span<uint>(offsets, (int)count));
        key[(int)count] = commands.UniformBuffer;
        var cacheKey = new GroupKey(layout, key);
        if (!commands.GroupCache.TryGetValue(cacheKey, out var bindGroup))
        {
            var entries = stackalloc N.BindGroupEntry[(int)count];
            for (int i = 0; i < count; i++)
            {
                entries[i] = N.BindGroupEntry.Init;
                entries[i].Binding = (uint)i;
                entries[i].Buffer = commands.UniformBuffer;
                entries[i].Offset = 0;
                entries[i].Size = (ulong)sizes[i];
            }
            var descriptor = N.BindGroupDescriptor.Init;
            descriptor.Layout = layout;
            descriptor.EntryCount = count;
            descriptor.Entries = entries;
            bindGroup = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
            commands.Groups.Add(bindGroup);
            commands.GroupCache[cacheKey] = bindGroup;
        }
        W.RenderPassEncoderSetBindGroup(pass.Handle, group, bindGroup, count, offsets);
    }

    private static nint TextureGroup(CommandBuffer commands, nint layout, GPUTextureSamplerBinding[] bindings, Shader shader)
    {
        uint count = shader.Samplers;
        var device = commands.Device;
        if (count == 0) return device.EmptyGroup;
        Span<nint> items = stackalloc nint[(int)count * 2];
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
        var key = new GroupKey(layout, items);
        if (commands.GroupCache.TryGetValue(key, out var group)) return group;
        var entries = stackalloc N.BindGroupEntry[(int)count * 2];
        for (int i = 0; i < count * 2; i++)
        {
            entries[i] = N.BindGroupEntry.Init;
            entries[i].Binding = (uint)i;
            if (i % 2 == 0) entries[i].TextureView = items[i];
            else entries[i].Sampler = items[i];
        }
        var descriptor = N.BindGroupDescriptor.Init;
        descriptor.Layout = layout;
        descriptor.EntryCount = count * 2;
        descriptor.Entries = entries;
        group = W.DeviceCreateBindGroup(device.Handle, &descriptor);
        commands.Groups.Add(group);
        commands.GroupCache[key] = group;
        return group;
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
