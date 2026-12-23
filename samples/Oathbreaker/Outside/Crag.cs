using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Cliffs, needles and boulders: smooth outlines broken along their joints.</summary>
internal static class Crag
{
    /// <summary>How far broken rock stands out at a point, from about 0 to 1. Beds lie nearly flat and joints stand steep.</summary>
    public static float Depth(Vector3 p, float size, int seed = 0)
    {
        // Rock splits into blocks taller than wide, and its beds dip a little to the east.
        var q = new Vector3(p.X, p.Y * .62f + p.X * .11f, p.Z) / size; q += .22f * new Vector3(Relief.Noise(q * 1.3f, seed + 50), Relief.Noise(q * 1.3f, seed + 51), Relief.Noise(q * 1.3f, seed + 52));
        return Relief.Facets(q, seed, 1.25f);
    }

    /// <summary>One point of a sheet: where it ends up, the smooth normal and how far it stands out, 0 to 1.</summary>
    public static (Vector3 At, Vector3 Normal, float Out) Break(Func<float, float, Vector3> stand, Func<float, float, float> deep, float large, int seed, bool closed, float u, float v)
    {
        var p = stand(u, v); const float e = .004f; float ul = closed ? (u - e + 1) % 1 : Max(0, u - e), ur = closed ? (u + e) % 1 : Min(1, u + e);
        var n = Vector3.Cross(stand(ur, v) - stand(ul, v), stand(u, Min(1, v + e)) - stand(u, Max(0, v - e))); n = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.UnitY;
        float s = .60f * Depth(p, large, seed) + .27f * Depth(p, large * .34f, seed + 9) + .13f * Depth(p, large * .115f, seed + 19); return (p + n * deep(u, v) * (s - .55f), n, s);
    }

    /// <summary>
    /// A sheet of rock. <paramref name="stand"/> gives the smooth place for u and v from 0 to 1, <paramref name="deep"/> how far
    /// the rock may stand out there in metres. Seen from outside, u runs to the right and v up.
    /// </summary>
    /// <param name="large">Size of the largest blocks in metres.</param>
    public static void Sheet(Shape shape, int across, int up, Func<float, float, Vector3> stand, Func<float, float, float> deep, float large, int seed, bool closed = false, float sky = 1)
    {
        int first = shape.Vertices.Count, firstIndex = shape.Indices.Count, w = across + 1; var made = new Vertex[w * (up + 1)];
        void Row(int j)
        {
            for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across, v = j / (float)up; if (closed && i == across) u = 0;
                var (p, n, s) = Break(stand, deep, large, seed, closed, u, v);
                made[j * w + i] = new(p, n, new Skin(Math.Clamp(.25f + 1.15f * s, .2f, 1), Math.Clamp(.5f + (s - .55f) * .9f, 0, 1), 0, sky).Color, default);
            }
        }
        // A boulder is not worth the trouble of sharing it out.
        if (across * up > 1500) Parallel.For(0, up + 1, Row); else for (int j = 0; j <= up; j++) Row(j);
        shape.Vertices.AddRange(made);
        for (int j = 0; j < up; j++) for (int i = 0; i < across; i++)
        {
            uint a = (uint)(first + j * w + i), b = a + 1, d = a + (uint)w, c = d + 1;
            // Split each cell along its shorter side, so that ridges stay sharp.
            if (Vector3.DistanceSquared(made[a - first].Position, made[c - first].Position) <= Vector3.DistanceSquared(made[b - first].Position, made[d - first].Position)) shape.Quad(a, b, c, d); else shape.Quad(b, c, d, a);
        }
        shape.Soften(first, firstIndex);
        if (closed) for (int j = 0; j <= up; j++)
        {
            int a = first + j * w, b = a + across; var n = Vector3.Normalize(shape.Vertices[a].Normal + shape.Vertices[b].Normal); shape.Vertices[a] = shape.Vertices[a] with { Normal = n }; shape.Vertices[b] = shape.Vertices[b] with { Normal = n };
        }
    }

    /// <summary>A tower of rock with sharp edges running up to its peak.</summary>
    public static void Needle(Shape shape, Vector3 foot, Vector3 peak, float wide, float tip, int seed, float cell = 1.6f, float squash = 1, float turn = 0)
    {
        float tall = Vector3.Distance(foot, peak); int across = Math.Clamp((int)(Tau * wide * .8f / cell), 14, 170), up = Math.Clamp((int)(tall / cell), 8, 130); var dice = new Dice(seed, 5); float s1 = dice.Range(0, 6), s2 = dice.Range(0, 6); int ribs = 3 + dice.Pick(3);
        Sheet(shape, across, up, (u, v) =>
        {
            float a = u * Tau, fall = Pow(1 - v, 1.35f), r = tip + (wide - tip) * fall; r *= 1 + .20f * Sin(a * ribs + s1 + v * 1.5f) + .11f * Sin(a * (ribs * 2 + 1) + s2 - v * 2);
            if (v > .985f) r *= .02f;
            float x = Sin(a) * r, z = Cos(a) * r * squash; var m = Vector3.Lerp(foot, peak, v);
            return m + new Vector3(x * Cos(turn) + z * Sin(turn), 0, z * Cos(turn) - x * Sin(turn));
        }, (u, v) => wide * .55f * (.25f + .75f * (1 - v)) * Relief.Smooth(1, .9f, v) + .1f, Max(3, wide * .62f), seed, closed: true);
    }

    /// <summary>A pillar that the weather left standing: steep faces that step back in ledges, a crooked axis and a blunt top. Returns places near the top for what grows there.</summary>
    public static Vector3[] Spire(Shape shape, Vector3 foot, Vector3 peak, float wide, int seed, float cell)
    {
        float tall = Vector3.Distance(foot, peak); int across = Math.Clamp((int)(Tau * wide * .7f / cell), 26, 150), up = Math.Clamp((int)(tall / cell), 24, 120); var dice = new Dice(seed, 6); float steps = dice.Range(6.5f, 9), turn = dice.Range(0, PI), flat = dice.Range(.62f, .85f); var shift = new Vector3(dice.Range(0, 90), dice.Range(0, 90), dice.Range(0, 90));
        Vector3 Stand(float u, float v)
        {
            float a = u * Tau, h = 1 - Pow(1 - v, 1.25f); var way = new Vector3(Sin(a), 0, Cos(a)); float climb = h * steps + .55f * Relief.Noise(way * .9f + shift, seed), step = Floor(climb), back = (step + Relief.Smooth(.66f, 1, climb - step)) / steps, fall = Pow(Math.Clamp(1 - .35f * h - .65f * back, 0, 1), 1.15f), y = h * tall + wide * .34f * Relief.Smooth(.72f, .97f, v) * (Relief.Noise(way * 1.3f + shift, seed + 6) + .5f * Relief.Noise(way * 3.1f + shift, seed + 7));
            float r = wide * (.075f + .925f * fall) * (1 + .34f * Relief.Noise(way * 1.15f + shift + new Vector3(0, y / wide * .35f, 0), seed + 1) + .15f * Relief.Noise(way * 2.9f + shift + new Vector3(0, y / wide * .8f, 0), seed + 2)); if (v > .97f) r *= Max(.02f, 1 - Pow((v - .97f) / .03f, 1.5f));
            var m = Vector3.Lerp(foot, peak, h) + wide * .20f * new Vector3(Relief.Noise(new(h * 2.6f, 1, 0), seed + 3), 0, Relief.Noise(new(h * 2.6f, 5, 0), seed + 4)); float x = way.X * r, z = way.Z * r * flat; return m + new Vector3(x * Cos(turn) + z * Sin(turn), 0, z * Cos(turn) - x * Sin(turn));
        }
        float Deep(float u, float v) => wide * (.15f + .27f * (1 - v)) * Relief.Smooth(1.01f, .95f, v) + .15f; float large = Max(2.4f, wide * .40f); Sheet(shape, across, up, Stand, Deep, large, seed, closed: true);
        return [.. Enumerable.Range(0, 4).Select(k => Break(Stand, Deep, large, seed, true, (k * .29f + .1f) % 1, k == 0 ? .985f : dice.Range(.90f, .965f)).At)];
    }

    /// <summary>A loose rock, half sunk where it lies.</summary>
    public static void Boulder(Shape shape, Vector3 at, Vector3 size, int seed, int level)
    {
        int across = level == 0 ? 22 : level == 1 ? 12 : 7, up = level == 0 ? 14 : level == 1 ? 8 : 5; var turn = Quaternion.CreateFromYawPitchRoll(new Dice(seed).Range(0, 6), new Dice(seed, 1).Swing(.4f), new Dice(seed, 2).Swing(.4f));
        Sheet(shape, across, up, (u, v) =>
        {
            float a = u * Tau, b = (v - .5f) * PI * .998f; return at + Vector3.Transform(new Vector3(Sin(a) * Cos(b), Sin(b), Cos(a) * Cos(b)) * size * .5f, turn);
        }, (u, v) => Min(size.X, Min(size.Y, size.Z)) * .8f, Max(size.X, Max(size.Y, size.Z)) * .55f, seed, closed: true);
    }
}
