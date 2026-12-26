using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Inputs that surface and unlit functions read beyond their parameters: their own 2D and 3D textures,
// the scene's global textures, the opaque world copy and the second vec4 per instance (Batch.Data).
public partial class GpuHost
{
    // Slots of a surface program after the lit nine: the opaque copy, then four material textures.
    private const uint SceneColorSlot = 9, GlobalTextureSlot = 14;
    // A vertex function's slots: the surface's four textures, then the two global textures.
    private const uint VertexSamplers = SurfaceShader.TextureLimit + MaterialGlobals.TextureLimit;
    private static readonly TextureMap White = new(Atlas.White, 0, 33071, 33071, 9728, 9728);

    private readonly Dictionary<VolumeTexture, nint> _volumes = [];
    private readonly HashSet<VolumeTexture> _neededVolumes = [];
    private readonly List<VolumeTexture> _newVolumes = [];
    // Zeros for shaded batches without Batch.Data, at least as long as the largest such batch.
    private Vector4[] _zeroData = [];
    private int _zeroNeeded;

    private static SamplerKey VolumeSampler(VolumeTexture volume)
    {
        int filter = volume.Linear ? 9729 : 9728;
        return new SamplerKey(volume.Wrap, volume.Wrap, filter, filter, 1, volume.Wrap);
    }

    // Register a material image and its sampler for this frame, as KeepMaps does for SurfaceMaps.
    private void KeepImage(TextureMap map, bool srgb)
    {
        _neededSamplers.Add(SamplerOf(map));
        if (map.Image.Feed != null) return;
        var key = new ImageKey(map.Image, srgb);
        if (map.MinFilter >= 9984) _neededImages[key] = true;
        else _neededImages.TryAdd(key, false);
    }

    // Shader materials whose images this frame already asked for. Many draws share one.
    private readonly HashSet<ShaderMaterial> _keptShadings = new(ReferenceEqualityComparer.Instance);

    // Called during uploads for every lit batch with a shader material.
    private void KeepShaded(in Batch batch, ShaderMaterial shading, bool preload = false)
    {
        if (preload || _keptShadings.Add(shading)) KeepTextures(shading, preload);
        if (!preload && batch.Data == null) _zeroNeeded = Math.Max(_zeroNeeded, batch.Instances.Length);
    }

    private void KeepTextures(ShaderMaterial shading, bool preload)
    {
        KeepImage(White, false);
        var shader = shading.Shader;
        for (int i = 0; i < shader.Textures.Count; i++)
        {
            var texture = shading.TextureAt(i);
            if (shader.Textures[i].Kind == MaterialTextureKind.Volume)
            {
                if (preload) continue;
                var volume = texture as VolumeTexture ?? VolumeTexture.White;
                _neededVolumes.Add(volume);
                _neededSamplers.Add(VolumeSampler(volume));
            }
            else KeepImage(texture as TextureMap ?? White, shader.Textures[i].Kind == MaterialTextureKind.Color);
        }
    }

    // Register the images of a screen function for this frame.
    private void KeepScreen(ScreenEffect? effect)
    {
        if (effect == null) return;
        var slots = effect.Shader.Textures;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i].Kind == MaterialTextureKind.Volume)
            {
                var volume = effect.TextureAt(i) as VolumeTexture ?? VolumeTexture.White;
                _neededVolumes.Add(volume);
                _neededSamplers.Add(VolumeSampler(volume));
            }
            else KeepImage(effect.TextureAt(i) as TextureMap ?? White, slots[i].Kind == MaterialTextureKind.Color);
        }
    }

    private void KeepGlobals(MaterialGlobals? globals)
    {
        if (globals == null) return;
        for (int i = 0; i < globals.Textures.Count; i++)
            if (globals.TextureAt(i) is { } map) KeepImage(map, globals.IsColor(i));
    }

    // Create the volumes this frame needs and release the others.
    private void PrepareVolumes()
    {
        foreach (var (volume, handle) in _volumes)
        {
            if (_preparing || _neededVolumes.Contains(volume)) continue;
            ReleaseGPUTexture(_device, handle);
            _volumes.Remove(volume);
        }
        foreach (var volume in _neededVolumes)
        {
            if (_volumes.ContainsKey(volume)) continue;
            _volumes[volume] = Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
            {
                Width = (uint)volume.Width, Height = (uint)volume.Height, LayerCountOrDepth = (uint)volume.Depth,
                Type = GPUTextureType.TextureType3D, NumLevels = 1, Format = Rgba,
                SampleCount = GPUSampleCount.SampleCount1, Usage = GPUTextureUsageFlags.Sampler
            }));
            _newVolumes.Add(volume);
            _direct = checked(_direct + volume.Pixels.Length);
        }
        foreach (var volume in _volumes.Keys) MaterialBytes += volume.Pixels.Length;
    }

    private void ReleaseVolumes()
    {
        foreach (var handle in _volumes.Values) ReleaseGPUTexture(_device, handle);
        _volumes.Clear();
        _neededVolumes.Clear();
        _newVolumes.Clear();
    }

    // The zero data array grows to the largest shaded batch without its own data. Uploads queue it.
    private Vector4[]? ZeroData()
    {
        if (_zeroNeeded == 0) return null;
        if (_zeroData.Length < _zeroNeeded) _zeroData = new Vector4[Math.Max(_zeroNeeded, 2 * _zeroData.Length)];
        return _zeroData;
    }

    private GPUTextureSamplerBinding ImageBinding(TextureMap map, bool srgb) => new()
    {
        Texture = map.Image.Feed is { } feed ? _views[feed].Image : _images[new(map.Image, srgb)].Handle,
        Sampler = _samplers[SamplerOf(map)]
    };

    // Bind the slots after the program's own maps: the opaque copy and material textures for unmapped
    // programs, then the global textures for both.
    private void BindSurfaceTextures(nint pass, ShaderMaterial shading, bool mapped)
    {
        Span<GPUTextureSamplerBinding> bindings = stackalloc GPUTextureSamplerBinding[7];
        var white = ImageBinding(White, false);
        bindings[0] = new() { Texture = _sampleRefraction ? _refractionColor : _atlas, Sampler = _sampler };
        var shader = shading.Shader;
        for (int i = 0; i < 4; i++)
        {
            if (i >= shader.Textures.Count) bindings[1 + i] = white;
            else if (shader.Textures[i].Kind == MaterialTextureKind.Volume)
            {
                var volume = shading.TextureAt(i) as VolumeTexture ?? VolumeTexture.White;
                bindings[1 + i] = new() { Texture = _volumes[volume], Sampler = _samplers[VolumeSampler(volume)] };
            }
            else bindings[1 + i] = ImageBinding(shading.TextureAt(i) as TextureMap ?? White,
                shader.Textures[i].Kind == MaterialTextureKind.Color);
        }
        for (int i = 0; i < 2; i++)
            bindings[5 + i] = _globals?.TextureAt(i) is { } map ? ImageBinding(map, _globals.IsColor(i)) : white;
        if (mapped) BindGPUFragmentSamplers(pass, GlobalTextureSlot, bindings[5..], 2);
        else BindGPUFragmentSamplers(pass, SceneColorSlot, bindings, 7);
    }

    // A screen function's textures follow the three images of the post pass.
    private void BindScreenTextures(nint pass, ScreenEffect effect)
    {
        var slots = effect.Shader.Textures;
        if (slots.Count == 0) return;
        Span<GPUTextureSamplerBinding> bindings = stackalloc GPUTextureSamplerBinding[ScreenShader.TextureLimit];
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].Kind == MaterialTextureKind.Volume)
            {
                var volume = effect.TextureAt(i) as VolumeTexture ?? VolumeTexture.White;
                bindings[i] = new() { Texture = _volumes[volume], Sampler = _samplers[VolumeSampler(volume)] };
            }
            else bindings[i] = ImageBinding(effect.TextureAt(i) as TextureMap ?? White, slots[i].Kind == MaterialTextureKind.Color);
        BindGPUFragmentSamplers(pass, PostSamplers, bindings, (uint)slots.Count);
    }

    // Bind the 2D textures a vertex function reads. Every pass that moves the mesh needs them, shadows included.
    // Volumes stay with the fragment stage, so their slots hold white.
    private void BindVertexTextures(nint pass, ShaderMaterial shading)
    {
        var shader = shading.Shader;
        if (shader.Vertex is not { ReadsTextures: true }) return;
        Span<GPUTextureSamplerBinding> bindings = stackalloc GPUTextureSamplerBinding[(int)VertexSamplers];
        bindings.Fill(ImageBinding(White, false));
        for (int i = 0; i < shader.Textures.Count; i++)
            if (shading.TextureAt(i) is TextureMap map)
                bindings[i] = ImageBinding(map, shader.Textures[i].Kind == MaterialTextureKind.Color);
        for (int i = 0; i < MaterialGlobals.TextureLimit; i++)
            if (_globals?.TextureAt(i) is { } map)
                bindings[SurfaceShader.TextureLimit + i] = ImageBinding(map, _globals.IsColor(i));
        BindGPUVertexSamplers(pass, 0, bindings, VertexSamplers);
    }
}
