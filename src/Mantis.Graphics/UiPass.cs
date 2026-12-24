using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Interface textures: glyph pages and images that the screen interface program samples with linear
// filtering. A new texture uploads whole, and a new revision only the parts that changed.
public partial class GpuHost
{
    private readonly Dictionary<UiTexture, (nint Handle, ulong Revision)> _uiTextures = [];
    private readonly HashSet<UiTexture> _uiNeeded = [];
    private nint _uiPipeline, _uiSampler;

    /// <summary>Interface textures resident on the device, such as glyph pages.</summary>
    public int UiTextures => _uiTextures.Count;

    private nint UiPipeline => _uiPipeline != 0 ? _uiPipeline : _uiPipeline = CreatePipeline("ui", 1, format: _outputFormat);

    private nint UiSampler => _uiSampler != 0 ? _uiSampler : _uiSampler = Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
    {
        MinFilter = GPUFilter.Linear,
        MagFilter = GPUFilter.Linear,
        AddressModeU = GPUSamplerAddressMode.ClampToEdge,
        AddressModeV = GPUSamplerAddressMode.ClampToEdge,
        AddressModeW = GPUSamplerAddressMode.ClampToEdge
    }));

    // Overlays draw at depth zero, which leaves the third column free for the target's size in pixels.
    // Shapes need it to place their soft edges. See ui.vert.wgsl.
    private System.Numerics.Matrix4x4 UiCamera => System.Numerics.Matrix4x4.Identity with { M31 = Width, M32 = Height, M43 = 1 };

    private void PrepareUi(ref int size)
    {
        foreach (var (texture, resident) in _uiTextures)
        {
            if (_uiNeeded.Contains(texture)) continue;
            ReleaseGPUTexture(_device, resident.Handle);
            _uiTextures.Remove(texture);
        }
        foreach (var texture in _uiNeeded)
        {
            if (_uiTextures.TryGetValue(texture, out var resident) && resident.Revision == texture.Revision) continue;
            bool created = resident.Handle == 0;
            if (created)
                resident.Handle = Texture(texture.Width, texture.Height,
                    texture.Format == UiTextureFormat.Rgba ? Rgba : GPUTextureFormat.R8Unorm, GPUTextureUsageFlags.Sampler);
            PatchChanges(ref size, resident.Handle, texture.Pixels, texture.Width, texture.Height, texture.TexelBytes,
                texture.Changes, created ? null : resident.Revision);
            _uiTextures[texture] = (resident.Handle, texture.Revision);
        }
    }

    private void BindUi(nint pass, UiTexture texture)
    {
        // PrepareViews owns the textures of camera views.
        nint handle = texture.Feed is { } feed ? _views[feed].Image : _uiTextures[texture].Handle;
        ReadOnlySpan<GPUTextureSamplerBinding> binding = [new() { Texture = handle, Sampler = UiSampler }];
        BindGPUFragmentSamplers(pass, 0, binding, 1);
    }

    private void ReleaseUi(bool pipeline)
    {
        foreach (var (_, resident) in _uiTextures) ReleaseGPUTexture(_device, resident.Handle);
        _uiTextures.Clear();
        if (!pipeline) return;
        if (_uiPipeline != 0) ReleasePipeline(_uiPipeline);
        if (_uiSampler != 0) ReleaseGPUSampler(_device, _uiSampler);
        _uiPipeline = _uiSampler = 0;
    }
}
