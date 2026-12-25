using System.Numerics;
using Mantis.Core;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Yokai;

/// <summary>
/// What one finds above the mill pond by day. Behind the sluice a stream bed leads up the slope, without water since the summer, to a spring that somebody has dug out with
/// four fingers on each hand. From there small prints go down to a grave under the trees. All places are counted from the middle of the pond.
/// </summary>
internal static class DryBed
{
    public static readonly Vector2 Spring = new(-19, -34);
    /// <summary>The bed, from the spring down to the gate.</summary>
    internal static readonly Vector2[] Way = [Spring, new(-21.2f, -30.5f), new(-19.6f, -26.5f), new(-16.4f, -23.2f), new(-15.8f, -19.6f), new(-13.6f, -15.9f)];
    /// <summary>Where the small feet went: from the spring to the grave.</summary>
    internal static readonly Vector2[] Feet = [Spring + new Vector2(-1.2f, 1.6f), new(-24.5f, -24), new(-26, -10), new(-24.6f, 4), new(-20.8f, 13.4f)];
    private const float Hole = 1.7f, Deep = .55f;

    /// <summary>The ground with the hole in it, which the pond asks for.</summary>
    public static float Dig(float x, float z, float land)
    {
        var p = new Vector2(x - MillPond.Middle.X, z - MillPond.Middle.Z); float far = Vector2.Distance(p, Spring); return far > Hole ? land : land - Deep * Easing.Smooth(1 - far / Hole);
    }
    /// <summary>How far a point lies outside the bed. No tree or boulder stands in the first four metres, and no fern in the first.</summary>
    public static float Outside(float x, float z)
    {
        var q = new Vector2(x - MillPond.Middle.X, z - MillPond.Middle.Z); if (Vector2.Distance(q, new(-17, -24)) > 26) return 99; float off = Vector2.Distance(q, Spring) - 1.9f; for (int i = 0; i + 1 < Way.Length; i++) off = Math.Min(off, Off(q, Way[i], Way[i + 1])); return off;
    }
    private static float Off(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; return Vector2.Distance(p, a + d * Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1)); }

    private static float Dice(int k) => Maker.Dice(k, 610);
    private static Vector3 Land(Vector2 p, float up = 0) => Ground.On(MillPond.Middle + new Vector3(p.X, 0, p.Y), up);
    private static IEnumerable<(Vector2 At, Vector2 Ahead)> Along(Vector2[] way, float step)
    {
        float left = 0; for (int i = 0; i + 1 < way.Length; i++) { var d = way[i + 1] - way[i]; float l = d.Length(); d /= l; float t = left; for (; t < l; t += step) yield return (way[i] + d * t, d); left = t - l; }
    }

    // Stones on both sides, and between them mud that has dried to plates.
    private static House Bed(int half) => new("dry-bed-" + half, (m, _, _) =>
    {
        var all = Along(Way, .30f).ToArray(); int n = all.Length / 2; var part = half == 0 ? all[..n] : all[n..]; var o = Land(Way[half == 0 ? 1 : 3]); int k = half * 1000;
        foreach (var (at, ahead) in part)
        {
            var side = new Vector2(-ahead.Y, ahead.X); k++; if (Vector2.Distance(at, Spring) < 2.1f) continue;
            foreach (int s in (int[])[-1, 1]) if (Dice(k * 7 + s) < .80f) m.Stone(Looks.Field, Land(at + side * (s * (.62f + .30f * Dice(k * 7 + s + 2)))) - o, new Vector3(.42f, .27f, .34f) * (.45f + .85f * Dice(k * 7 + s + 4) * Dice(k * 11 + s)), k * 2.1f + s, .65f, new Vector3(.62f, .60f, .54f) * (.7f + .5f * Dice(k * 13 + s)), 12);
            for (int i = 0; i < 4; i++) { float c = -.48f + .96f * Dice(k * 17 + i), size = .09f + .13f * Dice(k * 19 + i); m.Slab(Looks.Loam, Land(at + side * c + ahead * (.3f * Dice(k * 23 + i)), .010f + .012f * Dice(k * 29 + i)) - o, new(size * 1.3f, .022f, size), Dice(k * 31 + i) * 3, new Vector3(1.25f, 1.16f, 1) * (.72f + .4f * Dice(k * 37 + i)), 3.2f); }
        }
    }, 9);
    private static readonly House Upper = Bed(0), Lower = Bed(1);

    /// <summary>The hole: a rim of thrown-out clay, grooves of four fingers down its sides, and at the bottom a little water, not enough for a bird.</summary>
    private static readonly House Dug = new("dry-spring", (m, _, _) =>
    {
        var o = Land(Spring); float H(Vector2 p, float a, float r)
        {
            float heap = .5f + .5f * Maker.Wave(Cos(a) * 2.3f + 3, Sin(a) * 2.3f, 611), rim = .30f * Exp(-Pow((r - 1.50f - .16f * heap) / (.18f + .16f * heap), 2)) * heap * heap; float clods = (.030f * Abs(Maker.Wave(p.X * 9, p.Y * 9, 617)) + .016f * Abs(Maker.Wave(p.X * 21, p.Y * 21, 618))) * Smooth(1.10f, 1.45f, r);
            // Hands pulled the clay up in strokes, four grooves side by side.
            float stroke = a * 13 / Tau, id = Floor(stroke), f = stroke - id, inside = Smooth(1.42f, 1.05f, r) * Smooth(.22f, .42f, r), long_ = Smooth(.35f + .5f * Dice((int)id + 40), .30f + .5f * Dice((int)id + 40) + .1f, r);
            float grooves = f is > .15f and < .85f ? -.034f * Pow(Abs(Sin((f - .15f) / .70f * 4 * PI)), .7f) : .012f; return Ground.Height(MillPond.Middle.X + p.X, MillPond.Middle.Z + p.Y) - o.Y + .055f + rim + clods + grooves * inside * long_ + .018f * Maker.Wave(p.X * 5, p.Y * 5, 612);
        }
        m.Sheet(Looks.Loam, (u, v) => { float a = u * Tau, r = 2.05f * v; var p = Spring + new Vector2(Cos(a), Sin(a)) * r; float h = H(p, a, r); return new(p.X - Spring.X, h - .09f * Smooth(1.75f, 2.05f, r), p.Y - Spring.Y); }, 260, 46, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * 2, (_, v) => { float wet = Smooth(.55f, .15f, v); return new(Vector3.Lerp(new Vector3(.66f, .60f, .55f) * (1 - .28f * Smooth(.8f, 1, v)), new(.27f, .24f, .22f), wet), 1); });
        m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .24f, .075f, Sin(u * Tau) * v * .19f), 22, 2, Vector3.UnitY, (_, _) => default);
        for (int i = 0; i < 70; i++) { float a = Dice(i + 60) * Tau, r = 1.30f + .95f * Dice(i + 90); m.Stone(Looks.Loam, Land(Spring + new Vector2(Cos(a), Sin(a)) * r, .10f) - o, new Vector3(.26f, .17f, .22f) * (.25f + .85f * Dice(i + 120) * Dice(i + 260)), i * 1.7f, .35f, new Vector3(.62f, .56f, .51f) * (.8f + .35f * Dice(i + 150)), 10); }
    }, 3);

    // Four toes, and skin between them. The mud has kept them, so they are only pressed in and dark.
    private static House Tracks(string name, Vector2[] way, Vector2 at, float radius, float gone) => new(name, (m, _, _) =>
    {
        var o = Land(at); int i = 0;
        foreach (var (p, ahead) in Along(way, .36f))
        {
            if (Maker.Wave(i++ * .13f, 3, 613) < gone) continue; var side = new Vector2(-ahead.Y, ahead.X); int s = i % 2 * 2 - 1; var foot = p + side * (s * .08f);
            Vector3 At(Vector2 q, float up) => Land(q, up) - o;
            m.Sheet(Looks.Dark, (u, v) => { float a = u * Tau, r = v * (1 + .10f * Maker.Wave(Cos(a) * 2, Sin(a) * 2 + i, 614)); return At(foot + side * (Cos(a) * .032f * r * (1 + .5f * Sin(a))) + ahead * (Sin(a) * .060f * r), .016f - .004f * v); }, 14, 2, Vector3.UnitY, (_, _) => default, (_, _) => new(1.6f, 1.5f, 1.4f, 1));
            for (int k = 0; k < 4; k++) { var toe = foot + ahead * (.082f + .014f * Sin(k * 1.05f)) + side * ((k - 1.5f) * .027f); m.Sheet(Looks.Dark, (u, v) => { float a = u * Tau; return At(toe + side * (Cos(a) * .010f * v) + ahead * (Sin(a) * .021f * v), .016f - .003f * v); }, 9, 1, Vector3.UnitY, (_, _) => default, (_, _) => new(1.6f, 1.5f, 1.4f, 1)); }
        }
    }, radius);
    private static readonly House Down = Tracks("prints-bed", [.. Way.Reverse()], new(-18, -25), 13, -.25f), Over = Tracks("prints-grave", Feet, new(-24.5f, -8), 25, -.35f);

    /// <summary>The grave: a stone as the river made it, that leans a little, with moss on its shoulders and three signs cut in: child of the river. Before it a flat one with cucumbers.</summary>
    private static readonly House Grave = new("mill-grave", (m, fine, _) =>
    {
        var o = Land(MillersDaughter.Mound); var table = new Vector3(0, .055f, 0); m.Stone(new("fieldstone", new Wear(.45f, .3f, .55f), 1, true), table, new(.92f, .22f, .60f), .4f, .30f, new(.78f, .77f, .72f), 34);
        for (int i = 0; i < 5; i++) Put(fine, table + new Vector3(-.21f + i * .098f, .118f - .012f * Abs(i - 2), .03f * (Dice(i) - .5f)), .4f + .16f * (Dice(i + 5) - .5f), q => Watermill.Cucumber(q, .14f + .018f * i, i is 1 or 3)); Put(fine, table + new Vector3(.30f, .092f, -.02f), 1.1f, Watermill.Fish);
        // A brother lies here. Nobody says so.
        var foot = Land(MillersDaughter.Mound + new Vector2(-.75f, .82f)) - o; var turn = Matrix4x4.CreateRotationY(Atan2(.75f, -.82f)); var was = m.At; m.At = Matrix4x4.CreateRotationX(.13f) * Matrix4x4.CreateRotationZ(-.10f) * turn * Matrix4x4.CreateTranslation(foot + new Vector3(0, -.10f, 0));
        const float high = .86f; float Wide(float y) => .215f * Pow(Math.Clamp(1 - Pow(Math.Clamp(y / high, 0, 1), 3.2f), 0, 1), .42f) * (1 + .10f * Sin(y * 7 + 1)); float Thick(float y) => .135f * Pow(Math.Clamp(1 - Pow(Math.Clamp(y / high, 0, 1), 4), 0, 1), .5f) * (1.10f - .25f * y);
        Vector3 Skin(float a, float y) { float c = Cos(a), s = Sin(a), x = Wide(y) * MathF.Sign(c) * Pow(Abs(c), .72f), z = Thick(y) * MathF.Sign(s) * Pow(Abs(s), .55f); float bump = 1 + .055f * Maker.Wave(x * 9 + 2, y * 7 + z * 5, 615) + .018f * Maker.Wave(x * 30, y * 26 + z * 20, 616); return new(x * bump, y, z * bump); }
        m.Sheet(new("fieldstone", new Wear(.55f, .35f, .62f) { Uneven = .9f }, 1, true), (u, v) => Skin(u * Tau, high * (1 - (1 - v) * (1 - v))), 72, 48, Vector3.UnitZ, (u, v) => new(u * 1.2f, v * high), (_, v) => new(.86f, .85f, .80f, .30f + .7f * v), (u, v, n) => { var p = Skin(u * Tau, high * (1 - (1 - v) * (1 - v))); return v > .97f ? Vector3.Normalize(n + new Vector3(0, 2, 0)) : Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 ? -n : n; });
        // A stroke lies on the face of the stone, wherever that is.
        Vector3 Face(float x, float y) { float lo = .02f, hi = PI - .02f; for (int i = 0; i < 24; i++) { float mid = (lo + hi) / 2; if (Skin(mid, y).X > x) lo = mid; else hi = mid; } return Skin(lo, y) + new Vector3(0, 0, .0015f); }
        void Cut(float y, float size, params Vector2[] line) { var path = new List<Vector3>(); for (int i = 0; i + 1 < line.Length; i++) for (int k = i == 0 ? 0 : 1; k <= 6; k++) { var p = Vector2.Lerp(line[i], line[i + 1], k / 6f) * size; path.Add(Face(p.X, y + p.Y)); } m.Tube(Looks.Dark, path.ToArray(), t => size * (.062f + .030f * Sin(t * 5 + 1)), new(2.2f, 2.1f, 1.9f), 6, null, 0, true); }
        Cut(.62f, .150f, new(-.42f, .42f), new(-.40f, 0), new(-.52f, -.42f)); Cut(.62f, .150f, new(0, .34f), new(0, -.32f)); Cut(.62f, .150f, new(.42f, .44f), new(.42f, -.46f));
        Cut(.44f, .145f, new(-.04f, .50f), new(.06f, .36f)); Cut(.44f, .145f, new(-.36f, .20f), new(.34f, .22f), new(-.38f, -.32f)); Cut(.44f, .145f, new(-.40f, -.30f), new(-.05f, -.40f), new(.50f, -.42f));
        Cut(.26f, .150f, new(-.32f, .42f), new(.32f, .42f), new(.04f, .14f)); Cut(.26f, .150f, new(.04f, .16f), new(.06f, -.34f), new(-.14f, -.44f)); Cut(.26f, .150f, new(-.50f, .06f), new(.50f, .08f));
        m.At = was; m.Turned(Looks.Bowl, foot + new Vector3(.30f, .015f, -.30f), [new(.030f, 0), new(.034f, .008f), new(.060f, .030f), new(.072f, .052f), new(.068f, .052f), new(.052f, .026f), new(0, .014f)], new(.55f, .62f, .60f), 22); m.Turned(Looks.Water, foot + new Vector3(.30f, .052f, -.30f), [new(0, 0), new(.062f, 0), new(.062f, .003f), new(0, .003f)], null, 18);
        for (int i = 0; i < 9; i++) { float a = i * Tau / 9; var p = MillersDaughter.Mound + new Vector2(-1.15f, 1.28f) + new Vector2(Cos(a) * .42f, Sin(a) * .62f); m.Stone(Looks.Field, Land(p, .01f) - o, new Vector3(.17f, .12f, .15f) * (.7f + .6f * Dice(i + 200)), i, .5f, new(.66f, .64f, .58f), 12); }
    }, 2.5f);

    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static void Draw(Canvas canvas, bool tracks)
    {
        void One(House what, Vector2 at) => what.Draw(canvas, Matrix4x4.CreateTranslation(Land(at))); One(Upper, Way[1]); One(Lower, Way[3]); One(Dug, Spring); One(Grave, MillersDaughter.Mound); if (!tracks) return; One(Down, new(-18, -25)); One(Over, new(-24.5f, -8));
    }
}
