using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Scene.Splats. The CPU chooses blocks of 256 splats. Compute passes sort their splats by distance and work out the
// ellipses, which draw back to front into a layer of their own against the depth of the world. The layer then goes over
// the world, and its depth into the world's. See docs/splats.md.
public partial class GpuHost
{
    // Match splats.comp.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct SplatFrame
    {
        public Matrix4x4 ViewProjection;
        public Vector3 Eye;
        public int Blocks;
        public Vector2 Half;
        public float Far, Steps;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SplatPlace
    {
        public Matrix4x4 Model;
        public Vector4 Tint;
        public Vector3 Eye;
        public uint Harmonics, First, Words, Encode, Pad;
    }

    // Matches splatblend.frag.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct SplatBlend
    {
        public Vector2 Depth;
        public float Exposure, Linear, Least, Closer, Pad0, Pad1;
    }

    // Matches splatmotion.frag.wgsl.
    [StructLayout(LayoutKind.Sequential)]
    private struct SplatMotion
    {
        public Matrix4x4 Current, Previous;
        public Vector2 Depth, Size;
    }

    private const int SplatVertexBytes = 40, SplatRounds = 4, SplatTile = 1024;
    // The buffers: what stays for as long as the clouds do, what the CPU writes per frame, and what the kernels write.
    private const int SplatBlockSlot = 0, SplatWordSlot = 1, SplatHarmonicSlot = 2, SplatFrameSlot = 3, SplatChosenSlot = 4, SplatRoundSlot = 5,
        SplatKeySlot = SplatRoundSlot + SplatRounds, SplatOrderSlot = SplatKeySlot + 2, SplatCountSlot = SplatOrderSlot + 2, SplatSumSlot = SplatCountSlot + 1,
        SplatVertexSlot = SplatSumSlot + 1, SplatSlots = SplatVertexSlot + 1;
    private readonly LiveBuffer[] _splatBuffers = new LiveBuffer[SplatSlots];
    private readonly nint[] _splatKernels = new nint[7];
    private readonly Dictionary<SplatCloud, (int Block, int Harmonic)> _splatClouds = new(ReferenceEqualityComparer.Instance);
    private readonly SplatSelection _splatSelection = new();
    private nint _splatColor, _splatDistance, _splatDepth;
    private (int Width, int Height, bool Deep) _splatShape;
    private nint _splatPipeline, _splatDepthPipeline, _splatBlendPipeline, _splatKeepPipeline, _splatMotionPipeline;
    private bool _splatLayer;

    /// <summary>Splats sorted and drawn in the last frame, after culling and at the level of detail that each group got.</summary>
    public int SplatsDrawn { get; private set; }
    /// <summary>Splats of all levels in graphics memory.</summary>
    public int SplatsResident { get; private set; }
    /// <summary>The error in pixels that the last frame allowed to keep to <see cref="Scene.SplatBudget"/>.</summary>
    public float SplatPixelError { get; private set; }
    /// <summary>Graphics memory of splats without render targets.</summary>
    public long SplatBytes { get; private set; }

    private long SplatTargetBytes => (_splatColor != 0 ? 12L * _splatShape.Width * _splatShape.Height : 0)
        + (_splatDepth != 0 ? 4L * _splatShape.Width * _splatShape.Height : 0);

    private void PrepareSplats(RenderPlan plan)
    {
        SplatsDrawn = 0;
        _splatLayer = false;
        if (!plan.Has(FrameStage.Splats))
        {
            if (_splatClouds.Count != 0 || _splatColor != 0) ReleaseSplats(pipelines: false);
            return;
        }
        var shape = (RenderWidth, RenderHeight, _multisampleDepth != 0);
        if (_splatColor != 0 && _splatShape != shape) ReleaseSplatTargets();
        if (_splatColor != 0) return;
        _splatShape = shape;
        _splatColor = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
        _splatDistance = Target(RenderWidth, RenderHeight, GPUTextureFormat.R16G16Float, SampledColor);
        if (shape.Item3) _splatDepth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget);
    }

    private void DrawSplats(nint commands, Scene scene, RenderPlan plan)
    {
        CreateSplatPrograms(plan);
        var eye = EyeOf(scene.ViewProjection);
        long binding = GPUStorageBinding(_device);
        int limit = (int)Math.Min(1 << 14, binding / (SplatVertexBytes * SplatCloud.BlockSize));
        if (!_preparing) _splatSelection.Update(scene, eye, RenderWidth, RenderHeight, limit);
        int blocks = _preparing ? 0 : _splatSelection.Entries.Length, splats = blocks * SplatCloud.BlockSize;
        SplatsDrawn = _preparing ? 0 : _splatSelection.Splats;
        SplatPixelError = _splatSelection.PixelError;
        UploadSplatClouds(commands, scene, binding);
        bool linear = scene.Splats.TrueForAll(static s => s.Cloud.Linear);
        if (blocks > 0)
        {
            UploadSplatFrame(commands, scene, eye, linear);
            SortSplats(commands, blocks);
        }
        if (_splatDepth != 0) FarthestDepth(commands);

        ReadOnlySpan<GPUColorTargetInfo> colors =
        [
            new() { Texture = _splatColor, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store },
            new() { Texture = _splatDistance, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store }
        ];
        var pass = Require(BeginGPURenderPass(commands, colors, 2, Existing(_splatDepth != 0 ? _splatDepth : _depth)));
        try
        {
            if (blocks > 0)
            {
                BindGPUGraphicsPipeline(pass, _splatPipeline);
                ReadOnlySpan<GPUBufferBinding> bindings = [new() { Buffer = _splatBuffers[SplatVertexSlot].Handle }];
                BindGPUVertexBuffers(pass, 0, bindings, 1);
                DrawGPUPrimitives(pass, 4, (uint)splats, 0, 0);
                DrawCalls++;
                Triangles += 2L * splats;
            }
        }
        finally { EndGPURenderPass(pass); }
        BlendSplats(commands, scene, plan, linear);
        _splatLayer = true;
        SplatBytes = 0;
        foreach (ref readonly var buffer in _splatBuffers.AsSpan()) SplatBytes += buffer.Bytes;
    }

    private static GPUDepthStencilTargetInfo Existing(nint depth) => new()
    {
        Texture = depth, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store,
        StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
    };

    // The point that every ray of the camera passes: x, y and w of clip space are zero there.
    private static Vector3 EyeOf(in Matrix4x4 v)
    {
        Vector3 x = new(v.M11, v.M21, v.M31), y = new(v.M12, v.M22, v.M32), w = new(v.M14, v.M24, v.M34);
        Vector3 yw = Vector3.Cross(y, w), wx = Vector3.Cross(w, x), xy = Vector3.Cross(x, y);
        return -(v.M41 * yw + v.M42 * wx + v.M44 * xy) / Vector3.Dot(x, yw);
    }

    // The camera's depth, reversed as everywhere, is X + Y / w for every point in front of a perspective camera.
    private static Vector2 DepthOf(in Matrix4x4 camera)
    {
        var v = ReversedDepth.Of(camera);
        Vector3 z = new(v.M13, v.M23, v.M33), w = new(v.M14, v.M24, v.M34);
        float a = Vector3.Dot(z, w) / w.LengthSquared();
        return new(a, v.M43 - a * v.M44);
    }

    private void FitSplats(int slot, long bytes, bool vertex = false)
    {
        ref var buffer = ref _splatBuffers[slot];
        if (buffer.Bytes >= bytes) return;
        bytes = (bytes + 15) & ~15L;
        // A camera that turns to more splats asks for a little more in every frame.
        if (buffer.Handle != 0)
        {
            bytes = Math.Max(bytes, Math.Min(buffer.Bytes * 3L / 2, GPUStorageBinding(_device)) & ~15L);
            ReleaseGPUBuffer(_device, buffer.Handle);
        }
        buffer = default;
        buffer.Handle = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
        {
            Size = checked((uint)bytes), Usage = vertex ? GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Vertex : GPUBufferUsageFlags.Storage
        }));
        buffer.Bytes = checked((int)bytes);
    }

    private void StageSplats(nint copy, int slot, long offset, ReadOnlySpan<byte> data)
    {
        // A captured scene can hold hundreds of megabytes. Smaller copies need no single upload buffer of that size.
        const int most = 16 << 20;
        UploadedBytes += data.Length;
        for (; data.Length > 0; data = data[Math.Min(most, data.Length)..], offset += most)
        {
            var part = data[..Math.Min(most, data.Length)];
            part.CopyTo(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _splatBuffers[slot].Handle, Offset = (uint)offset, Size = (uint)part.Length }));
        }
    }

    // All clouds share three buffers. A new cloud lays them out again. Clouds that left the scene stay until then.
    private void UploadSplatClouds(nint commands, Scene scene, long binding)
    {
        bool complete = true;
        foreach (var instance in scene.Splats) complete &= _splatClouds.ContainsKey(instance.Cloud);
        if (complete) return;
        _splatClouds.Clear();
        long blocks = 0, harmonics = 0;
        foreach (var instance in scene.Splats)
            if (_splatClouds.TryAdd(instance.Cloud, ((int)blocks, (int)harmonics)))
            {
                blocks += instance.Cloud.Blocks.Length / SplatCloud.BlockWords;
                harmonics += instance.Cloud.Harmonics.Length;
            }
        long words = blocks * SplatCloud.BlockSize * SplatCloud.SplatWords;
        if (Math.Max(words, harmonics) * 4 > binding)
        {
            _splatClouds.Clear();
            throw new InvalidOperationException($"The splats of this scene need a buffer of {Math.Max(words, harmonics) * 4 >> 20} MiB, but this device " +
                $"allows {binding >> 20} MiB. Prepare them with less view-dependent color or crop them.");
        }
        FitSplats(SplatBlockSlot, blocks * SplatCloud.BlockWords * 4);
        FitSplats(SplatWordSlot, words * 4);
        FitSplats(SplatHarmonicSlot, Math.Max(16, harmonics * 4));
        var copy = Require(BeginGPUCopyPass(commands));
        try
        {
            foreach (var (cloud, (block, harmonic)) in _splatClouds)
            {
                StageSplats(copy, SplatBlockSlot, 4L * block * SplatCloud.BlockWords, MemoryMarshal.AsBytes(cloud.Blocks.AsSpan()));
                StageSplats(copy, SplatWordSlot, 4L * block * SplatCloud.BlockSize * SplatCloud.SplatWords, MemoryMarshal.AsBytes(cloud.Splats.AsSpan()));
                StageSplats(copy, SplatHarmonicSlot, 4L * harmonic, MemoryMarshal.AsBytes(cloud.Harmonics.AsSpan()));
            }
        }
        finally { EndGPUCopyPass(copy); }
        SplatsResident = (int)blocks * SplatCloud.BlockSize;
    }

    private void UploadSplatFrame(nint commands, Scene scene, Vector3 eye, bool linear)
    {
        var entries = _splatSelection.Entries;
        int blocks = entries.Length, splats = blocks * SplatCloud.BlockSize, tiles = (splats + SplatTile - 1) / SplatTile;
        FitSplats(SplatFrameSlot, Unsafe.SizeOf<SplatFrame>() + SplatInstance.Limit * Unsafe.SizeOf<SplatPlace>());
        FitSplats(SplatChosenSlot, blocks * 8);
        for (int i = 0; i < 2; i++)
        {
            FitSplats(SplatKeySlot + i, splats * 4L);
            FitSplats(SplatOrderSlot + i, splats * 4L);
        }
        FitSplats(SplatCountSlot, tiles * 64);
        FitSplats(SplatSumSlot, 1024);
        FitSplats(SplatVertexSlot, (long)splats * SplatVertexBytes, vertex: true);
        for (int i = 0; i < SplatRounds; i++) FitSplats(SplatRoundSlot + i, 16);

        var (near, far) = _splatSelection.Range;
        var frame = new SplatFrame
        {
            ViewProjection = ReversedDepth.Of(scene.ViewProjection), Eye = eye, Blocks = blocks, Half = new(RenderWidth * .5f, RenderHeight * .5f),
            Far = MathF.Log2(far), Steps = 65534 / MathF.Max(MathF.Log2(far / near), 1e-3f)
        };
        Span<SplatPlace> places = stackalloc SplatPlace[scene.Splats.Count];
        for (int i = 0; i < places.Length; i++)
        {
            var (instance, cloud) = (scene.Splats[i], scene.Splats[i].Cloud);
            var (block, harmonic) = _splatClouds[cloud];
            Matrix4x4.Invert(instance.Model, out var inverse);
            places[i] = new()
            {
                Model = instance.Model, Tint = new(instance.Tint, instance.Opacity), Eye = Vector3.Transform(eye, inverse),
                Harmonics = (uint)harmonic, First = (uint)(block * SplatCloud.BlockSize), Words = (uint)SplatCloud.HarmonicWords(cloud.Degree),
                Encode = cloud.Linear && !linear ? 1u : 0
            };
        }
        var copy = Require(BeginGPUCopyPass(commands));
        try
        {
            StageSplats(copy, SplatFrameSlot, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<SplatFrame>(in frame)));
            StageSplats(copy, SplatFrameSlot, Unsafe.SizeOf<SplatFrame>(), MemoryMarshal.AsBytes(places));
            var chosen = MemoryMarshal.Cast<byte, uint>(StageGPUBuffer(copy, new GPUBufferRegion { Buffer = _splatBuffers[SplatChosenSlot].Handle, Size = (uint)blocks * 8 }));
            for (int i = 0; i < blocks; i++)
            {
                var (block, instance) = entries[i];
                chosen[2 * i] = (uint)block + places[instance].First / SplatCloud.BlockSize;
                chosen[2 * i + 1] = (uint)instance;
            }
            for (int i = 0; i < SplatRounds; i++)
            {
                ReadOnlySpan<int> round = [splats, tiles, 4 * i, 0];
                StageSplats(copy, SplatRoundSlot + i, 0, MemoryMarshal.AsBytes(round));
            }
        }
        finally { EndGPUCopyPass(copy); }
    }

    private void SortSplats(nint commands, int blocks)
    {
        uint tiles = (uint)(blocks * SplatCloud.BlockSize + SplatTile - 1) / SplatTile, sums = (16 * tiles + 255) / 256;
        var pass = Require(BeginGPUComputePass(commands, _gpuTiming ? (int)FrameStage.Splats : -1));
        try
        {
            Run(0, (uint)blocks, [SplatFrameSlot, SplatChosenSlot, SplatBlockSlot, SplatWordSlot, SplatKeySlot, SplatOrderSlot]);
            for (int i = 0; i < SplatRounds; i++)
            {
                int round = SplatRoundSlot + i, from = i & 1, to = from ^ 1;
                Run(1, tiles, [round, SplatKeySlot + from, SplatCountSlot]);
                // A single spread group scans every digit itself. It has no preceding groups to sum.
                if (sums > 1)
                {
                    Run(2, sums, [round, SplatCountSlot, SplatSumSlot]);
                    Run(3, 1, [round, SplatCountSlot, SplatSumSlot]);
                }
                Run(4, sums, [round, SplatCountSlot, SplatSumSlot]);
                Run(5, tiles, [round, SplatKeySlot + from, SplatOrderSlot + from, SplatCountSlot, SplatKeySlot + to, SplatOrderSlot + to]);
            }
            // An even number of rounds ends where it began.
            Run(6, (uint)blocks, [SplatFrameSlot, SplatChosenSlot, SplatBlockSlot, SplatWordSlot, SplatHarmonicSlot, SplatOrderSlot, SplatVertexSlot]);
        }
        finally { EndGPUComputePass(pass); }

        void Run(int kernel, uint groups, ReadOnlySpan<int> slots)
        {
            Span<nint> buffers = stackalloc nint[slots.Length];
            for (int i = 0; i < slots.Length; i++) buffers[i] = _splatBuffers[slots[i]].Handle;
            BindGPUComputePipeline(pass, _splatKernels[kernel]);
            BindGPUComputeStorageBuffers(pass, buffers);
            DispatchGPUCompute(pass, groups, 1, 1);
        }
    }

    private void FarthestDepth(nint commands)
    {
        var target = new GPUDepthStencilTargetInfo
        {
            Texture = _splatDepth, ClearDepth = 0, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
        try
        {
            BindGPUGraphicsPipeline(pass, _splatDepthPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [new() { Texture = _multisampleDepth, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 1);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    // Color first. Then depth alone, where the layer hides most of what is behind it.
    private void BlendSplats(nint commands, Scene scene, RenderPlan plan, bool linear)
    {
        bool multisample = _multisampleColor != 0, more = plan.Has(FrameStage.Transparent), copy = _refractionColor != 0;
        var world = _postColor != 0 ? _postColor : _color;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = multisample ? _multisampleColor : world, LoadOp = GPULoadOp.Load,
            ResolveTexture = !multisample ? 0 : !more ? world : copy ? _refractionColor : 0,
            StoreOp = !multisample || more && !copy ? GPUStoreOp.Store : more ? GPUStoreOp.ResolveAndStore : GPUStoreOp.Resolve
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, Existing(WorldDepth)));
        try
        {
            var blend = new SplatBlend
            {
                Depth = DepthOf(scene.ViewProjection), Exposure = Exposure(scene), Linear = linear ? 1 : 0, Closer = multisample ? .002f : 0
            };
            foreach (bool keep in (ReadOnlySpan<bool>)[false, true])
            {
                BindGPUGraphicsPipeline(pass, keep ? _splatKeepPipeline : _splatBlendPipeline);
                BindSplatLayer(pass);
                blend.Least = keep ? .5f : 0;
                PushGPUFragmentUniformData(commands, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<SplatBlend>(in blend)), (uint)Unsafe.SizeOf<SplatBlend>());
                DrawGPUPrimitives(pass, 3, 1, 0, 0);
                DrawCalls++;
                Triangles++;
            }
        }
        finally { EndGPURenderPass(pass); }
        if (!copy || multisample) return;
        var copier = Require(BeginGPUCopyPass(commands));
        CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = world }, new GPUTextureLocation { Texture = _refractionColor },
            (uint)RenderWidth, (uint)RenderHeight, 1, false);
        EndGPUCopyPass(copier);
    }

    private void BindSplatLayer(nint pass)
    {
        ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [new() { Texture = _splatColor, Sampler = _sampler }, new() { Texture = _splatDistance, Sampler = _sampler }];
        BindGPUFragmentSamplers(pass, 0, textures, 2);
    }

    private void DrawSplatMotion(nint commands, Scene scene)
    {
        if (_motion == 0 || !_splatLayer || !ReversedDepth.Inverse(scene.ViewProjection, out var inverse)) return;
        if (_splatMotionPipeline == 0) _splatMotionPipeline = SplatScreenPipeline("splatmotion", FloatColor, GPUSampleCount.SampleCount1);
        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = _motion, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _splatMotionPipeline);
            BindSplatLayer(pass);
            var motion = new SplatMotion
            {
                Current = inverse * _temporal.Current, Previous = inverse * _temporal.Previous,
                Depth = DepthOf(scene.ViewProjection), Size = new(RenderWidth, RenderHeight)
            };
            PushGPUFragmentUniformData(commands, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<SplatMotion>(in motion)), (uint)Unsafe.SizeOf<SplatMotion>());
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private void CreateSplatPrograms(RenderPlan plan)
    {
        ReadOnlySpan<(string File, string Name, uint Reads, uint Writes)> kernels =
        [
            ("splats.comp", "keysOf", 4, 2), ("splatsort.comp", "count", 2, 1), ("splatsort.comp", "reduce", 1, 2), ("splatsort.comp", "top", 1, 2),
            ("splatsort.comp", "spread", 1, 2), ("splatsort.comp", "scatter", 4, 2), ("splats.comp", "project", 6, 1)
        ];
        for (int i = 0; i < kernels.Length; i++)
            if (_splatKernels[i] == 0)
                _splatKernels[i] = Require(CreateGPUComputePipeline(_device, ShaderText(kernels[i].File), kernels[i].Name, kernels[i].Reads, kernels[i].Writes));
        if (_splatPipeline == 0) _splatPipeline = Pooled(new("splat"), BuildSplatPipeline);
        if (_splatDepth != 0 && _splatDepthPipeline == 0) _splatDepthPipeline = SplatScreenPipeline("splatdepth", default, GPUSampleCount.SampleCount1);
        var samples = _multisampleColor != 0 ? LitSampleCount : GPUSampleCount.SampleCount1;
        if (_splatBlendPipeline == 0) _splatBlendPipeline = SplatScreenPipeline("splatblend", _worldFormat, samples);
        if (_splatKeepPipeline == 0) _splatKeepPipeline = SplatScreenPipeline("splatblend", _worldFormat, samples, keepDepth: true);
        if (_preparing && plan.Has(FrameStage.Motion) && _splatMotionPipeline == 0)
            _splatMotionPipeline = SplatScreenPipeline("splatmotion", FloatColor, GPUSampleCount.SampleCount1);
    }

    private static readonly GPUColorTargetBlendState Premultiplied = new()
    {
        EnableBlend = true, ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add,
        SrcColorBlendFactor = GPUBlendFactor.One, DstColorBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
        SrcAlphaBlendFactor = GPUBlendFactor.One, DstAlphaBlendFactor = GPUBlendFactor.OneMinusSrcAlpha
    };

    private nint BuildSplatPipeline()
    {
        nint vertex = EngineShader("splat.vert", GPUShaderStage.Vertex, 0, 0), fragment = 0;
        try
        {
            fragment = EngineShader("splat.frag", GPUShaderStage.Fragment, 0, 0);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = "splat",
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleStrip,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = true, CompareOp = GPUCompareOp.GreaterOrEqual },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth }
            };
            GPUVertexBufferDescription[] buffers = [new() { Slot = 0, Pitch = SplatVertexBytes, InputRate = GPUVertexInputRate.Instance }];
            GPUVertexAttribute[] attributes =
                [Attribute(0, 0, 0, GPUVertexElementFormat.Float3), Attribute(1, 0, 12), Attribute(2, 0, 28, GPUVertexElementFormat.Float3)];
            ReadOnlySpan<GPUColorTargetDescription> targets =
                [new() { Format = FloatColor, BlendState = Premultiplied }, new() { Format = GPUTextureFormat.R16G16Float, BlendState = Premultiplied }];
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // A full-screen triangle: the farthest depth, the layer over the world, its depth into the world's, or its motion.
    private nint SplatScreenPipeline(string program, GPUTextureFormat format, GPUSampleCount samples, bool keepDepth = false) =>
        Pooled(new(program, samples, format, DepthOnly: keepDepth), () =>
        {
            bool farthest = program == "splatdepth", blend = program == "splatblend";
            nint vertex = EngineShader("depth.vert", GPUShaderStage.Vertex, 0, 0), fragment = 0;
            try
            {
                fragment = farthest ? Shader(System.Text.Encoding.UTF8.GetBytes(ShaderText("splatdepth.frag")), GPUShaderStage.Fragment, 1, 0, multisampled: 1)
                    : EngineShader($"{program}.frag", GPUShaderStage.Fragment, 2, 1);
                bool several = samples != GPUSampleCount.SampleCount1;
                var info = new GPUGraphicsPipelineCreateInfo
                {
                    Name = keepDepth ? "splat depth" : program,
                    VertexShader = vertex,
                    FragmentShader = fragment,
                    PrimitiveType = GPUPrimitiveType.TriangleList,
                    RasterizerState = new() { CullMode = GPUCullMode.None },
                    MultisampleState = new() { SampleCount = samples },
                    // Each sample tests on its own, so the open samples at the edge of a mesh show the splats behind it.
                    DepthStencilState = new()
                    {
                        EnableDepthTest = farthest || blend && (several || keepDepth), EnableDepthWrite = farthest || keepDepth,
                        CompareOp = several ? GPUCompareOp.GreaterOrEqual : GPUCompareOp.Always
                    },
                    TargetInfo = new() { HasDepthStencilTarget = farthest || blend, DepthStencilFormat = Depth }
                };
                var over = Premultiplied;
                (over.SrcAlphaBlendFactor, over.DstAlphaBlendFactor) = (GPUBlendFactor.Zero, GPUBlendFactor.One);
                if (keepDepth) over = new() { EnableColorWriteMask = true };
                ReadOnlySpan<GPUColorTargetDescription> targets = farthest ? [] : [new() { Format = format, BlendState = blend ? over : default }];
                return Require(CreateGPUGraphicsPipeline(_device, info, [], [], targets));
            }
            finally
            {
                ReleaseGPUShader(_device, vertex);
                if (fragment != 0) ReleaseGPUShader(_device, fragment);
            }
        });

    // These follow the sample count and the format of the world.
    private void ReleaseSplatBlend()
    {
        if (_splatBlendPipeline != 0) ReleasePipeline(_splatBlendPipeline);
        if (_splatKeepPipeline != 0) ReleasePipeline(_splatKeepPipeline);
        _splatBlendPipeline = _splatKeepPipeline = 0;
    }

    private void ReleaseSplatTargets()
    {
        ReleaseTarget(_splatColor);
        ReleaseTarget(_splatDistance);
        ReleaseTarget(_splatDepth);
        _splatColor = _splatDistance = _splatDepth = 0;
    }

    // Also after a failed frame, whose uploads never ran.
    private void ReleaseSplats(bool pipelines)
    {
        foreach (ref var buffer in _splatBuffers.AsSpan())
        {
            if (buffer.Handle != 0) ReleaseGPUBuffer(_device, buffer.Handle);
            buffer = default;
        }
        _splatClouds.Clear();
        SplatsResident = 0;
        SplatBytes = 0;
        ReleaseSplatTargets();
        if (!pipelines) return;
        ReleaseSplatBlend();
        if (_splatPipeline != 0) ReleasePipeline(_splatPipeline);
        if (_splatDepthPipeline != 0) ReleasePipeline(_splatDepthPipeline);
        if (_splatMotionPipeline != 0) ReleasePipeline(_splatMotionPipeline);
        _splatPipeline = _splatDepthPipeline = _splatMotionPipeline = 0;
        foreach (ref nint kernel in _splatKernels.AsSpan())
        {
            ReleaseGPUComputePipeline(_device, kernel);
            kernel = 0;
        }
    }
}
