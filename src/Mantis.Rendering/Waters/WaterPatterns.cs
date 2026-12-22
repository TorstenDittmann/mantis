namespace Mantis.Rendering;

// The small structure of water, as one tiling picture: slopes of short waves in red and green, foam in blue and a web
// of focused light in alpha.
internal static class WaterPatterns
{
    private const int Size = 256, Mask = Size - 1;
    private static Atlas? _grain;

    public static TextureMap Grain => new(_grain ??= Create());

    private static Atlas Create()
    {
        var random = new Random(7);
        var pixels = new byte[Size * Size * 4];
        var sine = new float[Size];
        for (int i = 0; i < Size; i++) sine[i] = MathF.Sin(i * MathF.Tau / Size);

        // Waves in all directions whose lengths divide the picture. Shorter ones are lower.
        float[] slopeX = new float[Size * Size], slopeZ = new float[Size * Size];
        for (int wave = 0; wave < 28; wave++)
        {
            float length = 3 * MathF.Pow(9, wave / 27f), turn = random.NextSingle() * MathF.Tau;
            int fx = (int)MathF.Round(length * MathF.Cos(turn)), fz = (int)MathF.Round(length * MathF.Sin(turn)), phase = random.Next(Size);
            if (fx == 0 && fz == 0) continue;
            float strength = MathF.Pow(length, -.35f), scale = strength / MathF.Sqrt(fx * fx + fz * fz);
            for (int z = 0, at = 0; z < Size; z++)
                for (int x = 0; x < Size; x++, at++)
                {
                    float s = sine[(fx * x + fz * z + phase) & Mask];
                    slopeX[at] += s * fx * scale;
                    slopeZ[at] += s * fz * scale;
                }
        }
        float most = 0;
        for (int i = 0; i < slopeX.Length; i++) most = MathF.Max(most, MathF.Max(MathF.Abs(slopeX[i]), MathF.Abs(slopeZ[i])));

        // Foam: bubbles of two sizes that thin out between patches.
        var foam = new float[Size * Size];
        var large = Cells(9, random, slopeX, slopeZ, 5 / most);
        var small = Cells(26, random, slopeX, slopeZ, 2 / most);
        var patches = Patches(random);
        for (int i = 0; i < foam.Length; i++) foam[i] = .8f * patches[i] - .55f * large[i].Edge - .35f * small[i].Edge;
        // Spread the values evenly, so a threshold draws exactly the share that it asks for.
        var order = new int[foam.Length];
        for (int i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort((float[])foam.Clone(), order);
        for (int rank = 0; rank < order.Length; rank++) pixels[order[rank] * 4 + 2] = (byte)(rank * 256L / order.Length);

        // Light gathers along the borders between lenses.
        var web = Cells(7, random, slopeX, slopeZ, 9 / most);
        for (int i = 0; i < foam.Length; i++)
        {
            float line = MathF.Max(0, 1 - web[i].Edge * 1.15f);
            pixels[i * 4] = (byte)(127.5f + 127 * slopeX[i] / most);
            pixels[i * 4 + 1] = (byte)(127.5f + 127 * slopeZ[i] / most);
            pixels[i * 4 + 3] = (byte)(255 * MathF.Min(1, .12f * line + .95f * line * line * line * line * line));
        }
        return new Atlas(Size, Size, pixels);
    }

    // Distance to the border between the cells around scattered points, in units of the cells.
    private static (float Near, float Edge)[] Cells(int count, Random random, float[] bendX, float[] bendZ, float bend)
    {
        var points = new (float X, float Z)[count * count];
        for (int i = 0; i < points.Length; i++) points[i] = (random.NextSingle(), random.NextSingle());
        var result = new (float, float)[Size * Size];
        float scale = (float)count / Size;
        for (int z = 0, at = 0; z < Size; z++)
            for (int x = 0; x < Size; x++, at++)
            {
                float px = (x + bend * bendX[at]) * scale, pz = (z + bend * bendZ[at]) * scale;
                int cx = (int)MathF.Floor(px), cz = (int)MathF.Floor(pz);
                float first = 9, second = 9;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        var (ox, oz) = points[Wrap(cz + j) * count + Wrap(cx + i)];
                        float dx = cx + i + ox - px, dz = cz + j + oz - pz, d = dx * dx + dz * dz;
                        if (d < first) (first, second) = (d, first);
                        else if (d < second) second = d;
                    }
                (first, second) = (MathF.Sqrt(first), MathF.Sqrt(second));
                result[at] = (first, second - first);
            }
        return result;

        int Wrap(int i) => ((i % count) + count) % count;
    }

    // Smooth noise in four octaves.
    private static float[] Patches(Random random)
    {
        var result = new float[Size * Size];
        for (int octave = 0; octave < 4; octave++)
        {
            int cells = 4 << octave, step = Size / cells;
            float weight = MathF.Pow(.55f, octave);
            var values = new float[cells * cells];
            for (int i = 0; i < values.Length; i++) values[i] = random.NextSingle();
            for (int z = 0, at = 0; z < Size; z++)
                for (int x = 0; x < Size; x++, at++)
                {
                    int i = x / step, j = z / step, i1 = (i + 1) % cells, j1 = (j + 1) % cells;
                    float u = Ease((x % step) / (float)step), v = Ease((z % step) / (float)step);
                    float low = values[j * cells + i] + u * (values[j * cells + i1] - values[j * cells + i]);
                    float high = values[j1 * cells + i] + u * (values[j1 * cells + i1] - values[j1 * cells + i]);
                    result[at] += weight * (low + v * (high - low));
                }
        }
        return result;

        static float Ease(float t) => t * t * (3 - 2 * t);
    }
}
