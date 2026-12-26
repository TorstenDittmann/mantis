using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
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
    // Nobody digs a circle: a deep middle, a second try beside it, and the side toward the bed, where the ground slid in.
    private static readonly (Vector2 At, float Wide, float Deep)[] Pits = [(Spring, 1.35f, .98f), (Spring + new Vector2(.95f, -.60f), 1.05f, .62f), (Spring + new Vector2(-.70f, 1.05f), 1.05f, .50f)];
    /// <summary>How deep somebody has dug there, and how far it is to the edge.</summary>
    private static (float Deep, float Out) Pit(Vector2 p) { float deep = 0, out_ = 99; foreach (var q in Pits) { float far = Vector2.Distance(p, q.At); out_ = Math.Min(out_, far - q.Wide); if (far < q.Wide) { float d = q.Deep * Easing.Smooth(Math.Min(1, (1 - far / q.Wide) * 1.25f)); deep += d * d; } } return ((float)Math.Sqrt(deep), out_); }

    /// <summary>The ground with the hole in it, which the pond asks for.</summary>
    public static float Dig(float x, float z, float land)
    {
        var p = new Vector2(x - MillPond.Middle.X, z - MillPond.Middle.Z); return Vector2.Distance(p, Spring) > 3 ? land : land - Pit(p).Deep;
    }
    /// <summary>How far a point lies outside the bed. No tree or boulder stands in the first four metres, and no fern in the first.</summary>
    public static float Outside(float x, float z)
    {
        var q = new Vector2(x - MillPond.Middle.X, z - MillPond.Middle.Z); float found = Math.Min(Vector2.Distance(q, Ring) - 1.9f, Vector2.Distance(q, Halter) - 1.1f); if (Vector2.Distance(q, new(-17, -24)) > 26) return found; float off = Math.Min(found, Vector2.Distance(q, Spring) - 1.9f); for (int i = 0; i + 1 < Way.Length; i++) off = Math.Min(off, Off(q, Way[i], Way[i + 1])); return off;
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
        var all = Along(Way, .52f).ToArray(); int n = all.Length / 2; var part = half == 0 ? all[..n] : all[n..]; var o = Land(Way[half == 0 ? 1 : 3]); int k = half * 1000;
        foreach (var (at, ahead) in part)
        {
            var side = new Vector2(-ahead.Y, ahead.X); k++; if (Vector2.Distance(at, Spring) < 2.1f) continue;
            foreach (int s in (int[])[-1, 1]) if (Dice(k * 7 + s) < .80f) m.Stone(Looks.Field, Land(at + side * (s * (.62f + .30f * Dice(k * 7 + s + 2)))) - o, new Vector3(.66f, .46f, .54f) * (.42f + 1.05f * Dice(k * 7 + s + 4) * Dice(k * 11 + s)), k * 2.1f + s, .75f, (Dice(k * 13 + s) > .5f ? new Vector3(.86f, .80f, .70f) : new Vector3(.52f, .55f, .66f)), 10);
            for (int i = 0; i < 3; i++) { float c = -.42f + .40f * i + .12f * (Dice(k * 17 + i) - .5f), size = .20f + .20f * Dice(k * 19 + i); m.Slab(Looks.Loam, Land(at + side * c + ahead * (.3f * Dice(k * 23 + i)), .010f + .012f * Dice(k * 29 + i)) - o, new(size * 1.3f, .040f, size), Dice(k * 31 + i) * 3, Dice(k * 37 + i) > .4f ? new Vector3(1.30f, 1.08f, .80f) : new Vector3(.88f, .72f, .60f), 3.2f, null, 10); }
        }
    }, 9) { Plain = 24, Layers = Shades.Fine };
    private static readonly House Upper = Bed(0), Lower = Bed(1);

    /// <summary>The hole, torn open by hands: on one side the ground has broken in, roots hang out of the other, clods lie where they were thrown, and in the deepest corner stands water, not enough for a bird.</summary>
    private static readonly House Dug = new("dry-spring", (m, fine, _) =>
    {
        float Edge(float a) { float r = .6f; while (r < 2.6f && Pit(Spring + new Vector2(Cos(a), Sin(a)) * r).Out < 0) r += .02f; return r; }
        // The island keeps its height once a metre, which would make a pyramid of the hole. So this is the slope as it was, and what hands took out of it.
        var o = Land(Spring); float Slope(Vector2 p) { float x = (p.X - Spring.X) / 6.4f + .5f, z = (p.Y - Spring.Y) / 6.4f + .5f; float G(float i, float k) => Ground.Height(MillPond.Middle.X + Spring.X + i * 3.2f, MillPond.Middle.Z + Spring.Y + k * 3.2f); return float.Lerp(float.Lerp(G(-1, -1), G(1, -1), x), float.Lerp(G(-1, 1), G(1, 1), x), z); }
        float H(Vector2 p, float a)
        {
            var (deep, out_) = Pit(p); out_ += .10f * Maker.Wave(Cos(a) * 5, Sin(a) * 5, 622); float slid = Exp(-Pow(MathF.IEEERemainder(a - 2.16f, Tau) / .55f, 2));
            // The thrown clay lies in heaps, and none where the side slid in.
            float heap = Smooth(-.25f, .70f, Maker.Wave(Cos(a) * 1.7f + 5, Sin(a) * 1.7f, 623) + .4f * Cos(a + .5f)) * (1 - slid), rim = .34f * heap * Exp(-Pow((out_ - .24f) / .19f, 2));
            float rough = .090f * Abs(Maker.Wave(p.X * 2.4f, p.Y * 2.4f, 612)) + .030f * Maker.Wave(p.X * 6, p.Y * 6, 617);
            // Here and there four fingers went down the wall. Not all round.
            float stroke = a * 9 / Tau, id = Floor(stroke), f = stroke - id, hand = Dice((int)id + 40) > .50f && f is > .30f and < .70f ? -.034f * Pow(Abs(Sin((f - .30f) / .40f * 4 * PI)), .8f) * Smooth(.62f, .45f, deep) * Smooth(.05f, .16f, deep) : 0;
            float now = Ground.Height(MillPond.Middle.X + p.X, MillPond.Middle.Z + p.Y), was = Slope(p) - .52f * deep, y = float.Lerp(now, Math.Max(was, now + .01f), Smooth(.55f, -.05f, out_)); return y - o.Y + .055f + rim + rough * (.45f + .55f * Smooth(.9f, .4f, deep)) + hand;
        }
        const float far = 2.75f; m.Sheet(Looks.Loam, (u, v) => { float a = u * Tau, r = far * Pow(v, .85f); var p = Spring + new Vector2(Cos(a), Sin(a)) * r; return new(p.X - Spring.X, H(p, a) - .16f * Smooth(.45f, .95f, Pit(p).Out + .16f * Maker.Wave(Cos(a) * 4, Sin(a) * 4, 624) + 1.2f * Smooth(2.5f, far, r)), p.Y - Spring.Y); }, 120, 40, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * Pow(v, .85f) * far, (u, v) => { float a = u * Tau, r = far * Pow(v, .85f); var p = new Vector2(Cos(a), Sin(a)) * r; float deep = Pit(Spring + p).Deep + .16f * Maker.Wave(p.X * 3, p.Y * 3, 625); return new(deep > .60f ? new(.115f, .095f, .125f) : deep > .30f ? new(.24f, .165f, .125f) : deep > .06f ? new(.44f, .29f, .17f) : new(.62f, .47f, .30f), 1); });
        // The water lies in the lowest corner and has the shape of that corner, because the mud comes through it.
        m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .8f, H(Spring, 0) + .085f, Sin(u * Tau) * v * .8f), 30, 3, Vector3.UnitY, (_, _) => default);
        // Clods with edges, thrown out in a fan, and one that rolled back in.
        for (int i = 0; i < 24; i++) { float a = -.9f + (Dice(i + 60) - .5f) * 4.1f, r = Edge(a) * (1.08f + .85f * Dice(i + 90) * Dice(i + 91)), size = 1.1f + 1.9f * Pow(Dice(i + 120), 3); if (i % 16 == 5) r = Edge(a) * .55f; var p = Spring + new Vector2(Cos(a), Sin(a)) * r; m.Stone(Looks.Loam, new Vector3(p.X - Spring.X, H(p, a) + .012f, p.Y - Spring.Y), new Vector3(.115f, .075f, .095f) * size, i * 1.7f, .95f, Dice(i + 150) > .5f ? new Vector3(.54f, .38f, .24f) : new Vector3(.34f, .25f, .21f), 8); }
        // Roots of the trees around. Something has bitten the thick ones through.
        for (int i = 0; i < 9; i++)
        {
            float a = 3.6f + 2.9f * Dice(i + 300), r = Edge(a), thick = .022f + .050f * Dice(i + 320) * Dice(i + 321), long_ = .35f + .65f * Dice(i + 340), up = Ground.Height(MillPond.Middle.X + Spring.X + Cos(a) * (r + .1f), MillPond.Middle.Z + Spring.Y + Sin(a) * (r + .1f)) - o.Y + .06f; var side = new Vector3(-Sin(a), 0, Cos(a)); var out_ = new Vector3(Cos(a), 0, Sin(a)); var path = new List<Vector3>();
            for (int k = 0; k <= 7; k++) { float t = k / 7f; path.Add(out_ * (r + .16f - long_ * t * 1.05f) + side * (.10f * Sin(t * 4 + i) * t) + new Vector3(0, up - .05f - .05f * Dice(i + 360) - .30f * t * t * long_ + .02f * Sin(t * 7 + i * 2), 0)); }
            fine.Tube(Looks.Cedar, path.ToArray(), t => thick * (1.1f - (thick > .032f ? .35f : .85f) * t), new Vector3(.62f, .40f, .27f) * (.7f + .5f * Dice(i + 380)), 7, null, i, true);
        }
    }, 3) { Plain = 16, Layers = Shades.Fine };

    /// <summary>Two things that say what sort of child of the river it is. They are no signs one can write down, only things one sees on the way.</summary>
    internal static readonly Vector2 Ring = new(-10.5f, 10.5f), Halter = new(1.5f, -12.6f);
    /// <summary>Where children wrestle the ground is bare and dark, and it goes over into the wood by itself. No line, no rope: only feet have made it.</summary>
    private static Mesh Trodden => field ??= Bare();
    private static float Worn(float a) => 1.85f + .34f * Maker.Wave(Cos(a) * 1.7f + 5, Sin(a) * 1.7f, 635) + .22f * Maker.Wave(Cos(a) * 5, Sin(a) * 5 + 3, 636) + .65f * Exp(-Pow(MathF.IEEERemainder(a - 3.60f, Tau) / .28f, 2));
    private static float Dent(Vector2 p) => .012f * Maker.Wave(p.X * 5, p.Y * 5, 631) + .008f * Maker.Wave(p.X * 14, p.Y * 14, 632);
    private static Mesh Bare()
    {
        const int around = 72, rows = 20; var o = Land(Ring); var v = new List<Vertex>(); var f = new List<uint>(); Vector3 P(Vector2 q) => Land(Ring + q, .016f + Dent(Ring + q)) - o;
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= around; i++)
        {
            float a = i * Tau / around, r = Worn(a) * 1.2f * j / rows; var q = new Vector2(Cos(a), Sin(a)) * r; var at = P(q); float inside = (Worn(a) + .28f * Maker.Wave(q.X * 6 + 9, q.Y * 6, 638) - r) / .55f; inside = Math.Clamp(inside, 0, 1); inside *= inside * (3 - 2 * inside);
            const float e = .04f; var n = Vector3.Normalize(new(P(q - new Vector2(e, 0)).Y - P(q + new Vector2(e, 0)).Y, 2 * e, P(q - new Vector2(0, e)).Y - P(q + new Vector2(0, e)).Y)); float tone = .82f + .26f * Maker.Wave(q.X * 3, q.Y * 3, 633) + .16f * Maker.Wave(q.X * 17, q.Y * 17, 634);
            v.Add(new(at, n, new(new Vector3(.150f, .104f, .064f) * tone, j == rows ? 0 : .90f * inside), q));
        }
        for (uint j = 0; j < rows; j++) for (uint i = 0; i < around; i++) { uint a = j * (around + 1) + i, b = a + around + 1; f.AddRange([a, a + 1, b, a + 1, b + 1, b]); }
        return new([.. v], [.. f]) { Material = new PbrMaterial(Vector4.One, 0, .92f) };
    }
    /// <summary>What heels threw out and tore off, round the bare ground.</summary>
    private static readonly House Wrestled = new("kappa-ring", (m, fine, _) =>
    {
        var o = Land(Ring); Vector3 At(float a, float r, float up) => Land(Ring + new Vector2(Cos(a), Sin(a)) * r, up) - o;
        // Clods that heels threw out, and grass pulled up by the roots or pressed flat.
        for (int i = 0; i < 30; i++) { float a = Dice(i + 700) * Tau, r = 1.2f + 1.3f * Dice(i + 800), size = .025f + .070f * Dice(i + 900) * Dice(i + 910); m.Stone(Looks.Loam, At(a, r, .012f + size * .3f), new Vector3(size * 1.3f, size, size), Dice(i + 920) * 6, .7f, new Vector3(.72f, .62f, .50f), 8); }
        for (int i = 0; i < 46; i++) { float a = Dice(i + 1000) * Tau, r = 1.72f + .75f * Dice(i + 1010); bool torn = i % 3 == 0; var foot = At(a, r, .015f); var out_ = new Vector3(Cos(a), 0, Sin(a)); for (int k = 0; k < 11; k++) { int q = i * 13 + k + 1100; float turn = (Dice(q) - .5f) * (torn ? 5.5f : 1.5f), l = .10f + .16f * Dice(q + 700); var way = new Vector3(out_.X * Cos(turn) - out_.Z * Sin(turn), 0, out_.X * Sin(turn) + out_.Z * Cos(turn)); fine.Stalk(Looks.Straw, foot + way * .012f, foot + way * l + new Vector3(0, torn ? .03f : .025f + .05f * Dice(q + 1400), 0), .0065f, new Vector3(.55f, .80f, .28f) * (.6f + .7f * Dice(q + 2100)), new(0, torn ? .02f : .03f, 0)); } if (torn) fine.Stone(Looks.Loam, foot, new Vector3(.030f, .022f, .026f), a, .8f, new Vector3(.45f, .36f, .28f), 7); }
        // Where heels dug in, two by two, and the long drag out.
        for (int i = 0; i < 44; i++) { bool drag = i < 6; float a = drag ? 3.60f + .05f * (i % 2 * 2 - 1) : Dice(i + 400) * Tau, r = drag ? 1.0f + .28f * (i / 2) : 1.25f * Sqrt(Dice(i + 430)); float turn = drag ? a : Dice(i + 460) * Tau; var c = At(a, r, .030f); var ahead = new Vector3(Cos(turn), 0, Sin(turn)); var side = new Vector3(-ahead.Z, 0, ahead.X); bool small = i % 2 == 0; float l = drag ? .20f : small ? .075f : .125f, w = small ? .034f : .046f; m.Sheet(Looks.Dark, (u, v) => { float q = u * Tau; var p = c + ahead * (Sin(q) * l * v) + side * (Cos(q) * w * v); return new(p.X, c.Y - .006f * (1 - v), p.Z); }, 16, 2, Vector3.UnitY, (_, _) => default, (_, _) => new(5.2f, 4.3f, 3.4f, 1)); }
    }, 3);
    /// <summary>A post for a horse, and a halter that has been bitten through. Two steps on begins the water.</summary>
    private static readonly House Tether = new("kappa-halter", (m, fine, _) =>
    {
        m.Log(Looks.Grime, new(0, -.4f, 0), new(.05f, 1.02f, .02f), .058f, .052f, default, null, .05f, 12); m.Lash(Looks.Rope, new(.043f, .80f, .017f), Vector3.UnitY, .060f, .009f, 4, true);
        m.Cord(Looks.Rope, .014f, new Vector3(.08f, .80f, .03f), new Vector3(.15f, .60f, .09f), new Vector3(.17f, .34f, .15f), new Vector3(.23f, .08f, .21f), new Vector3(.36f, .022f, .30f), new Vector3(.52f, .022f, .30f), new Vector3(.64f, .022f, .20f), new Vector3(.78f, .03f, .30f)); for (int i = 0; i < 9; i++) fine.Tube(Looks.Rope, [new(.78f, .03f, .30f), new(.84f + .02f * Dice(i + 500), .03f + .02f * Dice(i + 510), .30f + .06f * (Dice(i + 520) - .5f)), new(.88f + .04f * Dice(i + 530), .012f, .30f + .13f * (Dice(i + 540) - .5f))], _ => .0028f, new(1.3f, 1.1f, .8f), 4);
        // The band that went round the nose lies beside it, with its iron ring.
        var loop = new List<Vector3>(); for (int i = 0; i <= 20; i++) { float a = i * Tau / 20; loop.Add(new(-.30f + .17f * Cos(a), .022f + .012f * Sin(a * 3), .28f + .11f * Sin(a))); } m.Tube(Looks.Indigo, loop.ToArray(), _ => .013f, new(2.2f, .5f, .3f), 7); var ring = new List<Vector3>(); for (int i = 0; i <= 14; i++) { float a = i * Tau / 14; ring.Add(new(-.12f + .030f * Cos(a), .020f, .30f + .030f * Sin(a))); } m.Tube(Looks.Iron, ring.ToArray(), _ => .0045f, null, 6);
    }, 2);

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
        var foot = Land(MillersDaughter.Mound + new Vector2(-.75f, .82f)) - o; var turn = Matrix4x4.CreateRotationY(Atan2(.75f, -.82f)); var was = m.At; m.At = Matrix4x4.CreateRotationX(.12f) * Matrix4x4.CreateRotationZ(-.17f) * turn * Matrix4x4.CreateTranslation(foot + new Vector3(0, -.10f, 0));
        const float high = 1.16f; float Wide(float y) => .290f * Pow(Math.Clamp(1 - Pow(Math.Clamp(y / high, 0, 1), 3.2f), 0, 1), .42f) * (1 + .10f * Sin(y * 7 + 1)); float Thick(float y) => .175f * Pow(Math.Clamp(1 - Pow(Math.Clamp(y / high, 0, 1), 4), 0, 1), .5f) * (1.10f - .25f * y);
        Vector3 Skin(float a, float y) { float c = Cos(a), s = Sin(a), x = Wide(y) * MathF.Sign(c) * Pow(Abs(c), .72f), z = Thick(y) * MathF.Sign(s) * Pow(Abs(s), .55f); float bump = 1 + .055f * Maker.Wave(x * 9 + 2, y * 7 + z * 5, 615) + .018f * Maker.Wave(x * 30, y * 26 + z * 20, 616); return new(x * bump, y, z * bump); }
        m.Sheet(new("fieldstone", new Wear(.55f, .35f, .62f) { Uneven = .9f }, 1, true), (u, v) => Skin(u * Tau, high * (1 - (1 - v) * (1 - v))), 44, 28, Vector3.UnitZ, (u, v) => new(u * 1.2f, v * high), (u, v) => { var p = Skin(u * Tau, high * (1 - (1 - v) * (1 - v))); float green = p.Y * .9f - p.X * 1.7f - p.Z * 1.2f + .22f * Maker.Wave(p.X * 8, p.Y * 6 + p.Z * 5, 619); return new(green > 1.02f ? new(.40f, .52f, .20f) : p.Y < .28f ? new(.56f, .54f, .62f) : new(1.02f, .96f, .88f), 1); }, (u, v, n) => { var p = Skin(u * Tau, high * (1 - (1 - v) * (1 - v))); return v > .97f ? Vector3.Normalize(n + new Vector3(0, 2, 0)) : Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 ? -n : n; });
        // A stroke lies on the face of the stone, wherever that is.
        Vector3 Face(float x, float y) { float lo = .02f, hi = PI - .02f; for (int i = 0; i < 24; i++) { float mid = (lo + hi) / 2; if (Skin(mid, y).X > x) lo = mid; else hi = mid; } return Skin(lo, y) + new Vector3(0, 0, .0015f); }
        void Cut(float y, float size, params Vector2[] line) { var path = new List<Vector3>(); for (int i = 0; i + 1 < line.Length; i++) for (int k = i == 0 ? 0 : 1; k <= 6; k++) { var p = Vector2.Lerp(line[i], line[i + 1], k / 6f) * size; path.Add(Face(p.X, y + p.Y)); } m.Tube(Looks.Dark, path.ToArray(), t => size * (.088f - .040f * t), new(2.4f, 1.9f, 2.3f), 6, null, 0, true); }
        Cut(0.84f, 0.203f, new(-.42f, .42f), new(-.40f, 0), new(-.52f, -.42f)); Cut(0.84f, 0.203f, new(0, .34f), new(0, -.32f)); Cut(0.84f, 0.203f, new(.42f, .44f), new(.42f, -.46f));
        Cut(0.59f, 0.196f, new(-.04f, .50f), new(.06f, .36f)); Cut(0.59f, 0.196f, new(-.36f, .20f), new(.34f, .22f), new(-.38f, -.32f)); Cut(0.59f, 0.196f, new(-.40f, -.30f), new(-.05f, -.40f), new(.50f, -.42f));
        Cut(0.35f, 0.203f, new(-.32f, .42f), new(.32f, .42f), new(.04f, .14f)); Cut(0.35f, 0.203f, new(.04f, .16f), new(.06f, -.34f), new(-.14f, -.44f)); Cut(0.35f, 0.203f, new(-.50f, .06f), new(.50f, .08f));
        m.At = was; m.Turned(Looks.Bowl, foot + new Vector3(.30f, .015f, -.30f), [new(.030f, 0), new(.034f, .008f), new(.060f, .030f), new(.072f, .052f), new(.068f, .052f), new(.052f, .026f), new(0, .014f)], new(.55f, .62f, .60f), 22); m.Turned(Looks.Water, foot + new Vector3(.30f, .052f, -.30f), [new(0, 0), new(.062f, 0), new(.062f, .003f), new(0, .003f)], null, 18);
        for (int i = 0; i < 9; i++) { float a = i * Tau / 9; var p = MillersDaughter.Mound + new Vector2(-1.15f, 1.28f) + new Vector2(Cos(a) * .42f, Sin(a) * .62f); m.Stone(Looks.Field, Land(p, .01f) - o, new Vector3(.17f, .12f, .15f) * (.7f + .6f * Dice(i + 200)), i, .5f, new(.66f, .64f, .58f), 12); }
    }, 2.5f) { Casts = 0b0011 };

    /// <summary>Somebody has put a paper wheel there, as one does for children. It turns when there is wind.</summary>
    private static readonly House Wheel = new("mill-wheel", (m, _, _) =>
    {
        for (int k = 0; k < 6; k++) { float at = k * Tau / 6; int c = k; m.Sheet(Looks.Paper, (u, v) => { float a = at + u * .92f, r = .135f * v; return new(Cos(a) * r, Sin(a) * r, .030f * v * (1 - u) * (.4f + v)); }, 4, 3, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f), (_, _) => new(c % 2 == 0 ? new Vector3(1.05f, .42f, .16f) : new Vector3(1.15f, 1.08f, .92f), 1)); }
        m.Stone(Looks.Bamboo, new(0, 0, .02f), new(.026f), 0, .1f, new(.5f, .35f, .2f), 7);
    }, .3f), Stick = new("mill-wheel-stick", (m, _, _) => m.Bamboo(Looks.Bamboo, new(0, -.15f, -.02f), new(.03f, .60f, -.015f), .009f, new(.9f, .75f, .45f), 6), .5f);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    public static void Draw(Canvas canvas, bool tracks)
    {
        void One(House what, Vector2 at) => what.Draw(canvas, Matrix4x4.CreateTranslation(Land(at))); One(Upper, Way[1]); One(Lower, Way[3]); One(Dug, Spring); One(Grave, MillersDaughter.Mound); var wheel = MillersDaughter.Mound + new Vector2(-.28f, .98f); if (canvas.Sees(Land(wheel), 1, 60)) { float t = canvas.Time, look = Atan2(.75f, -.82f); One(Stick, wheel); Wheel.Draw(canvas, Matrix4x4.CreateRotationZ(-1.6f * t - 1.1f * Sin(t * .7f) - .5f * Sin(t * 1.9f)) * Matrix4x4.CreateRotationY(look) * Matrix4x4.CreateTranslation(Land(wheel) + new Vector3(.03f, .60f, 0)), moves: true); } One(Wrestled, Ring); canvas.Scene.Batches.Add(new(Trodden, [new(Matrix4x4.CreateTranslation(Land(Ring)), Vector4.One)]) { Passes = RenderPass.Transparent, Layers = Shades.Fine, Id = "kappa-ring-bare" }); One(Tether, Halter); if (!tracks) return; One(Down, new(-18, -25)); One(Over, new(-24.5f, -8));
    }
}
