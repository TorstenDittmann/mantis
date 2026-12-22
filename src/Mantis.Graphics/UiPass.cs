using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Interface textures: glyph pages and images that the screen interface program samples with linear
// filtering. Each texture uploads whole whenever its revision changes.
public partial class GpuHost
{
    private readonly Dictionary<UiTexture, (nint Handle, ulong Revision)> _uiTextures = [];
    private readonly HashSet<UiTexture> _uiNeeded = [];
    private readonly List<(UiTexture Texture, int Offset)> _uiUploads = [];
    private nint _uiPipeline, _uiSampler;

    /// <summary>Interface textures resident on the device, such as glyph pages.</summary>
    public int UiTextures => _uiTextures.Count;

    private nint UiPipeline => _uiPipeline != 0 ? _uiPipeline : _uiPipeline = CreatePipeline("ui", 1);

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
    private System.Numerics.Matrix4x4 UiCamera => System.Numerics.Matrix4x4.Identity with { M31 = Width, M32 = Height };

    private void PrepareUi(ref int size)
    {
        _uiUploads.Clear();
        foreach (var (texture, resident) in _uiTextures)
        {
            if (_uiNeeded.Contains(texture)) continue;
            ReleaseGPUTexture(_device, resident.Handle);
            _uiTextures.Remove(texture);
        }
        foreach (var texture in _uiNeeded)
        {
            if (_uiTextures.TryGetValue(texture, out var resident) && resident.Revision == texture.Revision) continue;
            if (resident.Handle == 0)
                resident.Handle = Texture(texture.Width, texture.Height,
                    texture.Format == UiTextureFormat.Rgba ? Rgba : GPUTextureFormat.R8Unorm, GPUTextureUsageFlags.Sampler);
            _uiTextures[texture] = (resident.Handle, texture.Revision);
            size = checked((size + 15) & ~15);
            _uiUploads.Add((texture, size));
            size = checked(size + texture.Pixels.Length);
        }
    }

    private void StageUi(Span<byte> destination)
    {
        foreach (var (texture, offset) in _uiUploads) texture.Pixels.CopyTo(destination[offset..]);
    }

    private void UploadUi(nint pass)
    {
        foreach (var (texture, offset) in _uiUploads)
            UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)offset },
                Region(_uiTextures[texture].Handle, texture.Width, texture.Height), false);
        _uiUploads.Clear();
    }

    private void BindUi(nint pass, UiTexture texture)
    {
        ReadOnlySpan<GPUTextureSamplerBinding> binding = [new() { Texture = _uiTextures[texture].Handle, Sampler = UiSampler }];
        BindGPUFragmentSamplers(pass, 0, binding, 1);
    }

    private void ReleaseUi(bool pipeline)
    {
        foreach (var (_, resident) in _uiTextures) ReleaseGPUTexture(_device, resident.Handle);
        _uiTextures.Clear();
        _uiUploads.Clear();
        if (!pipeline) return;
        if (_uiPipeline != 0) ReleaseGPUGraphicsPipeline(_device, _uiPipeline);
        if (_uiSampler != 0) ReleaseGPUSampler(_device, _uiSampler);
        _uiPipeline = _uiSampler = 0;
    }
}
