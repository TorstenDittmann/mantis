using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>
/// Deterministic block encoders for prepared textures. Each block is encoded independently from
/// its 16 RGBA8 texels, so results do not depend on thread scheduling. The encoders favour simple,
/// verifiable modes: BC7 mode 6, BC4 pairs for BC5, ETC2 individual and differential blocks with
/// EAC alpha or RG11, and single-partition ASTC 4 × 4 with direct LDR endpoints.
/// </summary>
internal static class TextureEncoder
{
    public static byte[] Encode(TextureFormat format, byte[] rgba, int width, int height, CancellationToken token)
    {
        if (format == TextureFormat.Rgba8) return rgba;
        int across = (width + 3) / 4, down = (height + 3) / 4;
        var output = new byte[across * down * 16];
        Parallel.For(0, down, new ParallelOptions { CancellationToken = token }, by =>
        {
            Span<byte> texels = stackalloc byte[64];
            for (int bx = 0; bx < across; bx++)
            {
                // Replicate edge texels into partial blocks. Decoders ignore texels past the edge.
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        int sx = Math.Min(bx * 4 + x, width - 1), sy = Math.Min(by * 4 + y, height - 1);
                        rgba.AsSpan((sy * width + sx) * 4, 4).CopyTo(texels[((y * 4 + x) * 4)..]);
                    }
                var block = output.AsSpan((by * across + bx) * 16, 16);
                switch (format)
                {
                    case TextureFormat.Bc7: Bc7(texels, block); break;
                    case TextureFormat.Bc5:
                        Bc4(texels, 0, block[..8]);
                        Bc4(texels, 1, block[8..]);
                        break;
                    case TextureFormat.Astc4x4: Astc(texels, block); break;
                    case TextureFormat.Etc2Rgba:
                        Eac(texels, 3, false, block[..8]);
                        Etc(texels, block[8..]);
                        break;
                    case TextureFormat.EacRg:
                        Eac(texels, 0, true, block[..8]);
                        Eac(texels, 1, true, block[8..]);
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(format));
                }
            }
        });
        return output;
    }

    // Principal axis of the block colors through their mean. Fewer than four channels ignore the rest.
    private static void Axis(ReadOnlySpan<byte> texels, int channels, Span<float> mean, Span<float> axis)
    {
        // Sums run texel by texel in every lane, so results match one channel at a time.
        var mask = Vector128.LessThan(Vector128.Create(0, 1, 2, 3), Vector128.Create(channels)).AsSingle();
        Span<Vector128<float>> centred = stackalloc Vector128<float>[16];
        var sum = Vector128<float>.Zero;
        for (int i = 0; i < 16; i++)
        {
            centred[i] = Vector128.Create((float)texels[4 * i], texels[4 * i + 1], texels[4 * i + 2], texels[4 * i + 3]) & mask;
            sum += centred[i] / 16f;
        }
        sum.CopyTo(mean);
        Vector128<float> c0 = default, c1 = default, c2 = default, c3 = default;
        for (int i = 0; i < 16; i++)
        {
            var d = centred[i] - sum;
            c0 += d * d[0]; c1 += d * d[1]; c2 += d * d[2]; c3 += d * d[3];
        }
        Span<float> diagonal = [c0[0], c1[1], c2[2], c3[3]];
        // Power iteration from the largest diagonal entry. Uniform blocks keep a zero axis.
        axis.Clear();
        int start = 0;
        for (int c = 1; c < channels; c++) if (diagonal[c] > diagonal[start]) start = c;
        axis[start] = 1;
        Span<float> next = stackalloc float[4];
        for (int iteration = 0; iteration < 8; iteration++)
        {
            // The matrix is symmetric, so its rows are also its columns.
            (Vector128<float>.Zero + c0 * axis[0] + c1 * axis[1] + c2 * axis[2] + c3 * axis[3]).CopyTo(next);
            float length = 0;
            for (int c = 0; c < channels; c++) length += next[c] * next[c];
            if (length < 1e-12f) { axis.Clear(); return; }
            length = MathF.Sqrt(length);
            for (int c = 0; c < channels; c++) axis[c] = next[c] / length;
        }
    }

    private static void Extremes(ReadOnlySpan<byte> texels, int channels, Span<float> e0, Span<float> e1)
    {
        Span<float> mean = stackalloc float[4], axis = stackalloc float[4];
        Axis(texels, channels, mean, axis);
        float lo = float.MaxValue, hi = float.MinValue;
        for (int i = 0; i < 16; i++)
        {
            float t = 0;
            for (int c = 0; c < channels; c++) t += (texels[4 * i + c] - mean[c]) * axis[c];
            lo = Math.Min(lo, t);
            hi = Math.Max(hi, t);
        }
        for (int c = 0; c < 4; c++)
        {
            e0[c] = Math.Clamp(mean[c] + axis[c] * lo, 0, 255);
            e1[c] = Math.Clamp(mean[c] + axis[c] * hi, 0, 255);
        }
    }

    // Least-squares endpoints for fixed interpolation weights (0..64) of every texel.
    private static void Refit(ReadOnlySpan<byte> texels, ReadOnlySpan<int> weights, int channels, Span<float> e0, Span<float> e1)
    {
        float aa = 0, ab = 0, bb = 0;
        Span<float> ax = stackalloc float[4], bx = stackalloc float[4];
        for (int i = 0; i < 16; i++)
        {
            float b = weights[i] / 64f, a = 1 - b;
            aa += a * a; ab += a * b; bb += b * b;
            for (int c = 0; c < channels; c++) { ax[c] += a * texels[4 * i + c]; bx[c] += b * texels[4 * i + c]; }
        }
        float det = aa * bb - ab * ab;
        if (MathF.Abs(det) < 1e-6f) return;
        for (int c = 0; c < channels; c++)
        {
            e0[c] = Math.Clamp((ax[c] * bb - bx[c] * ab) / det, 0, 255);
            e1[c] = Math.Clamp((bx[c] * aa - ax[c] * ab) / det, 0, 255);
        }
    }

    private static void Bc7(ReadOnlySpan<byte> texels, Span<byte> block)
    {
        Span<float> f0 = stackalloc float[4], f1 = stackalloc float[4];
        Extremes(texels, 4, f0, f1);
        Span<int> q0 = stackalloc int[4], q1 = stackalloc int[4], indices = stackalloc int[16], weights = stackalloc int[16];
        Span<int> best0 = stackalloc int[4], best1 = stackalloc int[4], bestIndices = stackalloc int[16];
        Span<int> palette = stackalloc int[64];
        int bestP0 = 0, bestP1 = 0;
        long bestError = long.MaxValue;
        for (int pass = 0; pass < 3; pass++)
        {
            int p0 = Quantize(f0, q0), p1 = Quantize(f1, q1);
            for (int k = 0; k < 16; k++)
            {
                int w = TextureCodecs.Bc7Weights[k];
                for (int c = 0; c < 4; c++)
                    palette[4 * k + c] = ((64 - w) * (q0[c] << 1 | p0) + w * (q1[c] << 1 | p1) + 32) >> 6;
            }
            long error = Assign(texels, palette, 16, indices);
            if (error < bestError)
            {
                bestError = error;
                q0.CopyTo(best0); q1.CopyTo(best1); indices.CopyTo(bestIndices);
                (bestP0, bestP1) = (p0, p1);
            }
            if (error == 0) break;
            for (int i = 0; i < 16; i++) weights[i] = TextureCodecs.Bc7Weights[indices[i]];
            Refit(texels, weights, 4, f0, f1);
        }

        // The first index has an implied leading zero.
        if (bestIndices[0] >= 8)
        {
            for (int c = 0; c < 4; c++) (best0[c], best1[c]) = (best1[c], best0[c]);
            (bestP0, bestP1) = (bestP1, bestP0);
            for (int i = 0; i < 16; i++) bestIndices[i] = 15 - bestIndices[i];
        }
        UInt128 bits = 1 << 6;
        for (int c = 0; c < 4; c++)
            bits |= (UInt128)(uint)best0[c] << (7 + 14 * c) | (UInt128)(uint)best1[c] << (14 + 14 * c);
        bits |= (UInt128)(uint)bestP0 << 63 | (UInt128)(uint)bestP1 << 64 | (UInt128)(uint)bestIndices[0] << 65;
        for (int i = 1; i < 16; i++) bits |= (UInt128)(uint)bestIndices[i] << (64 + 4 * i);
        BinaryPrimitives.WriteUInt64LittleEndian(block, (ulong)bits);
        BinaryPrimitives.WriteUInt64LittleEndian(block[8..], (ulong)(bits >> 64));

        // Choose the shared low bit that best represents the four channels.
        static int Quantize(ReadOnlySpan<float> value, Span<int> q)
        {
            float best = float.MaxValue;
            int bestBit = 0;
            for (int p = 0; p < 2; p++)
            {
                float error = 0;
                for (int c = 0; c < 4; c++)
                {
                    int v = Math.Clamp((int)MathF.Round((value[c] - p) / 2), 0, 127) * 2 + p;
                    error += (v - value[c]) * (v - value[c]);
                }
                if (error < best) { best = error; bestBit = p; }
            }
            for (int c = 0; c < 4; c++) q[c] = Math.Clamp((int)MathF.Round((value[c] - bestBit) / 2), 0, 127);
            return bestBit;
        }
    }

    // Nearest palette entry for each texel by squared RGBA distance. The first of equal entries wins.
    private static long Assign(ReadOnlySpan<byte> texels, ReadOnlySpan<int> palette, int count, Span<int> indices)
    {
        // Eight entries per vector, one vector per channel. Short palettes repeat entry zero, which never wins a tie.
        Span<Vector256<int>> lanes = stackalloc Vector256<int>[8];
        var scalars = MemoryMarshal.Cast<Vector256<int>, int>(lanes);
        for (int k = 0; k < 16; k++)
            for (int c = 0; c < 4; c++) scalars[(k >> 3) * 32 + c * 8 + (k & 7)] = palette[(k < count ? 4 * k : 0) + c];
        var order = Vector256.Create(0, 1, 2, 3, 4, 5, 6, 7);
        long total = 0;
        for (int i = 0; i < 16; i++)
        {
            var r = Vector256.Create((int)texels[4 * i]);
            var g = Vector256.Create((int)texels[4 * i + 1]);
            var b = Vector256.Create((int)texels[4 * i + 2]);
            var a = Vector256.Create((int)texels[4 * i + 3]);
            // The low four bits hold the entry, so the smallest key is the nearest entry with the lowest index.
            var best = Keys(lanes[0], lanes[1], lanes[2], lanes[3], r, g, b, a) | order;
            if (count > 8) best = Vector256.Min(best, Keys(lanes[4], lanes[5], lanes[6], lanes[7], r, g, b, a) | (order + Vector256.Create(8)));
            var half = Vector128.Min(best.GetLower(), best.GetUpper());
            half = Vector128.Min(half, Vector128.Shuffle(half, Vector128.Create(2, 3, 0, 1)));
            int key = Math.Min(half[0], half[1]);
            indices[i] = key & 15;
            total += key >> 4;
        }
        return total;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Vector256<int> Keys(Vector256<int> pr, Vector256<int> pg, Vector256<int> pb, Vector256<int> pa,
            Vector256<int> r, Vector256<int> g, Vector256<int> b, Vector256<int> a)
        {
            pr -= r; pg -= g; pb -= b; pa -= a;
            return (pr * pr + pg * pg + pb * pb + pa * pa) << 4;
        }
    }

    private static void Bc4(ReadOnlySpan<byte> texels, int channel, Span<byte> block)
    {
        int lo = 255, hi = 0;
        for (int i = 0; i < 16; i++) { lo = Math.Min(lo, texels[4 * i + channel]); hi = Math.Max(hi, texels[4 * i + channel]); }
        Span<int> palette = stackalloc int[8];
        // The eight-value mode needs red0 > red1. A uniform block uses index 0 of either mode.
        TextureCodecs.Bc4Palette(hi, lo, palette);
        ulong indices = 0;
        for (int i = 0; i < 16; i++)
        {
            int v = texels[4 * i + channel], best = 0;
            for (int k = 1; k < 8; k++)
                if (Math.Abs(palette[k] - v) < Math.Abs(palette[best] - v)) best = k;
            indices |= (ulong)best << (3 * i);
        }
        BinaryPrimitives.WriteUInt64LittleEndian(block, (uint)hi | (ulong)(uint)lo << 8 | indices << 16);
    }

    // ETC pixel i = x * 4 + y. Subblock 0 is the left half, or the top half when flipped.
    private static void Etc(ReadOnlySpan<byte> texels, Span<byte> block)
    {
        ulong best = 0;
        long bestError = long.MaxValue;
        Span<float> average = stackalloc float[6];
        Span<int> q = stackalloc int[6], expanded = stackalloc int[6];
        for (int flip = 0; flip < 2; flip++)
        {
            average.Clear();
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 4; y++)
                {
                    int sub = Sub(x, y, flip);
                    for (int c = 0; c < 3; c++) average[3 * sub + c] += texels[4 * (y * 4 + x) + c] / 8f;
                }
            for (int differential = 0; differential < 2; differential++)
            {
                ulong word = (ulong)differential << 33 | (ulong)flip << 32;
                for (int c = 0; c < 3; c++)
                {
                    int shift = 59 - 8 * c;
                    if (differential == 0)
                    {
                        q[c] = (int)MathF.Round(average[c] * 15 / 255);
                        q[3 + c] = (int)MathF.Round(average[3 + c] * 15 / 255);
                        expanded[c] = q[c] * 17;
                        expanded[3 + c] = q[3 + c] * 17;
                        word |= (ulong)q[c] << (shift + 1) | (ulong)q[3 + c] << (shift - 3);
                    }
                    else
                    {
                        int first = (int)MathF.Round(average[c] * 31 / 255);
                        int delta = Math.Clamp((int)MathF.Round(average[3 + c] * 31 / 255) - first, -4, 3);
                        expanded[c] = first << 3 | first >> 2;
                        expanded[3 + c] = (first + delta) << 3 | (first + delta) >> 2;
                        word |= (ulong)first << shift | (ulong)(delta & 7) << (shift - 3);
                    }
                }
                long error = 0;
                for (int sub = 0; sub < 2; sub++)
                {
                    long subError = long.MaxValue;
                    ulong subBits = 0;
                    for (int table = 0; table < 8; table++)
                    {
                        long tableError = 0;
                        ulong bits = (ulong)table << (sub == 0 ? 37 : 34);
                        for (int x = 0; x < 4; x++)
                            for (int y = 0; y < 4; y++)
                            {
                                if (Sub(x, y, flip) != sub) continue;
                                int i = x * 4 + y, chosen = 0;
                                long pixel = long.MaxValue;
                                for (int index = 0; index < 4; index++)
                                {
                                    int m = TextureCodecs.EtcModifier(table, index);
                                    long e = 0;
                                    for (int c = 0; c < 3; c++)
                                    {
                                        int d = Math.Clamp(expanded[3 * sub + c] + m, 0, 255) - texels[4 * (y * 4 + x) + c];
                                        e += d * d;
                                    }
                                    if (e < pixel) { pixel = e; chosen = index; }
                                }
                                tableError += pixel;
                                bits |= (ulong)(chosen >> 1) << (16 + i) | (ulong)(chosen & 1) << i;
                            }
                        if (tableError < subError) { subError = tableError; subBits = bits; }
                    }
                    error += subError;
                    word |= subBits;
                }
                if (error < bestError) { bestError = error; best = word; }
            }
        }
        BinaryPrimitives.WriteUInt64BigEndian(block, best);

        static int Sub(int x, int y, int flip) => (flip == 0 ? x : y) >= 2 ? 1 : 0;
    }

    // EAC with 8-bit alpha, or R11 when eleven is true. Each table tries the two nearest multipliers
    // that span the block's range, centred on its midpoint.
    private static void Eac(ReadOnlySpan<byte> texels, int channel, bool eleven, Span<byte> block)
    {
        Span<int> target = stackalloc int[16];
        int lo = int.MaxValue, hi = int.MinValue;
        for (int i = 0; i < 16; i++)
        {
            int v = texels[4 * i + channel];
            target[i] = eleven ? (v * 2047 + 127) / 255 : v;
            lo = Math.Min(lo, target[i]);
            hi = Math.Max(hi, target[i]);
        }
        // In R11 units of eight, value = base + modifier * multiplier, before the +4 offset.
        float scale = eleven ? 8 : 1, offset = eleven ? 4 : 0;
        ulong best = 0;
        long bestError = long.MaxValue;
        for (int table = 0; table < 16 && bestError > 0; table++)
        {
            int minMod = int.MaxValue, maxMod = int.MinValue;
            for (int k = 0; k < 8; k++) { minMod = Math.Min(minMod, TextureCodecs.EacModifiers[table, k]); maxMod = Math.Max(maxMod, TextureCodecs.EacModifiers[table, k]); }
            float ideal = (hi - lo) / scale / (maxMod - minMod);
            for (int m = Math.Max(1, (int)MathF.Floor(ideal)); m <= Math.Clamp((int)MathF.Ceiling(ideal), 1, 15); m++)
            {
                int baseValue = Math.Clamp((int)MathF.Round(((lo + hi) / 2f - offset) / scale - (maxMod + minMod) * m / 2f), 0, 255);
                long error = 0;
                ulong indices = 0;
                for (int x = 0; x < 4; x++)
                    for (int y = 0; y < 4; y++)
                    {
                        int i = x * 4 + y, t = target[y * 4 + x], chosen = 0;
                        long pixel = long.MaxValue;
                        for (int k = 0; k < 8; k++)
                        {
                            long d = TextureCodecs.EacValue(baseValue, m, table, k, eleven) - t;
                            if (d * d < pixel) { pixel = d * d; chosen = k; }
                        }
                        error += pixel;
                        indices |= (ulong)chosen << (45 - 3 * i);
                    }
                if (error < bestError)
                {
                    bestError = error;
                    best = (ulong)baseValue << 56 | (ulong)m << 52 | (ulong)table << 48 | indices;
                }
            }
        }
        BinaryPrimitives.WriteUInt64BigEndian(block, best);
    }

    private static readonly (int[] Unquantized, int[] Nearest)[] AstcColors = BuildAstcColors();

    private static (int[], int[])[] BuildAstcColors()
    {
        var tables = new (int[], int[])[TextureCodecs.Astc.Ranges.Length];
        for (int range = 4; range < tables.Length; range++)
        {
            int levels = TextureCodecs.Astc.Ranges[range].Levels;
            var unquantized = new int[levels];
            for (int v = 0; v < levels; v++) unquantized[v] = TextureCodecs.Astc.UnquantizeColor(range, v);
            var nearest = new int[256];
            for (int x = 0; x < 256; x++)
            {
                int best = 0;
                for (int v = 1; v < levels; v++)
                    if (Math.Abs(unquantized[v] - x) < Math.Abs(unquantized[best] - x)) best = v;
                nearest[x] = best;
            }
            tables[range] = (unquantized, nearest);
        }
        return tables;
    }

    // Opaque blocks use RGB endpoints. Others use RGBA. Each tries weight precisions that trade
    // weight levels against endpoint precision and keeps the lowest error.
    private static void Astc(ReadOnlySpan<byte> texels, Span<byte> block)
    {
        bool opaque = true;
        for (int i = 0; i < 16; i++) opaque &= texels[4 * i + 3] == 255;
        ReadOnlySpan<int> options = opaque ? [4, 3] : [4, 3, 2];
        int cem = opaque ? 8 : 12, values = opaque ? 6 : 8, channels = opaque ? 3 : 4;
        Span<byte> candidate = stackalloc byte[16];
        long bestError = long.MaxValue;
        foreach (int weightBits in options)
        {
            candidate.Clear();
            long error = AstcBlock(texels, weightBits, cem, values, channels, candidate);
            if (error < bestError)
            {
                bestError = error;
                candidate.CopyTo(block);
            }
        }
    }

    private static long AstcBlock(ReadOnlySpan<byte> texels, int weightBits, int cem, int values, int channels, Span<byte> block)
    {
        int range = TextureCodecs.Astc.ColorRange(values, 128 - 17 - 16 * weightBits);
        var (unquantized, nearest) = AstcColors[range];
        int levels = 1 << weightBits;
        Span<float> f0 = stackalloc float[4], f1 = stackalloc float[4];
        Extremes(texels, channels, f0, f1);
        if (channels == 3) f0[3] = f1[3] = 255;
        Span<int> encoded = stackalloc int[8], decoded = stackalloc int[8], e0 = stackalloc int[4], e1 = stackalloc int[4];
        Span<int> palette = stackalloc int[128], indices = stackalloc int[16], weights = stackalloc int[16];
        Span<int> bestEncoded = stackalloc int[8], bestIndices = stackalloc int[16];
        long bestError = long.MaxValue;
        for (int pass = 0; pass < 3; pass++)
        {
            for (int c = 0; c < values / 2; c++)
            {
                encoded[2 * c] = nearest[(int)MathF.Round(f0[c])];
                encoded[2 * c + 1] = nearest[(int)MathF.Round(f1[c])];
            }
            for (int i = 0; i < values; i++) decoded[i] = unquantized[encoded[i]];
            // Keep the second endpoint's RGB sum at least as large, so the decoder skips blue contraction.
            if (decoded[1] + decoded[3] + decoded[5] < decoded[0] + decoded[2] + decoded[4])
                for (int c = 0; c < values / 2; c++)
                {
                    (encoded[2 * c], encoded[2 * c + 1]) = (encoded[2 * c + 1], encoded[2 * c]);
                    (decoded[2 * c], decoded[2 * c + 1]) = (decoded[2 * c + 1], decoded[2 * c]);
                }
            if (values == 6) decoded[6] = decoded[7] = 255;
            TextureCodecs.Astc.Endpoints(decoded, e0, e1);
            for (int k = 0; k < levels; k++)
            {
                int w = TextureCodecs.Astc.UnquantizeWeight(weightBits, k);
                for (int c = 0; c < 4; c++)
                {
                    int a = e0[c] << 8 | e0[c], b = e1[c] << 8 | e1[c];
                    palette[4 * k + c] = ((a * (64 - w) + b * w + 32) >> 6) >> 8;
                }
            }
            long error = Assign(texels, palette, levels, indices);
            if (error < bestError)
            {
                bestError = error;
                encoded.CopyTo(bestEncoded);
                indices.CopyTo(bestIndices);
            }
            if (error == 0) break;
            for (int i = 0; i < 16; i++) weights[i] = TextureCodecs.Astc.UnquantizeWeight(weightBits, indices[i]);
            // Refit against the endpoint order used for these weights.
            for (int c = 0; c < 4; c++) { f0[c] = e0[c]; f1[c] = e1[c]; }
            Refit(texels, weights, channels, f0, f1);
        }

        int position = 0;
        TextureCodecs.Astc.Write(block, ref position, TextureCodecs.Astc.BlockMode(weightBits), 11, false);
        TextureCodecs.Astc.Write(block, ref position, 0, 2, false);
        TextureCodecs.Astc.Write(block, ref position, cem, 4, false);
        TextureCodecs.Astc.Encode(block, 17, range, bestEncoded[..values], false);
        TextureCodecs.Astc.Encode(block, 0, weightBits switch { 2 => 2, 3 => 5, _ => 8 }, bestIndices, true);
        return bestError;
    }
}
