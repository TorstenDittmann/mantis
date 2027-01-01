using System.Runtime.InteropServices;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

namespace Mantis.Gpu;

public static unsafe partial class Api
{
    [ThreadStatic] private static string? _error;

    /// <summary>The message of the most recent failed call on this thread.</summary>
    public static string GetError() => _error ?? "unknown error";

    private static bool Fail(string message)
    {
        _error = message;
        return false;
    }

    private sealed class Pending
    {
        public bool Done;
        public uint Status;
        public nint Result;
        public string? Message;
    }

    // Callbacks fire from DevicePoll or ProcessEvents on this thread. Poll until the operation reports back.
    private static void Wait(nint instance, nint device, Pending pending)
    {
        for (int i = 0; !pending.Done; i++)
        {
            if (device != 0) W.DevicePoll(device, 1, null);
            W.InstanceProcessEvents(instance);
            if (i > 100000) throw new TimeoutException("The WebGPU device did not answer.");
        }
    }

    private static Pending Begin(out GCHandle handle)
    {
        var pending = new Pending();
        handle = GCHandle.Alloc(pending);
        return pending;
    }

    private static Pending RequestAdapter(nint instance, N.RequestAdapterOptions* options)
    {
        var adapter = Begin(out var handle);
        try
        {
            W.InstanceRequestAdapter(instance, options, new N.RequestAdapterCallbackInfo
            {
                Mode = N.CallbackMode.AllowSpontaneous,
                Callback = (nint)(delegate* unmanaged<N.RequestAdapterStatus, nint, N.StringView, void*, void*, void>)&AdapterReady,
                Userdata1 = (void*)GCHandle.ToIntPtr(handle)
            });
            Wait(instance, 0, adapter);
        }
        finally { handle.Free(); }
        return adapter;
    }

    private static Pending From(void* userdata) => (Pending)GCHandle.FromIntPtr((nint)userdata).Target!;

    [UnmanagedCallersOnly]
    private static void AdapterReady(N.RequestAdapterStatus status, nint adapter, N.StringView message, void* user, void* _)
    {
        var pending = From(user);
        (pending.Status, pending.Result, pending.Message, pending.Done) = ((uint)status, adapter, W.Read(message), true);
    }

    [UnmanagedCallersOnly]
    private static void DeviceReady(N.RequestDeviceStatus status, nint device, N.StringView message, void* user, void* _)
    {
        var pending = From(user);
        (pending.Status, pending.Result, pending.Message, pending.Done) = ((uint)status, device, W.Read(message), true);
    }

    [UnmanagedCallersOnly]
    private static void ScopePopped(N.PopErrorScopeStatus status, N.ErrorType type, N.StringView message, void* user, void* _)
    {
        var pending = From(user);
        (pending.Status, pending.Message, pending.Done) = ((uint)type, W.Read(message), true);
    }

    [UnmanagedCallersOnly]
    private static void Mapped(N.MapAsyncStatus status, N.StringView message, void* user, void* _)
    {
        var pending = From(user);
        (pending.Status, pending.Message, pending.Done) = ((uint)status, W.Read(message), true);
    }

    [UnmanagedCallersOnly]
    private static void WorkDone(N.QueueWorkDoneStatus status, N.StringView message, void* user, void* _)
    {
        var pending = From(user);
        (pending.Status, pending.Done) = ((uint)status, true);
    }

    [UnmanagedCallersOnly]
    private static void Uncaptured(nint* device, N.ErrorType type, N.StringView message, void* user, void* _)
    {
        if (GCHandle.FromIntPtr((nint)user).Target is Device owner)
            owner.Errors.Enqueue($"{type}: {W.Read(message)}");
    }

    [UnmanagedCallersOnly]
    private static void Lost(nint* device, N.DeviceLostReason reason, N.StringView message, void* user, void* _)
    {
        if (reason != N.DeviceLostReason.Destroyed && reason != N.DeviceLostReason.CallbackCancelled &&
            GCHandle.FromIntPtr((nint)user).Target is Device owner)
            owner.Errors.Enqueue($"Device lost ({reason}): {W.Read(message)}");
    }

    /// <summary>Open the default adapter. Windows prefers Vulkan. Set MANTIS_GPU_BACKEND to vulkan, metal, d3d12 or gl to choose one.</summary>
    public static nint CreateGPUDevice(GPUShaderFormat formats, bool debugMode, string? name)
    {
        var device = new Device();
        if (W.IsBrowser) return BrowserDevice(device);
        try
        {
            var instanceInfo = N.InstanceDescriptor.Init;
            // Without these, wgpu checks every indirect draw on the graphics card first: a compute pass and a second
            // copy of the arguments before each render pass. Mantis's own compute shaders write those arguments.
            var extras = new N.Wgpu.InstanceExtras { Chain = new() { SType = N.Wgpu.InstanceExtras.Kind } };
            if (Environment.GetEnvironmentVariable("MANTIS_CHECK_INDIRECT") != "1") instanceInfo.NextInChain = &extras.Chain;
            device.Instance = W.CreateInstance(&instanceInfo);
            if (device.Instance == 0) { Fail("wgpuCreateInstance failed."); return 0; }

            var options = N.RequestAdapterOptions.Init;
            options.PowerPreference = N.PowerPreference.HighPerformance;
            string? choice = (Environment.GetEnvironmentVariable("MANTIS_GPU_BACKEND") ?? name)?.ToLowerInvariant();
            options.BackendType = choice switch
            {
                "vulkan" => N.BackendType.Vulkan,
                "metal" => N.BackendType.Metal,
                "d3d12" => N.BackendType.D3D12,
                "gl" or "opengl" => N.BackendType.OpenGL,
                // Windows prefers Vulkan: Direct3D 12 starts slower, takes more GPU time and draws differently (docs/progress/2026-12-24-direct3d-12-and-gpu-gaps.md).
                _ when OperatingSystem.IsWindows() => N.BackendType.Vulkan,
                _ => N.BackendType.Undefined
            };
            var adapter = RequestAdapter(device.Instance, &options);
            if (adapter.Result == 0 && choice is null && options.BackendType != N.BackendType.Undefined)
            {
                // No Vulkan driver: take whatever the system offers.
                options.BackendType = N.BackendType.Undefined;
                adapter = RequestAdapter(device.Instance, &options);
            }
            if (adapter.Result == 0) { Fail($"No WebGPU adapter: {adapter.Message}"); Release(device); return 0; }
            device.Adapter = adapter.Result;

            var info = N.AdapterInfo.Init;
            if (W.AdapterGetInfo(device.Adapter, &info) == N.Status.Success)
            {
                device.Backend = info.BackendType switch
                {
                    N.BackendType.Vulkan => "vulkan",
                    N.BackendType.Metal => "metal",
                    N.BackendType.D3D12 => "d3d12",
                    N.BackendType.D3D11 => "d3d11",
                    N.BackendType.OpenGL => "opengl",
                    N.BackendType.OpenGLES => "opengles",
                    N.BackendType.WebGPU => "webgpu",
                    _ => info.BackendType.ToString().ToLowerInvariant()
                };
                device.Name = W.Read(info.Device) is { Length: > 0 } deviceName ? deviceName : "unknown";
                device.Description = W.Read(info.Description) ?? "";
                // The physical adapter names the cache folder. Everything that can change what the driver
                // compiles goes into the stamp, which discards the cache when it differs.
                device.AdapterKey = $"{device.Backend}-{info.VendorID:x4}-{info.DeviceID:x4}";
                device.DriverStamp = string.Join(" | ", device.Backend, $"{info.VendorID:x4}:{info.DeviceID:x4}",
                    W.Read(info.Vendor), W.Read(info.Architecture), device.Name, device.Description, $"wgpu-native {GetGPUVersion()}");
                W.AdapterInfoFreeMembers(info);
            }

            var limits = N.Limits.Init;
            W.AdapterGetLimits(device.Adapter, &limits);
            if (Environment.GetEnvironmentVariable("MANTIS_GPU_LIMITS") == "iphone") LikeAPhone(ref limits);
            device.Varyings = limits.MaxInterStageShaderVariables;
            device.UniformAlignment = Math.Max(limits.MinUniformBufferOffsetAlignment, 16);
            device.MaxUniformBinding = limits.MaxUniformBufferBindingSize;
            device.MaxTextureSize = limits.MaxTextureDimension2D;
            device.MaxStorageBinding = StorageBinding(limits.MaxStorageBufferBindingSize, limits.MaxBufferSize);
            Span<N.FeatureName> features = stackalloc N.FeatureName[5];
            int count = 0;
            if (W.AdapterHasFeature(device.Adapter, N.FeatureName.TextureCompressionBC) != 0)
            {
                features[count++] = N.FeatureName.TextureCompressionBC;
                device.Bc = true;
            }
            if (W.AdapterHasFeature(device.Adapter, N.FeatureName.TextureCompressionASTC) != 0)
            {
                features[count++] = N.FeatureName.TextureCompressionASTC;
                device.Astc = true;
            }
            if (W.AdapterHasFeature(device.Adapter, N.FeatureName.TimestampQuery) != 0)
            {
                features[count++] = N.FeatureName.TimestampQuery;
                device.Timestamps = true;
            }
            if (W.AdapterHasFeature(device.Adapter, N.FeatureName.IndirectFirstInstance) != 0)
            {
                features[count++] = N.FeatureName.IndirectFirstInstance;
                device.IndirectFirstInstance = true;
            }
            if (W.AdapterHasFeature(device.Adapter, N.Wgpu.ShaderEarlyDepthTest) != 0)
            {
                features[count++] = N.Wgpu.ShaderEarlyDepthTest;
                device.EarlyDepth = true;
            }

            device.Self = GCHandle.Alloc(device, GCHandleType.Weak);
            var result = Begin(out var deviceHandle);
            try
            {
                fixed (N.FeatureName* required = features)
                {
                    var descriptor = N.DeviceDescriptor.Init;
                    descriptor.RequiredFeatureCount = (nuint)count;
                    descriptor.RequiredFeatures = required;
                    descriptor.RequiredLimits = &limits;
                    descriptor.UncapturedErrorCallbackInfo = new N.UncapturedErrorCallbackInfo
                    {
                        Callback = (nint)(delegate* unmanaged<nint*, N.ErrorType, N.StringView, void*, void*, void>)&Uncaptured,
                        Userdata1 = (void*)GCHandle.ToIntPtr(device.Self)
                    };
                    descriptor.DeviceLostCallbackInfo = new N.DeviceLostCallbackInfo
                    {
                        Mode = N.CallbackMode.AllowSpontaneous,
                        Callback = (nint)(delegate* unmanaged<nint*, N.DeviceLostReason, N.StringView, void*, void*, void>)&Lost,
                        Userdata1 = (void*)GCHandle.ToIntPtr(device.Self)
                    };
                    W.AdapterRequestDevice(device.Adapter, &descriptor, new N.RequestDeviceCallbackInfo
                    {
                        Mode = N.CallbackMode.AllowSpontaneous,
                        Callback = (nint)(delegate* unmanaged<N.RequestDeviceStatus, nint, N.StringView, void*, void*, void>)&DeviceReady,
                        Userdata1 = (void*)GCHandle.ToIntPtr(deviceHandle)
                    });
                }
                Wait(device.Instance, 0, result);
            }
            finally { deviceHandle.Free(); }
            if (result.Result == 0) { Fail($"No WebGPU device: {result.Message}"); Release(device); return 0; }
            device.Handle = result.Result;
            device.Queue = W.DeviceGetQueue(device.Handle);
            return Handle(device);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            Fail($"wgpu-native is missing or incompatible: {e.Message}");
            return 0;
        }
    }

    // What wgpu reports for an iPhone with an A8 to A10, the smallest that runs iOS 15. With MANTIS_GPU_LIMITS=iphone the
    // checks of wgpu find on any computer what would only fail on the phone.
    private static void LikeAPhone(ref N.Limits limits)
    {
        limits.MaxInterStageShaderVariables = Math.Min(limits.MaxInterStageShaderVariables, 15);
        limits.MaxTextureDimension2D = Math.Min(limits.MaxTextureDimension2D, 8192);
        limits.MaxSampledTexturesPerShaderStage = Math.Min(limits.MaxSampledTexturesPerShaderStage, 31);
        limits.MaxSamplersPerShaderStage = Math.Min(limits.MaxSamplersPerShaderStage, 16);
        limits.MaxStorageBuffersPerShaderStage = Math.Min(limits.MaxStorageBuffersPerShaderStage, 31);
        limits.MaxUniformBuffersPerShaderStage = Math.Min(limits.MaxUniformBuffersPerShaderStage, 31);
        limits.MaxColorAttachmentBytesPerSample = Math.Min(limits.MaxColorAttachmentBytesPerSample, 32);
        limits.MaxComputeWorkgroupStorageSize = Math.Min(limits.MaxComputeWorkgroupStorageSize, 16 << 10);
        limits.MaxComputeInvocationsPerWorkgroup = Math.Min(limits.MaxComputeInvocationsPerWorkgroup, 512);
        limits.MaxComputeWorkgroupSizeX = Math.Min(limits.MaxComputeWorkgroupSizeX, 512);
        limits.MaxComputeWorkgroupSizeY = Math.Min(limits.MaxComputeWorkgroupSizeY, 512);
        limits.MaxComputeWorkgroupSizeZ = Math.Min(limits.MaxComputeWorkgroupSizeZ, 512);
    }

    // Sizes and offsets are 32-bit in this API.
    private static long StorageBinding(double binding, double buffer) => (long)Math.Min(Math.Min(binding, buffer), uint.MaxValue - 255);

    // The page opened the adapter and device before .NET started. Errors arrive asynchronously and are queued in gpu.js.
    private static nint BrowserDevice(Device device)
    {
        device.Adapter = N.Browser.Adapter();
        device.Handle = N.Browser.Device();
        device.Queue = N.Browser.Queue();
        if (device.Handle == 0) { Fail("This browser has no WebGPU device."); return 0; }
        var info = N.Browser.AdapterInfo().Split('\n');
        device.Backend = "webgpu";
        device.Name = string.Join(' ', info[..2].Where(part => part.Length > 0)) is { Length: > 0 } adapterName ? adapterName : "unknown";
        device.Description = info.Length > 3 ? info[3] : "";
        device.UniformAlignment = Math.Max((uint)N.Browser.Limit("minUniformBufferOffsetAlignment"), 16);
        device.MaxUniformBinding = (ulong)N.Browser.Limit("maxUniformBufferBindingSize");
        device.MaxTextureSize = (uint)N.Browser.Limit("maxTextureDimension2D");
        // Every browser has at least 16.
        device.Varyings = 16;
        device.MaxStorageBinding = StorageBinding(N.Browser.Limit("maxStorageBufferBindingSize"), N.Browser.Limit("maxBufferSize"));
        device.Bc = N.Browser.HasFeature("texture-compression-bc");
        device.Astc = N.Browser.HasFeature("texture-compression-astc");
        device.IndirectFirstInstance = N.Browser.HasFeature("indirect-first-instance");
        device.Timestamps = N.Browser.HasFeature("timestamp-query");
        return Handle(device);
    }

    /// <summary>Whether a compute pass may write a first instance into the arguments of an indirect draw.</summary>
    public static bool GPUIndirectFirstInstance(nint device) => Get<Device>(device).IndirectFirstInstance;

    /// <summary>
    /// Whether a fragment program that writes its depth may say with <c>@early_depth_test</c> that it only moves away,
    /// so that the GPU can test the depth of the triangle first. No browser knows the attribute.
    /// </summary>
    public static bool GPUEarlyDepth(nint device) => Get<Device>(device).EarlyDepth;

    /// <summary>How many values a vertex program can pass to a fragment program: at least 16, but 15 on an iPhone.</summary>
    public static uint GPUVaryings(nint device) => Get<Device>(device).Varyings;

    /// <summary>The adapter's backend, such as vulkan or metal.</summary>
    public static string GetGPUDeviceDriver(nint device) => Get<Device>(device).Backend;

    /// <summary>The adapter's device name, such as llvmpipe (LLVM 19.1.1, 256 bits).</summary>
    public static string GetGPUDeviceName(nint device) => Get<Device>(device).Name;

    /// <summary>The driver's own name and version as the backend reports them, or an empty string.</summary>
    public static string GetGPUDeviceDescription(nint device) => Get<Device>(device).Description;

    /// <summary>The wgpu-native release, such as 29.0.1.1.</summary>
    public static string GetGPUVersion()
    {
        if (W.IsBrowser) return "browser";
        uint v = W.GetVersion();
        return $"{v >> 24}.{(v >> 16) & 0xff}.{(v >> 8) & 0xff}.{v & 0xff}";
    }

    public static bool WaitForGPUIdle(nint device)
    {
        var owner = Get<Device>(device);
        // The page cannot block. Work submitted from the frame callback finishes before the next one.
        if (W.IsBrowser) return TakeErrors(owner);
        Drain(owner);
        var pending = Begin(out var handle);
        try
        {
            W.QueueOnSubmittedWorkDone(owner.Queue, new N.QueueWorkDoneCallbackInfo
            {
                Mode = N.CallbackMode.AllowSpontaneous,
                Callback = (nint)(delegate* unmanaged<N.QueueWorkDoneStatus, N.StringView, void*, void*, void>)&WorkDone,
                Userdata1 = (void*)GCHandle.ToIntPtr(handle)
            });
            Wait(owner.Instance, owner.Handle, pending);
        }
        finally { handle.Free(); }
        return TakeErrors(owner);
    }

    // Report validation errors raised since the last check.
    private static bool TakeErrors(Device device)
    {
        if (W.IsBrowser && N.Browser.TakeErrors() is { } reported) device.Errors.Enqueue(reported);
        if (device.Errors.IsEmpty) return true;
        var messages = new List<string>();
        while (device.Errors.TryDequeue(out var message)) messages.Add(message);
        return Fail(string.Join(" ", messages));
    }

    // Wrap a creation call in validation and memory error scopes: PopScopes(d, PushScopes(d) ? Create() : 0, Release).
    private static bool PushScopes(Device device)
    {
        if (W.IsBrowser) return true;
        W.DevicePushErrorScope(device.Handle, N.ErrorFilter.OutOfMemory);
        W.DevicePushErrorScope(device.Handle, N.ErrorFilter.Validation);
        return true;
    }

    private static nint PopScopes(Device device, nint result, Action<nint> release)
    {
        // Browser validation errors are asynchronous. They surface at the next submit.
        if (W.IsBrowser)
        {
            if (result == 0) Fail("creation failed");
            return result;
        }
        string? error = null;
        for (int i = 0; i < 2; i++)
        {
            var pending = Begin(out var handle);
            try
            {
                W.DevicePopErrorScope(device.Handle, new N.PopErrorScopeCallbackInfo
                {
                    Mode = N.CallbackMode.AllowSpontaneous,
                    Callback = (nint)(delegate* unmanaged<N.PopErrorScopeStatus, N.ErrorType, N.StringView, void*, void*, void>)&ScopePopped,
                    Userdata1 = (void*)GCHandle.ToIntPtr(handle)
                });
                Wait(device.Instance, 0, pending);
            }
            finally { handle.Free(); }
            if ((N.ErrorType)pending.Status is not (N.ErrorType.NoError or 0)) error ??= pending.Message ?? "unknown error";
        }
        if (error == null && result != 0) return result;
        if (result != 0) release(result);
        Fail(error ?? "creation failed");
        return 0;
    }

    public static void DestroyGPUDevice(nint device)
    {
        var owner = Get<Device>(device);
        owner.Builder.Close();
        WaitForGPUIdle(device);
        owner.Submitter?.Dispose();
        ReleaseTiming(owner);
        if (!W.IsBrowser) ReleaseStaging(owner);
        ReleaseShared(owner);
        FlushGPUPipelineCache(device);
        CloseCache(owner);
        foreach (var source in owner.CompactModules.Values) source.Release();
        foreach (var window in owner.Windows.ToArray()) ReleaseSurface(owner, window);
        while (owner.UniformPool.TryPop(out var chunk)) ReleaseUniforms(chunk);
        foreach (var group in owner.TextureGroups.Values) W.BindGroupRelease(group);
        owner.TextureGroups.Clear();
        foreach (var layout in owner.UniformLayouts.Values) W.BindGroupLayoutRelease(layout);
        foreach (var layout in owner.TextureLayouts.Values) W.BindGroupLayoutRelease(layout);
        foreach (var layout in owner.PipelineLayouts.Values) W.PipelineLayoutRelease(layout);
        foreach (var blit in owner.Blits.Values) W.RenderPipelineRelease(blit);
        foreach (var sampler in owner.Unfiltered.Values) W.SamplerRelease(sampler);
        if (owner.BlitModule != 0) W.ShaderModuleRelease(owner.BlitModule);
        if (owner.BlitLayout != 0) W.BindGroupLayoutRelease(owner.BlitLayout);
        if (owner.BlitLinear != 0) W.SamplerRelease(owner.BlitLinear);
        if (owner.NearestClamp != 0) W.SamplerRelease(owner.NearestClamp);
        if (owner.EmptyGroup != 0) W.BindGroupRelease(owner.EmptyGroup);
        if (owner.EmptyLayout != 0) W.BindGroupLayoutRelease(owner.EmptyLayout);
        Release(owner);
        Free(device);
    }

    private static void Release(Device device)
    {
        if (device.Queue != 0) W.QueueRelease(device.Queue);
        if (device.Handle != 0) W.DeviceRelease(device.Handle);
        if (device.Adapter != 0) W.AdapterRelease(device.Adapter);
        if (device.Instance != 0) W.InstanceRelease(device.Instance);
        if (device.Self.IsAllocated) device.Self.Free();
        device.Queue = device.Handle = device.Adapter = device.Instance = 0;
    }
}
