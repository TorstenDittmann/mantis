namespace Mantis.Rendering;

/// <summary>
/// Two tileable data textures holding six cumulative ink densities, lightest first in RGB.
/// Build once, then sample both at the same UV and use vgpuTonalHatching to choose a tone.
/// Adapted from https://vgpu.sh/primitives/tonal-art-map-hatching (MIT, see vgpu-LICENSE.txt).
/// </summary>
public sealed record TonalArtMap(Atlas Light, Atlas Dark)
{
    private readonly record struct Stroke(double U, double V, double Slope, double Length, bool Vertical);

    /// <summary>One to five hand-built scales starting at 32 pixels. The default makes a 256-pixel pair.</summary>
    public static TonalArtMap Build(int levels = 4, int candidates = 12, uint seed = 0)
    {
        if (levels is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(levels));
        if (candidates is < 1 or > 64) throw new ArgumentOutOfRangeException(nameof(candidates));
        double Random() => (ShaderPrimitives.Pcg(seed++) >> 8) / 16777216.0;
        int size = 32 << (levels - 1);
        var images = Enumerable.Range(0, levels).Select(i => new byte[(32 << i) * (32 << i)]).ToArray();
        TextureChain Chain() => new(TextureFormat.Rgba8, size, size, new byte[(size * size * 4 - 1) / 3 * 4]);
        var light = Chain();
        var dark = Chain();
        for (int tone = 1; tone <= 6; tone++)
        {
            var chain = tone <= 3 ? light : dark;
            int channel = (tone - 1) % 3;
            for (int i = 0; i < levels; i++)
            {
                int n = 32 << i;
                var image = images[i];
                int total = 0;
                foreach (byte b in image) total += b;
                // Score at the current scale. Preserve the winning stroke in every finer level
                // and keep all previous ink when going to the next darker tone.
                while (total < .14 * tone * 255 * n * n)
                {
                    Stroke best = default;
                    double score = 0;
                    for (int j = 0; j < candidates; j++)
                    {
                        var stroke = new Stroke(Math.Floor(Random() * n) / n, Random(), -.38 + .14 * Random(),
                            Math.Floor((.3 + .65 * Random()) * n + .5) / n, tone >= 4 && (tone < 6 || Random() < .5));
                        double gain = Mark(image, n, stroke, false) / stroke.Length;
                        if (gain > score) (best, score) = (stroke, gain);
                    }
                    if (score == 0) continue;
                    total += Mark(image, n, best, true);
                    for (int j = i + 1; j < levels; j++) Mark(images[j], 32 << j, best, true);
                }
                int offset = chain.Offset(levels - i - 1);
                for (int p = 0; p < image.Length; p++) chain.Data[offset + 4 * p + channel] = image[p];
            }
        }

        Atlas Finish(TextureChain chain)
        {
            // Below the smallest authored tile, box filter the ink down to its mean.
            for (int level = levels, n = 16; n > 0; level++, n >>= 1)
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            for (int c = 0; c < 3; c++)
            {
                int p = chain.Offset(level - 1) + 8 * (2 * n * y + x) + c;
                var data = chain.Data;
                int sum = data[p] + data[p + 4] + data[p + 8 * n] + data[p + 8 * n + 4];
                data[chain.Offset(level) + 4 * (y * n + x) + c] = (byte)((sum + 2) / 4);
            }
            for (int p = 3; p < chain.Bytes; p += 4) chain.Data[p] = 255;
            return new(new PreparedTexture(size, size, TextureRole.Data, 1, [chain]));
        }
        return new(Finish(light), Finish(dark));
    }

    private static int Mark(byte[] image, int n, Stroke stroke, bool write)
    {
        int gain = 0, start = (int)(stroke.U * n);
        for (int k = 0; k < stroke.Length * n; k++)
        {
            int x = (start + k) % n;
            double y = n * stroke.V + (k + .5) * stroke.Slope - .5;
            int row = (int)Math.Floor(y);
            for (int d = 0; d <= 1; d++)
            {
                int r = (row + d + n) % n;
                int index = stroke.Vertical ? x * n + r : r * n + x;
                int coverage = (int)(255 * (1 - Math.Abs(y - row - d)) + .5);
                if (coverage <= image[index]) continue;
                gain += coverage - image[index];
                if (write) image[index] = (byte)coverage;
            }
        }
        return gain;
    }
}
