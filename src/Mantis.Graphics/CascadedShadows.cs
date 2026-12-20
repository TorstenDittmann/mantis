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
        + WeatherBuffer.Floats + ReflectionBuffer.Floats];
    private nint _sceneDepth;
    private int _shadowWidth, _shadowHeight;

    /// <summary>Active sun cascades in the last draw. Zero means the single fitted map.</summary>
    public int ShadowCascades => _cascades.Count;
    /// <summary>Submissions to one cascade in the last draw. Cascades beyond ShadowCascades report zero.</summary>
    public StageStats CascadeStats(int cascade) => cascade is >= 0 and < SunShadows.MaxCascades
        ? _cascadeStats[cascade] : throw new ArgumentOutOfRangeException(nameof(cascade));
    /// <summary>Shadowed local lights that exceeded Scene.LocalShadowBudget in the last draw.</summary>
    public int LocalShadowsDropped => _localLights.ShadowsDropped;
    /// <summary>Edge lengths of the sun depth target: one tile per cascade, or the square single map.</summary>
    public (int Width, int Height) SunShadowSize => (_shadowWidth, _shadowHeight);

    private (int Width, int Height) WantedSunMap => _cascades.Count > 0
        ? (_cascades.Resolution * _cascades.Count, _cascades.Resolution) : (ShadowSize, ShadowSize);

    private void AllocateSunMap()
    {
        (_shadowWidth, _shadowHeight) = WantedSunMap;
        _shadowMap = Target(_shadowWidth, _shadowHeight, Depth,
            GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
    }

    // A changed cascade count or resolution replaces the atlas, so a removed cascade frees its tile.
    private void PrepareSunMap(RenderPlan plan)
    {
        if (_shadowMap != 0 && WantedSunMap != (_shadowWidth, _shadowHeight))
        {
            ReleaseTarget(_shadowMap);
            _shadowMap = 0;
            AllocateSunMap();
            // The cache must match the new atlas layout.
            ReleaseStaticCascades();
        }
        // The prepass or the opaque pass provides the sampled camera depth.
        bool sceneDepth = plan.Produces(FrameResource.SceneDepth);
        if (!sceneDepth || _sceneDepth != 0 && (_sceneWidth, _sceneHeight) != (RenderWidth, RenderHeight))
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
        (view?.Cascades ?? _cascades.Data).CopyTo(_fragmentData, LocalLightBuffer.Floats);
        _atmosphere.Clouds.CopyTo(_fragmentData.AsSpan(LocalLightBuffer.Floats + CascadeBuffer.Floats));
        _weather.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8);
        bool main = view == null && _reflectionHistory != 0;
        _reflections.SetPass(view == null && _occlusion != 0 && pass == RenderPass.Color,
            main && pass is RenderPass.Color or RenderPass.Transparent);
        _reflections.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8 + WeatherBuffer.Floats);
        return MemoryMarshal.AsBytes(_fragmentData.AsSpan());
    }

    private GPUTextureSamplerBinding SceneDepthBinding =>
        new() { Texture = _sceneDepth == 0 ? _shadowMap : _sceneDepth, Sampler = _sampler };

    // Static casters are drawn into a second atlas only when their cascade's map or the static
    // caster list changes. Bypass the extra atlas when every tile keeps changing.
    private void DrawCascades(nint commands, Scene scene)
    {
        bool cached = PrepareStaticCascades(scene);
        int size = _cascades.Resolution;
        if (cached && _staticRedraws != 0)
        {
            bool all = _staticRedraws == (1 << _cascades.Count) - 1;
            var target = DepthTarget(_staticMap, all ? GPULoadOp.Clear : GPULoadOp.Load);
            var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
            try
            {
                for (int i = 0; i < _cascades.Count; i++)
                {
                    if ((_staticRedraws & (1 << i)) == 0) continue;
                    SetGPUViewport(pass, new GPUViewport { X = i * size, Y = 0, W = size, H = size, MinDepth = 0, MaxDepth = 1 });
                    if (!all)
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
        if (cached)
        {
            var copier = Require(BeginGPUCopyPass(commands));
            CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = _staticMap },
                new GPUTextureLocation { Texture = _shadowMap }, (uint)_shadowWidth, (uint)_shadowHeight, 1, false);
            EndGPUCopyPass(copier);
            StaticCascadeCopyBytes = (long)_shadowWidth * _shadowHeight * sizeof(float);
        }
        var depth = DepthTarget(_shadowMap, cached ? GPULoadOp.Load : GPULoadOp.Clear);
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

    // One entry per static caster, compared by reference for arrays. Shadows read only geometry,
    // instances and the cutout inputs, so a new surface shader instance on the same arrays keeps the cache.
    private readonly record struct StaticCaster(Vertex[] Vertices, uint[] Indices, Instance[] Instances,
        SurfaceMaps? Maps, Vector2[]? Uv1, PbrMaterial? Material, bool Shaded, int Cascades);

    // Eligible casters of the last frame, those of this frame, and the set held in the static atlas.
    private HashSet<StaticCaster> _seenCasters = [], _nextCasters = [];
    private readonly HashSet<StaticCaster> _cachedCasters = [], _keptCasters = [];
    // Per batch of the current scene: drawn from the static atlas.
    private readonly List<bool> _batchCached = [];
    private readonly Matrix4x4[] _staticMatrices = new Matrix4x4[SunShadows.MaxCascades];
    private readonly StageStats[] _staticStats = new StageStats[SunShadows.MaxCascades];
    private readonly StageStats[] _cachedStats = new StageStats[SunShadows.MaxCascades];
    private nint _staticMap, _fillPipeline;
    private int _staticValid, _staticRedraws;
    private bool _allChangedLastFrame;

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

    // Decide which casters come from the static atlas and which cascades redraw it. A caster joins
    // once it arrives with the same arrays in two consecutive frames, so a pose submitted as a new
    // array each frame stays moving. False draws every caster every frame.
    private bool PrepareStaticCascades(Scene scene)
    {
        _batchCached.Clear();
        _nextCasters.Clear();
        _keptCasters.Clear();
        bool enabled = scene.SunShadows is { CacheStatic: true };
        foreach (var batch in scene.Batches)
        {
            bool cached = false;
            if (enabled && CastsSunShadow(batch) && batch.StaticShadow)
            {
                var mesh = batch.Mesh;
                bool mapped = mesh.Maps != null;
                var key = new StaticCaster(mesh.Vertices, mesh.Indices, batch.Instances, mesh.Maps, mapped ? mesh.Uv1 : null,
                    mapped ? mesh.Material : null, mapped && mesh.Shading != null, batch.ShadowCascades & Batch.AllCascades);
                _nextCasters.Add(key);
                if (_seenCasters.Contains(key))
                {
                    cached = true;
                    _keptCasters.Add(key);
                }
            }
            _batchCached.Add(cached);
        }
        (_seenCasters, _nextCasters) = (_nextCasters, _seenCasters);
        if (_keptCasters.Count == 0)
        {
            ReleaseStaticCascades();
            return false;
        }
        if (_staticMap == 0)
        {
            _staticMap = Target(_shadowWidth, _shadowHeight, Depth,
                GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            _staticValid = 0;
        }
        _fillPipeline = _fillPipeline != 0 ? _fillPipeline : CreateFillPipeline();
        // Depth keeps the nearest caster, so order does not matter. Any change redraws every cascade.
        bool castersChanged = !_keptCasters.SetEquals(_cachedCasters);
        if (castersChanged)
        {
            _staticValid = 0;
            _cachedCasters.Clear();
            _cachedCasters.UnionWith(_keptCasters);
        }
        // While bypassed the matrices describe the last observation, but no depth is valid.
        // Compare fits independently of validity so a stable frame can refill the atlas.
        int changed = 0;
        for (int i = 0; i < _cascades.Count; i++)
            if (castersChanged || _staticMatrices[i] != _cascades.Matrix(i)) changed |= 1 << i;
        int all = (1 << _cascades.Count) - 1;
        StaticCascadeBypassed = _allChangedLastFrame && changed == all;
        _allChangedLastFrame = changed == all;
        if (StaticCascadeBypassed)
        {
            _staticValid = 0;
            for (int i = 0; i < _cascades.Count; i++) _staticMatrices[i] = _cascades.Matrix(i);
            return false;
        }
        _staticRedraws = changed | (all & ~_staticValid);
        // Each tile reused only the blocks that survived culling when it was populated.
        for (int i = 0; i < _cascades.Count; i++)
            if ((_staticRedraws & (1 << i)) == 0) _cachedStats[i] = _staticStats[i];
        return true;
    }

    // Mirrors the shadow filter in DrawBatches.
    private static bool CastsSunShadow(in Batch batch) => (batch.Passes & RenderPass.Shadow) != 0
        && (batch.ShadowCascades & Batch.AllCascades) != 0
        && batch.Instances.Length != 0 && batch.Mesh.Indices.Length != 0
        && batch.Mesh.Surface is not (Surface.Water or Surface.Smoke or Surface.Sky);

    private void ReleaseStaticCascades()
    {
        ReleaseTarget(_staticMap);
        _staticMap = 0;
        _staticValid = 0;
        _allChangedLastFrame = false;
        _cachedCasters.Clear();
    }

    // A depth-only triangle over the viewport at the far plane, written whatever depth it covers.
    private nint CreateFillPipeline()
    {
        var vertex = Shader("fill.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader("shadow.frag", GPUShaderStage.Fragment);
            var info = new GPUGraphicsPipelineCreateInfo
            {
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
        if (_fillPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _fillPipeline);
        _fillPipeline = 0;
    }

    private long SunTargetBytes => (_shadowMap != 0 ? 4L * _shadowWidth * _shadowHeight : 0)
        + (_staticMap != 0 ? 4L * _shadowWidth * _shadowHeight : 0)
        + (_sceneDepth != 0 ? 4L * _sceneWidth * _sceneHeight : 0);
}
