using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Occlusion culling of the main camera's opaque pass. After the depth prepass, a compute pass keeps the
// deepest camera depth over ever larger squares of the screen (the pyramid), then tests every instance of
// each eligible batch against it and copies the ones that may show into a visible buffer, counting them
// into an indirect draw. The opaque pass draws those. A hidden instance would only have failed the depth
// test, so the image does not change. See docs/occlusion-culling.md.
public partial class GpuHost
{
    /// <summary>
    /// Leave instances hidden behind the depth prepass out of the main camera's opaque pass. On by default.
    /// MANTIS_OCCLUSION_CULLING=0 turns it off for comparisons.
    /// </summary>
    public bool OcclusionCulling { get; set; } = Environment.GetEnvironmentVariable("MANTIS_OCCLUSION_CULLING") != "0";
    /// <summary>Batches and instances the last frame tested on the GPU. Their opaque draws are indirect.</summary>
    public int OcclusionBatches { get; private set; }
    public long OcclusionInstances { get; private set; }
    /// <summary>
    /// Instances the cull kept in the last frame. The desktop host reads the count back when the frame saves an
    /// image. -1 when it was not read.
    /// </summary>
    public long OcclusionKept { get; private set; } = -1;

    private const int PyramidLevels = 16;
    // Measurement knobs, temporary.
    private static readonly int MinimumInstances = int.TryParse(Environment.GetEnvironmentVariable("MANTIS_OCCLUSION_MIN"), out var m) ? m : 1;
    private static readonly bool KeepAll = Environment.GetEnvironmentVariable("MANTIS_OCCLUSION_KEEPALL") == "1";
    private static readonly bool OwnSlot = Environment.GetEnvironmentVariable("MANTIS_OCCLUSION_SLOT") == "1";
    // Bytes of Instance: a 4x4 matrix and a color.
    private const int InstanceBytes = 80;
    // Built-in foliage sways in the vertex program by at most |(.085, .046)| world units.
    private const float FoliageReach = .1f;

    private nint _seedPipeline, _seedMultisamplePipeline, _reducePipeline, _cullPipeline;
    private nint _pyramid, _visibleInstances, _drawArguments, _argumentUpload, _argumentDownload;
    private int _pyramidFloats, _visibleCapacity, _argumentCapacity;
    // Scene batch index to the batch's indirect draw and first visible slot, for this frame's opaque pass.
    private (int Draw, int First)[] _occluded = [];
    private bool _occlusionReady;
    private readonly ConditionalWeakTable<Vertex[], MeshBox> _meshBoxes = new();

    private sealed class MeshBox
    {
        public ulong Revision = ulong.MaxValue;
        public Vector3 Min, Max;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PyramidLevel
    {
        public uint Width, Height, SourceWidth, SourceHeight, Offset, SourceOffset, Samples, Pad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct CullUniforms
    {
        public Matrix4x4 ViewProjection;
        public Vector4 Min, Max, Screen;
        public uint Count, First, Draw, Levels;
        public fixed uint Pyramid[PyramidLevels * 4];
    }

    // Whether the opaque draw of this batch can come from the cull: a lit, opaque mesh whose vertices stay
    // within a known distance of its instance transforms.
    private static bool Occludable(in Batch batch, out float reach)
    {
        reach = 0;
        var mesh = batch.Mesh;
        if ((batch.Passes & RenderPass.Color) == 0 || batch.Instances.Length == 0 || mesh.Indices.Length == 0) return false;
        if (mesh.Surface is Surface.Sky or Surface.Water or Surface.Smoke || mesh.Skin != null || batch.Bounds != null) return false;
        if (mesh.Shading?.Shader.Vertex != null)
        {
            if (batch.VertexReach is not { } declared || !float.IsFinite(declared) || declared < 0) return false;
            reach = declared;
        }
        else if (mesh.Surface == Surface.Foliage && mesh.Maps == null && mesh.Shading == null && mesh.Material == null)
            reach = FoliageReach;
        return true;
    }

    private MeshBox BoxOf(Mesh mesh)
    {
        var box = _meshBoxes.GetOrCreateValue(mesh.Vertices);
        if (box.Revision == mesh.VertexRevision) return box;
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var vertex in mesh.Vertices)
        {
            min = Vector3.Min(min, vertex.Position);
            max = Vector3.Max(max, vertex.Position);
        }
        (box.Min, box.Max, box.Revision) = (min, max, mesh.VertexRevision);
        return box;
    }

    // Build the pyramid from the prepass depth and cull the opaque batches. Runs after the depth prepass.
    private unsafe void CullOcclusion(nint commands, Scene scene)
    {
        _occlusionReady = false;
        OcclusionKept = -1;
        OcclusionBatches = 0;
        OcclusionInstances = 0;
        if (!OcclusionCulling || !_worldDepthReady || _debug != DebugView.None || !scene.Lighting.HasValue) return;
        var batches = scene.Batches;
        if (_occluded.Length < batches.Count) _occluded = new (int, int)[batches.Count];
        int draws = 0, instances = 0;
        for (int i = 0; i < batches.Count; i++)
        {
            _occluded[i] = (-1, 0);
            if (!Occludable(batches[i], out _) || !_buffers.ContainsKey(batches[i].Instances)) continue;
            if (batches[i].Instances.Length < MinimumInstances) continue;
            _occluded[i] = (draws++, instances);
            instances += batches[i].Instances.Length;
        }
        if (draws == 0) return;
        if (Environment.GetEnvironmentVariable("MANTIS_OCCLUSION_DEBUG") == "1")
        {
            var sizes = new List<int>();
            for (int i = 0; i < batches.Count; i++) if (_occluded[i].Draw >= 0) sizes.Add(batches[i].Instances.Length);
            sizes.Sort();
            Console.Error.WriteLine($"OCCDEBUG batches {draws} instances {instances} sizes<=1 {sizes.Count(x => x <= 1)} <=8 {sizes.Count(x => x <= 8)} <=64 {sizes.Count(x => x <= 64)} max {sizes[^1]} trisInSmall {Enumerable.Range(0, batches.Count).Where(i => _occluded[i].Draw >= 0 && batches[i].Instances.Length <= 8).Sum(i => (long)batches[i].Mesh.Indices.Length / 3 * batches[i].Instances.Length)} trisAll {Enumerable.Range(0, batches.Count).Where(i => _occluded[i].Draw >= 0).Sum(i => (long)batches[i].Mesh.Indices.Length / 3 * batches[i].Instances.Length)}");
        }

        // Pyramid levels, from half the camera depth down to one texel.
        Span<PyramidLevel> levels = stackalloc PyramidLevel[PyramidLevels];
        int levelCount = 0, floats = 0;
        uint width = (uint)Width, height = (uint)Height;
        do
        {
            uint w = (width + 1) / 2, h = (height + 1) / 2;
            levels[levelCount] = new PyramidLevel
            {
                Width = w, Height = h, SourceWidth = width, SourceHeight = height, Offset = (uint)floats,
                SourceOffset = levelCount == 0 ? 0 : levels[levelCount - 1].Offset, Samples = (uint)Math.Max(LitSamples, 1)
            };
            floats += (int)(w * h);
            (width, height) = (w, h);
            levelCount++;
        } while ((width > 1 || height > 1) && levelCount < PyramidLevels);

        EnsureOcclusionResources(floats, instances, draws);
        // Each indirect draw starts with no instances.
        var arguments = (uint*)MapGPUTransferBuffer(_device, _argumentUpload, true);
        for (int i = 0; i < batches.Count; i++)
        {
            if (_occluded[i].Draw < 0) continue;
            var target = arguments + 5 * _occluded[i].Draw;
            target[0] = (uint)batches[i].Mesh.Indices.Length;
            target[1] = target[2] = target[3] = target[4] = 0;
        }
        UnmapGPUTransferBuffer(_device, _argumentUpload);
        var copy = Require(BeginGPUCopyPass(commands));
        UploadToGPUBuffer(copy, new GPUTransferBufferLocation { TransferBuffer = _argumentUpload },
            new GPUBufferRegion { Buffer = _drawArguments, Size = (uint)(20 * draws) }, false);
        EndGPUCopyPass(copy);

        bool multisample = _multisampleDepth != 0;
        if (multisample && _seedMultisamplePipeline == 0)
            _seedMultisamplePipeline = ComputeProgram("hiz-seed.comp", "texture_depth_multisampled_2d", 0, 1, 1, 1);
        if (!multisample && _seedPipeline == 0)
            _seedPipeline = ComputeProgram("hiz-seed.comp", "texture_depth_2d", 0, 1, 1, 1);
        if (_reducePipeline == 0) _reducePipeline = ComputeProgram("hiz-reduce.comp", null, 0, 1, 0, 1);
        if (_cullPipeline == 0) _cullPipeline = ComputeProgram("occlusion-cull.comp", null, 2, 2, 0, 1);

        if (OwnSlot && _gpuTiming) SetGPUTimingSlot(commands, (int)FrameStage.Occlusion);
        var pass = Require(BeginGPUComputePass(commands));
        if (OwnSlot && _gpuTiming) SetGPUTimingSlot(commands, (int)FrameStage.Opaque);
        try
        {
            ReadOnlySpan<nint> pyramid = [_pyramid];
            for (int i = 0; i < levelCount; i++)
            {
                BindGPUComputePipeline(pass, i == 0 ? multisample ? _seedMultisamplePipeline : _seedPipeline : _reducePipeline);
                BindGPUComputeStorageBuffers(pass, pyramid);
                if (i == 0) BindGPUComputeTextures(pass, [WorldDepth]);
                var level = levels[i];
                if (i == 0 && !multisample) level.Samples = 1;
                PushGPUComputeUniformData(commands, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<PyramidLevel>(in level)),
                    (uint)sizeof(PyramidLevel));
                DispatchGPUCompute(pass, (level.Width + 7) / 8, (level.Height + 7) / 8, 1);
            }

            BindGPUComputePipeline(pass, _cullPipeline);
            var uniforms = new CullUniforms
            {
                ViewProjection = scene.ViewProjection,
                Screen = new Vector4(Width, Height, levelCount, KeepAll ? 1 : 0),
                Levels = (uint)levelCount
            };
            for (int i = 0; i < levelCount; i++)
            {
                uniforms.Pyramid[4 * i] = levels[i].Width;
                uniforms.Pyramid[4 * i + 1] = levels[i].Height;
                uniforms.Pyramid[4 * i + 2] = levels[i].Offset;
            }
            Span<nint> buffers = stackalloc nint[4];
            buffers[1] = _pyramid;
            buffers[2] = _visibleInstances;
            buffers[3] = _drawArguments;
            for (int i = 0; i < batches.Count; i++)
            {
                if (_occluded[i].Draw < 0) continue;
                var batch = batches[i];
                Occludable(batch, out float reach);
                var box = BoxOf(batch.Mesh);
                uniforms.Min = new Vector4(box.Min, reach);
                uniforms.Max = new Vector4(box.Max, 0);
                uniforms.Count = (uint)batch.Instances.Length;
                uniforms.First = (uint)_occluded[i].First;
                uniforms.Draw = (uint)_occluded[i].Draw;
                buffers[0] = _buffers[batch.Instances].Handle;
                BindGPUComputeStorageBuffers(pass, buffers);
                PushGPUComputeUniformData(commands, 0, MemoryMarshal.AsBytes(new ReadOnlySpan<CullUniforms>(in uniforms)),
                    (uint)sizeof(CullUniforms));
                uint groups = (uint)(batch.Instances.Length + 63) / 64;
                DispatchGPUCompute(pass, Math.Min(groups, 65535u), (groups + 65534) / 65535, 1);
                OcclusionInstances += batch.Instances.Length;
            }
        }
        finally { EndGPUComputePass(pass); }
        OcclusionBatches = draws;
        _occlusionReady = true;
    }

    private nint ComputeProgram(string name, string? depth, uint readOnly, uint readWrite, uint textures, uint uniforms)
    {
        string code = ShaderText(name);
        if (depth != null) code = code.Replace("DEPTH_TEXTURE", depth);
        return Require(CreateGPUComputePipeline(_device, code, "main", readOnly, readWrite, textures, uniforms));
    }

    private void EnsureOcclusionResources(int floats, int instances, int draws)
    {
        if (floats > _pyramidFloats)
        {
            if (_pyramid != 0) ReleaseGPUBuffer(_device, _pyramid);
            _pyramid = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
            {
                Size = (uint)(4 * floats), Usage = GPUBufferUsageFlags.Storage
            }));
            _pyramidFloats = floats;
        }
        if (instances > _visibleCapacity)
        {
            if (_visibleInstances != 0) ReleaseGPUBuffer(_device, _visibleInstances);
            int capacity = Math.Max(instances, _visibleCapacity * 3 / 2);
            _visibleInstances = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
            {
                Size = checked((uint)(InstanceBytes * capacity)), Usage = GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Storage
            }));
            _visibleCapacity = capacity;
        }
        if (draws > _argumentCapacity)
        {
            if (_drawArguments != 0) ReleaseGPUBuffer(_device, _drawArguments);
            if (_argumentUpload != 0) ReleaseGPUTransferBuffer(_device, _argumentUpload);
            if (_argumentDownload != 0) ReleaseGPUTransferBuffer(_device, _argumentDownload);
            _argumentDownload = 0;
            int capacity = Math.Max(draws, _argumentCapacity * 3 / 2);
            _drawArguments = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
            {
                Size = (uint)(20 * capacity), Usage = GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Indirect
            }));
            _argumentUpload = Transfer(20 * capacity, GPUTransferBufferUsage.Upload);
            _argumentCapacity = capacity;
        }
    }

    // The visible instances and indirect draw for this batch of the main opaque pass, when the cull ran.
    private bool OccludedDraw(int index, out uint firstByte, out uint argumentByte)
    {
        firstByte = argumentByte = 0;
        if (!_occlusionReady || index >= _occluded.Length || _occluded[index].Draw < 0) return false;
        firstByte = (uint)(InstanceBytes * _occluded[index].First);
        argumentByte = (uint)(20 * _occluded[index].Draw);
        return true;
    }

    // Queue a copy of this frame's indirect draws, to count the kept instances after the frame finishes.
    private bool DownloadOcclusion(nint commands)
    {
        if (OcclusionBatches == 0 || OperatingSystem.IsBrowser()) return false;
        if (_argumentDownload == 0) _argumentDownload = Transfer(20 * _argumentCapacity, GPUTransferBufferUsage.Download);
        var pass = Require(BeginGPUCopyPass(commands));
        DownloadFromGPUBuffer(pass, new GPUBufferRegion { Buffer = _drawArguments, Size = (uint)(20 * OcclusionBatches) },
            new GPUTransferBufferLocation { TransferBuffer = _argumentDownload });
        EndGPUCopyPass(pass);
        return true;
    }

    private unsafe void ReadOcclusion()
    {
        var arguments = (uint*)Require(MapGPUTransferBuffer(_device, _argumentDownload, false));
        long kept = 0;
        for (int i = 0; i < OcclusionBatches; i++) kept += arguments[5 * i + 1];
        UnmapGPUTransferBuffer(_device, _argumentDownload);
        OcclusionKept = kept;
    }

    private void ReleaseOcclusion()
    {
        foreach (var pipeline in new[] { _seedPipeline, _seedMultisamplePipeline, _reducePipeline, _cullPipeline })
            if (pipeline != 0) ReleaseGPUComputePipeline(_device, pipeline);
        _seedPipeline = _seedMultisamplePipeline = _reducePipeline = _cullPipeline = 0;
        if (_pyramid != 0) ReleaseGPUBuffer(_device, _pyramid);
        if (_visibleInstances != 0) ReleaseGPUBuffer(_device, _visibleInstances);
        if (_drawArguments != 0) ReleaseGPUBuffer(_device, _drawArguments);
        if (_argumentUpload != 0) ReleaseGPUTransferBuffer(_device, _argumentUpload);
        if (_argumentDownload != 0) ReleaseGPUTransferBuffer(_device, _argumentDownload);
        _pyramid = _visibleInstances = _drawArguments = _argumentUpload = _argumentDownload = 0;
        _pyramidFloats = _visibleCapacity = _argumentCapacity = 0;
        _occlusionReady = false;
    }
}
