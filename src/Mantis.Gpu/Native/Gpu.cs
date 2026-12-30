using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Mantis.Gpu.Native;

/// <summary>
/// The webgpu.h calls the device layer makes. On the desktop they go to wgpu-native. In the browser they go to
/// gpu.js, which reads the same structs from WebAssembly memory and calls navigator.gpu. Calls that wait on
/// callbacks are handled by the device layer itself in the browser, because the page cannot block.
/// </summary>
internal static unsafe partial class Gpu
{
    [SupportedOSPlatformGuard("browser")]
    public static bool IsBrowser => OperatingSystem.IsBrowser();

    public static StringView Text(byte* utf8, int length) => Wgpu.Text(utf8, length);
    public static string? Read(StringView view) => Wgpu.Read(view);

    public static Status AdapterGetInfo(nint adapter, AdapterInfo* info) => Wgpu.AdapterGetInfo(adapter, info);
    public static Status AdapterGetLimits(nint adapter, Limits* limits) => Wgpu.AdapterGetLimits(adapter, limits);
    public static uint AdapterHasFeature(nint adapter, FeatureName feature) => Wgpu.AdapterHasFeature(adapter, feature);
    public static void AdapterInfoFreeMembers(AdapterInfo adapterInfo) => Wgpu.AdapterInfoFreeMembers(adapterInfo);
    public static void AdapterRelease(nint handle)
    {
        if (!IsBrowser) Wgpu.AdapterRelease(handle);
    }
    public static Future AdapterRequestDevice(nint adapter, DeviceDescriptor* descriptor, RequestDeviceCallbackInfo callbackInfo) => Wgpu.AdapterRequestDevice(adapter, descriptor, callbackInfo);
    public static void BindGroupLayoutRelease(nint bindGroupLayout)
    {
        if (IsBrowser) Browser.BindGroupLayoutRelease((nint)bindGroupLayout);
        else Wgpu.BindGroupLayoutRelease(bindGroupLayout);
    }
    public static void BindGroupRelease(nint bindGroup)
    {
        if (IsBrowser) { Browser.FlushDraws(); Browser.BindGroupRelease(bindGroup); }
        else Wgpu.BindGroupRelease(bindGroup);
    }
    public static void* BufferGetConstMappedRange(nint buffer, nuint offset, nuint size) => Wgpu.BufferGetConstMappedRange(buffer, offset, size);
    public static Future BufferMapAsync(nint buffer, MapMode mode, nuint offset, nuint size, BufferMapCallbackInfo callbackInfo) => Wgpu.BufferMapAsync(buffer, mode, offset, size, callbackInfo);
    public static void BufferRelease(nint buffer)
    {
        if (IsBrowser) { Browser.FlushDraws(); Browser.BufferRelease(buffer); }
        else Wgpu.BufferRelease(buffer);
    }
    public static void BufferUnmap(nint buffer)
    {
        if (IsBrowser) Browser.BufferUnmap(buffer);
        else Wgpu.BufferUnmap(buffer);
    }
    public static void CommandBufferRelease(nint commandBuffer)
    {
        if (IsBrowser) Browser.CommandBufferRelease((nint)commandBuffer);
        else Wgpu.CommandBufferRelease(commandBuffer);
    }
    public static nint CommandEncoderBeginRenderPass(nint commandEncoder, RenderPassDescriptor* descriptor) => IsBrowser ? (nint)Browser.CommandEncoderBeginRenderPass((nint)commandEncoder, (nint)descriptor) : Wgpu.CommandEncoderBeginRenderPass(commandEncoder, descriptor);
    public static void CommandEncoderCopyBufferToBuffer(nint commandEncoder, nint source, ulong sourceOffset, nint destination, ulong destinationOffset, ulong size)
    {
        if (IsBrowser) Browser.CommandEncoderCopyBufferToBuffer((nint)commandEncoder, (nint)source, (long)sourceOffset, (nint)destination, (long)destinationOffset, (long)size);
        else Wgpu.CommandEncoderCopyBufferToBuffer(commandEncoder, source, sourceOffset, destination, destinationOffset, size);
    }
    public static void CommandEncoderCopyBufferToTexture(nint commandEncoder, TexelCopyBufferInfo* source, TexelCopyTextureInfo* destination, Extent3D* copySize)
    {
        if (IsBrowser) Browser.CommandEncoderCopyBufferToTexture((nint)commandEncoder, (nint)source, (nint)destination, (nint)copySize);
        else Wgpu.CommandEncoderCopyBufferToTexture(commandEncoder, source, destination, copySize);
    }
    public static void CommandEncoderCopyTextureToBuffer(nint commandEncoder, TexelCopyTextureInfo* source, TexelCopyBufferInfo* destination, Extent3D* copySize)
    {
        if (IsBrowser) Browser.CommandEncoderCopyTextureToBuffer((nint)commandEncoder, (nint)source, (nint)destination, (nint)copySize);
        else Wgpu.CommandEncoderCopyTextureToBuffer(commandEncoder, source, destination, copySize);
    }
    public static void CommandEncoderCopyTextureToTexture(nint commandEncoder, TexelCopyTextureInfo* source, TexelCopyTextureInfo* destination, Extent3D* copySize)
    {
        if (IsBrowser) Browser.CommandEncoderCopyTextureToTexture((nint)commandEncoder, (nint)source, (nint)destination, (nint)copySize);
        else Wgpu.CommandEncoderCopyTextureToTexture(commandEncoder, source, destination, copySize);
    }
    public static nint CommandEncoderFinish(nint commandEncoder, CommandBufferDescriptor* descriptor) => IsBrowser ? (nint)Browser.CommandEncoderFinish((nint)commandEncoder, (nint)descriptor) : Wgpu.CommandEncoderFinish(commandEncoder, descriptor);
    public static void CommandEncoderRelease(nint commandEncoder)
    {
        if (IsBrowser) Browser.CommandEncoderRelease((nint)commandEncoder);
        else Wgpu.CommandEncoderRelease(commandEncoder);
    }
    public static nint CreateInstance(InstanceDescriptor* descriptor) => Wgpu.CreateInstance(descriptor);
    public static nint CommandEncoderBeginComputePass(nint commandEncoder, ComputePassDescriptor* descriptor) => IsBrowser ? (nint)Browser.CommandEncoderBeginComputePass((nint)commandEncoder, (nint)descriptor) : Wgpu.CommandEncoderBeginComputePass(commandEncoder, descriptor);
    public static void ComputePassEncoderDispatchWorkgroups(nint computePassEncoder, uint x, uint y, uint z)
    {
        if (IsBrowser) Browser.ComputePassEncoderDispatchWorkgroups((nint)computePassEncoder, (int)x, (int)y, (int)z);
        else Wgpu.ComputePassEncoderDispatchWorkgroups(computePassEncoder, x, y, z);
    }
    public static void ComputePassEncoderEnd(nint computePassEncoder)
    {
        if (IsBrowser) Browser.ComputePassEncoderEnd((nint)computePassEncoder);
        else Wgpu.ComputePassEncoderEnd(computePassEncoder);
    }
    public static void ComputePassEncoderRelease(nint computePassEncoder)
    {
        if (IsBrowser) Browser.Release((nint)computePassEncoder);
        else Wgpu.ComputePassEncoderRelease(computePassEncoder);
    }
    public static void ComputePassEncoderSetBindGroup(nint computePassEncoder, uint groupIndex, nint group)
    {
        if (IsBrowser) Browser.ComputePassEncoderSetBindGroup((nint)computePassEncoder, (int)groupIndex, (nint)group);
        else Wgpu.ComputePassEncoderSetBindGroup(computePassEncoder, groupIndex, group, 0, null);
    }
    public static void ComputePassEncoderSetPipeline(nint computePassEncoder, nint pipeline)
    {
        if (IsBrowser) Browser.ComputePassEncoderSetPipeline((nint)computePassEncoder, (nint)pipeline);
        else Wgpu.ComputePassEncoderSetPipeline(computePassEncoder, pipeline);
    }
    public static void ComputePipelineRelease(nint computePipeline)
    {
        if (IsBrowser) Browser.Release((nint)computePipeline);
        else Wgpu.ComputePipelineRelease(computePipeline);
    }
    public static nint DeviceCreateComputePipeline(nint device, ComputePipelineDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateComputePipeline((nint)device, (nint)descriptor) : Wgpu.DeviceCreateComputePipeline(device, descriptor);
    public static nint DeviceCreateBindGroup(nint device, BindGroupDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateBindGroup((nint)device, (nint)descriptor) : Wgpu.DeviceCreateBindGroup(device, descriptor);
    public static nint DeviceCreateBindGroupLayout(nint device, BindGroupLayoutDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateBindGroupLayout((nint)device, (nint)descriptor) : Wgpu.DeviceCreateBindGroupLayout(device, descriptor);
    public static nint DeviceCreateBuffer(nint device, BufferDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateBuffer((nint)device, (nint)descriptor) : Wgpu.DeviceCreateBuffer(device, descriptor);
    public static nint DeviceCreateCommandEncoder(nint device, CommandEncoderDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateCommandEncoder((nint)device, (nint)descriptor) : Wgpu.DeviceCreateCommandEncoder(device, descriptor);
    public static nint DeviceCreatePipelineLayout(nint device, PipelineLayoutDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreatePipelineLayout((nint)device, (nint)descriptor) : Wgpu.DeviceCreatePipelineLayout(device, descriptor);
    // mayWait lets a browser page compile in the background and leave the pipeline's draws out until it is ready.
    public static nint DeviceCreateRenderPipeline(nint device, RenderPipelineDescriptor* descriptor, bool mayWait = false) => IsBrowser ? (nint)Browser.DeviceCreateRenderPipeline((nint)device, (nint)descriptor, mayWait) : Wgpu.DeviceCreateRenderPipeline(device, descriptor);
    public static nint DeviceCreateSampler(nint device, SamplerDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateSampler((nint)device, (nint)descriptor) : Wgpu.DeviceCreateSampler(device, descriptor);
    public static nint DeviceCreateShaderModule(nint device, ShaderModuleDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateShaderModule((nint)device, (nint)descriptor) : Wgpu.DeviceCreateShaderModule(device, descriptor);
    public static nint DeviceCreateTexture(nint device, TextureDescriptor* descriptor) => IsBrowser ? (nint)Browser.DeviceCreateTexture((nint)device, (nint)descriptor) : Wgpu.DeviceCreateTexture(device, descriptor);
    public static nint DeviceGetQueue(nint device) => Wgpu.DeviceGetQueue(device);
    public static uint DevicePoll(nint device, uint wait, ulong* submissionIndex) => Wgpu.DevicePoll(device, wait, submissionIndex);
    public static Future DevicePopErrorScope(nint device, PopErrorScopeCallbackInfo callbackInfo) => Wgpu.DevicePopErrorScope(device, callbackInfo);
    public static void DevicePushErrorScope(nint device, ErrorFilter filter) => Wgpu.DevicePushErrorScope(device, filter);
    public static void DeviceRelease(nint handle)
    {
        if (!IsBrowser) Wgpu.DeviceRelease(handle);
    }
    public static uint GetVersion() => Wgpu.GetVersion();
    public static nint InstanceCreateSurface(nint instance, SurfaceDescriptor* descriptor) => Wgpu.InstanceCreateSurface(instance, descriptor);
    public static void InstanceProcessEvents(nint instance) => Wgpu.InstanceProcessEvents(instance);
    public static void InstanceRelease(nint handle)
    {
        if (!IsBrowser) Wgpu.InstanceRelease(handle);
    }
    public static Future InstanceRequestAdapter(nint instance, RequestAdapterOptions* options, RequestAdapterCallbackInfo callbackInfo) => Wgpu.InstanceRequestAdapter(instance, options, callbackInfo);
    public static void PipelineLayoutRelease(nint pipelineLayout)
    {
        if (IsBrowser) Browser.PipelineLayoutRelease((nint)pipelineLayout);
        else Wgpu.PipelineLayoutRelease(pipelineLayout);
    }
    public static Future QueueOnSubmittedWorkDone(nint queue, QueueWorkDoneCallbackInfo callbackInfo) => Wgpu.QueueOnSubmittedWorkDone(queue, callbackInfo);
    public static void QueueRelease(nint handle)
    {
        if (!IsBrowser) Wgpu.QueueRelease(handle);
    }
    public static void QueueSubmit(nint queue, nuint commandCount, nint* commands)
    {
        if (IsBrowser) Browser.QueueSubmit((nint)queue, (nint)commandCount, (nint)commands);
        else Wgpu.QueueSubmit(queue, commandCount, commands);
    }
    public static void QueueWriteBuffer(nint queue, nint buffer, ulong bufferOffset, void* data, nuint size)
    {
        if (IsBrowser) Browser.QueueWriteBuffer((nint)queue, (nint)buffer, (long)bufferOffset, (nint)data, (nint)size);
        else Wgpu.QueueWriteBuffer(queue, buffer, bufferOffset, data, size);
    }
    public static void RenderPassEncoderDraw(nint renderPassEncoder, uint vertexCount, uint instanceCount, uint firstVertex, uint firstInstance)
    {
        if (IsBrowser) Browser.Draw(renderPassEncoder, vertexCount, instanceCount, firstVertex, firstInstance);
        else Wgpu.RenderPassEncoderDraw(renderPassEncoder, vertexCount, instanceCount, firstVertex, firstInstance);
    }
    public static void RenderPassEncoderDrawIndexed(nint renderPassEncoder, uint indexCount, uint instanceCount, uint firstIndex, int baseVertex, uint firstInstance)
    {
        if (IsBrowser) Browser.DrawIndexed(renderPassEncoder, indexCount, instanceCount, firstIndex, baseVertex, firstInstance);
        else Wgpu.RenderPassEncoderDrawIndexed(renderPassEncoder, indexCount, instanceCount, firstIndex, baseVertex, firstInstance);
    }
    public static void RenderPassEncoderDrawIndexedIndirect(nint pass, nint buffer, uint offset)
    {
        if (IsBrowser) Browser.DrawIndirect(pass, buffer, offset);
        else Wgpu.RenderPassEncoderDrawIndexedIndirect(pass, buffer, offset);
    }
    public static void RenderPassEncoderEnd(nint renderPassEncoder)
    {
        if (IsBrowser) { Browser.FlushDraws(); Browser.RenderPassEncoderEnd(renderPassEncoder); }
        else Wgpu.RenderPassEncoderEnd(renderPassEncoder);
    }
    public static void RenderPassEncoderRelease(nint renderPassEncoder)
    {
        if (IsBrowser) { Browser.FlushDraws(); Browser.RenderPassEncoderRelease(renderPassEncoder); }
        else Wgpu.RenderPassEncoderRelease(renderPassEncoder);
    }
    public static void RenderPassEncoderSetBindGroup(nint renderPassEncoder, uint groupIndex, nint group, nuint dynamicOffsetCount, uint* dynamicOffsets)
    {
        if (IsBrowser) Browser.SetBindGroup(renderPassEncoder, groupIndex, group, checked((int)dynamicOffsetCount), dynamicOffsets);
        else Wgpu.RenderPassEncoderSetBindGroup(renderPassEncoder, groupIndex, group, dynamicOffsetCount, dynamicOffsets);
    }
    public static void RenderPassEncoderSetIndexBuffer(nint renderPassEncoder, nint buffer, IndexFormat format, ulong offset, ulong size)
    {
        if (IsBrowser) Browser.SetBuffer(renderPassEncoder, true, (uint)format, buffer, offset, size);
        else Wgpu.RenderPassEncoderSetIndexBuffer(renderPassEncoder, buffer, format, offset, size);
    }
    public static void RenderPassEncoderSetPipeline(nint renderPassEncoder, nint pipeline)
    {
        if (IsBrowser) Browser.SetPipeline(renderPassEncoder, pipeline);
        else Wgpu.RenderPassEncoderSetPipeline(renderPassEncoder, pipeline);
    }
    public static void RenderPassEncoderSetScissorRect(nint renderPassEncoder, uint x, uint y, uint width, uint height)
    {
        if (IsBrowser)
        {
            Browser.FlushDraws();
            Browser.RenderPassEncoderSetScissorRect(renderPassEncoder, (int)x, (int)y, (int)width, (int)height);
        }
        else Wgpu.RenderPassEncoderSetScissorRect(renderPassEncoder, x, y, width, height);
    }
    public static void RenderPassEncoderSetVertexBuffer(nint renderPassEncoder, uint slot, nint buffer, ulong offset, ulong size)
    {
        if (IsBrowser) Browser.SetBuffer(renderPassEncoder, false, slot, buffer, offset, size);
        else Wgpu.RenderPassEncoderSetVertexBuffer(renderPassEncoder, slot, buffer, offset, size);
    }
    public static void RenderPassEncoderSetViewport(nint renderPassEncoder, float x, float y, float width, float height, float minDepth, float maxDepth)
    {
        if (IsBrowser)
        {
            Browser.FlushDraws();
            Browser.RenderPassEncoderSetViewport(renderPassEncoder, x, y, width, height, minDepth, maxDepth);
        }
        else Wgpu.RenderPassEncoderSetViewport(renderPassEncoder, x, y, width, height, minDepth, maxDepth);
    }
    public static void RenderPipelineAddRef(nint renderPipeline)
    {
        if (IsBrowser) Browser.AddRef(renderPipeline);
        else Wgpu.RenderPipelineAddRef(renderPipeline);
    }
    public static void RenderPipelineRelease(nint renderPipeline)
    {
        if (IsBrowser) { Browser.FlushDraws(); Browser.RenderPipelineRelease(renderPipeline); }
        else Wgpu.RenderPipelineRelease(renderPipeline);
    }
    public static void SamplerRelease(nint sampler)
    {
        if (IsBrowser) Browser.SamplerRelease((nint)sampler);
        else Wgpu.SamplerRelease(sampler);
    }
    public static void ShaderModuleAddRef(nint shaderModule)
    {
        if (IsBrowser) Browser.AddRef(shaderModule);
        else Wgpu.ShaderModuleAddRef(shaderModule);
    }
    public static void ShaderModuleRelease(nint shaderModule)
    {
        if (IsBrowser) Browser.ShaderModuleRelease((nint)shaderModule);
        else Wgpu.ShaderModuleRelease(shaderModule);
    }
    public static void SurfaceCapabilitiesFreeMembers(SurfaceCapabilities surfaceCapabilities) => Wgpu.SurfaceCapabilitiesFreeMembers(surfaceCapabilities);
    public static void SurfaceConfigure(nint surface, SurfaceConfiguration* config)
    {
        if (IsBrowser) Browser.SurfaceConfigure((nint)surface, (nint)config);
        else Wgpu.SurfaceConfigure(surface, config);
    }
    public static Status SurfaceGetCapabilities(nint surface, nint adapter, SurfaceCapabilities* capabilities) => Wgpu.SurfaceGetCapabilities(surface, adapter, capabilities);
    public static void SurfaceGetCurrentTexture(nint surface, SurfaceTexture* surfaceTexture)
    {
        if (IsBrowser) Browser.SurfaceGetCurrentTexture((nint)surface, (nint)surfaceTexture);
        else Wgpu.SurfaceGetCurrentTexture(surface, surfaceTexture);
    }
    public static Status SurfacePresent(nint surface) => IsBrowser ? Status.Success : Wgpu.SurfacePresent(surface);
    public static void SurfaceRelease(nint surface)
    {
        if (IsBrowser) Browser.Release(surface);
        else Wgpu.SurfaceRelease(surface);
    }
    public static void SurfaceUnconfigure(nint surface)
    {
        if (IsBrowser) Browser.SurfaceUnconfigure((nint)surface);
        else Wgpu.SurfaceUnconfigure(surface);
    }
    public static nint TextureCreateView(nint texture, TextureViewDescriptor* descriptor) => IsBrowser ? (nint)Browser.TextureCreateView((nint)texture, (nint)descriptor) : Wgpu.TextureCreateView(texture, descriptor);
    public static void TextureRelease(nint texture)
    {
        if (IsBrowser) Browser.TextureRelease((nint)texture);
        else Wgpu.TextureRelease(texture);
    }
    public static void TextureViewRelease(nint textureView)
    {
        if (IsBrowser) Browser.TextureViewRelease((nint)textureView);
        else Wgpu.TextureViewRelease(textureView);
    }

    // The command buffer owns the browser shadow until unmap. Keep alignment padding zeroed,
    // but only send the prefix referenced by this chunk's copies to the WebGPU queue.
    public static nint MapUpload(nint buffer, uint capacity) => IsBrowser
        ? (nint)NativeMemory.AllocZeroed(capacity)
        : (nint)Wgpu.BufferGetMappedRange(buffer, 0, capacity);

    public static void UnmapUpload(nint buffer, nint memory, uint used)
    {
        if (IsBrowser)
        {
            try
            {
                if (used != 0) Browser.BufferWriteMapped(buffer, 0, memory, checked((nint)used));
            }
            finally { NativeMemory.Free((void*)memory); }
        }
        BufferUnmap(buffer);
    }
}

[SupportedOSPlatform("browser")]
internal static unsafe partial class Browser
{
    private const string Module = "mantis-gpu";

    // The browser records on the JS thread. Send a run of draws and their state in
    // one synchronous import. Flush before any immediate pass command or release
    // of a referenced handle, since gpu.js can reuse handle numbers immediately.
    // Keep the word order in sync with renderPassEncoderCommands in gpu.js.
    private static readonly uint[] Words = new uint[4096];
    private static nint drawPass;
    private static int used;

    private static int Reserve(nint pass, int length)
    {
        if (drawPass != pass || used > Words.Length - length) FlushDraws();
        drawPass = pass;
        int at = used;
        used += length;
        return at;
    }

    public static void FlushDraws()
    {
        int length = used;
        if (length == 0) return;
        used = 0;
        fixed (uint* words = Words)
            RenderPassEncoderCommands(drawPass, (nint)words, length);
    }

    public static void SetPipeline(nint pass, nint pipeline)
    {
        int i = Reserve(pass, 2);
        Words[i] = 1;
        Words[i + 1] = (uint)pipeline;
    }

    public static void SetBindGroup(nint pass, uint index, nint group, int count, uint* offsets)
    {
        // A stage has at most four offsets, on the caller's stack.
        if ((uint)count > 4) throw new ArgumentOutOfRangeException(nameof(count));
        int i = Reserve(pass, 4 + count);
        Words[i] = 2;
        Words[i + 1] = index;
        Words[i + 2] = (uint)group;
        Words[i + 3] = (uint)count;
        for (int n = 0; n < count; n++) Words[i + 4 + n] = offsets[n];
    }

    public static void SetBuffer(nint pass, bool indices, uint slotOrFormat, nint buffer, ulong offset, ulong size)
    {
        int i = Reserve(pass, 7);
        Words[i] = indices ? 4u : 3u;
        Words[i + 1] = slotOrFormat;
        Words[i + 2] = (uint)buffer;
        Words[i + 3] = (uint)offset;
        Words[i + 4] = (uint)(offset >> 32);
        Words[i + 5] = (uint)size;
        Words[i + 6] = (uint)(size >> 32);
    }

    public static void Draw(nint pass, uint vertices, uint instances, uint firstVertex, uint firstInstance)
    {
        int i = Reserve(pass, 5);
        Words[i] = 5;
        Words[i + 1] = vertices;
        Words[i + 2] = instances;
        Words[i + 3] = firstVertex;
        Words[i + 4] = firstInstance;
    }

    public static void DrawIndexed(nint pass, uint indices, uint instances, uint firstIndex, int baseVertex, uint firstInstance)
    {
        int i = Reserve(pass, 6);
        Words[i] = 6;
        Words[i + 1] = indices;
        Words[i + 2] = instances;
        Words[i + 3] = firstIndex;
        Words[i + 4] = unchecked((uint)baseVertex);
        Words[i + 5] = firstInstance;
    }

    public static void DrawIndirect(nint pass, nint buffer, uint offset)
    {
        int i = Reserve(pass, 3);
        Words[i] = 7;
        Words[i + 1] = (uint)buffer;
        Words[i + 2] = offset;
    }

    [JSImport("bindGroupLayoutRelease", Module)]
    public static partial void BindGroupLayoutRelease(nint bindGroupLayout);
    [JSImport("bindGroupRelease", Module)]
    public static partial void BindGroupRelease(nint bindGroup);
    [JSImport("bufferRelease", Module)]
    public static partial void BufferRelease(nint buffer);
    [JSImport("commandBufferRelease", Module)]
    public static partial void CommandBufferRelease(nint commandBuffer);
    [JSImport("commandEncoderBeginRenderPass", Module)]
    public static partial nint CommandEncoderBeginRenderPass(nint commandEncoder, nint descriptor);
    [JSImport("commandEncoderCopyBufferToBuffer", Module)]
    public static partial void CommandEncoderCopyBufferToBuffer(nint commandEncoder, nint source, [JSMarshalAs<JSType.Number>] long sourceOffset, nint destination, [JSMarshalAs<JSType.Number>] long destinationOffset, [JSMarshalAs<JSType.Number>] long size);
    [JSImport("commandEncoderCopyBufferToTexture", Module)]
    public static partial void CommandEncoderCopyBufferToTexture(nint commandEncoder, nint source, nint destination, nint copySize);
    [JSImport("commandEncoderCopyTextureToBuffer", Module)]
    public static partial void CommandEncoderCopyTextureToBuffer(nint commandEncoder, nint source, nint destination, nint copySize);
    [JSImport("commandEncoderCopyTextureToTexture", Module)]
    public static partial void CommandEncoderCopyTextureToTexture(nint commandEncoder, nint source, nint destination, nint copySize);
    [JSImport("commandEncoderFinish", Module)]
    public static partial nint CommandEncoderFinish(nint commandEncoder, nint descriptor);
    [JSImport("commandEncoderRelease", Module)]
    public static partial void CommandEncoderRelease(nint commandEncoder);
    [JSImport("commandEncoderBeginComputePass", Module)]
    public static partial nint CommandEncoderBeginComputePass(nint commandEncoder, nint descriptor);
    [JSImport("computePassEncoderDispatchWorkgroups", Module)]
    public static partial void ComputePassEncoderDispatchWorkgroups(nint computePassEncoder, int x, int y, int z);
    [JSImport("computePassEncoderEnd", Module)]
    public static partial void ComputePassEncoderEnd(nint computePassEncoder);
    [JSImport("computePassEncoderSetBindGroup", Module)]
    public static partial void ComputePassEncoderSetBindGroup(nint computePassEncoder, int groupIndex, nint group);
    [JSImport("computePassEncoderSetPipeline", Module)]
    public static partial void ComputePassEncoderSetPipeline(nint computePassEncoder, nint pipeline);
    [JSImport("deviceCreateComputePipeline", Module)]
    public static partial nint DeviceCreateComputePipeline(nint device, nint descriptor);
    [JSImport("deviceCreateBindGroup", Module)]
    public static partial nint DeviceCreateBindGroup(nint device, nint descriptor);
    [JSImport("deviceCreateBindGroupLayout", Module)]
    public static partial nint DeviceCreateBindGroupLayout(nint device, nint descriptor);
    [JSImport("deviceCreateBuffer", Module)]
    public static partial nint DeviceCreateBuffer(nint device, nint descriptor);
    [JSImport("deviceCreateCommandEncoder", Module)]
    public static partial nint DeviceCreateCommandEncoder(nint device, nint descriptor);
    [JSImport("deviceCreatePipelineLayout", Module)]
    public static partial nint DeviceCreatePipelineLayout(nint device, nint descriptor);
    [JSImport("deviceCreateRenderPipeline", Module)]
    public static partial nint DeviceCreateRenderPipeline(nint device, nint descriptor, bool mayWait);
    [JSImport("compilingPipelines", Module)]
    public static partial int CompilingPipelines();
    [JSImport("takeHeldDraws", Module)]
    public static partial bool TakeHeldDraws();
    [JSImport("deviceCreateSampler", Module)]
    public static partial nint DeviceCreateSampler(nint device, nint descriptor);
    [JSImport("deviceCreateShaderModule", Module)]
    public static partial nint DeviceCreateShaderModule(nint device, nint descriptor);
    [JSImport("deviceCreateTexture", Module)]
    public static partial nint DeviceCreateTexture(nint device, nint descriptor);
    [JSImport("pipelineLayoutRelease", Module)]
    public static partial void PipelineLayoutRelease(nint pipelineLayout);
    [JSImport("queueSubmit", Module)]
    public static partial void QueueSubmit(nint queue, nint commandCount, nint commands);
    [JSImport("queueWriteBuffer", Module)]
    public static partial void QueueWriteBuffer(nint queue, nint buffer, [JSMarshalAs<JSType.Number>] long bufferOffset, nint data, nint size);
    [JSImport("renderPassEncoderCommands", Module)]
    private static partial void RenderPassEncoderCommands(nint pass, nint words, int length);
    [JSImport("renderPassEncoderEnd", Module)]
    public static partial void RenderPassEncoderEnd(nint renderPassEncoder);
    [JSImport("renderPassEncoderRelease", Module)]
    public static partial void RenderPassEncoderRelease(nint renderPassEncoder);
    [JSImport("renderPassEncoderSetScissorRect", Module)]
    public static partial void RenderPassEncoderSetScissorRect(nint renderPassEncoder, int x, int y, int width, int height);
    [JSImport("renderPassEncoderSetViewport", Module)]
    public static partial void RenderPassEncoderSetViewport(nint renderPassEncoder, float x, float y, float width, float height, float minDepth, float maxDepth);
    [JSImport("renderPipelineRelease", Module)]
    public static partial void RenderPipelineRelease(nint renderPipeline);
    [JSImport("samplerRelease", Module)]
    public static partial void SamplerRelease(nint sampler);
    [JSImport("shaderModuleRelease", Module)]
    public static partial void ShaderModuleRelease(nint shaderModule);
    [JSImport("surfaceConfigure", Module)]
    public static partial void SurfaceConfigure(nint surface, nint config);
    [JSImport("surfaceGetCurrentTexture", Module)]
    public static partial void SurfaceGetCurrentTexture(nint surface, nint surfaceTexture);
    [JSImport("textureCreateView", Module)]
    public static partial nint TextureCreateView(nint texture, nint descriptor);
    [JSImport("textureRelease", Module)]
    public static partial void TextureRelease(nint texture);
    [JSImport("textureViewRelease", Module)]
    public static partial void TextureViewRelease(nint textureView);

    [JSImport("bufferUnmap", Module)]
    public static partial void BufferUnmap(nint buffer);

    [JSImport("addRef", Module)]
    public static partial void AddRef(nint handle);

    [JSImport("release", Module)]
    public static partial void Release(nint handle);

    [JSImport("bufferWriteMapped", Module)]
    public static partial void BufferWriteMapped(nint buffer, nint offset, nint data, nint size);

    [JSImport("surfaceUnconfigure", Module)]
    public static partial void SurfaceUnconfigure(nint surface);

    // The adapter and device are opened by the page before .NET starts.
    [JSImport("adapter", Module)]
    public static partial nint Adapter();

    [JSImport("device", Module)]
    public static partial nint Device();

    [JSImport("queue", Module)]
    public static partial nint Queue();

    /// <summary>Vendor, architecture, device and description, separated by newlines.</summary>
    [JSImport("adapterInfo", Module)]
    public static partial string AdapterInfo();

    [JSImport("limit", Module)]
    public static partial double Limit(string name);

    [JSImport("hasFeature", Module)]
    public static partial bool HasFeature(string name);

    [JSImport("pushErrorScope", Module)]
    public static partial void PushErrorScope(string filter);

    [JSImport("popErrorScope", Module)]
    public static partial void PopErrorScope();

    /// <summary>Errors reported since the last call, or null.</summary>
    [JSImport("takeErrors", Module)]
    public static partial string? TakeErrors();

    [JSImport("canvasSurface", Module)]
    public static partial nint CanvasSurface();

    [JSImport("preferredFormat", Module)]
    public static partial string PreferredFormat();

    /// <summary>Whether the page is on an HDR screen and its canvas can go above white.</summary>
    [JSImport("canvasHdr", Module)]
    public static partial bool CanvasHdr();

    [JSImport("canvasWidth", Module)]
    public static partial int CanvasWidth();

    [JSImport("canvasHeight", Module)]
    public static partial int CanvasHeight();

    [JSImport("userAgent", Module)]
    public static partial string UserAgent();

    /// <summary>The page's pipeline cache counters as JSON. See pipelineCacheStats in gpu.js.</summary>
    [JSImport("pipelineCacheStats", Module)]
    public static partial string PipelineCacheStats();
}
