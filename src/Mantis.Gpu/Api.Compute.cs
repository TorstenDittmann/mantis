using System.Text;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

// Compute passes over storage buffers. A compute program declares its buffers in group 0: the read-only
// buffers first, from binding 0, then the read-write buffers.
public static unsafe partial class Api
{
    private sealed class ComputePipeline
    {
        public nint Handle, Layout, GroupLayout;
        public uint ReadOnly, ReadWrite;
        public int Holders = 1;
    }

    private sealed class ComputePass
    {
        public CommandBuffer Commands = null!;
        public nint Handle;
        public ComputePipeline? Pipeline;
    }

    /// <summary>The most bytes one storage binding can reach.</summary>
    internal static long GPUStorageBinding(nint device) => Get<Device>(device).MaxStorageBinding;

    public static nint CreateGPUComputePipeline(nint device, string wgsl, string entrypoint, uint readOnlyBuffers, uint readWriteBuffers) =>
        CreateGPUComputePipeline(device, wgsl, entrypoint, readOnlyBuffers, readWriteBuffers, null);

    // A depth reduction kernel uses one additional unfiltered texture after the storage buffers.
    internal static nint CreateGPUComputePipeline(nint device, string wgsl, string entrypoint, uint readOnlyBuffers,
        uint readWriteBuffers, bool? multisampledDepth)
    {
        var owner = Get<Device>(device);
        uint count = readOnlyBuffers + readWriteBuffers;
        if (count is 0 or > 8) throw new ArgumentOutOfRangeException(nameof(readOnlyBuffers));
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
        var entries = stackalloc N.BindGroupLayoutEntry[(int)count + 1];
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
        if (multisampledDepth is bool ms)
        {
            entries[count] = N.BindGroupLayoutEntry.Init;
            entries[count].Binding = count;
            entries[count].Visibility = N.ShaderStage.Compute;
            entries[count].Texture = new N.TextureBindingLayout
            {
                SampleType = N.TextureSampleType.UnfilterableFloat, ViewDimension = N.TextureViewDimension._2D,
                Multisampled = ms ? 1u : 0u
            };
            count++;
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

    /// <summary>Hold a pipeline once more. It then takes one more release to let it go.</summary>
    public static nint HoldGPUComputePipeline(nint pipeline)
    {
        Get<ComputePipeline>(pipeline).Holders++;
        return pipeline;
    }

    public static void ReleaseGPUComputePipeline(nint device, nint pipeline)
    {
        if (pipeline == 0) return;
        var owned = Get<ComputePipeline>(pipeline);
        if (--owned.Holders > 0) return;
        W.ComputePipelineRelease(owned.Handle);
        W.PipelineLayoutRelease(owned.Layout);
        W.BindGroupLayoutRelease(owned.GroupLayout);
        Free(pipeline);
    }

    /// <summary>Begin a compute pass and count its GPU time in a slot, or nowhere for -1. See <see cref="SetGPUTimingSlot"/>.</summary>
    public static nint BeginGPUComputePass(nint commandBuffer, int timingSlot = -1)
    {
        var commands = Get<CommandBuffer>(commandBuffer);
        var descriptor = N.ComputePassDescriptor.Init;
        var writes = N.PassTimestampWrites.Init;
        if (commands.Timing?.Next(timingSlot) is { } query)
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
        for (int i = 0; i < count; i++) natives[i] = Whole(Get<Buffer>(buffers[i]));
        var commands = pass.Commands;
        var groups = commands.GroupCache.GetAlternateLookup<GroupItems>();
        var key = new GroupItems(pipeline.GroupLayout, natives);
        if (!groups.TryGetValue(key, out var group))
        {
            group = ComputeBindings(commands.Device, pipeline, natives);
            commands.Groups.Add(group);
            groups[key] = group;
        }
        W.ComputePassEncoderSetBindGroup(pass.Handle, 0, group);
    }

    internal static void BindDepthReduction(nint computePass, nint buffer, nint depth)
    {
        var pass = Get<ComputePass>(computePass);
        var pipeline = pass.Pipeline ?? throw new InvalidOperationException("Bind a depth pipeline first.");
        var group = ComputeBindings(pass.Commands.Device, pipeline, [Whole(Get<Buffer>(buffer))], Get<Texture>(depth).View);
        pass.Commands.Groups.Add(group);
        W.ComputePassEncoderSetBindGroup(pass.Handle, 0, group);
    }

    private static nint ComputeBindings(Device device, ComputePipeline pipeline, ReadOnlySpan<nint> natives, nint view = 0)
    {
        int count = natives.Length + (view == 0 ? 0 : 1);
        var entries = stackalloc N.BindGroupEntry[count];
        for (int i = 0; i < natives.Length; i++)
        {
            entries[i] = N.BindGroupEntry.Init;
            entries[i].Binding = (uint)i;
            entries[i].Buffer = natives[i];
        }
        if (view != 0)
        {
            entries[natives.Length] = N.BindGroupEntry.Init;
            entries[natives.Length].Binding = (uint)natives.Length;
            entries[natives.Length].TextureView = view;
        }
        var descriptor = N.BindGroupDescriptor.Init;
        descriptor.Layout = pipeline.GroupLayout;
        descriptor.EntryCount = (nuint)count;
        descriptor.Entries = entries;
        return W.DeviceCreateBindGroup(device.Handle, &descriptor);
    }

    // Long-lived bindings for a fixed set of buffers. The owner must release this group with the buffers.
    internal static nint CreateGPUComputeBindings(nint device, nint pipeline, ReadOnlySpan<nint> buffers)
    {
        var program = Get<ComputePipeline>(pipeline);
        if (buffers.Length != program.ReadOnly + program.ReadWrite) throw new ArgumentException("Wrong storage buffer count.");
        Span<nint> natives = stackalloc nint[buffers.Length];
        for (int i = 0; i < buffers.Length; i++) natives[i] = Whole(Get<Buffer>(buffers[i]));
        return ComputeBindings(Get<Device>(device), program, natives);
    }

    internal static void BindGPUComputeBindings(nint pass, nint bindings) =>
        W.ComputePassEncoderSetBindGroup(Get<ComputePass>(pass).Handle, 0, bindings);

    internal static void ReleaseGPUComputeBindings(nint bindings)
    {
        if (bindings != 0) W.BindGroupRelease(bindings);
    }

    public static void DispatchGPUCompute(nint computePass, uint groupCountX, uint groupCountY, uint groupCountZ) =>
        W.ComputePassEncoderDispatchWorkgroups(Get<ComputePass>(computePass).Handle, groupCountX, groupCountY, groupCountZ);

    public static void EndGPUComputePass(nint computePass)
    {
        var pass = Get<ComputePass>(computePass);
        W.ComputePassEncoderEnd(pass.Handle);
        W.ComputePassEncoderRelease(pass.Handle);
        Free(computePass);
    }
}
