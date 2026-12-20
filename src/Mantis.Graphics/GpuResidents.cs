using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>Compact resident pages on the GPU for the main camera. False selects direct block draws.</summary>
    public bool GpuDriven { get; set; } = true;
    /// <summary>Native diagnostics only. Wait for the indirect counts to include them in triangle and culling totals.</summary>
    public bool CaptureResidentCounts { get; set; }
    /// <summary>Draws submitted through indexed indirect commands, including commands with no survivors.</summary>
    public int IndirectDrawCalls { get; private set; }
    /// <summary>Camera instance candidates, counted once per resident page.</summary>
    public long ResidentCandidates { get; private set; }
    /// <summary>Surviving camera instances, or null if counts were not read back.</summary>
    public long? ResidentVisible { get; private set; }
    /// <summary>Extra bytes for compact lists, temporary masks, indirect arguments and hierarchical depth.</summary>
    public long ResidentScratchBytes { get; private set; }

    private sealed class ResidentTarget(Batch batch)
    {
        public readonly Batch Batch = batch;
        public readonly Vector4[] Camera = new Vector4[10];
        public Matrix4x4 Projection;
        public Vector3 Eye;
        public ulong Revision;
        public nint Arguments, Instances, Attributes, Bindings;
        public ulong Compacted;
        public long Bytes;
        public int Stages;
        public bool Active, Late;
    }

    private readonly Dictionary<ResidentPage, ResidentTarget> _residentTargets = [];
    private readonly List<ResidentTarget> _residentFrame = [];
    private readonly nint[] _residentKernels = new nint[3];
    private nint _residentDownload;

    private void BeginResidentFrame()
    {
        foreach (var target in _residentFrame) target.Active = false;
        _residentFrame.Clear();
        IndirectDrawCalls = 0;
        HierarchicalDepthActive = false;
        ResidentCandidates = ResidentScratchBytes = 0;
        ResidentVisible = null;
    }

    private ResidentTarget PrepareResident(Scene scene, in Batch batch, ResidentPage page)
    {
        if (!_residentTargets.TryGetValue(page, out var target))
        {
            target = new ResidentTarget(batch);
            _residentTargets.Add(page, target);
        }
        if (target.Active) throw new ArgumentException("Append each resident scene once per frame.");
        target.Active = true;
        target.Stages = 0;
        _residentFrame.Add(target);
        ResidentCandidates += batch.Instances.Length;
        var vp = scene.ViewProjection;
        var camera = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = page.Ranged ? new Vector3(camera.X, camera.Y, camera.Z) : Vector3.Zero;
        bool late = scene.HierarchicalDepth && scene.Lighting.HasValue && !page.Occluder;
        HierarchicalDepthActive |= late;
        if (target.Revision != 0 && vp == target.Projection && eye == target.Eye && target.Late == late) return target;
        if (target.Late != late)
        {
            ReleaseGPUComputeBindings(target.Bindings);
            target.Bindings = 0;
            target.Late = late;
        }

        // System.Numerics row vectors, clip depth [0,w]. Each plane faces inwards.
        Vector4 x = new(vp.M11, vp.M21, vp.M31, vp.M41);
        Vector4 y = new(vp.M12, vp.M22, vp.M32, vp.M42);
        Vector4 z = new(vp.M13, vp.M23, vp.M33, vp.M43);
        Vector4 w = new(vp.M14, vp.M24, vp.M34, vp.M44);
        var p = target.Camera;
        p[0] = w + x;
        p[1] = w - x;
        p[2] = w + y;
        p[3] = w - y;
        p[4] = z;
        p[5] = w - z;
        p[6] = new(eye, BitConverter.Int32BitsToSingle(batch.Mesh.Indices.Length));
        var (center, radius) = InstanceBlocks.LocalBounds(batch.Mesh);
        p[7] = new(center, batch.Data == null ? 0 : 1);
        p[8] = new(radius, page.Refine ? 1 : 0);
        p[9] = new(late ? 1 : 0, page.BlockCount, 0, 0);
        target.Projection = vp;
        target.Eye = eye;
        target.Revision++;
        return target;
    }

    private ResidentTarget? ResidentTargetFor(in Batch batch) =>
        batch.Resident is { } page && GpuDriven && CullInstances ? _residentTargets[page] : null;

    private void CullResidents(nint commands)
    {
        foreach (var (page, target) in _residentTargets)
            if (!target.Active)
            {
                ReleaseResident(target);
                _residentTargets.Remove(page);
            }
        PrepareHierarchy();
        if (_residentFrame.Count == 0) return;

        ReadOnlySpan<string> names = ["mark", "prefix", "scatter"];
        for (int i = 0; i < _residentKernels.Length; i++)
            if (_residentKernels[i] == 0)
                _residentKernels[i] = Require(CreateGPUComputePipeline(_device, ShaderText("resident.comp"), names[i], 5, 3));
        foreach (var target in _residentFrame)
        {
            var batch = target.Batch;
            if (target.Arguments == 0)
            {
                int args = 20 + batch.Resident!.BlockCount * 12;
                int instances = batch.Instances.Length * 80;
                int attributes = (batch.Data?.Length ?? 1) * 16;
                target.Arguments = Allocate(args, GPUBufferUsageFlags.Indirect);
                target.Instances = Allocate(instances, GPUBufferUsageFlags.Vertex);
                target.Attributes = Allocate(attributes, GPUBufferUsageFlags.Vertex);
                target.Bytes = args + instances + attributes;
            }
            if (target.Bindings == 0)
            {
                var source = _buffers[batch.Instances].Handle;
                // All three kernels declare the same explicit group layout. Bind the source twice
                // for pages with no attributes. The unused binding is read-only.
                target.Bindings = Require(CreateGPUComputeBindings(_device, _residentKernels[0],
                    [_buffers[target.Camera].Handle, _buffers[batch.Resident!.Blocks].Handle, source,
                     batch.Data == null ? source : _buffers[batch.Data].Handle,
                     target.Late ? _hierarchy : _buffers[target.Camera].Handle,
                     target.Arguments, target.Instances, target.Attributes]));
            }
            ResidentScratchBytes += target.Bytes;
        }
        CompactResidents(commands, late: false);

        nint Allocate(int bytes, GPUBufferUsageFlags usage) => Require(CreateGPUBuffer(_device,
            new GPUBufferCreateInfo { Size = (uint)bytes, Usage = usage | GPUBufferUsageFlags.Storage }));
    }

    private void CompactResidents(nint commands, bool late)
    {
        // A stationary camera can still see an opening when a wall moves or is destroyed.
        if (!late && !_residentFrame.Exists(static t => !t.Late && t.Compacted != t.Revision)) return;

        var pass = Require(BeginGPUComputePass(commands));
        try
        {
            for (int i = 0; i < _residentKernels.Length; i++)
            {
                BindGPUComputePipeline(pass, _residentKernels[i]);
                foreach (var target in _residentFrame)
                {
                    if (target.Late != late || !late && target.Compacted == target.Revision) continue;
                    BindGPUComputeBindings(pass, target.Bindings);
                    DispatchGPUCompute(pass, i == 1 ? 1u : (uint)target.Batch.Resident!.BlockCount, 1, 1);
                    if (i == 2) target.Compacted = target.Revision;
                }
            }
        }
        finally { EndGPUComputePass(pass); }
    }

    private void DrawResident(nint pass, ResidentTarget target, FrameStage stage)
    {
        DrawGPUIndexedPrimitivesIndirect(pass, target.Arguments, 0);
        target.Stages |= 1 << (int)stage;
        IndirectDrawCalls++;
        DrawCalls++;
    }

    private void DownloadResidentCounts(nint commands)
    {
        if (!CaptureResidentCounts || OperatingSystem.IsBrowser() || _residentFrame.Count == 0) return;
        var buffers = new nint[_residentFrame.Count];
        for (int i = 0; i < buffers.Length; i++) buffers[i] = _residentFrame[i].Arguments;
        _residentDownload = Transfer(buffers.Length * 4, GPUTransferBufferUsage.Download);
        DownloadGPUInstanceCounts(commands, buffers, _residentDownload);
    }

    private unsafe void ReadResidentCounts()
    {
        if (_residentDownload == 0) return;
        try
        {
            var counts = (uint*)Require(MapGPUTransferBuffer(_device, _residentDownload, false));
            ResidentVisible = 0;
            for (int i = 0; i < _residentFrame.Count; i++)
            {
                var target = _residentFrame[i];
                var batch = target.Batch;
                uint count = counts[i];
                if (count > batch.Instances.Length) throw new InvalidOperationException("Invalid indirect instance count.");
                ResidentVisible += count;
                long triangles = (long)count * (batch.Mesh.Indices.Length / 3);
                for (int stage = 1; stage < _stats.Length; stage++)
                    if ((target.Stages & (1 << stage)) != 0)
                    {
                        _stats[stage] = new(_stats[stage].DrawCalls, _stats[stage].Triangles + triangles);
                        Triangles += triangles;
                        CulledInstances += batch.Instances.Length - count;
                    }
            }
            UnmapGPUTransferBuffer(_device, _residentDownload);
        }
        finally
        {
            ReleaseGPUTransferBuffer(_device, _residentDownload);
            _residentDownload = 0;
        }
    }

    private void ReleaseResident(ResidentTarget target)
    {
        ReleaseGPUComputeBindings(target.Bindings);
        ReleaseGPUBuffer(_device, target.Arguments);
        ReleaseGPUBuffer(_device, target.Instances);
        ReleaseGPUBuffer(_device, target.Attributes);
    }

    private void ReleaseResidents()
    {
        foreach (var target in _residentTargets.Values) ReleaseResident(target);
        _residentTargets.Clear();
        _residentFrame.Clear();
        ReleaseHierarchy();
        for (int i = 0; i < _residentKernels.Length; i++)
        {
            ReleaseGPUComputePipeline(_device, _residentKernels[i]);
            _residentKernels[i] = 0;
        }
        ReleaseGPUTransferBuffer(_device, _residentDownload);
        _residentDownload = 0;
    }
}
