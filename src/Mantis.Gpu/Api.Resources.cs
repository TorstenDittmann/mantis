using System.Runtime.InteropServices;
using System.Text;
using N = Mantis.Gpu.Native;
using W = Mantis.Gpu.Native.Gpu;

            // The lit fragment reads the first vertex uniform directly for per-draw constants.
namespace Mantis.Gpu;

public static unsafe partial class Api
{
    // Software renderers filter with anisotropy a hundred times slower. This caps it for pictures taken on such a machine.
    private static readonly int MostAnisotropy = int.TryParse(Environment.GetEnvironmentVariable("MANTIS_ANISOTROPY"), out int most) ? Math.Clamp(most, 1, 16) : 16;

    private static N.TextureFormat ToNative(GPUTextureFormat format) => format switch
    {
        GPUTextureFormat.R8G8B8A8Unorm => N.TextureFormat.RGBA8Unorm,
        GPUTextureFormat.R8Unorm => N.TextureFormat.R8Unorm,
        GPUTextureFormat.R8G8B8A8UnormSRGB => N.TextureFormat.RGBA8UnormSrgb,
        GPUTextureFormat.B8G8R8A8Unorm => N.TextureFormat.BGRA8Unorm,
        GPUTextureFormat.R16G16B16A16Float => N.TextureFormat.RGBA16Float,
        GPUTextureFormat.R16G16Float => N.TextureFormat.RG16Float,
        GPUTextureFormat.R32G32B32A32Float => N.TextureFormat.RGBA32Float,
        GPUTextureFormat.D32Float => N.TextureFormat.Depth32Float,
        GPUTextureFormat.BC5RGUnorm => N.TextureFormat.BC5RGUnorm,
        GPUTextureFormat.BC7RGBAUnorm => N.TextureFormat.BC7RGBAUnorm,
        GPUTextureFormat.BC7RGBAUnormSRGB => N.TextureFormat.BC7RGBAUnormSrgb,
        GPUTextureFormat.ASTC4X4Unorm => N.TextureFormat.ASTC4x4Unorm,
        GPUTextureFormat.ASTC4X4UnormSRGB => N.TextureFormat.ASTC4x4UnormSrgb,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported texture format.")
    };

    // Bytes per texel, or per 4x4 block for compressed formats.
    private static (uint Bytes, uint Block) TexelSize(GPUTextureFormat format) => format switch
    {
        GPUTextureFormat.R16G16B16A16Float => (8, 1),
        GPUTextureFormat.R8Unorm => (1, 1),
        GPUTextureFormat.R32G32B32A32Float => (16, 1),
        GPUTextureFormat.BC5RGUnorm or GPUTextureFormat.BC7RGBAUnorm or GPUTextureFormat.BC7RGBAUnormSRGB
            or GPUTextureFormat.ASTC4X4Unorm or GPUTextureFormat.ASTC4X4UnormSRGB => (16, 4),
        _ => (4, 1)
    };

    private static bool Compressed(GPUTextureFormat format) => TexelSize(format).Block > 1;
    private static bool Renderable(GPUTextureFormat format) => !Compressed(format);

    private static uint Samples(GPUSampleCount count) => count switch
    {
        GPUSampleCount.SampleCount2 => 2,
        GPUSampleCount.SampleCount4 => 4,
        GPUSampleCount.SampleCount8 => 8,
        _ => 1
    };

    public static bool GPUTextureSupportsFormat(nint device, GPUTextureFormat format, GPUTextureType type,
        GPUTextureUsageFlags usage)
    {
        var owner = Get<Device>(device);
        if (type == GPUTextureType.TextureType2DArray)
            return format == GPUTextureFormat.D32Float && (usage & GPUTextureUsageFlags.ColorTarget) == 0;
        if (type != GPUTextureType.TextureType2D) return false;
        if (format is GPUTextureFormat.BC5RGUnorm or GPUTextureFormat.BC7RGBAUnorm or GPUTextureFormat.BC7RGBAUnormSRGB)
            return owner.Bc && (usage & ~GPUTextureUsageFlags.Sampler) == 0;
        if (format is GPUTextureFormat.ASTC4X4Unorm or GPUTextureFormat.ASTC4X4UnormSRGB)
            return owner.Astc && (usage & ~GPUTextureUsageFlags.Sampler) == 0;
        if (format == GPUTextureFormat.D32Float) return (usage & GPUTextureUsageFlags.ColorTarget) == 0;
        return (usage & GPUTextureUsageFlags.DepthStencilTarget) == 0;
    }

    // WebGPU guarantees one and four samples for renderable color formats except RGBA32F, and for depth.
    public static bool GPUTextureSupportsSampleCount(nint device, GPUTextureFormat format, GPUSampleCount count) =>
        count switch
        {
            GPUSampleCount.SampleCount1 => true,
            GPUSampleCount.SampleCount4 => Renderable(format) && format != GPUTextureFormat.R32G32B32A32Float,
            _ => false
        };

    public static nint CreateGPUTexture(nint device, in GPUTextureCreateInfo info)
    {
        var owner = Get<Device>(device);
        bool volume = info.Type == GPUTextureType.TextureType3D;
        bool array = info.Type == GPUTextureType.TextureType2DArray;
        if (array && (!GPUTextureSupportsFormat(device, info.Format, info.Type, info.Usage) || info.LayerCountOrDepth == 0 ||
            info.NumLevels > 1 || info.SampleCount != GPUSampleCount.SampleCount1))
        {
            Fail("2D arrays require depth layers, one level and one sample.");
            return 0;
        }
        if (!volume && !array && (info.Type != GPUTextureType.TextureType2D || info.LayerCountOrDepth > 1))
        {
            Fail("Expected a 2D texture, a depth array or a 3D texture.");
            return 0;
        }
        if (volume && (info.NumLevels > 1 || info.SampleCount != GPUSampleCount.SampleCount1))
        {
            Fail("3D textures have one level and one sample.");
            return 0;
        }
        var texture = new Texture
        {
            Format = info.Format,
            Native = ToNative(info.Format),
            Width = info.Width,
            Height = info.Height,
            Levels = Math.Max(1, info.NumLevels),
            Samples = Samples(info.SampleCount),
            Depth = info.Format == GPUTextureFormat.D32Float,
            Volume = volume,
            Layers = volume || array ? Math.Max(1, info.LayerCountOrDepth) : 1,
            Unfilterable = info.Format is GPUTextureFormat.D32Float or GPUTextureFormat.R32G32B32A32Float
        };
        var usage = N.TextureUsage.None;
        if (texture.Samples == 1) usage |= N.TextureUsage.CopySrc | N.TextureUsage.CopyDst;
        if ((info.Usage & GPUTextureUsageFlags.Sampler) != 0) usage |= N.TextureUsage.TextureBinding;
        if ((info.Usage & (GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.DepthStencilTarget)) != 0)
            usage |= N.TextureUsage.RenderAttachment;
        // Runtime mip chains are generated by rendering each level from the one above it.
        if (texture.Levels > 1 && Renderable(info.Format)) usage |= N.TextureUsage.RenderAttachment;
        var descriptor = N.TextureDescriptor.Init;
        descriptor.Usage = usage;
        descriptor.Dimension = volume ? N.TextureDimension._3D : N.TextureDimension._2D;
        descriptor.Size = new N.Extent3D { Width = info.Width, Height = info.Height, DepthOrArrayLayers = texture.Layers };
        descriptor.Format = texture.Native;
        descriptor.MipLevelCount = texture.Levels;
        descriptor.SampleCount = texture.Samples;
        texture.Handle = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateTexture(owner.Handle, &descriptor) : 0, W.TextureRelease);
        if (texture.Handle == 0) return 0;
        var view = N.TextureViewDescriptor.Init;
        view.Dimension = volume ? N.TextureViewDimension._3D : N.TextureViewDimension._2D;
        view.BaseArrayLayer = 0;
        view.ArrayLayerCount = 1;
        texture.View = W.TextureCreateView(texture.Handle, &view);
        if (array)
        {
            view.Dimension = N.TextureViewDimension._2DArray;
            view.ArrayLayerCount = texture.Layers;
            texture.ArrayView = W.TextureCreateView(texture.Handle, &view);
        }
        return Handle(texture);
    }

    public static void ReleaseGPUTexture(nint device, nint texture)
    {
        if (texture == 0) return;
        var owned = Get<Texture>(texture);
        if (--owned.Holders > 0) return;
        ReleaseTexture(owned);
        Free(texture);
    }

    /// <summary>Hold a texture once more. It then takes one more release to let it go.</summary>
    public static nint HoldGPUTexture(nint texture)
    {
        Get<Texture>(texture).Holders++;
        return texture;
    }

    /// <summary>Hold a buffer once more. It then takes one more release to let it go.</summary>
    public static nint HoldGPUBuffer(nint buffer)
    {
        Get<Buffer>(buffer).Holders++;
        return buffer;
    }

    /// <summary>Whether one release lets the buffer go.</summary>
    public static bool IsGPUBufferHeldOnce(nint buffer) => Get<Buffer>(buffer).Holders == 1;

    private static void DropGroups(Bindable item)
    {
        if (item.GroupsOn is not { } device || item.Groups is not { } keys) return;
        lock (device.TextureGroups)
        {
            // Another texture of the same group may have dropped it already.
            foreach (var key in keys)
                if (device.TextureGroups.Remove(key, out var group)) W.BindGroupRelease(group);
        }
        item.Groups = null;
    }

    private static void ReleaseTexture(Texture texture)
    {
        DropGroups(texture);
        if (texture.LayerViews != null)
            foreach (var view in texture.LayerViews)
                if (view != 0) W.TextureViewRelease(view);
        if (texture.ArrayView != 0) W.TextureViewRelease(texture.ArrayView);
        if (texture.LevelViews != null)
            foreach (var view in texture.LevelViews)
                if (view != 0) W.TextureViewRelease(view);
        if (texture.View != 0) W.TextureViewRelease(texture.View);
        if (texture.Handle != 0) W.TextureRelease(texture.Handle);
        texture.View = texture.Handle = 0;
    }

    private static N.AddressMode Address(GPUSamplerAddressMode mode) => mode switch
    {
        GPUSamplerAddressMode.Repeat => N.AddressMode.Repeat,
        GPUSamplerAddressMode.MirroredRepeat => N.AddressMode.MirrorRepeat,
        _ => N.AddressMode.ClampToEdge
    };

    public static nint CreateGPUSampler(nint device, in GPUSamplerCreateInfo info)
    {
        var owner = Get<Device>(device);
        var descriptor = N.SamplerDescriptor.Init;
        descriptor.AddressModeU = Address(info.AddressModeU);
        descriptor.AddressModeV = Address(info.AddressModeV);
        descriptor.AddressModeW = Address(info.AddressModeW);
        descriptor.MinFilter = info.MinFilter == GPUFilter.Linear ? N.FilterMode.Linear : N.FilterMode.Nearest;
        descriptor.MagFilter = info.MagFilter == GPUFilter.Linear ? N.FilterMode.Linear : N.FilterMode.Nearest;
        descriptor.MipmapFilter = info.MipmapMode == GPUSamplerMipmapMode.Linear ? N.MipmapFilterMode.Linear : N.MipmapFilterMode.Nearest;
        descriptor.LodMinClamp = info.MinLod;
        descriptor.LodMaxClamp = Math.Max(info.MaxLod, info.MinLod); // 0 keeps sampling on the base level.
        // Anisotropy requires linear filtering throughout.
        bool linear = info.MinFilter == GPUFilter.Linear && info.MagFilter == GPUFilter.Linear &&
                      info.MipmapMode == GPUSamplerMipmapMode.Linear;
        descriptor.MaxAnisotropy = (ushort)(info.EnableAnisotropy && linear ? Math.Clamp(info.MaxAnisotropy, 1, MostAnisotropy) : 1);
        nint handle = W.DeviceCreateSampler(owner.Handle, &descriptor);
        if (handle == 0) { Fail("wgpuDeviceCreateSampler failed."); return 0; }
        return Handle(new Sampler
        {
            Handle = handle,
            Filtering = info.MinFilter == GPUFilter.Linear || info.MagFilter == GPUFilter.Linear ||
                        info.MipmapMode == GPUSamplerMipmapMode.Linear,
            Address = info.AddressModeU
        });
    }

    public static void ReleaseGPUSampler(nint device, nint sampler)
    {
        if (sampler == 0) return;
        var owned = Get<Sampler>(sampler);
        DropGroups(owned);
        W.SamplerRelease(owned.Handle);
        Free(sampler);
    }

    public static nint CreateGPUBuffer(nint device, in GPUBufferCreateInfo info)
    {
        var owner = Get<Device>(device);
        if (info.Stride != 0 && ShareBuffer(owner, (info.Size + 3u) & ~3u, info.Usage, info.Stride) is { } shared) return Handle(shared);
        var descriptor = N.BufferDescriptor.Init;
        descriptor.Size = (info.Size + 3u) & ~3u;
        descriptor.Usage = N.BufferUsage.CopyDst | N.BufferUsage.CopySrc |
                           ((info.Usage & GPUBufferUsageFlags.Index) != 0 ? N.BufferUsage.Index : 0) |
                           ((info.Usage & GPUBufferUsageFlags.Vertex) != 0 ? N.BufferUsage.Vertex : 0) |
                           ((info.Usage & GPUBufferUsageFlags.Storage) != 0 ? N.BufferUsage.Storage : 0) |
                           ((info.Usage & GPUBufferUsageFlags.Indirect) != 0 ? N.BufferUsage.Indirect : 0);
        nint handle = PopScopes(owner, PushScopes(owner) ? W.DeviceCreateBuffer(owner.Handle, &descriptor) : 0, W.BufferRelease);
        return handle == 0 ? 0 : Handle(new Buffer { Handle = handle, Size = descriptor.Size });
    }

    public static void ReleaseGPUBuffer(nint device, nint buffer)
    {
        if (buffer == 0) return;
        var released = Get<Buffer>(buffer);
        if (--released.Holders > 0) return;
        if (released.Shared != null) ReturnShared(Get<Device>(device), released);
        else
        {
            DropGroups(released);
            W.BufferRelease(released.Handle);
        }
        Free(buffer);
    }

    // Transfer buffers live in host memory. Copies stage their bytes into the command buffer when recorded.
    public static nint CreateGPUTransferBuffer(nint device, in GPUTransferBufferCreateInfo info)
    {
        var transfer = new TransferBuffer
        {
            Size = info.Size,
            Usage = info.Usage,
            Memory = (byte*)NativeMemory.AlignedAlloc(Math.Max(info.Size, 16), 16)
        };
        return Handle(transfer);
    }

    public static nint MapGPUTransferBuffer(nint device, nint transferBuffer, bool cycle)
    {
        var owner = Get<Device>(device);
        var transfer = Get<TransferBuffer>(transferBuffer);
        if (transfer.Pending.Count > 0 && !Resolve(owner, transfer)) return 0;
        return (nint)transfer.Memory;
    }

    public static void UnmapGPUTransferBuffer(nint device, nint transferBuffer) { }

    public static void ReleaseGPUTransferBuffer(nint device, nint transferBuffer)
    {
        if (transferBuffer == 0) return;
        var transfer = Get<TransferBuffer>(transferBuffer);
        foreach (var readback in transfer.Pending) W.BufferRelease(readback.Buffer);
        transfer.Pending.Clear();
        NativeMemory.AlignedFree(transfer.Memory);
        transfer.Memory = null;
        Free(transferBuffer);
    }

    // Copy finished readbacks into host memory, removing the row padding WebGPU requires.
    private static bool Resolve(Device device, TransferBuffer transfer)
    {
        if (W.IsBrowser && transfer.Pending.Count > 0)
        {
            foreach (var readback in transfer.Pending) W.BufferRelease(readback.Buffer);
            transfer.Pending.Clear();
            return Fail("The browser cannot wait for a readback. Read the canvas instead.");
        }
        // A buffer must not be mapped before the frame that writes it is submitted.
        Drain(device);
        bool ok = true;
        foreach (var readback in transfer.Pending)
        {
            uint size = readback.AlignedRowBytes * readback.Rows;
            var pending = Begin(out var handle);
            try
            {
                W.BufferMapAsync(readback.Buffer, N.MapMode.Read, 0, size + 4, new N.BufferMapCallbackInfo
                {
                    Mode = N.CallbackMode.AllowSpontaneous,
                    Callback = (nint)(delegate* unmanaged<N.MapAsyncStatus, N.StringView, void*, void*, void>)&Mapped,
                    Userdata1 = (void*)GCHandle.ToIntPtr(handle)
                });
                Wait(device.Instance, device.Handle, pending);
            }
            finally { handle.Free(); }
            if ((N.MapAsyncStatus)pending.Status != N.MapAsyncStatus.Success)
            {
                ok = Fail($"Readback failed: {pending.Message}");
                W.BufferRelease(readback.Buffer);
                continue;
            }
            var source = (byte*)W.BufferGetConstMappedRange(readback.Buffer, 0, size + 4);
            if (*(uint*)(source + size) != ReadbackMark)
            {
                ok = Fail("The GPU stopped before it finished this frame. Its memory is probably full.");
                W.BufferUnmap(readback.Buffer);
                W.BufferRelease(readback.Buffer);
                continue;
            }
            for (uint row = 0; row < readback.Rows; row++)
                System.Buffer.MemoryCopy(source + row * readback.AlignedRowBytes,
                    transfer.Memory + readback.Offset + row * readback.RowBytes, readback.RowBytes, readback.RowBytes);
            W.BufferUnmap(readback.Buffer);
            W.BufferRelease(readback.Buffer);
        }
        transfer.Pending.Clear();
        return ok;
    }

    /// <summary>The WebGPU texture behind a texture handle: a wgpu-native pointer, or the gpu.js handle in the browser.</summary>
    public static nint GetGPUTextureNative(nint texture) => Get<Texture>(texture).Handle;

    private static ReadOnlySpan<byte> UniformityOff => "diagnostic(off, derivative_uniformity);\n"u8;

    public static nint CreateGPUShader(nint device, in GPUShaderCreateInfo info, ReadOnlySpan<byte> code, string entrypoint)
    {
        var owner = Get<Device>(device);
        if (info.Format != GPUShaderFormat.WGSL)
        {
            Fail("Shaders must be WGSL.");
            return 0;
        }
        if (info.DepthArraySlots > ushort.MaxValue || (info.DepthArraySlots & (info.VolumeSlots | info.MultisampledSlots)) != 0
            || info.NumSamplers < 16 && info.DepthArraySlots >> (int)info.NumSamplers != 0)
        {
            Fail("Depth arrays require distinct, declared 2D array slots.");
            return 0;
        }
        // naga names a GLSL entry point main.
        int length = code.IndexOf((byte)0) is >= 0 and var end ? end : code.Length;
        code = code[..length];
        // GLSL lets shadows and maps sample inside branches on varying values. Browsers enforce WGSL's
        // uniformity rule, which would reject those modules, so turn the derivative check off as GLSL does.
        if (code.IndexOf(UniformityOff) < 0)
        {
            var source = new byte[UniformityOff.Length + code.Length];
            UniformityOff.CopyTo(source);
            code.CopyTo(source.AsSpan(UniformityOff.Length));
            code = source;
            length = source.Length;
        }
        nint module = 0;
        string? hash = null;
        byte[]? text = null;
        if (owner.Plan.Recording || info.AtFirstUse)
        {
            text = code.ToArray();
            if (owner.Cache != null) hash = Hash(code);
        }
        else
        {
            if (owner.Cache != null) hash = Hash(code);
            module = Module(owner, code, hash, out double ms);
            owner.Pipelines.CompileMs += ms;
            if (module == 0) return 0;
        }
        return Handle(new Shader
        {
            Module = module,
            Stage = info.Stage,
            Samplers = info.NumSamplers,
            Uniforms = info.NumUniformBuffers,
            Multisampled = info.MultisampledSlots,
            Volumes = info.VolumeSlots,
            DepthArrays = info.DepthArraySlots,
            Entry = entrypoint,
            Hash = hash,
            Source = text == null ? null : new ShaderSource(text, hash),
            Code = info.Stage == GPUShaderStage.Vertex ? code.ToArray() : null
        });
    }

    public static nint CreateGPUShader(nint device, in GPUShaderCreateInfo info, string wgsl, string entrypoint) =>
        CreateGPUShader(device, info, Encoding.UTF8.GetBytes(wgsl), entrypoint);

    public static void ReleaseGPUShader(nint device, nint shader)
    {
        if (shader == 0) return;
        // Pipelines keep their own reference to the module.
        ReleaseModule(Get<Shader>(shader));
        Free(shader);
    }

    public static nint CreateGPUGraphicsPipeline(nint device, in GPUGraphicsPipelineCreateInfo info,
        ReadOnlySpan<GPUVertexBufferDescription> buffers, ReadOnlySpan<GPUVertexAttribute> attributes,
        ReadOnlySpan<GPUColorTargetDescription> targets)
    {
        var owner = Get<Device>(device);
        var vertex = Get<Shader>(info.VertexShader);
        var fragment = Get<Shader>(info.FragmentShader);
        AddModuleRef(vertex);
        AddModuleRef(fragment);
        var pipeline = new Pipeline
        {
            Device = owner,
            // The module references above belong to the pipeline. Keep the complete sampler layout.
            Vertex = vertex,
            Fragment = fragment,
            Info = info,
            Buffers = buffers.ToArray(),
            Attributes = attributes.ToArray(),
            Targets = targets.ToArray()
        };
        pipeline.DrawsVertices = Array.Exists(pipeline.Buffers, static b => HoldsVertices(b));
        pipeline.DrawsInstances = Array.Exists(pipeline.Buffers, static b => HoldsInstances(b));
        pipeline.VertexUniforms = UniformLayout(owner, N.ShaderStage.Vertex, (int)vertex.Uniforms);
        pipeline.FragmentUniforms = UniformLayout(owner, N.ShaderStage.Fragment, (int)fragment.Uniforms);
        pipeline.Recipe = owner.Cache != null ? Recipe(pipeline) : null;
        // Validate the default variant now, so an unsupported pipeline fails at creation.
        var handle = Handle(pipeline);
        // While planning, only the variants that draws ask for are compiled, and later.
        if (owner.Plan.Recording || info.AtFirstDraw) return handle;
        if (Build(pipeline, DefaultSignature(fragment), WithLayout(DefaultSignature(vertex), info.FirstLayout)) == null)
        {
            ReleaseGPUGraphicsPipeline(device, handle);
            return 0;
        }
        return handle;
    }

    public static void ReleaseGPUGraphicsPipeline(nint device, nint pipeline)
    {
        if (pipeline == 0) return;
        var owned = Get<Pipeline>(pipeline);
        foreach (var variant in owned.Variants.Values) W.RenderPipelineRelease(variant.Handle);
        owned.Variants.Clear();
        owned.Released = true;
        ReleaseModule(owned.Vertex);
        ReleaseModule(owned.Fragment);
        Free(pipeline);
    }

    // Bit n marks an unfilterable texture in slot n, and bit 32 + n a multisampled one, which is
    // unfilterable too. Unbound slots count as filterable.
    private const int MultisampledBit = 32;
    // Bit 16 + n marks a 3D texture in slot n. A stage has at most 16 texture slots.
    private const int VolumeBit = 16;
    private const int DepthArrayBit = 48;

    // The initial layout also has to match the dimensions declared in the shader.
    private static ulong DefaultSignature(Shader shader) =>
        shader.Multisampled | shader.DepthArrays | ((ulong)shader.Multisampled << MultisampledBit)
        | ((ulong)shader.Volumes << VolumeBit) | ((ulong)shader.DepthArrays << DepthArrayBit);

    private static ulong Signature(Shader shader, GPUTextureSamplerBinding[]? bindings)
    {
        ulong signature = (ulong)shader.DepthArrays << DepthArrayBit;
        if (bindings == null) return signature;
        for (int i = 0; i < shader.Samplers; i++)
        {
            if (bindings[i].Texture == 0) continue;
            var texture = Get<Texture>(bindings[i].Texture);
            if ((shader.DepthArrays & (1u << i)) != 0 && texture.ArrayView == 0)
                throw new ArgumentException($"Expected a depth array at texture slot {i}.");
            if (texture.Samples > 1) signature |= (1ul << i) | (1ul << (MultisampledBit + i));
            else if (texture.Unfilterable) signature |= 1ul << i;
            if (texture.Volume) signature |= 1ul << (VolumeBit + i);
        }
        return signature;
    }

    private static nint EmptyLayout(Device device)
    {
        if (device.EmptyLayout != 0) return device.EmptyLayout;
        var descriptor = N.BindGroupLayoutDescriptor.Init;
        device.EmptyLayout = W.DeviceCreateBindGroupLayout(device.Handle, &descriptor);
        var group = N.BindGroupDescriptor.Init;
        group.Layout = device.EmptyLayout;
        device.EmptyGroup = W.DeviceCreateBindGroup(device.Handle, &group);
        return device.EmptyLayout;
    }

    private static nint UniformLayout(Device device, N.ShaderStage stage, int count)
    {
        if (count == 0) return EmptyLayout(device);
        if (device.UniformLayouts.TryGetValue((stage, count), out var layout)) return layout;
        var entries = stackalloc N.BindGroupLayoutEntry[count];
        for (int i = 0; i < count; i++)
        {
            entries[i] = N.BindGroupLayoutEntry.Init;
            entries[i].Binding = (uint)i;
            entries[i].Visibility = stage == N.ShaderStage.Vertex && i == 0 ? stage | N.ShaderStage.Fragment : stage;
            entries[i].Buffer = new N.BufferBindingLayout { Type = N.BufferBindingType.Uniform, HasDynamicOffset = 1 };
        }
        var descriptor = N.BindGroupLayoutDescriptor.Init;
        descriptor.EntryCount = (nuint)count;
        descriptor.Entries = entries;
        layout = W.DeviceCreateBindGroupLayout(device.Handle, &descriptor);
        device.UniformLayouts[(stage, count)] = layout;
        return layout;
    }

    // Texture slot n binds the texture at 2n and its sampler at 2n + 1, as the WGSL conversion splits them. The instances
    // that a vertex stage reads by index follow them.
    private static nint TextureLayout(Device device, N.ShaderStage stage, ulong signature, int count)
    {
        bool instances = stage == N.ShaderStage.Vertex && (signature & StorageBit) != 0;
        if (count == 0 && !instances) return EmptyLayout(device);
        if (device.TextureLayouts.TryGetValue((stage, signature, count), out var layout)) return layout;
        var entries = stackalloc N.BindGroupLayoutEntry[count * 2 + 1];
        for (int i = 0; i < count; i++)
        {
            bool unfilterable = (signature & (1ul << i)) != 0;
            entries[2 * i] = N.BindGroupLayoutEntry.Init;
            entries[2 * i].Binding = (uint)(2 * i);
            entries[2 * i].Visibility = stage;
            entries[2 * i].Texture = new N.TextureBindingLayout
            {
                SampleType = unfilterable ? N.TextureSampleType.UnfilterableFloat : N.TextureSampleType.Float,
                ViewDimension = (signature & (1ul << (VolumeBit + i))) != 0 ? N.TextureViewDimension._3D
                    : (signature & (1ul << (DepthArrayBit + i))) != 0 ? N.TextureViewDimension._2DArray
                    : N.TextureViewDimension._2D,
                // A multisampled texture is read per sample with textureLoad, never filtered.
                Multisampled = (signature & (1ul << (MultisampledBit + i))) != 0 ? 1u : 0u
            };
            entries[2 * i + 1] = N.BindGroupLayoutEntry.Init;
            entries[2 * i + 1].Binding = (uint)(2 * i + 1);
            entries[2 * i + 1].Visibility = stage;
            entries[2 * i + 1].Sampler = new N.SamplerBindingLayout
            {
                Type = unfilterable ? N.SamplerBindingType.NonFiltering : N.SamplerBindingType.Filtering
            };
        }
        if (instances)
        {
            entries[2 * count] = N.BindGroupLayoutEntry.Init;
            entries[2 * count].Binding = (uint)(2 * count);
            entries[2 * count].Visibility = stage;
            entries[2 * count].Buffer = new N.BufferBindingLayout { Type = N.BufferBindingType.ReadOnlyStorage };
        }
        var descriptor = N.BindGroupLayoutDescriptor.Init;
        descriptor.EntryCount = (nuint)(count * 2 + (instances ? 1 : 0));
        descriptor.Entries = entries;
        layout = W.DeviceCreateBindGroupLayout(device.Handle, &descriptor);
        device.TextureLayouts[(stage, signature, count)] = layout;
        return layout;
    }

    private static N.BlendFactor Factor(GPUBlendFactor factor) => factor switch
    {
        GPUBlendFactor.Zero => N.BlendFactor.Zero,
        GPUBlendFactor.One => N.BlendFactor.One,
        GPUBlendFactor.SrcColor => N.BlendFactor.Src,
        GPUBlendFactor.OneMinusSrcColor => N.BlendFactor.OneMinusSrc,
        GPUBlendFactor.DstColor => N.BlendFactor.Dst,
        GPUBlendFactor.OneMinusDstColor => N.BlendFactor.OneMinusDst,
        GPUBlendFactor.SrcAlpha => N.BlendFactor.SrcAlpha,
        GPUBlendFactor.OneMinusSrcAlpha => N.BlendFactor.OneMinusSrcAlpha,
        GPUBlendFactor.DstAlpha => N.BlendFactor.DstAlpha,
        GPUBlendFactor.OneMinusDstAlpha => N.BlendFactor.OneMinusDstAlpha,
        GPUBlendFactor.ConstantColor => N.BlendFactor.Constant,
        GPUBlendFactor.OneMinusConstantColor => N.BlendFactor.OneMinusConstant,
        GPUBlendFactor.SrcAlphaSaturate => N.BlendFactor.SrcAlphaSaturated,
        _ => N.BlendFactor.One
    };

    private static N.BlendOperation Operation(GPUBlendOp op) => op switch
    {
        GPUBlendOp.Subtract => N.BlendOperation.Subtract,
        GPUBlendOp.ReverseSubtract => N.BlendOperation.ReverseSubtract,
        GPUBlendOp.Min => N.BlendOperation.Min,
        GPUBlendOp.Max => N.BlendOperation.Max,
        _ => N.BlendOperation.Add
    };

    private static N.CompareFunction Compare(GPUCompareOp op) => op switch
    {
        GPUCompareOp.Never => N.CompareFunction.Never,
        GPUCompareOp.Less => N.CompareFunction.Less,
        GPUCompareOp.Equal => N.CompareFunction.Equal,
        GPUCompareOp.LessOrEqual => N.CompareFunction.LessEqual,
        GPUCompareOp.Greater => N.CompareFunction.Greater,
        GPUCompareOp.NotEqual => N.CompareFunction.NotEqual,
        GPUCompareOp.GreaterOrEqual => N.CompareFunction.GreaterEqual,
        _ => N.CompareFunction.Always
    };

    private static N.VertexFormat VertexFormat(GPUVertexElementFormat format) => format switch
    {
        GPUVertexElementFormat.Float => N.VertexFormat.Float32,
        GPUVertexElementFormat.Float2 => N.VertexFormat.Float32x2,
        GPUVertexElementFormat.Float3 => N.VertexFormat.Float32x3,
        _ => N.VertexFormat.Float32x4
    };

    private static readonly byte[] Main = "main"u8.ToArray();

    // Create, or reuse, the pipeline for the bound textures' sample types.
    private static Variant? Build(Pipeline pipeline, ulong fragmentSignature, ulong vertexSignature)
    {
        if (pipeline.Variants.TryGetValue((fragmentSignature, vertexSignature), out var existing)) return existing;
        if (TakePlanned(pipeline, fragmentSignature, vertexSignature) is { } prepared) return prepared;
        var variant = Obtain(pipeline, fragmentSignature, vertexSignature);
        if (variant != null) pipeline.Variants[(fragmentSignature, vertexSignature)] = variant;
        return variant;
    }

    // The bind group layouts for these sample types and the pipeline layout over them. All are shared per device.
    private static (nint VertexTextures, nint FragmentTextures, nint Layout) Layouts(Pipeline pipeline,
        ulong fragmentSignature, ulong vertexSignature)
    {
        var device = pipeline.Device;
        vertexSignature = vertexSignature & ~(LayoutMask | InstanceMask) | (InstancesOf(vertexSignature) != GPUInstanceLayout.Full ? StorageBit : 0);
        nint vertexTextures = TextureLayout(device, N.ShaderStage.Vertex, vertexSignature, (int)pipeline.Vertex.Samplers);
        nint fragmentTextures = TextureLayout(device, N.ShaderStage.Fragment, fragmentSignature, (int)pipeline.Fragment.Samplers);
        var key = (vertexTextures, pipeline.VertexUniforms, fragmentTextures, pipeline.FragmentUniforms);
        if (!device.PipelineLayouts.TryGetValue(key, out var layout))
        {
            var groups = stackalloc nint[4] { key.Item1, key.Item2, key.Item3, key.Item4 };
            var layoutInfo = N.PipelineLayoutDescriptor.Init;
            layoutInfo.BindGroupLayoutCount = 4;
            layoutInfo.BindGroupLayouts = groups;
            layout = W.DeviceCreatePipelineLayout(device.Handle, &layoutInfo);
            device.PipelineLayouts[key] = layout;
        }
        return (vertexTextures, fragmentTextures, layout);
    }

    // Compile the render pipeline over this layout. Builder threads call this too, so it only reads the pipeline.
    private static nint Compile(Pipeline pipeline, nint layout, ulong vertexSignature, nint vertexModule, nint fragmentModule)
    {
        var (vertexLayout, instances) = (LayoutOf(vertexSignature), InstancesOf(vertexSignature));
        var device = pipeline.Device;
        var info = pipeline.Info;
        int attributeCount = pipeline.Attributes.Length, bufferCount = pipeline.Buffers.Length;
        var attributes = stackalloc N.VertexAttribute[Math.Max(attributeCount, 1)];
        var layouts = stackalloc N.VertexBufferLayout[Math.Max(bufferCount, 1)];
        int slots = 0;
        foreach (var buffer in pipeline.Buffers) slots = Math.Max(slots, (int)buffer.Slot + 1);
        // Attributes are grouped by buffer, in slot order.
        int written = 0;
        for (int slot = 0; slot < slots; slot++)
        {
            int start = written;
            var description = pipeline.Buffers.FirstOrDefault(b => b.Slot == slot);
            bool compact = vertexLayout != GPUVertexLayout.Full && HoldsVertices(description);
            bool indexed = instances != GPUInstanceLayout.Full && HoldsInstances(description);
            // Every buffer keeps an attribute, even the previous transforms that no indexed shader reads. wgpu leaves out
            // a layout without attributes and moves the later ones down, so a draw would read them from the wrong buffer.
            uint kept = indexed ? FirstLocation(pipeline.Attributes, description.Slot) : 0;
            foreach (var attribute in pipeline.Attributes)
            {
                if (attribute.BufferSlot != slot) continue;
                if (indexed)
                {
                    if (attribute.Location == kept)
                        attributes[written++] = new N.VertexAttribute
                        {
                            Format = instances == GPUInstanceLayout.Index ? N.VertexFormat.Uint32 : N.VertexFormat.Uint32x4,
                            ShaderLocation = attribute.Location
                        };
                    continue;
                }
                var (format, offset) = compact ? CompactAttribute(attribute.Offset, vertexLayout)
                    : (VertexFormat(attribute.Format), attribute.Offset);
                attributes[written++] = new N.VertexAttribute { Format = format, Offset = offset, ShaderLocation = attribute.Location };
            }
            layouts[slot] = N.VertexBufferLayout.Init;
            layouts[slot].ArrayStride = compact ? (uint)GPUVertexSize(vertexLayout)
                : indexed ? (uint)GPUInstanceSize(instances) : description.Pitch;
            layouts[slot].StepMode = description.InputRate == GPUVertexInputRate.Instance
                ? N.VertexStepMode.Instance : N.VertexStepMode.Vertex;
            layouts[slot].AttributeCount = (nuint)(written - start);
            layouts[slot].Attributes = attributes + start;
        }

        var blends = stackalloc N.BlendState[Math.Max(pipeline.Targets.Length, 1)];
        var targets = stackalloc N.ColorTargetState[Math.Max(pipeline.Targets.Length, 1)];
        for (int i = 0; i < pipeline.Targets.Length; i++)
        {
            var target = pipeline.Targets[i];
            var blend = target.BlendState;
            targets[i] = N.ColorTargetState.Init;
            targets[i].Format = ToNative(target.Format);
            if (blend.EnableColorWriteMask) targets[i].WriteMask = (N.ColorWriteMask)(ulong)blend.ColorWriteMask;
            if (blend.EnableBlend)
            {
                blends[i] = new N.BlendState
                {
                    Color = new N.BlendComponent
                    {
                        Operation = Operation(blend.ColorBlendOp),
                        SrcFactor = Factor(blend.SrcColorBlendFactor),
                        DstFactor = Factor(blend.DstColorBlendFactor)
                    },
                    Alpha = new N.BlendComponent
                    {
                        Operation = Operation(blend.AlphaBlendOp),
                        SrcFactor = Factor(blend.SrcAlphaBlendFactor),
                        DstFactor = Factor(blend.DstAlphaBlendFactor)
                    }
                };
                targets[i].Blend = blends + i;
            }
        }

        nint handle;
        fixed (byte* main = Main)
        {
            var vertexEntry = Encoding.UTF8.GetBytes(pipeline.Vertex.Entry);
            var fragmentEntry = Encoding.UTF8.GetBytes(pipeline.Fragment.Entry);
            fixed (byte* vertexName = vertexEntry)
            fixed (byte* fragmentName = fragmentEntry)
            {
                var descriptor = N.RenderPipelineDescriptor.Init;
                descriptor.Layout = layout;
                descriptor.Vertex.Module = vertexModule;
                descriptor.Vertex.EntryPoint = W.Text(vertexName, vertexEntry.Length);
                descriptor.Vertex.BufferCount = (nuint)slots;
                descriptor.Vertex.Buffers = layouts;
                descriptor.Primitive.Topology = info.PrimitiveType switch
                {
                    GPUPrimitiveType.TriangleStrip => N.PrimitiveTopology.TriangleStrip,
                    GPUPrimitiveType.LineList => N.PrimitiveTopology.LineList,
                    GPUPrimitiveType.LineStrip => N.PrimitiveTopology.LineStrip,
                    GPUPrimitiveType.PointList => N.PrimitiveTopology.PointList,
                    _ => N.PrimitiveTopology.TriangleList
                };
                descriptor.Primitive.FrontFace = info.RasterizerState.FrontFace == GPUFrontFace.Clockwise
                    ? N.FrontFace.CW : N.FrontFace.CCW;
                descriptor.Primitive.CullMode = info.RasterizerState.CullMode switch
                {
                    GPUCullMode.Front => N.CullMode.Front,
                    GPUCullMode.Back => N.CullMode.Back,
                    _ => N.CullMode.None
                };
                var depth = N.DepthStencilState.Init;
                if (info.TargetInfo.HasDepthStencilTarget)
                {
                    depth.Format = ToNative(info.TargetInfo.DepthStencilFormat);
                    depth.DepthWriteEnabled = info.DepthStencilState.EnableDepthWrite ? N.OptionalBool.True : N.OptionalBool.False;
                    depth.DepthCompare = info.DepthStencilState.EnableDepthTest
                        ? Compare(info.DepthStencilState.CompareOp) : N.CompareFunction.Always;
                    if (info.RasterizerState.EnableDepthBias)
                    {
                        depth.DepthBias = (int)info.RasterizerState.DepthBiasConstantFactor;
                        depth.DepthBiasSlopeScale = info.RasterizerState.DepthBiasSlopeFactor;
                        depth.DepthBiasClamp = info.RasterizerState.DepthBiasClamp;
                    }
                    descriptor.DepthStencil = &depth;
                }
                descriptor.Multisample.Count = Samples(info.MultisampleState.SampleCount);
                var fragment = N.FragmentState.Init;
                fragment.Module = fragmentModule;
                fragment.EntryPoint = W.Text(fragmentName, fragmentEntry.Length);
                fragment.TargetCount = (nuint)pipeline.Targets.Length;
                fragment.Targets = targets;
                descriptor.Fragment = &fragment;
                handle = PopScopes(device, PushScopes(device) ? W.DeviceCreateRenderPipeline(device.Handle, &descriptor, mayWait: true) : 0, W.RenderPipelineRelease);
            }
        }
        return handle;
    }
}
