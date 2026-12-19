using System.Text;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Compute passes over storage buffers. A compute program declares its buffers in group 0: the read-only
// buffers first, from binding 0, then the read-write buffers. A program may also read textures with textureLoad,
// declared in the next group from binding 0, and uniform blocks pushed with PushGPUComputeUniformData, declared
// in the group after those from binding 0. Such a program's layout comes from its WGSL, so it must use every
// binding its counts promise.
public static unsafe partial class Api
{
    private sealed class ComputePipeline
    {
        public nint Handle, Layout, GroupLayout, TextureLayout, UniformLayout;
        public uint ReadOnly, ReadWrite, Textures, Uniforms;
    }

    private sealed class ComputePass
    {
        public CommandBuffer Commands = null!;
        public nint Handle;
        public ComputePipeline? Pipeline;
    }

    public static nint CreateGPUComputePipeline(nint device, string wgsl, string entrypoint, uint readOnlyBuffers, uint readWriteBuffers,
        uint textures = 0, uint uniformBuffers = 0)
    {
        var owner = Get<Device>(device);
        uint count = readOnlyBuffers + readWriteBuffers;
        if (count is 0 or > 8) throw new ArgumentOutOfRangeException(nameof(readOnlyBuffers));
        if (textures > 8) throw new ArgumentOutOfRangeException(nameof(textures));
        if (uniformBuffers > 4) throw new ArgumentOutOfRangeException(nameof(uniformBuffers));
        if (textures > 0 || uniformBuffers > 0) return CreateDerivedComputePipeline(owner, wgsl, entrypoint, readOnlyBuffers, readWriteBuffers, textures, uniformBuffers);
        var code = Encoding.UTF8.GetBytes(wgsl);
        var entry = Encoding.UTF8.GetBytes(entrypoint);
        nint module;
        fixed (byte* text = code)
        {
            var source = new N.ShaderSourceWGSL
            {
                Chain = new N.ChainedStruct { SType = N.SType.ShaderSourceWGSL },
                Code = W.Text(text, code.Length)
            };
            var descriptor = N.ShaderModuleDescriptor.Init;
            descriptor.NextInChain = &source.Chain;
            module = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateShaderModule(owner.Handle, &descriptor) : 0, W.ShaderModuleRelease);
        }
        if (module == 0) return 0;
        var entries = stackalloc N.BindGroupLayoutEntry[(int)count];
        for (int i = 0; i < count; i++)
        {
            entries[i] = N.BindGroupLayoutEntry.Init;
            entries[i].Binding = (uint)i;
            entries[i].Visibility = N.ShaderStage.Compute;
            entries[i].Buffer = new N.BufferBindingLayout
            {
                Type = i < readOnlyBuffers ? N.BufferBindingType.ReadOnlyStorage : N.BufferBindingType.Storage
            };
        }
        var groupDescriptor = N.BindGroupLayoutDescriptor.Init;
        groupDescriptor.EntryCount = count;
        groupDescriptor.Entries = entries;
        nint groupLayout = W.DeviceCreateBindGroupLayout(owner.Handle, &groupDescriptor);
        var layoutDescriptor = N.PipelineLayoutDescriptor.Init;
        layoutDescriptor.BindGroupLayoutCount = 1;
        layoutDescriptor.BindGroupLayouts = &groupLayout;
        nint layout = W.DeviceCreatePipelineLayout(owner.Handle, &layoutDescriptor);
        nint pipeline;
        fixed (byte* name = entry)
        {
            var descriptor = N.ComputePipelineDescriptor.Init;
            descriptor.Layout = layout;
            descriptor.Compute.Module = module;
            descriptor.Compute.EntryPoint = W.Text(name, entry.Length);
            pipeline = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateComputePipeline(owner.Handle, &descriptor) : 0, W.ComputePipelineRelease);
        }
        // The pipeline keeps its own reference to the module.
        W.ShaderModuleRelease(module);
        if (pipeline == 0)
        {
            W.PipelineLayoutRelease(layout);
            W.BindGroupLayoutRelease(groupLayout);
            return 0;
        }
        return Handle(new ComputePipeline
        {
            Handle = pipeline, Layout = layout, GroupLayout = groupLayout, ReadOnly = readOnlyBuffers, ReadWrite = readWriteBuffers
        });
    }

    // Texture bindings need the texture's sample type (float, depth or multisampled), so these layouts come from the shader.
    private static nint CreateDerivedComputePipeline(Device owner, string wgsl, string entrypoint, uint readOnly, uint readWrite,
        uint textures, uint uniforms)
    {
        var code = Encoding.UTF8.GetBytes(wgsl);
        var entry = Encoding.UTF8.GetBytes(entrypoint);
        nint module;
        fixed (byte* text = code)
        {
            var source = new N.ShaderSourceWGSL
            {
                Chain = new N.ChainedStruct { SType = N.SType.ShaderSourceWGSL },
                Code = W.Text(text, code.Length)
            };
            var descriptor = N.ShaderModuleDescriptor.Init;
            descriptor.NextInChain = &source.Chain;
            module = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateShaderModule(owner.Handle, &descriptor) : 0, W.ShaderModuleRelease);
        }
        if (module == 0) return 0;
        nint pipeline;
        fixed (byte* name = entry)
        {
            var descriptor = N.ComputePipelineDescriptor.Init;
            descriptor.Compute.Module = module;
            descriptor.Compute.EntryPoint = W.Text(name, entry.Length);
            pipeline = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateComputePipeline(owner.Handle, &descriptor) : 0, W.ComputePipelineRelease);
        }
        W.ShaderModuleRelease(module);
        if (pipeline == 0) return 0;
        uint group = 0;
        var owned = new ComputePipeline
        {
            Handle = pipeline, ReadOnly = readOnly, ReadWrite = readWrite, Textures = textures, Uniforms = uniforms,
            GroupLayout = W.ComputePipelineGetBindGroupLayout(pipeline, group++)
        };
        if (textures > 0) owned.TextureLayout = W.ComputePipelineGetBindGroupLayout(pipeline, group++);
        if (uniforms > 0) owned.UniformLayout = W.ComputePipelineGetBindGroupLayout(pipeline, group);
        return Handle(owned);
    }

    public static void ReleaseGPUComputePipeline(nint device, nint pipeline)
    {
        if (pipeline == 0) return;
        var owned = Get<ComputePipeline>(pipeline);
        W.ComputePipelineRelease(owned.Handle);
        if (owned.Layout != 0) W.PipelineLayoutRelease(owned.Layout);
        W.BindGroupLayoutRelease(owned.GroupLayout);
        if (owned.TextureLayout != 0) W.BindGroupLayoutRelease(owned.TextureLayout);
        if (owned.UniformLayout != 0) W.BindGroupLayoutRelease(owned.UniformLayout);
        Free(pipeline);
    }

    public static nint BeginGPUComputePass(nint commandBuffer)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var descriptor = N.ComputePassDescriptor.Init;
        var writes = N.PassTimestampWrites.Init;
        if (commands.Timing?.Next(commands.TimingSlot) is { } query)
        {
            writes.QuerySet = commands.Timing.QuerySet;
            (writes.BeginningOfPassWriteIndex, writes.EndOfPassWriteIndex) = (query, query + 1);
            descriptor.TimestampWrites = &writes;
        }
        nint handle = W.CommandEncoderBeginComputePass(commands.Encoder, &descriptor);
        return handle == 0 ? 0 : Handle(new ComputePass { Commands = commands, Handle = handle });
    }

    public static void BindGPUComputePipeline(nint computePass, nint pipeline)
    {
        var pass = Get<ComputePass>(computePass);
        pass.Pipeline = Get<ComputePipeline>(pipeline);
        W.ComputePassEncoderSetPipeline(pass.Handle, pass.Pipeline.Handle);
    }

    /// <summary>Bind whole buffers to group 0 in the order the pipeline declared them: read-only first, then read-write.</summary>
    public static void BindGPUComputeStorageBuffers(nint computePass, ReadOnlySpan<nint> buffers)
    {
        var pass = Get<ComputePass>(computePass);
        var pipeline = pass.Pipeline ?? throw new InvalidOperationException("Bind a compute pipeline first.");
        int count = (int)(pipeline.ReadOnly + pipeline.ReadWrite);
        if (buffers.Length != count) throw new ArgumentException($"Expected {count} storage buffers.", nameof(buffers));
        Span<nint> natives = stackalloc nint[count];
        for (int i = 0; i < count; i++) natives[i] = Get<Buffer>(buffers[i]).Handle;
        var commands = pass.Commands;
        var key = new GroupKey(pipeline.GroupLayout, natives);
        if (!commands.GroupCache.TryGetValue(key, out var group))
        {
            var entries = stackalloc N.BindGroupEntry[count];
            for (int i = 0; i < count; i++)
            {
                entries[i] = N.BindGroupEntry.Init;
                entries[i].Binding = (uint)i;
                entries[i].Buffer = natives[i];
            }
            var descriptor = N.BindGroupDescriptor.Init;
            descriptor.Layout = pipeline.GroupLayout;
            descriptor.EntryCount = (nuint)count;
            descriptor.Entries = entries;
            group = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
            commands.Groups.Add(group);
            commands.GroupCache[key] = group;
        }
        W.ComputePassEncoderSetBindGroup(pass.Handle, 0, group);
    }

    /// <summary>Bind textures the program reads with textureLoad, in its texture group. Depth and multisampled textures work.</summary>
    public static void BindGPUComputeTextures(nint computePass, ReadOnlySpan<nint> textures)
    {
        var pass = Get<ComputePass>(computePass);
        var pipeline = pass.Pipeline ?? throw new InvalidOperationException("Bind a compute pipeline first.");
        int count = (int)pipeline.Textures;
        if (textures.Length != count) throw new ArgumentException($"Expected {count} textures.", nameof(textures));
        Span<nint> views = stackalloc nint[count];
        for (int i = 0; i < count; i++) views[i] = Get<Texture>(textures[i]).View;
        var commands = pass.Commands;
        var key = new GroupKey(pipeline.TextureLayout, views);
        if (!commands.GroupCache.TryGetValue(key, out var group))
        {
            var entries = stackalloc N.BindGroupEntry[count];
            for (int i = 0; i < count; i++)
            {
                entries[i] = N.BindGroupEntry.Init;
                entries[i].Binding = (uint)i;
                entries[i].TextureView = views[i];
            }
            var descriptor = N.BindGroupDescriptor.Init;
            descriptor.Layout = pipeline.TextureLayout;
            descriptor.EntryCount = (nuint)count;
            descriptor.Entries = entries;
            group = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
            commands.Groups.Add(group);
            commands.GroupCache[key] = group;
        }
        W.ComputePassEncoderSetBindGroup(pass.Handle, 1, group);
    }

    /// <summary>Set a compute uniform block. Each dispatch binds the blocks as they stand when it is recorded.</summary>
    public static void PushGPUComputeUniformData(nint commandBuffer, uint slotIndex, ReadOnlySpan<byte> data, uint length)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var slots = commands.ComputeUniforms;
        if (slots[slotIndex] == null || slots[slotIndex].Length < length) slots[slotIndex] = new byte[Math.Max((int)length, UniformFloor)];
        data[..(int)length].CopyTo(slots[slotIndex]);
        slots[slotIndex].AsSpan((int)length).Clear();
        commands.ComputeLengths[slotIndex] = Math.Max(commands.ComputeLengths[slotIndex], (int)length);
    }

    public static void DispatchGPUCompute(nint computePass, uint groupCountX, uint groupCountY, uint groupCountZ)
    {
        var pass = Get<ComputePass>(computePass);
        if (pass.Pipeline is { Uniforms: > 0 } pipeline) BindComputeUniforms(pass, pipeline);
        W.ComputePassEncoderDispatchWorkgroups(pass.Handle, groupCountX, groupCountY, groupCountZ);
    }

    private static void BindComputeUniforms(ComputePass pass, ComputePipeline pipeline)
    {
        var commands = pass.Commands;
        int count = (int)pipeline.Uniforms;
        var entries = stackalloc N.BindGroupEntry[count];
        for (int i = 0; i < count; i++)
        {
            int size = (Math.Max(commands.ComputeLengths[i], UniformFloor) + 15) & ~15;
            commands.ComputeUniforms[i] ??= new byte[UniformFloor];
            uint offset = Reserve(commands, commands.ComputeUniforms[i].AsSpan(0, Math.Min(commands.ComputeUniforms[i].Length, size)), size);
            entries[i] = N.BindGroupEntry.Init;
            entries[i].Binding = (uint)i;
            entries[i].Buffer = commands.UniformBuffer;
            entries[i].Offset = offset;
            entries[i].Size = (ulong)size;
        }
        var descriptor = N.BindGroupDescriptor.Init;
        descriptor.Layout = pipeline.UniformLayout;
        descriptor.EntryCount = (nuint)count;
        descriptor.Entries = entries;
        nint group = W.DeviceCreateBindGroup(commands.Device.Handle, &descriptor);
        commands.Groups.Add(group);
        W.ComputePassEncoderSetBindGroup(pass.Handle, pipeline.Textures > 0 ? 2u : 1u, group);
    }

    /// <summary>
    /// Draw indexed primitives with arguments a GPU program wrote: five 32-bit values per draw (index count,
    /// instance count, first index, base vertex, first instance) at offset + 20 * i. First instance must be
    /// zero, as WebGPU makes other values an optional feature.
    /// </summary>
    public static void DrawGPUIndexedPrimitivesIndirect(nint renderPass, nint buffer, uint offset, uint drawCount)
    {
        var pass = Get<RenderPass>(renderPass);
        Flush(pass);
        var arguments = Get<Buffer>(buffer).Handle;
        for (uint i = 0; i < drawCount; i++)
            W.RenderPassEncoderDrawIndexedIndirect(pass.Handle, arguments, offset + 20ul * i);
    }

    public static void EndGPUComputePass(nint computePass)
    {
        var pass = Get<ComputePass>(computePass);
        W.ComputePassEncoderEnd(pass.Handle);
        W.ComputePassEncoderRelease(pass.Handle);
        Free(computePass);
    }
}
