using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.White;

/// <summary>
/// What closes the gaps between the houses of Tokowa: a path that goes from door to door, and on its outer side hedges that are cut as if with a ruler, and low fences of bamboo.
/// Whoever has forty years of time has a straight hedge. X is east and Z is south, in metres from the middle of the village.
/// </summary>
internal static class Hedges
{
    private static float Dice(int k) => Maker.Dice(k, 1370);
    // One place before each door, the way one goes round.
    private static readonly Vector2[] Doors = [new(-18.4f, -14.6f), new(-15.2f, -5.5f), new(-14.8f, 3.2f), new(-16.6f, 10.2f), new(-21.2f, 15.6f), new(-10.6f, 19.2f), new(-.5f, 18.6f), new(10.2f, 18.3f), new(20.0f, 17.4f), new(28.4f, 12.9f), new(26.8f, 2.0f), new(19.0f, -10.4f), new(7.8f, -14.4f), new(-5.0f, -17.0f)];
    private static readonly Lazy<Vector2[]> Ring = new(() => { int n = Doors.Length; Vector2 D(int i) => Doors[(i % n + n) % n]; return [.. Enumerable.Range(0, n * 8 + 1).Select(k => { int i = k / 8; float t = k % 8 / 8f; Vector2 a = D(i - 1), b = D(i), c = D(i + 1), d = D(i + 2); return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); })]; });
    /// <summary>How far a point is from the path between the doors.</summary>
    public static float FromPath(float x, float z) { var p = new Vector2(x, z); float best = 99; var line = Ring.Value; for (int i = 0; i + 1 < line.Length; i++) { var d = line[i + 1] - line[i]; float t = Math.Clamp(Vector2.Dot(p - line[i], d) / d.LengthSquared(), 0, 1); best = Min(best, Vector2.Distance(p, line[i] + d * t)); } return best; }

    /// <summary>Where a hedge or a fence stands: from one point to the next, and whether it is a hedge.</summary>
    private static readonly Lazy<(Vector2 A, Vector2 B, bool Green, int Row)[]> Runs = new(() =>
    {
        var line = Ring.Value; var all = new List<(Vector2, Vector2, bool, int)>(); int row = 0; bool open = false; Vector2? from = null; var middle = Isle.Of("tokowa").At;
        for (int i = 0; i + 1 < line.Length; i++) for (int k = 0; k < 2; k++)
        {
            var d = Vector2.Normalize(line[i + 1] - line[i]); var p = Vector2.Lerp(line[i], line[i + 1], k / 2f) + new Vector2(d.Y, -d.X) * -1.75f; bool free = Yard.Free(p.X, p.Y) && Isle.RoadOff(middle.X + p.X, middle.Z + p.Y) > 3.1f && Tokowa.Trodden(p) > 1.0f;
            if (free && from is { } was) { all.Add((was, p, row % 2 == 0, row)); open = true; } else if (!free && open) { row++; open = false; } from = free ? p : null;
        }
        // One step alone is not a fence.
        return [.. all.GroupBy(r => r.Item4).Where(g => g.Count() >= 3).SelectMany((g, i) => g.Select(r => (r.Item1, r.Item2, i % 2 == 0, i)))];
    });

    private const float High = .92f, Deep = .30f;
    private static readonly Look Leaf = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.115f, .19f, .045f, .25f), Thin = new(.10f, .19f, .03f) });
    public static void Make(Maker m, Maker leaves)
    {
        var runs = Runs.Value; foreach (var group in runs.GroupBy(r => r.Row))
        {
            var line = group.Select(r => r.A).Append(group.Last().B).ToArray(); if (group.First().Green) Hedge(m, leaves, line, group.Key); else Fence(m, line);
        }
    }

    /// <summary>A dark box, and on it leaves that have all been cut at the same height.</summary>
    private static void Hedge(Maker m, Maker leaves, Vector2[] line, int seed)
    {
        float all = 0; for (int i = 0; i + 1 < line.Length; i++) all += Vector2.Distance(line[i], line[i + 1]);
        (Vector2 P, Vector2 Side) At(float d) { int i = 0; while (i < line.Length - 2 && d > Vector2.Distance(line[i], line[i + 1])) { d -= Vector2.Distance(line[i], line[i + 1]); i++; } var w = Vector2.Normalize(line[i + 1] - line[i]); return (line[i] + w * d, new(w.Y, -w.X)); }
        Vector3 On(float d, float across, float up) { var (p, s) = At(d); p += s * across; return Yard.P(p.X, p.Y, up); }
        Vector2[] form = [new(-Deep, .06f), new(-Deep, High - .03f), new(-Deep + .03f, High), new(Deep - .03f, High), new(Deep, High - .03f), new(Deep, .06f)]; int steps = Math.Max(2, (int)(all / .8f)); var dark = new Vector4(.16f, .17f, .15f, 1);
        m.Sheet(Leaf, (u, v) => { var f = form[(int)(v * 5 + .5f)]; return On(u * all, f.X * .93f, f.Y - .025f); }, steps, 5, Vector3.UnitY, (u, v) => new(u * all, v * 2), (_, _) => dark, (u, v, _) => { int k = (int)(v * 5 + .5f); var s = At(u * all).Side; return k < 2 ? new(-s.X, 0, -s.Y) : k > 3 ? new(s.X, 0, s.Y) : Vector3.UnitY; });
        foreach (float end in (float[])[.03f, all - .03f]) { Vector3 E(float x, float y) => On(end, x * .93f, y); var to = E(0, 0) - On(all / 2, 0, 0); m.Quad(Leaf, E(-Deep, .06f), E(Deep, .06f), E(Deep, High - .03f), E(-Deep, High - .03f), Vector3.Normalize(to with { Y = 0 }), dark, default, new(.6f, 0), new(.6f, .9f), new(0, .9f)); }
        // Leaves: three out of ten lie on the top, the others on both sides. Here and there one flower that the shears have left.
        int n = (int)(all * 310); for (int i = 0; i < n; i++)
        {
            int k = seed * 5003 + i * 7; float d = Dice(k) * all, pick = Dice(k + 1); var (_, s) = At(d); Vector3 o, at; if (pick < .32f) { o = Vector3.UnitY; at = On(d, (Dice(k + 2) * 2 - 1) * Deep, High); } else { float side = pick < .66f ? -1 : 1; o = new(s.X * side, 0, s.Y * side); at = On(d, side * Deep, .05f + (High - .06f) * Dice(k + 2)); }
            var tilt = Vector3.Normalize(o + new Vector3(Dice(k + 3) - .5f, Dice(k + 4) - .3f, Dice(k + 5) - .5f) * .9f); float turn = Dice(k + 6) * Tau, size = .050f + .030f * Dice(k + 8); var x = Vector3.Normalize(Vector3.Cross(tilt, new(Cos(turn), .3f, Sin(turn)))); var y = Vector3.Cross(tilt, x); at += o * (.030f * (Dice(k + 9) - .75f)); bool flower = Dice(k + 10) > .985f;
            var tone = flower ? new Vector3(6.5f, 3.4f, 14) : Vector3.Lerp(new(.42f, .52f, .40f), new(1.35f, 1.20f, 1.0f), Dice(k + 11) * (.45f + .55f * Math.Clamp(at.Y / High, 0, 1))); if (flower) size *= .8f; leaves.Quad(Leaf, at - x * size, at - y * size * .58f, at + x * size, at + y * size * .58f, tilt, new(tone, 1), default, new(.02f, 0), new(.02f, .02f), new(0, .02f));
        }
    }

    /// <summary>A fence to the knee, of bamboo that has gone grey, with a black cord at each crossing.</summary>
    private static void Fence(Maker m, Vector2[] line)
    {
        float left = 0; for (int i = 0; i + 1 < line.Length; i++)
        {
            var a = line[i]; var b = line[i + 1]; float long_ = Vector2.Distance(a, b); foreach (float up in (float[])[.24f, .56f]) Plain.Pole(m, Yard.P(a.X, a.Y, up), Yard.P(b.X, b.Y, up), .013f, .92f);
            for (; left < long_; left += .30f) { var p = Vector2.Lerp(a, b, left / long_); Plain.Pole(m, Yard.P(p.X, p.Y, -.04f), Yard.P(p.X, p.Y, .72f), .012f, .85f + .25f * Dice((int)(p.X * 37 + p.Y * 11))); foreach (float up in (float[])[.24f, .56f]) m.Turned(Looks.Dark, Yard.P(p.X, p.Y, up), [new(.013f, -.012f), new(.021f, 0), new(.013f, .012f)], null, 5); } left -= long_;
        }
    }

    public static void Solids(Plan plan)
    {
        foreach (var (a, b, green, _) in Runs.Value) { var m = (a + b) / 2; var d = b - a; plan.Box(Yard.On(m.X, m.Y, -.2f), new(green ? Deep * 2 : .10f, (green ? High : .72f) + .2f, d.Length() + .06f), Atan2(d.X, d.Y), new(1, 1, 1, 0)); }
    }
}
