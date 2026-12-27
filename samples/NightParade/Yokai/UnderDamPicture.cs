using System.Numerics;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Yokai;

/// <summary>What one sees of <see cref="UnderDam"/>: the hole in the bank, the way, the room and what lies in it. All shapes are in the measures of the rules: X to the side, Y up from the water, Z out of the pond.</summary>
internal static class UnderDamPicture
{
    private const float F = UnderDam.Floor, High = UnderDam.High, RoomZ = UnderDam.RoomU, PoolZ = UnderDam.PoolU;
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 640 + row);
    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    private static readonly Look Earth = new("loam", new Wear(.35f, .1f) { Uneven = 1, Tint = new(.62f, .50f, .40f, .9f) }, .9f, true), Trodden = new("loam", new Wear(.3f, .3f) { Uneven = .8f, Tint = new(.80f, .66f, .52f, .9f) }, .8f), Slime = new("loam", new Wear(.2f, 0) { Uneven = .8f, Tint = new(.26f, .28f, .19f, 1) }, .7f, true),
        Bark = new("cedar", default) { Own = () => Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Surface("yokai_rib").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f)) },
        Root = new("cedar", new Wear(.2f, .2f) { Uneven = .5f, Tint = new(.62f, .46f, .34f, 1) }), Hair = new("straw", new Wear(.3f, 0) { Both = true, Tint = new(.30f, .22f, .15f, .9f) }), Rush = new("straw", new Wear(.2f, 0) { Both = true, Tint = new(.42f, .52f, .24f, .8f) }), New_ = new("straw", new Wear(0, 0) { Both = true, Tint = new(.95f, .84f, .55f, .8f) }),
        Night = new("ash", default) { Plain = new(new(.001f, .0014f, .001f, 1), 0, 1) }, Pool = new("ash", default) { Plain = new(Vector4.One, 0, .05f, new(.0010f, .0034f, .0017f)) }, Foxfire = new("ash", default) { Plain = new(new(.10f, .13f, .08f, 1), 0, .55f, new(.022f, .150f, .150f)) }, Gold = new("ash", default) { Plain = new(new(.5f, .3f, .06f, 1), 0, .6f, new(2.6f, 1.35f, .30f)) }, Leaf = new("washi", new Wear(.1f, 0) { Uneven = .3f, Both = true, Tint = new(1, 1, 1, 1) }), Rind = new("lacquer", new Wear(.1f, .1f) { Tint = new(.72f, .33f, .07f, 1) }), Stem = new("ash", default) { Plain = new(new(.16f, .15f, .11f, 1), 0, .6f, new(.006f, .016f, .008f)) },
        Above = new("ash", default) { Plain = new(new(.004f, .007f, .004f, 1), 0, 1, new(.010f, .024f, .012f)) }, Window = new("ash", default) { Plain = new(Vector4.One, 0, 1) };

    /// <summary>A small light that grows on rotten wood: a cap like half a shell, and a stem at its side.</summary>
    private static void Cap(Maker m, Vector3 at, Vector3 away, float size, int seed)
    {
        away = Vector3.Normalize(away); var up = Vector3.Normalize(Vector3.UnitY - away * away.Y * .6f); var side = Vector3.Normalize(Vector3.Cross(up, away));
        foreach (int face in (int[])[-1, 1]) m.Sheet(face < 0 ? Foxfire : Stem, (u, v) => { float a = (u - .5f) * PI * 1.05f, r = v * size * (1 + .07f * Sin(a * 5 + seed)); return at + away * (.25f * size + Cos(a) * r) + side * (Sin(a) * r) + up * (size * (.52f - .50f * v * v) + face * .001f); }, 14, 5, up * face, (u, v) => new(u, v));
        m.Tube(Stem, [at - away * .01f, at + away * size * .2f + up * size * .05f, at + away * size * .42f + up * size * .24f], t => size * (.13f - .04f * t), null, 7);
    }
    private static void Caps(Maker m, Vector3 at, Vector3 away, int count, float spread, int seed, float size = 1) { away = Vector3.Normalize(away); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, away) + new Vector3(1e-4f, 0, 0)); var up = Vector3.Cross(away, side); for (int i = 0; i < count; i++) { int k = seed * 50 + i; float a = Dice(k) * Tau, r = spread * Sqrt(Dice(k, 1)); Cap(m, at + side * (Cos(a) * r) + up * (Sin(a) * r * .7f), away + side * (Dice(k, 2) - .5f) + up * .3f, (.034f + .075f * Dice(k, 3) * Dice(k, 4)) * size, k); } }

    /// <summary>A house asks how far away its own middle is, so each piece has one.</summary>
    private static House Piece(string id, Vector3 middle, Action<Maker, Maker> build, float radius, bool throws = false) => new(id, (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-middle); build(m, fine); }, radius) { Throws = throws };
    private static readonly Vector3 WayMiddle = new(0, -1.4f, 14), RoomMiddle = new(0, 1, RoomZ - .6f), HoleMiddle = new(0, -1.05f, UnderDam.Mouth_);
    private static void Stands(House house, Canvas canvas, Vector3 middle) => house.Draw(canvas, Matrix4x4.CreateTranslation(middle) * UnderDam.Place);

    // ---------------------------------------------------------------- the way

    private static Vector3 Turned(Vector3 q) => new(q.Z, q.Y, q.X);
    private static readonly Vector3[] Line = [.. UnderDam.Way.Select(Turned)];
    /// <summary>The middle of the way as a curve through the points of the rules.</summary>
    private static Vector3 Mid(float t) { float s = Math.Clamp(t, 0, 1) * (Line.Length - 1); int i = Math.Min(Line.Length - 2, (int)s); s -= i; Vector3 P(int k) => Line[Math.Clamp(k, 0, Line.Length - 1)]; Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); return .5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s); }
    private static Vector3[] Bent(int each, Vector3[] p) { var all = new List<Vector3>(); Vector3 P(int k) => p[Math.Clamp(k, 0, p.Length - 1)]; for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < each; k++) { float s = k / (float)each; Vector3 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2); all.Add(.5f * (2 * b + (c - a) * s + (2 * a - 5 * b + 4 * c - d) * s * s + (3 * b - a - 3 * c + d) * s * s * s)); } all.Add(p[^1]); return [.. all]; }
    private static Vector3 Wall(float a, float t)
    {
        var at = Mid(t); var way = Vector3.Normalize(Mid(Min(1, t + .01f)) - Mid(Max(0, t - .01f))); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, way)); var up = Vector3.Cross(way, side); float z = t * 34, r = UnderDam.Tube * (1.13f + .10f * Maker.Wave(Cos(a) * 1.4f + 3, z * .5f + Sin(a), 641) + .05f * Maker.Wave(Cos(a) * 4, z * 1.6f + Sin(a) * 3, 642) + .025f * Maker.Wave(Cos(a) * 11, z * 5 + Sin(a) * 9, 643));
        return at + side * (Cos(a) * r) + up * (Sin(a) * r);
    }
    private static readonly House Tunnel = Piece("underdam-way", WayMiddle, (m, fine) =>
    {
        for (int quarter = 0; quarter < 4; quarter++)
        {
            float from = quarter * PI / 2 + PI / 4, middle = from + PI / 4; m.Sheet(quarter == 2 ? Slime : Earth, (u, v) => Wall(from + u * PI / 2, v * .905f), 10, 110, new Vector3(-Cos(middle), -Sin(middle), 0), (u, v) => new(u * .82f, v * 17), (u, v) => { var p = Wall(from + u * PI / 2, v * .905f); float hollow = .55f + .45f * S(-.4f, .5f, Maker.Wave(p.X * 6 + p.Y * 4, p.Z * 5, 644)); return new(new Vector3(hollow), 1); });
        }
        // Roots come through the roof, and one has to swim between them.
        for (int i = 0; i < 46; i++) { float t = .05f + .84f * Dice(i, 5), a = PI * (.18f + .64f * Dice(i, 6)); var p = Wall(a, t); var q = Mid(t); var hang = Vector3.Lerp(p, q, .35f + .35f * Dice(i, 7)) + new Vector3(.12f * (Dice(i, 8) - .5f), 0, .35f * (Dice(i, 9) - .5f)); float r = .004f + .011f * Dice(i, 10) * Dice(i, 11); fine.Tube(Root, [p + (p - q) * .1f, Vector3.Lerp(p, hang, .5f) + new Vector3(0, -.03f, .05f * (Dice(i, 12) - .5f)), hang], s => r * (1.1f - .85f * s), new Vector3(.8f + .4f * Dice(i, 13)), 6); }
        // On both sides of the way there is foxfire, first little of it and then more. Whoever swims goes from light to light.
        for (int i = 0; i < 17; i++) { float t = .06f + i / 17f * .88f, a = (i % 2 == 0 ? .10f : .90f) * PI + .5f * (Dice(i, 14) - .3f); var p = Wall(a, t); Caps(fine, p, Mid(t) - p, 3 + i / 3, .10f, i + 1); }
        for (int i = 0; i < 40; i++) { float t = .9f * Dice(i, 15), a = PI * (1.2f + .6f * Dice(i, 16)); m.Stone(Looks.Field, Wall(a, t), new Vector3(.20f, .12f, .16f) * (.4f + Dice(i, 17)), i, .5f, new Vector3(.34f, .36f, .28f), 10); }
    }, 12);

    // ---------------------------------------------------------------- the room

    private static Vector3 Dome(float a, float v)
    {
        // V goes from the foot of the wall to the top. The roof is lower over the pool.
        float round = Sin(v * PI / 2), wide = Cos(v * PI / 2), swell = 1.05f + .07f * Maker.Wave(Cos(a) * 1.6f, Sin(a) * 1.6f + v, 645) + .035f * Maker.Wave(Cos(a) * 5 + v * 4, Sin(a) * 5, 646) + .014f * Maker.Wave(Cos(a) * 13 + v * 11, Sin(a) * 13, 647); wide = Pow(Max(0, wide), .62f);
        float x = Cos(a) * (UnderDam.RoomWide + .15f) * wide * swell, z = Sin(a) * UnderDam.RoomLong * wide * swell; if (z < 0) z *= 1.75f; float low = S(-1.3f, -3.6f, z); return new(x, float.Lerp(F - .05f, -.55f, S(-2.0f, -2.5f, z)) + round * (High * (1 - .07f * low) + .78f * S(-2.0f, -2.5f, z) + .10f * swell), RoomZ + z);
    }
    /// <summary>Clay that was cut with a spade: a few broad planes, warm where somebody lives, blue over the water and under the roof.</summary>
    private static Vector3 Clay_(Vector3 p)
    {
        float cut = MathF.Floor(2.99f * (.5f + .5f * Maker.Wave(p.X * 1.5f + p.Y * 1.9f, p.Z * 1.3f - p.Y * .8f, 650))) / 2, home = S(24.2f, 26.8f, p.Z) * S(1.9f, 1.1f, p.Y); return Vector3.Lerp(new(.42f, .60f, 1.05f), new(1.05f, .82f, .60f), home) * (.72f + .28f * cut) * (.62f + .38f * S(F, F + .5f, p.Y));
    }
    private static readonly Vector3 Crack = new(.75f, 2.17f, 26.7f);
    /// <summary>One root of the tree above: it holds the roof like the rib of a ship, gets thinner upward, and has edges.</summary>
    private static void Rib(Maker m, Vector3[] through, float foot, float top, int seed, int sides = 16)
    {
        var path = Bent(6, through); int last = path.Length - 1; Vector3 On(float t) { float s = t * last; int i = Math.Min(last - 1, (int)s); return Vector3.Lerp(path[i], path[i + 1], s - i); }
        float Edge(float a, float t) { float s = a / Tau * 5 + .55f * t * (seed % 2 == 0 ? 1 : -1) + seed * .37f; return Abs(s - MathF.Floor(s) - .5f) * 2; }
        Vector3 At(float u, float t) { float a = u * Tau, r = float.Lerp(foot, top, Pow(t, .62f)) * (.78f + .34f * Edge(a, t) + .05f * Maker.Wave(t * 9, a, (uint)(680 + seed))) * (1 + .26f * Maker.Wave(t * 4.5f, seed * 3.1f, 679)); var way = Vector3.Normalize(On(Min(1, t + .02f)) - On(Max(0, t - .02f))); var side = Vector3.Normalize(Vector3.Cross(way, Abs(way.Y) > .95f ? Vector3.UnitZ : new Vector3(.12f, 1, .08f))); var up = Vector3.Cross(side, way); return On(t) + side * (Cos(a) * r) + up * (Sin(a) * r); }
        float long_ = 0; for (int i = 0; i < last; i++) long_ += Vector3.Distance(path[i], path[i + 1]);
        m.Sheet(Bark, At, sides, last, Vector3.UnitY, (u, v) => new(u * Tau * float.Lerp(foot, top, .5f), v * long_), (u, t) => { float e = Edge(u * Tau, t); var p = At(u, t) - On(t); return new(Vector3.Lerp(new(.034f, .024f, .034f), new(.20f, .100f, .046f), S(.10f, .55f, e)) * (.80f + .20f * S(-.05f, .05f, p.Y)), 1); }, (u, t, n) => Vector3.Dot(n, At(u, t) - On(t)) < 0 ? -n : n);
    }
    private static float Ground_(float x, float z) { float ring = UnderDam.Ring(z, x), pool = Sqrt((z - PoolZ) * (z - PoolZ) + x * x) - UnderDam.Pool; return F + .05f * S(.75f, 1.1f, ring) + .018f * Maker.Wave(x * 2.2f, z * 2.2f, 648) + .007f * Maker.Wave(x * 9, z * 9, 649) - 1.3f * S(.24f, -.22f, pool); }
    private static readonly House Room = Piece("underdam-room", RoomMiddle, (m, fine) =>
    {
        for (int part = 0; part < 6; part++) { float from = part * Tau / 6, middle = from + Tau / 12; m.Sheet(Earth, (u, v) => Dome(from + u * Tau / 6, v), 26, 34, Vector3.Normalize(new Vector3(-Cos(middle), -.55f, -Sin(middle))), (u, v) => new(u * 2.9f, v * 2.6f), (u, v) => new(Clay_(Dome(from + u * Tau / 6, v)), 1), (u, v, n) => { var p = Dome(from + u * Tau / 6, v); var c = new Vector3(0, .8f, RoomZ - .4f) - p; return Vector3.Dot(n, c) < 0 ? -n : n; }); }
        m.Sheet(Trodden, (u, v) => { float x = (u - .5f) * 5.6f, z = 20.4f + v * 9.0f; return new(x, Ground_(x, z), z); }, 64, 90, Vector3.UnitY, (u, v) => new(u * 5.6f, v * 9.0f), (u, v) => { float x = (u - .5f) * 5.6f, z = 20.4f + v * 9.0f, wet = S(2.0f, .8f, Sqrt((z - PoolZ) * (z - PoolZ) + x * x)); return new(Vector3.Lerp(Vector3.One, new(.42f, .42f, .40f), wet) * (.9f + .2f * Maker.Wave(x, z, 651)), 1); }, null, (u, v) => { float x = (u - .5f) * 5.6f, z = 20.4f + v * 9.0f - PoolZ; return x * x + z * z < .985f * .985f; });
        // Below the pool: a round shaft of clay, into which the way opens from the side.
        Vector3 Shaft(float a, float v) { float y = float.Lerp(-1.85f, F + .02f, v), r = 1.0f + .06f * Maker.Wave(Cos(a) * 2, Sin(a) * 2 + y * 2, 652) + .025f * Maker.Wave(Cos(a) * 7, Sin(a) * 7 + y * 6, 653); return new(Cos(a) * r, y, PoolZ + Sin(a) * r); }
        for (int part = 0; part < 4; part++) { float from = part * PI / 2, middle = from + PI / 4; m.Sheet(Slime, (u, v) => Shaft(from + u * PI / 2, v), 40, 48, new Vector3(-Cos(middle), 0, -Sin(middle)), (u, v) => new(u * 1.6f, v * 2.1f), null, null, (u, v) => { var p = Shaft(from + u * PI / 2, v); return p.Z < PoolZ && p.X * p.X + (p.Y + 1.26f) * (p.Y + 1.26f) < .50f * .50f; }); }
        m.Sheet(Slime, (u, v) => { float a = u * Tau, r = v * 1.08f; return new(Cos(a) * r, -1.78f + .05f * Maker.Wave(Cos(a) * r * 4, Sin(a) * r * 4, 654), PoolZ + Sin(a) * r); }, 30, 8, Vector3.UnitY, (u, v) => new(u * 3, v)); Caps(fine, new(.88f, -.55f, PoolZ + .35f), new(-1, .1f, -.3f), 9, .16f, 90); Caps(fine, new(-.70f, -.75f, PoolZ + .62f), new(1, .1f, -.9f), 7, .14f, 91);
        // The rim of the pool: flat stones that a foot knows.
        for (int i = 0; i < 17; i++) { float a = i * Tau / 17 + .1f * Dice(i, 20), r = UnderDam.Pool + .13f + .05f * Dice(i, 21); var p = new Vector3(Cos(a) * r, 0, PoolZ + Sin(a) * r); m.Slab(Looks.Field, p with { Y = F - .03f }, new(.30f + .10f * Dice(i, 22), .13f, .28f + .06f * Dice(i, 23)), -a, new Vector3(.40f, .42f, .37f) * (.8f + .4f * Dice(i, 24)), 4.2f); }
        // The tree above holds the house. Its roots meet round the crack, no two are alike, and one of them is the oldest.
        int rib = 0; foreach (var (a, thick, twist) in ((float, float, float)[])[(.30f, .19f, .35f), (1.02f, .12f, -.25f), (2.10f, .16f, .30f), (2.80f, .36f, -.42f), (3.62f, .14f, -.2f), (4.35f, .18f, .3f), (5.55f, .25f, .25f)])
        {
            rib++; Vector3 In_(float v) { var p = Dome(a + twist * v + .13f * Sin(v * 8 + rib * 2.3f), v); return Vector3.Lerp(p, new(p.X * .6f, p.Y - .1f, RoomZ + (p.Z - RoomZ) * .6f), .03f + .10f * v); } var foot = In_(.02f); var to = In_(.80f); var end = Crack + Vector3.Normalize((to - Crack) with { Y = 0 }) * .17f + new Vector3(0, .07f, 0);
            Rib(m, [foot - new Vector3(0, .15f, 0), In_(.10f), In_(.28f), In_(.46f), In_(.64f), to, end], thick, .055f + .10f * thick, rib);
            // Below it goes over the floor like fingers.
            for (int s = -1; s < 2; s += 2) { float b = a + s * (.16f + .5f * thick), c = a + s * (.26f + .9f * thick); Vector3 Low(float angle, float ring, float over) { float x = Cos(angle) * UnderDam.RoomWide * ring, z = RoomZ + Sin(angle) * UnderDam.RoomLong * ring; return new(x, (z > PoolZ + 1.1f ? Ground_(x, z) : F) + over, z); } if (RoomZ + Sin(c) * UnderDam.RoomLong < PoolZ + 1.2f) continue; Rib(m, [In_(.16f + .04f * s), Low(b, .97f, thick * .55f), Low((b + c) / 2, .90f, thick * .22f), Low(c, .86f, -.02f)], thick * .50f, thick * .12f, rib + 20 + s, 10); }
        }
        for (int i = 0; i < 26; i++) { float a = Dice(i, 25) * Tau, v = .42f + .36f * Dice(i, 26); var p = Dome(a, v); float l = .16f + .42f * Dice(i, 27), r = .006f + .014f * Dice(i, 29) * Dice(i, 30); fine.Tube(Root, [p + new Vector3(0, .04f, 0), p + new Vector3(.12f * (Dice(i, 31) - .5f), -l * .5f, .12f * (Dice(i, 32) - .5f)), p + new Vector3(.22f * (Dice(i, 33) - .5f), -l, .22f * (Dice(i, 34) - .5f))], t => r * (1.05f - .9f * t), new Vector3(.7f, .55f, .55f), 5); }
        for (int i = 0; i < 14; i++) { float a = Dice(i, 36) * Tau, v = .03f + .30f * Dice(i, 37); m.Stone(Looks.Field, Dome(a, v), new Vector3(.52f, .34f, .46f) * (.4f + Dice(i, 38)), i * 1.7f, .55f, new Vector3(.52f, .48f, .42f), 14); }
        for (int i = 0; i < 9; i++) { float a = i * 2.4f + .7f * Dice(i, 39), v = .12f + .34f * Dice(i, 40); var p = Dome(a, v); Caps(fine, p, new Vector3(0, p.Y, RoomZ) - p, 3 + (int)(3 * Dice(i, 41)), .20f, 40 + i, 2.3f); }
        // Four toes, from the pool to the bench and to the bed, and only from the pool.
        void Print(Vector2 at, Vector2 way, bool right) { way = Vector2.Normalize(way); var side = new Vector2(way.Y, -way.X); at += side * (right ? .075f : -.075f); for (int k = 0; k < 4; k++) { float q = (k - 1.5f) * .38f; var toe = at + way * (.062f * Cos(q)) + side * (.062f * Sin(q)); fine.Turned(Looks.Dark, new(toe.X, Ground_(toe.X, toe.Y) + .0025f, toe.Y), [new(0, .001f), new(.011f, .0008f), new(.013f, 0)], new Vector3(3), 9); } fine.Turned(Looks.Dark, new(at.X, Ground_(at.X, at.Y) + .0025f, at.Y), [new(0, .001f), new(.026f, .0008f), new(.030f, 0)], new Vector3(3), 14); }
        foreach (var (a, b) in ((Vector2, Vector2)[])[(new(.05f, 23.7f), new(.5f, 26.3f)), (new(-.1f, 23.7f), new(-1.0f, 26.2f)), (new(.3f, 23.8f), new(1.3f, 25.9f))]) { int n = (int)(Vector2.Distance(a, b) / .24f); for (int i = 0; i <= n; i++) Print(Vector2.Lerp(a, b, i / (float)n), b - a, i % 2 == 0); }
        // Every summer a reed was cut to the length of a foot. They stand in the wall beside each other, and one sees that they grow.
        for (int i = 0; i < 4; i++) { var p = new Vector3(-.42f + .085f * i, .98f, 28.62f); float l = .150f + .017f * i; fine.Bamboo(Looks.Bamboo, p, p + new Vector3(0, l, .02f), .0065f, new Vector3(.62f + .14f * i, .56f + .13f * i, .42f + .08f * i), 8); fine.Lash(New_, p + new Vector3(0, l * .94f, .018f), Vector3.UnitY, .0072f, .0016f, 3); }
        fine.Timber(Root, new(-.52f, .965f, 28.62f), new(-.05f, .975f, 28.60f), .05f, .022f, Vector3.UnitZ);
        // A crack in the roof, where a trunk stands above. Some of the day comes down here.
        m.Turned(Night, new(.75f, 2.17f, 26.7f), [new(0, .012f), new(.085f, .006f), new(.10f, .05f)], null, 18);
    }, 4.6f);

    /// <summary>What it has collected. Nothing in here is worth anything.</summary>
    private static readonly House Things_ = Piece("underdam-things", RoomMiddle, (m, fine) =>
    {
        // The bench: half a trunk on two stones, and it is the only thing here that is dry.
        var b = Turned(UnderDam.Bench); m.Log(Looks.Damp, b + new Vector3(-.52f, .20f, 0), b + new Vector3(.52f, .21f, .02f), .135f, .125f, default, new(.72f, .62f, .52f), .05f, 16); m.Timber(Looks.Rubbed, b + new Vector3(-.50f, .315f, 0), b + new Vector3(.50f, .322f, .02f), .20f, .018f, Vector3.UnitZ, new(.80f, .70f, .58f), .005f); foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Field, b + new Vector3(s * .34f, .05f, .01f), new(.28f, .24f, .34f), s, .6f, new(.6f, .58f, .5f), 14);
        // A bed of rushes for somebody small: laid straight, tied in three places, with a roll for the head.
        var r = Turned(UnderDam.Rushes); var turn = Matrix4x4.CreateRotationY(.18f); Vector3 On(float x, float y, float z) => r + Vector3.Transform(new Vector3(x, y, z), turn);
        for (int i = 0; i < 150; i++) { float x = (Dice(i, 50) - .5f) * .58f, y = .012f + .085f * Dice(i, 51) * (1 - Pow(Abs(x) / .30f, 4)), z = (Dice(i, 52) - .5f) * .16f; m.Stalk(Dice(i, 53) > .25f ? Rush : New_, On(x, y, -.55f + z), On(x + .03f * (Dice(i, 54) - .5f), y, .58f + z), .0125f, new Vector3(.75f + .5f * Dice(i, 55)), new(0, .006f * (Dice(i, 56) - .5f), 0)); }
        foreach (float z in (float[])[-.38f, .02f, .42f]) m.Cord(Looks.Straw, .006f, On(-.31f, .02f, z), On(-.15f, .105f, z), On(.15f, .105f, z), On(.31f, .02f, z));
        for (int i = 0; i < 34; i++) { float a = Dice(i, 57) * Tau, q = .062f * Sqrt(Dice(i, 58)); m.Stalk(Rush, On(-.22f, .155f + Sin(a) * q, .46f + Cos(a) * q), On(.22f, .155f + Sin(a) * q, .46f + Cos(a) * q), .0125f, new Vector3(.7f + .5f * Dice(i, 59))); } foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Straw, On(s * .14f, .155f, .46f), Vector3.TransformNormal(Vector3.UnitX, turn), .064f, .005f, 3);
        // On the board lie cucumbers.
        var o = Turned(UnderDam.Row); m.Timber(Looks.Rubbed, o + new Vector3(.02f, .05f, -.62f), o + new Vector3(0, .05f, .62f), .27f, .03f, Vector3.UnitX, new(.8f, .74f, .66f), .004f); foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Field, o + new Vector3(0, .01f, s * .42f), new(.24f, .07f, .16f), s * 2, .5f, new(.55f, .52f, .46f), 12);
        // A jar for the winter with a stone on its lid, three gourds that dry over the bed, and lotus leaves: it wears one when it rains.
        fine.Turned(Looks.Jar, new(1.22f, F - .02f, 27.72f), [new(0, 0), new(.15f, 0), new(.25f, .17f), new(.28f, .32f), new(.23f, .46f), new(.16f, .52f), new(.18f, .56f), new(.15f, .56f), new(0, .55f)], new(.95f, .62f, .38f), 22, null, .02f); fine.Turned(Looks.Rubbed, new(1.22f, F + .54f, 27.72f), [new(0, 0), new(.21f, 0), new(.21f, .025f), new(0, .025f)], new(.8f, .66f, .5f), 16); fine.Stone(Looks.Field, new(1.24f, F + .60f, 27.72f), new(.20f, .11f, .17f), 1, .7f, new(.62f, .62f, .68f), 12);
        for (int i = 0; i < 3; i++) { float big = 1 - .22f * i; var p = new Vector3(-1.52f + .20f * i, 1.36f - .13f * i, 27.55f + .06f * i); fine.Tube(Looks.Straw, [p, p + new Vector3(.02f, .3f, .03f), p + new Vector3(0, .75f, .05f)], _ => .006f, null, 5); fine.Turned(Rind, p - new Vector3(0, .33f * big, 0), [new(0, 0), new(.07f * big, .015f * big), new(.115f * big, .09f * big), new(.09f * big, .17f * big), new(.042f * big, .205f * big), new(.062f * big, .25f * big), new(.045f * big, .30f * big), new(.012f, .335f * big), new(0, .34f * big)], new Vector3(1 - .16f * i, 1 - .10f * i, 1), 16, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .10f * (i - 1))); }
        foreach (var (a, v, wide, tone) in ((float, float, float, Vector3)[])[(1.36f, .40f, .40f, new(.26f, .34f, .10f)), (1.57f, .50f, .28f, new(.46f, .30f, .09f)), (1.20f, .24f, .24f, new(.40f, .38f, .12f))])
        {
            var p = Dome(a, v); var to = Vector3.Normalize(new Vector3(0, .9f, RoomZ) - p); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); p += to * (.10f + wide * .25f);
            fine.Sheet(Leaf, (u, w) => { float b = u * Tau, r = w * wide * (1 + .07f * Sin(b * 5 + a * 9) - .16f * Max(0, Cos(b - 1.6f) - .93f) * 14 * w); return p + side * (Cos(b) * r) + up * (Sin(b) * r) + to * (wide * (.20f * w * w + .06f * w * Sin(b * 5 + a * 9))); }, 30, 6, to, (u, w) => new(u, w), (u, w) => new(tone * (Abs(u * 11 % 1 - .5f) > .42f || w < .12f ? 1.7f : .75f + .35f * w), 1));
        }
        // What the pond brings: a ladle without a handle, a net sinker, a top. The top has been used.
        fine.Turned(Looks.Clean, new(-1.15f, F + .055f, 25.35f), [new(0, -.055f), new(.006f, -.045f), new(.034f, -.005f), new(.036f, .008f), new(.008f, .014f), new(.006f, .045f), new(0, .048f)], new(.75f, .35f, .25f), 20, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.05f)); fine.Turned(Looks.Bamboo, new(1.35f, F + .02f, 27.25f), [new(0, .004f), new(.030f, 0), new(.034f, .06f), new(.031f, .06f), new(.028f, .006f), new(0, .008f)], new(.6f, .55f, .45f), 18);
    }, 3, true);

    /// <summary>Its lamp: a basket for eels, hung over the bench, and in it the fireflies of the pond. Whoever sews needs light. When it no longer sews, the basket is empty.</summary>
    private static readonly House Lamp = Eels("underdam-lamp", 22), Out = Eels("underdam-lamp-out", 0);
    private static House Eels(string id, int flies) => new(id, (m, fine, _) =>
    {
        static float Wide(float t) => .035f + .125f * Pow(Sin(PI * Min(1, .12f + t * .80f)), .8f); const int many = 9;
        for (int i = 0; i < many; i++) { float a = i * Tau / many; m.Tube(Looks.Bamboo, Bent(3, [.. Enumerable.Range(0, 6).Select(k => { float t = k / 5f, r = Wide(t); return new Vector3(Cos(a + .5f * t) * r, -.44f * t, Sin(a + .5f * t) * r); })]), _ => .0085f, new Vector3(.75f, .56f, .36f), 5); }
        foreach (float t in (float[])[0, .34f, .68f, 1]) m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 15).Select(k => new Vector3(Cos(k * Tau / 14) * Wide(t), -.44f * t, Sin(k * Tau / 14) * Wide(t)))], _ => .011f, new Vector3(.62f, .42f, .28f), 5);
        m.Tube(Looks.Straw, [new(0, 0, 0), new(.01f, .25f, 0), new(0, .75f, .02f)], _ => .008f, null, 5);
        for (int i = 0; i < flies; i++) { float t = .16f + .72f * Dice(i, 90), a = Dice(i, 91) * Tau, r = Wide(t) * .8f * Sqrt(Dice(i, 92)), s = .012f + .012f * Dice(i, 93); fine.Turned(Gold, new(Cos(a) * r, -.44f * t, Sin(a) * r), [new(0, -s), new(s * .8f, -s * .4f), new(s * .8f, s * .4f), new(0, s)], null, 7); }
    }, .8f) { Throws = false };
    private static readonly Vector3 LampAt = new(-.22f, 1.60f, 27.10f);
    /// <summary>The sandals: small ones, and three pieces of newer straw, each lighter than the last.</summary>
    internal static readonly House Sandals = new("underdam-sandals", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) Put(m, new(s * .052f, 0, 0), -PI / 2 + .05f * s, q => { Sandal(q, .145f); for (int i = 0; i < 3; i++) { float x = .072f + .0165f * i; int k = i; q.Sheet(i == 0 ? Looks.Straw : New_, (u, v) => { float z = (v * 2 - 1) * (.0275f - .002f * k - .0035f * u); return new(x + (u - .06f) * .019f, .012f + .003f * Sin(v * 40 + k) + .002f * Sin(u * PI), z); }, 6, 24, Vector3.UnitY, (u, v) => new(v * .06f, u * .02f), (_, _) => new(new Vector3(.70f + .20f * k, .62f + .20f * k, .46f + .18f * k), 1)); for (int j = 0; j < 7; j++) { float z = (j - 3) * .0074f; q.Tube(New_, [new(x - .006f, .015f, z), new(x, .019f, z + .001f), new(x + .006f, .015f, z)], _ => .0011f, null, 5); } } });
    }, .25f) { Casts = 0 };
    private static readonly House Cucumber_ = new("underdam-cucumber", (m, _, _) =>
    {
        Vector3 On(float t, float a, float more = 0) => new Vector3(.030f * Sin(t * PI), 0, (t - .5f) * .23f) + new Vector3(Cos(a), Sin(a), 0) * (.023f * Pow(Sin(PI * (.03f + .94f * t)), .45f) * (.86f + .22f * t) + more);
        m.Sheet(Leaf, (u, v) => On(u, v * Tau), 12, 10, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.07f, .20f, .04f), new(.42f, .56f, .14f), Max(S(.62f, 1, u), ((int)(v * 10) % 2) * S(.2f, .5f, u) * .55f)), 1), (u, v, n) => Vector3.Dot(n, new Vector3(Cos(v * Tau), Sin(v * Tau), 0)) < 0 ? -n : n);
        m.Tube(Leaf, [On(.02f, 0, -.02f), On(0, 0, -.02f) + new Vector3(.004f, .004f, -.022f)], _ => .005f, new Vector3(.34f, .36f, .16f), 5);
    }, .25f) { Throws = false };

    // ---------------------------------------------------------------- from outside

    /// <summary>The hole in the bank: stones that have been set round it by hand, foxfire between them, and black.</summary>
    private static readonly House Hole = Piece("underdam-hole", HoleMiddle, (m, fine) =>
    {
        var c = new Vector3(0, -1.05f, UnderDam.Mouth_); for (int i = 0; i < 15; i++) { float a = i * Tau / 15 + .08f * Dice(i, 60), r = .70f + .06f * Dice(i, 61); m.Stone(Looks.Field, c + new Vector3(Cos(a) * r, Sin(a) * r * .95f, .14f + .10f * Dice(i, 62)), new Vector3(.42f, .34f, .62f) * (.8f + .4f * Dice(i, 63)), a, .6f, new Vector3(.36f, .38f, .29f) * (.8f + .4f * Dice(i, 64)), 16); if (i % 3 != 1) Caps(fine, c + new Vector3(Cos(a) * .60f, Sin(a) * .57f, -.12f), new Vector3(-Cos(a) * .5f, .1f - Sin(a) * .4f, -1), 6, .10f, 80 + i); }
        m.Sheet(Night, (u, v) => { float a = u * Tau; return c + new Vector3(Cos(a) * v * .78f, Sin(a) * v * .76f, .02f); }, 28, 3, -Vector3.UnitZ, (_, _) => default);
    }, 1.6f);

    public static IEnumerable<Action> Parts() { foreach (var h in new[] { Hole, Tunnel, Room, Things_, Lamp, Out, Sandals, Cucumber_ }) yield return () => { while (h.Ahead()) { } }; yield return () => { Surface(true); Surface(false); }; yield return () => _ = Pond_; yield return () => { _ = Earthen; for (int i = 0; i < 9; i++) Haze(i); }; }

    public static void Outside(Canvas canvas, ProjectGame w)
    {
        if (UnderDam.Within(canvas.Eye)) return; float far = Vector3.Distance(canvas.Eye, MillPond.Middle); if (UnderDam.End(w) != "" && far < 45)
        {
            Stands(Hole, canvas, HoleMiddle); var at = UnderDam.At(UnderDam.Mouth_ - .35f, 0, -.75f); canvas.Lights.Add(LocalLight.Point(at, new Vector3(.30f, 1, .42f) * .035f, 2.6f) with { Scatter = .4f });
            // One that is bitten turns above the hole. It has not drifted there.
            float t = canvas.Time; Cucumber_.Draw(canvas, Matrix4x4.CreateRotationZ(PI / 2 + .1f * Sin(t * .7f)) * Matrix4x4.CreateRotationY(.12f * t) * Matrix4x4.CreateTranslation(UnderDam.At(UnderDam.Mouth_ - .5f + .12f * Sin(t * .21f), .15f * Cos(t * .17f), .012f + .006f * Sin(t * 1.3f))), RenderPass.Color, true);
        }
        if (w.Fact("under.at") == "door" && !UnderDam.Of(w).Lifted && canvas.Sees(UnderDam.Step, 1, 50)) Sandals.Draw(canvas, Matrix4x4.CreateRotationY(Homestead.Mill.Turn + PI) * Matrix4x4.CreateTranslation(UnderDam.Step + new Vector3(0, .004f, 0)));
        if (w.Fact("under.end") == "stone" && canvas.Sees(MillHouse.Stone, 1, 50)) Sandals.Draw(canvas, Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(MillHouse.Stone + UnderDam.OnStone));
        if (UnderDam.Of(w).Lifted && MillHouse.Of(w) is { It: { } it, Miller: var _ } && it.Goal == null | w.Fact("under.end") == "fetched") Held(canvas, it);
        else if (UnderDam.Of(w).Lifted && MillHouse.Of(w) is { Miller: not null, It: null }) Sandals.Draw(canvas, Matrix4x4.CreateTranslation(0, -.03f, .10f) * People.Held("miller"), RenderPass.Color, true);
        if (w.Fact("under.end") == "kept" && canvas.Sees(MillHouse.On(-5.0f, 1.1f), 1, 14)) Sandals.Draw(canvas, Matrix4x4.CreateRotationY(Homestead.Mill.Turn + 1.2f) * Matrix4x4.CreateTranslation(MillHouse.On(-5.0f, 1.1f, .005f)));
    }
    /// <summary>In both hands of the one who sews them.</summary>
    private static void Held(Canvas canvas, Neighbour it)
    {
        var j = KappaJoints.Between(it.Motion.Before, it.Motion.Now, canvas.Blend); var x = new Vector3(-it.Ahead.Z, 0, it.Ahead.X); var z = -it.Ahead; var at = (j.LeftArm.D + j.RightArm.D) / 2 + new Vector3(0, .008f, 0); Sandals.Draw(canvas, Matrix4x4.CreateRotationX(-.45f) * new Matrix4x4(x.X, 0, x.Z, 0, 0, 1, 0, 0, z.X, 0, z.Z, 0, at.X, at.Y, at.Z, 1), RenderPass.Color, true);
    }

    // ---------------------------------------------------------------- from inside

    /// <summary>How much of the day comes through the crack.</summary>
    private static float Day(ProjectGame w) => S(5, 7.5f, w.Hour) * (1 - S(16.5f, 18.6f, w.Hour));
    public static void Inside(Canvas canvas, ProjectGame w)
    {
        // What the houses have left in the picture before belongs to them.
        canvas.Scene.LiveLight = null; Shades.Indoors = false; canvas.Scene.LiveReflections.Clear(); canvas.Scene.LocalShadowSize = 512;
        canvas.Scene.Batches.Clear(); var n = UnderDam.Of(w); var place = UnderDam.Place; Stands(Tunnel, canvas, WayMiddle); Stands(Room, canvas, RoomMiddle); Stands(Things_, canvas, RoomMiddle); float t = canvas.Time;
        canvas.Scene.Batches.Add(new(Surface(true), [new(Matrix4x4.CreateTranslation(0, .004f * Sin(t * 1.1f), PoolZ) * place, Vector4.One)]) { Passes = RenderPass.Color, Id = "underdam-water" }); canvas.Scene.Batches.Add(new(Surface(false), [new(Matrix4x4.CreateRotationY(.10f * Sin(t * .31f)) * Matrix4x4.CreateScale(1 + .035f * Sin(t * .9f), 1, 1 - .030f * Sin(t * 1.1f)) * Matrix4x4.CreateTranslation(0, -.003f, PoolZ) * place, Vector4.One)]) { Passes = RenderPass.Color, Id = "underdam-water-below" });
        canvas.Scene.Batches.Add(new(Earthen, [new(Matrix4x4.CreateTranslation(canvas.Eye), Vector4.One)]) { Passes = RenderPass.Color, Id = "underdam-black" });
        // Behind one stands the light of the pond, and it gets smaller.
        if (canvas.Eye.Y < MillPond.Level && UnderDam.In(canvas.Eye).X < 15)
        {
            float noon = Day(w); canvas.Scene.Batches.Add(new(Haze((int)MathF.Round(8 * noon)), [new(place, Vector4.One)]) { Passes = RenderPass.Color, Id = "underdam-haze" }); canvas.Scene.Batches.Add(new(Pond_, [new(place, Vector4.One)]) { Passes = RenderPass.Color, Id = "underdam-pond" }); Stands(Hole, canvas, HoleMiddle); Blade.PondBed.Draw(canvas, w);
            canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(.3f, -.35f, 3.6f), place), new Vector3(.80f, 1, .62f) * (.02f + .55f * noon), 7) with { Falloff = 1.1f }); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(-.8f, -.45f, .2f), place), new Vector3(.55f, 1, .60f) * (.01f + .30f * noon), 6) with { Falloff = 1.1f });
        }
        bool lives = UnderDam.End(w) is "settled" or "free" or "given"; for (int i = 0; i < 9; i++) { var o = Turned(UnderDam.Row) + new Vector3(.02f * (Dice(i, 70) - .5f), .080f, -.52f + .13f * i); Cucumber_.Draw(canvas, (lives ? Matrix4x4.Identity : Matrix4x4.CreateScale(1, .62f, .85f)) * Matrix4x4.CreateRotationY((i % 2 == 0 ? PI / 2 : -PI / 2) + .16f * (Dice(i, 71) - .5f)) * Matrix4x4.CreateTranslation(o) * place, RenderPass.Color, false, i); }
        if (UnderDam.Lie(w) && !(n.It is { Act: "sews" } && UnderDam.Lie(w))) Sandals.Draw(canvas, Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(Turned(UnderDam.Bench) + new Vector3(.02f, .334f, 0)) * place);
        if (n.It is { } it) { KappaPicture.Of(it.Motion).Draw(canvas, it.Motion, it.Age, 0); if (it.Act == "sews" && UnderDam.Lie(w)) Held(canvas, it); }
        if (n.Dry && UnderDam.Hers(w))
        {
            var feet = UnderDam.At(UnderDam.Beside.X, UnderDam.Beside.Z, F); var toward = Vector3.Normalize(Exact.Flat(UnderDam.At(UnderDam.Bench.X, UnderDam.Bench.Z, F) - feet)); bool says = w.VoiceTicks > 0 && UnderDam.Mouth(w, w.Voice) is { } from && Vector3.Distance(from, feet) < 1; if (!says) _says = null; else if (_says != w.Voice) (_says, _began) = (w.Voice, t);
            People.Draw(canvas, new("suzu", feet, toward, n.Stands < 480 ? w.Hunter.Eyes : null, true, _says, t - _began));
        }
        // Foxfire gives as much light as a moon that is behind clouds. By day a finger of sky comes through the roof.
        float breath = 1 + .06f * Sin(t * .6f); var pale = new Vector3(.16f, .86f, 1) * breath; float glow = .85f + .10f * Sin(t * 1.3f) + .05f * Sin(t * 2.9f + 1); (lives ? Lamp : Out).Draw(canvas, Matrix4x4.CreateRotationY(.3f * Sin(t * .23f)) * Matrix4x4.CreateRotationZ(.03f * Sin(t * .8f)) * Matrix4x4.CreateTranslation(LampAt) * place);
        if (lives) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(LampAt - new Vector3(0, .24f, 0), place), new Vector3(1, .63f, .27f) * (.50f * glow), 5.5f, true) with { Falloff = 1.15f, Scatter = .5f }); bool below = canvas.Eye.Y < MillPond.Level;
        if (below) for (int i = 1; i < 9; i++) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(Mid(i / 9f + .03f) + new Vector3(i % 2 == 0 ? .3f : -.3f, .15f, 0), place), pale * (.026f + .006f * i), 3) with { Falloff = 1.6f }); if (below) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(.4f, -.45f, PoolZ + .1f), place), pale * .075f, 3.2f) with { Falloff = 1.5f }); if (below) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(-.3f, -1.25f, PoolZ + .2f), place), pale * .05f, 2.6f) with { Falloff = 1.5f });
        foreach (var (x, y, z, much) in ((float, float, float, float)[])[(-1.55f, .95f, 27.2f, .11f), (1.6f, .85f, 26.9f, .09f), (-1.3f, .8f, 24.6f, .08f), (1.1f, .6f, 23.6f, .10f), (-.6f, .55f, 22.0f, .07f)]) canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(x, y, z), place), pale * (much * 2.6f), 4.5f) with { Falloff = 1.3f, Scatter = .3f });
        float day = Day(w); var sky = Vector3.Lerp(new Vector3(.45f, .62f, 1) * .10f, new Vector3(1, .93f, .80f) * 2.2f, day); var hole = Vector3.Transform(new Vector3(.75f, 1.98f, 26.7f), place); canvas.Lights.Add(LocalLight.Spot(hole, sky, 5, Vector3.Normalize(Vector3.TransformNormal(new Vector3(-.18f, -1, .12f), place)), .10f, .34f, true) with { Scatter = 1.2f }); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(.5f, .75f, 26.9f), place), sky * .07f, 4) with { Falloff = 1.3f });
    }
    private static string? _says; private static float _began;
    /// <summary>There is no sun in here, no sky and no wind.</summary>
    public static void Dark(Canvas canvas, ProjectGame w)
    {
        var scene = canvas.Scene; bool below = canvas.Eye.Y < MillPond.Level; scene.SunShadows = null; scene.Weather = null; scene.SunLight = default; if (scene.Environment is { } sky) scene.Environment = sky with { Intensity = .0004f, Reflections = 1 };
        scene.Atmosphere = scene.Atmosphere is { } air ? air with { SunIntensity = default, Ambient = air.Ambient * .02f, Clouds = null, Mist = null } : null; scene.HdrExposure = below ? 3.1f : 4.2f - .75f * Day(w);
    }
    private static readonly Mesh?[] Water_ = new Mesh?[2];
    private static Mesh Surface(bool above) => Water_[above ? 0 : 1] ??= new Func<Mesh>(() => { var m = new Maker(); m.Sheet(above ? Pool : Window, (u, v) => { float a = u * Tau, r = v * 1.0f; return new(Cos(a) * r, 0, Sin(a) * r); }, 96, 44, above ? Vector3.UnitY : -Vector3.UnitY, (_, _) => default, (u, v) => above ? Deep(Cos(u * Tau) * v, Sin(u * Tau) * v) : Ripple(Cos(u * Tau) * v, Sin(u * Tau) * v)); return m.Done(false, false)[0]; })();
    /// <summary>The pool from below: a round window in which the lights of the room swim, and round it only the black of the water.</summary>
    private static Vector4 Ripple(float x, float z)
    {
        float far = Sqrt(x * x + z * z), a = Maker.Wave(x * 5, z * 5, 661), b = Maker.Wave(x * 9 + a, z * 9 - a, 662), line = Pow(Max(0, 1 - Abs(a + .5f * b) * 1.7f), 5), window = S(.95f, .45f, far + .10f * a), warm = S(.55f, .05f, Sqrt((x - .15f) * (x - .15f) + (z - .30f) * (z - .30f)) + .16f * b);
        var c = new Vector3(.05f, .10f, .06f) * (.25f + .75f * window) + new Vector3(.40f, .80f, .50f) * line * (.15f + .85f * window) + new Vector3(.75f, .60f, .34f) * warm * (.5f + .5f * b + .8f * line); return new(Vector3.Clamp(c, Vector3.Zero, Vector3.One), 1);
    }
    /// <summary>The same from above: black, and in the black the light that grows on the walls of the shaft.</summary>
    private static Vector4 Deep(float x, float z)
    {
        float far = Sqrt(x * x + z * z), a = Maker.Wave(x * 4, z * 4, 663), line = Pow(Max(0, 1 - Abs(a + .5f * Maker.Wave(x * 9 - a, z * 9 + a, 664)) * 1.8f), 4), ring = Exp(-(far - .62f) * (far - .62f) * 40) * (.5f + .5f * Maker.Wave(x * 3, z * 3, 665)); return new(new Vector3(.006f, .012f, .008f) + new Vector3(.05f, .15f, .08f) * ring + new Vector3(.04f, .10f, .06f) * line * (.3f + ring), 1);
    }
    private static readonly Mesh?[] Haze_ = new Mesh?[9];
    /// <summary>Where the water of the pond ends for the eyes, in nine steps from night to noon.</summary>
    private static Mesh Haze(int step) => Haze_[step] ??= new Func<Mesh>(() => { var m = new Maker(); m.Sheet(new("ash", default) { Plain = new(new(0, 0, 0, 1), 0, 1, new Vector3(.0010f, .0028f, .0012f) * (.04f + 1.2f * step / 8)) }, (u, v) => new(u * 14 - 7, v * 6 - 4, -2.5f), 2, 2, Vector3.UnitZ, (_, _) => default); return m.Done(false, false)[0]; })();
    /// <summary>The bed of the pond before the hole and the surface above it, for somebody who looks back. In the distance both go over into the haze.</summary>
    private static Mesh Pond_ => field ??= new Func<Mesh>(() =>
    {
        var m = new Maker(); float Far_(float z) => S(5.5f, -1.5f, z);
        m.Sheet(Window, (u, v) => { float x = u * 9 - 4.5f, z = 5.95f - v * 8.4f; var p = UnderDam.At(z, x, 0); return new(x, Min(-.10f, Ground.Height(p.X, p.Z) - MillPond.Level), z); }, 60, 60, Vector3.UnitY, (_, _) => default, (u, v) => { float x = u * 9 - 4.5f, z = 5.95f - v * 8.4f, line = Pow(Max(0, 1 - Abs(Maker.Wave(x * 1.6f, z * 1.6f, 671)) * 2.2f), 3); return new(Vector3.Lerp(new Vector3(.34f, .30f, .13f) * (.45f + .8f * line) * (.8f + .4f * Maker.Wave(x * 6, z * 6, 672)), new(.03f, .09f, .04f), Far_(z)), 1); });
        m.Sheet(Window, (u, v) => new(u * 9 - 4.5f, -.03f, 5.6f - v * 8), 90, 80, -Vector3.UnitY, (_, _) => default, (u, v) => { float x = u * 9 - 4.5f, z = 5.6f - v * 8, a = Maker.Wave(x * 1.3f, z * 1.9f, 673), line = Pow(Max(0, 1 - Abs(a + .5f * Maker.Wave(x * 3.1f, z * 4.2f, 674)) * 2), 3); return new(Vector3.Lerp(new Vector3(.06f, .17f, .10f) + new Vector3(.30f, .55f, .36f) * line, new(.03f, .09f, .04f), Far_(z)), 1); });
        return m.Done(false, false)[0];
    })();
    /// <summary>Behind everything there is earth, and earth in the dark is black.</summary>
    private static Mesh Earthen => field ??= new Func<Mesh>(() => { var m = new Maker(); foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ }) { var a = Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY; var b = Vector3.Cross(n, a); m.Sheet(Night, (u, v) => (-n + a * (u * 2 - 1) + b * (v * 2 - 1)) * 40, 2, 2, n, (_, _) => default); } return m.Done(false, false)[0]; })();
}
