using System.Numerics;
using System.Collections;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The mountains on the horizon: the Teton Range as the U.S. Geological Survey measured it. Art/summits.py laid the elevations
/// out on rings around the climber and kept what she can see. Vertex colors carry snow, openness and the height of the ridge
/// towards the sunrise, which holds the first light off.
/// </summary>
internal static class Range
{
    public static Mesh[] Build(ShaderMaterial shading)
    {
        using var stream = Scenes.Open("summits.bin")!;
        using var r = new BinaryReader(stream);
        int turns = r.ReadInt32(), rings = r.ReadInt32();
        float near = r.ReadSingle(), grow = r.ReadSingle(), low = r.ReadSingle(), scale = r.ReadSingle();
        int count = (int)r.ReadSingle();
        var there = new BitArray(r.ReadBytes((turns * rings + 7) / 8));
        var high = r.ReadBytes(count * 2);
        byte[] east = r.ReadBytes(count), south = r.ReadBytes(count), snow = r.ReadBytes(count), open = r.ReadBytes(count), ridge = r.ReadBytes(count);
        // Eight parts, so that a camera draws the ones it looks at.
        const int Parts = 8;
        var vertices = new List<Vertex>[Parts];
        var indices = new List<uint>[Parts];
        for (int i = 0; i < Parts; i++) (vertices[i], indices[i]) = ([], []);
        int part = turns / Parts;
        // The place of a point in the lists of its part, for this ring and the one before. The first column of a part is in both.
        var (last, now) = (new int[Parts * (part + 1)], new int[Parts * (part + 1)]);
        Array.Fill(last, -1);
        float radius = near;
        for (int j = 0, n = 0; j < rings; j++, radius *= grow)
        {
            Array.Fill(now, -1);
            float drop = radius;
            for (int i = 0; i < turns; i++)
            {
                if (!there[j * turns + i]) continue;
                var (sin, cos) = SinCos(i * Tau / turns);
                float x = (east[n] - 128) / 127f, z = (south[n] - 128) / 127f;
                var vertex = new Vertex(new(sin * drop, low + (high[n * 2] | high[n * 2 + 1] << 8) * scale, -cos * drop), new(x, Sqrt(Max(.01f, 1 - x * x - z * z)), z),
                    new(snow[n] / 255f, open[n] / 255f, ridge[n] / 255f, 1), default);
                n++;
                Add(i / part, i % part, vertex);
                if (i % part == 0) Add((i / part + Parts - 1) % Parts, part, vertex);
            }
            if (j > 0)
                for (int p = 0; p < Parts; p++)
                    for (int i = 0, k = p * (part + 1); i < part; i++, k++)
                    {
                        int a = last[k], b = last[k + 1], c = now[k], d = now[k + 1];
                        if (a >= 0 && b >= 0 && c >= 0) indices[p].AddRange([(uint)a, (uint)b, (uint)c]);
                        if (b >= 0 && d >= 0 && c >= 0) indices[p].AddRange([(uint)b, (uint)d, (uint)c]);
                    }
            (last, now) = (now, last);
        }
        return [.. Enumerable.Range(0, Parts).Where(p => indices[p].Count > 0).Select(p => new Mesh([.. vertices[p]], [.. indices[p]]) { Shading = shading })];

        void Add(int p, int column, Vertex vertex)
        {
            now[p * (part + 1) + column] = vertices[p].Count;
            vertices[p].Add(vertex);
        }
    }
}
