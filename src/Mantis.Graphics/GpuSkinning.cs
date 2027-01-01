using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
using Vertex = Mantis.Rendering.Vertex;

namespace Mantis.Graphics;

// GPU skinning. A pose in SkinningMode.Gpu keeps the shared bind vertices on its meshes. The uploads send the bind
// vertices, weights and shapes once per rig part, and the palette and shape weights of each changed pose that a pass of
// this frame can draw. Before any pass draws, one compute pass deforms those parts into a vertex buffer owned by the
// pose, which every pass then binds in place of the bind vertices. A pose that no pass can see costs neither, and has no
// buffers before it is first seen. See docs/animation.md#skin-on-the-gpu.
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
    /// Changed or new rig parts that the last draw neither uploaded nor deformed because no pass could see them: the
    /// camera, the camera views, the live reflections, the sun map or cascades and the local shadow faces all culled
    /// them. They are deformed when they come into view.
    /// </summary>
    public int SkinsCulled { get; private set; }
    /// <summary>GPU storage of the deformed vertex buffers, including the previous poses kept for motion vectors.</summary>
    public long SkinBytes { get; private set; }

    // Whether the compute pass deforms this pose, so that its palette has to be there.
    private bool NeedsPose(GpuSkin skin) =>
        _visibleSkins.Contains(skin) && !(_skins.TryGetValue(skin, out var target) && target.Revision == skin.Revision);

    /// <summary>The vertex buffer a pass binds for a mesh: the deformed vertices of a GPU pose, otherwise its own.</summary>
    private nint VertexBuffer(Mesh mesh) =>
        mesh.Skin is { } skin ? _skins[skin].Output : _buffers[mesh.VertexStore].Handle;

    /// <summary>The previous frame's vertices of a mesh for the motion pass.</summary>
    private nint PreviousVertexBuffer(Mesh mesh)
    {
        if (mesh.Skin is not { } skin) return PreviousBuffer(mesh.VertexStore, null);
        var target = _skins[skin];
        return target.Moved && !_temporal.Reset ? target.Previous : target.Output;
    }

    private nint SkinBuffer(int size) => Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
    {
        Size = (uint)size, Usage = GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Storage
    }));

    private void DeformSkins(nint commands)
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

        bool motion = _motionActive && _motion != 0;
        long bytes = 0;
        foreach (var skin in _frameSkins)
        {
            if (!_skins.TryGetValue(skin, out var target))
            {
                if (!_visibleSkins.Contains(skin))
                {
                    SkinsCulled++;
                    continue;
                }
                int size = checked(skin.VertexCount * System.Runtime.CompilerServices.Unsafe.SizeOf<Vertex>());
                target = new SkinTarget { Bytes = size, Output = SkinBuffer(size) };
                _skins[skin] = target;
            }
            target.Moved = false;
            if (target.Revision == skin.Revision)
            {
                if (target.Frame == _skinFrame - 1) target.Frame = _skinFrame;
            }
            else if (_visibleSkins.Contains(skin)) _dispatches.Add((skin, target));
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

    // Find the poses that a pass of this frame can draw, by the tests DrawBatches makes. The uploads send only their
    // palettes, and only they have deformed vertices to bind. Runs once every camera and shadow projection is final.
    private void CollectVisibleSkins(Scene scene, RenderPlan plan)
    {
        _visibleSkins.Clear();
        // Planning draws the whole scene, since the camera may turn to any of it.
        bool all = !CullInstances || _preparing || _debug != DebugView.None;
        bool shadows = plan.Has(FrameStage.Shadow);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Mesh.Skin is not { } skin || batch.Instances.Length == 0 || _visibleSkins.Contains(skin)) continue;
            // The overlay and the accumulation layer draw every batch.
            if (all || (batch.Passes & (RenderPass.Overlay | RenderPass.Accumulate)) != 0 || Seen(batch, scene, shadows))
                _visibleSkins.Add(skin);
        }
    }

    private bool Seen(in Batch batch, Scene scene, bool shadows)
    {
        // Most volumes of a frame miss the whole batch. Its box says so without asking for its blocks again.
        var box = batch.Mesh.Surface == Surface.Sky
            ? new BatchBounds(new(float.NegativeInfinity), new(float.PositiveInfinity)) : BatchBox(batch);
        if ((batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
        {
            if (Meets(box, scene.ViewProjection) && VisibleRuns(batch, scene.ViewProjection, scene, true) != 0) return true;
            foreach (var view in scene.Views)
                if (Meets(box, view.ViewProjection) && VisibleRuns(batch, view.ViewProjection, scene, true, view) != 0) return true;
            // A face chooses detail by its own budget once it draws, so only its volume counts here.
            if (LiveReflections > 0 && LiveDraws(batch))
                foreach (var (face, _) in _reflectionPlan.Turns)
                {
                    var faces = _probeFaces[face / 6];
                    if ((batch.Layers & faces.Probe.Layers) != 0 && Meets(box, faces.Views[face % 6].ViewProjection)) return true;
                }
        }
        if (!shadows || (batch.Passes & RenderPass.Shadow) == 0) return false;
        for (int i = 0; i < _cascades.Count; i++)
            if ((batch.ShadowCascades & 1 << i) != 0 && Meets(box, _cascades.Matrix(i)) &&
                VisibleRuns(batch, _cascades.Matrix(i), scene, true, residentView: i) != 0) return true;
        if (_cascades.Count == 0 && scene.Lighting is { } lighting && Meets(box, lighting.LightViewProjection) &&
            VisibleRuns(batch, lighting.LightViewProjection, scene, true, residentView: 0) != 0) return true;
        // A tile that keeps its depth has no changed pose in it.
        foreach (int tile in _localRedraws)
            if ((batch.Layers & _tileCastLayers[tile]) != 0 && Meets(box, _localLights.Matrix(tile)) &&
                VisibleRuns(batch, _localLights.Matrix(tile), scene, true, residentView: SunShadows.MaxCascades + tile) != 0) return true;
        return false;

        // A box without finite corners bounds nothing, or is of no instances at all.
        static bool Meets(in BatchBounds box, in Matrix4x4 volume) =>
            float.IsInfinity(box.Min.X) || Geometry.Visible(box.Min, box.Max, volume);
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
