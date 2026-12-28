using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // The same pixels can represent sRGB color in one slot and linear data in another.
    private readonly record struct ImageKey(Atlas Image, bool Srgb);
    // R wraps the third axis of a 3D texture. 2D samplers clamp it.
    private readonly record struct SamplerKey(int S, int T, int Min, int Mag, int Anisotropy, int R = 33071);
    private SamplerKey SamplerOf(TextureMap map) => new(map.WrapS, map.WrapT, map.MinFilter, map.MagFilter, _anisotropy ?? map.Anisotropy);

    /// <summary>
    /// Anisotropic filtering for every material texture, from 1 (off) to 16, or null for what each texture asks for. A
    /// settings screen can change it between frames. It keeps textures sharp on surfaces seen at a flat angle, and only
    /// textures with smooth mip levels use it.
    /// </summary>
    public int? Anisotropy
    {
        get => _anisotropy;
        set
        {
            if (value is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(value), "Expected an anisotropy from 1 to 16, or null.");
            _anisotropy = value;
        }
    }
    private int? _anisotropy;

    // Chain is the uploaded prepared encoding, or null for runtime pixels with GPU-generated mips.
    // Revision is that of the runtime pixels it holds.
    // Streamed levels belong to a detail and go with it.
    private readonly record struct ImageTexture(nint Handle, int Levels, long Bytes, TextureChain? Chain, ulong Revision = 0, bool Streamed = false);
    private readonly Dictionary<ImageKey, ImageTexture> _images = [];
    // The sharper form of a preview. Levels stays once the image left memory for the GPU.
    private sealed record Refinement(PreparedTexture? Image, int Levels);
    private System.Runtime.CompilerServices.ConditionalWeakTable<Atlas, Refinement>? _refinements;
    private readonly List<Atlas> _lostRefinements = [];
    // Sharper forms that came before a frame drew the image.
    private readonly List<Atlas> _earlyRefinements = [];

    /// <summary>
    /// Keep the levels from <see cref="RefineImage"/> only until they are on the GPU. A texture that leaves the GPU then
    /// comes back as its preview, and <see cref="TakeLostRefinements"/> names it so that the host can refine it again.
    /// Pages set it, because their memory is small and the browser's cache still has the file.
    /// </summary>
    public bool ReleaseRefinements { get; set; }

    /// <summary>Whether <see cref="TakeLostRefinements"/> has something to say.</summary>
    public bool LostRefinements => _lostRefinements.Count != 0;

    /// <summary>The images that show their preview again since the last call. See <see cref="ReleaseRefinements"/>.</summary>
    public IReadOnlyList<Atlas> TakeLostRefinements()
    {
        if (_lostRefinements.Count == 0) return [];
        Atlas[] lost = [.. _lostRefinements];
        _lostRefinements.Clear();
        return lost;
    }

    /// <summary>
    /// Between submissions, add higher mips to a material on this renderer only.
    /// The next frame using it uploads the new chain. Other views and replay state are unchanged.
    /// </summary>
    public void RefineImage(Atlas image, TextureFormat format, int width, int height, ReadOnlySpan<byte> prefix)
    {
        var preview = image.Prepared ?? throw new ArgumentException("Expected a prepared image.", nameof(image));
        var details = _refinements ??= new();
        if (details.TryGetValue(image, out var current) && current.Levels >= PreparedTexture.LevelCount(width, height)) return;
        var sharper = preview.RestoreLevels(format, width, height, prefix);
        details.AddOrUpdate(image, new(sharper, sharper.Levels));
        // Whoever has no room to keep them has none for those that wait either. The upload cache holds them until a frame draws them.
        if (ReleaseRefinements && UploadCacheLimit > 0) _earlyRefinements.Add(image);
        // Cached sun depth holds cutouts drawn with the preview's alpha.
        if (preview.Role != TextureRole.Color) return;
        _staticValid = 0;
        foreach (var pane in _panes) pane._staticValid = 0;
    }

    /// <summary>
    /// Take over what a game or page set on a renderer whose device was lost: its sharper texture levels, dynamic
    /// resolution and switches. Meshes and textures upload again when a scene draws them.
    /// </summary>
    public void ContinueFrom(GpuHost previous)
    {
        _refinements = previous._refinements;
        ReleaseRefinements = previous.ReleaseRefinements;
        Resolution = previous.Resolution;
        UploadCacheLimit = previous.UploadCacheLimit;
        KeepPixels = previous.KeepPixels;
        CullInstances = previous.CullInstances;
        Clusters = previous.Clusters;
        GpuDriven = previous.GpuDriven;
        GpuDrivenViews = previous.GpuDrivenViews;
        ViewScratchLimit = previous.ViewScratchLimit;
        GpuDrivenShadows = previous.GpuDrivenShadows;
        ShadowScratchLimit = previous.ShadowScratchLimit;
        CacheLocalShadows = previous.CacheLocalShadows;
        FuseMotion = previous.FuseMotion;
        TemporalUpscaling = previous.TemporalUpscaling;
        SmoothEdges = previous.SmoothEdges;
        HdrOutput = previous.HdrOutput;
        Trace.Detailed = previous.Trace.Detailed;
    }

    /// <summary>The encoding this device would use of those a prepared texture has, in order of preference.</summary>
    public TextureFormat PreferredEncoding(IReadOnlyList<TextureFormat> formats, int width, int height)
    {
        foreach (var format in formats)
            if (Samples(format, false, width, height, out _)) return format;
        // The host decodes the first encoding on the CPU.
        return formats[0];
    }

    /// <summary>Whether this renderer can sample ASTC when BC is unavailable.</summary>
    public bool PreferAstc => !GPUTextureSupportsFormat(_device, GPUTextureFormat.BC7RGBAUnorm,
        GPUTextureType.TextureType2D, GPUTextureUsageFlags.Sampler) &&
        GPUTextureSupportsFormat(_device, GPUTextureFormat.ASTC4X4Unorm, GPUTextureType.TextureType2D, GPUTextureUsageFlags.Sampler);

    private readonly Dictionary<SamplerKey, nint> _samplers = [];
    private readonly Dictionary<ImageKey, bool> _neededImages = [];
    private readonly HashSet<SamplerKey> _neededSamplers = [];
    private readonly List<ImageKey> _newImages = [];
    // Images whose dropped pixels can go once this frame's commands are on their way.
    private readonly HashSet<Atlas> _droppingImages = [];
    private nint _mappedPipeline, _mappedAlphaPipeline, _cutoutPipeline;

    /// <summary>Estimated live material textures including mip levels. Excludes the scene and environment atlases.</summary>
    public long MaterialBytes { get; private set; }

    private void KeepMaps(SurfaceMaps maps, RenderPass passes)
    {
        // Pipelines can be created only after the frame negotiated HDR and multisampling.
        var samples = LitSampleCount;
        if ((passes & RenderPass.Shadow) != 0 && _cutoutPipeline == 0)
            _cutoutPipeline = CreatePipeline("cutout", 1, depthOnly: true);
        if ((passes & RenderPass.Color) != 0 && _mappedPipeline == 0)
            _mappedPipeline = CreatePipeline("mapped", MappedSamplers, samples: samples);
        if ((passes & RenderPass.Transparent) != 0 && _mappedAlphaPipeline == 0)
            _mappedAlphaPipeline = CreatePipeline("mapped", MappedSamplers, samples: samples, transparent: true);

        for (int slot = 0; slot < 5; slot++)
        {
            if (maps[slot] is not { } map) continue;
            _neededSamplers.Add(SamplerOf(map));
            // PrepareViews owns render textures. They have one level and no upload.
            if (map.Image.Feed != null) continue;
            var key = new ImageKey(map.Image, slot is 0 or 4);
            if (map.MinFilter >= 9984) _neededImages[key] = true;
            else _neededImages.TryAdd(key, false);
        }
    }

    private void PrepareImages(ref int size)
    {
        foreach (var (key, sampler) in _samplers)
        {
            if (_preparing || _neededSamplers.Contains(key)) continue;
            ReleaseGPUSampler(_device, sampler);
            _samplers.Remove(key);
        }
        foreach (var key in _neededSamplers)
            if (!_samplers.ContainsKey(key)) _samplers.Add(key, CreateSampler(key));

        if (!_preparing)
        {
            foreach (var image in _earlyRefinements) _neededImages.TryAdd(new(image, image.Prepared!.Role == TextureRole.Color), false);
            _earlyRefinements.Clear();
        }
        foreach (var (key, image) in _images)
        {
            if (_preparing || _neededImages.ContainsKey(key)) continue;
            _images.Remove(key);
            if (UploadCacheLimit <= 0 || image.Streamed || !Retain(new(new(key.Image, key.Srgb), default, image)))
                ReleaseGPUTexture(_device, image.Handle);
        }

        MaterialBytes = 0;
        foreach (var (key, mip) in _neededImages)
        {
            var image = key.Image;
            // Its pixels can go once this frame is submitted, uploaded now or earlier.
            if (image.Releasable) _droppingImages.Add(image);
            bool cachedImage = false;
            if (_idle.Count != 0 && Reclaim(new(image, key.Srgb), out var cached))
            {
                _images.Add(key, cached.Texture);
                cachedImage = true;
            }
            if (image.Prepared is { } prepared)
            {
                int wanted = prepared.Levels;
                if (_refinements != null && _refinements.TryGetValue(image, out var refined))
                {
                    if (refined.Image is { } sharper) (prepared, wanted) = (sharper, sharper.Levels);
                    else if (_images.TryGetValue(key, out var held) && held.Levels == refined.Levels) wanted = refined.Levels;
                    else
                    {
                        // Its levels went to a texture that is gone.
                        _refinements.Remove(image);
                        _lostRefinements.Add(image);
                    }
                }
                if (!_images.TryGetValue(key, out var resident) || (resident.Streamed ? !HoldsImage(key) : resident.Levels != wanted))
                {
                    if (BorrowImage(key, prepared.Levels, exact: true) is { } lent)
                    {
                        if (resident.Handle != 0) ReleaseGPUTexture(_device, resident.Handle);
                        _images[key] = lent;
                        MaterialBytes += lent.Bytes;
                        continue;
                    }
                    var (chain, format) = ChooseEncoding(prepared, key.Srgb);
                    var handle = Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
                    {
                        Width = (uint)chain.Width, Height = (uint)chain.Height,
                        Type = GPUTextureType.TextureType2D, NumLevels = (uint)chain.Levels, LayerCountOrDepth = 1,
                        Format = format, SampleCount = GPUSampleCount.SampleCount1, Usage = GPUTextureUsageFlags.Sampler
                    }));
                    if (resident.Handle != 0) ReleaseGPUTexture(_device, resident.Handle);
                    _images[key] = resident = new(handle, chain.Levels, chain.Bytes, chain);
                    _newImages.Add(key);
                    _direct = checked(_direct + chain.Bytes);
                }
                else if (cachedImage) UploadCacheHits++;
                MaterialBytes += resident.Bytes;
                continue;
            }
            int levels = mip ? 1 + BitOperations.Log2((uint)Math.Max(image.Width, image.Height)) : 1;
            if ((!_images.TryGetValue(key, out var texture) || texture.Levels < levels) && BorrowImage(key, levels, exact: false) is { } shared)
            {
                if (texture.Handle != 0) ReleaseGPUTexture(_device, texture.Handle);
                _images[key] = texture = shared;
            }
            if (texture.Handle == 0 || texture.Levels < levels)
            {
                var handle = Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
                {
                    Width = (uint)image.Width, Height = (uint)image.Height,
                    Type = GPUTextureType.TextureType2D, NumLevels = (uint)levels, LayerCountOrDepth = 1,
                    Format = key.Srgb ? GPUTextureFormat.R8G8B8A8UnormSRGB : Rgba,
                    SampleCount = GPUSampleCount.SampleCount1,
                    Usage = GPUTextureUsageFlags.Sampler | (levels > 1 ? GPUTextureUsageFlags.ColorTarget : 0)
                }));
                long bytes = 0;
                for (int level = 0; level < levels; level++)
                    bytes += 4L * Math.Max(1, image.Width >> level) * Math.Max(1, image.Height >> level);
                if (texture.Handle != 0) ReleaseGPUTexture(_device, texture.Handle);
                _images[key] = texture = new(handle, levels, bytes, null, image.Revision);
                _newImages.Add(key);
                _direct = checked(_direct + 4 * image.Width * image.Height);
            }
            else
            {
                if (cachedImage) UploadCacheHits++;
                if (texture.Revision != image.Revision)
                {
                    PatchChanges(ref size, texture.Handle, image.Pixels, image.Width, image.Height, 4, image.Changes,
                        texture.Revision, mips: texture.Levels > 1);
                    _images[key] = texture with { Revision = image.Revision };
                    // The same texture shows in the other panes, which need not patch it again.
                    foreach (var other in _family)
                        if (other != this && other._images.TryGetValue(key, out var same) && same.Handle == texture.Handle)
                            other._images[key] = same with { Revision = image.Revision };
                }
            }
            MaterialBytes += texture.Bytes;
        }
    }

    // Called once the new images are in the command buffer, which copied their levels.
    private void LetRefinementsGo()
    {
        if (!ReleaseRefinements || _refinements == null) return;
        foreach (var key in _newImages)
        {
            if (!_refinements.TryGetValue(key.Image, out var refined) || refined.Image == null) continue;
            if (_images[key].Levels != refined.Levels) continue;
            _refinements.AddOrUpdate(key.Image, refined with { Image = null });
        }
        foreach (var key in _newImages)
            if (_refinements.TryGetValue(key.Image, out var gone) && gone.Image == null && _images[key] is { Chain: not null } texture)
                _images[key] = texture with { Chain = null };
    }

    /// <summary>Encoding of prepared material images on this device: BC, ASTC or RGBA8 when neither is supported.</summary>
    public string? PreparedEncoding { get; private set; }

    // The first prepared encoding the device samples, otherwise the CPU-decoded RGBA8 chain.
    // Block-compressed textures need whole blocks at the base level.
    private (TextureChain, GPUTextureFormat) ChooseEncoding(PreparedTexture prepared, bool srgb)
    {
        foreach (var chain in prepared.Chains)
        {
            if (!Samples(chain.Format, srgb, prepared.Width, prepared.Height, out var supported)) continue;
            PreparedEncoding = chain.Format.ToString().ToLowerInvariant();
            return (chain, supported);
        }
        PreparedEncoding = "rgba8";
        return (prepared.Fallback, srgb ? GPUTextureFormat.R8G8B8A8UnormSRGB : Rgba);
    }

    private bool Samples(TextureFormat encoding, bool srgb, int width, int height, out GPUTextureFormat format)
    {
        GPUTextureFormat? known = encoding switch
        {
            TextureFormat.Bc7 => srgb ? GPUTextureFormat.BC7RGBAUnormSRGB : GPUTextureFormat.BC7RGBAUnorm,
            TextureFormat.Bc5 when !srgb => GPUTextureFormat.BC5RGUnorm,
            TextureFormat.Astc4x4 => srgb ? GPUTextureFormat.ASTC4X4UnormSRGB : GPUTextureFormat.ASTC4X4Unorm,
            TextureFormat.Rgba8 => srgb ? GPUTextureFormat.R8G8B8A8UnormSRGB : Rgba,
            _ => null
        };
        format = known ?? default;
        return known != null && (encoding == TextureFormat.Rgba8 || (width % 4 == 0 && height % 4 == 0))
            && GPUTextureSupportsFormat(_device, format, GPUTextureType.TextureType2D, GPUTextureUsageFlags.Sampler);
    }

    private nint CreateSampler(SamplerKey key)
    {
        static GPUSamplerAddressMode Wrap(int value) => value switch
        {
            33071 => GPUSamplerAddressMode.ClampToEdge,
            33648 => GPUSamplerAddressMode.MirroredRepeat,
            _ => GPUSamplerAddressMode.Repeat
        };
        return Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
        {
            AddressModeU = Wrap(key.S), AddressModeV = Wrap(key.T), AddressModeW = Wrap(key.R),
            MagFilter = key.Mag == 9729 ? GPUFilter.Linear : GPUFilter.Nearest,
            MinFilter = key.Min is 9729 or 9985 or 9987 ? GPUFilter.Linear : GPUFilter.Nearest,
            MipmapMode = key.Min >= 9986 ? GPUSamplerMipmapMode.Linear : GPUSamplerMipmapMode.Nearest,
            MinLod = 0, MaxLod = key.Min >= 9984 ? 32 : 0,
            // Anisotropy applies to linear mip filtering. The device clamps the maximum.
            EnableAnisotropy = key.Anisotropy > 1 && key.Min is 9985 or 9987 && key.Mag == 9729,
            MaxAnisotropy = key.Anisotropy
        }));
    }

    private GPUTextureSamplerBinding Binding(TextureMap? map, bool srgb) => map == null
        ? new() { Texture = _atlas, Sampler = _sampler }
        : new()
        {
            Texture = map.Image.Feed is { } feed ? _views[feed].Image : _images[new(map.Image, srgb)].Handle,
            Sampler = _samplers[SamplerOf(map)]
        };

    private void BindMaterial(nint pass, SurfaceMaps? maps, bool shadow)
    {
        ReadOnlySpan<GPUTextureSamplerBinding> bindings =
        [
            Binding(maps?.BaseColor, true),
            new() { Texture = _shadowMap, Sampler = _sampler },
            new() { Texture = _localAtlas == 0 ? _shadowMap : _localAtlas, Sampler = _sampler },
            new() { Texture = _environment == 0 ? _atlas : _environment,
                Sampler = _environment == 0 ? _sampler : _environmentSampler },
            LightData,
            Binding(maps?.Normal, false), Binding(maps?.MetallicRoughness, false),
            Binding(maps?.Occlusion, false), Binding(maps?.Emissive, true), SceneDepthBinding,
            // Camera views and opaque frames have no copy. The shader then ignores transmission.
            new() { Texture = _sampleRefraction ? _refractionColor : _atlas, Sampler = _sampler },
            OcclusionBinding, HistoryBinding, PreviousDepthBinding
        ];
        // The scene depth follows the material maps in the mapped program, and the light data otherwise.
        if (!shadow && maps == null)
            bindings = [bindings[0], bindings[1], bindings[2], bindings[3], bindings[4], bindings[9],
                bindings[11], bindings[12], bindings[13]];
        BindGPUFragmentSamplers(pass, 0, bindings, shadow ? 1u : maps == null ? LitSamplers : MappedSamplers);
    }

    private void ReleaseMaterialImages()
    {
        foreach (var image in _images.Values) ReleaseGPUTexture(_device, image.Handle);
        foreach (var sampler in _samplers.Values) ReleaseGPUSampler(_device, sampler);
        _images.Clear();
        _samplers.Clear();
        _neededImages.Clear();
        _neededSamplers.Clear();
        _keptShadings.Clear();
        _newImages.Clear();
        MaterialBytes = 0;
        ReleaseVolumes();
    }
}
