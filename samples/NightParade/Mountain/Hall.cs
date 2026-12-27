using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Mountain;

/// <summary>
/// The hall where the gods met. Nine pillars stand in a ring round a pool, and between them are the seats: seven that no human being could use, and one that is worn from somebody's sitting.
/// On the side of the crater the roof is gone. Before each seat stands a bowl, full to the brim. The one before the human seat is dry, and nothing was ever cut into the post beside it.
/// Angles run round the pool from the entrance, 0, to the right hand of whoever comes in. Y is 0 on the ground. The floor lies above it.
/// </summary>
internal static class Hall
{
    private const float F = .35f, Rim = 14.1f, Ring = 11.6f, Sits = 10.1f, Pool = 2.05f, Turn = -.605f, Deg = PI / 180, Brim = .115f; private static readonly Vector3 At = new(-774, 0, 150);
    private const int Human = 0, Fox = 1, Ape = 2, Crow = 3, Sea = 4, Silk = 5, Ice = 6, Root = 7;

    public static Vector3 On(float x, float y, float z) { var (s, c) = SinCos(Turn); return Ground.On(At) + new Vector3(x * c + z * s, y, -x * s + z * c); }
    private static Vector3 On(Vector3 p) => On(p.X, p.Y, p.Z);
    private static Matrix4x4 Place => Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(On(0, 0, 0));
    private static float Land(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - On(0, 0, 0).Y; }
    private static (float X, float Z) Local(float x, float z) { var (s, c) = SinCos(Turn); float a = x - At.X, b = z - At.Z; return (a * c - b * s, a * s + b * c); }
    private static float Dice(int k) => Maker.Dice(k, 3310);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static Vector3 P(float a, float r, float y) => new(Sin(a) * r, y, Cos(a) * r);
    /// <summary>The same on a ring with nine corners, where the pillars are. The radius counts at the corners.</summary>
    private static Vector3 N(float a, float r, float y) { float d = a / (40 * Deg); d = (d - Round(d)) * 40 * Deg; return P(a, r * Cos(20 * Deg) / Cos(d), y); }

    // ---------------------------------------------------------------- the seats

    /// <summary>The angle of a seat. It looks along its own Z to the pool, X runs to its left hand, and Y is 0 on the floor.</summary>
    private static float Round_(int i) => (40 + 40 * i) * Deg;
    private static float Faces(int i) => Round_(i) + PI;
    private static Vector3 Of(int i, float x, float y, float z) { var (s, c) = SinCos(Faces(i)); var o = P(Round_(i), Sits, F); return new(o.X + x * c + z * s, F + y, o.Z - x * s + z * c); }
    /// <summary>How wide the water in each bowl is, how high it stands, and how far before the seat.</summary>
    private static readonly (float Wide, float High, float Off)[] Bowls = [(.118f, .125f, 1.05f), (.150f, .135f, 1.15f), (.330f, .300f, 1.75f), (.115f, .150f, 1.10f), (.300f, .190f, 1.75f), (.105f, .115f, 1.20f), (.160f, .165f, 1.30f), (.170f, .150f, 1.65f)];
    private static Vector3 Bowl_(int i) => Of(i, 0, Bowls[i].High, Bowls[i].Off);
    private static readonly Vector3 Lies = new(1.35f, 0, 2.05f);

    /// <summary>Behind the hall the ground breaks off, straight down into the crater.</summary>
    public static float Dig(float x, float z, float h)
    {
        float dx = x - Below.X, dz = z - Below.Z, d = Exact.Length(new Vector3(dx, 0, dz)); if (d > 50) return h; float k = MathF.Min(1, (d + 2.6f * (Mantis.Core.SeededNoise.Value(new Vector2(x / 7, z / 7), 3324) - .5f)) / 44.5f); k *= k; return MathF.Min(h, 186 + 44 * k * k * k);
    }
    /// <summary>On the other sides the edge of the crater is torn. The road and the hall stay as they are.</summary>
    public static float Crest(float x, float z, float h)
    {
        float d = Exact.Length(new Vector3(x - Below.X, 0, z - Below.Z)); if (d is < 45 or > 125) return h; float calm = Smooth(24, 46, Far(new(x, z))) * Smooth(45, 54, d) * Smooth(125, 78, d); if (calm <= 0) return h; calm *= Smooth(9, 24, Isle.RoadOff(x, z)); if (calm <= 0) return h;
        float Edge(float wave, uint seed) => 1 - MathF.Abs(Mantis.Core.SeededNoise.Value(new Vector2(x / wave, z / wave), seed) * 2 - 1); float a = Edge(23, 3332), b = Edge(9, 3333); // Large planes: the rock lies in thick beds that tilt to one side. Each ends in a wall with a ledge on top.
        float rise = h + calm * (24 * a * a * a + 5 * b * b - 4), tilt = .22f * (x - Below.X) - .10f * (z - Below.Z), bed = (rise + tilt) / Bed, whole = MathF.Floor(bed), wall = Smooth(.52f, .90f, bed - whole); return rise + (whole + wall - bed) * Bed * .9f * calm;
    }
    private const float Bed = 7.5f;

    public static bool Tended(Vector3 p) { var (x, z) = Local(p.X, p.Z); return Sqrt(x * x + z * z) < Rim + .3f || Abs(x) < 1.6f && z is > 0 and < 20 || Far(new(p.X, p.Z)) < 20 && x < 0 && z < 0; }
    private static float Far(Vector2 p) => Vector2.Distance(p, new(At.X, At.Z));
    public static float Moss(float x, float z) { float far = Far(new(x, z)); return far > 26 ? 0 : 1.0f * Smooth(25, 15, far); }

    // ---------------------------------------------------------------- what they are made of

    private static Vector3 Hue(int c) => Maker.Hex(c);
    private static readonly Look Basalt = new("granite", new Wear(.22f, .40f, .10f, .42f) { Uneven = .9f, Tint = new(.370f, .352f, .335f, .85f) }, 1.3f, true), Rough = new("fieldstone", new Wear(.4f, .4f, .45f) { Uneven = 1, Tint = new(.42f, .43f, .45f, .8f) }, 1.2f, true), Pale = new("granite", new Wear(.25f, .5f, .06f, .2f) { Uneven = .8f, Tint = new(.62f, .58f, .52f, .8f) }, 1, true),
        Shaft = new("cedar", new Wear(.55f, .55f, .10f) { Uneven = 1, Relief = 1.7f, Tint = new(.345f, .335f, .325f, .85f) }), Old = new("cedar", new Wear(.6f, .5f, .16f) { Uneven = 1, Relief = 1.3f, Tint = new(.50f, .46f, .42f, 1) }), Bright = new("hinoki", new Wear(.1f, .2f) { Uneven = .5f, Tint = new(1.05f, .86f, .64f, .9f) }), Lacquer = new("lacquer", new Wear(.5f, .6f, .04f) { Uneven = .9f, Relief = 1.2f, Tint = new(Hue(0x4e120b), 1) }),
        Under = new("smoked", new Wear(.4f, .3f, .05f) { Uneven = 1, Tint = new(1.25f, 1.12f, 1.0f, 1) }), Shingle = new("cedar", new Wear(.6f, .1f, .55f) { Uneven = 1, Relief = 1.4f, Tint = new(.40f, .40f, .35f, .8f) }), Green = new("fieldstone", new Wear(.3f, 0, 1) { Tint = new(.36f, .48f, .20f, .5f) }, .4f, true), Salt = new("ash", new Wear(0, 0) { Uneven = .2f, Relief = .4f, Tint = new(2.2f, 2.15f, 2.05f, .15f) }),
        Pearl = new("glaze", new Wear(.05f, .1f) { Uneven = .5f, Tint = new(.95f, .84f, .78f, .4f) }), Web = new("canvas", new Wear(0, 0) { Tint = new(1.25f, 1.22f, 1.15f, .1f), Thin = new(.5f, .5f, .46f) }), Horn = new("lacquer", new Wear(.15f, .5f) { Tint = new(.020f, .021f, .026f, 1) }), Quill = new("ash", default) { Plain = new(new(.012f, .013f, .019f, 1), 0, .30f) }, Seed = new("lacquer", new Wear(.2f, .2f) { Tint = new(.075f, .035f, .018f, 1) }), Leaf = new("washi", new Wear(.05f, 0) { Uneven = .3f, Both = true, Tint = new(.20f, .34f, .06f, .2f), Thin = new(.30f, .46f, .06f) }), Red = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.42f, .07f, .022f, .3f) });

    // ---------------------------------------------------------------- the floor

    /// <summary>One slab of the floor, between two radii and two angles. Its edges are round from feet and frost.</summary>
    private static void Flag(Maker m, float r0, float r1, float a0, float a1, float y, int seed, float thick = .40f)
    {
        float gap = .010f + .012f * Dice(seed), tone = .72f + .50f * Dice(seed + 1), tilt = .013f * (Dice(seed + 2) - .5f), lean = .013f * (Dice(seed + 3) - .5f), sunk = .012f * Dice(seed + 4); r0 += gap; r1 -= gap; float mid = (r0 + r1) / 2; a0 += gap / mid; a1 -= gap / mid; float wide = (a1 - a0) * mid, deep = r1 - r0; int nu = Math.Clamp((int)(wide / .55f) + 4, 6, 9), nv = Math.Clamp((int)(deep / .55f) + 4, 6, 9);
        // The outermost row on each side goes down as the side of the stone, the second one is its round edge.
        static (float At, float Down) Side(float t, int n, float size) { float k = t * n, e = Min(.055f / size, .2f); if (k <= 1) return (0, 1 - k); if (k >= n - 1) return (1, k - n + 1); if (k <= 2) return (e * (k - 1), 0); if (k >= n - 2) return (1 - e * (n - 1 - k), 0); return (float.Lerp(e, 1 - e, (k - 2) / (n - 4)), 0); }
        Vector3 At_(float u, float v)
        {
            var (s, du) = Side(u, nu, wide); var (t, dv) = Side(v, nv, deep); float a = float.Lerp(a0, a1, s), r = float.Lerp(r0, r1, t), down = Max(du, dv), edge = Min(Min(s, 1 - s) * wide, Min(t, 1 - t) * deep); var p = P(a, r, 0);
            float h = y - sunk + tilt * (s - .5f) * 2 + lean * (t - .5f) * 2 - .016f * Exp(-edge / .018f) - Worn(p.X, p.Z) + .0035f * Maker.Wave(p.X * 2.3f, p.Z * 2.3f, 3311); return p with { Y = h - thick * down };
        }
        var up = P((a0 + a1) / 2, mid, 0); m.Sheet(Basalt, At_, nu, nv, Vector3.UnitY, (u, v) => new(u, v), (u, v) => { var p = At_(u, v); return new(Vector3.One * (tone * (1 + .55f * Smooth(0, .02f, Worn(p.X, p.Z)))), 1); }, (u, v, n) => { var (s, du) = Side(u, nu, wide); var (t, dv) = Side(v, nv, deep); if (Max(du, dv) < .5f) return n; var o = At_(u, v) - up; o.Y = 0; return Vector3.Normalize(o); });
    }
    /// <summary>Feet have come in, gone round the pool, and gone to every seat.</summary>
    private static float Worn(float x, float z)
    {
        float r = Sqrt(x * x + z * z), a = Atan2(x, z), d = .030f * Exp(-Pow(x / .55f, 2)) * Smooth(2.4f, 4, z) + .020f * Exp(-Pow((r - 3.7f) / .5f, 2)); for (int i = 0; i < 8; i++) { float w = a - Round_(i); w -= Round(w / Tau) * Tau; d = Max(d, .020f * Exp(-Pow(w * r / .42f, 2)) * Smooth(3.4f, 4.4f, r) * Smooth(9.4f, 8.4f, r)); } return d;
    }
    private static readonly (float R0, float R1, int Many)[] Rows = [(2.62f, 4.55f, 13), (4.55f, 6.75f, 18), (6.75f, 9.1f, 23), (9.1f, 11.45f, 28), (11.45f, Rim, 33)];
    private static void Floor(Maker m, Maker fine)
    {
        for (int k = 0; k < Rows.Length; k++) { var (r0, r1, many) = Rows[k]; float a = Dice(k) * .3f; for (int i = 0; i < many; i++) { float from = a + (i + .20f * (Dice(k * 60 + i + 20) - .5f)) * Tau / many, to = a + (i + 1 + .20f * (Dice(k * 60 + (i + 1) % many + 20) - .5f)) * Tau / many; Flag(m, r0, r1, from, to, F, 3400 + k * 60 + i, k == 4 ? .62f : .30f); } }
        // The rim of the pool is one ring of eleven stones, polished by the sleeves of those who drank.
        for (int i = 0; i < 11; i++) Flag(m, Pool - .02f, 2.60f, i * Tau / 11, (i + 1) * Tau / 11, F + .125f, 3800 + i, .55f); m.Sheet(Looks.Dark, (u, v) => P(u * Tau, .02f + v * 2.3f, -.05f), 24, 2, Vector3.UnitY, (u, v) => new(u, v)); m.Sheet(Looks.Water, (u, v) => P(u * Tau, .01f + v * (Pool + .10f), F + .098f), 64, 6, Vector3.UnitY, (u, v) => new(u, v));
        // Two steps before the entrance, and the second is much too high for one of us.
        m.Slab(Rough, new(0, .06f, Rim + .42f), new(3.4f, .28f, .95f), 0, new(.9f), 7, p => .16f * Exp(-Pow(p.X * 2.6f, 2)), 48);
        // Moss in the joints, more of it where the rain comes in.
        for (int k = 0; k < 150; k++) { var (r0, r1, many) = Rows[(int)(Dice(k + 40) * 4.99f)]; float a = Dice(k + 300) * Tau, r = Dice(k + 600) < .6f ? r0 : float.Lerp(r0, r1, Dice(k + 900)); bool open = a > 150 * Deg && a < 292 * Deg || r < 8; if (!open && Dice(k + 1200) < .75f || Worn(Sin(a) * r, Cos(a) * r) > .012f) continue; float l = .18f + .34f * Dice(k + 1500); fine.Stone(Green, P(a, r, F - .006f), new(l, .034f + .02f * Dice(k), .07f + .07f * Dice(k + 1800)), a, .2f, new(.45f + .5f * Dice(k + 2100)), 8); }
        // Leaves that the wind has carried up here and left behind the pillars.
        for (int k = 0; k < 150; k++) { int by = (int)(Dice(k + 2400) * 8.99f); float a = (20 + 40 * by) * Deg + (Dice(k + 2700) - .5f) * .16f, r = Ring - .75f - .9f * Dice(k + 3000) * Dice(k + 3300); if (Dice(k + 3600) < .25f) { a = Dice(k + 3900) * Tau; r = 3 + 10 * Dice(k + 4200); } Fallen(fine, P(a, r, F + .008f + .012f * Dice(k + 4500)), k); }
    }
    private static void Fallen(Maker m, Vector3 at, int k) { float size = .030f + .022f * Dice(k + 4800), turn = k * 2.4f, curl = .006f + .012f * Dice(k + 5100); m.Sheet(k % 7 == 0 ? Looks.Straw : Red, (u, v) => { float a = u * Tau, r = v * size * (.42f + .58f * Pow(Abs(Cos(a * 2.5f)), .7f)); return at + new Vector3(Cos(a + turn) * r, curl * v * v * (1 + Sin(a * 2 + k)), Sin(a + turn) * r); }, 10, 1, Vector3.UnitY, (u, v) => new(u * .1f, v * .05f), (_, v) => new(new Vector3(.55f + .5f * Dice(k + 5400), .7f + .8f * Dice(k + 5700), .8f) * (1.15f - .3f * v), 1)); }

    // ---------------------------------------------------------------- pillars and roof

    private const float Top = 6.6f, Inner = 8.7f, Outer = 15.3f; private const float Begins = -70 * Deg, Ends = 150 * Deg;
    private static float Pillar(int k) => (20 + 40 * k) * Deg;
    /// <summary>The land where a pillar has fallen, and which ones still stand: 0 to 3 and the last two.</summary>
    private static bool Stands_(int k) => k is < 4 or > 6;
    private static float Slope(float r) => r < Ring ? 8.75f - (Ring - r) * .72f - .16f * Sin((r - Inner) / (Ring - Inner) * PI) : 8.75f - (r - Ring) * .66f - .22f * Sin((r - Ring) / (Outer - Ring) * PI);

    private static void Standing(Maker m, Maker fine, Vector3 foot, Vector3 top, int seed, bool red = true)
    {
        float l = Vector3.Distance(foot, top); var way = (top - foot) / l; var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var y = Vector3.Cross(x, way);
        // It has dried for a very long time, and three deep checks run up its side.
        float Fat(float t, float a) { float w = 0; for (int k = 0; k < 4; k++) { float at = Dice(seed + k) * Tau + .22f * Sin(t * 5 + k), d = a - at; d -= Round(d / Tau) * Tau; w += (.055f + .05f * Dice(seed + k + 9)) * Exp(-Pow(d / .075f, 2)) * Smooth(.02f, .2f, t + .15f * Dice(seed + k + 5)) * Smooth(1, .75f, t - .2f * Dice(seed + k + 7)); } return (.575f - .075f * t + .035f * Exp(-t * 14)) * (1 - w + .018f * Maker.Wave(Cos(a) * 1.4f + seed, Sin(a) * 1.4f + t * 5, 3312)); }
        Vector3 Skin(float u, float t, float more) { float a = u * Tau, r = Fat(t, a) + more; return foot + way * (t * l) + x * (Cos(a) * r) + y * (Sin(a) * r); }
        m.Sheet(Shaft, (u, v) => Skin(u, v, 0), 48, 9, Vector3.UnitX, (u, v) => new(v * l + Dice(seed) * 7, u * 3.4f), (u, v) => { float cut = Smooth(.99f, .91f, Fat(v, u * Tau) / (.575f - .075f * v + .035f * Exp(-v * 14))); return new(Vector3.One * (.72f + .42f * Smooth(.5f, .1f, v)) * (1 - .55f * Smooth(.9f, 1, v)) * (1 - .72f * cut), 1); }, (u, v, n) => Vector3.Dot(n, Skin(u, v, 0) - foot - way * (v * l)) < 0 ? -n : n);
        // Once all of them were red. The colour is left where no rain comes, and it ends in flakes.
        if (!red) return; float Hem(float a) => .60f + .10f * Maker.Wave(Cos(a) * 1.6f + seed, Sin(a) * 1.6f, 3313) + .055f * Maker.Wave(Cos(a) * 7, Sin(a) * 7 + seed, 3314) + .035f * Maker.Wave(Cos(a) * 21 + seed, Sin(a) * 21, 3325);
        void Paint(Func<float, float, (float A, float T)> at, int across, int up, float lift) => fine.Sheet(Lacquer, (u, v) => { var (a, t) = at(u, v); return Skin(a / Tau, t, lift); }, across, up, Vector3.UnitX, (u, v) => { var (a, t) = at(u, v); return new(t * l * .5f, a * .54f); }, (_, v) => new(Vector3.One * (.62f + .50f * v), 1), (u, v, n) => { var (a, t) = at(u, v); return Vector3.Dot(n, Skin(a / Tau, t, 0) - foot - way * (t * l)) < 0 ? -n : n; });
        Paint((u, v) => (u * Tau, float.Lerp(Hem(u * Tau), .99f, v)), 72, 3, .008f); for (int k = 0; k < 16; k++) { float a = Dice(seed + k + 13900) * Tau, t = Hem(a) - .015f - .16f * Dice(seed + k + 14000) * Dice(seed + k + 14100), h = .004f + .016f * Dice(seed + k + 14200), w = .02f + .06f * Dice(seed + k + 14300); int own = seed + k; Paint((u, v) => (a + (u - .5f) * w * 2 * Sqrt(Max(0, 1 - Pow(v * 2 - 1, 2))) * (.8f + .4f * Maker.Wave(v * 5, own, 3326)), t + (v - .5f) * h * 2), 3, 7, .006f); }
    }
    private static void Socle(Maker m, float a) { m.Turned(Basalt, P(a, Ring, F - .06f), [new(0, 0), new(.96f, 0), new(1.0f, .05f), new(.99f, .16f), new(.93f, .21f), new(.80f, .235f), new(.76f, .29f), new(.70f, .335f), new(0, .34f)], new(1.25f), 30, null, .008f); for (int k = 0; k < 14; k++) m.Stone(Basalt, P(a, Ring, F + .165f) + P(k * Tau / 14, .905f, 0), new(.27f, .075f, .15f), k * Tau / 14, .1f, new(1.3f), 8); }

    /// <summary>A splinter of an old break: broad where it still holds, and grey like everything that stands in the rain.</summary>
    private static void Shard(Maker m, Vector3 from, Vector3 to, float wide, int k) { var mid = Vector3.Lerp(from, to, .55f) + new Vector3(Dice(k + 13500) - .5f, 0, Dice(k + 13600) - .5f) * .05f; float turn = Dice(k + 13700) * PI; m.Tube(Old, [from, mid, to], t => wide * Pow(1 - t, .7f) + .003f, new Vector3(.95f, .86f, .74f) * (.50f + .55f * Dice(k + 13800)), 7, (t, a) => .34f + .66f * Abs(Cos(a + turn)) + .10f * Sin(a * 3 + k)); }

    private static void Pillars_(Maker m, Maker fine)
    {
        for (int k = 0; k < 9; k++) { float a = Pillar(k); Socle(m, a); var foot = P(a, Ring, F + .26f); if (Stands_(k)) Standing(m, fine, foot, P(a, Ring, Top), 6000 + k * 20); else if (k == 6) Standing(m, fine, foot, P(a - .035f, Ring + 1.05f, Top - .25f), 6000 + k * 20); }
        // Two are broken. One went down into the crater side, and its foot still stands. The other left a stump, and lies where people go round it.
        foreach (var (k, high) in ((int, float)[])[(4, 1.55f), (5, .75f)]) { float a = Pillar(k); var foot = P(a, Ring, F + .26f); Standing(m, fine, foot, foot + new Vector3(0, high, 0), 6000 + k * 20, false); for (int i = 0; i < 56; i++) { float b = Dice(i + 6300) * Tau, r = .50f * Sqrt(Dice(i + 6350)); var p = foot + new Vector3(0, high - .10f, 0) + P(b, r, 0); Shard(m, p, p + new Vector3(.12f * (Dice(i + 6400) - .5f), .16f + .55f * Dice(i + 6450) * (1 + Sin(b + k)), .12f * (Dice(i + 6500) - .5f)), .055f + .055f * Dice(i + 6550), i + k * 50); } }
        Vector3 Down(float a, float r) { var p = P(a, r, 0); return p with { Y = r > 17 ? -1.25f : Land(p.X, p.Z) + .42f }; } void Torn(Vector3 at, Vector3 way) { m.Stone(Old, at, new(.98f, .98f, .98f), 1, .3f, new(.5f), 16); for (int i = 0; i < 26; i++) { float b = i * 2.4f, r = .46f * Sqrt(Dice(i + 6900)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var o = x * (Cos(b) * r) + Vector3.Cross(x, way) * (Sin(b) * r); Shard(m, at + o, at + o * 1.05f + way * (.45f + .55f * Dice(i + 6930)), .10f, i + 400); } } Standing(m, fine, Down(219 * Deg, 14.9f), Down(224 * Deg, 21.0f), 6200, false); Torn(Down(219 * Deg, 15.1f), Vector3.Normalize(Down(219 * Deg, 14.9f) - Down(224 * Deg, 21))); Torn(Down(172 * Deg, 15.6f), Vector3.Normalize(Down(172 * Deg, 15.4f) - Down(196 * Deg, 16.4f))); m.Sheet(Old, (u, v) => { var q = Down(196 * Deg, 16.4f); var way = Vector3.Normalize(q - Down(172 * Deg, 15.4f)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); return q + x * (Cos(u * Tau) * v * .51f) + Vector3.Cross(x, way) * (Sin(u * Tau) * v * .51f); }, 24, 3, P(196 * Deg + PI / 2, 1, 0), (u, v) => new(Cos(u * Tau) * v * .5f, Sin(u * Tau) * v * .5f), (_, v) => new(Vector3.One * (.45f + .2f * v), 1)); Standing(m, fine, Down(172 * Deg, 15.4f), Down(196 * Deg, 16.4f), 6240, false);
        for (int k = 0; k < 34; k++) { bool a = k % 2 == 0; float t = Dice(k + 6600); var p = Vector3.Lerp(a ? Down(219 * Deg, 14.9f) : Down(172 * Deg, 15.4f), a ? Down(224 * Deg, 21) : Down(196 * Deg, 16.4f), t); fine.Stone(Green, p + new Vector3(.5f * (Dice(k + 6650) - .5f), .475f - .02f * Dice(k), .5f * (Dice(k + 6700) - .5f)), new(.35f + .5f * Dice(k + 6750), .10f, .30f), k, .2f, new(.5f + .4f * Dice(k + 6800)), 12); }
    }

    private static void Roof(Maker m, Maker fine)
    {
        // Rings of beams from pillar to pillar. Where the roof is gone some of them hang out into the air.
        for (int k = -1; k < 4; k++)
        {
            float a = Pillar(k), b = Pillar(k + 1); var way = Vector3.Normalize(P(b, 1, 0) - P(a, 1, 0)); void Beam(float r, float y, float wide, float thick, float over, Look look, float bow = 0) => m.Timber(look, P(a, r, y) - way * over, P(b, r, y) + way * over, wide, thick, Vector3.UnitY, null, .010f, new(0, bow, 0), .025f);
            Beam(Ring, 5.55f, .40f, .24f, .85f, Lacquer, -.03f); Beam(Ring, Top + .20f, .44f, .36f, .70f, Under); Beam(Inner + .55f, Slope(Inner + .55f) - .36f, .26f, .24f, .5f, Under); Beam(Outer - .95f, Slope(Outer - .95f) - .36f, .26f, .24f, .5f, Under); Beam(Ring, 8.30f, .30f, .28f, .4f, Under);
        }
        // Over each pillar a tie that carries the roof on both sides, on a block with four arms.
        foreach (int k in (int[])[-2, -1, 0, 1, 2, 3])
        {
            float a = Pillar(k); if (k == -2) { m.Timber(Under, P(a, Ring - 1.9f, Top + .05f), P(a, Ring + 4.1f, Top + .02f), .32f, .28f, Vector3.UnitY, null, .010f, new(0, -.05f, 0), .025f); continue; }
            m.Timber(Under, P(a, Inner + .1f, Top + .60f), P(a, Outer - .55f, Top + .52f), .36f, .30f, Vector3.UnitY, null, .010f, new(0, .06f, 0), .025f); m.Timber(Under, P(a, Ring, Top + .7f), P(a, Ring, 8.35f), .30f, .30f, null, null, .008f, default, .02f); m.Slab(Lacquer, P(a, Ring, Top - .02f), new(1.18f, .30f, 1.18f), a, new(.8f), 6, null, 24);
            var across = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, P(a, 1, 0))); foreach (int s in (int[])[-1, 1]) { m.Timber(Lacquer, P(a, Ring, Top + .12f), P(a, Ring, Top + .34f) + across * (s * 1.15f), .26f, .20f, Vector3.UnitY, new(.85f), .006f, new(0, -.07f, 0), .02f); m.Timber(Lacquer, P(a, Ring, Top + .16f), P(a, Ring + s * 1.35f, Top + .40f), .26f, .20f, Vector3.UnitY, new(.85f), .006f, new(0, -.07f, 0), .02f); }
        }
        // The rafters go on where the bark on them is gone.
        foreach (var (from, to) in ((float, float)[])[(-60, -80), (140, 159)]) foreach (var (r0, y, wide) in ((float, float, float)[])[(Ring, Top + .20f, .40f), (Ring, 8.30f, .30f), (Inner + .55f, Slope(Inner + .55f) - .36f, .26f), (Outer - .95f, Slope(Outer - .95f) - .36f, .26f)]) m.Timber(Under, N(from * Deg, r0, y), N((to + (r0 - Ring) * (from < 0 ? -1.6f : 1.1f)) * Deg, r0, y - .10f), wide, .25f, Vector3.UnitY, null, .010f, default, .025f);
        for (float d = -78; d < 157; d += 6.7f) { int i = (int)(d * 3) + 400; float a = d * Deg; bool bare = a < Begins || a > Ends; foreach (bool inside in (bool[])[true, false]) { if (bare && Dice(i + (inside ? 0 : 500)) < .34f) continue; float r0 = Ring - .02f, r1 = inside ? Inner - .12f : Outer - .16f; if (bare) r1 = float.Lerp(r1, r0, .75f * Dice(i + 900)); m.Timber(Under, N(a, r0, Slope(r0) - .17f), N(a, r1, Slope(r1) - .17f), .22f, .20f, P(a + PI / 2, 1, 0), new(.72f + .4f * Dice(i + 950)), .006f, new(0, -.05f, 0), .02f); } }
        // The bark lies in many thin layers. Above it has turned into a garden, and below one sees the boards.
        bool Gone(float u, float v) { float a = float.Lerp(Begins, Ends, u), edge = Min(u, 1 - u) * (Ends - Begins) * Ring, w = .9f * Maker.Wave(v * 7, a * 2, 3315) + .5f * Maker.Wave(v * 23, a * 9, 3316); return edge < .75f + w; }
        float R(float v) => float.Lerp(Inner - .35f, Outer + .35f, v); Vector2 Uv(float u, float v) => new(v * 7.2f, u * (Ends - Begins) * Ring); m.Sheet(Shingle, (u, v) => { float a = float.Lerp(Begins, Ends, u), r = R(v), l = r < Ring ? Ring - r : r - Ring; return N(a, r, Slope(r) + .26f + .12f * Maker.Wave(a * 3, r * .5f, 3317) + .22f * (l * 1.05f % 1)); }, 110, 40, Vector3.UnitY, Uv, (u, v) => { float r = R(v), l = (r < Ring ? Ring - r : r - Ring) * 1.05f; return new(Vector3.Lerp(new(.62f, .66f, .86f), new(1.12f, 1.05f, .92f), Smooth(0, 1, l % 1)) * (.78f + .40f * Dice((int)l * 31 + (int)(u * 26 + .5f * ((int)l % 2)) + 3318)), 1); }, null, Gone);
        m.Sheet(Under, (u, v) => N(float.Lerp(Begins, Ends, u), R(v), Slope(R(v)) - .085f), 90, 14, -Vector3.UnitY, (u, v) => new(u * (Ends - Begins) * Ring, v * 7.2f), (u, v) => new(new Vector3(.85f, .80f, .75f) * (.8f + .35f * Dice((int)(v * 40) + 7000)), 1), null, Gone);
        foreach (bool inside in (bool[])[true, false]) m.Sheet(Shingle, (u, v) => { float a = float.Lerp(Begins + .05f, Ends - .05f, u), r = inside ? Inner - .35f : Outer + .35f, s = inside ? 1 : -1; return N(a, r + s * (.24f * v * v + .05f * (v * 3 % 1)), Slope(r) + .42f - .62f * v + .09f * Maker.Wave(a * 4, v * 2, 3319)); }, 110, 12, new(0, -.2f, 1), (u, v) => new(u * (Ends - Begins) * Ring, v * .4f), (u, v) => new(new Vector3(1.05f, 1.0f, .95f) * (.50f + .65f * (v * 3 % 1)), 1), (u, v, n) => { var o = P(float.Lerp(Begins, Ends, u), inside ? -1 : 1, 0); return Vector3.Dot(n, o) < 0 ? -n : n; }, (u, v) => Gone(u, inside ? 0 : 1));
        for (int k = 0; k < 54; k++) { float a = float.Lerp(Begins + .09f, Ends - .09f, Dice(k + 7100)), v = Dice(k + 7300); bool hem = k % 3 == 0; float r = hem ? (k % 2 == 0 ? Inner - .32f : Outer + .30f) : R(v); (hem ? m : fine).Stone(Green, N(a, r, Slope(r) + .30f - (hem ? .10f : 0)), new(.8f + 1.7f * Pow(Dice(k + 7500), 2), hem ? .34f : .24f, .55f + .7f * Dice(k + 7700)), a, .35f, new Vector3(1, 1, .92f) * (.55f + .55f * Dice(k + 7900)), 13); }
        // Beards of moss under the inner eave. They drip long after every rain.
        for (int k = 0; k < 60; k++) { float a = float.Lerp(Begins + .1f, Ends - .1f, Dice(k + 8100)); var p = N(a, Inner - .30f + .1f * Dice(k + 8300), Slope(Inner - .3f) + .0f); fine.Stalk(Leaf, p, p - new Vector3(.05f * Sin(k), .22f + .60f * Dice(k + 8500) * Dice(k + 8700), .02f), .040f + .05f * Dice(k), new(.22f, .25f, .11f)); }
        // What came down: beams, and pieces of the bark that nobody has carried away.
        foreach (var (a, r, turn, l) in ((float, float, float, float)[])[(176, 12.9f, 1.9f, 3.4f), (207, 12.6f, .4f, 2.3f), (247, 12.9f, 2.6f, 3.0f), (272, 13.0f, 1.1f, 1.7f)]) { var p = P(a * Deg, r, F + .11f); var d = P(turn, l / 2, 0); m.Timber(Old, p - d, p + d + new Vector3(0, .10f, 0), .24f, .20f, Vector3.UnitY, new(.85f), .012f, default, .03f); fine.Stone(Green, p + d * .3f + new Vector3(0, .13f, 0), new(.6f, .07f, .22f), turn + PI / 2, .2f, new(.7f), 11); }
        for (int k = 0; k < 34; k++) { float a = (165 + 115 * Dice(k + 8900)) * Deg, r = 11.9f + 2.0f * Dice(k + 9000); fine.Timber(Shingle, P(a, r, F + .02f + .05f * Dice(k + 9100)), P(a, r, F + .02f + .05f * Dice(k + 9200)) + P(k * 2.4f, .40f + .4f * Dice(k + 9300), 0), .24f, .030f, Vector3.UnitX, new(.9f + .5f * Dice(k)), .004f); }
    }

    // ---------------------------------------------------------------- who sat here

    private static void Seats(Maker m, Maker fine)
    {
        for (int k = 0; k < 8; k++)
        {
            int i = k; var at = P(Round_(i), Sits, F); Put(m, at, Faces(i), q => { switch (i) { case Human: Mine(q); break; case Fox: Foxes(q); break; case Ape: Apes(q); break; case Crow: Crows(q); break; case Sea: Seas(q); break; case Silk: Silks(q); break; case Root: Roots(q); break; } Tally(q, i); });
            if (fine.Coarse) { if (i != Ape) Put(fine, at, Faces(i), q => Dish(q, i)); continue; } // The small things are not missed from afar.
            Put(fine, at, Faces(i), q => { switch (i) { case Ape: Eaten(q); break; case Crow: Feathers(q); break; case Sea: Crust(q); break; case Silk: Threads(q); break; case Ice: Frost(q); break; case Root: Leaves(q); break; } if (i != Ape) Dish(q, i); });
        }
    }

    /// <summary>One notch every sixty years, from the top down. Under the last one the next is already marked. The post of the human seat has none, and it is the only one that is still smooth.</summary>
    private static void Tally(Maker m, int i)
    {
        float side = i is Ape or Sea or Root ? 1.95f : i == Silk ? 1.62f : 1.28f, z = -.15f, high = 1.62f, w = .20f, t = .13f; const float step = .046f; int many = i == Human ? 0 : 25; m.Stone(Rough, new(side, .02f, z), new(.46f, .22f, .42f), i, .5f, new(.9f), 14); m.Timber(Old, new(side, 0, z - .004f), new(side, high, z - .004f), w - .006f, t - .02f, Vector3.UnitX, new(.8f), .003f, default, .010f); m.Timber(Under, new(side, high - .01f, z), new(side, high + .05f, z), w + .06f, t + .06f, Vector3.UnitX, null, .003f, default, .012f);
        (float Deep, float New) Cut(float x, float y) { float n = (high - .16f - y) / step; int k = (int)Round(n); if (k < 0 || k > many || many == 0) return (0, 0); float d = Abs(n - k) * step / .013f; bool last = k == many; float across = last ? Smooth(.36f, .30f, Abs(x + .06f)) * .16f : Smooth(.47f, .42f, Abs(x + .03f * (Dice(k + i * 40 + 9400) - .5f))); return (Max(0, 1 - d) * across * (last ? 1 : .85f + .3f * Dice(k + i * 40 + 9500)), k >= many - 1 ? 1 : .10f); }
        m.Sheet(Old, (u, v) => new(side + (u - .5f) * w, v * high, z + t / 2 - .018f * Cut(u - .5f, v * high).Deep), 8, many == 0 ? 8 : 176, Vector3.UnitZ, (u, v) => new(v * high + i, u * w), (u, v) => { var (d, young) = Cut(u - .5f, v * high); return new(Vector3.Lerp(Vector3.One, young > .5f ? new Vector3(2.3f, 1.9f, 1.4f) : new Vector3(.34f, .32f, .30f), Min(1, d * (young > .5f ? 3 : 1.2f))) * (many == 0 ? 1.12f : .95f), 1); });
    }

    /// <summary>A plain stone, as high as a knee. The hollow in it fits one of us.</summary>
    private static void Mine(Maker m) => m.Slab(Pale, new(0, .105f, 0), new(.76f, .37f, .52f), .02f, new(1.45f, 1.36f, 1.22f), 5.5f, p => .34f * Exp(-p.X * p.X * 3.4f - Pow(p.Z - .10f, 2) * 3.0f), 54);
    private static void Foxes(Maker m) => m.Slab(Basalt, new(0, .13f, 0), new(1.45f, .44f, 1.15f), -.03f, new(1.7f, 1.6f, 1.5f), 4.5f, p => { float r = Sqrt(p.X * p.X * 1.25f + Pow(p.Z + .16f, 2) * 1.5f); return .42f * Smooth(.66f, .15f, r) - .07f * Exp(-Pow((r - .70f) / .10f, 2)) + .26f * (Exp(-(Pow((p.X - .17f) / .10f, 2) + Pow((p.Z - .74f) / .12f, 2))) + Exp(-(Pow((p.X + .17f) / .10f, 2) + Pow((p.Z - .74f) / .12f, 2)))); }, 84);
    private static void Apes(Maker m)
    {
        m.Slab(Rough, new(0, .42f, -.25f), new(2.55f, 1.30f, 1.9f), .04f, new(1.25f), 3.6f, p => .62f * Exp(-p.X * p.X * 2.4f - Pow(p.Z - .16f, 2) * 1.9f), 72);
        // Two logs that it held on to. Four fingers have gone into the wood on each side.
        foreach (int s in (int[])[-1, 1]) m.Tube(Shaft, [.. Enumerable.Range(0, 40).Select(k => { float t = k / 39f; return new Vector3(s * (1.42f + .06f * Sin(t * 5)), .40f + .72f * Sin(t * 1.15f), -1.05f + 1.95f * t); })], t => { float g = 0; for (int k = 0; k < 4; k++) g += Exp(-Pow((t - .66f - k * .052f) / .016f, 2)); return .200f - .03f * t - .060f * g; }, new(1.5f, 1.35f, 1.2f), 18, (t, a) => 1 + .05f * Maker.Wave(Cos(a) * 2 + t * 6, Sin(a) * 2 + s, 3320), 0, true);
    }
    /// <summary>It ate while the others spoke.</summary>
    private static void Eaten(Maker m)
    {
        for (int k = 0; k < 70; k++) { float a = Dice(k + 9600) * Tau, r = .75f * Sqrt(Dice(k + 9750)); m.Stone(Seed, new(-1.05f + Cos(a) * r, .008f + .05f * Max(0, .5f - r), 1.15f + Sin(a) * r * .7f), new(.026f, .010f, .015f), a * 3, 0, new(.7f + .8f * Dice(k + 9900)), 8); } for (int k = 0; k < 9; k++) { var p = new Vector3(-1.5f + .8f * Dice(k + 10000), .012f, .85f + .8f * Dice(k + 10010)); m.Stone(Looks.Leafy, p, new(.045f, .012f, .045f), k, .6f, new(1.4f, .9f, .6f), 8); }
        for (int k = 0; k < 3; k++) { var p = new Vector3(-.62f + k * .10f, .036f, 1.35f + .07f * (k % 2)); m.Stone(Looks.Fruit, p, new(.080f, .066f, .080f), k, 0, new(.95f, .42f, .12f), 18); m.Stone(Looks.Leafy, p + new Vector3(0, .032f, 0), new(.042f, .010f, .042f), k, .6f, new(.9f), 8); }
    }
    private static void Crows(Maker m)
    {
        m.Stone(Rough, new(0, .10f, 0), new(1.15f, .52f, 1.0f), 1, .6f, new(1.0f), 26); m.Log(Shaft, new(0, 0, 0), new(.06f, 3.75f, 0), .17f, .13f, new(.05f, 0, .03f), new(1.1f), .10f, 18); m.Tube(Shaft, [.. Enumerable.Range(0, 30).Select(k => { float t = k / 29f * 2 - 1; return new Vector3(t * 1.12f, 3.62f + .10f * t * t, .04f); })], t => .105f - .038f * Exp(-Pow((t - .30f) / .10f, 2)) - .038f * Exp(-Pow((t - .70f) / .10f, 2)), new(1.4f, 1.25f, 1.1f), 16, (t, a) => 1 + .10f * Sin(t * 210) * Smooth(.05f, .2f, Max(Exp(-Pow((t - .30f) / .10f, 2)), Exp(-Pow((t - .70f) / .10f, 2)))) * Max(0, Sin(a)), 0, true); m.Lash(Looks.Rope, new(.055f, 3.60f, 0), Vector3.UnitY, .15f, .016f, 7);
        for (int k = 0; k < 9; k++) { float x = .58f * (k % 2 * 2 - 1) + .25f * (Dice(k + 10050) - .5f), l = .20f + .5f * Dice(k + 10060); m.Sheet(Salt, (u, v) => { float a = (u - .5f) * (.10f + .45f * Dice(k + 10080)) * (1 - .85f * v) + (Dice(k + 10070) - .5f), y = 3.45f - k * .16f - v * l; return new(.06f * y / 3.75f + Sin(a) * (.178f - .011f * y), y, Cos(a) * (.178f - .011f * y)); }, 4, 8, Vector3.UnitZ, (u, v) => new(u * .1f, v * l), (_, v) => new(Vector3.One * .5f, 1)); }
    }
    private static void Feathers(Maker m)
    {
        for (int k = 0; k < 17; k++) { float a = Dice(k + 10100) * Tau, r = .7f + .9f * Dice(k + 10130), l = .16f + .20f * Dice(k + 10160), turn = k * 2.4f; var at = new Vector3(Cos(a) * r, .010f + .006f * (k % 3), .45f + Sin(a) * r); var way = new Vector3(Cos(turn), 0, Sin(turn)); var x = new Vector3(-way.Z, 0, way.X); m.Sheet(Quill, (u, v) => { float s = u * 2 - 1, w = l * .135f * Pow(Sin(PI * Min(1, v * .93f + .06f)), .7f) * (s < 0 ? .55f : 1); return at + way * (v * l) + x * (s * w + .10f * l * v * v) + new Vector3(0, .010f * (1 - s * s) + .020f * Sin(v * 3), 0); }, 4, 8, Vector3.UnitY, (u, v) => new(u, v)); m.Tube(Looks.Cake, [at - way * (l * .16f), at + way * (l * .5f) + new Vector3(0, .020f, 0)], t => .0020f - .0012f * t, new(.4f), 4); }
    }
    private static void Seas(Maker m)
    {
        // A basin out of one stone. The sea is five hours away, and still there is salt on it.
        m.Turned(Rough, new(0, -.02f, -.15f), [new(0, 0), new(1.10f, 0), new(1.22f, .16f), new(1.26f, .40f), new(1.22f, .52f), new(1.12f, .56f), new(1.00f, .53f), new(.88f, .36f), new(.45f, .25f), new(0, .23f)], new(1.1f, 1.15f, 1.15f), 60, null, .035f); m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v * .985f, .435f, -.15f + Sin(u * Tau) * v * .985f), 48, 3, Vector3.UnitY, (u, v) => new(u, v));
        // Its bowl is one half of a shell.
        m.Sheet(Pearl, (u, v) => Scallop(u, v, 0), 60, 14, Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (u, v) => new(Vector3.Lerp(new(1.05f, 1.0f, .95f), new(.95f, .62f, .52f), v * v), 1)); m.Sheet(Pale, (u, v) => Scallop(u, v, 1), 60, 14, -Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (u, v) => new(new Vector3(1.0f, .75f, .62f) * (1 + .3f * Sin(v * 40)), 1));
    }
    private static Vector3 Scallop(float u, float v, int outside) { float a = u * Tau, fan = .355f * (1 + .10f * Cos(a) + .018f * Cos(a * 22) * v), r = v * fan; return new(Sin(a) * r * 1.06f, .045f + .155f * Pow(v, 2.2f) + .006f * Cos(a * 22) * v * v - outside * (.012f * (1 - v) + .004f), Bowls[Sea].Off - Cos(a) * r); }
    private static void Crust(Maker m)
    {
        (float R, float Y)[] rim = [(.98f, .525f), (1.04f, .552f), (1.12f, .572f), (1.20f, .545f), (1.245f, .50f), (1.268f, .42f), (1.268f, .34f), (1.25f, .22f), (1.235f, .12f)];
        m.Sheet(Salt, (u, v) => { float a = u * Tau, end = 3.3f + 1.5f * Maker.Wave(Cos(a) * 2.2f, Sin(a) * 2.2f, 3327) + 1.7f * Maker.Wave(Cos(a) * 8, Sin(a) * 8, 3328) + .8f * Maker.Wave(Cos(a) * 24, Sin(a) * 24, 3329), t = Math.Clamp(v * end, 0, 7.9f); int k = (int)t; var (r0, y0) = rim[k]; var (r1, y1) = rim[k + 1]; float r = float.Lerp(r0, r1, t - k), thick = .016f * Smooth(1, .8f, v) * Smooth(0, .15f, v) * (1 + .7f * Maker.Wave(a * 14, v * 9, 3330)) - .004f * Smooth(.9f, 1, v); return new(Cos(a) * (r + thick) * 1.0f, y0 + (y1 - y0) * (t - k) + thick * (t < 3 ? 1 : .2f), -.15f + Sin(a) * (r + thick)); }, 100, 9, Vector3.UnitY, (u, v) => new(u * 7, v * .4f), (u, v) => new(Vector3.One * (.34f + .14f * Maker.Wave(u * 160, v * 7, 3331)), 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau), .6f, Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int k = 0; k < 70; k++) { float a = Dice(k + 11000) * Tau, y = .10f + .22f * Dice(k + 11100), s = .014f + .016f * Dice(k + 11200); var o = new Vector3(Cos(a), 0, Sin(a)); m.Turned(Looks.Cake, new Vector3(0, y, -.15f) + o * (1.17f + .22f * y), [new(0, 0), new(s, 0), new(s * .55f, s * .9f), new(s * .35f, s * .9f), new(s * .28f, s * .5f), new(0, s * .45f)], new(.42f, .40f, .36f), 9, Quaternion.CreateFromRotationMatrix(Canvas.Upright(Vector3.Normalize(o + new Vector3(0, .15f, 0))))); }
    }
    private static Vector3 Hung(int k, float t) { float y = 1.90f - k * .021f, dip = .30f + 1.0f * Pow(k / 63f, .6f); float x = t * 2 - 1; return new(x * .93f, y - (dip - k * .021f * .75f) * (1 - x * x) * .95f, .22f * Sin(k * .74f) * (1 - Pow(Abs(x), 3)) + .06f * x * Sin(k)); }
    private static void Silks(Maker m) { foreach (int s in (int[])[-1, 1]) { m.Slab(Basalt, new(s * .95f, .05f, 0), new(.52f, .30f, .52f), 0, new(1.4f), 5, null, 24); m.Tube(Lacquer, [.. Enumerable.Range(0, 60).Select(k => new Vector3(s * .95f, .15f + k / 59f * 2.05f, 0))], t => .058f + .012f * Sin(t * 60) * Smooth(.12f, .2f, t) * Smooth(.95f, .88f, t) + .02f * Exp(-Pow((t - .97f) * 40, 2)), new(1.0f), 18, null, 0, true); m.Turned(Looks.Brass, new(s * .95f, 2.18f, 0), [new(0, 0), new(.065f, 0), new(.075f, .02f), new(.05f, .045f), new(.03f, .09f), new(.045f, .12f), new(0, .17f)], null, 18); } }
    private static void Threads(Maker m)
    {
        // It never touched the floor. The threads still have the form of what lay in them.
        for (int k = 0; k < 64; k++) { int own = k; if (Dice(k + 11300) < .08f) { var a = Hung(k, .02f); m.Tube(Web, [a, a + new Vector3(.02f, -.4f, .03f), a + new Vector3(.03f, -.9f - .4f * Dice(k), .05f)], _ => .0014f, null, 3); continue; } m.Tube(Web, [.. Enumerable.Range(0, 13).Select(i => Hung(own, i / 12f))], _ => .0014f + .0010f * Dice(own + 11400), new(.8f + .5f * Dice(k + 11500)), 3); }
        for (int k = 0; k < 40; k++) { float t = .18f + .64f * Dice(k + 11600); int from = (int)(Dice(k + 11650) * 40); m.Tube(Web, [Hung(from, t), Hung(from + 12, t + .02f), Hung(Math.Min(63, from + 24), t + .05f)], _ => .0011f, null, 3); }
        m.Turned(Looks.Comb, new(-.45f, .03f, .62f), [new(0, 0), new(.010f, 0), new(.022f, .05f), new(.024f, .10f), new(.012f, .16f), new(.005f, .26f), new(0, .265f)], null, 16, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.52f)); m.Tube(Web, [new(-.45f, .035f, .72f), new(-.30f, .004f, .80f), new(-.05f, .004f, .66f), new(.30f, .006f, .55f), new(.62f, .30f, .25f), new(.90f, .52f, .05f)], _ => .0016f, null, 4);
    }
    /// <summary>A block that has not melted in any summer. It has a mesh of its own, because its light goes through it.</summary>
    private static readonly House Block = new("hall-ice", (m, _, _) => { m.Slab(Pass.Snow.Ice, new(0, .33f, 0), new(1.05f, .80f, .82f), .05f, null, 5.5f, p => .16f * Exp(-p.X * p.X * 3 - p.Z * p.Z * 3) + .03f * Maker.Wave(p.X * 6, p.Z * 6, 3321), 60); foreach (var (x, z, s) in ((float, float, float)[])[(-.72f, .30f, .34f), (.70f, -.22f, .40f), (-.62f, -.35f, .26f), (.62f, .42f, .20f)]) m.Slab(Pass.Snow.Ice, new(x, s * .28f, z), new(s, s * .9f, s * .85f), x * 5, null, 4, null, 26); for (int k = 0; k < 26; k++) { float x = -.52f + 1.04f * Dice(k + 11700), l = .06f + .18f * Dice(k + 11750); int s = k % 3 == 0 ? -1 : 1; var p = new Vector3(x, .42f + .2f * Dice(k + 11800), s * .405f); m.Tube(Pass.Snow.Ice, [p, p - new Vector3(0, l * .5f, 0), p - new Vector3(0, l, 0)], t => .015f * (1 - t) + .002f, null, 7); } }, 1.6f);
    private static void Frost(Maker m)
    {
        float Edge(float a) => 1.05f + .28f * Maker.Wave(Cos(a) * 1.8f, Sin(a) * 1.8f, 3335) + .22f * Maker.Wave(Cos(a) * 6, Sin(a) * 6, 3336) + .20f * Pow(Abs(Maker.Wave(Cos(a) * 17, Sin(a) * 17, 3337)), 1.5f); m.Sheet(Salt, (u, v) => { float a = u * Tau, r = Edge(a) * (.42f + .58f * v); return new(Cos(a) * r, .001f + .020f * (1 - v) + .006f * Maker.Wave(a * 9, v * 6, 3338) * (1 - v), .04f + Sin(a) * r * .9f); }, 220, 9, Vector3.UnitY, (u, v) => new(u * 6, v), (u, v) => new(new Vector3(.40f, .45f, .52f) * (1 - .35f * v + .2f * Maker.Wave(u * 90, v * 5, 3339)), 1));
        for (int k = 0; k < 40; k++) { float a = Dice(k + 11900) * Tau, r = .52f + .35f * Dice(k + 12100), s = .04f + .07f * Dice(k + 12300); m.Stone(Salt, new(Cos(a) * r, .015f, .04f + Sin(a) * r * .85f), new(s * 1.4f, s * .6f, s), a * 3, .5f, new Vector3(.42f, .47f, .55f), 8); }
    }
    private static void Roots(Maker m)
    {
        // Somebody cut it down so that the others would have a seat like theirs. It has not died of that.
        m.Tube(Shaft, [new(0, -.05f, -.1f), new(0, .15f, -.1f), new(.01f, .34f, -.1f), new(0, .50f, -.1f)], t => .80f - .12f * t, new(.95f), 40, (t, a) => 1 + .13f * Sin(a * 7 + 1) * (1 - t) + .05f * Maker.Wave(Cos(a) * 3, Sin(a) * 3, 3322)); m.Sheet(Old, (u, v) => { float a = u * Tau, r = v * .69f * (1 + .05f * Maker.Wave(Cos(a) * 3, Sin(a) * 3, 3322)); return new(Cos(a) * r, .505f - .045f * Exp(-Pow((v - .35f) * 2.6f, 2)) + .004f * Sin(v * 90), -.1f + Sin(a) * r); }, 44, 30, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .7f, Sin(u * Tau) * v * .7f), (u, v) => new(new Vector3(1.35f, 1.22f, 1.05f) * (.80f + .25f * Sin(v * 78 + 1.4f * Maker.Wave(Cos(u * Tau), Sin(u * Tau), 3323))), 1));
        for (int k = 0; k < 11; k++) { float a = (k + .6f * Dice(k + 12700)) * Tau / 11, bend = 1.6f * (Dice(k + 12720) - .5f), l = 1.0f + 1.3f * Dice(k + 12740); if (Cos(a - PI / 2) > .8f) l = .75f; m.Tube(Shaft, [.. Enumerable.Range(0, 16).Select(i => { float t = i / 15f, b = a + bend * t * t; return new Vector3(Cos(b) * (.60f + l * t), .17f * Pow(1 - t, 2) + .035f * Sin(t * 9 + k) * (1 - t) - .05f * t, -.1f + Sin(b) * (.60f + l * t)); })], t => .15f * Pow(1 - t, .8f) + .012f, new(.95f), 10, (t, q) => 1 + .10f * Sin(q * 3 + t * 9)); }
    }
    private static void Leaves(Maker m)
    {
        // The young tree stands where the back would lean.
        var foot = new Vector3(-.38f, .50f, -.42f); Vector3 Stem(float t) => foot + new Vector3(.10f * Sin(t * 2.2f), 1.75f * t, .05f * Sin(t * 4)); m.Tube(Looks.Pole, [.. Enumerable.Range(0, 12).Select(i => Stem(i / 11f))], t => .020f - .015f * t, new(.8f, .7f, .55f), 8);
        for (int k = 0; k < 15; k++) { float t = .30f + .70f * k / 15, a = k * 2.4f, l = .50f * (1.15f - t * .7f); var from = Stem(t); var out_ = new Vector3(Cos(a), .55f, Sin(a)); m.Tube(Looks.Pole, [from, from + out_ * l * .5f, from + out_ * l - new Vector3(0, .06f, 0)], s => .0075f - .0055f * s, new(.8f, .7f, .55f), 5); for (int i = 0; i < 9; i++) { float s = .25f + .75f * i / 8; var p = from + out_ * (l * s) - new Vector3(0, .06f * s * s, 0); float b = a + (i % 2 * 2 - 1) * (.9f - .4f * s) + .3f * (Dice(k * 9 + i) - .5f), size = .075f + .045f * Dice(k * 9 + i + 12800); var way = new Vector3(Cos(b), -.10f - .25f * Dice(k * 9 + i + 12950), Sin(b)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); m.Sheet(Leaf, (u, v) => p + way * (v * size) + x * ((u - .5f) * size * .62f * Sin(PI * Pow(v, .75f))) + new Vector3(0, .10f * size * Abs(u - .5f) * 2 - .25f * size * v * v, 0), 2, 4, Vector3.UnitY, (u, v) => new(u * size, v * size), (_, v) => new(Vector3.One * (.75f + .5f * Dice(k * 9 + i + 13100)), 1)); } }
    }

    /// <summary>What stands before each of them. Everybody was given the same water.</summary>
    private static void Dish(Maker m, int i)
    {
        if (i == Sea) return; var (w, h, off) = Bowls[i]; var at = new Vector3(0, 0, off); var (look, tint) = i switch { Human => (Looks.Jar, new Vector3(1.0f, .92f, .82f)), Fox => (Looks.Red, new(1.0f)), Ape => (Shaft, new(1.7f, 1.45f, 1.2f)), Crow => (Looks.Iron, new(.9f)), Silk => (Looks.Celadon, new(1.1f)), Ice => (Looks.Bowl, new Vector3(1.05f, 1.15f, 1.25f)), _ => (Looks.Bamboo, new(.9f, .85f, .7f)) };
        float r = w + .010f; m.Turned(look, at, [new(0, 0), new(r * .55f, 0), new(r * .56f, h * .10f), new(r * .74f, h * .30f), new(r * .95f, h * .66f), new(r * 1.06f, h + .012f), new(r * 1.02f, h + .016f), new(r * .965f, h + .004f), new(r * .86f, h * .64f), new(r * .58f, h * .30f), new(0, h * .22f)], tint, 48, null, i is Ape or Human ? .02f : .004f);
    }
    /// <summary>The bowl of the ape is one piece of a trunk. If it lost its head for a contract, it lies on its side and is dry.</summary>
    private static readonly House Trough = new("hall-trough", (m, _, _) => Put(m, new(0, 0, -Bowls[Ape].Off), 0, q => Dish(q, Ape)), .6f);
    private static readonly House Still = new("hall-water", (m, _, _) => m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * v, .0f, Sin(u * Tau) * v), 48, 4, Vector3.UnitY, (u, v) => new(u, v)), 1) { Casts = 0, Throws = false };
    /// <summary>A ring on water. It is drawn as wide as it has run, and as high as it still is.</summary>
    private static readonly House Wave = new("hall-ring", (m, _, _) => m.Sheet(Looks.Water, (u, v) => new(Cos(u * Tau) * (.72f + .28f * v), .5f * (1 - Cos(v * Tau * 2)), Sin(u * Tau) * (.72f + .28f * v)), 72, 16, Vector3.UnitY, (u, v) => new(u, v)), 1) { Casts = 0, Throws = false };
    /// <summary>A piece of bamboo on a long stick. Its grip runs along Z, and the cup hangs at the far end, -Z.</summary>
    private static readonly House Dipper = new("hall-dipper", (m, _, _) => { m.Turned(Looks.Bamboo, new(0, -.052f, -.30f), [new(0, 0), new(.038f, 0), new(.041f, .006f), new(.041f, .070f), new(.037f, .071f), new(.036f, .010f), new(0, .009f)], new(1.05f, .95f, .75f), 30); m.Tube(Looks.Bamboo, [new(0, .001f, -.335f), new(0, .004f, -.10f), new(0, .006f, .22f)], _ => .0085f, new(.95f, .85f, .66f), 10, null, 0, true); m.Lash(Looks.Rope, new(0, .002f, -.255f), Vector3.UnitZ, .0095f, .0022f, 4); }, .5f);

    // ---------------------------------------------------------------- what one can do

    private sealed class Now { public float Level = -1, Before = -1, Bowl, BowlBefore; public int Poured = int.MinValue / 2, Sat = -1; public bool Here, Soon; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = []; private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For a stage: the dipper is in the hands, or somebody sits.</summary>
    internal static void Begin(ProjectGame w, string how) { if (how == "pour") { Of(w).Level = Of(w).Before = 1; } if (how == "sat") Of(w).Soon = true; }
    /// <summary>How much water is in the dipper and in the bowl of the human seat, for the test.</summary>
    internal static (float Level, float Bowl) Water(ProjectGame w) => (Of(w).Level, Of(w).Bowl);
    /// <summary>Whether a bargain of this hunter has been kept. Water stays only before somebody like that.</summary>
    private static bool Kept(ProjectGame w) => w.Facts.Any(f => f.Key.StartsWith("hunt.", StringComparison.Ordinal) && f.Value == "settled");
    private static readonly Vector3 Lair = Of(Human, -1.2f, 0, .15f);

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); void Box(Vector3 at, float turn, float wide, float high, float deep) => plan.Box(On(at), new(wide, high, deep), Turn + turn, clear);
        // Eighteen boxes, each from the pool to the edge, are the round floor.
        for (int i = 0; i < 18; i++) { float a = i * Tau / 18; Box(P(a, (2.6f + Rim - .1f) / 2, -.5f), a, 2 * Rim * Sin(10 * Deg), F + .5f, Rim - .1f - 2.6f); Box(P(a, 2.33f, -.5f), a, 2 * 2.6f * Sin(10 * Deg), F + .625f, .50f); } Box(new(0, -.3f, Rim + .42f), 0, 3.2f, .48f, .85f);
        // The pool is only as deep as a hand is long, so that whoever steps in also gets out.
        for (int i = 0; i < 6; i++) Box(new(0, -.5f, 0), i * PI / 6, 2 * 2.35f * Cos(15 * Deg), F + .40f, 2 * 2.35f * Sin(15 * Deg));
        for (int k = 0; k < 9; k++) plan.Post(On(P(Pillar(k), Ring, 0)), Stands_(k) || k == 6 ? .80f : .85f, k == 4 ? 2.1f : k == 5 ? 1.3f : 7);
        void Seat(int i, float x, float z, float wide, float high, float deep) { var p = Of(i, x, -.2f, z); Box(p, Faces(i), wide, high + .2f, deep); }
        Seat(Human, 0, 0, .70f, .24f, .46f); Seat(Fox, 0, 0, 1.36f, .34f, 1.06f); Seat(Ape, 0, -.25f, 3.0f, 1.02f, 1.8f); Seat(Crow, 0, 0, .8f, 3.5f, .7f); Seat(Sea, 0, -.15f, 2.2f, .55f, 2.2f); Seat(Silk, 0, 0, 2.1f, 2.1f, .4f); Seat(Ice, 0, 0, 1.0f, .72f, .78f); Seat(Root, 0, -.1f, 1.35f, .50f, 1.35f);
        for (int i = 0; i < 8; i++) { float side = i is Ape or Sea or Root ? 1.95f : i == Silk ? 1.62f : 1.28f; Seat(i, side, -.15f, .22f, 1.65f, .16f); Seat(i, 0, Bowls[i].Off, Bowls[i].Wide * 1.7f, Bowls[i].High, Bowls[i].Wide * 1.7f); }
        foreach (var (a0, r0, a1, r1) in ((float, float, float, float)[])[(219, 14.9f, 224, 21), (172, 15.4f, 196, 16.4f)]) { Vector3 a = P(a0 * Deg, r0, 0), b = P(a1 * Deg, r1, 0), mid = (a + b) / 2, d = b - a; Box(mid with { Y = r1 > 17 ? -.75f : -.3f }, Atan2(d.X, d.Z), 1.0f, 1.15f, d.Length()); }

        void Do(string id, Vector3 at, string text, float reach, Func<ProjectGame, bool> when, Action<ProjectGame, Vector3> use) { var p = On(at); plan.Handles.Add(new("hall." + id, p, text, g => use(g, p)) { Reach = reach, When = when }); }
        Do("take", Lies + new Vector3(0, F + .15f, 0), "Take the dipper", 2.2f, g => Of(g).Level < 0, (g, p) => { var n = Of(g); n.Level = n.Before = 1; g.Cue("scoop", p, .5f); });
        Do("again", new Vector3(Lies.X * .72f, F + .12f, Lies.Z * .72f), "Fill the dipper", 2.4f, g => Of(g).Level is >= 0 and < .90f, (g, p) => { Of(g).Level = 1; g.Cue("scoop", p, .5f); });
        Do("back", Lies + new Vector3(.22f, F + .15f, .22f), "Lay it back", 2.2f, g => Of(g).Level >= 0, (g, p) => { Of(g).Level = -1; g.Cue("wood", p, .3f); });
        Do("pour", Bowl_(Human), "Pour the water into the bowl", 2.0f, g => Of(g).Level > .04f && g.Fact("hall.bowl") != "full", (g, p) => Pours(g, p));
        Do("sit", Of(Human, 0, .30f, 0), "Sit down", 2.2f, g => Of(g).Sat < 0 && !g.Hunter.Seated && g.Rival == null, (g, _) => Sit(g));
    }
    private static void Pours(ProjectGame w, Vector3 at)
    {
        var n = Of(w); n.Bowl = Min(1, n.Bowl + n.Level); n.Level = 0; n.Poured = w.Tick; w.Cue("pour", at, .5f); if (n.Bowl >= .97f && Kept(w)) { n.Bowl = 1; w.Facts["hall.bowl"] = "full"; }
    }
    private static void Sit(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; n.Sat = 0; n.Level = -1; w.Facts["hall.sat"] = "1"; var to = On(0, 0, 0) - On(Of(Human, 0, 0, 0)); h.Seated = true; h.Low = .93f; h.Feet = h.FeetBefore = On(Of(Human, 0, 0, .02f)); h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = -.04; w.Cue("cloth", h.Feet, .5f);
    }

    /// <summary>Water runs over the edge of a dipper when one hurries. The dog lies down beside the human seat before one has looked at it.</summary>
    public static void Step(ProjectGame w)
    {
        var n = Of(w); var h = w.Hunter; float far = Exact.Far(h.Feet, On(0, 0, 0)); (n.Before, n.BowlBefore) = (n.Level, n.Bowl); if (n.Soon) { n.Soon = false; Sit(w); } if (far > 60) { n.Level = -1; n.Bowl = 0; return; } if (w.Fact("hall.bowl") == "full") n.Bowl = n.BowlBefore = 1;
        if (n.Level >= 0)
        {
            float fast = Exact.Length(Exact.Flat(h.Feet - h.FeetBefore)) * 60, spill = MathF.Max(0, fast - 1.3f); spill = spill * spill * .022f / 60; if (n.Level > 0 && spill > 0 && w.Tick % (fast > 4 ? 11 : 31) == 0) w.Cue("drip", h.Feet, fast > 4 ? .35f : .2f); n.Level = MathF.Max(0, n.Level - spill);
            if (h.Act != Blade.Act.Ready || h.Bow.Out || h.Hook.Out || h.Guarding || w.Rival != null || far > 22) n.Level = -1;
        }
        if (far < Pool && w.Tick % 24 == 0 && Exact.Far(h.Feet, h.FeetBefore) > .01f) w.Cue("splash", h.Feet, .22f);
        // Before somebody who has kept nothing it goes away again. There is no crack in the bowl.
        if (n.Bowl > 0 && w.Fact("hall.bowl") != "full" && w.Tick - n.Poured > 100 && !Kept(w)) n.Bowl = MathF.Max(0, n.Bowl - 1 / 1300f);
        if (n.Sat >= 0) { n.Sat++; var seat = On(Of(Human, 0, 0, .02f)); if (!h.Seated || n.Sat > 60 && h.Wants) { n.Sat = -1; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = On(Of(Human, .55f, 0, .75f)); w.Cue("cloth", h.Feet, .4f); } else h.Feet = h.FeetBefore = seat; }
        var d = w.Dog; var lair = On(Lair); bool mine = d.Lies && d.Goes is { } at && Exact.Far(at, lair) < .2f;
        if (!mine && far is < 9 && !n.Here && w.Rival == null && w.Running == null && w.Chapter == Chapter.Free && d.Lent == null && d.Goes == null && d.Mood is Dogs.Heel or Dogs.Sit && w.Tick % 30 == 0) { n.Here = true; d.Lies = true; d.Visit(lair, On(0, .5f, 0)); }
        if (mine && (w.Rival != null || far > 17)) { d.Lies = false; d.Leave(); } if (far > 30) n.Here = false;
    }

    /// <summary>Both hands on the stick, and the cup before the breast. True while they are busy. Who sits here has laid the sword aside.</summary>
    internal static bool Hands(Canvas canvas, ProjectGame w, Blade.Limbs limbs, in Matrix4x4 eyes)
    {
        var n = Of(w); if (n.Sat >= 0) return true; if (n.Level < 0) return false; float level = float.Lerp(Max(0, n.Before), n.Level, canvas.Blend), t = canvas.Time, pace = MathF.Min(1, float.Lerp(w.Hunter.Gait.Before.Pace, w.Hunter.Gait.Now.Pace, canvas.Blend) / Blade.Hunter.Run), way = w.Hunter.Gait.Now.Way * PI / (pace > .7f ? 1.35f : .85f), pours = Smooth(26, 0, w.Tick - n.Poured + canvas.Turns);
        var at = new Vector3(.035f + .010f * pace * Sin(way), -.250f - .012f * pace * Abs(Sin(way)) + .003f * Sin(t * 1.7f), -.36f - .10f * pours); var stick = Matrix4x4.CreateRotationZ(1.5f * pours + .04f * pace * Sin(way)) * Matrix4x4.CreateRotationX(-.10f) * Matrix4x4.CreateRotationY(.16f) * Matrix4x4.CreateTranslation(at);
        void Add(House of, Matrix4x4 on, string id) { int i = 0; foreach (var mesh in of.Near) canvas.Scene.Batches.Add(new(mesh, [new(on, Vector4.One)]) { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer, Id = id + i++ }); }
        Add(Dipper, stick * eyes, "hall-dipper-held"); if (level > .03f && pours < .2f) Add(Still, Matrix4x4.CreateScale(.0355f, 1, .0355f) * Matrix4x4.CreateRotationX(.05f * pace * Cos(way * 2) + .012f * Sin(t * 3.1f)) * Matrix4x4.CreateRotationZ(.07f * pace * Sin(way)) * Matrix4x4.CreateTranslation(0, -.043f + .056f * level, -.30f) * stick * eyes, "hall-dipper-water");
        Vector3 On_(float z) => Vector3.Transform(new Vector3(0, .006f, z), stick); var along = Vector3.Normalize(On_(.1f) - On_(0)); Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z);
        { var (hand, turn, curl) = Blade.Limbs.Around(On_(.15f), -along, Vector3.Normalize(new Vector3(.75f, .60f, 0)), .0085f); limbs.Right = (hand, turn, curl, 1); } { var (hand, turn, curl) = Blade.Limbs.Around(Flip(On_(.00f)), Flip(-along), Vector3.Normalize(new Vector3(.75f, .60f, 0)), .0085f); limbs.Hand = (hand, turn, curl, 1); }
        limbs.Twist = 0; limbs.Shoulders = new(0, -.30f, .02f); limbs.Bare = true; limbs.Wide = 0; limbs.Wring = 0; limbs.Off = 0; limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>Where the hunter stands for a picture, and where they look.</summary>
    internal static (Vector3 At, Vector3 To) From(string what)
    {
        Vector3 Before(int i, float z = 2.9f, float x = .5f) => Of(i, x, .1f, z); var (a, b) = what switch { "human" or "pour" => (Before(Human, 3.0f), Of(Human, .1f, .15f, 0)), "fox" => (Before(Fox), Of(Fox, 0, .2f, 0)), "ape" => (Before(Ape, 4), Of(Ape, 0, .5f, 0)), "crow" => (Before(Crow, 4), Of(Crow, 0, 1.7f, 0)), "sea" => (Before(Sea, 3.9f), Of(Sea, 0, .3f, 0)), "silk" => (Before(Silk), Of(Silk, 0, .8f, 0)), "ice" => (Before(Ice), Of(Ice, 0, .3f, 0)), "root" => (Before(Root, 3.9f), Of(Root, 0, .7f, 0)),
            "post" => (Of(Fox, 1.28f, .1f, .95f), Of(Fox, 1.28f, .9f, 0)), "sat" => (Before(Human, 1.6f), Of(Human, 0, .1f, 0)), "bowl" => (Before(Human, 1.9f, .1f), Of(Human, 0, .1f, 0)), "pool" => (new Vector3(1.6f, F + .1f, 3.6f), new(-1.5f, .6f, -2)), "crater" => (P(212 * Deg, 14.5f, .2f), P(222 * Deg, 40, -26)), "road" => (new(1.5f, 0, 27), new(0, 4, 0)), _ => (new Vector3(.6f, F + .1f, 12.6f), new(-1.2f, 1.7f, 0)) }; return (On(a), On(b));
    }

    private static readonly Look Cliff = new("fieldstone", new Wear(.35f, .40f, 0, .15f) { Uneven = .8f, Relief = 1.5f, Tint = new(.265f, .228f, .205f, .12f) }, 1.8f, true);
    /// <summary>The rock of the crater has cooled in columns with five, six or seven sides. A joint runs through each of them every step or two, and there they break. The floor of the hall was cut from them.</summary>
    private static readonly House[] Pipes = [.. Enumerable.Range(0, 6).Select(which => new House("hall-column" + which, (m, _, _) =>
    {
        // The last three are the same for the far side of the crater, without the lips of their joints.
        int kind = which % 3, sides = 5 + kind; bool far = which > 2; float D(int k) => Dice(k + kind * 500 + 16000);
        var turns = Enumerable.Range(0, sides).Select(i => (i + .42f * (D(i) - .5f)) / sides * Tau).ToArray(); var wide = Enumerable.Range(0, sides).Select(i => 1.17f + .16f * (D(i + 20) - .5f)).ToArray();
        // Every piece between two joints sits a little askew on the one below it, and its corners are chipped.
        Vector3 Corner(int i, int piece, float y, float less) { i %= sides; float r = wide[i] * (1 + .05f * (D(piece * 9 + i + 40) - .5f)) - less, turn = turns[i]; return new(Sin(turn) * r + .05f * (D(piece + 200) - .5f), y, Cos(turn) * r + .05f * (D(piece + 230) - .5f)); }
        Vector4 Rock(int side, int piece, float open, float low)
        {
            // Iron runs out of a joint and down a side as rust. Where the rock faces the weather, pale lichen sits in it.
            float d = D(side * 31 + piece * 7 + 300), stripe = D(side + 460), light = (.74f + .50f * D(side + 520)) * (.96f + .08f * d); var c = new Vector3(light); if (stripe < .34f && d > .30f) c = Vector3.Lerp(c, new Vector3(1.75f, .92f, .46f) * light, .62f * low); else if (D(side * 5 + piece * 3 + 420) > .86f) c *= new Vector3(1.5f, 1.55f, 1.30f); return new(c, open);
        }
        float top = 0; for (int piece = 0; piece < 6; piece++)
        {
            float long_ = piece == 5 ? 26 : 2.2f + 3.6f * D(piece + 260) * D(piece + 260), foot = top - long_;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Corner(i, piece, 0, 0), b = Corner(i + 1, piece, 0, 0), out_ = (a + b) with { Y = 0 }; float w = Vector3.Distance(a, b); Vector2 T(float x, float y) => new(x * w + i * 1.7f, -y + piece * .37f);
                void Band(float y0, float less0, float y1, float less1, Vector4 c0, Vector4 c1) { Vector3 e = Corner(i, piece, y0, less0), f = Corner(i + 1, piece, y0, less0), g = Corner(i + 1, piece, y1, less1), h = Corner(i, piece, y1, less1); m.Quad(Cliff, e, f, g, h, out_, Vector4.Lerp(c0, c1, .5f), T(0, y0), T(1, y0), T(1, y1), T(0, y1)); }
                var high = Rock(i, piece, 1, 1); var low = Rock(i, piece, .9f, .35f); if (far) { float shade = .70f + .42f * D(i * 13 + 560) + .14f * D(piece + i * 13 + 580), deep = MathF.Min(1, -foot / 26); Vector4 k = new(shade * Mix(1.12f, .70f, deep), shade * Mix(1.02f, .74f, deep), shade * Mix(.92f, .92f, deep), 1); Band(top, 0, foot, 0, high * k, low * k); Band(foot + .10f, -.004f, foot, -.004f, low * new Vector4(.3f, .3f, .3f, .3f), low * new Vector4(.3f, .3f, .3f, .3f)); continue; } Band(top, .040f, top - .05f, 0, high, high); float half = top - long_ * (.35f + .3f * D(i + piece * 11 + 480)); Band(top - .05f, 0, half, 0, high, high); Band(half, 0, foot, .035f * D(i + piece * 5 + 540), low, low);
            }
            top = foot;
        }
        // Where one broke off, the joint is left: a shallow bowl, in which water stands.
        for (int i = 0; i < sides; i++) { Vector3 a = Corner(i, 0, 0, .055f), b = Corner(i + 1, 0, 0, .055f), c = new(0, kind == 1 ? .09f : -.09f, 0); float k = 1.0f + .35f * D(i + 490); m.Quad(Cliff, a, b, c, c, Vector3.UnitY, new(new Vector3(1.10f, 1.14f, 1.10f) * k, 1), new(a.X, a.Z), new(b.X, b.Z), Vector2.Zero, Vector2.Zero); }
    }, 30) { Casts = 0, Throws = false })];
    /// <summary>What has come down from the black rock lies at its foot: pieces of columns, still with their five to seven sides, and between them what broke when they fell.</summary>
    private static readonly Look Broken = new("fieldstone", new Wear(.55f, .45f, .10f, .10f) { Uneven = 1, Relief = 1.6f, Tint = new(.235f, .226f, .216f, .12f) }, 1.4f, true);
    private static readonly House[] Scree = [.. Enumerable.Range(0, 3).Select(kind => new House("hall-scree" + kind, (m, _, _) =>
    {
        void Piece(Vector3 at, float r, float long_, Vector3 turn, int seed)
        {
            int sides = 5 + seed % 3; float D(int k) => Dice(k + seed * 40 + 17000); var how = Matrix4x4.CreateFromYawPitchRoll(turn.X, turn.Y, turn.Z) * Matrix4x4.CreateTranslation(at);
            // One end broke along a joint and is flat, the other one broke askew.
            Vector3 C(int i, int end) { i %= sides; float turned = (i + .5f * (D(i) - .5f)) / sides * Tau, wide = r * (1 + .30f * (D(i + 8) - .5f)); return Vector3.Transform(new Vector3(Sin(turned) * wide, end == 0 ? -long_ / 2 : long_ * (.5f + .45f * (D(i + 16) - .5f)), Cos(turned) * wide), how); }
            Vector3 low = Vector3.Zero, high = Vector3.Zero; for (int i = 0; i < sides; i++) { low += C(i, 0) / sides; high += C(i, 1) / sides; } var middle = (low + high) / 2;
            for (int i = 0; i < sides; i++) { Vector3 a = C(i, 0), b = C(i + 1, 0), c = C(i + 1, 1), d = C(i, 1); Vector4 Tone(int k) => new(new Vector3(.75f + .5f * D(i + k)), 1); float w = Vector3.Distance(a, b); m.Quad(Broken, a, b, c, d, (a + c) / 2 - middle, Tone(24), new(i, 0), new(i + w, 0), new(i + w, long_), new(i, long_)); m.Quad(Broken, a, b, low, low, low - middle, Tone(32), new(0, 0), new(w, 0), new(w / 2, r), new(w / 2, r)); m.Quad(Broken, d, c, high, high, high - middle, Tone(32) * 1.15f, new(0, 0), new(w, 0), new(w / 2, r), new(w / 2, r)); }
        }
        if (kind < 2) Piece(new(0, .22f, 0), .52f, 1.1f - .35f * kind, new(.4f, 1.25f - .5f * kind, .3f), kind); else for (int i = 0; i < 4; i++) Piece(new(1.3f * (Dice(i + 17900) - .5f), .05f, 1.3f * (Dice(i + 17910) - .5f)), .13f + .11f * Dice(i + 17920), .16f + .16f * Dice(i + 17930), new(i, i * 2.1f, i * .7f), i + 3);
    }, 2) { Casts = 0, Throws = false })];
    private static readonly House Whole = new("hall", (m, fine, _) => { Floor(m, fine); Pillars_(m, fine); Roof(m, fine); Seats(m, fine); m.Less(m.Coarse ? .5f : .24f, Looks.Water); fine.Less(fine.Coarse ? .3f : .34f); }, 17) { Plain = 42 };
    private static readonly House[] Parts = [Whole, Block, Trough, Still, Wave, Dipper, .. Pipes, .. Scree]; private static Task? _coming;
    private static bool Stands(Canvas canvas)
    {
        if (OperatingSystem.IsBrowser()) { foreach (var part in Parts) if (part.Ahead()) return false; return true; }
        _coming ??= Backstage.Run(() => { foreach (var part in Parts) while (part.Ahead()) { } _ = Columns.Value; _ = Rubble.Value; }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); return _coming.IsCompleted;
    }
    private static readonly Lazy<Instance[][]> Columns = new(() =>
    {
        List<Instance>[] all = [[], [], [], [], [], []]; const float Step = 3.0f; int n = 17; for (int j = -n; j <= n; j++) for (int i = -n; i <= n; i++)
        {
            float x = (i + (j & 1) * .5f) * Step, z = j * Step * .866f, d = Sqrt(x * x + z * z); if (d is < 35 or > 49.5f) continue; int k = (i + 40) * 97 + j + 40; if (d < 38 && Dice(k + 15000) < .5f) continue; float wx = Below.X + x + .5f * (Dice(k + 15500) - .5f), wz = Below.Z + z + .5f * (Dice(k + 15600) - .5f);
            // They broke off in steps like a stair for somebody much larger: whole groups end at one joint, and a few stand out or are missing. Nobody sees how far down they go.
            float land = Ground.Height(wx, wz), hall = Far(new(wx, wz)), group = 6.5f * Maker.Wave(wx / 10, wz / 10, 3334), odd = Dice(k + 15100), spire = Max(0, Maker.Wave(wx / 15, wz / 15, 3335) - .10f) * 27, high = Floor_(group / 2.8f) * 2.8f + 2.6f + spire * (.75f + .25f * odd) + (odd < .14f ? -2.8f : 1.1f * (odd - .5f)), outer = Ground.Height(Below.X + x / d * 52, Below.Z + z / d * 52); float top = Mix(land + 1 + high * .6f, outer + high, Smooth(40, 47, d)); if (hall < 40) top = Mix(Min(top, 225.4f - 1.6f * Dice(k + 15200) - Max(0, 46 - d) * 1.2f), top, Smooth(26, 40, hall)); if (d > 46 && hall < 30) continue; top = Max(top, land - 1);
            float dice = Dice(k + 15700), wide = 1.54f + .34f * (Dice(k + 15800) - .5f); all[(dice < .26f ? 0 : dice < .80f ? 1 : 2) + (hall > 48 ? 3 : 0)].Add(new(Matrix4x4.CreateScale(wide, 1, wide) * Matrix4x4.CreateRotationY(Dice(k + 15900) * Tau) * Matrix4x4.CreateRotationX(.035f * (Dice(k + 15300) - .5f)) * Matrix4x4.CreateRotationZ(.035f * (Dice(k + 15350) - .5f)) * Matrix4x4.CreateTranslation(wx, top, wz), new Vector4(new Vector3(.90f + .20f * Dice(k + 15400)), 1)));
        }
        return [.. all.Select(l => l.ToArray())];
    });
    private static readonly Lazy<Instance[][]> Rubble = new(() =>
    {
        List<Instance>[] all = [[], [], []]; for (int k = 0; k < 16000; k++)
        {
            float turn = Dice(k + 20000) * Tau, d = 30 + 85 * Dice(k + 30000), x = Below.X + Sin(turn) * d, z = Below.Z + Cos(turn) * d; if (d < 51 && (d > 34 || Dice(k + 90000) < .8f) || Far(new(x, z)) < 19 || Isle.RoadOff(x, z) < 3.2f) continue; float y = Ground.Height(x, z), sx = Ground.Height(x + 1, z) - Ground.Height(x - 1, z), sz = Ground.Height(x, z + 1) - Ground.Height(x, z - 1), slope = Sqrt(sx * sx + sz * sz) / 2; if (slope > .95f) continue;
            // Uphill of it the rock is steep, or nothing would have fallen here.
            float ux = slope > .02f ? sx / 2 / slope : 0, uz = slope > .02f ? sz / 2 / slope : 0, above = Ground.Height(x + ux * 7, z + uz * 7) - y; if (above < 4.2f + 3 * Dice(k + 40000)) continue; float dice = Dice(k + 50000), size = dice < .10f ? 1.0f + 1.1f * Dice(k + 60000) : .22f + .55f * Dice(k + 60000) * Dice(k + 61000); int kind = dice < .10f ? k & 1 : dice < .45f ? 2 : k & 1; if (kind == 2) size = .8f + .8f * Dice(k + 60000);
            all[kind].Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(Dice(k + 70000) * Tau) * Matrix4x4.CreateRotationX(-sz * .4f) * Matrix4x4.CreateRotationZ(sx * .4f) * Matrix4x4.CreateTranslation(x, y - .12f * size, z), new Vector4(new Vector3(.75f + .5f * Dice(k + 80000)), 1)));
        }
        if (Show.Stage != null) Console.Error.WriteLine($"{all.Sum(l => l.Count)} stones at the foot of the rock"); return [.. all.Select(l => l.ToArray())];
    });
    private static float Floor_(float x) => MathF.Floor(x);
    private static float Mix(float a, float b, float t) => a + (b - a) * t;

    /// <summary>In the crater, by night, the small lights stand in a ring. There is room in it for more.</summary>
    private static readonly Vector3 Below = new(-787, 0, 90);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, On(0, 2, 0)); if (far > 420 || !Stands(canvas)) return; var here = Place; Whole.Draw(canvas, here); if (canvas.Sees(Ground.On(Below, 20), 58, 260)) for (int i = 0; i < 6; i++) { Pipes[i].Many(canvas, Columns.Value[i], "cliff"); if (i < 3) Scree[i].Many(canvas, Rubble.Value[i], "foot"); } if (far > 90) return; var n = Of(w); float t = canvas.Time, tick = w.Tick - 1 + canvas.Turns;
        Matrix4x4 Seat(int i, float x, float y, float z) => Matrix4x4.CreateRotationY(Faces(i)) * Matrix4x4.CreateTranslation(Of(i, x, y, z)) * here; Block.Draw(canvas, Seat(Ice, 0, 0, 0)); bool lost = w.Fact("hunt.ape") == "killed"; Trough.Draw(canvas, lost ? Matrix4x4.CreateRotationZ(1.35f) * Matrix4x4.CreateTranslation(.34f, .30f, .1f) * Seat(Ape, 0, 0, Bowls[Ape].Off) : Seat(Ape, 0, 0, Bowls[Ape].Off), moves: true);
        if (n.Level < 0) Dipper.Draw(canvas, Matrix4x4.CreateRotationY(.75f) * Matrix4x4.CreateTranslation(Lies + new Vector3(0, F + .180f, 0)) * here); if (far < 45) for (int i = 0; i < 8; i++)
        {
            var (wide, high, off) = Bowls[i]; float full = i == Human ? float.Lerp(n.BowlBefore, n.Bowl, canvas.Blend) : i == Ape && lost ? 0 : 1; if (full < .02f) continue; float r = wide * (.55f + .45f * Sqrt(full)); var at = Seat(i, 0, high * (.25f + .75f * full), off); Still.Draw(canvas, Matrix4x4.CreateScale(r, 1, r) * at, moves: true, copy: i);
            // Every few seconds something touches the water of one of them, and then that of the next. When ours stays full, it goes round to all of them at once.
            float mine = (t / 2.6f + 8 - i * 3 % 8) % 8 * 2.6f, after = (tick - n.Poured) / 60 - .6f - i * .22f; if (after is > 0 and < 3 && w.Fact("hall.bowl") == "full") mine = after; if (mine is > 0 and < 2.4f && full > .9f) { float s = r * Min(1, .12f + mine * .55f / Max(.4f, wide * 3)), up = .0045f * Exp(-mine * 1.5f) * Smooth(1.0f, .82f, s / r); Wave.Draw(canvas, Matrix4x4.CreateScale(s, up, s) * Matrix4x4.CreateTranslation(0, .0008f, 0) * at, moves: true, copy: i); }
        }
        if (far < 45) for (int i = 0; i < 3; i++) { float age = (t + i * 1.7f) % 5.1f; int k = (int)((t + i * 1.7f) / 5.1f) * 3 + i; if (age > 3.4f) continue; var p = P(Dice(k + 13300) * Tau, 1.25f * Sqrt(Dice(k + 13350)), F + .099f); float s = .06f + .42f * age; if (Sqrt(p.X * p.X + p.Z * p.Z) + s > Pool) continue; Wave.Draw(canvas, Matrix4x4.CreateScale(s, .007f * Exp(-age * 1.1f), s) * Matrix4x4.CreateTranslation(p) * here, moves: true, copy: 10 + i); }
        var (wx, wz) = Local(w.Hunter.Feet.X, w.Hunter.Feet.Z); if (Sqrt(wx * wx + wz * wz) is < Pool and var aside) for (int i = 0; i < 3; i++) { float age = (t * .9f + i * .5f) % 1.5f, s = Min(Pool - aside, .16f + .5f * age); if (s > .1f) Wave.Draw(canvas, Matrix4x4.CreateScale(s, .016f * Exp(-age * 2), s) * Matrix4x4.CreateTranslation(wx, F + .099f, wz) * here, moves: true, copy: 14 + i); }
        Moons(canvas, w, n, here); Tale.Lights.Ring(w, canvas, Below, 32.5f);
    }

    /// <summary>By night a moon lies in the pool and in every bowl that is full, also when there is none in the sky. Ours stays dark until somebody pours.</summary>
    private static void Moons(Canvas canvas, ProjectGame w, Now n, Matrix4x4 here)
    {
        float hour = w.Hour > 12 ? w.Hour - 24 : w.Hour, night = Smooth(-5.4f, -4.4f, hour) * Smooth(5.4f, 4.6f, hour); if (night <= 0) return;
        float light = Math.Clamp(1.0f * Pow(2, -(canvas.Scene.HdrExposure ?? 0)), .02f, 2.4f); bool lost = w.Fact("hunt.ape") == "killed"; var all = new List<Instance>();
        void Lay(Vector3 at, float wide, float share, int k) => all.Add(new(Matrix4x4.CreateScale(wide, 1, wide) * Matrix4x4.CreateTranslation(at) * here, new Vector4(night * share, light, canvas.Time, k)));
        void Shine(Vector3 at, float strong, float reach) => canvas.Lights.Add(LocalLight.Point(Vector3.Transform(at, here), new Vector3(.52f, .74f, 1.15f) * (strong * night), reach));
        Lay(new(.28f, F + .106f, -.22f), 1.35f, 1, 0); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new(0, F + 2.4f, 0), here), new Vector3(.56f, .72f, 1.12f) * (1.5f * night), 20) with { Falloff = 1.2f });
        for (int i = 0; i < 8; i++)
        {
            var (wide, high, off) = Bowls[i]; float full = i == Human ? float.Lerp(n.BowlBefore, n.Bowl, canvas.Blend) : i == Ape && lost ? 0 : 1; if (full < .02f) continue;
            float level = high * (.25f + .75f * full); Lay(Of(i, 0, level + .004f, off), wide * .92f, Smooth(.5f, .95f, full), i + 1); Shine(Of(i, 0, level + .42f, off), .30f * Smooth(.5f, .95f, full), 4.5f);
        }
        canvas.Scene.Batches.Add(new(Moon, [.. all]));
    }
    private static Mesh Moon => field ??= new([.. ((Vector2[])[new(-1, -1), new(-1, 1), new(1, 1), new(1, -1)]).Select(q => new Vertex(new(q.X, 0, q.Y), Vector3.UnitY, Vector4.One, q))], [0, 1, 2, 0, 2, 3])
        { Shading = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Surface("sky_pool").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Fog = false }) };
}
