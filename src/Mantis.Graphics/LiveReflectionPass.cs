using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Scene.LiveReflections. Each face keeps a picture of the scenery that stands still and draws what moves over a copy
// of it. A pass turns the result into light and distances, and a compute program blurs it for rough surfaces and lays it
// out in the environment atlas, because lit programs have no free texture slot. See docs/reflections.md.
public partial class GpuHost
{
    private sealed class LiveFaces
    {
        public LiveReflection Probe = null!;
        public int Slot;
        public bool Listed, Drawn;
        // Whether a floor has a picture from the last frame that drew floors.
        public bool Shown;
        // The kept scenery of each face, then the light and distances of all six.
        public readonly nint[] Color = new nint[6], Depth = new nint[6];
        public readonly bool[] Moved = new bool[6];
        public readonly CameraView[] Views = new CameraView[6];
        public nint Light, Texels;
        public RenderTexture Image = null!;
        public nint[] Kernels = [];
        // A floor has one picture, of the camera below it. Null when the camera sees none.
        public LiveReflection.Mirror? Mirror;
        public int Pictures => Probe.IsFloor ? 1 : 6;
    }

    // A batch that has been the same for at least two frames can be kept. Bits name the faces that keep it.
    private sealed class LiveBatch
    {
        public long Scan;
        public int Kept;
        public BatchBounds Box;
    }

    // Games often add single objects with a new array every frame, so those compare by value.
    private readonly record struct LiveBatchKey(Mesh Mesh, Instance[]? Instances, Instance Only, bool Blends, int Layers, bool Shadowed)
    {
        public static LiveBatchKey Of(in Batch batch) => batch.Instances.Length == 1
            ? new(batch.Mesh, null, batch.Instances[0], Blend(batch), batch.Layers, batch.ReceiveSunShadow)
            : new(batch.Mesh, batch.Instances, default, Blend(batch), batch.Layers, batch.ReceiveSunShadow);

        // The camera decides whether geometry that culls itself casts a shadow, so that says nothing about the batch.
        private static bool Blend(in Batch batch) => (batch.Passes & RenderPass.Transparent) != 0;
    }

    private readonly List<LiveFaces> _probeFaces = [];
    private readonly LiveReflectionPlan _reflectionPlan = new();
    private readonly LiveReflectionPlan.Need[] _reflectionNeeds = new LiveReflectionPlan.Need[LiveReflectionPlan.Faces];
    private readonly Dictionary<LiveBatchKey, LiveBatch> _liveBatches = [];
    // Records to use again, because something that moves needs a new one every frame.
    private readonly Stack<LiveBatch> _spareLiveBatches = [];
    // For each batch of this scene, its record, or null when it may change. Then whether it can be kept.
    private readonly List<LiveBatch?> _liveBatchOf = [];
    private readonly List<bool> _liveStill = [];
    private readonly List<ViewTarget> _liveTurns = [];
    private readonly float[] _liveReflectionData = new float[LiveReflection.Floats];
    private readonly List<LiveReflection> _shownReflections = [];
    private long _liveScan;
    // With and without the jitter of TAA. A mirror is drawn without, and with the other each pixel finds the same place
    // in it in every frame. Reflections do not move with the surface, so TAA could not smooth out a jitter in them.
    private Matrix4x4 _liveCamera, _jitteredCamera;
    // The camera of the pictures that floors show, and how many frames ago they were drawn.
    private Matrix4x4 _mirrorCamera;
    private int _mirrorAge;
    private bool _mirrorWide;
    private (GPUTextureFormat Format, int Samples) _liveShape;
    private EnvironmentAtlas? _liveReflectionImage;
    // Targets that one face after another uses, by size.
    private readonly Dictionary<int, ViewTarget> _liveWork = [];
    // Blur programs by size. They stay when a scene drops its probes, because the next ones build nothing then.
    private readonly Dictionary<(int Size, bool Floor), nint[]> _liveBlurs = [];
    private nint _livePackPipeline, _liveRestorePipeline;
    // While a face is drawn: its bit, the layers it shows and whether it draws the scenery that it keeps.
    private int _liveBit, _liveLayers;
    // The detail of a face, and how large a thing must be at each distance to be in it.
    private LodProjection _liveLod, _liveSmallest;
    private bool _liveKeeps;

    /// <summary>Probes of <see cref="Scene.LiveReflections"/> in the last frame.</summary>
    public int LiveReflections { get; private set; }
    /// <summary>Faces of live reflections that the last frame drew, and how many of them drew their scenery again.</summary>
    public (int Drawn, int Scenery) LiveReflectionFaces { get; private set; }
    /// <summary>
    /// The most frames for which a face has shown something that moves in an earlier place. Zero means that every live
    /// reflection is current.
    /// </summary>
    public int LiveReflectionAge => LiveReflections == 0 ? 0 : _reflectionPlan.Age;
    /// <summary>GPU memory of live reflections besides their texels in the environment image.</summary>
    public long LiveReflectionBytes
    {
        get
        {
            long color = _liveShape.Format == FloatColor ? 8 : 4, total = 0;
            foreach (var faces in _probeFaces)
            {
                long pixels = (long)faces.Probe.Size * faces.Probe.Size;
                var (width, height) = faces.Probe.Block;
                total += (faces.Probe.IsFloor ? pixels * 8 : 6 * pixels * (color + 4 + 8)) + (long)width * height * 8;
            }
            foreach (int size in _liveWork.Keys) total += (long)size * size * (color + 4) * (_liveShape.Samples > 1 ? 1 + _liveShape.Samples : 1);
            return total;
        }
    }

    // After PrepareFrame, which settles the world format and sample count.
    private void PrepareLiveReflections(Scene scene, in Matrix4x4 camera)
    {
        LiveReflections = scene.Lighting.HasValue ? scene.LiveReflections.Count : 0;
        LiveReflectionFaces = default;
        if (LiveReflections == 0)
        {
            if (_probeFaces.Count != 0) ReleaseLiveReflections(pipelines: false);
            return;
        }
        if (_liveShape != (_worldFormat, LitSamples)) ReleaseLiveReflections(pipelines: true);
        _liveShape = (_worldFormat, LitSamples);
        bool same = _probeFaces.Count == LiveReflections;
        for (int i = 0; same && i < LiveReflections; i++) same = ReferenceEquals(_probeFaces[i].Probe, scene.LiveReflections[i]);
        if (!same) MatchLiveProbes(scene.LiveReflections);
        ScanLiveBatches(scene);
        (_liveCamera, _jitteredCamera) = (camera, scene.ViewProjection);
        PlanLiveReflections(scene);
    }

    private void MatchLiveProbes(List<LiveReflection> probes)
    {
        _reflectionPlan.Reorder(CollectionsMarshal.AsSpan(_shownReflections), CollectionsMarshal.AsSpan(probes));
        // Equal-sized blocks can exchange places without replacing the atlas itself.
        _liveReflectionImage = null;
        foreach (var faces in _probeFaces) faces.Listed = false;
        int used = 0;
        foreach (var probe in probes)
            if (_probeFaces.Find(f => ReferenceEquals(f.Probe, probe)) is { } known)
            {
                known.Listed = true;
                used |= 1 << known.Slot;
            }
        for (int i = _probeFaces.Count - 1; i >= 0; i--)
        {
            if (_probeFaces[i].Listed) continue;
            Release(_probeFaces[i]);
            foreach (var batch in _liveBatches.Values) batch.Kept &= ~(63 << 6 * _probeFaces[i].Slot);
            _probeFaces.RemoveAt(i);
        }
        // The order of the scene decides which one covers another.
        for (int i = 0; i < LiveReflections; i++)
        {
            var probe = probes[i];
            int at = _probeFaces.FindIndex(f => ReferenceEquals(f.Probe, probe));
            if (at < 0)
            {
                int slot = BitOperations.TrailingZeroCount(~used);
                used |= 1 << slot;
                _probeFaces.Insert(i, Allocate(probe, slot));
            }
            else if (at != i) (_probeFaces[i], _probeFaces[at]) = (_probeFaces[at], _probeFaces[i]);
        }

        _shownReflections.Clear();
        _shownReflections.AddRange(probes);
    }

    private LiveFaces Allocate(LiveReflection probe, int slot)
    {
        const GPUTextureUsageFlags depth = GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler;
        int size = probe.Size;
        var faces = new LiveFaces { Probe = probe, Slot = slot, Listed = true, Image = new(size, size) };
        for (int i = 0; i < 6 && !probe.IsFloor; i++)
        {
            faces.Color[i] = Target(size, size, _worldFormat, SampledColor);
            faces.Depth[i] = Target(size, size, Depth, depth);
            faces.Views[i] = new(faces.Image, probe.ViewProjection(i), probe.Center);
        }
        faces.Light = Target(faces.Pictures * size, size, FloatColor, SampledColor);
        var (width, height) = probe.Block;
        faces.Texels = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
            { Size = (uint)(width * height * 8), Usage = GPUBufferUsageFlags.Storage }));
        if (!_liveBlurs.TryGetValue((size, probe.IsFloor), out var kernels))
        {
            string code = ShaderText("livereflection.comp").Replace("const size = 128u;", $"const size = {size}u;")
                .Replace("const columns = 800u;", $"const columns = {width}u;");
            if (probe.IsFloor) code = code.Replace("const tiles = 6u;", "const tiles = 1u;");
            kernels = new nint[probe.Levels];
            _liveBlurs.Add((size, probe.IsFloor), kernels);
            for (int level = 0; level < kernels.Length; level++)
                kernels[level] = Kernel(code, level == 0 ? "sharp" : $"blur{level}", 0, 1, false);
        }
        faces.Kernels = kernels;
        if (!_liveWork.ContainsKey(size))
        {
            var work = new ViewTarget(_localLights)
            {
                Format = _worldFormat, Samples = LitSamples, Cleared = true,
                Color = Target(size, size, _worldFormat, SampledColor), Depth = Target(size, size, Depth, depth)
            };
            if (LitSamples > 1)
            {
                work.MultisampleColor = Target(size, size, _worldFormat, GPUTextureUsageFlags.ColorTarget, LitSampleCount);
                work.MultisampleDepth = Target(size, size, Depth, depth, LitSampleCount);
            }
            _liveWork.Add(size, work);
        }
        return faces;
    }

    // First-person hands belong to the camera, and the interface to the screen.
    private static bool LiveDraws(in Batch batch) => (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0
        && batch.Instances.Length != 0 && batch.Mesh.IndexCount != 0 && batch.Mesh.Ui == null && !batch.FirstPerson;

    private static bool LiveCanStand(in Batch batch) =>
        batch.InstanceRevision == 0 && batch.Mesh.VertexRevision == 0 && batch.Mesh.Skin == null;

    // Find what stands still: the same mesh at the same places as in the frame before.
    private void ScanLiveBatches(Scene scene)
    {
        _liveScan++;
        _liveBatchOf.Clear();
        _liveStill.Clear();
        // A floor always redraws its whole view. No face keeps its scenery.
        if (!_probeFaces.Exists(static faces => !faces.Probe.IsFloor))
        {
            _liveBatches.Clear();
            return;
        }
        int present = 0;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            LiveBatch? record = null;
            bool still = false;
            if (LiveDraws(batch) && LiveCanStand(batch))
            {
                ref var place = ref CollectionsMarshal.GetValueRefOrAddDefault(_liveBatches,
                    LiveBatchKey.Of(batch), out bool known);
                if (!known)
                {
                    place = _spareLiveBatches.TryPop(out var spare) ? spare : new();
                    (place.Scan, place.Kept, place.Box) = (0, 0, BatchBox(batch));
                }
                record = place!;
                // A newly added transparent batch still needs an overlay turn, even at a fixed pose.
                still = known || batch.StaticTransforms && (batch.Passes & RenderPass.Color) != 0;
                if (record.Scan != _liveScan) present++;
                record.Scan = _liveScan;
            }
            _liveBatchOf.Add(record);
            _liveStill.Add(still);
        }
        for (int i = 0; i < _probeFaces.Count; i++)
            _reflectionNeeds.AsSpan(6 * i, 6).Fill(_probeFaces[i].Drawn ? 0 : LiveReflectionPlan.Need.Everything);
        if (present == _liveBatches.Count) return;
        // Something is gone. The faces that keep it need their scenery again.
        foreach (var (key, record) in _liveBatches)
        {
            if (record.Scan == _liveScan) continue;
            for (int i = 0; i < _probeFaces.Count; i++)
            {
                var faces = _probeFaces[i];
                if (faces.Probe.IsFloor || (faces.Probe.Layers & key.Layers) == 0) continue;
                for (int face = 0; face < faces.Pictures; face++)
                    if ((key.Blends || (record.Kept >> 6 * faces.Slot + face & 1) != 0)
                        && Geometry.Visible(record.Box.Min, record.Box.Max, faces.Probe.ViewProjection(face)))
                        _reflectionNeeds[6 * i + face] |= key.Blends ? LiveReflectionPlan.Need.Movement : LiveReflectionPlan.Need.Scenery;
            }
            _liveBatches.Remove(key);
            _spareLiveBatches.Push(record);
        }
    }

    private void PlanLiveReflections(Scene scene)
    {
        bool rests = MirrorsRest(scene);
        for (int i = 0; i < _probeFaces.Count; i++)
        {
            var faces = _probeFaces[i];
            if (faces.Probe.IsFloor && !rests)
            {
                var sun = scene.Lighting.GetValueOrDefault().EyeTime;
                faces.Mirror = faces.Probe.MirrorOf(_mirrorCamera, new(sun.X, sun.Y, sun.Z));
                if (faces.Mirror is { } mirror)
                    faces.Views[0] = new(faces.Image, mirror.Clipped, mirror.Eye);
            }
            bool seen = _preparing || faces.Probe.Reaches(scene.ViewProjection);
            if (!faces.Probe.IsFloor) foreach (var view in scene.Views) seen |= faces.Probe.Reaches(view.ViewProjection);
            for (int face = 0; face < 6; face++)
            {
                ref var need = ref _reflectionNeeds[6 * i + face];
                if (!seen) need |= LiveReflectionPlan.Need.Hidden;
                if (faces.Probe.IsFloor)
                {
                    // It follows the camera, so it is new every frame, or waits.
                    bool drawn = seen && !rests && faces.Mirror != null;
                    if (!rests) faces.Shown = drawn;
                    need = face == 0 && drawn ? LiveReflectionPlan.Need.Everything : LiveReflectionPlan.Need.Hidden;
                    continue;
                }
                if (LiveMoves(scene, faces, face) || faces.Moved[face]) need |= LiveReflectionPlan.Need.Movement;
            }
        }
        _reflectionPlan.Next(_reflectionNeeds.AsSpan(0, 6 * _probeFaces.Count), scene.LiveReflectionBudget);
        int turns = _reflectionPlan.Turns.Count;
        while (_liveTurns.Count < turns) _liveTurns.Add(new ViewTarget(_localLights));
        LiveReflectionFaces = (turns, _reflectionPlan.Turns.Count(t => t.Scenery));
    }

    // Whether the floors in view go on with their last pictures. Otherwise choose the camera for the next ones.
    private bool MirrorsRest(Scene scene)
    {
        int every = 0;
        bool ready = !_preparing;
        var sun = scene.Lighting.GetValueOrDefault().EyeTime;
        foreach (var faces in _probeFaces)
        {
            if (!faces.Probe.IsFloor || !faces.Probe.Reaches(scene.ViewProjection)) continue;
            every = every == 0 ? faces.Probe.Every : Math.Min(every, faces.Probe.Every);
            // A floor that comes into view has no picture, and one that the camera went below has none any more.
            ready &= faces.Drawn && faces.Shown && sun.Y > faces.Probe.Center.Y;
        }
        if (every > 1 && ready && ++_mirrorAge < every) return true;
        _mirrorAge = 0;
        _mirrorWide = every > 1;
        _mirrorCamera = _mirrorWide ? _liveCamera * Matrix4x4.CreateScale(1 / LiveReflection.Margin, 1 / LiveReflection.Margin, 1) : _liveCamera;
        return false;
    }

    // Whether a face sees something that it does not keep and that can look different from its last turn.
    private bool LiveMoves(Scene scene, LiveFaces faces, int face)
    {
        int bit = 1 << 6 * faces.Slot + face;
        var camera = faces.Probe.ViewProjection(face);
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        for (int i = 0; i < batches.Length; i++)
        {
            ref readonly var batch = ref batches[i];
            if (!LiveDraws(batch) || (batch.Layers & faces.Probe.Layers) == 0 || batch.Mesh.Surface == Surface.Sky) continue;
            if (_liveBatchOf[i] is { } record && ((record.Kept & bit) != 0 || _liveStill[i] && (batch.Passes & RenderPass.Color) == 0)) continue;
            var box = BatchBox(batch);
            if (Geometry.Visible(box.Min, box.Max, camera)) return true;
        }
        return false;
    }

    // Whether the draw that DrawBatches is about to make belongs to the face and the part of it that is being drawn.
    private bool LiveSkips(int index, in Batch batch, RenderPass pass)
    {
        if ((batch.Layers & _liveLayers) == 0 || !LiveDraws(batch)) return true;
        if (pass == RenderPass.Transparent || _liveBatchOf.Count == 0) return false;
        bool kept = _liveBatchOf[index] is { } record && (record.Kept & _liveBit) != 0;
        return kept != _liveKeeps;
    }

    // Whether nobody would see the thing in the face. Whatever touches the plane of the eye counts as large.
    private bool LiveTooSmall(in Batch batch)
    {
        if (_liveSmallest.ErrorPerW == 0 || batch.Mesh.Surface == Surface.Sky) return false;
        var box = BatchBox(batch);
        var size = box.Max - box.Min;
        return MathF.Max(size.X, MathF.Max(size.Y, size.Z)) < _liveSmallest.AllowedError(box);
    }

    // Every face has its own light clusters, like a camera view.
    private void UploadLiveReflectionLights(nint commands, Scene scene)
    {
        for (int i = 0; i < _reflectionPlan.Turns.Count && LiveReflections > 0; i++)
        {
            int face = _reflectionPlan.Turns[i].Face;
            var view = _probeFaces[face / 6].Views[face % 6];
            var target = _liveTurns[i];
            // The near plane of a mirror is no use for sorting lights by distance.
            var camera = _probeFaces[face / 6].Mirror?.Camera ?? view.ViewProjection;
            target.Lights.Update(scene, camera, view.Eye);
            var sun = scene.Lighting.GetValueOrDefault().EyeTime;
            _cascades.CopyForView(target.Cascades, new Vector3(sun.X, sun.Y, sun.Z), view.Eye, camera);
            int bytes = UploadLights(commands, target.Lights, target.LightData);
            _reflectionLightBytes.Add(bytes);
            LocalLightBytes += bytes;
        }
    }

    private void DrawLiveReflections(nint commands, Scene scene)
    {
        if (LiveReflections == 0) return;
        int updated = 0;
        try
        {
            for (int i = 0; i < _reflectionPlan.Turns.Count; i++)
            {
                var (face, scenery) = _reflectionPlan.Turns[i];
                DrawLiveFace(commands, scene, _probeFaces[face / 6], face % 6, scenery, _liveTurns[i]);
                updated |= 1 << face / 6;
            }
            // Planned frames leave their pictures empty, and Prepare starts everything again after them.
            foreach (var faces in _probeFaces) faces.Drawn = true;
        }
        finally
        {
            _activeView = null;
            _activeCamera = null;
            _liveBit = 0;
        }
        for (int i = 0; i < _probeFaces.Count; i++)
            if ((updated >> i & 1) != 0) BlurLiveReflection(commands, _probeFaces[i]);
        // A new environment image has none of them yet.
        bool all = _liveReflectionImage != _environmentMap;
        if (all || updated != 0)
        {
            var copy = Require(BeginGPUCopyPass(commands));
            for (int i = 0; i < _probeFaces.Count; i++)
            {
                if (!all && (updated >> i & 1) == 0) continue;
                var (x, y) = _environmentMap!.Live[i];
                var (width, height) = _probeFaces[i].Probe.Block;
                CopyGPUBufferToTexture(copy, _probeFaces[i].Texels,
                    new GPUTextureRegion { Texture = _environment, X = (uint)x, Y = (uint)y, W = (uint)width, H = (uint)height, D = 1 });
            }
            EndGPUCopyPass(copy);
        }
        _liveReflectionImage = _environmentMap;
    }

    private void DrawLiveFace(nint commands, Scene scene, LiveFaces faces, int face, bool scenery, ViewTarget target)
    {
        var work = _liveWork[faces.Probe.Size];
        _activeView = target;
        // What nothing covers stays transparent, and the environment fills it.
        _activeCamera = faces.Views[face] with { ClearColor = scene.ClearColor with { W = 0 } };
        _liveBit = 1 << 6 * faces.Slot + face;
        _liveLayers = faces.Probe.Layers;
        // A mirror's near plane is its floor. Whatever touches the floor would get the finest level at any distance.
        var probeView = faces.Views[face];
        _liveLod = LodProjection.Create(faces.Mirror?.Camera ?? probeView.ViewProjection, probeView.Target.Width, probeView.Target.Height,
            scene.LodPixelError * faces.Probe.LodError);
        _liveSmallest = LodProjection.Create(faces.Mirror?.Camera ?? probeView.ViewProjection, probeView.Target.Width, probeView.Target.Height,
            faces.Probe.Smallest);
        (target.MultisampleColor, target.MultisampleDepth) = (work.MultisampleColor, work.MultisampleDepth);
        if (faces.Probe.IsFloor)
        {
            // Nothing is kept, so one pass draws what stands and what moves.
            (target.Color, target.Depth, target.Load, _liveKeeps) = (work.Color, work.Depth, false, false);
            bool blends = scene.Batches.Exists(b => (b.Passes & RenderPass.Transparent) != 0 && LiveDraws(b) && (b.Layers & faces.Probe.Layers) != 0);
            Render(commands, scene, RenderPass.Color, retainForAlpha: blends, keepDepth: true);
            target.Load = true;
            if (blends) Render(commands, scene, RenderPass.Transparent, keepDepth: true);
            if (LitSamples > 1) ResolveLiveDepth(commands, work.MultisampleDepth, work.Depth);
            PackLiveFace(commands, scene, faces, 0, work.Color, work.Depth);
            (target.Color, target.Depth, target.MultisampleColor, target.MultisampleDepth) = (0, 0, 0, 0);
            return;
        }
        if (scenery)
        {
            for (int i = 0; i < _liveBatchOf.Count; i++)
                if (_liveBatchOf[i] is { } record)
                    record.Kept = _liveStill[i] && (scene.Batches[i].Passes & RenderPass.Color) != 0 ? record.Kept | _liveBit : record.Kept & ~_liveBit;
            (target.Color, target.Depth, target.Load) = (faces.Color[face], faces.Depth[face], false);
            _liveKeeps = true;
            Render(commands, scene, RenderPass.Color, keepDepth: true);
            if (LitSamples > 1) ResolveLiveDepth(commands, work.MultisampleDepth, faces.Depth[face]);
        }
        faces.Moved[face] = LiveMoves(scene, faces, face);
        var (color, transparent) = LiveOverlay(scene, faces, face);
        bool overlay = color || transparent;
        if (overlay)
        {
            RestoreLiveFace(commands, work, faces.Color[face], faces.Depth[face]);
            (target.Color, target.Depth, target.Load) = (work.Color, work.Depth, true);
            _liveKeeps = false;
            Render(commands, scene, RenderPass.Color, retainForAlpha: transparent, keepDepth: true);
            if (transparent) Render(commands, scene, RenderPass.Transparent, keepDepth: true);
            if (LitSamples > 1) ResolveLiveDepth(commands, work.MultisampleDepth, work.Depth);
        }
        PackLiveFace(commands, scene, faces, face, overlay ? work.Color : faces.Color[face], overlay ? work.Depth : faces.Depth[face]);
        (target.Color, target.Depth, target.MultisampleColor, target.MultisampleDepth) = (0, 0, 0, 0);
    }

    // Which passes draw something over the kept scenery.
    private (bool Color, bool Transparent) LiveOverlay(Scene scene, LiveFaces faces, int face)
    {
        // Planning needs every program that a later frame may draw with.
        bool color = _preparing, transparent = false;
        var camera = faces.Probe.ViewProjection(face);
        for (int i = 0; i < scene.Batches.Count && !(color && transparent); i++)
        {
            var batch = scene.Batches[i];
            if (!LiveDraws(batch) || (batch.Layers & faces.Probe.Layers) == 0) continue;
            bool blends = (batch.Passes & RenderPass.Transparent) != 0;
            if (blends ? transparent : color || _liveBatchOf[i] is { } record && (record.Kept & _liveBit) != 0) continue;
            if (!_preparing && batch.Mesh.Surface != Surface.Sky)
            {
                var box = BatchBox(batch);
                if (!Geometry.Visible(box.Min, box.Max, camera)) continue;
            }
            if (blends) transparent = true;
            else color = true;
        }
        return (color, transparent);
    }

    private void RestoreLiveFace(nint commands, ViewTarget work, nint color, nint depth)
    {
        if (_liveRestorePipeline == 0)
            _liveRestorePipeline = Pooled(new("live reflection restore", LitSampleCount, _worldFormat),
                () => BuildLivePipeline("livereflectionrestore.frag", 2, 0, _worldFormat, LitSampleCount, depth: true));
        bool several = work.MultisampleColor != 0;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = several ? work.MultisampleColor : work.Color, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var target = new GPUDepthStencilTargetInfo
        {
            Texture = several ? work.MultisampleDepth : work.Depth, ClearDepth = 0, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, colors, 1, target));
        try
        {
            BindGPUGraphicsPipeline(pass, _liveRestorePipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
                [new() { Texture = color, Sampler = _sampler }, new() { Texture = depth, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 2);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ResolveLiveDepth(nint commands, nint multisampled, nint resolved)
    {
        if (_depthResolvePipeline == 0) _depthResolvePipeline = CreateDepthResolve(false, true);
        var target = new GPUDepthStencilTargetInfo
        {
            Texture = resolved, ClearDepth = 0, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
        try
        {
            BindGPUGraphicsPipeline(pass, _depthResolvePipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [new() { Texture = multisampled, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 1);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private void PackLiveFace(nint commands, Scene scene, LiveFaces faces, int face, nint color, nint depth)
    {
        if (_livePackPipeline == 0)
            _livePackPipeline = Pooled(new("live reflection light", default, FloatColor),
                () => BuildLivePipeline("livereflectionpack.frag", 3, 1, FloatColor, GPUSampleCount.SampleCount1, depth: false));
        int size = faces.Probe.Size;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = faces.Light, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _livePackPipeline);
            SetGPUViewport(pass, new GPUViewport { X = face * size, Y = 0, W = size, H = size, MinDepth = 0, MaxDepth = 1 });
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = color, Sampler = _sampler }, new() { Texture = depth, Sampler = _sampler },
                new() { Texture = _environment, Sampler = _sampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, 3);
            var sky = scene.Environment!.Value;
            var (sin, cos) = MathF.SinCos(sky.Rotation);
            var mirror = faces.Mirror.GetValueOrDefault();
            ReadOnlySpan<Vector4> data =
            [
                new(scene.Lighting!.Value.SunExposure.W, _worldFormat == FloatColor ? 1 : 0, LiveReflection.Near, LiveReflection.Far),
                new(face, size, sky.Map.Size + 2, sky.Intensity), new(cos, sin, 0, 0),
                mirror.Ahead, mirror.Right, mirror.Up
            ];
            var bytes = MemoryMarshal.AsBytes(data);
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    // Full-screen programs of live reflections.
    private nint BuildLivePipeline(string shader, uint textures, uint uniforms, GPUTextureFormat format, GPUSampleCount samples, bool depth)
    {
        var vertex = Shader("depth.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader(System.Text.Encoding.UTF8.GetBytes(ShaderText(shader)), GPUShaderStage.Fragment, textures, uniforms);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = shader,
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None },
                MultisampleState = new() { SampleCount = samples },
                DepthStencilState = new() { EnableDepthTest = depth, EnableDepthWrite = depth, CompareOp = GPUCompareOp.Always },
                TargetInfo = new() { HasDepthStencilTarget = depth, DepthStencilFormat = depth ? Depth : default }
            };
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], [new GPUColorTargetDescription { Format = format }]));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private void BlurLiveReflection(nint commands, LiveFaces faces)
    {
        var pass = Require(BeginGPUComputePass(commands, ComputeTimingSlot));
        try
        {
            for (int level = 0; level < faces.Kernels.Length; level++)
            {
                BindGPUComputePipeline(pass, faces.Kernels[level]);
                BindDepthReduction(pass, faces.Texels, faces.Light);
                int pitch = LiveReflection.Side(faces.Probe.Size, level) + 2;
                DispatchGPUCompute(pass, (uint)(faces.Pictures * pitch + 7) / 8, (uint)(pitch + 7) / 8, 1);
            }
        }
        finally { EndGPUComputePass(pass); }
    }

    // A camera view reads them too, but never the picture that a probe is drawing.
    private ReadOnlySpan<float> LiveReflectionData()
    {
        if (LiveReflections == 0 || _liveBit != 0 || _environmentMap == null) Array.Clear(_liveReflectionData);
        else
        {
            LiveReflection.Write(_liveReflectionData, _shownReflections, _environmentMap,
                _mirrorWide ? LiveReflection.Jittered(_mirrorCamera, _liveCamera, _jitteredCamera) : _jitteredCamera, _activeView == null);
        }
        return _liveReflectionData;
    }

    // Draw every face again before the next frame shows one, after a seek or a frame that is missing draws.
    private void RestartLiveReflections()
    {
        foreach (var faces in _probeFaces) faces.Drawn = false;
        foreach (var batch in _liveBatches.Values) batch.Kept = 0;
    }

    private void Release(LiveFaces faces)
    {
        for (int i = 0; i < 6; i++)
        {
            if (faces.Color[i] != 0) ReleaseTarget(faces.Color[i]);
            if (faces.Depth[i] != 0) ReleaseTarget(faces.Depth[i]);
        }
        ReleaseTarget(faces.Light);
        ReleaseGPUBuffer(_device, faces.Texels);
    }

    private void ReleaseLiveReflections(bool pipelines)
    {
        foreach (var faces in _probeFaces) Release(faces);
        _probeFaces.Clear();
        _shownReflections.Clear();
        foreach (var target in _liveTurns) ReleaseLightData(target.LightData);
        _liveTurns.Clear();
        foreach (var work in _liveWork.Values) ReleaseWorld(work);
        _liveWork.Clear();
        _liveBatches.Clear();
        _spareLiveBatches.Clear();
        _liveBatchOf.Clear();
        _liveStill.Clear();
        _liveReflectionImage = null;
        if (!pipelines) return;
        foreach (var kernels in _liveBlurs.Values)
            foreach (nint kernel in kernels)
                if (kernel != 0) ReleaseGPUComputePipeline(_device, kernel);
        _liveBlurs.Clear();
        if (_livePackPipeline != 0) ReleasePipeline(_livePackPipeline);
        if (_liveRestorePipeline != 0) ReleasePipeline(_liveRestorePipeline);
        _livePackPipeline = _liveRestorePipeline = 0;
    }
}
