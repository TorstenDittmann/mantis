using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The tunnel to spring. A spur of rock lies across the road, with winter on its north side and blossom on the other. Prisoners cut the way through it by hand, and one of them went on
/// cutting to the side. Travellers go in as two and come out as three, if they answer him. Points are metres east and south of the middle of the place.
/// </summary>
internal static class Tunnel
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("tunnel").At);
    private static float Land(float x, float z) => Ground.Height(Middle.X + x, Middle.Z + z) - Middle.Y;
    private const float North = -12, South = 12, Wide = 1.78f, Leg = 1.62f, Sunk = .35f, West = -13, East = 15.5f, Low = .62f, High = 1.92f, Deep = 1.55f, Nook = 1.78f;
    // Where the road goes, for each half metre from north to south.
    private static readonly float[] Bend = [.. Enumerable.Range(0, 81).Select(i => { float z = Middle.Z - 20 + i * .5f, best = 99, x = 0; foreach (var bed in Isle.Beds) for (int k = 1; k < bed.Count; k++) { Vector3 a = bed[k - 1], b = bed[k]; if ((a.Z - z) * (b.Z - z) > 0 || Abs(a.Z - b.Z) < 1e-4f) continue; float at = float.Lerp(a.X, b.X, (z - a.Z) / (b.Z - a.Z)) - Middle.X; if (Abs(at) < best) { best = Abs(at); x = at; } } return x; })];
    private static float Road(float z) { float t = Math.Clamp((z + 20) * 2, 0, 79.99f); int i = (int)t; return float.Lerp(Bend[i], Bend[i + 1], t - i); }
    private static float Floor_(float z) => Land(Road(z), z);
    private static float S(float a, float b, float x) => Snow.Smooth(a, b, x);
    private static float Dice(int k) => Maker.Dice(k, 2900);
    /// <summary>How much of the day is left inside.</summary>
    private static float Day(float z) => .07f + .93f * Exp(-Max(0, Min(z - North, South - z)) / 3.6f);

    private static readonly Look Rock = new("fieldstone", new Wear(.55f, .5f, .30f) { Uneven = 1, Tint = new(.60f, .62f, .64f, .6f) }, 2.6f, true), Hewn = new("fieldstone", new Wear(.6f, .35f, .05f) { Uneven = 1, Tint = new(.52f, .52f, .53f, .7f) }, 1.7f, true),
        Trodden = new("loam", new Wear(.3f, 0) { Tint = new(1.05f, .84f, .68f, .8f) }, .8f), Prop = new("cedar", new Wear(.7f, .5f, .2f) { Uneven = 1, Tint = new(.44f, .38f, .34f, .9f) }), Wet = new("ash", default) { Plain = new(new(.012f, .011f, .010f, 1), 0, .22f) }, Night = new("ash", default) { Plain = new(new(.0015f, .0015f, .002f, 1), 0, 1) }, Blade = new("castiron", new Wear(.5f, .6f) { Tint = new(.75f, .62f, .55f, .8f) }, .2f);

    // ---------------------------------------------------------------- the rock

    private const float Around = 2 * (Leg + Sunk) + PI * Wide;
    /// <summary>The section of the way: two upright walls and a round roof. <paramref name="s"/> is how far one has gone round it from the foot in the east.</summary>
    private static (Vector2 At, Vector2 Out) Arch(float s)
    {
        if (s < Leg + Sunk) return (new(Wide, s - Sunk), new(1, 0)); s -= Leg + Sunk; if (s > PI * Wide) return (new(-Wide, Leg - (s - PI * Wide)), new(-1, 0)); float a = s / Wide; return (new(Wide * Cos(a), Leg + Wide * Sin(a)), new(Cos(a), Sin(a)));
    }
    private static float Fold(float x, float y, uint seed) => 1 - 2 * Abs(Maker.Wave(x, y, seed));
    /// <summary>How far the rock stands out at a point. It breaks along flat faces that lean the same way.</summary>
    private static float Crag(Vector3 p)
    {
        float a = p.X + .55f * p.Y, b = p.Z - .45f * p.Y, layer = p.Y * .95f + .32f * p.X * .35f + .5f * Maker.Wave(a * .3f, b * .3f, 2901), step = layer - Floor(layer); step = S(.0f, .16f, step) - step;
        return .75f * Maker.Wave(a * .30f, b * .30f, 2902) + .30f * Fold(a * .62f, b * .62f + p.Y * .3f, 2903) + .15f * Fold(a * 1.5f, b * 1.5f + p.Y, 2904) + .055f * Maker.Wave(a * 4.1f, b * 4.1f + p.Y * 2, 2905) + .30f * step;
    }
    private static Vector3 Hump(float u, float z)
    {
        float t = u * 2 - 1, side = t < 0 ? East : -West, x = Road(z) - Sign(t) * side * Pow(Abs(t), 1.15f), rise = Pow(Max(0, 1 - Pow(Abs(t), 2.6f)), .62f); return new(x, Land(x, z) - .7f + rise * (6.3f + .9f * Maker.Wave(z * .16f, 3, 2906)), z);
    }
    private const float Face = 1.35f, Turned_ = .24f;
    /// <summary>The whole outside in one sheet: up the northern face from the mouth, over the back, and down to the other mouth.</summary>
    private static Vector3 Outside(float u, float v)
    {
        bool north = v < .5f; float q = Min(v, 1 - v) / Turned_, end = north ? North : South, inward = north ? 1 : -1; if (q >= 1) { float z = float.Lerp(North + Face, South - Face, (v - Turned_) / (1 - 2 * Turned_)); var p = Hump(u, z); float c = Crag(p); return p + Vector3.Normalize(new Vector3((.5f - u) * 1.5f, 1, 0)) * c; }
        else
        {
            var (mouth, _) = Arch(u * Around); float m = Road(end), z = end + inward * Face * q * q; var top = Hump(u, z); float t = Pow(q, .85f), x = float.Lerp(m + mouth.X, top.X, t), y = float.Lerp(Floor_(end) + mouth.Y - Land(m + mouth.X, end), top.Y - Land(top.X, z), t) + Land(x, z);
            var p = new Vector3(x, y, z); var way = Vector3.Normalize(Vector3.Lerp(new(0, .15f, -inward), Vector3.Normalize(new Vector3((.5f - u) * 1.5f, 1, 0)), S(.72f, 1, q))); return p + way * Crag(p) * S(0, .16f, q);
        }
    }
    private static Vector3 Heart(Vector3 p) { float z = Math.Clamp(p.Z, North + 3.5f, South - 3.5f); return new(float.Lerp(Road(z), p.X, .55f), Floor_(z) - .5f, z); }

    // The rows lie closer where the side way begins, so that its corners are corners.
    private static float[] Rows(params (float To, int Many)[] parts) { var all = new List<float>(); for (int k = 1; k < parts.Length; k++) for (int i = 0; i < parts[k].Many; i++) all.Add(float.Lerp(parts[k - 1].To, parts[k].To, i / (float)parts[k].Many)); all.Add(parts[^1].To); return [.. all]; }
    private static readonly float[] Along = Rows((North, 0), (Low - .05f, 92), (Low + .05f, 5), (High - .05f, 12), (High + .05f, 5), (South, 74)), Up = Rows((0, 0), (Nook + Sunk - .05f, 16), (Nook + Sunk + .05f, 4), (Around, 46));
    private static float Of(float[] rows, float t) { t = Math.Clamp(t * (rows.Length - 1), 0, rows.Length - 1.001f); int i = (int)t; return float.Lerp(rows[i], rows[i + 1], t - i); }
    /// <summary>Each stroke of a chisel, larger than life, so that one sees them in the light of a small flame. They are slanted, as a right hand strikes, and only in the side way as a left hand does.</summary>
    private static float Struck(float s, float z, bool left)
    {
        float lean = left ? -.45f : .45f, row = (z + lean * s) / .42f + .25f * Maker.Wave(s * .8f, z * .8f, 2910), across = row - Floor(row) - .5f; int k = (int)Floor(row); float len = s / .95f + Dice(k + 700) + .2f * Maker.Wave(z * 2, s, 2911), t = len - Floor(len); int cell = k * 31 + (int)Floor(len);
        return (.35f + .65f * Dice(cell)) * Sqrt(Max(0, 1 - across * across * 5)) * S(0, .10f, t) * (1 - S(.55f, 1, t));
    }
    private static float Side(float s, float z) => S(Low - .05f, Low + .05f, z) * (1 - S(High - .05f, High + .05f, z)) * (1 - S(Nook + Sunk - .05f, Nook + Sunk + .05f, s));
    private static Vector3 Bore(float s, float z)
    {
        var (at, way) = Arch(s); float fade = S(0, .7f, z - North) * S(0, .7f, South - z), nook = Side(s, z); float off = fade * (.10f * Maker.Wave(s * .9f, z * .8f, 2912) + .045f * Maker.Wave(s * 2.6f, z * 2.4f, 2913) + .085f * Struck(s, z, nook > .5f)) + nook * (Deep + .10f * Maker.Wave(s * 2, z * 3, 2914));
        return new(Road(z) + at.X + way.X * off, Floor_(z) + at.Y + way.Y * off, z);
    }

    /// <summary>Which way a sheet looks. Both of them run from the east over the top to the west, and from north to south, so the outside is always on the same side, also below a ledge.</summary>
    private static Vector3 Faces(Func<float, float, Vector3> at, float u, float v, int side) { const float e = .0025f; var n = Vector3.Cross(at(Min(1, u + e), v) - at(Max(0, u - e), v), at(u, Min(1, v + e)) - at(u, Max(0, v - e))) * side; return n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : new(0, side, 0); }
    private static void In(Maker m, Matrix4x4 at, Action make) { var was = m.At; m.At = at * was; make(); m.At = was; }
    /// <summary>The trodden ground between the walls. At both mouths it goes under the road, in an uneven line.</summary>
    private static float Walked(float x, float z)
    {
        float off = Abs(x - Road(z)), rut = Abs(off - .62f), inside = Min(z - North, South - z) + .45f * Maker.Wave(x * 1.7f, z * .4f, 2926) + .15f * Maker.Wave(x * 6, z * 2, 2927), fade = S(-.5f, 1.1f, inside);
        return Max(float.Lerp(Land(x, z), Floor_(z), .6f * fade), Land(x, z) - .02f) - .06f + fade * (.11f - .035f * (1 - S(.05f, .20f, rut)) + .022f * Maker.Wave(x * 2.2f, z * 1.4f, 2923) + .05f * S(1.3f, 1.9f, off));
    }
    /// <summary>The ground of the side way. The hill already rises there.</summary>
    private static float Bottom(float x) => Max(Floor_(Mid) + .06f, Max(Land(x, Low), Max(Land(x, Mid), Land(x, High))) + .05f);
    private static float End(float z) => Road(z) + Wide + Deep;
    private const float Mid = (Low + High) / 2;

    private static void Build(Maker m, Maker fine, Maker inside)
    {
        m.Sheet(Rock, Outside, 100, 132, Vector3.UnitY, (u, v) => { var p = Outside(u, v); return new((u - .5f) * 26, v * 34); }, (u, v) => { var p = Outside(u, v); float moss = S(2, 11, p.Z) * S(-.25f, .5f, Maker.Wave(p.X * .8f, p.Z * .8f + p.Y, 2920)); return new(Vector3.Lerp(Vector3.One * (.82f + .22f * Maker.Wave(p.X * .4f, p.Y * .6f + p.Z * .4f, 2921)), new(.62f, .86f, .42f), .75f * moss), 1); }, (u, v, _) => Faces(Outside, u, v, 1));
        Vector2 Uv(float u, float v) => new(Of(Up, u), Of(Along, v));
        m.Sheet(Hewn, (u, v) => Bore(Of(Up, u), Of(Along, v)), Up.Length - 1, Along.Length - 1, Vector3.UnitY, Uv, (u, v) => { float s = Of(Up, u), z = Of(Along, v), damp = .5f + .5f * Maker.Wave(s * .5f, z * .35f, 2922), side = Side(s, z); return new(Vector3.One * (.70f + .35f * damp) * (1 - .25f * S(.6f, 0, Arch(s).At.Y)), Day(z) * (1 - .55f * side)); },
            (u, v, _) => Faces((a, b) => Bore(Of(Up, a), Of(Along, b)), u, v, -1));
        // The ground inside: trodden, with two ruts, and dry.
        m.Sheet(Trodden, (u, v) => { float z = float.Lerp(North - 1.2f, South + 1.2f, v), x = Road(z) + (u * 2 - 1) * 2.05f; return new(x, Walked(x, z), z); }, 22, 100, Vector3.UnitY, (u, v) => new(u * 4.1f, v * 26), (u, v) => new(Vector3.One * (.8f + .2f * Maker.Wave(u * 9, v * 40, 2924)), .25f + .75f * Day(float.Lerp(North - 1.2f, South + 1.2f, v))));
        m.Sheet(Trodden, (u, v) => { float z = float.Lerp(Low - .05f, High + .05f, v); float x = Road(z) + 1.6f + u * (Deep + .35f); return new(x, Bottom(x) + .02f * Maker.Wave(u * 5, v * 4, 2925), z); }, 14, 14, Vector3.UnitY, (u, v) => new(u * 2, v * 1.3f), (_, _) => new(.9f, .9f, .9f, .05f));
        // Beams at both ends and where the roof was bad.
        foreach (float z in (float[])[North + .15f, -7.6f, -3.1f, 5.2f, South - .15f]) In(m, Matrix4x4.CreateTranslation(Road(z), Floor_(z), z), () => { bool end = Abs(z) > 11; float h = 2.62f + (end ? .1f : 0), light = Day(z); var tint = Vector3.One * Sqrt(light); foreach (int s in (int[])[-1, 1]) m.Log(Prop, new(s * 1.60f, -.3f, .03f * s), new(s * 1.46f, h, 0), .115f, .10f, new(.02f * s, 0, .02f), tint, .07f, 14); m.Log(Prop, new(-1.85f, h + .10f, 0), new(1.88f, h + .13f, .02f), .12f, .108f, new(0, -.04f, 0), tint, .07f, 14); });
        // A beam over the side way: they had time to do it well.
        m.Log(Prop, new(Road(Low) + Wide + .06f, Floor_(Low) + Nook + .02f, Low - .24f), new(Road(High) + Wide + .06f, Floor_(High) + Nook + .06f, High + .26f), .105f, .095f, new(0, -.02f, 0), new(.45f, .43f, .42f), .07f, 14);
        // What was left: chisels worn to the length of a thumb, and a new one.
        In(inside, Matrix4x4.CreateTranslation(Road(Mid) + Wide + .35f, Bottom(Road(Mid) + Wide + .5f) + .01f, High - .27f), () => { for (int k = 0; k < 26; k++) { float a = Dice(k + 10) * Tau, r = .17f * Sqrt(Dice(k + 40)), len = .05f + .07f * Dice(k + 70); var at = new Vector3(Cos(a) * r, .012f + .055f * (1 - r / .17f) * Dice(k + 100), Sin(a) * r); float w = Dice(k + 130) * Tau; var way = new Vector3(Cos(w), .12f, Sin(w)) * len / 2; inside.Tube(Blade, [at - way, at, at + way], t => .0085f - .003f * t, new(.8f, .7f, .65f), 6, null, 0, true); } });
        In(inside, Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(End(Mid) - .52f, Bottom(End(Mid) - .3f) + .015f, Low + .35f), () => { inside.Tube(Blade, [new(0, .01f, 0), new(.12f, .01f, 0), new(.24f, .01f, 0)], t => .011f - .005f * t, null, 8, null, 0, true); inside.Log(Looks.Hinoki, new(.02f, .03f, .12f), new(.30f, .03f, .15f), .016f, .014f, default, new(.6f, .5f, .4f), .03f, 8); inside.Box(Blade, new(.09f, .045f, .045f), new Vector3(.30f, .035f, .15f), null, .006f, 1.4f); });
        // One stroke for each day, on the wall across from the side way.
        for (int k = 0; k < 230; k++) { int row = k / 46, x = k % 46; if (Dice(k + 900) < .04f) continue; float z = Mid - 1.35f + x * .058f + x / 5 * .022f, up = 1.72f - row * .145f; Vector3 a = Bore(Around - (up + Sunk), z), b = Bore(Around - (up - .085f + Sunk), z + .006f); inside.Tube(Looks.Ash, [a + new Vector3(.004f, 0, 0), b + new Vector3(.004f, 0, 0)], _ => .0042f, new Vector3(1.1f, 1.05f, 1) * (.5f + .3f * Dice(k)), 4); }
        // A saucer of oil on a ledge. Somebody has filled it.
        In(inside, Saucer, () => { inside.Slab(Hewn, new(-.06f, -.045f, 0), new(.30f, .07f, .26f), .1f, new(.8f), 4); Bowl(inside, Looks.Jar, .058f, .026f); inside.Turned(Looks.Water, new(0, .017f, 0), [new(0, 0), new(.045f, 0), new(.046f, .001f), new(0, .001f)], null, 20); inside.Tube(Looks.Straw, [new(.01f, .018f, 0), new(.04f, .024f, 0), new(.062f, .036f, 0)], _ => .0026f, new(.5f, .45f, .35f), 5); });
        for (int k = 0; k < 6; k++) { float a = PI * (.24f + .52f * k / 6), b = PI * (.24f + .52f * (k + 1) / 6); Vector3 Lip(float w) => new(Road(North) + Wide * Cos(w), Floor_(North) + Leg + Wide * Sin(w) + .015f, North + .06f); Snow.Icicles(m, Lip(a), Lip(b), .55f, 2930 + k, .085f); }
        // Young grass hangs down where it is spring.
        for (int k = 0; k < 420; k++) { float u = .16f + .68f * Dice(k + 1200), v = 1 - Turned_ * (.10f + 1.5f * Dice(k + 1700)); var p = Outside(u, v); if (Maker.Wave(p.X * 1.1f, p.Y * 1.1f, 2931) < .05f) continue; float len = .16f + .26f * Dice(k + 2200), w = Dice(k + 2700) * Tau; fine.Stalk(Looks.Leafy, p - new Vector3(0, .02f, .05f), p + new Vector3(Cos(w) * .14f, len * .45f, .10f + .16f * Dice(k)), .012f, new Vector3(1.0f, 1.5f, .55f) * (.8f + .5f * Dice(k + 3200)), new(0, -len * .5f, .06f)); }
    }
    private static readonly Matrix4x4 Saucer = Matrix4x4.CreateTranslation(Bore(Around - (1.24f + Sunk), -.95f) + new Vector3(.10f, 0, 0));

    private static float Ragged(float a) => .34f + .07f * Maker.Wave(Cos(a) * 1.6f, Sin(a) * 1.6f, 2940) + .055f * Fold(Cos(a) * 3.1f, Sin(a) * 3.1f, 2943) + .02f * Maker.Wave(Cos(a) * 9, Sin(a) * 9, 2944);
    /// <summary>What a third blow opens: a hole, dark and just wide enough, with its pieces on the ground before it.</summary>
    private static void Opened(Maker m)
    {
        float x = End(Mid) - .10f, y = Bottom(x) - .02f; m.Sheet(Night, (u, v) => { float a = u * Tau, r = v * Ragged(a); return new(x, y + .62f + 1.35f * r * Sin(a), Mid + r * Cos(a)); }, 40, 3, -Vector3.UnitX, (u, v) => new(u, v));
        // The broken edge, thick as a hand, with the light of the lamp on it.
        m.Sheet(Hewn, (u, v) => { float a = u * Tau, r = Ragged(a) * (1 + .34f * v * (.6f + .4f * Maker.Wave(Cos(a) * 5, Sin(a) * 5, 2941))); return new(x + .05f - .10f * Sin(v * PI) - .02f * v + .02f * Maker.Wave(a * 6, v * 5, 2942), y + .62f + 1.35f * r * Sin(a), Mid + r * Cos(a)); }, 90, 8, -Vector3.UnitX, (u, v) => new(u * 2.4f, v * .2f), (u, v) => new(1.15f, 1.1f, 1.05f, .10f));
        for (int k = 0; k < 34; k++) { float s = .03f + .13f * Pow(Dice(k + 3400), 3); m.Stone(Hewn, new(x - .12f - .75f * Sqrt(Dice(k + 3440)), y + .07f + s * .3f, Mid + (Dice(k + 3480) - .5f) * 1.0f), new Vector3(s, s * .7f, s * 1.1f), Dice(k + 3520) * 6, .9f, new(.26f, .24f, .22f), 9); }
    }
    /// <summary>Bare and wet feet, that go beside whoever let them out, and stop where the light begins.</summary>
    private static void Feet(Maker m, int way)
    {
        float from = Mid, to = way > 0 ? South + .7f : North - .7f; int n = (int)(Abs(to - from) / .58f); for (int k = 0; k <= n; k++)
        {
            float z = from + way * k * .58f, x = Road(z) + .78f + .10f * (k % 2 * 2 - 1) + .06f * Maker.Wave(k * .3f, 0, 2950), dry = 1 - .55f * k / n, s = k % 2 == 0 ? 1 : -1; if (k == 0) x += .8f;
            void Dab(float dx, float dz, float rx, float rz) => m.Sheet(Wet, (u, v) => { float a = u * Tau; float px = x + s * way * dx + Cos(a) * rx * v * dry, pz = z + way * dz + Sin(a) * rz * v; float up = k < 3 && px > Road(pz) + 1.7f ? Bottom(px) + .025f : Max(Walked(px, pz), Land(px, pz)) + .009f; return new(px, up, pz); }, 14, 2, Vector3.UnitY, (u, v) => new(u, v));
            Dab(0, -.090f, .036f, .046f); Dab(.012f, .005f, .024f, .060f); Dab(0, .065f, .044f, .036f); for (int t = 0; t < 5; t++) Dab(-.036f + t * .018f, .118f - .007f * t * (t > 1 ? 1 : .3f), .0085f, .011f);
        }
    }
    private static Mesh Covered()
    {
        // Snow on the back of the rock, as deep as winter reaches.
        float Thick(float u, float v) { var p = Outside(u, v); var a = Outside(u + .008f, v) - Outside(u - .008f, v); var b = Outside(u, Min(1, v + .006f)) - Outside(u, Max(0, v - .006f)); float up = Abs(Vector3.Normalize(Vector3.Cross(a, b)).Y); return S(.42f, .74f, up + .06f * Maker.Wave(p.X * 1.4f, p.Z * 1.4f, 2960)) * (1 - S(-3.5f, 1.5f, p.Z + 1.6f * Maker.Wave(p.X * .5f, p.Z * .5f, 2961))) * S(.03f, .12f, u) * (1 - S(.88f, .97f, u)); }
        const int wide = 210, deep = 190; const float till = .66f; var thick = new float[wide + 1, deep + 1]; for (int j = 0; j <= deep; j++) for (int i = 0; i <= wide; i++) thick[i, j] = Thick(Math.Clamp(i / (float)wide, .009f, .991f), .03f + j / (float)deep * (till - .03f));
        float At(float u, float v) { int i = Math.Clamp((int)Round(u * wide), 0, wide), j = Math.Clamp((int)Round(v * deep), 0, deep); float sum = 0, many = 0; for (int y = Math.Max(0, j - 2); y <= Math.Min(deep, j + 2); y++) for (int x = Math.Max(0, i - 2); x <= Math.Min(wide, i + 2); x++) { sum += thick[x, y]; many++; } return sum / many; }
        var snow = new Snow(); snow.Sheet(wide, deep, (u, v) => { float t = At(u, v); var p = Outside(u, .03f + v * (till - .03f)); return p + new Vector3(0, .30f * Sqrt(t) - .09f * (1 - S(0, .2f, t)), 0); }, (_, _) => new(0, 0, 0, 1), (u, v) => At(u, v) <= .004f && At(u + 1f / wide, v) <= .004f && At(u - 1f / wide, v) <= .004f && At(u, v + 1f / deep) <= .004f && At(u, v - 1f / deep) <= .004f, Heart); return snow.Done(.35f);
    }
    private static readonly Lazy<(House All, House Hole, House Out, House Back, Mesh Snow)> Made = new(() => (new("tunnel", Build, 16) { Plain = 60, FineLayer = Shades.Fine }, new("tunnel-hole", (m, _, _) => Opened(m), 1), new("tunnel-feet", (m, _, _) => Feet(m, 1), 12) { Throws = false }, new("tunnel-back", (m, _, _) => Feet(m, -1), 12) { Throws = false }, Covered()));
    private static Task? _coming;

    // ---------------------------------------------------------------- the third

    private sealed class Now { public long Knocked = -1; public int Follows, Still; public Vector3 Last; public bool Inside; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Within(Vector3 p) { var o = p - Middle; return o.Z > North && o.Z < South && Abs(o.X - Road(o.Z)) < 3.6f; }
    private static Vector3 Wall => Middle + new Vector3(End(Mid) - .1f, Floor_(Mid) + 1.05f, Mid);
    private static int Blows(ProjectGame w) => int.TryParse(w.Fact("tunnel.blows"), out int n) ? n : 0;

    public static void Step(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Middle) > 60) return; var now = Games.GetOrCreateValue(w); if (Show.Stage?.Contains(":third") == true && w.Fact("tunnel.free") == "") { w.Facts["tunnel.blows"] = "3"; w.Facts["tunnel.free"] = "south"; }
        // Whoever is there answers with one knock more.
        if (now.Knocked >= 0) { long since = w.Tick - now.Knocked; if (since == 26) w.Cue("little-knock", Wall, .9f); if (since is 105 or 135 or 165) w.Cue("little-knock", Wall + new Vector3(.8f, 0, 0), .55f); if (since == 215) { now.Knocked = -1; w.Facts["tunnel.answer"] = "1"; } }
        if (Blows(w) < 3 || w.Fact("tunnel.free") != "") return; var feet = w.Hunter.Feet; bool inside = Within(feet);
        if (inside) { now.Inside = true; float gone = Exact.Far(feet, now.Last); if (gone > .62f) { now.Last = feet; now.Still = 0; now.Follows++; if (now.Follows > 2) w.Cue("run-bare", feet - w.Hunter.Ahead * 1.9f, .34f); } else if (++now.Still == 26 && now.Follows > 3) w.Cue("run-bare", feet - w.Hunter.Ahead * 1.4f, .30f); }
        else if (now.Inside && now.Follows > 5) { w.Facts["tunnel.free"] = feet.Z > Middle.Z ? "south" : "north"; w.Cue("breath", feet - w.Hunter.Ahead * .6f, .5f); }
    }

    /// <summary>How far south of the border of the seasons a point is, for the weather. Elsewhere they meet over a long stretch of road. Here winter ends in the dark, between one mouth and the other.</summary>
    internal static float South_(Vector3 at) { var tunnel = Isle.Of("tunnel").At; float was = at.Z - Isle.Middle.Z, near = 1 - S(70, 190, Exact.Far(at, tunnel)); return near <= 0 ? was : float.Lerp(was, Math.Clamp((at.Z - tunnel.Z - 1) * 160 / 17, -80, 80), near); }
    /// <summary>From 0 to 1, how much the wood is all blossom where one comes out.</summary>
    internal static float Blossom(float x, float z) => 1 - S(28, 62, Vector2.Distance(new(x, z), new(-1541, 132)));
    public static bool Tended(Vector3 p) { float x = p.X - Middle.X, z = p.Z - Middle.Z; return z > North - .9f && z < South + .9f && x > West - 1 && x < East + 1; }
    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); void Wall(float z0, float z1, float x0, float x1) { float z = (z0 + z1) / 2, r = Road(z); plan.Box(Middle + new Vector3(r + (x0 + x1) / 2, Floor_(z) - 3, z), new(x1 - x0, 9, z1 - z0), 0, clear); }
        for (int k = 0; k < 8; k++) Wall(North + k * 3, North + k * 3 + 3, -10.8f, -Wide + .12f); foreach (var (a, b) in ((float, float)[])[(North, -9), (-9, -6), (-6, -3), (-3, Low), (High, 4.5f), (4.5f, 7), (7, 9.5f), (9.5f, South)]) Wall(a, b, Wide - .12f, 12.6f); Wall(Low, High, Wide + Deep - .15f, 12.6f);
        plan.Handles.Add(new("tunnel.knock", Tunnel.Wall, "Knock on the end of the wall", g => { g.Facts["tunnel.knock"] = "1"; Games.GetOrCreateValue(g).Knocked = g.Tick; g.Cue("little-knock", Tunnel.Wall, .9f); }) { Reach = 2.0f, When = g => g.Fact("tunnel.knock") == "" });
        plan.Handles.Add(new("tunnel.strike", Tunnel.Wall, "Strike where it answered", g => { int n = Blows(g) + 1; g.Facts["tunnel.blows"] = n.ToString(); g.Cue("stone", Tunnel.Wall, 1); if (n < 3) return; g.Cue("break", Tunnel.Wall, .8f); g.Tell("Behind it the marks go on. They were cut from the other side.", 330); }) { Reach = 2.0f, When = g => g.Fact("tunnel.answer") != "" && Blows(g) < 3 });
        foreach (int way in (int[])[-1, 1]) { float z = way > 0 ? South + .5f : North - .5f; plan.Handles.Add(new("tunnel.feet" + way, Middle + new Vector3(Road(z) + .78f, Land(Road(z) + .78f, z) + .1f, z), "Look at the last step", g => { g.Facts["tunnel.seen"] = "1"; g.Charms++; g.Cue("paper", g.Hunter.Feet, .6f); g.Tell("Three went out. The bare feet stop here, both side by side. Between them lies a charm, wet through.", 360); }) { Reach = 2.8f, When = g => g.Fact("tunnel.free") == (way > 0 ? "south" : "north") && g.Fact("tunnel.seen") == "" }); }
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 230) return;
        _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(() => { var made = Made.Value; while (made.All.Ahead() || made.Hole.Ahead() || made.Out.Ahead() || made.Back.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); if (!_coming.IsCompleted) return;
        if (!canvas.Sees(Middle, 21, 230)) return; var here = Matrix4x4.CreateTranslation(Middle); var (all, hole, @out, back, snow) = Made.Value; all.Draw(canvas, here); canvas.Scene.Batches.Add(new(snow, [new(here, Vector4.One)]) { StaticTransforms = true, Id = "tunnel-snow", Passes = RenderPass.Color, Layers = Shades.Fine });
        if (Blows(w) >= 3 && far < 40) hole.Draw(canvas, here); if (far < 45 && w.Fact("tunnel.free") is var free and not "") (free == "south" ? @out : back).Draw(canvas, here);
        if (far > 45) return; var flame = Middle + Vector3.Transform(new Vector3(.064f, .050f, 0), Saucer); float flicker = 1 + .06f * Sin(canvas.Time * 9.1f) + .05f * Sin(canvas.Time * 23.3f); canvas.Glow(Matrix4x4.CreateScale(.0055f, .015f * flicker, .0055f) * Matrix4x4.CreateTranslation(flame));
        canvas.Lights.Add(LocalLight.Point(flame + new Vector3(.12f, .10f, 0), new Vector3(1, .55f, .22f) * 3.2f * flicker, 9) with { Scatter = .12f, Falloff = 1.2f });
    }
}
