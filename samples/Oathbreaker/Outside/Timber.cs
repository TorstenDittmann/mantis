using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Beams, planks, logs, branches, ropes and bars: a section swept along a line, with the grain in its UV.</summary>
internal static class Timber
{
    /// <summary>
    /// Sweep a rounded section along a line given for t from 0 to 1. <paramref name="round"/> is 0 for sharp corners and 1 for a round bar.
    /// The jags break an end into splinters of that length.
    /// </summary>
    public static void Sweep(Shape shape, int level, uint seed, float length, Func<float, Vector3> line, Func<float, Vector3> up, Func<float, Vector2> span, float round, Skin skin, float cell = .3f, float rough = .006f, float jagA = 0, float jagB = 0, bool closed = false)
    {
        var dice = new Dice((int)seed, 77); int bends = Math.Max(1, (int)Ceiling(length / cell / (level == 0 ? 1 : level == 1 ? 2.2f : 5))); if (closed) bends = Math.Max(bends, level == 0 ? 20 : level == 1 ? 12 : 8);
        int arc = round >= 1 ? level == 0 ? 4 : level == 1 ? 3 : 2 : level == 0 ? 3 : 2, face = round < 1 && level == 0 ? 2 : 0; float drift = dice.Range(0, 60);
        // The outline of a section of size one, with sharpness and the share of the way around.
        var outline = new List<(Vector2 At, float Edge)>();
        for (int c = 0; c < 4; c++)
        {
            for (int k = 0; k < arc; k++)
            {
                float a = c * PI / 2 + (round >= 1 ? k / (float)arc : arc == 1 ? .5f : k / (float)(arc - 1)) * PI / 2; outline.Add((new(Cos(a), Sin(a)), round >= 1 ? .5f : .84f));
            }
            for (int k = 1; k <= face; k++) outline.Add((new(100 + c, k / (float)(face + 1)), .5f));
        }
        int n = outline.Count, first = shape.Vertices.Count, firstIndex = shape.Indices.Count, ringSize = n + 1; var centre = new Vector3[bends + 1]; var sides = new Vector3[bends + 1]; var ups = new Vector3[bends + 1]; var along = new Vector3[bends + 1];
        Vector2 Point(int j, Vector2 half, float r)
        {
            var (q, _) = outline[j % n]; Vector2 Corner(Vector2 d, float sx, float sy) => new(sx * (half.X - r) + d.X * r, sy * (half.Y - r) + d.Y * r);
            if (q.X < 50) { int c = j % n / (arc + face); return Corner(q, c is 0 or 3 ? 1 : -1, c < 2 ? 1 : -1); }
            int side = (int)(q.X - 100), at = side * (arc + face); return Vector2.Lerp(Point(at + arc - 1, half, r), Point((at + arc + face) % n, half, r), q.Y);
        }
        for (int i = 0; i <= bends; i++)
        {
            float t = i / (float)bends; const float e = .002f; var p = line(t); var d = Vector3.Normalize(line(closed ? t + e : Min(1, t + e)) - line(closed ? t - e : Max(0, t - e))); var u = up(t); var s = Vector3.Normalize(Vector3.Cross(d, u)); u = Vector3.Cross(s, d); (centre[i], sides[i], ups[i], along[i]) = (p, s, u, d);
            var half = span(t) / 2; float r = round >= 1 ? Min(half.X, half.Y) : Min(half.X, half.Y) * Max(.1f, round), run = 0; var last = Point(0, half, r);
            for (int j = 0; j <= n; j++)
            {
                var q = Point(j, half, r); if (round >= 1) q = outline[j % n].At * half; run += Vector2.Distance(q, last); last = q;
                float bump = level < 2 && rough > 0 ? rough * Relief.Cloud(new(t * length * 2.3f + drift, q.X * 7, q.Y * 7 + drift), 2, 3) : 0, slide = 0; if (q.LengthSquared() > 1e-9f) q += Vector2.Normalize(q) * bump;
                if (i == 0 && jagA > 0) slide = jagA * Relief.Noise(new(q.X * 23, q.Y * 23, drift), 5); if (i == bends && jagB > 0) slide = jagB * Relief.Noise(new(q.X * 23, q.Y * 23, drift), 6);
                shape.Add(p + s * q.X + u * q.Y + d * slide, Vector3.UnitY, (skin with { Edge = outline[j % n].Edge }).Color, new(t * length, run));
            }
        }
        for (int i = 0; i < bends; i++) for (int j = 0; j < n; j++) { uint a = (uint)(first + i * ringSize + j), b = a + 1, d = a + (uint)ringSize, c = d + 1; shape.Quad(a, d, c, b); }
        shape.Soften(first, firstIndex);
        // The seam where the outline closes.
        for (int i = 0; i <= bends; i++) { int a = first + i * ringSize, b = a + n; var m = Vector3.Normalize(shape.Vertices[a].Normal + shape.Vertices[b].Normal + new Vector3(1e-7f)); shape.Vertices[a] = shape.Vertices[a] with { Normal = m }; shape.Vertices[b] = shape.Vertices[b] with { Normal = m }; }
        if (closed) return;
        for (int end = 0; end < 2; end++)
        {
            int ring = end == 0 ? 0 : bends; float sign = end == 0 ? -1 : 1, jag = end == 0 ? jagA : jagB; var half = span(ring / (float)bends) / 2; if (half.X < .004f) continue; var normal = along[ring] * sign; int start = shape.Vertices.Count, startIndex = shape.Indices.Count; var c = (skin with { Stone = -1, Edge = .5f }).Color;
            uint middle = shape.Add(centre[ring] + normal * jag * .4f, normal, c, new(.01f, .02f)); int rim = shape.Vertices.Count;
            for (int j = 0; j <= n; j++) { var v = shape.Vertices[first + ring * ringSize + j]; var o = v.Position - centre[ring]; shape.Add(v.Position, normal, c, new(Vector3.Dot(o, sides[ring]) + .01f, Vector3.Dot(o, ups[ring]) + .02f)); }
            if (jag > 0 && level < 2)
            {
                int inner = shape.Vertices.Count; for (int j = 0; j <= n; j++) { var v = shape.Vertices[rim + j]; var o = v.Position - centre[ring]; o -= normal * Vector3.Dot(o, normal); float spike = jag * (j % n % 2 == 0 ? 1.1f : -.5f) * new Dice((int)seed, end, j % n).Range(.4f, 1.3f); shape.Add(centre[ring] + o * .62f + normal * spike, normal, c, v.UV); }
                for (int j = 0; j < n; j++) { uint a = (uint)(rim + j), b = a + 1, d = (uint)(inner + j), e = d + 1; if (end == 0) { shape.Quad(a, b, e, d); shape.Triangle(d, e, middle); } else { shape.Quad(b, a, d, e); shape.Triangle(e, d, middle); } }
                shape.Soften(start, startIndex);
            }
            else for (int j = 0; j < n; j++) { uint a = (uint)(rim + j); if (end == 0) shape.Triangle(middle, a, a + 1); else shape.Triangle(middle, a + 1, a); }
        }
    }

    /// <summary>A straight beam or plank that may sag in the middle. <paramref name="tall"/> is measured along <paramref name="up"/>.</summary>
    public static void Beam(Shape shape, int level, Vector3 a, Vector3 b, float wide, float tall, uint seed, Vector3? up = null, float sag = 0, float round = .22f, Skin? skin = null, float jagA = 0, float jagB = 0, float rough = .006f, float twist = 0)
    {
        var u = up ?? (Abs(Vector3.Normalize(b - a).Y) > .95f ? Vector3.UnitZ : Vector3.UnitY); var dice = new Dice((int)seed, 3); var axis = Vector3.Normalize(b - a); float turn = dice.Swing(1) * twist;
        Sweep(shape, level, seed, Vector3.Distance(a, b), t => Vector3.Lerp(a, b, t) - new Vector3(0, sag * 4 * t * (1 - t), 0), t => turn == 0 ? u : Vector3.Transform(u, Quaternion.CreateFromAxisAngle(axis, turn * (t - .5f))), _ => new(wide, tall), round, (skin ?? new Skin()) with { Stone = dice.Next() }, .35f, Min(rough, .12f * Min(wide, tall)), jagA, jagB);
    }

    /// <summary>A round piece through some points: a log, a branch, a rope or a bent bar.</summary>
    public static void Round(Shape shape, int level, ReadOnlySpan<Vector3> points, float r0, float r1, uint seed, Skin? skin = null, float cell = .3f, float rough = .004f, float jag = 0)
    {
        var p = points.ToArray(); float length = 0; for (int i = 1; i < p.Length; i++) length += Vector3.Distance(p[i - 1], p[i]); 
        // Turn the section around the axis that the line follows least.
        var most = Vector3.Zero; for (int i = 1; i < p.Length; i++) most = Vector3.Max(most, Vector3.Abs(Vector3.Normalize(p[i] - p[i - 1]))); var u = most.Y <= most.X + .05f && most.Y <= most.Z + .05f ? Vector3.UnitY : most.Z <= most.X ? Vector3.UnitZ : Vector3.UnitX;
        Vector3 At(float t)
        {
            float x = Math.Clamp(t, 0, 1) * (p.Length - 1); int i = Math.Min((int)x, p.Length - 2); float f = x - i; Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], e = p[Math.Min(p.Length - 1, i + 2)];
            return p.Length == 2 ? Vector3.Lerp(b, c, f) : .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - e) * f * f + (3 * b - a - 3 * c + e) * f * f * f);
        }
        Sweep(shape, level, seed, length, At, _ => u, t => new Vector2(2 * float.Lerp(r0, r1, t)), 1, (skin ?? new Skin()) with { Stone = new Dice((int)seed, 3).Next() }, cell, Min(rough, r1 * .3f), jagB: jag);
    }

    /// <summary>A ring, such as a wheel's rim, around an axis.</summary>
    public static void Ring(Shape shape, int level, Vector3 centre, Vector3 axis, float radius, float wide, float tall, uint seed, Skin? skin = null, float round = .2f, float from = 0, float to = Tau)
    {
        axis = Vector3.Normalize(axis); var x = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(axis, x); bool closed = to - from > Tau - .001f;
        Vector3 Out(float t) { float a = from + (to - from) * t; return x * Cos(a) + y * Sin(a); }
        Sweep(shape, level, seed, radius * (to - from), t => centre + Out(t) * radius, Out, _ => new(wide, tall), round, (skin ?? new Skin()) with { Stone = new Dice((int)seed, 3).Next() }, Max(.08f, radius * .2f), .003f, closed: closed);
    }

    /// <summary>A spoked wheel with felloes, a nave and an iron tyre. Some spokes may be gone.</summary>
    public static void Wheel(Shape wood, Shape? iron, int level, Vector3 centre, Vector3 axis, float radius, int spokes, uint seed, float loss = 0)
    {
        axis = Vector3.Normalize(axis); var x = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(axis, x); var dice = new Dice(seed); int rims = spokes / 2;
        if (iron != null) { Ring(iron, level, centre, axis, radius - .008f, .075f, .016f, seed); foreach (int s in (int[])[-1, 1]) Ring(iron, level, centre + axis * s * .10f, axis, .095f, .03f, .012f, seed + 3); return; }
        for (int k = 0; k < rims; k++) Ring(wood, level, centre, axis, radius - .06f, .072f, .088f, seed + 20 + (uint)k, from: k * Tau / rims + .006f, to: (k + 1) * Tau / rims - .006f);
        for (int k = 0; k < spokes; k++) { if (dice.Chance(loss)) continue; float a = (k + .5f) * Tau / spokes; var d = x * Cos(a) + y * Sin(a); Beam(wood, level, centre + d * .08f, centre + d * (radius - .10f), .042f, .055f, seed + 40 + (uint)k, axis, round: .7f); }
        Sweep(wood, level, seed + 9, .36f, t => centre + axis * (t - .5f) * .36f, _ => x, t => new Vector2(.15f + .09f * Sin(t * PI)), 1, new Skin(1, .5f, .4f), .06f, .001f);
    }
}
