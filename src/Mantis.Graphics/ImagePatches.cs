using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Rectangles of images copied into textures that already exist: the parts of an interface texture, a
// material image or the scene atlas that changed since this host last uploaded it.
public partial class GpuHost
{
    private readonly record struct ImagePatch(nint Texture, byte[] Pixels, int Width, int TexelBytes, ImageRegion Region,
        int Offset, bool Mips);

    private readonly List<ImagePatch> _patches = [];
    private readonly List<ImageRegion> _regions = [];

    // Queue what changed after a revision, or the whole image when the texture is new.
    private void PatchChanges(ref int size, nint texture, byte[] pixels, int width, int height, int texelBytes,
        ImageChanges changes, ulong? resident, bool mips = false)
    {
        if (resident is { } revision) changes.Since(revision, _regions);
        else
        {
            _regions.Clear();
            _regions.Add(new(0, 0, width, height));
        }
        foreach (var region in _regions)
        {
            size = checked((size + 15) & ~15);
            _patches.Add(new(texture, pixels, width, texelBytes, region, size, mips));
            size = checked(size + region.Width * region.Height * texelBytes);
        }
    }

    private void StagePatches(Span<byte> destination)
    {
        foreach (var (_, pixels, width, texel, region, offset, _) in _patches)
        {
            int row = region.Width * texel, stride = width * texel;
            int first = region.Y * stride + region.X * texel;
            if (row == stride)
            {
                pixels.AsSpan(first, row * region.Height).CopyTo(destination[offset..]);
                continue;
            }
            for (int y = 0; y < region.Height; y++)
                pixels.AsSpan(first + y * stride, row).CopyTo(destination[(offset + y * row)..]);
        }
    }

    private void UploadPatches(nint pass)
    {
        foreach (var patch in _patches)
            UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)patch.Offset },
                Region(patch.Texture, patch.Region.Width, patch.Region.Height) with
                {
                    X = (uint)patch.Region.X, Y = (uint)patch.Region.Y
                }, false);
    }

    // Runtime images filter their smaller levels on the GPU. Filter only the texels that read a changed one.
    private void PatchMips(nint commands)
    {
        foreach (var patch in _patches)
        {
            if (!patch.Mips) continue;
            var region = patch.Region;
            int width = patch.Width, height = patch.Pixels.Length / (patch.Width * patch.TexelBytes);
            for (uint level = 1; width > 1 || height > 1; level++)
            {
                region = region.NextLevel(width, height);
                (width, height) = (Math.Max(1, width >> 1), Math.Max(1, height >> 1));
                GenerateMipmapForGPUTexture(commands, patch.Texture, level, (uint)region.X, (uint)region.Y,
                    (uint)region.Width, (uint)region.Height);
            }
        }
    }
}
