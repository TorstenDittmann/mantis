using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject.Homes;

/// <summary>What a part is made of: a surface of the foundry and what the years have done to it. The material is made when it is first drawn.</summary>
internal sealed class Look(string name, Wear wear, float scale = 1, bool round = false)
{
    /// <summary>Plain factors, for what needs no picture: embers, water.</summary>
    public PbrMaterial? Plain { get; init; }
    /// <summary>A surface function of a piece's own, for what the foundry does not make: ice, hot water.</summary>
    public Func<ShaderMaterial>? Own { get; init; }
    public string Name => name; public Wear Wear => wear; public float Scale => scale; public bool Round => round;
    private ShaderMaterial? _made;
    private ShaderMaterial Shading { get { lock (this) return _made ??= Own != null ? Own() : round ? Matter.Round(name, wear, scale) : Matter.Of(name, wear, scale); } }
    public Mesh On(Vertex[] points, uint[] corners) => Plain is { } plain ? new(points, corners) { Material = plain } : new(points, corners) { Shading = Shading };
}

/// <summary>
/// The hands of a carpenter, a thatcher and a potter. It builds parts from hewn timber, bent logs, sheets, stones, cords and turned ware, and joins all that share
/// a look into one mesh. Lengths are metres, UV is in metres, and the grain of wood runs along U.
/// </summary>
internal sealed class Maker
{
    private readonly Dictionary<Look, (List<Vertex> Points, List<uint> Corners)> _parts = [];
    /// <summary>Everything added is moved by this first.</summary>
    public Matrix4x4 At = Matrix4x4.Identity;
    /// <summary>For the copy that is seen from afar: timbers have four plain sides and no ends, stones and logs few corners, sheets half their rows.</summary>
    public bool Coarse;
    /// <summary>For places that are looked at from some steps away: the same shapes, with fewer steps along beams and around stones and cords.</summary>
    public bool Spare;
    /// <summary>For the copy that is seen from across a street: everything is there, but timbers are plain boxes, and round things have fewer sides.</summary>
    public bool Across;
    /// <summary>Below 1, faces that look up look more to the side for the light and the weather, so that less snow lies on a small thing of many parts.</summary>
    public float Steep = 1;
    private int _count;
    /// <summary>What a part lacks on each side. No two are cut exactly alike: two faces in one plane flicker, and the hair between these shows nowhere. Always less, never more, so that nothing thin is buried. Two that follow each other are never close.</summary>
    /// <param name="half">Half of its measure there.</param> <param name="k">0, 1 or 2, one for each of its directions.</param>
    private float Hair(float half, int k) { float some = _count * .618034f + k * .2764f; return MathF.Min(Coarse ? .009f : .005f, half * .12f) * (some - MathF.Floor(some)); }

    private (List<Vertex> Points, List<uint> Corners) Part(Look look) { if (!_parts.TryGetValue(look, out var part)) _parts[look] = part = ([], []); return part; }
    public static float Dice(int a, uint b = 0) => SeededNoise.At(a, seed: b);
    public static float Wave(float x, float y, uint seed) => SeededNoise.Value(new Vector2(x, y), seed) * 2 - 1;
    public static Vector3 Hex(int color) => Matter.Hex(color);
    private uint Put(List<Vertex> points, Vector3 p, Vector3 n, Vector4 color, Vector2 uv)
    {
        if (At != Matrix4x4.Identity) { p = Vector3.Transform(p, At); n = Vector3.TransformNormal(n, At); }
        if (Steep < 1 && n.Y > 0) { n = Vector3.Normalize(n); float flat = MathF.Sqrt(n.X * n.X + n.Z * n.Z); if (flat > .05f) n.Y *= Steep; }
        // The plain copy throws the shadows, so it lies a little inside of what one sees. Else a lamp close by draws its flat faces as spots on every uneven one.
        if (Coarse && n.LengthSquared() > 0) p -= Vector3.Normalize(n) * .007f;
        points.Add(new(p, Vector3.Normalize(n), color, uv)); return (uint)points.Count - 1;
    }
    /// <summary>A triangle that faces the way its normals point.</summary>
    private static void Face(List<Vertex> points, List<uint> corners, uint a, uint b, uint c)
    {
        Vertex p = points[(int)a], q = points[(int)b], r = points[(int)c]; var n = Vector3.Cross(q.Position - p.Position, r.Position - p.Position);
        if (n.LengthSquared() < 1e-14f) return;
        if (Vector3.Dot(n, p.Normal + q.Normal + r.Normal) < 0) (b, c) = (c, b);
        corners.Add(a); corners.Add(b); corners.Add(c);
    }

    // ---------------------------------------------------------------- wood

    /// <summary>
    /// A squared timber between two points. Its edges are broken, its faces are never quite flat, and no two are the same.
    /// </summary>
    /// <param name="side">Where its width looks. Its thickness stands across that.</param>
    /// <param name="hewn">How far its faces wander in metres. Boards have next to nothing, beams from an adze a centimetre.</param>
    public Maker Timber(Look look, Vector3 a, Vector3 b, float wide, float thick, Vector3? side = null, Vector3? tint = null, float hewn = .003f, Vector3 bow = default, float edge = 0)
    {
        int seed = ++_count * 7 + (int)(a.X * 31) + (int)(a.Z * 57); var way = b - a; float length = way.Length(); way /= length; float less = Hair(length / 2, 2); a += way * less; b -= way * less; length -= 2 * less;
        var x = side ?? (MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, way)); x = Vector3.Normalize(x - way * Vector3.Dot(x, way)); var y = Vector3.Cross(way, x);
        int steps = Math.Clamp((int)(length / (hewn > .004f ? Spare ? .5f : .16f : Spare ? 1.2f : .5f)), 1, 40); if (hewn < .001f && bow == default) steps = 1;
        float e = edge > 0 ? edge : MathF.Min(.012f, MathF.Min(wide, thick) * .13f), w = wide / 2 - Hair(wide / 2, 0), t = thick / 2 - Hair(thick / 2, 1), tone = .86f + .28f * Dice(seed, 1); var color = (tint ?? Vector3.One) * tone; var shift = new Vector2(Dice(seed, 2) * 7, Dice(seed, 3) * 7);
        if (Coarse)
        {
            float inside = hewn * 1.8f; w -= MathF.Min(inside, w * .3f); t -= MathF.Min(inside, t * .3f);
            foreach (var (o, s, half, wideSide) in ((Vector3, Vector3, float, float)[])[(x * w, y * t, t, thick), (-x * w, y * t, t, thick), (y * t, x * w, w, wide), (-y * t, x * w, w, wide)]) Quad(look, a + o - s, a + o + s, b + o + s, b + o - s, o, new(color, 1), shift, shift + new Vector2(0, wideSide), shift + new Vector2(length, wideSide), shift + new Vector2(length, 0)); return this;
        }
        if (Across && bow == default)
        {
            foreach (var (o, s, half, wideSide) in ((Vector3, Vector3, float, float)[])[(x * w, y * t, t, thick), (-x * w, y * t, t, thick), (y * t, x * w, w, wide), (-y * t, x * w, w, wide)]) Quad(look, a + o - s, a + o + s, b + o + s, b + o - s, o, new(color, 1), shift, shift + new Vector2(0, wideSide), shift + new Vector2(length, wideSide), shift + new Vector2(length, 0));
            if (MathF.Max(wide, thick) >= .042f || length <= .4f || hewn >= .001f) foreach (int end in (ReadOnlySpan<int>)[-1, 1]) { var at = end < 0 ? a : b; Vector2 p = new(w * .35f, t); Quad(look, at - x * w - y * t, at - x * w + y * t, at + x * w + y * t, at + x * w - y * t, way * end, new(color * .62f, .8f), shift - p, shift + new Vector2(-p.X, p.Y), shift + p, shift + new Vector2(p.X, -p.Y)); }
            return this;
        }
        var (points, corners) = Part(look);
        Span<(Vector2 P, Vector2 N)> ring = [(new(w, -t + e), Vector2.UnitX), (new(w, t - e), Vector2.UnitX), (new(w - e, t), Vector2.UnitY), (new(-w + e, t), Vector2.UnitY), (new(-w, t - e), -Vector2.UnitX), (new(-w, -t + e), -Vector2.UnitX), (new(-w + e, -t), -Vector2.UnitY), (new(w - e, -t), -Vector2.UnitY), (new(w, -t + e), Vector2.UnitX)];
        uint first = (uint)points.Count;
        for (int s = 0; s <= steps; s++)
        {
            float at = s / (float)steps, along = at * length; var middle = a + way * along + bow * (4 * at * (1 - at)); float around = 0;
            for (int i = 0; i < 9; i++)
            {
                var (p, n) = ring[i]; if (i > 0) around += Vector2.Distance(p, ring[i - 1].P);
                float off = hewn * Wave(along * 5.3f + i % 8 / 2 * 9.7f, seed * .37f, 5) + (i % 8 is 1 or 2 or 3 or 4 or 5 or 6 or 7 ? hewn * .7f * Wave(along * 11 + i * 5.1f, seed * .71f, 6) : 0);
                Put(points, middle + x * (p.X + n.X * off) + y * (p.Y + n.Y * off), x * n.X + y * n.Y, new(color, 1), new Vector2(along, around) + shift);
            }
        }
        for (int s = 0; s < steps; s++) for (uint i = 0; i < 8; i++) { uint q = first + (uint)s * 9 + i; Face(points, corners, q, q + 1, q + 9); Face(points, corners, q + 1, q + 10, q + 9); }
        // The ends of thin bars sit in a rail.
        if (MathF.Max(wide, thick) < .042f && length > .4f && hewn < .001f) return this;
        // End grain: darker, and the rings are seen from the front.
        foreach (int end in (ReadOnlySpan<int>)[-1, 1])
        {
            var middle = end < 0 ? a : b; uint f = (uint)points.Count; for (int i = 0; i < 8; i++) Put(points, middle + x * ring[i].P.X + y * ring[i].P.Y, way * end, new(color * .62f, .8f), ring[i].P * new Vector2(.35f, 1) + shift);
            for (uint i = 1; i < 7; i++) Face(points, corners, f, f + i, f + i + 1);
        }
        return this;
    }

    /// <summary>A trunk as it grew: round, bent and lumpy, thinner at one end.</summary>
    public Maker Log(Look look, Vector3 a, Vector3 b, float thick, float thin, Vector3 bend = default, Vector3? tint = null, float lumps = .05f, int sides = 12)
    {
        int seed = ++_count * 13; float length = Vector3.Distance(a, b); int steps = Math.Clamp((int)(length / (Coarse ? 1.2f : Spare ? .45f : .22f)), 2, 40);
        var path = new Vector3[steps + 1]; for (int s = 0; s <= steps; s++) { float t = s / (float)steps; path[s] = Vector3.Lerp(a, b, t) + bend * MathF.Sin(MathF.PI * t) + new Vector3(Wave(t * length * .8f, seed, 1), Wave(t * length * .8f, seed, 2), Wave(t * length * .8f, seed, 3)) * thick * .16f * MathF.Sin(MathF.PI * t); }
        return Tube(look, path, t => float.Lerp(thick, thin, t), tint, sides, (t, turn) => 1 + lumps * Wave(MathF.Cos(turn) * 1.3f + t * length * 1.7f, MathF.Sin(turn) * 1.3f + seed, 4), seed, true);
    }

    /// <summary>Anything long and round along a path: cords, poles, branches. V goes around it in metres.</summary>
    public Maker Tube(Look look, ReadOnlySpan<Vector3> path, Func<float, float> radius, Vector3? tint = null, int sides = 8, Func<float, float, float>? shape = null, int seed = 0, bool caps = false, float v = 0)
    {
        if (Coarse) { sides = Math.Min(sides, radius(.5f) < .012f ? 3 : 5); caps = false; } else if (Across) sides = Math.Min(sides, radius(.5f) < .012f ? 4 : 7); else if (Spare && sides > 5) sides = Math.Max(5, sides * 3 / 4); var (points, corners) = Part(look); uint first = (uint)points.Count; int n = path.Length; if (seed == 0) seed = ++_count * 3; float along = 0; var shift = new Vector2(Dice(seed, 2) * 5, Dice(seed, 3) * 5); var color = new Vector4((tint ?? Vector3.One) * (.88f + .24f * Dice(seed, 4)), 1);
        var way = Vector3.Normalize(path[1] - path[0]); var x = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        Span<Vector3> frame = stackalloc Vector3[n * 2];
        for (int s = 0; s < n; s++)
        {
            if (s > 0) along += Vector3.Distance(path[s], path[s - 1]);
            way = Vector3.Normalize(path[Math.Min(s + 1, n - 1)] - path[Math.Max(s - 1, 0)]); x = Vector3.Normalize(x - way * Vector3.Dot(x, way)); var y = Vector3.Cross(way, x); float t = s / (float)(n - 1), r = radius(t);
            for (int i = 0; i <= sides; i++)
            {
                float turn = i * MathF.Tau / sides, rr = r * (shape?.Invoke(t, i % sides * MathF.Tau / sides) ?? 1); var d = x * MathF.Cos(turn) + y * MathF.Sin(turn);
                Put(points, path[s] + d * rr, d, color, new Vector2(along, v > 0 ? i * v / sides : turn * radius(.5f)) + shift);
            }
        }
        uint row = (uint)sides + 1;
        for (uint s = 0; s < n - 1; s++) for (uint i = 0; i < sides; i++) { uint q = first + s * row + i; Face(points, corners, q, q + 1, q + row); Face(points, corners, q + 1, q + row + 1, q + row); }
        if (caps) foreach (int end in (ReadOnlySpan<int>)[0, n - 1])
        {
            var d = Vector3.Normalize(end == 0 ? path[0] - path[1] : path[^1] - path[^2]); uint f = (uint)points.Count; Put(points, path[end], d, color * new Vector4(.7f, .7f, .7f, 1), shift);
            for (uint i = 0; i <= sides; i++) { var p = points[(int)(first + (uint)end * row + i)]; points.Add(p with { Normal = At == Matrix4x4.Identity ? d : Vector3.Normalize(Vector3.TransformNormal(d, At)), Color = color * new Vector4(.7f, .7f, .7f, 1), UV = shift + new Vector2(MathF.Cos(i * MathF.Tau / sides), MathF.Sin(i * MathF.Tau / sides)) * radius(end == 0 ? 0 : 1) }); }
            for (uint i = 0; i < sides; i++) Face(points, corners, f, f + 1 + i, f + 2 + i);
        }
        return this;
    }

    /// <summary>A bamboo cane with its knots.</summary>
    public Maker Bamboo(Look look, Vector3 a, Vector3 b, float radius, Vector3? tint = null, int sides = 10)
    {
        if (Coarse) return Tube(look, [a, b], _ => radius, tint, 5, null, ++_count * 17, false, .125f);
        int seed = ++_count * 17; float length = Vector3.Distance(a, b), joint = .20f + radius * 3.2f, off = Dice(seed, 8) * joint; var at = new List<float> { 0 };
        // Seen from below or from the ground a knot is one step: the cane widens toward it and begins narrower behind it.
        for (float s = off; s < length - .012f; s += joint) if (s > .02f) { if (Spare) { at.Add(s - .005f); at.Add(s + .005f); continue; } at.Add(s - .012f); at.Add(s - .003f); at.Add(s + .003f); at.Add(s + .012f); } at.Add(length);
        var swell = at.Select((s, i) => i == 0 || i == at.Count - 1 ? 1 : Spare ? i % 2 == 1 ? 1.10f : .97f : (i % 4) is 2 or 3 ? 1.09f : .985f).ToArray(); var path = at.Select(s => Vector3.Lerp(a, b, s / length) + new Vector3(0, -.002f * length * length * MathF.Sin(MathF.PI * s / length), 0)).ToArray(); int n = path.Length;
        return Tube(look, path, t => radius * swell[Math.Clamp((int)MathF.Round(t * (n - 1)), 0, n - 1)], tint, sides, null, seed, true, .125f);
    }

    // ---------------------------------------------------------------- cord and straw

    /// <summary>A cord that hangs between points.</summary>
    public Maker Cord(Look look, float radius, params ReadOnlySpan<Vector3> through)
    {
        var path = Curve.Through(through); int n = Math.Max(4, (int)(path.Length / (Coarse ? .2f : Spare ? .09f : .04f))); var points = new Vector3[n + 1]; for (int i = 0; i <= n; i++) points[i] = path.At(i * path.Length / n).Position;
        return Tube(look, points, _ => radius, null, 7, null, 0, true, .06f);
    }

    /// <summary>Cord wound around something, a few turns side by side with a knot and two ends.</summary>
    public Maker Lash(Look look, Vector3 at, Vector3 axis, float radius, float cord, int turns = 4, bool ends = true)
    {
        if (Coarse) return this;
        int seed = ++_count * 19; axis = Vector3.Normalize(axis); var x = Vector3.Normalize(Vector3.Cross(axis, MathF.Abs(axis.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(axis, x); int round = Spare ? 6 : 12, n = turns * round; var path = new Vector3[n + 1];
        for (int i = 0; i <= n; i++) { float a = i * MathF.Tau / round + seed; path[i] = at + axis * ((i / (float)round - turns / 2f) * cord * 1.75f + .3f * cord * Wave(i * .4f, seed, 1)) + (x * MathF.Cos(a) + y * MathF.Sin(a)) * (radius + cord * (.75f + .3f * Dice(i / round + seed, 2))); }
        Tube(look, path, _ => cord, null, Spare ? 4 : 6, null, 0, true, .06f); if (!ends) return this;
        for (int k = 0; k < 2; k++) { float a = seed + k * .5f; var from = at + (x * MathF.Cos(a) + y * MathF.Sin(a)) * (radius + cord * 1.6f); var o = Vector3.Normalize(from - at); Tube(look, [from, from + o * cord * 2.2f + new Vector3(0, -cord * 2, 0), from + o * cord * 2.6f + new Vector3((Dice(seed, 5) - .5f) * .04f, -cord * (6 + 7 * Dice(seed + k, 6)), 0)], t => cord * (1 - .3f * t), null, 6, null, 0, true, .06f); }
        return this;
    }

    /// <summary>One stalk: a thin prism that ends in a point.</summary>
    public Maker Stalk(Look look, Vector3 a, Vector3 b, float wide, Vector3 tint, Vector3 sag = default)
    {
        var (points, corners) = Part(look); var way = Vector3.Normalize(b - a); var x = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var y = Vector3.Cross(way, x); uint f = (uint)points.Count; float l = Vector3.Distance(a, b), u = Dice(++_count, 1) * 4; var mid = (a + b) / 2 - sag; var color = new Vector4(tint, 1);
        if (Coarse) { var out_ = x * wide; Put(points, a - out_, y, color, new(u, u)); Put(points, a + out_, y, color, new(u, u + .02f)); Put(points, b, y, color, new(u + l, u)); Face(points, corners, f, f + 1, f + 2); return this; }
        for (int i = 0; i < 3; i++) { float t = i * MathF.Tau / 3; var d = x * MathF.Cos(t) + y * MathF.Sin(t); Put(points, a + d * wide, d, color, new(u, u + i * .01f)); Put(points, mid + d * wide * .85f, d, color, new(u + l / 2, u + i * .01f)); }
        uint tip = Put(points, b, way + y * .3f, color, new(u + l, u));
        for (uint i = 0; i < 3; i++) { uint p = f + i * 2, q = f + (i + 1) % 3 * 2; Face(points, corners, p, q, p + 1); Face(points, corners, q, q + 1, p + 1); Face(points, corners, p + 1, q + 1, tip); }
        return this;
    }

    // ---------------------------------------------------------------- sheets, stones, ware

    /// <summary>One flat piece with four corners, for things of which there are thousands.</summary>
    public Maker Quad(Look look, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 toward, Vector4 color, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        var (points, corners) = Part(look); var n = Vector3.Normalize(Vector3.Cross(b - a, d - a)); if (Vector3.Dot(n, toward) < 0) n = -n; uint f = Put(points, a, n, color, ua); Put(points, b, n, color, ub); Put(points, c, n, color, uc); Put(points, d, n, color, ud); Face(points, corners, f, f + 1, f + 2); Face(points, corners, f, f + 2, f + 3); return this;
    }

    /// <summary>A surface from a function of two numbers from 0 to 1. Its normals come from its shape and look toward <paramref name="toward"/>.</summary>
    public Maker Sheet(Look look, Func<float, float, Vector3> at, int columns, int rows, Vector3 toward, Func<float, float, Vector2> uv, Func<float, float, Vector4>? color = null, Func<float, float, Vector3, Vector3>? normal = null, Func<float, float, bool>? gone = null)
    {
        if (Coarse) { columns = (columns + 2) / 3; rows = (rows + 2) / 3; } else if (Across && columns * rows > 60) { columns = (columns * 3 + 4) / 5; rows = (rows * 3 + 4) / 5; } var (points, corners) = Part(look); uint first = (uint)points.Count; const float e = .002f;
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++)
        {
            float u = i / (float)columns, v = j / (float)rows; Vector3 a = at(MathF.Max(0, u - e), v), b = at(MathF.Min(1, u + e), v), c = at(u, MathF.Max(0, v - e)), d = at(u, MathF.Min(1, v + e)); var n = Vector3.Cross(b - a, d - c);
            n = n.LengthSquared() > 1e-16f ? Vector3.Normalize(n) : toward; if (Vector3.Dot(n, toward) < 0) n = -n; if (normal != null) n = normal(u, v, n);
            Put(points, at(u, v), n, color?.Invoke(u, v) ?? Vector4.One, uv(u, v));
        }
        for (int j = 0; j < rows; j++) for (int i = 0; i < columns; i++)
        {
            if (gone?.Invoke((i + .5f) / columns, (j + .5f) / rows) ?? false) continue; uint q = first + (uint)(j * (columns + 1) + i), r = q + (uint)columns + 1; Face(points, corners, q, q + 1, r); Face(points, corners, q + 1, r + 1, r);
        }
        return this;
    }

    /// <summary>A flat rectangle from a corner along two edges, that looks toward their cross product or away from it.</summary>
    public Maker Flat(Look look, Vector3 corner, Vector3 along, Vector3 up, Vector3 toward, Vector3? tint = null, int columns = 1, int rows = 1, float uneven = 0, Func<Vector3, Vector4>? color = null)
    {
        float l = along.Length(), h = up.Length(); int seed = ++_count; var shift = new Vector2(Dice(seed, 1) * 5, Dice(seed, 2) * 5); var c = new Vector4(tint ?? Vector3.One, 1); var out_ = Vector3.Normalize(toward);
        Vector3 At(float u, float v) { var p = corner + along * u + up * v; return uneven > 0 ? p + out_ * (uneven * (Wave(u * l * 1.1f + seed, v * h * 1.1f, 21) + .4f * Wave(u * l * 3.7f, v * h * 3.7f + seed, 22))) : p; }
        return Sheet(look, At, columns, rows, out_, (u, v) => new Vector2(u * l, -v * h) + shift, (u, v) => color?.Invoke(corner + along * u + up * v) * c ?? c);
    }

    /// <summary>A sheet of the plain copy has a third of its columns. A stone with fewer than these would be left with two and one row, and that is flat: it is gone, and one sees what lies behind it.</summary>
    private const int Fewest = 12;
    /// <summary>A stone from a river: a ball that has been squeezed, with flat places and soft corners.</summary>
    public Maker Stone(Look look, Vector3 at, Vector3 size, float turn = 0, float angular = .5f, Vector3? tint = null, int sides = 20)
    {
        if (Coarse) sides = Math.Max(sides, Fewest); if (Spare) sides = Math.Max(10, sides * 3 / 4); int seed = ++_count * 23; Span<Vector4> cuts = stackalloc Vector4[9]; for (int i = 0; i < 9; i++) { float a = Dice(seed + i, 1) * MathF.Tau, h = Dice(seed + i, 2) * 2 - 1, r = MathF.Sqrt(1 - h * h); cuts[i] = new(r * MathF.Cos(a), h, r * MathF.Sin(a), .72f + .25f * Dice(seed + i, 3)); }
        var flat = cuts.ToArray(); var rot = Matrix4x4.CreateRotationY(turn); float tone = .8f + .4f * Dice(seed, 5);
        Vector3 At(float u, float v)
        {
            float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); float r = 1; foreach (var c in flat) { float to = Vector3.Dot(d, new(c.X, c.Y, c.Z)); if (to > .01f) r = MathF.Min(r, float.Lerp(1, c.W / to, angular)); }
            r *= 1 + .05f * Wave(d.X * 2.1f + d.Y + seed, d.Z * 2.1f - d.Y, 31) + .02f * Wave(d.X * 6 + d.Y * 3, d.Z * 6 + seed, 32); return at + Vector3.Transform(d * r * size / 2, rot);
        }
        return Sheet(look, At, sides, sides / 2, Vector3.UnitY, (u, v) => new(u * size.X * 3, v * size.Y * 2), (u, v) => new((tint ?? Vector3.One) * tone, .45f + .55f * v), (u, v, n) => { var o = At(u, v) - at; return Vector3.Dot(n, o) < 0 ? -n : v is < .001f or > .999f ? new(0, v - .5f, 0) : n; });
    }

    /// <summary>A stone that was split flat above and rounded by feet and rain: nearly a box, with no straight line in it. <paramref name="worn"/> says how deep feet have pressed its top, for a point from -1 to 1.</summary>
    public Maker Slab(Look look, Vector3 at, Vector3 size, float turn = 0, Vector3? tint = null, float square = 5, Func<Vector3, float>? worn = null, int sides = 0)
    {
        int seed = ++_count * 29; var rot = Matrix4x4.CreateRotationY(turn);
        Vector3 At(float u, float v)
        {
            float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); float r = MathF.Pow(MathF.Pow(MathF.Abs(d.X), square) + MathF.Pow(MathF.Abs(d.Y), square) + MathF.Pow(MathF.Abs(d.Z), square), -1 / square);
            var p = d * r; p *= new Vector3(1 + .06f * Wave(p.Z * 1.4f + seed, p.Y, 35), 1 + .05f * Wave(p.X * 1.5f, p.Z * 1.5f + seed, 36), 1 + .10f * Wave(p.X * 1.4f, seed + p.Y, 37)); p *= 1 + .018f * Wave(p.X * 5 + p.Y * 3, p.Z * 5 + seed, 38); if (worn != null && p.Y > .3f) p.Y -= worn(p); return at + Vector3.Transform(p * size / 2, rot);
        }
        int many = sides > 0 ? sides : size.X * size.Z > 1.2f || worn != null ? 60 : 36; if (Coarse) many = Math.Max(many, Fewest); if (Spare) many = Math.Max(14, many * 5 / 8); return Sheet(look, At, many, many * 4 / 7, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(tint ?? Vector3.One, .4f + .6f * v), (u, v, n) => { var o = At(u, v) - at; return v is < .001f or > .999f ? new(0, v - .5f, 0) : Vector3.Dot(n, o) < 0 ? -n : n; });
    }

    /// <summary>Something turned on a wheel or a lathe: radius and height from bottom to top. It may go inside again.</summary>
    public Maker Turned(Look look, Vector3 at, ReadOnlySpan<Vector2> profile, Vector3? tint = null, int sides = 28, Quaternion? lean = null, float wobble = 0, bool ring = false)
    {
        // A ring is open in the middle. Its last corner joins its first.
        var mesh = Solid.Turned(profile, Coarse ? Math.Min(sides, 9) : Across ? Math.Min(sides, 14) : sides, 40, ring).Mesh; return Add(look, mesh, Matrix4x4.CreateFromQuaternion(lean ?? Quaternion.Identity) * Matrix4x4.CreateTranslation(at), tint, wobble);
    }

    /// <summary>Any mesh. Its UV is kept if it is in metres, otherwise laid on from the sides.</summary>
    /// <param name="own">The colours of its points count as well.</param>
    public Maker Add(Look look, Mesh mesh, Matrix4x4 at, Vector3? tint = null, float wobble = 0, bool dress = true, bool turn = false, bool own = false)
    {
        int seed = ++_count; if (dress) { var bare = mesh; var points0 = new List<Vertex>(); mesh = Dressed(bare, seed, turn); }
        var (points, corners) = Part(look); uint first = (uint)points.Count; var color = new Vector4(tint ?? Vector3.One, 1);
        foreach (var v in mesh.Vertices) { var p = v.Position; if (wobble > 0) p *= 1 + wobble * Wave(p.X * 5 + p.Y * 3 + seed, p.Z * 5 - p.Y * 2, 41); Put(points, Vector3.Transform(p, at), Vector3.TransformNormal(v.Normal, at), own ? v.Color * color : color, v.UV); }
        foreach (uint i in mesh.Indices) corners.Add(first + i); return this;
    }
    private static Mesh Dressed(Mesh source, int seed, bool turn) => Matter.Dress(source, null, seed, turn);

    public Maker Box(Look look, Vector3 size, Matrix4x4 at, Vector3? tint = null, float edge = .006f)
    {
        size -= 2 * new Vector3(Hair(size.X / 2, 0), Hair(size.Y / 2, 1), Hair(size.Z / 2, 2));
        if (!Coarse) return Rounded(look, size, at, tint, edge);
        // From afar six plain faces are a box.
        ++_count; var color = new Vector4(tint ?? Vector3.One, 1); var h = size / 2; Vector3 X = new(h.X, 0, 0), Y = new(0, h.Y, 0), Z = new(0, 0, h.Z);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) foreach (var (o, a, b) in ((Vector3, Vector3, Vector3)[])[(X * s, Z, Y), (Y * s, X, Z), (Z * s, X, Y)])
        {
            float wide = a.Length() * 2, high = b.Length() * 2; Vector3 P(Vector3 p) => Vector3.Transform(p, at);
            Quad(look, P(o - a - b), P(o + a - b), P(o + a + b), P(o - a + b), Vector3.TransformNormal(o, at), color, default, new(wide, 0), new(wide, high), new(0, high));
        }
        return this;
    }
    private Maker Rounded(Look look, Vector3 size, Matrix4x4 at, Vector3? tint, float edge) => Add(look, Solid.RoundedBox(size, MathF.Min(edge, MathF.Min(size.X, MathF.Min(size.Y, size.Z)) * .45f), 2).Mesh, at, tint);
    public Maker Box(Look look, Vector3 size, Vector3 at, Vector3? tint = null, float edge = .006f, float turn = 0) => Box(look, size, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at), tint, edge);

    /// <summary>Everything that another one has made, moved.</summary>
    public Maker Join(Maker other, Matrix4x4 at)
    {
        foreach (var (look, (from, corners)) in other._parts) { var (points, all) = Part(look); uint first = (uint)points.Count; foreach (var v in from) Put(points, Vector3.Transform(v.Position, at), Vector3.TransformNormal(v.Normal, at), v.Color, v.UV); foreach (uint i in corners) all.Add(first + i); }
        return this;
    }

    /// <summary>Every point moved, for what is painted on something that is not flat.</summary>
    public Maker Bend(Func<Vector3, Vector3> by) { foreach (var (points, _) in _parts.Values) for (int i = 0; i < points.Count; i++) points[i] = points[i] with { Position = by(points[i].Position) }; return this; }
    /// <summary>Darkens or tints all that it has made so far by a function of the place, as soot does above a fire.</summary>
    public Maker Tone(Func<Vector3, Vector3> by) { foreach (var (points, _) in _parts.Values) for (int i = 0; i < points.Count; i++) { var v = points[i]; points[i] = v with { Color = v.Color * new Vector4(by(v.Position), 1) }; } return this; }

    /// <summary>The same by the look as well, by the place on the plan before <see cref="At"/>, and by the way each corner faces.</summary>
    public Maker Tone(Func<Look, Vector3, Vector3, Vector3> by) { Matrix4x4.Invert(At, out var back); foreach (var (look, (points, _)) in _parts) for (int i = 0; i < points.Count; i++) { var v = points[i]; points[i] = v with { Color = v.Color * new Vector4(by(look, Vector3.Transform(v.Position, back), Vector3.TransformNormal(v.Normal, back)), 1) }; } return this; }

    public Maker Take(Maker other) => Join(other, Matrix4x4.Identity);

    public int Triangles => _parts.Values.Sum(p => p.Corners.Count) / 3;
    /// <summary>Takes away what lies flat between others, for something that is looked at from a few steps away.</summary>
    /// <param name="keep">How many of the triangles stay.</param>
    /// <param name="whole">What keeps all of its own.</param>
    public Maker Less(float keep, Look? whole = null) { foreach (var (look, (points, corners)) in _parts.ToArray()) if (look != whole && corners.Count > 0) { var (a, b) = Lean.Fewer([.. points], [.. corners], keep); _parts[look] = ([.. a], [.. b]); } return this; }
    /// <summary>The same for what carries a picture in the colours of its corners, see <see cref="Lean.Painted"/>.</summary>
    public Maker Painted(float keep, float lift = .04f) { foreach (var (look, (points, corners)) in _parts.ToArray()) if (corners.Count > 0) { var (a, b) = Lean.Painted([.. points], [.. corners], keep, lift); _parts[look] = ([.. a], [.. b]); } return this; }
    /// <summary>The bare shape of each look by itself, for shadows.</summary>
    public Mesh[] Shapes() => [.. _parts.Values.Where(p => p.Corners.Count > 0).Select(p => new Mesh([.. p.Points], [.. p.Corners]))];
    /// <param name="far">For some steps away, all in one mesh.</param>
    /// <param name="casts">Whether it throws shadows. Then no mesh gets larger than a lamp may draw into its maps.</param>
    public Mesh[] Done(bool far = false, bool casts = true) => Homes.Sheet.Of(_parts.Select(p => (p.Key, p.Value.Points, p.Value.Corners)), far, casts ? 36_000 : int.MaxValue);
}
