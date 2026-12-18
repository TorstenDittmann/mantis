using System.Numerics;
using Mantis.Rendering;
using static SDL3.SDL;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    // The same pixels can represent sRGB color in one slot and linear data in another.
    private readonly record struct ImageKey(Atlas Image, bool Srgb);
    private readonly record struct SamplerKey(int S, int T, int Min, int Mag)
    {
        public SamplerKey(TextureMap map) : this(map.WrapS, map.WrapT, map.MinFilter, map.MagFilter) { }
    }
    private readonly record struct ImageTexture(nint Handle, int Levels, long Bytes);
    private readonly Dictionary<ImageKey, ImageTexture> _images = [];
    private readonly Dictionary<SamplerKey, nint> _samplers = [];
    private readonly Dictionary<ImageKey, bool> _neededImages = [];
    private readonly HashSet<SamplerKey> _neededSamplers = [];
    private readonly List<(ImageKey Key, int Offset)> _newImages = [];
    private nint _mappedPipeline, _mappedAlphaPipeline, _cutoutPipeline;

    /// <summary>Estimated live material textures including mip levels. Excludes the scene and environment atlases.</summary>
    public long MaterialBytes { get; private set; }

    private void KeepMaps(SurfaceMaps maps, RenderPass passes)
    {
        // Pipelines can be created only after the frame negotiated HDR and multisampling.
        var samples = LitSamples switch
        {
            4 => GPUSampleCount.SampleCount4,
            2 => GPUSampleCount.SampleCount2,
            _ => GPUSampleCount.SampleCount1
        };
        if ((passes & RenderPass.Shadow) != 0 && _cutoutPipeline == 0)
            _cutoutPipeline = CreatePipeline("cutout", 1, depthOnly: true);
        if ((passes & RenderPass.Color) != 0 && _mappedPipeline == 0)
            _mappedPipeline = CreatePipeline("mapped", MappedSamplers, samples: samples);
        if ((passes & RenderPass.Transparent) != 0 && _mappedAlphaPipeline == 0)
            _mappedAlphaPipeline = CreatePipeline("mapped", MappedSamplers, samples: samples, transparent: true);

        for (int slot = 0; slot < 5; slot++)
        {
            if (maps[slot] is not { } map) continue;
            _neededSamplers.Add(new SamplerKey(map));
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
            if (_neededSamplers.Contains(key)) continue;
            ReleaseGPUSampler(_device, sampler);
            _samplers.Remove(key);
        }
        foreach (var key in _neededSamplers)
            if (!_samplers.ContainsKey(key)) _samplers.Add(key, CreateSampler(key));

        foreach (var (key, image) in _images)
        {
            if (_neededImages.ContainsKey(key)) continue;
            ReleaseGPUTexture(_device, image.Handle);
            _images.Remove(key);
        }

        MaterialBytes = 0;
        foreach (var (key, mip) in _neededImages)
        {
            var image = key.Image;
            int levels = mip ? 1 + BitOperations.Log2((uint)Math.Max(image.Width, image.Height)) : 1;
            if (!_images.TryGetValue(key, out var texture) || texture.Levels < levels)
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
                _images[key] = texture = new(handle, levels, bytes);
                _newImages.Add((key, size));
                size = checked(size + image.Pixels.Length);
            }
            MaterialBytes += texture.Bytes;
        }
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
            AddressModeU = Wrap(key.S), AddressModeV = Wrap(key.T), AddressModeW = GPUSamplerAddressMode.ClampToEdge,
            MagFilter = key.Mag == 9729 ? GPUFilter.Linear : GPUFilter.Nearest,
            MinFilter = key.Min is 9729 or 9985 or 9987 ? GPUFilter.Linear : GPUFilter.Nearest,
            MipmapMode = key.Min >= 9986 ? GPUSamplerMipmapMode.Linear : GPUSamplerMipmapMode.Nearest,
            MinLod = 0, MaxLod = key.Min >= 9984 ? 32 : 0
        }));
    }

    private GPUTextureSamplerBinding Binding(TextureMap? map, bool srgb) => map == null
        ? new() { Texture = _atlas, Sampler = _sampler }
        : new()
        {
            Texture = map.Image.Feed is { } feed ? _views[feed].Image : _images[new(map.Image, srgb)].Handle,
            Sampler = _samplers[new SamplerKey(map)]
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
            Binding(maps?.Occlusion, false), Binding(maps?.Emissive, true), SceneDepthBinding
        ];
        // The scene depth follows the material maps in the mapped program, and the light data otherwise.
        if (!shadow && maps == null) bindings = [bindings[0], bindings[1], bindings[2], bindings[3], bindings[4], bindings[9]];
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
        _newImages.Clear();
        MaterialBytes = 0;
    }
}
