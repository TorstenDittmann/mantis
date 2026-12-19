using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using Mantis.Rendering;

namespace Mantis.Web;

/// <summary>
/// Array identity controls residency and revisions control in-place updates.
/// Pointers are pinned for one synchronous call, never kept by JS.
/// </summary>
internal sealed partial class WebRenderer
{
    private const int DrawStride = 5, MapStride = 11;
    // Pass flags use the low four bits of a packed draw. webgl.js reads the soft distance above them.
    private const int SoftShift = 8;
    private readonly record struct ImageKey(Atlas Image, bool Srgb);
    private readonly record struct SamplerKey(int S, int T, int Min, int Mag, int Anisotropy);
    private readonly Slots<Vertex[]> _vertices = new();
    private readonly List<ulong> _vertexRevisions = [];
    private readonly Slots<uint[]> _indices = new();
    private readonly Slots<Instance[]> _instances = new();
    private readonly List<ulong> _instanceRevisions = [];
    private readonly Slots<Vector2[]> _uv1 = new();
    private readonly Slots<ImageKey> _images = new();
    private readonly Slots<SamplerKey> _samplers = new();
    private readonly Slots<RenderTexture> _feeds = new();
    // Per view: lighting with the view's eye (32 floats), camera (16), clear color, tint,
    // lens, the render texture slot, width and height, then three ints locating the view's
    // light header, cluster texels and row count in _viewLightData, then the offset of
    // its cascades with splits shifted to its eye. Matches renderViews in webgl.js.
    private const int ViewStride = 68;
    private readonly float[] _views = new float[CameraView.Limit * ViewStride];
    private readonly LocalLightBuffer[] _viewLights = new LocalLightBuffer[CameraView.Limit];
    private float[] _viewLightData = [];
    private readonly List<bool> _mipped = [];
    private readonly LocalLightBuffer _localLights = new();
    private readonly CascadeBuffer _cascades = new();
    private readonly AtmosphereBuffer _atmosphere = new();
    private readonly WeatherBuffer _weather = new();
    private int[] _draws = [];
    private int[] _mapBindings = [];
    private PbrUniforms[] _pbr = [];
    // Per packed draw: a surface program ID and four parameter vec4 values.
    // Programs unused for EvictionFrames are deleted, so discarded shaders cannot accumulate.
    private const int EvictionFrames = 300;
    private readonly Dictionary<SurfaceShader, (int Id, long Frame)> _surfaceIds = [];
    private readonly List<SurfaceShader> _staleSurfaces = [];
    private long _frame;
    private int _nextSurface;
    private int[] _surfaceDraws = [];
    private Vector4[] _surfaceParameters = [];
    // Per screen pass, the main lens first and then each view: a screen program ID or -1, Lens.Time,
    // two unused floats, then eight parameter vec4 values. Matches screenSlot in webgl.js.
    private const int ScreenStride = 4 + 4 * ScreenShader.ParameterLimit;
    private readonly float[] _screens = new float[(CameraView.Limit + 1) * ScreenStride];
    private readonly Dictionary<ScreenShader, (int Id, long Frame)> _screenIds = [];
    private readonly List<ScreenShader> _staleScreens = [];
    private int _nextScreen;
    private Atlas? _texture;
    private EnvironmentAtlas? _environment;
    private static bool _profiling;
    // Temporal anti-aliasing: this frame's and the previous unjittered camera, the jitter in normalized
    // device coordinates, this frame's and the previous seconds, feedback and a reset flag. Matches
    // drawMotion and resolveTemporal in webgl.js. Float 38 is 1 when anti-aliasing resolves a history,
    // and 0 when only motion blur reads the motion vectors.
    private const int TemporalFloats = 40;
    private readonly TemporalHistory _temporal = new();
    private readonly float[] _temporalData = new float[TemporalFloats];
    // Per packed draw, the instance slot that held the previous transforms when the game replaced the array, or -1.
    private int[] _previousInstances = [];

    /// <summary>History resets of temporal anti-aliasing since the renderer started, and the latest reason.</summary>
    public int TemporalResets => _temporal.Resets;
    public string? TemporalResetReason => _temporal.LastReason;
    /// <summary>Frames blended since the last reset in the last drawn frame.</summary>
    public int TemporalFrame => _temporal.Frame;

    // Ambient occlusion, probes and screen-space reflections, followed by the occlusion pass block.
    // webgl.js fills in automatic steps and samples for its quality and sets the pass flags.
    private readonly ReflectionBuffer _reflections = new();
    private readonly float[] _reflectionData = new float[ReflectionBuffer.Floats + 40];

    /// <summary>Reflection history resets since the renderer started, and the latest reason.</summary>
    public int ReflectionResets => _reflections.Resets;
    public string? ReflectionResetReason => _reflections.LastReason;

    /// <summary>
    /// Start new temporal and reflection histories and jump automatic exposure to its metered
    /// value on the next frame, for example after a replay seek.
    /// </summary>
    public void ResetHistory()
    {
        _temporal.Invalidate();
        _reflections.Invalidate();
        _exposure.Invalidate();
    }

    // Post effects: the grade, automatic exposure range, rates, time step and flags, depth of field
    // and its reciprocal-depth row, motion blur, then the depth of field taps. Matches effects in webgl.js.
    private const int EffectFloats = 36 + 4 * DepthOfField.Taps;
    private readonly float[] _effects = new float[EffectFloats];
    private readonly ExposureHistory _exposure = new();

    private bool FillEffects(Scene scene)
    {
        if (scene.AutoExposure is null && scene.Grading is null && scene.DepthOfField is null && scene.MotionBlur is null)
        {
            _exposure.Stop();
            return false;
        }
        var data = _effects.AsSpan();
        data.Clear();
        PostEffectData.FillGrade(data, scene.Grading);
        if (scene.AutoExposure is { } auto)
        {
            _exposure.Begin(scene);
            (data[16], data[17], data[18], data[19]) = (auto.MinStops, auto.MaxStops, auto.LightAdaptation, auto.DarkAdaptation);
            (data[20], data[21], data[22]) = (_exposure.Step, _exposure.Reset ? 1 : 0, 1);
        }
        else _exposure.Stop();
        if (scene.DepthOfField is { } focus)
        {
            float radius = focus.RadiusPixels(OutputHeight);
            (data[24], data[25], data[26], data[27]) = (focus.FocusDistance, focus.FocusRange, radius, 1);
            var row = PostEffectData.DepthRow(scene.ViewProjection);
            (data[28], data[29], data[30], data[31]) = (row.X, row.Y, row.Z, row.W);
            DepthOfField.FillTaps(MemoryMarshal.Cast<float, Vector4>(data[36..]), radius);
        }
        if (scene.MotionBlur is { } blur)
            (data[32], data[33], data[34]) = (blur.Shutter, MotionBlur.MaxPixels, 1);
        return true;
    }

    private DebugView _debug;
    // The debug view, then the Scene.Batches index of each packed draw. Matches drawPass in webgl.js.
    private int[] _debugDraws = [];

    /// <summary>
    /// Draw one channel of the lit world instead of the shaded frame, as SdlHost.Debug does. See
    /// docs/render-debug.md.
    /// </summary>
    public DebugView Debug
    {
        get => _debug;
        set => _debug = Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    // Both web hosts build the scene before entering Render. Mark the boundary
    // on the same performance clock as the simulation and WebGL passes.
    [JSExport]
    public static void EnableProfiling() => _profiling = true;

    /// <summary>Canvas drawing buffer size in pixels. Hosts resize the canvas before drawing.</summary>
    public int OutputWidth => CanvasWidth();
    public int OutputHeight => CanvasHeight();

    [JSImport("canvasWidth", "renderer")]
    private static partial int CanvasWidth();

    [JSImport("canvasHeight", "renderer")]
    private static partial int CanvasHeight();

    [JSImport("worldMultisampled", "renderer")]
    private static partial bool WorldMultisampled();

    [JSImport("beginSubmission", "renderer")]
    private static partial void BeginSubmission();

    public void Render(Scene scene)
    {
        if (_profiling) BeginSubmission();
        RenderDebug.Saved? debug = _debug != DebugView.None ? RenderDebug.Apply(scene, _debug) : null;
        try { RenderScene(scene); }
        finally { debug?.Restore(scene); }
    }

    private void RenderScene(Scene scene)
    {
        var plan = RenderGraph.ForScene(scene);
        if (!plan.Has(FrameStage.Motion))
        {
            _temporal.Stop();
            Render(scene, plan, false);
            return;
        }
        // Every pass sees the jittered camera, including the CPU cascade fit and light clusters.
        var camera = scene.ViewProjection;
        scene.ViewProjection = _temporal.Begin(scene, OutputWidth, OutputHeight, scene.HdrExposure.HasValue ? 1 : 0,
            // Multisampling already smooths edges; a smaller jitter keeps the resolve sharp. Motion blur
            // alone does not jitter.
            !scene.Temporal.HasValue ? 0 : WorldMultisampled() ? .5f : 1);
        bool submitted = false;
        try
        {
            Render(scene, plan, true);
            submitted = true;
        }
        finally
        {
            scene.ViewProjection = camera;
            _temporal.End(submitted);
        }
    }

    private unsafe void Render(Scene scene, RenderPlan plan, bool temporal)
    {
        bool refraction = plan.Produces(FrameResource.RefractionColor);
        _localLights.Update(scene, refraction);
        _cascades.Update(scene);
        _atmosphere.Update(scene);
        _weather.Update(scene);
        if (_texture != scene.Texture)
        {
            var atlas = scene.Texture;
            fixed (byte* pixels = atlas.Pixels)
                SetTexture((int)pixels, atlas.Width, atlas.Height);
            _texture = atlas;
        }
        // Maps are immutable. Rotation, intensity and probe placement only change uniforms.
        var environment = _reflections.Atlas(scene);
        if (!ReferenceEquals(environment, _environment))
        {
            if (environment is null) SetEnvironment(0, 0, 0);
            else
            {
                fixed (Half* pixels = environment.Pixels)
                    SetEnvironment((int)pixels, environment.Width, environment.Height);
            }
            _environment = environment;
        }

        int count = 0;
        int capacity = scene.Batches.Count * DrawStride;
        PbrUniforms[]? materials = null;
        int[]? maps = null;
        int[]? surfaces = null;
        if (_draws.Length < capacity)
            _draws = new int[capacity];
        if (_debug != DebugView.None)
        {
            if (scene.Batches.Count > RenderDebug.MaxDraws + 1)
                throw new InvalidOperationException($"Debug captures support at most {RenderDebug.MaxDraws + 1} draws.");
            if (_debugDraws.Length <= scene.Batches.Count) _debugDraws = new int[scene.Batches.Count + 1];
            _debugDraws[0] = (int)_debug;
        }

        // Reserve all survivors before recycling slots. A new batch early in the draw
        // order must never overwrite data still needed by a later draw.
        foreach (var view in scene.Views) _feeds.Keep(view.Target);
        // An instance array the game replaced stays resident for one more frame as the previous transforms.
        if (temporal)
            foreach (var old in _temporal.ReplacedInstances)
                if (old != null) _instances.Keep(old);
        foreach (var batch in scene.Batches)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0) continue;
            _vertices.Keep(mesh.Vertices);
            _indices.Keep(mesh.Indices);
            _instances.Keep(instances);
            if (mesh.Maps is not { } textures) continue;
            _uv1.Keep(mesh.Uv1!);
            for (int i = 0; i < 5; i++)
                if (textures[i] is { } map)
                {
                    if (map.Image.Feed is { } feed) _feeds.Keep(feed);
                    else _images.Keep(new(map.Image, i is 0 or 4));
                    _samplers.Keep(new(map.WrapS, map.WrapT, map.MinFilter, map.MagFilter, map.Anisotropy));
                }
        }
        _vertices.Recycle();
        _indices.Recycle();
        _instances.Recycle();
        _uv1.Recycle();
        _images.Recycle();
        _samplers.Recycle();
        _feeds.Recycle();
        // Release first. A replacement may take a slot ID that was retired this frame.
        var feeds = _feeds.Retired;
        if (!feeds.IsEmpty)
        {
            fixed (int* ids = feeds)
                RetireRenderTextures((int)ids, feeds.Length);
        }
        PackViews(scene);
        if (temporal && _previousInstances.Length < scene.Batches.Count) _previousInstances = new int[scene.Batches.Count];

        // Soft edges reconstruct positions from the camera depth with the cascade block's matrices.
        bool softDraws = false;
        for (int batchIndex = 0; batchIndex < scene.Batches.Count; batchIndex++)
        {
            var batch = scene.Batches[batchIndex];
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0)
                continue;
            if (temporal)
                _previousInstances[count / DrawStride] = _temporal.ReplacedInstances[batchIndex] is { } old
                    && _instances.Resident(old, out int oldId) ? oldId : -1;

            // Poses can share one index buffer while independently changing their vertices.
            bool freshVertices = _vertices.NeedsUpload(mesh.Vertices, out int vertexId);
            if (freshVertices || _vertexRevisions[vertexId] != mesh.VertexRevision)
            {
                if (vertexId == _vertexRevisions.Count) _vertexRevisions.Add(mesh.VertexRevision);
                else _vertexRevisions[vertexId] = mesh.VertexRevision;
                // An update in place keeps the old positions for the motion pass.
                fixed (Vertex* vertices = mesh.Vertices)
                    SetVertices(vertexId, (int)vertices, mesh.Vertices.Length * sizeof(Vertex), mesh.VertexRevision != 0,
                        temporal && !freshVertices);
            }
            if (_indices.NeedsUpload(mesh.Indices, out int indexId))
            {
                fixed (uint* indices = mesh.Indices)
                    SetIndices(indexId, (int)indices, mesh.Indices.Length);
            }

            ulong revision = batch.InstanceRevision;
            bool freshInstances = _instances.NeedsUpload(instances, out int instanceId);
            if (freshInstances || _instanceRevisions[instanceId] != revision)
            {
                if (instanceId == _instanceRevisions.Count) _instanceRevisions.Add(revision);
                else _instanceRevisions[instanceId] = revision;
                fixed (Instance* data = instances)
                    SetInstances(instanceId, (int)data, instances.Length, temporal && !freshInstances);
            }
            int surface = (int)mesh.Surface;
            if (mesh.Material is { } material)
            {
                // Keep the five-int draw format. Empty batches have already
                // been skipped, so align uniforms to the packed draw index.
                if (_pbr.Length < scene.Batches.Count) _pbr = new PbrUniforms[scene.Batches.Count];
                materials = _pbr;
                int draw = count / DrawStride;
                if (mesh.Shading is { } shading)
                {
                    if (_surfaceDraws.Length < scene.Batches.Count)
                    {
                        _surfaceDraws = new int[scene.Batches.Count];
                        _surfaceParameters = new Vector4[scene.Batches.Count * SurfaceShader.ParameterLimit];
                    }
                    surfaces = _surfaceDraws;
                    if (!_surfaceIds.TryGetValue(shading.Shader, out var program))
                    {
                        program.Id = _nextSurface++;
                        SetSurfaceShader(program.Id, shading.Shader.Glsl, shading.Shader.Name);
                    }
                    _surfaceIds[shading.Shader] = (program.Id, _frame);
                    surfaces[draw] = program.Id;
                    shading.Values.CopyTo(_surfaceParameters.AsSpan(draw * SurfaceShader.ParameterLimit));
                    if (mesh.Maps is { } shadedMaps)
                    {
                        // The function starts from the sampled maps. Shadows use the cutout program.
                        int length = scene.Batches.Count * MapStride;
                        if (_mapBindings.Length < length) _mapBindings = new int[length];
                        maps = _mapBindings;
                        BindMaps(draw * MapStride, mesh.Uv1!, shadedMaps);
                        materials[draw] = shadedMaps.Uniforms(material, shaded: true);
                        surface = SurfaceShader.MappedShaderId;
                    }
                    else
                    {
                        materials[draw] = material.Uniforms;
                        surface = SurfaceShader.ShaderId;
                    }
                }
                else if (mesh.Maps is { } textures)
                {
                    int length = scene.Batches.Count * MapStride;
                    if (_mapBindings.Length < length) _mapBindings = new int[length];
                    maps = _mapBindings;
                    BindMaps(draw * MapStride, mesh.Uv1!, textures);
                    materials[draw] = textures.Uniforms(material);
                    surface = SurfaceMaps.ShaderId;
                }
                else
                {
                    materials[draw] = material.Uniforms;
                    surface = PbrMaterial.ShaderId;
                }
            }
            if (_debug != DebugView.None) _debugDraws[1 + count / DrawStride] = batchIndex;
            _draws[count++] = vertexId;
            _draws[count++] = indexId;
            _draws[count++] = instanceId;
            _draws[count++] = surface;
            // Soft transparent draws carry their distance in millimeters above the pass bits.
            int soft = (int)MathF.Round(batch.SoftDistance * 1000);
            if (soft > 0) softDraws = true;
            _draws[count++] = (int)batch.Passes | soft << SoftShift;
        }

        _frame++;
        foreach (var (shader, entry) in _surfaceIds)
            if (_frame - entry.Frame > EvictionFrames) _staleSurfaces.Add(shader);
        foreach (var shader in _staleSurfaces)
        {
            RetireSurfaceShader(_surfaceIds[shader].Id);
            _surfaceIds.Remove(shader);
        }
        _staleSurfaces.Clear();
        bool screens = PackScreen(0, scene.Lens);
        for (int i = 0; i < scene.Views.Count; i++) screens |= PackScreen(i + 1, scene.Views[i].Lens);
        foreach (var (shader, entry) in _screenIds)
            if (_frame - entry.Frame > EvictionFrames) _staleScreens.Add(shader);
        foreach (var shader in _staleScreens)
        {
            RetireScreenShader(_screenIds[shader].Id);
            _screenIds.Remove(shader);
        }
        _staleScreens.Clear();

        var verticesToRetire = _vertices.Retired;
        var indicesToRetire = _indices.Retired;
        var groups = _instances.Retired;
        if (!verticesToRetire.IsEmpty || !indicesToRetire.IsEmpty || !groups.IsEmpty)
        {
            fixed (int* vertexIds = verticesToRetire)
            fixed (int* indexIds = indicesToRetire)
            fixed (int* groupIds = groups)
                Retire((int)vertexIds, verticesToRetire.Length, (int)indexIds, indicesToRetire.Length,
                    (int)groupIds, groups.Length);
        }
        var uv = _uv1.Retired;
        var images = _images.Retired;
        var samplers = _samplers.Retired;
        if (!uv.IsEmpty || !images.IsEmpty || !samplers.IsEmpty)
        {
            fixed (int* coordinates = uv)
            fixed (int* pixels = images)
            fixed (int* filters = samplers)
                RetireMaps((int)coordinates, uv.Length, (int)pixels, images.Length, (int)filters, samplers.Length);
        }

        if (temporal)
        {
            var data = _temporalData.AsSpan();
            var current = _temporal.Current;
            var previous = _temporal.Previous;
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[..16]), in current);
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[16..32]), in previous);
            data[32] = _temporal.JitterNdc.X;
            data[33] = _temporal.JitterNdc.Y;
            data[34] = _temporal.CurrentTime;
            data[35] = _temporal.PreviousTime;
            data[36] = scene.Temporal.GetValueOrDefault().Feedback;
            data[37] = _temporal.Reset ? 1 : 0;
            data[38] = scene.Temporal.HasValue ? 1 : 0;
        }
        bool effects = FillEffects(scene);
        _reflections.Begin(scene, OutputWidth, OutputHeight, scene.HdrExposure.HasValue ? 1 : 0, null);
        _reflections.Data.CopyTo(_reflectionData, 0);
        _reflections.Occlusion.CopyTo(_reflectionData.AsSpan(ReflectionBuffer.Floats));
        var vp = scene.ViewProjection;
        var clear = scene.ClearColor;
        var lighting = scene.Lighting.GetValueOrDefault();
        var tint = scene.PostTint ?? Vector3.One;
        var lens = (scene.Lens ?? new()).Uniforms;
        float exposure = scene.HdrExposure is { } stops ? MathF.Pow(2, stops) : 0;
        var bloom = scene.Bloom.GetValueOrDefault().Uniforms;
        fixed (float* texels = _localLights.Texels)
            SetLocalLights((int)texels, _localLights.TextureRows);
        SetLocalLightStats(_localLights.Lights, _localLights.VisibleLights, _localLights.Assignments,
            _localLights.PeakClusterLights, _localLights.Overflow, _localLights.BuildMs);
        fixed (int* draws = _draws)
        fixed (PbrUniforms* pbr = materials)
        fixed (int* bindings = maps)
        fixed (int* programs = surfaces)
        fixed (Vector4* parameters = _surfaceParameters)
        fixed (float* local = _localLights.Data)
        fixed (int* tiles = _localLights.Tiles)
        fixed (float* views = _views)
        fixed (float* viewLights = _viewLightData)
        fixed (float* mainTexels = _localLights.Texels)
        fixed (float* cascades = _cascades.Data)
        fixed (float* atmosphere = _atmosphere.Data)
        fixed (float* weather = _weather.Data)
        fixed (float* screenData = _screens)
        fixed (float* temporalData = _temporalData)
        fixed (float* effectData = _effects)
        fixed (int* previousInstances = _previousInstances)
        fixed (int* debugDraws = _debugDraws)
        fixed (float* reflections = _reflectionData)
        {
            bool drawn = false;
            try
            {
            Submit((int)&vp, (int)&clear, (int)draws, count, scene.Lighting.HasValue ? (int)&lighting : 0,
                plan.PackedStages, plan.Has(FrameStage.PostProcess) ? (int)&tint : 0, (int)pbr, exposure,
                scene.LocalLights.Length == 0 && environment is null && !refraction ? 0 : (int)local,
                (int)tiles, _localLights.ShadowFaces, (int)bindings, (int)programs, surfaces == null ? 0 : (int)parameters,
                // Refraction projects with the camera matrices that follow the cascades.
                _cascades.Count == 0 && !refraction && !softDraws ? 0 : (int)cascades, _cascades.Count, _cascades.Resolution,
                _localLights.ShadowsDropped, (int)&lens, (int)views, scene.Views.Count, (int)viewLights, (int)mainTexels,
                _localLights.TextureRows, refraction ? 1 : 0, _atmosphere.Active ? (int)atmosphere : 0, scene.Bloom.HasValue ? (int)&bloom : 0,
                screens ? (int)screenData : 0, temporal ? (int)temporalData : 0, (int)previousInstances,
                _weather.Active ? (int)weather : 0, _debug != DebugView.None ? (int)debugDraws : 0,
                effects ? (int)effectData : 0, scene.Lighting.HasValue ? (int)reflections : 0);
                drawn = true;
            }
            finally { _reflections.End(drawn); }
        }

        _feeds.EndFrame();
        _vertices.EndFrame();
        _indices.EndFrame();
        _instances.EndFrame();
        _uv1.EndFrame();
        _images.EndFrame();
        _samplers.EndFrame();
    }

    // Per mapped draw: UV1 slot, then five image/sampler slot pairs. The same
    // pixels can have independent color and data interpretations and samplers.
    private unsafe void BindMaps(int offset, Vector2[] uv, SurfaceMaps maps)
    {
        if (_uv1.NeedsUpload(uv, out int uvId))
        {
            fixed (Vector2* data = uv)
                SetUv1(uvId, (int)data, uv.Length * sizeof(Vector2));
        }
        _mapBindings[offset++] = uvId;
        for (int i = 0; i < 5; i++, offset += 2)
        {
            if (maps[i] is not { } map)
            {
                _mapBindings[offset] = -1;
                continue;
            }
            bool srgb = i is 0 or 4, mip = map.MinFilter >= 9984;
            var image = map.Image;
            if (_samplers.NeedsUpload(new(map.WrapS, map.WrapT, map.MinFilter, map.MagFilter, map.Anisotropy), out int filter))
                SetMaterialSampler(filter, map.WrapS, map.WrapT, map.MinFilter, map.MagFilter, map.Anisotropy);
            if (image.Feed is { } feed)
            {
                // Negative IDs below -1 name render textures. They have one level and no upload.
                _mapBindings[offset] = -2 - Feed(feed);
                _mapBindings[offset + 1] = filter;
                continue;
            }
            if (_images.NeedsUpload(new(image, srgb), out int id))
            {
                if (image.Prepared is { } prepared)
                {
                    // Prepared images carry every level, so a later mip sampler needs no generation.
                    var chain = Choose(prepared, srgb);
                    fixed (byte* data = chain.Data)
                        SetPreparedTexture(id, (int)chain.Format, srgb, (int)data, chain.Data.Length, chain.Width, chain.Height);
                    mip = true;
                }
                else
                {
                    fixed (byte* pixels = image.Pixels)
                        SetMaterialTexture(id, (int)pixels, image.Width, image.Height, srgb, mip);
                }
                if (id == _mipped.Count) _mipped.Add(mip);
                else _mipped[id] = mip;
            }
            else if (mip && !_mipped[id])
            {
                AddMips(id);
                _mipped[id] = true;
            }
            _mapBindings[offset] = id;
            _mapBindings[offset + 1] = filter;
        }
    }

    private int Feed(RenderTexture texture)
    {
        if (_feeds.NeedsUpload(texture, out int id)) SetRenderTexture(id, texture.Width, texture.Height);
        return id;
    }

    // Returns whether this pass runs a project screen function.
    private bool PackScreen(int slot, Lens? lens)
    {
        var data = _screens.AsSpan(slot * ScreenStride, ScreenStride);
        if (lens?.Screen is not { } effect)
        {
            data[0] = -1;
            return false;
        }
        if (!_screenIds.TryGetValue(effect.Shader, out var program))
        {
            program.Id = _nextScreen++;
            SetScreenShader(program.Id, effect.Shader.Glsl, effect.Shader.Name);
        }
        _screenIds[effect.Shader] = (program.Id, _frame);
        data[0] = program.Id;
        data[1] = lens.Value.Time;
        effect.Values.CopyTo(MemoryMarshal.Cast<float, Vector4>(data[4..]));
        return true;
    }

    private void PackViews(Scene scene)
    {
        var lighting = scene.Lighting.GetValueOrDefault();
        int used = 0;
        for (int i = 0; i < scene.Views.Count; i++)
        {
            var view = scene.Views[i];
            var data = _views.AsSpan(i * ViewStride, ViewStride);
            var light = view.LightingFor(lighting);
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[..32]), in light);
            var camera = view.ViewProjection;
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[32..48]), in camera);
            var clear = view.ClearColor ?? scene.ClearColor;
            var tint = new Vector4(view.Tint ?? Vector3.One, 0);
            var lens = (view.Lens ?? new()).Uniforms;
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[48..52]), in clear);
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[52..56]), in tint);
            MemoryMarshal.Write(MemoryMarshal.AsBytes(data[56..60]), in lens);
            data[60] = Feed(view.Target);
            data[61] = view.Target.Width;
            data[62] = view.Target.Height;

            // The clusters follow each camera.
            var lights = _viewLights[i] ??= new LocalLightBuffer();
            lights.Update(scene, view.ViewProjection, view.Eye);
            int texels = lights.TextureRows * LocalLightBuffer.TextureWidth * 4;
            int needed = used + lights.Data.Length + texels + CascadeBuffer.Floats;
            if (_viewLightData.Length < needed) Array.Resize(ref _viewLightData, Math.Max(needed, 2 * _viewLightData.Length));
            lights.Data.CopyTo(_viewLightData, used);
            lights.Texels.AsSpan(0, texels).CopyTo(_viewLightData.AsSpan(used + lights.Data.Length));
            data[64] = BitConverter.Int32BitsToSingle(used);
            data[65] = BitConverter.Int32BitsToSingle(used + lights.Data.Length);
            data[66] = BitConverter.Int32BitsToSingle(lights.TextureRows);
            int cascades = used + lights.Data.Length + texels;
            _cascades.CopyForView(_viewLightData.AsSpan(cascades, CascadeBuffer.Floats),
                new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z), view.Eye, view.ViewProjection);
            data[67] = BitConverter.Int32BitsToSingle(cascades);
            used = needed;
        }
    }

    // The first prepared encoding the browser samples, otherwise the CPU-decoded RGBA8 chain.
    // Block-compressed uploads need whole blocks at the base level.
    private int _textureFormats = -1;

    private TextureChain Choose(PreparedTexture prepared, bool srgb)
    {
        if (_textureFormats < 0) _textureFormats = TextureFormats();
        foreach (var chain in prepared.Chains)
            if ((_textureFormats >> (int)chain.Format & 1) != 0 && !(srgb && chain.Format is TextureFormat.Bc5 or TextureFormat.EacRg)
                && (chain.Format == TextureFormat.Rgba8 || prepared.Width % 4 == 0 && prepared.Height % 4 == 0))
                return chain;
        return prepared.Fallback;
    }

    // Reuse newly vacated slots first. Retire the GPU resources of any unused
    // slots immediately, preserving only their integer IDs for future frames.
    // Arrays compare by identity. Image and sampler keys also include immutable settings.
    private sealed class Slots<T> where T : notnull
    {
        private Dictionary<T, int> _previous = new();
        private Dictionary<T, int> _current = new();
        private readonly List<int> _available = [];
        private int _free;
        private int _next;

        public void Keep(T data)
        {
            if (_previous.Remove(data, out int id)) _current.Add(data, id);
        }

        public void Recycle()
        {
            _free = _available.Count;
            _available.AddRange(_previous.Values);
            _previous.Clear();
        }

        public ReadOnlySpan<int> Retired => _free >= _available.Count
            ? [] : CollectionsMarshal.AsSpan(_available)[_free..];

        /// <summary>The slot of data kept for this frame, without claiming a new one.</summary>
        public bool Resident(T data, out int id) => _current.TryGetValue(data, out id);

        public bool NeedsUpload(T data, out int id)
        {
            if (_current.TryGetValue(data, out id))
                return false;
            if (_available.Count == 0)
                id = _next++;
            else
            {
                id = _available[^1];
                _available.RemoveAt(_available.Count - 1);
            }
            _current.Add(data, id);
            return true;
        }

        public void EndFrame()
        {
            (_current, _previous) = (_previous, _current);
        }
    }

    [JSImport("setTexture", "renderer")]
    private static partial void SetTexture(int pixels, int width, int height);

    [JSImport("setLocalLights", "renderer")]
    private static partial void SetLocalLights(int texels, int rows);

    [JSImport("setLocalLightStats", "renderer")]
    private static partial void SetLocalLightStats(int count, int visible, int assignments, int peak, int overflow,
        double buildMs);

    [JSImport("setEnvironment", "renderer")]
    private static partial void SetEnvironment(int pixels, int width, int height);

    [JSImport("setVertices", "renderer")]
    private static partial void SetVertices(int id, int data, int bytes, bool dynamicVertices, bool keepPrevious);

    [JSImport("setIndices", "renderer")]
    private static partial void SetIndices(int id, int data, int count);

    [JSImport("setInstances", "renderer")]
    private static partial void SetInstances(int id, int data, int count, bool keepPrevious);

    [JSImport("setUv1", "renderer")]
    private static partial void SetUv1(int id, int data, int bytes);

    [JSImport("setMaterialTexture", "renderer")]
    private static partial void SetMaterialTexture(int id, int pixels, int width, int height, bool srgb, bool mip);

    [JSImport("addMips", "renderer")]
    private static partial void AddMips(int id);

    [JSImport("setMaterialSampler", "renderer")]
    private static partial void SetMaterialSampler(int id, int wrapS, int wrapT, int min, int mag, int anisotropy);

    [JSImport("textureFormats", "renderer")]
    private static partial int TextureFormats();

    [JSImport("setPreparedTexture", "renderer")]
    private static partial void SetPreparedTexture(int id, int format, bool srgb, int data, int bytes, int width, int height);

    [JSImport("retireMaps", "renderer")]
    private static partial void RetireMaps(int uv, int uvCount, int images, int imageCount, int samplers, int samplerCount);

    [JSImport("setSurfaceShader", "renderer")]
    private static partial void SetSurfaceShader(int id, string source, string name);

    [JSImport("retireSurfaceShader", "renderer")]
    private static partial void RetireSurfaceShader(int id);

    [JSImport("setScreenShader", "renderer")]
    private static partial void SetScreenShader(int id, string source, string name);

    [JSImport("retireScreenShader", "renderer")]
    private static partial void RetireScreenShader(int id);

    [JSImport("setRenderTexture", "renderer")]
    private static partial void SetRenderTexture(int id, int width, int height);

    [JSImport("retireRenderTextures", "renderer")]
    private static partial void RetireRenderTextures(int ids, int count);

    [JSImport("retire", "renderer")]
    private static partial void Retire(int vertexIds, int vertexCount, int indexIds, int indexCount,
        int groupIds, int groupCount);

    [JSImport("submit", "renderer")]
    private static partial void Submit(int viewProjection, int clear, int draws, int count,
        int lighting, [JSMarshalAs<JSType.Number>] long stages, int tint, int materials, float exposure, int local, int tiles, int localShadowFaces,
        int mapBindings, int surfaces, int surfaceParameters, int cascades, int cascadeCount, int cascadeResolution,
        int localShadowsDropped, int lens, int views, int viewCount, int viewLights, int mainTexels, int mainRows,
        int refraction, int atmosphere, int bloom, int screens, int temporal, int previousInstances, int weather, int debug,
        int effects, int reflections);
}
