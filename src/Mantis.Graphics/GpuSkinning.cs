using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
using Vertex = Mantis.Rendering.Vertex;

namespace Mantis.Graphics;

// GPU skinning. A pose in SkinningMode.Gpu keeps the shared bind vertices on its meshes. The uploads send
// the bind vertices, weights and shapes once per rig part and the palette and shape weights whenever they change. Before any pass
// draws, one compute pass deforms each changed part into a vertex buffer owned by its pose, which every
// pass then binds in place of the bind vertices. See docs/animation.md#gpu-skinning.
// HairRibbons go through the same pass with a kernel of their own, which builds ribbons around guide points.
public partial class GpuHost
{
    private sealed class SkinTarget
    {
        public nint Output, Previous;
        public int Bytes;
        // The palette revision the output holds, and the frame it was last current.
        public ulong Revision;
        public long Frame = -1;
        // True on a frame whose dispatch replaced a pose that was current on the previous frame.
        // The motion pass then reads the previous pose from the other buffer.
        public bool Moved;
    }

    private readonly Dictionary<GpuSkin, SkinTarget> _skins = new(ReferenceEqualityComparer.Instance);
    private readonly List<GpuSkin> _frameSkins = [];
    private readonly HashSet<GpuSkin> _frameSkinSet = new(ReferenceEqualityComparer.Instance);
    private readonly List<(GpuSkin Skin, SkinTarget Target)> _dispatches = [];
    private readonly HashSet<GpuSkin> _visibleSkins = new(ReferenceEqualityComparer.Instance);
    private nint _skinPipeline, _ribbonPipeline;
    private long _skinFrame;
    private const int SkinGroup = 64, SkinRow = 65535;

    /// <summary>Rig parts deformed by the compute pass in the last draw. Unchanged poses are not deformed again.</summary>
    public int SkinnedParts { get; private set; }
    /// <summary>Vertices deformed by the compute pass in the last draw.</summary>
    public long SkinnedVertices { get; private set; }
    /// <summary>
    /// Changed rig parts left undeformed in the last draw because no pass could see them: the camera, the sun
    /// map or cascades and the local shadow faces all culled them. They are deformed when they come back into view.
    /// </summary>
    public int SkinsCulled { get; private set; }
    /// <summary>GPU storage of the deformed vertex buffers, including the previous poses kept for motion vectors.</summary>
    public long SkinBytes { get; private set; }

    private void QueueSkin(GpuSkin skin)
    {
        if (_frameSkinSet.Add(skin)) _frameSkins.Add(skin);
    }

    /// <summary>The vertex buffer a pass binds for a mesh: the deformed vertices of a GPU pose, otherwise its own.</summary>
    private nint VertexBuffer(Mesh mesh) =>
        mesh.Skin is { } skin ? _skins[skin].Output : _buffers[mesh.VertexStore].Handle;

    /// <summary>The previous frame's vertices of a mesh for the motion pass.</summary>
    private nint PreviousVertexBuffer(Mesh mesh)
    {
        if (mesh.Skin is not { } skin) return PreviousBuffer(mesh.VertexStore, null);
        var target = _skins[skin];
        return target.Moved ? target.Previous : target.Output;
    }

    private nint SkinBuffer(int size) => Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
    {
        Size = (uint)size, Usage = GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Storage
    }));

    private void DeformSkins(nint commands, Scene scene, RenderPlan plan)
    {
        _skinFrame++;
        SkinnedParts = SkinsCulled = 0;
        SkinnedVertices = 0;
        _dispatches.Clear();
        // A pose that left the scene frees its buffers.
        List<GpuSkin>? stale = null;
        foreach (var (skin, target) in _skins)
            if (!_frameSkinSet.Contains(skin)) (stale ??= []).Add(skin);
        if (stale != null)
            foreach (var skin in stale)
            {
                ReleaseSkinTarget(_skins[skin]);
                _skins.Remove(skin);
            }
        if (_frameSkins.Count != 0) CollectVisibleSkins(scene, plan);

        bool motion = _motionActive && _motion != 0;
        long bytes = 0;
        foreach (var skin in _frameSkins)
        {
            if (!_skins.TryGetValue(skin, out var target))
            {
                int size = checked(skin.VertexCount * System.Runtime.CompilerServices.Unsafe.SizeOf<Vertex>());
                target = new SkinTarget { Bytes = size, Output = SkinBuffer(size) };
                _skins[skin] = target;
            }
            target.Moved = false;
            if (target.Revision == skin.Revision)
            {
                if (target.Frame == _skinFrame - 1) target.Frame = _skinFrame;
            }
            else if (target.Revision == 0 || _visibleSkins.Contains(skin)) _dispatches.Add((skin, target));
            else SkinsCulled++;
            if (!motion && target.Previous != 0)
            {
                ReleaseGPUBuffer(_device, target.Previous);
                target.Previous = 0;
            }
            bytes += target.Bytes + (target.Previous != 0 ? target.Bytes : 0);
        }

        if (_dispatches.Count != 0)
        {
            // Keep the pose the previous frame drew for the motion vectors. A pose that was culled or new
            // has no previous image, so it reports no deformation motion.
            foreach (var (_, target) in _dispatches)
            {
                if (!motion || target.Frame != _skinFrame - 1) continue;
                if (target.Previous == 0)
                {
                    target.Previous = SkinBuffer(target.Bytes);
                    bytes += target.Bytes;
                }
                // The kernel overwrites every vertex. Leave last frame's output in place for motion.
                (target.Output, target.Previous) = (target.Previous, target.Output);
                target.Moved = true;
            }

            foreach (var (skin, _) in _dispatches)
                if (skin.Ribbons != null && _ribbonPipeline == 0) _ribbonPipeline = Kernel(ShaderText("ribbons.comp"), "main", 5, 1);
                else if (skin.Ribbons == null && _skinPipeline == 0) _skinPipeline = Kernel(ShaderText("skin.comp"), "main", 5, 1);
            var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
            try
            {
                nint bound = 0;
                Span<nint> buffers = stackalloc nint[6];
                foreach (var (skin, target) in _dispatches)
                {
                    nint pipeline = skin.Ribbons != null ? _ribbonPipeline : _skinPipeline;
                    if (pipeline != bound) BindGPUComputePipeline(pass, bound = pipeline);
                    buffers[0] = _buffers[skin.BindStore].Handle;
                    buffers[1] = _buffers[skin.WeightStore].Handle;
                    buffers[2] = _buffers[skin.Palette].Handle;
                    buffers[3] = _buffers[skin.MorphStore].Handle;
                    buffers[4] = _buffers[skin.MorphWeights].Handle;
                    buffers[5] = target.Output;
                    BindGPUComputeStorageBuffers(pass, buffers);
                    uint groups = (uint)((skin.VertexCount + SkinGroup - 1) / SkinGroup);
                    DispatchGPUCompute(pass, Math.Min(groups, SkinRow), (groups + SkinRow - 1) / SkinRow, 1);
                    target.Revision = skin.Revision;
                    target.Frame = _skinFrame;
                    SkinnedParts++;
                    SkinnedVertices += skin.VertexCount;
                }
            }
            finally { EndGPUComputePass(pass); }
        }
        SkinBytes = bytes;
    }

    // A changed pose is deformed only when a pass of this frame can draw it: the same instance blocks
    // DrawBatches tests, against the camera and every shadow projection. Camera views and overlays always deform.
    private void CollectVisibleSkins(Scene scene, RenderPlan plan)
    {
        _visibleSkins.Clear();
        bool all = !CullInstances || scene.Views.Count != 0 || scene.LiveReflections.Count != 0 || _debug != DebugView.None;
        bool shadows = plan.Has(FrameStage.Shadow);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Mesh.Skin is not { } skin || _visibleSkins.Contains(skin) || batch.Instances.Length == 0) continue;
            if (all || (batch.Passes & RenderPass.Overlay) != 0 || batch.Mesh.Surface == Surface.Sky)
            {
                _visibleSkins.Add(skin);
                continue;
            }
            var blocks = InstanceBlocks.Of(batch);
            for (int b = 0; b < blocks.Count; b++)
            {
                var (min, max) = (blocks.Min(b), blocks.Max(b));
                if (min.X > max.X) continue;
                if (float.IsInfinity(min.X) || Seen(min, max, scene, batch.Passes, shadows))
                {
                    _visibleSkins.Add(skin);
                    break;
                }
            }
        }
    }

    private bool Seen(Vector3 min, Vector3 max, Scene scene, RenderPass passes, bool shadows)
    {
        if ((passes & (RenderPass.Color | RenderPass.Transparent | RenderPass.Accumulate)) != 0
            && Geometry.Visible(min, max, scene.ViewProjection))
            return true;
        if (!shadows || (passes & RenderPass.Shadow) == 0) return false;
        if (_cascades.Count > 0)
        {
            for (int i = 0; i < _cascades.Count; i++)
                if (Geometry.Visible(min, max, _cascades.Matrix(i))) return true;
        }
        else if (scene.Lighting is { } lighting && Geometry.Visible(min, max, lighting.LightViewProjection)) return true;
        for (int i = 0; i < _localLights.ShadowFaces; i++)
            if (Geometry.Visible(min, max, _localLights.Matrix(_localLights.Tiles[i]))) return true;
        return false;
    }

    private string ShaderText(string name)
    {
        string resource = $"Mantis.Graphics.Shaders.{name}.wgsl";
        using var stream = typeof(GpuHost).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing shader {resource}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private void EndSkinFrame()
    {
        _frameSkins.Clear();
        _frameSkinSet.Clear();
    }

    private void ReleaseSkinTarget(SkinTarget target)
    {
        ReleaseGPUBuffer(_device, target.Output);
        if (target.Previous != 0) ReleaseGPUBuffer(_device, target.Previous);
    }

    private void ReleaseSkins(bool pipeline)
    {
        foreach (var target in _skins.Values) ReleaseSkinTarget(target);
        _skins.Clear();
        EndSkinFrame();
        SkinBytes = 0;
        if (!pipeline) return;
        if (_skinPipeline != 0) ReleaseGPUComputePipeline(_device, _skinPipeline);
        if (_ribbonPipeline != 0) ReleaseGPUComputePipeline(_device, _ribbonPipeline);
        _skinPipeline = _ribbonPipeline = 0;
    }
}
