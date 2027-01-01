using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>Requested rendering preset. Auto retains the driver's existing defaults.</summary>
    public string Quality { get; }
    /// <summary>Shadow map edge length in pixels. Only allocated for lit scenes.</summary>
    public int ShadowSize => Quality == "review" ? 1024 : 2048;
    /// <summary>Actual sample count for lit color passes after device capability checks.</summary>
    public int LitSamples { get; private set; } = 1;
    private nint _shadowMap, _shadowPipeline, _litPipeline, _multisampleColor, _multisampleDepth;

    /// <summary>
    /// Request multisampling on lit color passes. Shadow maps and unlit scenes remain single-sampled. The auto preset's
    /// own choice leaves out scenes with <see cref="Scene.Temporal"/>, which smooth their edges already. Setting this,
    /// the cinematic preset or MANTIS_MSAA decides for every scene. A change between frames, such as from a settings
    /// screen, takes effect with the next lit scene. The first one after it may compile shaders.
    /// </summary>
    public bool AntialiasLitScenes
    {
        get => _antialias;
        set => (_antialias, _antialiasFixed) = (value, true);
    }
    private bool _antialias, _antialiasFixed;
    // What the last lit scene got.
    private bool _multisample;

    // Before anything of the frame depends on the sample count. An unlit scene leaves the choice alone, and both sets of
    // programs stay in the pool, so a scene that switches back compiles nothing.
    private void ChooseSamples(Scene scene)
    {
        if (!scene.Lighting.HasValue) return;
        bool wanted = _antialias && (_antialiasFixed || !scene.Temporal.HasValue);
        if (wanted == _multisample) return;
        _multisample = wanted;
        if (_litPipeline != 0) ReleaseLitColor();
    }

    // A software rasterizer may spend several times longer on multisampled frames. MANTIS_MSAA=auto makes the choice
    // hardware gets there too, for tests.
    private static bool DefaultMultisampling(string driver) =>
        Environment.GetEnvironmentVariable("MANTIS_MSAA") switch
        {
            "1" or "auto" => true,
            "0" => false,
            _ => !SoftwareDriver(driver)
        };

    internal static bool SoftwareDriver(string driver) =>
        driver.Contains("llvmpipe", StringComparison.OrdinalIgnoreCase)
        || driver.Contains("lavapipe", StringComparison.OrdinalIgnoreCase)
        || driver.Contains("softpipe", StringComparison.OrdinalIgnoreCase)
        || driver.Contains("SwiftShader", StringComparison.OrdinalIgnoreCase);

    // The first lit frame creates the depth map and both programs. A 2D game
    // with no Lighting never compiles them or allocates the shadow texture.
    private void EnsureLighting()
    {
        if (_litPipeline != 0) return;
        if (_shadowMap == 0) AllocateSunMap();
        if (_shadowPipeline == 0) _shadowPipeline = CreatePipeline("shadow", 0, depthOnly: true);
        if (_multisample && _debug == DebugView.None)
        {
            if (_sampleCap >= 4 && TryMultisample(GPUSampleCount.SampleCount4)) return;
            if (_sampleCap >= 2 && TryMultisample(GPUSampleCount.SampleCount2)) return;
        }
        _litPipeline = CreatePipeline("lit", LitSamplers);
    }

    private bool TryMultisample(GPUSampleCount samples)
    {
        if (!GPUTextureSupportsSampleCount(_device, _worldFormat, samples) ||
            !GPUTextureSupportsSampleCount(_device, Depth, samples)) return false;
        try
        {
            _multisampleColor = Target(RenderWidth, RenderHeight, _worldFormat, GPUTextureUsageFlags.ColorTarget, samples);
            // Sampled when the camera depth is resolved from it.
            _multisampleDepth = Target(RenderWidth, RenderHeight, Depth,
                GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler, samples);
            _litPipeline = CreatePipeline("lit", LitSamplers, samples: samples);
            LitSamples = samples == GPUSampleCount.SampleCount4 ? 4 : 2;
            return true;
        }
        catch (InvalidOperationException)
        {
            // A supported format can still exceed memory at the requested resolution.
            ReleaseMultisample();
            return false;
        }
    }

    private void ReleaseMultisample()
    {
        if (_multisampleDepth != 0) ReleaseTarget(_multisampleDepth);
        if (_multisampleColor != 0) ReleaseTarget(_multisampleColor);
        _multisampleDepth = _multisampleColor = 0;
        LitSamples = 1;
    }

    // Atlas, sun depth, local depth, environment, light data, scene depth, ambient occlusion,
    // reflection history and previous depth. Mapped materials insert four maps before the scene
    // depth and the refraction copy after it.
    private const uint LitSamplers = 9, MappedSamplers = 14;

    // "camera" separates the camera's depth, which is reversed, from the depth maps of lights.
    private nint CreatePipeline(string program, uint samplers, bool depthOnly = false,
        GPUSampleCount samples = GPUSampleCount.SampleCount1, bool transparent = false, bool post = false,
        SurfaceShader? surface = null, GPUTextureFormat? format = null, bool fog = false, ScreenShader? screen = null,
        string? vertexCode = null, GPUCullMode cull = GPUCullMode.None, MaterialState? material = null, bool camera = false)
    {
        camera |= !depthOnly;
        var output = format ?? (program is "lit" or "mapped" or "custom" or "impostor" ? _worldFormat : Rgba);
        var key = new ProgramKey(program, samples, depthOnly ? default : output, (object?)surface ?? screen, vertexCode,
            transparent, cull, material, depthOnly, _debug == DebugView.Overdraw, samplers, post, fog, camera);
        return Pooled(key, () => BuildPipeline(program, samplers, depthOnly, samples, transparent, post, surface,
            output, fog, screen, vertexCode, cull, default, material, camera));
    }

    // Compile a general program or one of its specialized copies, which belong to it and are kept with it.
    private nint BuildPipeline(string program, uint samplers, bool depthOnly, GPUSampleCount samples, bool transparent,
        bool post, SurfaceShader? surface, GPUTextureFormat format, bool fog, ScreenShader? screen,
        string? vertexCode, GPUCullMode cull, ShaderVariant variant, MaterialState? material, bool camera)
    {
        bool cut = variant.Cut != CutDraw.None;
        if (variant.Cut == CutDraw.BesideMotion) (samples, format) = (GPUSampleCount.SampleCount1, FloatColor);
        // A project vertex function replaces the engine's vertex stage and reads its parameters too. A shaded
        // mapped mesh without one uses the engine's mapped stage that also passes the instance data.
        bool shaded = surface != null && !depthOnly;
        // Prepared materials without their own vertex program need the matching engine
        // interface. Older fragments receive the draw constants through flat varyings.
        string vertexName = program switch { "clouds" => "fog", "flowxdog" => "post", _ => program };
        if (shaded && vertexCode == null)
        {
            bool mappedSurface = program == "mapped";
            vertexName = (mappedSurface ? surface!.MappedTakesDraw : surface!.TakesDraw) ? "custom" : "legacy";
            if (mappedSurface) vertexName += "mapped";
        }
        if (variant.Lightmap) vertexName += "baked";
        var onlyDissolve = new ShaderVariant { Dissolve = variant.Dissolve };
        var vertex = vertexCode == null ? Shader($"{vertexName}.vert", GPUShaderStage.Vertex, variant: onlyDissolve)
            : VertexFunction(vertexCode, variant.Dissolve);
        nint fragment = 0;
        try
        {
            fragment = screen != null ? ScreenFragment(screen)
                : surface == null ? Shader($"{program}.frag", GPUShaderStage.Fragment, samplers, variant: variant)
                : SurfaceFragment(surface, samplers, program == "mapped", variant);
            bool mapped = program is "mapped" or "cutout";
            // A shader material may choose its own blend and depth state. The default keeps the pass's.
            var pass = transparent ? RenderPass.Transparent : RenderPass.Color;
            var blend = material?.BlendIn(pass);
            bool depthTest = cut || !post && (material?.DepthTest ?? true);
            bool depthWrite = cut || !post && !variant.KeepsDepth && (material?.WritesDepth(pass) ?? !transparent);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(program, surface?.Name ?? screen?.Name, samples, depthOnly ? null : format,
                    transparent, cull, FeatureNames(variant)),
                // The default sampler layout cannot serve a draw that binds depth or light data.
                // Build with the actual bindings. Keep the eager MSAA probe in TryMultisample.
                AtFirstDraw = variant != default || program is "fog" or "clouds" or "ssao"
                    || samples == GPUSampleCount.SampleCount1 && program is "lit" or "mapped" or "custom" or "impostor",
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new()
                {
                    CullMode = cull, EnableDepthClip = true,
                    FrontFace = mapped ? GPUFrontFace.CounterClockwise : default
                },
                MultisampleState = new() { SampleCount = samples },
                DepthStencilState = new()
                {
                    EnableDepthTest = depthTest,
                    EnableDepthWrite = depthWrite,
                    CompareOp = camera ? GPUCompareOp.GreaterOrEqual : GPUCompareOp.LessOrEqual
                },
                TargetInfo = new() { HasDepthStencilTarget = !post, DepthStencilFormat = post ? default : Depth },
                FirstLayout = post || program == "scene" ? default : WorldLayout
            };
            GPUVertexBufferDescription[] buffers = post ? [] :
            [
                new() { Slot = 0, Pitch = (uint)Unsafe.SizeOf<Vertex>(), InputRate = GPUVertexInputRate.Vertex },
                new() { Slot = 1, Pitch = (uint)Unsafe.SizeOf<Instance>(), InputRate = GPUVertexInputRate.Instance }
            ];
            GPUVertexAttribute[] attributes = post ? [] :
            [
                Attribute(0, 0, 0, GPUVertexElementFormat.Float3),
                Attribute(1, 0, 12, GPUVertexElementFormat.Float3),
                Attribute(2, 0, 24), Attribute(3, 0, 40, GPUVertexElementFormat.Float2),
                Attribute(4, 1, 0), Attribute(5, 1, 16), Attribute(6, 1, 32), Attribute(7, 1, 48),
                Attribute(8, 1, 64)
            ];
            if (mapped)
            {
                buffers = [.. buffers, new() { Slot = 2, Pitch = 8, InputRate = GPUVertexInputRate.Vertex }];
                attributes = [.. attributes, Attribute(9, 2, 0, GPUVertexElementFormat.Float2)];
            }
            if (shaded)
            {
                // Batch.Data, one vec4 per instance after the other vertex buffers.
                uint slot = mapped ? 3u : 2u;
                buffers = [.. buffers, new() { Slot = slot, Pitch = 16, InputRate = GPUVertexInputRate.Instance }];
                attributes = [.. attributes, Attribute(10, slot, 0)];
            }
            if (variant.Lightmap)
            {
                // BatchLightmap: coordinates per vertex, then the first chart of each instance.
                uint slot = (uint)buffers.Length;
                buffers =
                [
                    .. buffers, new() { Slot = slot, Pitch = 12, InputRate = GPUVertexInputRate.Vertex },
                    new() { Slot = slot + 1, Pitch = 16, InputRate = GPUVertexInputRate.Instance }
                ];
                attributes =
                [
                    .. attributes, Attribute(11, slot, 0, GPUVertexElementFormat.Float3),
                    Attribute(12, slot + 1, 0, GPUVertexElementFormat.Float2)
                ];
            }
            var target = new GPUColorTargetDescription
            {
                Format = format,
                // Fog adds scattered light and keeps alpha times the transmittance of the world behind it.
                BlendState = _debug == DebugView.Overdraw && !post && program is "lit" or "mapped" or "custom" or "impostor"
                    ? DebugBlend() : blend is { } chosen ? MaterialBlendState(chosen) : new()
                {
                    EnableBlend = !post || fog,
                    SrcColorBlendFactor = fog ? GPUBlendFactor.One : GPUBlendFactor.SrcAlpha,
                    DstColorBlendFactor = fog ? GPUBlendFactor.SrcAlpha : GPUBlendFactor.OneMinusSrcAlpha,
                    SrcAlphaBlendFactor = fog ? GPUBlendFactor.Zero : GPUBlendFactor.One,
                    DstAlphaBlendFactor = fog ? GPUBlendFactor.One : GPUBlendFactor.OneMinusSrcAlpha,
                    ColorBlendOp = GPUBlendOp.Add,
                    AlphaBlendOp = GPUBlendOp.Add
                }
            };
            if (cut) target.BlendState = new() { EnableColorWriteMask = true };
            ReadOnlySpan<GPUColorTargetDescription> targets = depthOnly || variant.Cut == CutDraw.Depth ? [] : [target];
            nint pipeline = Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
            if (variant == default && screen == null &&
                program is "scene" or "lit" or "mapped" or "custom" or "impostor" or "fog" or "shadow" or "cutout" or "impostordepth")
                RegisterSpecializable(pipeline, features => BuildPipeline(program, samplers, depthOnly, samples,
                    transparent, post, surface, format, fog, screen, vertexCode, cull, features, material, camera),
                    program == "mapped" || program == "custom" && surface!.CutsOut);
            return pipeline;
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // Add keeps the destination alpha. Premultiplied and Mix cover it like ordinary alpha blending.
    private static GPUColorTargetBlendState MaterialBlendState(MaterialBlend blend) => blend switch
    {
        MaterialBlend.Opaque => new() { EnableBlend = false },
        MaterialBlend.Add => new()
        {
            EnableBlend = true,
            SrcColorBlendFactor = GPUBlendFactor.SrcAlpha, DstColorBlendFactor = GPUBlendFactor.One,
            SrcAlphaBlendFactor = GPUBlendFactor.Zero, DstAlphaBlendFactor = GPUBlendFactor.One,
            ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
        },
        _ => new()
        {
            EnableBlend = true,
            SrcColorBlendFactor = blend == MaterialBlend.Premultiplied ? GPUBlendFactor.One : GPUBlendFactor.SrcAlpha,
            DstColorBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
            SrcAlphaBlendFactor = GPUBlendFactor.One, DstAlphaBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
            ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
        }
    };

    private static GPUVertexAttribute Attribute(uint location, uint slot, uint offset,
        GPUVertexElementFormat format = GPUVertexElementFormat.Float4) =>
        new() { Location = location, BufferSlot = slot, Offset = offset, Format = format };

    private nint Shader(string name, GPUShaderStage stage, uint samplers = 0, uint multisampled = 0,
        ShaderVariant variant = default)
    {
        string resource = $"Mantis.Graphics.Shaders.{name}.wgsl";
        using var stream = typeof(GpuHost).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing shader {resource}");
        byte[] code = new byte[stream.Length];
        stream.ReadExactly(code);
        if (variant != default) code = SpecializeShader(code, variant.Unused, variant.LayeredSun);
        // Cards of whole models keep their level, which their depth reads as well.
        if (variant.Sharp && stage == GPUShaderStage.Fragment && name != "impostor.frag") code = SharpenTextures(code);
        if (variant.Dissolve) code = DissolveShader(code, stage);
        if (name is "impostor.frag" or "impostordepth.frag" or "impostormotion.frag" && GPUEarlyDepth(_device)) code = EarlyDepth(code);
        uint uniforms = name switch
        {
            "fog.vert" or "fill.vert" => 0,
            "depth.vert" or "depth.frag" or "neardepth.frag" or "neardepthcopy.frag" => 0,
            "fog.frag" => 2,
            "clouds.frag" => 1,
            "ssao.frag" => 1,
            "effects.frag" or "flowxdog.frag" => 1,
            "lit.frag" or "mapped.frag" or "impostor.frag" => 1,
            // The draw, an unused slot and the wind.
            "impostor.vert" or "impostordepth.vert" or "impostormotion.vert" => 3,
            _ => stage == GPUShaderStage.Vertex ? 1u : 0
        };
        // The noise of the clouds.
        uint volumes = name switch { "clouds.frag" => 1u << 1, "fog.frag" => 1u << 6, _ => 0 };
        // A scene that draws only specialized variants has no cache entry for the general
        // fragment program. Defer its module too, so a warm cache needs no compilation.
        bool defer = name == "fog.frag" || variant == default && name is "lit.frag" or "mapped.frag" or "impostor.frag";
        return Shader(code, stage, samplers, uniforms, multisampled, volumes, variant.DepthArraySlots, atFirstUse: defer);
    }

    // The program never writes a depth nearer than its triangle has, and nearer depths are larger. With this promise the
    // GPU can test the triangle before it runs the program, as it does for programs that write no depth.
    internal static byte[] EarlyDepth(byte[] code)
    {
        var entry = "@fragment"u8;
        int at = code.AsSpan().LastIndexOf(entry);
        if (at < 0) throw new InvalidOperationException("Expected a fragment program.");
        return [.. code.AsSpan(0, at), .. "@early_depth_test(less_equal) "u8, .. code.AsSpan(at)];
    }

    // A prepared surface reads the local lights and its own parameter block.
    private nint SurfaceFragment(SurfaceShader surface, uint samplers, bool mapped, ShaderVariant variant)
    {
        byte[] code = (mapped ? surface.MappedProgram! : surface.Program).Utf8();
        if (variant != default) code = SpecializeShader(code, variant.Unused, variant.LayeredSun);
        if (variant.Sharp) code = SharpenTextures(code);
        if (variant.Dissolve) code = DissolveShader(code, GPUShaderStage.Fragment);
        if (variant.Cut != CutDraw.None) code = CutShader(code);
        // A function's 3D textures fill some of slots 10 to 13.
        uint volumes = 0;
        for (int i = 0; i < surface.Textures.Count; i++)
            if (surface.Textures[i].Kind == MaterialTextureKind.Volume) volumes |= 1u << (10 + i);
        try
        {
            return Shader(code, GPUShaderStage.Fragment, samplers, 2, volumes: volumes,
                depthArrays: variant.DepthArraySlots, atFirstUse: variant == default);
        }
        catch (InvalidOperationException e)
        {
            throw new InvalidOperationException($"Surface shader '{surface.Name}' failed to load. {e.Message}", e);
        }
    }

    // An iPhone, and Vulkan at its least, pass 15 values between the stages, in slots 0 to 14. Only surfaces use the last slot, and none of those
    // use slot 9 but the ones prepared for an early engine, which fill all 16. Both stages come through here, so the
    // slot moves in both, and prepared surfaces stay valid.
    internal static string FitVaryings(string code)
    {
        const string last = "@location(15) @interpolate(flat)", free = "@location(9) @interpolate(flat)";
        if (!code.Contains(last, StringComparison.Ordinal)) return code;
        if (code.Contains(free, StringComparison.Ordinal))
            throw new InvalidOperationException("A surface was prepared for an early engine, which an iPhone cannot draw. Prepare it again with mantis prepare --rebuild.");
        return code.Replace(last, free, StringComparison.Ordinal);
    }

    private nint Shader(byte[] code, GPUShaderStage stage, uint samplers, uint uniformBuffers, uint multisampled = 0,
        uint volumes = 0, uint depthArrays = 0, bool atFirstUse = false)
    {
        var info = new GPUShaderCreateInfo
        {
            Stage = stage,
            Format = GPUShaderFormat.WGSL,
            NumUniformBuffers = uniformBuffers,
            NumSamplers = samplers,
            MultisampledSlots = multisampled,
            VolumeSlots = volumes,
            DepthArraySlots = depthArrays,
            AtFirstUse = atFirstUse
        };
        if (GPUVaryings(_device) < 16) code = System.Text.Encoding.UTF8.GetBytes(FitVaryings(System.Text.Encoding.UTF8.GetString(code)));
        return Require(CreateGPUShader(_device, info, code, "main"));
    }
}
