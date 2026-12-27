using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;
using Vertex = Mantis.Rendering.Vertex;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly CascadeBuffer _cascades = new();
    private readonly StageStats[] _cascadeStats = new StageStats[SunShadows.MaxCascades];
    // Local lights followed by the cascades, the clouds and the weather, pushed as one fragment uniform block.
    // Reflection data follows them, see ReflectionBuffer.
    private readonly float[] _fragmentData = new float[LocalLightBuffer.Floats + CascadeBuffer.Floats + 8
        + WeatherBuffer.Floats + ReflectionBuffer.Floats + BakedLight.Floats + SkyLightFloats + WeatherBuffer.HeightFloats + SmokeShadowBuffer.Floats
        + WeatherBuffer.SnowFloats + LiveReflection.Floats];
    // The color of sunlight, the tint of baked light and the two haze colors. The rain map, the smoke map, the tracks in
    // snow and the live reflections end the block.
    private const int SkyLightFloats = 16;
    private readonly float[] _skyLight = new float[SkyLightFloats];
    private nint _sceneDepth;
    private int _shadowWidth, _shadowHeight;
    private bool _wantLayers;

    /// <summary>The sun atlas has independent static and moving depth layers.</summary>
    public bool LayeredSunDepth { get; private set; }
    /// <summary>Light sampling uses the nearer depth across both layers this frame.</summary>
    public bool MovingSunDepth { get; private set; }

    /// <summary>Active sun cascades in the last draw. Zero means the single fitted map.</summary>
    public int ShadowCascades => _cascades.Count;
    /// <summary>Submissions to one cascade in the last draw. Cascades beyond ShadowCascades report zero.</summary>
    public StageStats CascadeStats(int cascade) => cascade is >= 0 and < SunShadows.MaxCascades
        ? _cascadeStats[cascade] : throw new ArgumentOutOfRangeException(nameof(cascade));
    /// <summary>Local lights in view that asked for a shadow and exceeded Scene.LocalShadowBudget in the last draw.</summary>
    public int LocalShadowsDropped => _localLights.ShadowsDropped;
    /// <summary>Edge lengths of the sun depth target: one tile per cascade, or the square single map.</summary>
    public (int Width, int Height) SunShadowSize => (_shadowWidth, _shadowHeight);

    private (int Width, int Height) WantedSunMap => _cascades.Count > 0
        ? (_cascades.Resolution * _cascades.Count, _cascades.Resolution) : (ShadowSize, ShadowSize);

    private void AllocateSunMap()
    {
        (_shadowWidth, _shadowHeight) = WantedSunMap;
        LayeredSunDepth = _wantLayers;
        _shadowMap = Target(_shadowWidth, _shadowHeight, Depth,
            GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler, layers: LayeredSunDepth ? 2u : 1u);
    }

    // A changed cascade count or resolution replaces the atlas, so a removed cascade frees its tile.
    private void PrepareSunMap(RenderPlan plan, Scene scene)
    {
        if (_shadowMap != 0 && (WantedSunMap != (_shadowWidth, _shadowHeight) || LayeredSunDepth != _wantLayers))
        {
            ReleaseTarget(_shadowMap);
            _shadowMap = 0;
            AllocateSunMap();
            // The cache must match the new atlas layout.
            ReleaseStaticCascades();
        }
        // The prepass or the opaque pass provides the sampled camera depth.
        bool sceneDepth = plan.Produces(FrameResource.SceneDepth);
        // Reflections compare with last frame's depth at any size. The prepass swaps the two images before it draws,
        // so keep the old one here and give the other this frame's size. See PrepareReflections.
        bool keep = _keepHistory && _previousSceneDepth != 0 && scene.Reflections.HasValue && plan.Has(FrameStage.Depth);
        if (!sceneDepth || !keep && _sceneDepth != 0 && (_sceneWidth, _sceneHeight) != (RenderWidth, RenderHeight))
        {
            ReleaseTarget(_sceneDepth);
            _sceneDepth = 0;
        }
        if (sceneDepth && _sceneDepth == 0)
        {
            _sceneDepth = Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            (_sceneWidth, _sceneHeight) = (RenderWidth, RenderHeight);
        }
    }
    private int _sceneWidth, _sceneHeight;

    // A camera view brings its own light clusters and shifted cascade splits.
    // Only the main camera reads occlusion and traces reflections. Glass traces but is not occluded.
    private ReadOnlySpan<byte> FragmentUniforms(ViewTarget? view = null, RenderPass pass = RenderPass.None)
    {
        (view?.Lights ?? _localLights).Data.CopyTo(_fragmentData, 0);
        // Only transparent surfaces can transmit the opaque image. It is still being drawn in the color pass.
        if (pass != RenderPass.Transparent) _fragmentData[LocalLightBuffer.RefractionFlag] = 0;
        (view?.Cascades ?? _cascades.Data).CopyTo(_fragmentData, LocalLightBuffer.Floats);
        int clouds = LocalLightBuffer.Floats + CascadeBuffer.Floats;
        _atmosphere.CloudShadow.CopyTo(_fragmentData, clouds);
        _fragmentData[clouds + 5] = CloudColumn;
        _weather.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8);
        bool main = view == null && _reflectionHistory != 0;
        bool traces = main && pass is RenderPass.Color or RenderPass.Transparent;
        _reflections.SetPass(view == null && _occlusion != 0 && pass == RenderPass.Color, traces,
            // A resolved depth holds the nearest sample, and the others may still show what is behind it.
            view == null && pass == RenderPass.Color && _worldDepthReady && _sceneDepth != 0 && _multisampleDepth == 0);
        _awaitsHistory = traces && _reflections is { Requested: true, Tracing: false };
        _reflections.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8 + WeatherBuffer.Floats);
        int live = _fragmentData.Length - LiveReflection.Floats, snow = live - WeatherBuffer.SnowFloats, smoke = snow - SmokeShadowBuffer.Floats;
        int tail = smoke - WeatherBuffer.HeightFloats - SkyLightFloats;
        var baked = _fragmentData.AsSpan(tail - BakedLight.Floats, BakedLight.Floats);
        baked.Clear();
        if (_bakedLight != null && _environmentMap != null) _bakedLight.Write(baked, _environmentMap);
        else if (_liveLight != null && _environmentMap != null) BakedLight.Write(baked, _environmentMap, _liveLight.Grid, _liveLight.Size.Width);
        // Live reflections share the image too, so its width does not tell the environment's.
        else if (_environmentMap != null) baked[15] = _environmentMap.Pitch;
        _skyLight.CopyTo(_fragmentData, tail);
        _weather.Heights.CopyTo(_fragmentData, tail + SkyLightFloats);
        _localLights.Smoke.Data.CopyTo(_fragmentData, smoke);
        _fragmentData[smoke + 12] = SmokeColumn;
        _weather.Snow.CopyTo(_fragmentData, snow);
        _fragmentData[snow + 5] = SnowColumn;
        LiveReflectionData().CopyTo(_fragmentData.AsSpan(live));
        return MemoryMarshal.AsBytes(_fragmentData.AsSpan());
    }

    private GPUTextureSamplerBinding SceneDepthBinding =>
        new() { Texture = _sceneDepth == 0 ? _shadowMap : _sceneDepth, Sampler = _sampler };

    // Refresh the cached depth only for changed maps or casters. Draw all casters in
    // one pass when every tile keeps changing.
    private void DrawCascades(nint commands, Scene scene)
    {
        bool cached = PrepareStaticCascades(scene);
        // Plan for something that starts to move, such as the first actor on a still stage, and for a frame after it left.
        if (_preparing) _movingCasters = _planMovers;
        // Layer zero is independent of the previous moving overlay. The single-layer path
        // instead restores static depth after any frame that had a moving overlay.
        MovingSunDepth = cached && LayeredSunDepth && _movingCasters;
        bool staticOnly = cached && scene.SunShadows!.ReuseTiles && !_movingCasters;
        ReusedSunDepth = staticOnly && (LayeredSunDepth || _sampledStatic) && _staticRedraws == 0;
        _sampledStatic = staticOnly;
        if (ReusedSunDepth) return;
        int size = _cascades.Resolution;
        if (cached && _staticRedraws != 0)
        {
            bool all = _staticRedraws == (1 << _cascades.Count) - 1;
            var target = DepthTarget(LayeredSunDepth ? _shadowMap : _staticMap, all ? GPULoadOp.Clear : GPULoadOp.Load);
            var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
            try
            {
                for (int i = 0; i < _cascades.Count; i++)
                {
                    if ((_staticRedraws & (1 << i)) == 0) continue;
                    SetGPUViewport(pass, new GPUViewport { X = i * size, Y = 0, W = size, H = size, MinDepth = 0, MaxDepth = 1 });
                    // Planning clears a tile as well, since a later frame may redraw only some of them.
                    if (!all || _preparing)
                    {
                        // Reset this tile to the far plane. Load keeps the other tiles.
                        BindGPUGraphicsPipeline(pass, _fillPipeline);
                        DrawGPUPrimitives(pass, 3, 1, 0, 0);
                    }
                    int calls = DrawCalls;
                    long triangles = Triangles;
                    BindGPUGraphicsPipeline(pass, _shadowPipeline);
                    DrawBatches(commands, pass, scene, RenderPass.Shadow, _shadowPipeline, _cascades.Matrix(i),
                        casters: Casters.Static, cascade: i);
                    _staticStats[i] = new(DrawCalls - calls, Triangles - triangles);
                    _staticMatrices[i] = _cascades.Matrix(i);
                }
            }
            finally { EndGPURenderPass(pass); }
            _staticValid = (1 << _cascades.Count) - 1;
        }
        bool restore = cached && !LayeredSunDepth;
        if (restore)
        {
            var copier = Require(BeginGPUCopyPass(commands));
            CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = _staticMap },
                new GPUTextureLocation { Texture = _shadowMap }, (uint)_shadowWidth, (uint)_shadowHeight, 1, false);
            EndGPUCopyPass(copier);
            StaticCascadeCopyBytes = (long)_shadowWidth * _shadowHeight * sizeof(float);
        }
        if (staticOnly)
        {
            for (int i = 0; i < _cascades.Count; i++)
                if ((_staticRedraws & (1 << i)) != 0) _cascadeStats[i] = _staticStats[i];
            return;
        }
        var depth = DepthTarget(_shadowMap, restore ? GPULoadOp.Load : GPULoadOp.Clear);
        if (MovingSunDepth) depth.Layer = 1;
        var moving = Require(BeginGPURenderPass(commands, nint.Zero, 0, depth));
        try
        {
            for (int i = 0; i < _cascades.Count; i++)
            {
                int calls = DrawCalls;
                long triangles = Triangles;
                BindGPUGraphicsPipeline(moving, _shadowPipeline);
                SetGPUViewport(moving, new GPUViewport { X = i * size, Y = 0, W = size, H = size, MinDepth = 0, MaxDepth = 1 });
                DrawBatches(commands, moving, scene, RenderPass.Shadow, _shadowPipeline, _cascades.Matrix(i),
                    casters: cached ? Casters.Moving : Casters.All, cascade: i);
                var redrawn = (_staticRedraws & (1 << i)) != 0 ? _staticStats[i] : default;
                _cascadeStats[i] = new(DrawCalls - calls + redrawn.DrawCalls, Triangles - triangles + redrawn.Triangles);
            }
        }
        finally { EndGPURenderPass(moving); }
    }

    private static GPUDepthStencilTargetInfo DepthTarget(nint texture, GPULoadOp load) => new()
    {
        Texture = texture, ClearDepth = 1, LoadOp = load, StoreOp = GPUStoreOp.Store,
        StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
    };

    // Compare arrays by reference. Colour-only program changes keep the depth, while a vertex
    // function or a changed cutout input can change the silhouette.
    private readonly record struct StaticCaster(GeometryStore Vertices, GeometryStore Indices, Instance[] Instances,
        SurfaceMaps? Maps, Vector2[]? Uv1, PbrMaterial? Material, bool Shaded, int Cascades,
        ShaderMaterial? VertexProgram, Vector3? Eye, BatchBounds? Bounds, ulong Images, int Season, Vector4[]? Data, ulong DataRevision)
    {
        // Array identity distributes the keys. Equality still checks every cutout and depth input.
        public override int GetHashCode() => HashCode.Combine(Vertices, Indices, Instances, Cascades);

        // Written out, because the one that a record gets asks a comparer for each field, and a browser interprets those.
        public bool Equals(StaticCaster other) => Same(other);
        public bool Same(in StaticCaster other) => ReferenceEquals(Instances, other.Instances)
            && ReferenceEquals(Vertices, other.Vertices) && ReferenceEquals(Indices, other.Indices) && ReferenceEquals(Uv1, other.Uv1)
            && Cascades == other.Cascades && Images == other.Images && Season == other.Season && Shaded == other.Shaded
            && ReferenceEquals(Data, other.Data) && DataRevision == other.DataRevision && Equals(Maps, other.Maps)
            && Equals(VertexProgram, other.VertexProgram) && Eye == other.Eye && Material == other.Material && Bounds == other.Bounds;
    }

    // One object for each distinct caster, so the sets below compare references instead of a dozen fields.
    private sealed class CasterEntry(in StaticCaster key)
    {
        public readonly StaticCaster Key = key;
        // Where the last scene listed it, and that scene's number.
        public int Order;
        public ulong Scene;
    }

    private readonly Dictionary<StaticCaster, CasterEntry> _casterEntries = [];
    // The casters of the previous scene in its order. Scenes mostly repeat it, so most casters need no lookup.
    private List<CasterEntry> _casterOrder = [], _nextOrder = [];
    private ulong _casterScene;

    private CasterEntry EntryOf(in StaticCaster key, ref int next)
    {
        var order = CollectionsMarshal.AsSpan(_casterOrder);
        CasterEntry? entry = (uint)next < (uint)order.Length && order[next].Key.Same(key) ? order[next] : null;
        if (entry == null && !_casterEntries.TryGetValue(key, out entry)) _casterEntries.Add(key, entry = new(key));
        return EntryOf(entry, ref next);
    }

    private CasterEntry EntryOf(CasterEntry entry, ref int next)
    {
        next = entry.Order + 1;
        _nextOrder.Add(entry);
        return entry;
    }

    // Forget the casters that this scene no longer has, so they cannot keep an unloaded level in memory.
    // The sets that outlive a scene only hold casters of the last one.
    private void EndCasterEntries()
    {
        (_casterOrder, _nextOrder) = (_nextOrder, _casterOrder);
        _casterScene++;
        for (int i = 0; i < _casterOrder.Count; i++) (_casterOrder[i].Order, _casterOrder[i].Scene) = (i, _casterScene);
        foreach (var entry in _nextOrder)
            if (entry.Scene != _casterScene) _casterEntries.Remove(entry.Key);
        _nextOrder.Clear();
    }

    // Eligible casters of the last frame, those of this frame, and the set held in the static atlas.
    private HashSet<CasterEntry> _seenCasters = [], _nextCasters = [];
    private readonly HashSet<CasterEntry> _cachedCasters = [], _keptCasters = [];
    // Casters of this frame that are not in the cache yet and could take the place of one that left it.
    private readonly List<(int Batch, CasterEntry Entry)> _arrivals = [];
    private bool _replacedLastFrame, _arrivalsWait;
    // Per batch of the current scene: drawn from the static atlas.
    private readonly List<bool> _batchCached = [];
    private readonly Matrix4x4[] _staticMatrices = new Matrix4x4[SunShadows.MaxCascades];
    private readonly StageStats[] _staticStats = new StageStats[SunShadows.MaxCascades];
    private readonly StageStats[] _cachedStats = new StageStats[SunShadows.MaxCascades];
    private nint _staticMap, _fillPipeline;
    private int _staticValid, _staticRedraws;
    private float _cachedTexelError;
    private bool _allChangedLastFrame;
    private bool _sampledStatic, _movingCasters, _countedStatic, _culledStatic;
    private Vector3 _lastShadowEye;
    private int? _lastShadowShot;
    private bool _eyeWasMoving;

    /// <summary>Cached sun depth sufficed without a draw or copy, even if an overlay just left.</summary>
    public bool ReusedSunDepth { get; private set; }

    /// <summary>True when consecutive full invalidations sent all casters directly to the sampled atlas.</summary>
    public bool StaticCascadeBypassed { get; private set; }
    /// <summary>Logical bytes copied from the static depth atlas in the last draw.</summary>
    public long StaticCascadeCopyBytes { get; private set; }

    /// <summary>
    /// Bit i is set when cascade i redrew its static casters in the last draw. A clear bit with
    /// CachedCascadeStats above zero means the cascade reused its cached static depth.
    /// </summary>
    public int StaticCascadeRedraws => _staticRedraws;
    /// <summary>Static casters a cascade kept from its cache instead of drawing in the last draw.</summary>
    public StageStats CachedCascadeStats(int cascade) => cascade is >= 0 and < SunShadows.MaxCascades
        ? _cachedStats[cascade] : throw new ArgumentOutOfRangeException(nameof(cascade));

    // The cascades that each batch of the scene can draw into, one bit each, then the batches of each cascade and those of
    // any other pass. Pages of a ResidentScene stay in the scene to keep their buffers, also far outside the shadows.
    private readonly List<int> _sunReach = [], _shownBatches = [];
    private readonly List<int>[] _cascadeCasters = [.. Enumerable.Range(0, SunShadows.MaxCascades).Select(static _ => new List<int>())];

    private void ReachCascades(Scene scene)
    {
        _sunReach.Clear();
        _shownBatches.Clear();
        foreach (var list in _cascadeCasters) list.Clear();
        // Planning looks at the whole scene, since the camera may turn to any of it.
        bool cull = CullInstances && !_preparing;
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        for (int i = 0; i < batches.Length; i++)
        {
            ref readonly var batch = ref batches[i];
            if ((batch.Passes & ~RenderPass.Shadow) != 0) _shownBatches.Add(i);
            int reach = (batch.Passes & RenderPass.Shadow) == 0 ? 0 : batch.ShadowCascades & ((1 << _cascades.Count) - 1);
            for (int c = 0; reach >> c != 0; c++)
            {
                if ((reach & (1 << c)) == 0) continue;
                if (cull && batch.Resident is { } page && !page.Intersects(_cascades.Matrix(c))) reach &= ~(1 << c);
                else _cascadeCasters[c].Add(i);
            }
            _sunReach.Add(reach);
        }
    }

    // A caster normally joins after two consecutive frames with the same arrays.
    // Only known static transforms can join immediately, on a cut from a held view or in place of a caster that left.
    // False draws every caster every frame.
    private bool PrepareStaticCascades(Scene scene)
    {
        _batchCached.Clear();
        _nextCasters.Clear();
        _keptCasters.Clear();
        _arrivals.Clear();
        bool enabled = scene.SunShadows is { CacheStatic: true };
        bool tiles = enabled && scene.SunShadows!.ReuseTiles;
        var camera = scene.Lighting.GetValueOrDefault().EyeTime;
        var eye = new Vector3(camera.X, camera.Y, camera.Z);
        // Streaming a new caster into a moving view should not evict a whole tile. Overlay
        // arrivals until the eye holds still. Departures always invalidate the old depth.
        bool held = eye == _lastShadowEye;
        bool moving = tiles && _cachedCasters.Count != 0 && !held;
        // Predict another hold after a cut from a stationary view. Putting known
        // static arrivals in the overlay would redraw the same tiles on promotion.
        // During travel keep the overlay policy to avoid churn on the very next step.
        bool cut = tiles && !_eyeWasMoving && _lastShadowShot.HasValue && scene.CameraShot != _lastShadowShot;
        _eyeWasMoving = moving;
        _lastShadowShot = tiles ? scene.CameraShot : null;
        _lastShadowEye = eye;
        _movingCasters = false;
        int next = 0;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            bool cached = false, arrives = false;
            bool casts = enabled && CastsSunShadow(batch);
            if (casts && CanCache(batch, tiles))
            {
                if (KnownPage(batch, tiles, next) is { } known) Keep(EntryOf(known, ref next), batch.StaticTransforms, ref cached, ref arrives);
                else
                {
                    var mesh = batch.Mesh;
                    bool mapped = mesh.Maps != null;
                    var vertex = mesh.Shading?.Shader.Vertex == null ? null : mesh.Shading;
                    bool ranged = batch.Resident is { UsesDistance: true } || vertex != null && batch.ShadowMotion == ShadowVertexMotion.Eye;
                    var data = DataInstances.Reads(batch) ? batch.Data : null;
                    var key = new StaticCaster(mesh.VertexStore, mesh.IndexStore, batch.Instances, mesh.Maps, mapped ? mesh.Uv1 : null,
                        mapped ? mesh.Material : null, mapped && mesh.Shading != null, batch.ShadowCascades & Batch.AllCascades,
                        vertex, ranged ? eye : null, tiles ? CasterBounds(batch) : null, CasterImages(mesh, vertex, scene.Globals),
                        CasterSeason(scene, vertex), data, data == null ? 0 : InstanceData.RevisionOf(data));
                    Keep(EntryOf(key, ref next), batch.StaticTransforms, ref cached, ref arrives);
                }
            }
            // A caster outside every cascade draws nothing, whatever it does there.
            if (casts && !cached && !arrives && _sunReach[_batchCached.Count] != 0) _movingCasters = true;
            _batchCached.Add(cached);
        }
        ReplaceCasters();
        (_seenCasters, _nextCasters) = (_nextCasters, _seenCasters);
        EndCasterEntries();
        if (_keptCasters.Count == 0)
        {
            // Keep this frame's candidates for their second observation.
            ReleaseStaticCascades(forget: false);
            return false;
        }
        if (_staticMap == 0 && !LayeredSunDepth)
        {
            _staticMap = Target(_shadowWidth, _shadowHeight, Depth,
                GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            _staticValid = 0;
        }
        _fillPipeline = _fillPipeline != 0 ? _fillPipeline : CreateFillPipeline();
        // Depth keeps the nearest caster, so order does not matter. Test both old and new
        // bounds on replacement. A changed projection already invalidates the entire tile.
        int all = (1 << _cascades.Count) - 1;
        int changed = 0, refits = 0;
        if (!_keptCasters.SetEquals(_cachedCasters))
        {
            changed = tiles ? ChangedTiles(_cachedCasters, _keptCasters) | ChangedTiles(_keptCasters, _cachedCasters) : all;
            _cachedCasters.Clear();
            _cachedCasters.UnionWith(_keptCasters);
        }
        // While bypassed the matrices describe the last observation, but no depth is valid.
        // Compare fits independently of validity so a stable frame can refill the atlas.
        for (int i = 0; i < _cascades.Count; i++)
            if (_staticMatrices[i] != _cascades.Matrix(i)) refits |= 1 << i;
        changed |= refits;
        // A cache whose arrivals wait holds from the next frame on, so filling it now is not in vain.
        StaticCascadeBypassed = !cut && _allChangedLastFrame && changed == all && !(_arrivalsWait && refits != all);
        _allChangedLastFrame = changed == all;
        if (StaticCascadeBypassed)
        {
            _staticValid = 0;
            for (int i = 0; i < _cascades.Count; i++) _staticMatrices[i] = _cascades.Matrix(i);
            return false;
        }
        // The same light fit may select different resident meshes after a budget change.
        if (_cachedTexelError != scene.SunShadows!.LodTexelError) _staticValid = 0;
        _cachedTexelError = scene.SunShadows.LodTexelError;
        // A diagnostic enabled on a warm cache needs a fresh indirect count for each tile.
        bool count = CaptureResidentCounts && !OperatingSystem.IsBrowser();
        if ((count && !_countedStatic) || CullInstances != _culledStatic) _staticValid = 0;
        _countedStatic = count;
        _culledStatic = CullInstances;
        // Clusters that arrived or left change the depth of a caster that did not move.
        _staticValid &= ~_clusterCascades;
        _staticRedraws = changed | (all & ~_staticValid);
        // Each tile reused only the blocks that survived culling when it was populated.
        for (int i = 0; i < _cascades.Count; i++)
            if ((_staticRedraws & (1 << i)) == 0) _cachedStats[i] = _staticStats[i];
        return true;

        void Keep(CasterEntry entry, bool still, ref bool cached, ref bool arrives)
        {
            _nextCasters.Add(entry);
            if (!(cut && still) && !(moving ? _cachedCasters : _seenCasters).Contains(entry))
            {
                // One that depends on the eye's place changes again with the next step.
                if (still && (held || entry.Key.Eye == null))
                {
                    arrives = true;
                    _arrivals.Add((_batchCached.Count, entry));
                }
                return;
            }
            cached = true;
            _keptCasters.Add(entry);
        }
    }

    // A caster that left the cache, such as the page that a breaking pane was in, has its tiles redrawn in this frame. What
    // takes its place joins them at once, or those tiles would be redrawn again when it joins later. Something that changes
    // in every frame does so only once and then waits, since its tiles would never hold still.
    private void ReplaceCasters()
    {
        int left = _arrivals.Count == 0 ? 0 : ChangedTiles(_cachedCasters, _nextCasters);
        foreach (var (batch, entry) in _arrivals)
            if (left != 0 && !_replacedLastFrame && (TilesOf(entry.Key) & ~left) == 0)
            {
                _batchCached[batch] = true;
                _keptCasters.Add(entry);
            }
            else if (_sunReach[batch] != 0) _movingCasters = true;
        _arrivalsWait = left != 0 && _replacedLastFrame;
        _replacedLastFrame = left != 0;
    }

    // The entry of the last scene at the same place when it describes this page. What a page draws never changes, so a plain
    // one needs no other comparison.
    private CasterEntry? KnownPage(in Batch batch, bool tiles, int next) =>
        batch.Resident is { UsesDistance: false } && batch.Mesh is { Maps: null, Shading: null } && (uint)next < (uint)_casterOrder.Count
        && _casterOrder[next] is var entry && ReferenceEquals(entry.Key.Instances, batch.Instances) && entry.Key.Bounds.HasValue == tiles
        && entry.Key.Cascades == (batch.ShadowCascades & Batch.AllCascades) ? entry : null;

    // Revisions only grow, so their sum changes when any image that shapes this caster's shadow does:
    // the alpha of a cutout and the textures a vertex function may read.
    internal static ulong CasterImages(Mesh mesh, ShaderMaterial? vertex, MaterialGlobals? globals)
    {
        ulong sum = mesh.Maps is { Alpha: not AlphaMode.Opaque, BaseColor: { } color } ? color.Image.Revision : 0;
        if (vertex == null) return sum;
        for (int i = 0; i < vertex.Shader.Textures.Count; i++)
            if (vertex.TextureAt(i) is TextureMap map) sum += map.Image.Revision;
        for (int i = 0; i < (globals?.Textures.Count ?? 0); i++)
            if (globals!.TextureAt(i) is { } map) sum += map.Image.Revision;
        return sum;
    }

    // Leaves come and go, so a kept shadow of a vertex function that can read the season lasts for a few hours. Less than
    // one percent of the leaves falls in one step.
    internal static int CasterSeason(Scene scene, ShaderMaterial? vertex) =>
        scene.Season is { } season && vertex?.Shader.Vertex is { ReadsWind: true } ? 1 + (int)(season.Year * 2048) : 0;

    internal static bool CanCache(in Batch batch, bool tiles)
    {
        var mesh = batch.Mesh;
        if (mesh.Maps?.BaseColor?.Image.Feed != null) return false;
        if (batch.StaticShadow) return true;
        if (!tiles || mesh.Skin != null || mesh.VertexRevision != 0 || batch.InstanceRevision != 0) return false;
        if (mesh.Shading?.Shader.Vertex != null)
            return batch.ShadowMotion is ShadowVertexMotion.Fixed or ShadowVertexMotion.Eye;
        return mesh.Surface != Surface.Foliage;
    }

    private static BatchBounds CasterBounds(in Batch batch)
    {
        if (batch.Resident != null) return batch.Resident.Bounds;
        if (batch.Bounds is { } bounds) return bounds;
        var blocks = InstanceBlocks.Of(batch);
        Vector3 min = blocks.Min(0), max = blocks.Max(0);
        for (int i = 1; i < blocks.Count; i++)
        {
            min = Vector3.Min(min, blocks.Min(i));
            max = Vector3.Max(max, blocks.Max(i));
        }
        return new(min, max);
    }

    private int ChangedTiles(HashSet<CasterEntry> from, HashSet<CasterEntry> to)
    {
        int mask = 0;
        foreach (var entry in from)
        {
            if (to.Contains(entry)) continue;
            mask |= TilesOf(entry.Key, mask);
        }
        return mask;
    }

    // The tiles that a caster can draw into, without those that are known already.
    private int TilesOf(in StaticCaster caster, int known = 0)
    {
        int mask = 0;
        for (int i = 0; i < _cascades.Count; i++)
        {
            int bit = 1 << i;
            if ((caster.Cascades & ~known & bit) == 0) continue;
            if (caster.Bounds is not { } box || Geometry.Visible(box.Min, box.Max, _cascades.Matrix(i))) mask |= bit;
        }
        return mask;
    }

    // Mirrors the shadow filter in DrawBatches.
    private bool CastsSunShadow(in Batch batch) => (batch.Passes & RenderPass.Shadow) != 0
        && (batch.ShadowCascades & ((1 << _cascades.Count) - 1)) != 0
        && batch.Instances.Length != 0 && batch.Mesh.IndexCount != 0
        && batch.Mesh.Surface is not (Surface.Water or Surface.Smoke or Surface.Sky);

    private void ReleaseStaticCascades(bool forget = true)
    {
        _sampledStatic = false;
        ReleaseTarget(_staticMap);
        _staticMap = 0;
        _staticValid = 0;
        _allChangedLastFrame = _replacedLastFrame = false;
        _cachedCasters.Clear();
        _nextCasters.Clear();
        _keptCasters.Clear();
        if (forget)
        {
            _lastShadowShot = null;
            _eyeWasMoving = false;
            _seenCasters.Clear();
            _casterEntries.Clear();
            _casterOrder.Clear();
        }
    }

    // A depth-only triangle over the viewport at the far plane, written whatever depth it covers.
    private nint CreateFillPipeline() => Pooled(new("fill"), BuildFillPipeline);

    private nint BuildFillPipeline()
    {
        var vertex = Shader("fill.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader("shadow.frag", GPUShaderStage.Fragment);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = "shadow fill",
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = true, EnableDepthWrite = true, CompareOp = GPUCompareOp.Always },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth }
            };
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], []));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    private void ReleaseCascadeTargets()
    {
        ReleaseTarget(_sceneDepth);
        _sceneDepth = 0;
        ReleaseStaticCascades();
        if (_fillPipeline != 0) ReleasePipeline(_fillPipeline);
        _fillPipeline = 0;
    }

    private long SunTargetBytes => (_shadowMap != 0 ? 4L * _shadowWidth * _shadowHeight * (LayeredSunDepth ? 2 : 1) : 0)
        + (_staticMap != 0 ? 4L * _shadowWidth * _shadowHeight : 0)
        + (_sceneDepth != 0 ? 4L * _sceneWidth * _sceneHeight : 0);
}
