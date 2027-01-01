using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Stable IDs that traces and saved measurements name. Each consumes one nibble. New stages take
/// the next ID so older IDs stay unchanged. Execution order comes from the plan, not the ID.
/// </summary>
public enum FrameStage
{
    Shadow = 1, Opaque, Transparent, PostProcess, Hud,
    /// <summary>
    /// Camera depth prepass for hierarchical depth, contact shadows, ambient occlusion and
    /// reflections. The opaque pass continues on the same depth
    /// attachment. Plans whose depth readers all run later have no prepass: the opaque pass
    /// provides the camera depth.
    /// </summary>
    Depth,
    /// <summary>Camera views drawn into render textures and the faces of live reflections. Runs after the shadow maps, before the world.</summary>
    Views,
    /// <summary>Volumetric fog, smoke, light shafts and clouds over the world. Runs after transparent draws.</summary>
    Atmosphere,
    /// <summary>
    /// Screen-space motion of opaque surfaces since the previous frame, for temporal anti-aliasing
    /// and motion blur. Runs after the world. The post-process stage reads it.
    /// </summary>
    Motion,
    /// <summary>
    /// Screen-space ambient occlusion from the camera depth prepass, blurred and sampled by the
    /// opaque pass. Runs after the depth prepass, before the world.
    /// </summary>
    Occlusion,
    /// <summary>
    /// RenderPass.Accumulate batches added into the accumulation layer, tested against the camera
    /// depth. Runs after the transparent pass.
    /// </summary>
    Accumulate,
    /// <summary>
    /// The project resolve function over the world. Reads the accumulation layer and the camera depth.
    /// Runs after the accumulation, before the atmosphere.
    /// </summary>
    Resolve,
    /// <summary>
    /// What the renderer computes outside its passes: culling, the depth pyramid and skinning. Only GPU times name it.
    /// No plan contains it.
    /// </summary>
    Compute,
    /// <summary>
    /// Captured scenes of <see cref="Scene.Splats"/>: sorted, blended in a layer of their own and laid over the opaque
    /// world. Runs after the opaque pass, before transparent draws.
    /// </summary>
    Splats
}

/// <summary>Logical versions of frame data. Successive color versions can share an attachment.</summary>
[Flags]
public enum FrameResource
{
    None = 0, Geometry = 1, Atlas = 2, ShadowDepth = 4, WorldDepth = 8,
    OpaqueColor = 16, TransparentColor = 32, GradedColor = 64, HudColor = 128,
    /// <summary>
    /// Sampled single-sample camera depth, copied or resolved from the world depth attachment after
    /// the prepass, or after the opaque pass when the plan has no prepass.
    /// </summary>
    SceneDepth = 256,
    /// <summary>Render textures written by camera views and sampled by world materials.</summary>
    ViewColor = 512,
    /// <summary>World color after the atmosphere pass scattered and attenuated it.</summary>
    FoggedColor = 1024,
    /// <summary>Single-sample copy of the opaque world that transmissive materials sample behind them.</summary>
    RefractionColor = 2048,
    /// <summary>Per-pixel motion since the previous frame and depth of the nearest opaque surface.</summary>
    MotionVectors = 4096,
    /// <summary>Blurred ambient occlusion of the main camera, one value per pixel.</summary>
    AmbientOcclusion = 8192,
    /// <summary>Half-float RGBA sums that RenderPass.Accumulate batches added, one per pixel.</summary>
    AccumulationLayer = 16384,
    /// <summary>World color after the resolve function blended over it.</summary>
    ResolvedColor = 32768,
    /// <summary>World color with captured scenes over it, their layer and their depth in the world depth attachment.</summary>
    SplattedColor = 65536
}

public readonly record struct RenderNode(FrameStage Stage, FrameResource Reads, FrameResource Writes);

/// <summary>Immutable, ordered view of a compiled frame. Reuse across sizes and camera changes.</summary>
public sealed class RenderPlan
{
    private readonly FrameStage[] _stages;
    private readonly RenderNode[] _nodes;
    private readonly int _mask;

    internal RenderPlan(RenderNode[] ordered)
    {
        _nodes = ordered;
        _stages = new FrameStage[ordered.Length];
        for (int i = 0; i < ordered.Length; i++)
        {
            var stage = _stages[i] = ordered[i].Stage;
            _mask |= 1 << (int)stage;
            PackedStages |= (long)stage << (4 * i);
        }
    }

    public ReadOnlySpan<RenderNode> Nodes => _nodes;
    public ReadOnlySpan<FrameStage> Stages => _stages;
    /// <summary>Four bits per pass, first stage in the low bits, zero terminator.</summary>
    public long PackedStages { get; }
    public bool Has(FrameStage stage) => stage is >= FrameStage.Shadow and <= RenderGraph.LastStage
        && (_mask & (1 << (int)stage)) != 0;
    /// <summary>True when a stage of the plan writes the resource.</summary>
    public bool Produces(FrameResource resource)
    {
        foreach (var node in _nodes)
            if ((node.Writes & resource) != 0) return true;
        return false;
    }
}

/// <summary>Schedules GPU passes and exposes their dependencies to CPU-only tools.</summary>
public static class RenderGraph
{
    public const FrameStage LastStage = FrameStage.Splats;
    private const FrameResource Imports = FrameResource.Geometry | FrameResource.Atlas;
    private const FrameResource Outputs = FrameResource.ShadowDepth | FrameResource.WorldDepth |
        FrameResource.OpaqueColor | FrameResource.TransparentColor | FrameResource.GradedColor | FrameResource.HudColor |
        FrameResource.SceneDepth | FrameResource.ViewColor | FrameResource.FoggedColor |
        FrameResource.RefractionColor | FrameResource.MotionVectors | FrameResource.AmbientOcclusion |
        FrameResource.AccumulationLayer | FrameResource.ResolvedColor | FrameResource.SplattedColor;
    // Motion turns on the motion stage for temporal anti-aliasing or motion blur. Hi-Z, contact shadows,
    // occlusion and reflections read the camera depth before or during the opaque pass, so they add
    // the depth prepass. Fog, soft edges, depth of field and lens flares (Focus) and the accumulation and resolve stages read it afterwards.
    private const int Lit = 1, Alpha = 2, Post = 4, Hud = 8, Prepass = 16, Views = 32, Fog = 64, Refract = 128,
        Motion = 256, Focus = 512, Occlusion = 1024, Reflect = 2048, Soft = 4096,
        Accumulation = 8192, Splats = 16384;
    private const int EarlyDepth = Prepass | Occlusion | Reflect, LateDepth = Fog | Focus | Soft | Accumulation;
    // A game uses a handful of the possible plans, so each is built on first use. One key always gives one plan.
    private static readonly RenderPlan?[] Plans = new RenderPlan?[32768];

    /// <summary>
    /// True when the camera depth prepass holds every opaque surface rather than only shadow casters:
    /// with an atmosphere, so fog stops at the ground, with depth of field, so the focus blur sees every
    /// surface, with lens flares, with a resolve function, which reads the depth of every opaque surface, or with a
    /// drawable soft transparent batch.
    /// </summary>
    public static bool DepthCoversOpaque(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (SettingsCoverOpaque(scene)) return true;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if ((batch.SoftDistance > 0 || batch.Mesh.Shading?.Shader.ReadsSceneDepth == true)
                && (batch.Passes & RenderPass.Transparent) != 0 &&
                batch.Instances.Length != 0 && batch.Mesh.IndexCount != 0) return true;
        return false;
    }

    // Those reasons that do not come and go with a batch. Occlusion and reflections need every opaque surface too.
    internal static bool SettingsCoverOpaque(Scene scene) => scene.HierarchicalDepth || scene.Atmosphere != null
        || scene.DepthOfField != null || scene.LensFlares != null || scene.AmbientOcclusion != null || scene.Reflections != null || scene.Resolve != null;

    public static RenderPlan ForScene(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        int key = scene.Lighting.HasValue ? Lit : 0;
        if (!Light(scene.SunLight))
            throw new ArgumentOutOfRangeException(nameof(scene.SunLight), "Expected finite nonnegative sunlight.");
        if (!Light(scene.BakedLightTint))
            throw new ArgumentOutOfRangeException(nameof(scene.BakedLightTint), "Expected a finite nonnegative tint.");
        if (scene.LiveLight != null)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Live light requires Scene.Lighting.");
            if (scene.BakedLight != null) throw new ArgumentException("A scene draws with either Scene.LiveLight or Scene.BakedLight.");
        }
        bool tinted = scene.SunLight != Vector3.One || scene.BakedLight != null && scene.BakedLightTint != Vector3.One;
        if (!Light(scene.HazeAway))
            throw new ArgumentOutOfRangeException(nameof(scene.HazeAway), "Expected a finite nonnegative haze color.");
        if (!Light(scene.HazeGlow))
            throw new ArgumentOutOfRangeException(nameof(scene.HazeGlow), "Expected a finite nonnegative glow color.");
        bool hazed = scene.Lighting is { Haze.W: > 0 }
            && (scene.HazeAway != Scene.DefaultHazeAway || scene.HazeGlow != Scene.DefaultHazeGlow);
        ArgumentNullException.ThrowIfNull(scene.LocalLights);
        if (scene.LocalLights.Length > LocalLight.Limit)
            throw new ArgumentException($"A scene accepts at most {LocalLight.Limit} local lights.");
        int shadows = 0;
        foreach (ref readonly var light in scene.LocalLights.AsSpan())
            if (light.Shadows) shadows++;
        if (scene.LocalLights.Length != 0 && !scene.Lighting.HasValue)
            throw new ArgumentException("Local lights require Scene.Lighting.");
        bool dulled = false, extended = false, patterned = false;
        foreach (ref readonly var light in scene.LocalLights.AsSpan())
        {
            light.Validate();
            dulled |= light.Specular != 1;
            extended |= light.Extended;
            patterned |= light.Pattern != null;
        }
        if (scene.LocalShadowBudget < 0)
            throw new ArgumentOutOfRangeException(nameof(scene.LocalShadowBudget), "Expected a nonnegative shadow budget.");
        if (scene.LocalShadowSize is not (0 or 128 or 256 or 512))
            throw new ArgumentOutOfRangeException(nameof(scene.LocalShadowSize), "Expected 128, 256 or 512 pixels, or zero to follow the quality.");
        // Surfaces prepared for the fixed atlas of four rows find one light per row there and no others.
        bool pooled = shadows > LocalLightBuffer.MinRows ||
            shadows > 0 && scene.LocalShadowBudget > LocalLightBuffer.MinRows * LocalLightBuffer.Columns;
        if (scene.SunShadows is { } cascades)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Sun shadows require Scene.Lighting.");
            cascades.Validate();
            if (cascades.ContactLength > 0) key |= Prepass;
        }
        ArgumentNullException.ThrowIfNull(scene.Texture);
        if (scene.Texture.Feed != null)
            throw new ArgumentException("A render texture cannot be the scene atlas. Sample it through SurfaceMaps.");
        var views = scene.Views;
        if (views.Count != 0)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Camera views require Scene.Lighting.");
            if (views.Count > CameraView.Limit)
                throw new ArgumentException($"A scene accepts at most {CameraView.Limit} camera views.");
            for (int i = 0; i < views.Count; i++)
            {
                ArgumentNullException.ThrowIfNull(views[i]);
                views[i].Validate();
                for (int j = 0; j < i; j++)
                    if (ReferenceEquals(views[j].Target, views[i].Target))
                        throw new ArgumentException("Each render texture may be the target of one view per frame.");
            }
            key |= Views;
        }
        if (scene.Atmosphere is { } atmosphere)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("An atmosphere requires Scene.Lighting.");
            atmosphere.Validate();
            key |= Fog;
        }
        if (scene.Resolve is { } resolve)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("A resolve function requires Scene.Lighting.");
            ArgumentNullException.ThrowIfNull(resolve.Shader);
            key |= Accumulation;
        }
        if (scene.DrawsSplats)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Scene.Splats requires Scene.Lighting.");
            if (scene.Splats.Count > SplatInstance.Limit)
                throw new ArgumentException($"A scene accepts at most {SplatInstance.Limit} splat instances.");
            var view = scene.ViewProjection;
            if (view.M14 == 0 && view.M24 == 0 && view.M34 == 0)
                throw new ArgumentException("Scene.Splats needs a perspective camera.");
            foreach (var splats in scene.Splats) splats.Validate();
            key |= Splats;
        }
        if (scene.Weather is { } weather)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Weather requires Scene.Lighting.");
            weather.Validate();
        }
        if (scene.SmokeShadows is { } smoke)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Smoke shadows require Scene.Lighting.");
            smoke.Validate();
        }
        WindBuffer.Validate(scene);
        if (scene.Lens is { } lens)
        {
            lens.Validate();
            key |= Post;
        }
        if (scene.Environment is { } env)
        {
            if (!scene.Lighting.HasValue)
                throw new ArgumentException("Environment lighting requires Scene.Lighting.");
            ArgumentNullException.ThrowIfNull(env.Map);
            if (!float.IsFinite(env.Rotation) || !float.IsFinite(env.Intensity) || env.Intensity < 0)
                throw new ArgumentException("Expected finite environment rotation and nonnegative intensity.");
            if (!(env.Reflections >= 0 && env.Reflections <= 1))
                throw new ArgumentException("Expected environment reflections in [0, 1].");
        }
        bool hdr = scene.HdrExposure.HasValue;
        if (hdr)
        {
            if (scene.HdrExposure is not (>= -12 and <= 12))
                throw new ArgumentOutOfRangeException(nameof(scene.HdrExposure), "Expected exposure in [-12, 12] stops.");
            if (!scene.Lighting.HasValue) throw new ArgumentException("HDR requires Scene.Lighting.");
            key |= Post;
        }
        if (scene.Bloom is { } bloom)
        {
            if (!hdr) throw new ArgumentException("Bloom requires Scene.HdrExposure.");
            bloom.Validate();
        }
        if (scene.Temporal is { } temporal)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Temporal anti-aliasing requires Scene.Lighting.");
            temporal.Validate();
            key |= Motion | Post;
        }
        if (scene.AutoExposure is { } auto)
        {
            if (!hdr) throw new ArgumentException("Automatic exposure requires Scene.HdrExposure.");
            auto.Validate();
        }
        if (scene.FlowXdog is { } ink)
        {
            if (!hdr) throw new ArgumentException("Flow XDoG requires Scene.HdrExposure.");
            ink.Validate();
        }
        if (scene.Grading is { } grading)
        {
            if (!hdr) throw new ArgumentException("Color grading requires Scene.HdrExposure.");
            grading.Validate();
        }
        if (scene.DepthOfField is { } focus)
        {
            if (!hdr) throw new ArgumentException("Depth of field requires Scene.HdrExposure.");
            focus.Validate();
            key |= Focus;
        }
        if (scene.LensFlares is { } flares)
        {
            if (!hdr) throw new ArgumentException("Lens flares require Scene.HdrExposure.");
            if (!scene.Lighting.HasValue) throw new ArgumentException("Lens flares require Scene.Lighting.");
            flares.Validate();
            // They read the same depth, to see what covers a light.
            key |= Focus;
        }
        if (scene.MotionBlur is { } blur)
        {
            if (!hdr) throw new ArgumentException("Motion blur requires Scene.HdrExposure.");
            blur.Validate();
            key |= Motion;
        }
        if (scene.AmbientOcclusion is { } ao)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Ambient occlusion requires Scene.Lighting.");
            ao.Validate();
            key |= Occlusion;
        }
        if (scene.Reflections is { } ssr)
        {
            if (!scene.Lighting.HasValue) throw new ArgumentException("Screen-space reflections require Scene.Lighting.");
            ssr.Validate();
            // The post-process stage keeps the world of each frame for the next frame's reflections.
            key |= Reflect | Post;
        }
        ArgumentNullException.ThrowIfNull(scene.ReflectionProbes);
        if (scene.ReflectionProbes.Count != 0)
        {
            if (scene.Environment is not { } environment)
                throw new ArgumentException("Reflection probes require Scene.Environment.");
            if (scene.ReflectionProbes.Count > ReflectionProbe.Limit)
                throw new ArgumentException($"A scene accepts at most {ReflectionProbe.Limit} reflection probes.");
            foreach (var probe in scene.ReflectionProbes)
            {
                ArgumentNullException.ThrowIfNull(probe);
                probe.Validate(environment.Map);
            }
        }
        LiveReflection.Validate(scene);
        // Their cameras draw into images of their own before the world, like any other view.
        if (scene.LiveReflections.Count != 0) key |= Views;
        if (scene.PostTint is { } tint)
        {
            if (!(tint.X is >= 0 and <= 1 && tint.Y is >= 0 and <= 1 && tint.Z is >= 0 and <= 1))
                throw new ArgumentOutOfRangeException(nameof(scene.PostTint), "Expected finite RGB values in [0, 1].");
            key |= Post;
        }
        var checks = BatchChecks.Of(scene, tinted, extended, pooled, hazed, dulled, patterned);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Resident is { } page)
            {
                page.Validate(batch, scene);
                if (scene.HierarchicalDepth && scene.Lighting.HasValue && !page.Occluder && (batch.Passes & RenderPass.Color) != 0)
                    key |= Prepass;
                // Nothing in a page changes. One that passed adds no other stage, as it holds opaque world geometry only.
                if (page.Passed == checks) continue;
                page.Passed = default;
            }
            ValidateMask(batch.Passes);
            if ((uint)batch.Mesh.Surface > (uint)Surface.Sky)
                throw new ArgumentException($"Unknown surface {batch.Mesh.Surface}.");
            batch.Mesh.Maps?.Validate(batch, scene);
            if (batch.Mesh.HasMaterial)
            {
                // An unlit function may draw the sky. The check below names what it requires.
                bool shadedSky = batch.Mesh is { Surface: Surface.Sky, Shading: not null };
                if (batch.Mesh.Surface != Surface.Standard && !shadedSky || (batch.Passes & RenderPass.Overlay) != 0)
                    throw new ArgumentException("A PBR material requires standard world geometry.");
                if (!scene.Lighting.HasValue && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                    throw new ArgumentException("A PBR world draw requires Scene.Lighting.");
                batch.Mesh.ValidateFactors(scene.Texture);
                if (batch.Mesh is { Shading: { } shading, Maps: not null } && !shading.Shader.HasMappedVariant)
                    throw new ArgumentException(shading.Shader.Textures.Count > 0
                        ? $"Surface '{shading.Shader.Name}' declares textures, so it draws without SurfaceMaps. Bind its own textures instead."
                        : $"Surface '{shading.Shader.Name}' was prepared before surface " +
                        "shaders could read SurfaceMaps. Run mantis prepare with the current SDK.");
                if (batch.Mesh.Shading is { Shader.ReadsTranslucency: false } opaque && opaque.Factors.Translucency != default)
                    throw new ArgumentException($"Surface '{opaque.Shader.Name}' was prepared before surface shaders could read " +
                        "PbrMaterial.Translucency. Run mantis prepare with the current SDK.");
                if (batch.Mesh.Shading is { Shader.ReadsHairAndSkin: false } hard && (hard.Factors.Scatter != default || hard.Factors.Hair != null))
                    throw new ArgumentException($"Surface '{hard.Shader.Name}' was prepared before surface shaders could read " +
                        "PbrMaterial.Scatter and Hair. Run mantis prepare with the current SDK.");
                if (batch.Mesh.Shading is { Shader.ReadsClearCoat: false, Factors.ClearCoat: > 0 } bare)
                    throw new ArgumentException($"Surface '{bare.Shader.Name}' was prepared before surface shaders could read " +
                        "PbrMaterial.ClearCoat. Run mantis prepare with the current SDK.");
            }
            batch.Lightmap?.Validate(batch);
            if ((batch.Layers & ~LocalLight.AllLayers) != 0)
                throw new ArgumentException("Expected Batch.Layers in bits 0 to 15.");
            if (batch.Mesh.Impostor != null && (batch.Passes & ~RenderPass.Color) != 0)
                throw new ArgumentException("An impostor's card draws only in RenderPass.Color. Cast its shadow with Impostor.Shadow.");
            if ((scene.BakedLight != null || scene.LiveLight != null) && batch.Mesh.Shading is { Shader: { Unlit: false } lit } && scene.Lighting.HasValue
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 && !lit.ReadsBakedLight)
                throw new ArgumentException($"Surface '{lit.Name}' was prepared before surface shaders could read " +
                    "Scene.BakedLight and Scene.LiveLight. Run mantis prepare with the current SDK.");
            if (tinted && batch.Mesh.Shading is { Shader: { Unlit: false } colored } && scene.Lighting.HasValue
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 && !colored.ReadsSunLight)
                throw new ArgumentException($"Surface '{colored.Name}' was prepared before surface shaders could read " +
                    "Scene.SunLight. Run mantis prepare with the current SDK.");
            if (extended && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsLightLayers: false } unlayered }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{unlayered.Name}' was prepared before local lights could have layers, a " +
                    "falloff or an area. Run mantis prepare with the current SDK.");
            if (patterned && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsLampPatterns: false } plain }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{plain.Name}' was prepared before surface shaders could read " +
                    "LocalLight.Pattern. Run mantis prepare with the current SDK.");
            if (pooled && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsShadowPool: false } fixedAtlas }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{fixedAtlas.Name}' was prepared before more than four local " +
                    "lights could ask for shadows. Run mantis prepare with the current SDK.");
            if (scene.Weather?.Map != null && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsRainMap: false } sheltered }
                && scene.Lighting.HasValue && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{sheltered.Name}' was prepared before surface shaders could read " +
                    "Weather.Map. Run mantis prepare with the current SDK.");
            if (scene.LiveReflections.Count != 0 && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsLiveReflections: false } dull }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{dull.Name}' was prepared before surface shaders could read " +
                    "Scene.LiveReflections. Run mantis prepare with the current SDK.");
            if (scene.SmokeShadows != null && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsSmoke: false } clear }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{clear.Name}' was prepared before surface shaders could read " +
                    "Scene.SmokeShadows. Run mantis prepare with the current SDK.");
            if (scene.Atmosphere?.Clouds is { Shadow: > 0, Coverage: > 0 } && batch.Mesh.Shading is { Shader: { Unlit: false, ReadsCloudMap: false } flat }
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
                throw new ArgumentException($"Surface '{flat.Name}' was prepared before clouds had a shape and cannot show " +
                    "their shadows. Run mantis prepare with the current SDK.");
            if ((hazed || dulled) && batch.Mesh.Shading is { Shader.ReadsHazeColors: false } fixedLook
                && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0)
            {
                var (shader, state) = (fixedLook.Shader, fixedLook.State);
                if (hazed && (!shader.Unlit || state.Fog))
                    throw new ArgumentException($"Surface '{shader.Name}' was prepared before surface shaders could read " +
                        "Scene.HazeAway and Scene.HazeGlow. Run mantis prepare with the current SDK.");
                if (dulled && !shader.Unlit)
                    throw new ArgumentException($"Surface '{shader.Name}' was prepared before surface shaders could read " +
                        "LocalLight.Specular. Run mantis prepare with the current SDK.");
            }
            if (batch.Data is { } data && data.Length != batch.Instances.Length)
                throw new ArgumentException($"Batch.Data holds {data.Length} entries for {batch.Instances.Length} instances.");
            if (batch.Mesh is { Surface: Surface.Sky, Shading: { } sky } && (!sky.Shader.Unlit || batch.Mesh.Maps != null))
                throw new ArgumentException($"A shaded Surface.Sky mesh needs an unlit function without SurfaceMaps. " +
                    $"Surface '{sky.Shader.Name}' is {(sky.Shader.Unlit ? "mapped" : "lit")}.");
            bool accumulate = batch.Passes == RenderPass.Accumulate;
            if (accumulate)
            {
                if (scene.Resolve == null && !scene.Debugged)
                    throw new ArgumentException("RenderPass.Accumulate requires Scene.Resolve to read the layer.");
                if (batch.Mesh.Maps != null)
                    throw new ArgumentException("An accumulation draw takes plain vertices. Remove SurfaceMaps.");
                // Only a surface's vertex function runs there: it moves the vertex and sets the value it adds.
                if (batch.Mesh.Shading is { } moved && moved.Shader.Vertex == null)
                    throw new ArgumentException($"An accumulation draw runs only a vertex function, and surface " +
                        $"'{moved.Shader.Name}' has none. Remove Shading or give the surface a vertex function.");
            }
            if (batch.SoftDistance != 0)
            {
                if (!(batch.SoftDistance is > 0 and <= Batch.MaxSoftDistance))
                    throw new ArgumentOutOfRangeException(nameof(batch.SoftDistance),
                        $"Expected a soft distance in (0, {Batch.MaxSoftDistance}] world units.");
                if ((batch.Passes & RenderPass.Transparent) == 0 && !accumulate)
                    throw new ArgumentException("A soft distance requires RenderPass.Transparent or RenderPass.Accumulate.");
                if (!scene.Lighting.HasValue)
                    throw new ArgumentException("A soft transparent draw requires Scene.Lighting.");
            }
            if (batch.Instances.Length == 0 || batch.Mesh.IndexCount == 0) continue;
            // Soft edges compare against the camera depth of every opaque surface.
            if (batch.SoftDistance > 0) key |= Soft;
            // Functions that read the camera depth or the opaque world do so in the transparent pass.
            if (scene.Lighting.HasValue && (batch.Passes & RenderPass.Transparent) != 0 && batch.Mesh.Shading is { } reader)
            {
                if (reader.Shader.ReadsSceneDepth) key |= Soft;
                if (reader.Shader.ReadsSceneColor) key |= Refract | Post;
            }
            if (accumulate) continue;
            if (hdr && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 &&
                !batch.Mesh.HasMaterial)
                throw new ArgumentException("HDR world draws require PBR materials. Legacy surfaces output display colors."
                    + (batch.Mesh.Source is { } source ? $" The mesh of '{source.Asset}' has none. A model in the manifest's scenes section keeps its materials, and so does a rig with \"materials\": true." : ""));
            if ((batch.Passes & RenderPass.Transparent) != 0)
            {
                key |= Alpha;
                // Refraction samples a copy of the offscreen world, which the post pass presents.
                if (batch.Mesh.Maps is { Transmits: true }) key |= Refract | Post;
            }
            if ((batch.Passes & RenderPass.Overlay) != 0) key |= Hud;
            if (batch.Resident != null) batch.Resident.Passed = checks;
        }
        return Volatile.Read(ref Plans[key]) ?? AddPlan(key);

        static bool Light(Vector3 c) => c.X is >= 0 and <= 65504 && c.Y is >= 0 and <= 65504 && c.Z is >= 0 and <= 65504;
    }

    // All that the checks of a page of a ResidentScene read from the scene. A new check that reads more has to add it here.
    // Uses is never zero, so the default stands for a page that has not passed.
    internal readonly record struct BatchChecks(int Uses, int AtlasWidth, int AtlasHeight)
    {
        public static BatchChecks Of(Scene scene, params ReadOnlySpan<bool> more)
        {
            int uses = 1;
            void Add(bool used) => uses = uses << 1 | (used ? 1 : 0);
            Add(scene.Lighting.HasValue);
            Add(scene.HdrExposure.HasValue);
            Add(scene.BakedLight != null || scene.LiveLight != null);
            Add(scene.Weather?.Map != null);
            Add(scene.LiveReflections.Count != 0);
            Add(scene.SmokeShadows != null);
            Add(scene.Atmosphere?.Clouds is { Shadow: > 0, Coverage: > 0 });
            foreach (bool used in more) Add(used);
            return new(uses, scene.Texture.Width, scene.Texture.Height);
        }
    }

    private static RenderPlan AddPlan(int key)
    {
        var plan = Build(key);
        return Interlocked.CompareExchange(ref Plans[key], plan, null) ?? plan;
    }

    internal static void ValidateMask(RenderPass mask)
    {
        if ((mask & ~(RenderPass.Both | RenderPass.Overlay | RenderPass.Transparent | RenderPass.Accumulate)) != 0 ||
            (mask & RenderPass.Transparent) != 0 && (mask & (RenderPass.Color | RenderPass.Overlay)) != 0)
            throw new ArgumentException($"Invalid render passes {mask}. Transparent can only combine with Shadow.");
        if ((mask & RenderPass.Accumulate) != 0 && mask != RenderPass.Accumulate)
            throw new ArgumentException($"Invalid render passes {mask}. Accumulate combines with no other pass.");
    }

    private static RenderPlan Build(int key)
    {
        var nodes = new List<RenderNode>(10);
        var world = Imports;
        if ((key & Lit) != 0)
        {
            nodes.Add(new(FrameStage.Shadow, Imports, FrameResource.ShadowDepth));
            world |= FrameResource.ShadowDepth;
        }
        if ((key & Views) != 0)
        {
            nodes.Add(new(FrameStage.Views, world, FrameResource.ViewColor));
            world |= FrameResource.ViewColor;
        }
        bool prepass = (key & EarlyDepth) != 0;
        if (prepass)
        {
            nodes.Add(new(FrameStage.Depth, Imports, FrameResource.SceneDepth));
            world |= FrameResource.SceneDepth;
        }
        // Only the opaque pass darkens indirect light. Glass and views keep their own ambient term.
        var occlusion = FrameResource.None;
        if ((key & Occlusion) != 0)
        {
            nodes.Add(new(FrameStage.Occlusion, FrameResource.SceneDepth, FrameResource.AmbientOcclusion));
            occlusion = FrameResource.AmbientOcclusion;
        }
        var color = FrameResource.OpaqueColor;
        // Plans without transparent draws never copy the opaque world.
        var copy = (key & (Refract | Alpha)) == (Refract | Alpha) ? FrameResource.RefractionColor : FrameResource.None;
        // Without a prepass, later depth readers sample a copy of the opaque pass's own depth.
        var opaqueDepth = !prepass && (key & LateDepth) != 0 ? FrameResource.SceneDepth : FrameResource.None;
        // Captured scenes belong to the world behind glass and to the depth that later passes read.
        bool splats = (key & Splats) != 0;
        var after = copy | opaqueDepth;
        nodes.Add(new(FrameStage.Opaque, world | occlusion, color | FrameResource.WorldDepth | (splats ? 0 : after)));
        if (splats)
        {
            nodes.Add(new(FrameStage.Splats, Imports | color | FrameResource.WorldDepth, FrameResource.SplattedColor | after));
            color = FrameResource.SplattedColor;
        }
        world |= opaqueDepth;
        if ((key & Alpha) != 0)
        {
            nodes.Add(new(FrameStage.Transparent, world | color | FrameResource.WorldDepth | copy, FrameResource.TransparentColor));
            color = FrameResource.TransparentColor;
        }
        if ((key & Accumulation) != 0)
        {
            nodes.Add(new(FrameStage.Accumulate, Imports | FrameResource.SceneDepth, FrameResource.AccumulationLayer));
            nodes.Add(new(FrameStage.Resolve, world | color | FrameResource.AccumulationLayer, FrameResource.ResolvedColor));
            color = FrameResource.ResolvedColor;
        }
        if ((key & Fog) != 0)
        {
            nodes.Add(new(FrameStage.Atmosphere, world | color, FrameResource.FoggedColor));
            color = FrameResource.FoggedColor;
        }
        var motion = FrameResource.None;
        if ((key & Motion) != 0)
        {
            nodes.Add(new(FrameStage.Motion, Imports | (splats ? FrameResource.SplattedColor : 0), FrameResource.MotionVectors));
            motion = FrameResource.MotionVectors;
        }
        if ((key & Post) != 0)
        {
            // Depth of field reads the camera depth prepass.
            var depth = (key & Focus) != 0 ? FrameResource.SceneDepth : FrameResource.None;
            nodes.Add(new(FrameStage.PostProcess, color | motion | depth, FrameResource.GradedColor));
            color = FrameResource.GradedColor;
        }
        if ((key & Hud) != 0)
            nodes.Add(new(FrameStage.Hud, Imports | color, FrameResource.HudColor));
        return Compile(nodes.ToArray());
    }

    /// <summary>Validate single producers and schedule ready passes in declaration order.</summary>
    public static RenderPlan Compile(params RenderNode[] nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);
        // Every stage but Compute.
        const int most = (int)LastStage - 1;
        if (nodes.Length is 0 or > most) throw new ArgumentException($"Expected one to {most} render passes.");
        int declared = 0;
        var available = Imports;
        var produced = FrameResource.None;
        foreach (var node in nodes)
        {
            if (node.Stage is < FrameStage.Shadow or > LastStage or FrameStage.Compute)
                throw new ArgumentException($"Unknown frame stage {node.Stage}.");
            int bit = 1 << (int)node.Stage;
            if ((declared & bit) != 0) throw new ArgumentException($"Duplicate stage {node.Stage}.");
            declared |= bit;
            if ((node.Reads & ~(Imports | Outputs)) != 0 || node.Writes == 0 || (node.Writes & ~Outputs) != 0)
                throw new ArgumentException($"Invalid resources for {node.Stage}.");
            if ((node.Writes & produced) != 0)
                throw new ArgumentException($"Duplicate producer for {node.Writes & produced}.");
            produced |= node.Writes;
        }
        foreach (var node in nodes)
        {
            var missing = node.Reads & ~(Imports | produced);
            if (missing != 0) throw new ArgumentException($"Missing inputs for {node.Stage}: {missing}.");
        }

        var ordered = new RenderNode[nodes.Length];
        for (int i = 0; i < ordered.Length; i++)
        {
            int selected = -1;
            for (int j = 0; j < nodes.Length; j++)
            {
                if ((declared & (1 << (int)nodes[j].Stage)) == 0 || (nodes[j].Reads & ~available) != 0)
                    continue;
                selected = j;
                break;
            }
            if (selected < 0)
            {
                var blocked = nodes.First(n => (n.Writes & ~available) != 0);
                throw new ArgumentException($"Dependency cycle at {blocked.Stage} waiting for {blocked.Reads & ~available}.");
            }
            var next = ordered[i] = nodes[selected];
            available |= next.Writes;
            declared &= ~(1 << (int)next.Stage);
        }
        return new RenderPlan(ordered);
    }
}
