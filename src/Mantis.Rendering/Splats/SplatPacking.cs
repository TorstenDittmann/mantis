using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// The compact form of splats. A splat has four words: position 11-10-11 in the box of its block, rotation as the
/// smallest three components 10-10-10 with the index of the largest in the top bits, logarithm of the scales 11-10-11
/// in the range of the block, and color and opacity 8-8-8-8. splats-decode.wgsl holds the other side.
/// </summary>
internal static class SplatPacking
{
    public static void Pack(SplatSource source, int first, int degree, int block, uint[] headers, uint[] splats, uint[] harmonics)
    {
        int count = Math.Min(SplatCloud.BlockSize, source.Count - first);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity), low = min, high = max;
        // Nothing thinner than a hundred-thousandth of the widest splat: its thickness cannot be seen, but it would take up the range.
        float widest = 1e-9f, thinnest = float.PositiveInfinity, view = 0;
        for (int i = first; i < first + count; i++)
        {
            (min, max) = (Vector3.Min(min, source.Positions[i]), Vector3.Max(max, source.Positions[i]));
            (low, high) = (Vector3.Min(low, source.Colors[i]), Vector3.Max(high, source.Colors[i]));
            var s = source.Scales[i];
            widest = MathF.Max(widest, MathF.Max(s.X, MathF.Max(s.Y, s.Z)));
            thinnest = MathF.Min(thinnest, MathF.Min(s.X, MathF.Min(s.Y, s.Z)));
        }
        thinnest = MathF.Max(thinnest, widest * 1e-5f);
        int all = SplatHarmonics.Count(source.Degree), kept = SplatHarmonics.Count(degree), words = SplatCloud.HarmonicWords(degree);
        for (int i = first; i < first + count; i++)
            foreach (var h in source.Harmonics.AsSpan(i * all, kept))
                view = MathF.Max(view, MathF.Max(MathF.Abs(h.X), MathF.Max(MathF.Abs(h.Y), MathF.Abs(h.Z))));
        var header = new SplatCloud.Header(min, MathF.Log(thinnest), max - min, MathF.Log(widest) - MathF.Log(thinnest), low, view, high - low, (uint)count);
        MemoryMarshal.Cast<uint, SplatCloud.Header>(headers)[block] = header;
        for (int i = 0; i < count; i++)
        {
            int from = first + i, slot = block * SplatCloud.BlockSize + i;
            var at = splats.AsSpan(slot * SplatCloud.SplatWords, SplatCloud.SplatWords);
            var s = Vector3.Max(source.Scales[from], new(thinnest));
            var logs = new Vector3(MathF.Log(s.X), MathF.Log(s.Y), MathF.Log(s.Z)) - new Vector3(header.ScaleMin);
            var color = Over(source.Colors[from] - low, header.ColorSize);
            at[0] = Pack11(Over(source.Positions[from] - min, header.Size));
            at[1] = PackRotation(source.Rotations[from]);
            at[2] = Pack11(Over(logs, new(header.ScaleRange)));
            at[3] = Unit(color.X, 255) | Unit(color.Y, 255) << 8 | Unit(color.Z, 255) << 16 | Unit(source.Opacities[from], 255) << 24;
            var bytes = MemoryMarshal.AsBytes(harmonics.AsSpan(slot * words, words));
            for (int k = 0; k < kept; k++)
                for (int c = 0; c < 3; c++)
                    bytes[3 * k + c] = (byte)(128 + (view > 0 ? (int)MathF.Round(Math.Clamp(source.Harmonics[from * all + k][c] / view, -1, 1) * 127) : 0));
        }
    }

    private static Vector3 Over(Vector3 v, Vector3 size) => new(size.X > 0 ? v.X / size.X : 0, size.Y > 0 ? v.Y / size.Y : 0, size.Z > 0 ? v.Z / size.Z : 0);
    private static uint Unit(float value, float steps) => (uint)MathF.Round(Math.Clamp(value, 0, 1) * steps);
    private static uint Pack11(Vector3 v) => Unit(v.X, 2047) | Unit(v.Y, 1023) << 11 | Unit(v.Z, 2047) << 21;
    private static Vector3 Unpack11(uint v) => new((v & 2047) / 2047f, (v >> 11 & 1023) / 1023f, (v >> 21) / 2047f);

    internal static uint PackRotation(Quaternion q)
    {
        Span<float> v = [q.X, q.Y, q.Z, q.W];
        int largest = 0;
        for (int i = 1; i < 4; i++) if (MathF.Abs(v[i]) > MathF.Abs(v[largest])) largest = i;
        float sign = v[largest] < 0 ? -1 : 1;
        uint packed = (uint)largest << 30;
        for (int i = 0, bit = 0; i < 4; i++)
        {
            if (i == largest) continue;
            packed |= Unit(sign * v[i] * .70710678f + .5f, 1023) << bit;
            bit += 10;
        }
        return packed;
    }

    internal static Quaternion UnpackRotation(uint packed)
    {
        Span<float> v = stackalloc float[4];
        int largest = (int)(packed >> 30);
        float sum = 0;
        for (int i = 0, bit = 0; i < 4; i++)
        {
            if (i == largest) continue;
            v[i] = ((packed >> bit & 1023) / 1023f - .5f) * 1.41421356f;
            sum += v[i] * v[i];
            bit += 10;
        }
        v[largest] = MathF.Sqrt(MathF.Max(0, 1 - sum));
        return Quaternion.Normalize(new(v[0], v[1], v[2], v[3]));
    }

    public static SplatSource Unpack(SplatCloud cloud, int level)
    {
        var slots = new List<int>();
        var headers = MemoryMarshal.Cast<uint, SplatCloud.Header>(cloud.Blocks);
        foreach (var group in cloud.Groups)
        {
            int own = Math.Min(level, SplatCloud.MaxLevels - 1);
            while (group.Levels[own].Blocks == 0) own--;
            for (int b = group.Levels[own].First; b < group.Levels[own].First + group.Levels[own].Blocks; b++)
                for (int i = 0; i < headers[b].Count; i++) slots.Add(b * SplatCloud.BlockSize + i);
        }
        int count = slots.Count, each = SplatHarmonics.Count(cloud.Degree), words = SplatCloud.HarmonicWords(cloud.Degree);
        var (positions, rotations, scales) = (new Vector3[count], new Quaternion[count], new Vector3[count]);
        var (opacities, colors, harmonics) = (new float[count], new Vector3[count], new Vector3[count * each]);
        for (int i = 0; i < count; i++)
        {
            var h = headers[slots[i] / SplatCloud.BlockSize];
            var at = cloud.Splats.AsSpan(slots[i] * SplatCloud.SplatWords, SplatCloud.SplatWords);
            var logs = new Vector3(h.ScaleMin) + Unpack11(at[2]) * h.ScaleRange;
            positions[i] = h.Min + Unpack11(at[0]) * h.Size;
            rotations[i] = UnpackRotation(at[1]);
            scales[i] = new(MathF.Exp(logs.X), MathF.Exp(logs.Y), MathF.Exp(logs.Z));
            colors[i] = h.ColorMin + new Vector3(at[3] & 255, at[3] >> 8 & 255, at[3] >> 16 & 255) / 255 * h.ColorSize;
            opacities[i] = (at[3] >> 24) / 255f;
            var bytes = MemoryMarshal.AsBytes(cloud.Harmonics.AsSpan(slots[i] * words, words));
            for (int k = 0; k < each; k++)
                harmonics[i * each + k] = new Vector3(bytes[3 * k] - 128, bytes[3 * k + 1] - 128, bytes[3 * k + 2] - 128) / 127 * h.HarmonicRange;
        }
        return new(positions, rotations, scales, opacities, colors, harmonics) { Linear = cloud.Linear };
    }
}
