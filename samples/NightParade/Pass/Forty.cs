using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The army that came half a day too late. Forty men froze as they marched, two and two on both sides of the road, against the wind. Somebody has tied a red thread
/// to each of them. One has turned round and looks back to the red forest. And beside the first row stands one more, who has no thread.
/// </summary>
internal static class Forty
{
    internal readonly record struct Man(Vector3 Feet, Vector3 Ahead);
    private const int Rows = 10; private const float Step = 1.95f; public const int Turned = 27;
    /// <summary>The wind comes from where they were going, a little from their right.</summary>
    private static readonly Vector3 Wind = Vector3.Normalize(new(-.90f, 0, -.44f));
    private static float Fract(float x) => x - Floor(x); private static float Smooth(float a, float b, float x) => Snow.Smooth(a, b, x);
    private static float Dice(int i, uint s = 0) => Maker.Dice(i, 1500 + s);

    private static readonly Curve Road = Curve.Through([.. Isle.Beds.MinBy(b => b.Min(p => Vector2.DistanceSquared(new(p.X, p.Z), Middle2)))!.Where(p => Vector2.Distance(new(p.X, p.Z), Middle2) < 60).Select(p => p with { Y = 0 }).OrderByDescending(p => p.X)]);
    private static Vector2 Middle2 => new(Isle.Of("snowmen").At.X, Isle.Of("snowmen").At.Z);
    private static readonly float Heart = Enumerable.Range(0, (int)Road.Length).MinBy(s => Vector2.DistanceSquared(new(Road.At(s).Position.X, Road.At(s).Position.Z), Middle2));
    private static (Vector3 At, Vector3 Way) On(float s, float side)
    {
        var a = Road.At(Heart + s - .5f).Position; var b = Road.At(Heart + s + .5f).Position; var way = Vector3.Normalize(new(b.X - a.X, 0, b.Z - a.Z)); return (Ground.On((a + b) / 2 + new Vector3(-way.Z, 0, way.X) * side), way);
    }
    /// <summary>All forty, row by row from the last to the first: outer left, inner left, inner right, outer right.</summary>
    public static readonly Man[] Men = [.. Enumerable.Range(0, Rows * 4).Select(i =>
    {
        int row = i / 4, file = i % 4; float side = file switch { 0 => -3.75f, 1 => -2.45f, 2 => 2.45f, _ => 3.75f }; var (at, way) = On((row - (Rows - 1) / 2f) * Step + .55f * (Dice(i) - .5f), side + .40f * (Dice(i, 1) - .5f));
        float off = i == Turned ? PI - .35f : .30f * (Dice(i, 2) - .5f); return new Man(at, Vector3.TransformNormal(way, Matrix4x4.CreateRotationY(off)));
    })];
    /// <summary>The one who is new. He stands a step before the first row, nearer to the road than the others.</summary>
    public static readonly Man New = On((Rows - 1) / 2f * Step + 2.3f, 1.95f) is var (at, way) ? new(at, Vector3.TransformNormal(way, Matrix4x4.CreateRotationY(.40f))) : default;
    private static readonly Vector2[] Spots = [.. Men.Append(New).Select(m => new Vector2(m.Feet.X, m.Feet.Z))];
    /// <summary>Whether something that grows there would come through one of them.</summary>
    public static bool Stands(float x, float z, float round) { if (x < -1076 || x > -1044 || z < -452 || z > -426) return false; foreach (var p in Spots) if (Vector2.DistanceSquared(p, new(x, z)) < round * round) return true; return false; }
    private static readonly Matrix4x4 His = Matrix4x4.CreateRotationY(Atan2(New.Ahead.X, New.Ahead.Z)) * Matrix4x4.CreateTranslation(New.Feet);
    /// <summary>Where a hand touches his hat.</summary>
    public static Vector3 Hat => Vector3.Transform(new(0, 1.60f, .10f), His);
    /// <summary>Whether somebody has wiped the snow from his hat.</summary>
    public static bool Off(ProjectGame w) => w.Fact("forty.off") != "";

    // ---------------------------------------------------------------- how they are made

    private enum Carries { Spear, Shoulder, Nothing, Pack, Flag, Kneels }
    private static Carries What(int i) => i switch { 38 or 17 => Carries.Flag, 6 or 21 => Carries.Kneels, 3 or 12 or 25 => Carries.Pack, Turned => Carries.Nothing, _ => Dice(i, 3) switch { < .42f => Carries.Spear, < .66f => Carries.Shoulder, _ => Carries.Nothing } };
    private static float Tall(int i) => .97f + .11f * Dice(i, 4); private static float Lean(int i) => i == Turned ? -.03f : .07f + .13f * Dice(i, 5); private static float Down(int i) => What(i) == Carries.Kneels ? .43f : .06f;

    /// <summary>Straw over the shoulders in three rows. Every bundle ends where it wants.</summary>
    private static void Cape(Maker m, Maker fine, int seed, float open)
    {
        // Single stalks have worked loose, and stick out where rows end.
        for (int i = 0; i < 150; i++)
        {
            int tier = i % 3, k = seed * 400 + i; float a = (Dice(k, 30) - .5f) * (Tau - open) + PI, t = i < 105 ? .62f + .25f * Dice(k, 31) : .1f + .5f * Dice(k, 31), end = .34f + .05f * tier, r0 = .150f + .075f * tier, r1 = .262f + .030f * tier, slant = .16f * (Dice(k, 32) - .5f);
            Vector3 P(float v, float a, float more) { float r = float.Lerp(r0, r1, Pow(Min(v, 1), tier == 0 ? .5f : .8f)) * 1.035f + more; return new(Sin(a) * r * 1.16f, 1.31f - .20f * tier - end * v + .03f * Cos(a), Cos(a) * r * .88f); }
            fine.Stalk(Looks.Straw, P(t, a, .002f), P(t + .24f + .22f * Dice(k, 33), a + slant, .012f + .035f * Pow(Dice(k, 34), 2)), .0030f, new Vector3(1.5f, 1.42f, 1.2f) * (.55f + .75f * Dice(k, 35)));
        }
        for (int tier = 0; tier < 3; tier++)
        {
            float top = 1.31f - .20f * tier, long_ = .34f + .05f * tier, r0 = .150f + .075f * tier, r1 = .262f + .030f * tier; int k = tier * 100 + seed * 400;
            m.Sheet(Looks.Straw, (u, v) =>
            {
                float a = (u - .5f) * (Tau - open) + PI, rag = .75f + .45f * Dice((int)(u * 57.9f) + k, 6), rib = 1 + .035f * Sin(u * 58 * PI) + .03f * Maker.Wave(u * 9, v * 2, (uint)k); float r = float.Lerp(r0, r1, Pow(v, tier == 0 ? .5f : .8f)) * rib;
                return new(Sin(a) * r * 1.16f, top - long_ * v * rag + .03f * Cos(a), Cos(a) * r * .88f);
            }, 116, 5, Vector3.UnitY, (u, v) => new(v * long_ * 2.2f, u * 5.1f), (u, v) => new(Vector3.Lerp(new(1.12f, 1.10f, 1.02f), new(1.30f, 1.36f, 1.44f), .75f * Pow(v, 2) * Dice((int)(u * 57.9f) + k, 18)) * (.60f + .55f * Dice((int)(u * 57.9f) + k, 7)) * (1.05f - .35f * v) * (.8f + .3f * Dice(seed, 8)), 1), (u, v, n) => { float a = (u - .5f) * (Tau - open) + PI; var o = new Vector3(Sin(a), .3f, Cos(a)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        }
    }
    private static readonly Look[] Cloths = [Looks.Indigo, Looks.Hemp, Looks.Quilt, Looks.Indigo];
    private static void Mitten(Maker m, Look cloth, Vector3 from, Vector3 elbow, Vector3 hand) { var arm = Curve.Through([from, Vector3.Lerp(from, elbow, .75f), Vector3.Lerp(elbow, hand, .25f), hand]); m.Tube(cloth, [.. Enumerable.Range(0, 9).Select(i => arm.At(arm.Length * i / 8f).Position)], t => .062f - .020f * t, new Vector3(.8f), 9); m.Stone(Looks.Hemp, hand, new(.085f, .095f, .10f), 1, .2f, new(.45f, .40f, .34f), 12); }

    internal static void One(Maker m, Maker fine, int i, bool head = true)
    {
        var what = i < 0 ? Carries.Nothing : What(i); int seed = i < 0 ? 77 : i; var cloth = Cloths[(int)(Dice(seed, 9) * 3.99f)]; bool kneels = what == Carries.Kneels; float stride = .10f + .14f * Dice(seed, 10); int first = Dice(seed, 11) < .5f ? -1 : 1;
        // Legs, wound with cloth up to the knee, and boots of straw.
        foreach (int s in (int[])[-1, 1])
        {
            float z = s == first ? stride : -stride; Vector3 hip = new(s * .09f, .80f, 0), knee = kneels && s != first ? new(s * .12f, .46f, .10f) : new(s * .10f, .47f, z * .5f + .05f), foot = kneels && s != first ? new(s * .12f, .44f, -.32f) : new(s * .11f, .06f, z);
            m.Tube(cloth, [hip, Vector3.Lerp(hip, knee, .5f) + new Vector3(0, 0, .02f), knee], t => .105f - .030f * t, new Vector3(.7f), 10); m.Tube(Looks.Hemp, [knee, Vector3.Lerp(knee, foot, .4f) - new Vector3(0, 0, .02f), foot], t => .070f - .016f * t + .004f * Sin(t * 55), new Vector3(.55f, .50f, .44f), 10); m.Stone(Looks.Straw, foot + new Vector3(0, .01f, .05f), new(.13f, .13f, .28f), 0, .25f, new(.7f, .62f, .48f), 14);
        }
        // The coat, as far as one sees it under the straw, and the neck cloth up to the eyes.
        m.Sheet(cloth, (u, v) => { float a = u * Tau, r = float.Lerp(.17f, .235f, v) * (1 + .05f * Sin(a * 7 + seed) * v); return new(Sin(a) * r * 1.05f, 1.22f - (.62f + .05f * Maker.Wave(u * 5, seed, 1520)) * v, Cos(a) * r * .85f); }, 36, 8, Vector3.UnitY, (u, v) => new(u * 1.4f, v * .7f), (_, v) => new(new Vector3(.75f) * (1 - .25f * v), 1), (u, v, n) => { var o = new Vector3(Sin(u * Tau), 0, Cos(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        Cape(m, fine, seed, what == Carries.Nothing ? .35f : .95f);
        if (head)
        {
            m.Turned(cloth, new(0, 1.225f, .01f), [new(.02f, 0), new(.150f, .005f), new(.148f, .05f), new(.118f, .09f), new(.112f, .13f), new(.122f, .18f), new(.120f, .25f), new(.085f, .31f), new(0, .335f)], new(.62f, .58f, .52f), 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .10f), .008f);
            m.Stone(Looks.Dark, new(0, 1.440f, .108f), new(.135f, .045f, .035f), 0, .2f, null, 12); foreach (int s in (int[])[-1, 1]) fine.Sheet(cloth, (u, v) => new(s * (.02f + .03f * u) + .05f * v * s, 1.34f - .20f * v, .115f + .02f * v), 4, 6, Vector3.UnitZ, (u, v) => new(u * .05f, v * .2f), (_, _) => new(.6f, .55f, .5f, 1));
        }
        else m.Turned(cloth, new(0, 1.225f, .0f), [new(.02f, 0), new(.150f, .005f), new(.150f, .045f), new(.128f, .080f), new(.114f, .110f), new(.092f, .120f), new(.060f, .100f), new(.02f, .08f)], new(.62f, .58f, .52f), 22, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .10f), .010f);
        float tilt = i < 0 ? -.13f : i == Turned ? .05f : .20f + .22f * Dice(seed, 12); if (i != 14) { var was = m.At; m.At = Matrix4x4.CreateScale(1.12f) * Matrix4x4.CreateRotationX(-PI / 2 + tilt) * Matrix4x4.CreateRotationZ(.14f * (Dice(seed, 13) - .5f)) * Matrix4x4.CreateTranslation(0, 1.485f, .035f) * was; Things.Hat(m); m.At = was; }
        foreach (int s in (int[])[-1, 1]) fine.Cord(Looks.Rope, .0035f, new Vector3(s * .11f, 1.51f, .03f), new Vector3(s * .095f, 1.38f, .07f), new Vector3(0, 1.265f, .115f));
        switch (what)
        {
            case Carries.Spear or Carries.Kneels: Mitten(m, cloth, new(.17f, 1.21f, .02f), new(.27f, .98f, .13f), new(.20f, 1.10f, .36f)); m.Log(Looks.Pillar, new(.22f, .0f, .37f), new(.20f, 2.75f, .33f), .017f, .014f, new(.02f, 0, 0), new(.7f, .6f, .5f), .02f, 8); Blade(m, new(.20f, 2.75f, .33f), new(0, 1, 0)); break;
            case Carries.Shoulder: Mitten(m, cloth, new(.17f, 1.21f, .02f), new(.26f, .97f, .10f), new(.17f, 1.14f, .27f)); Vector3 a = new(.18f, .78f, .72f), b = new(.13f, 2.28f, -1.35f); m.Log(Looks.Pillar, a, b, .017f, .014f, new(0, -.03f, 0), new(.7f, .6f, .5f), .02f, 8); Blade(m, b, Vector3.Normalize(b - a)); break;
            case Carries.Flag:
                m.Log(Looks.Bamboo, new(.05f, .85f, -.24f), new(.05f, 3.35f, -.30f), .018f, .013f, default, null, .02f, 8); m.Log(Looks.Bamboo, new(.05f, 3.28f, -.30f), new(.50f, 3.30f, -.30f), .009f, .008f, default, null, .02f, 6);
                // It froze in the wind, and then the wind tore at it for years.
                m.Sheet(Looks.Linen, (u, v) => new(.07f + .42f * u + .05f * Sin(v * 7 + u * 2) * v, 3.27f - 1.55f * v * (1 - .25f * Dice((int)(u * 9.9f), 14)), -.30f + (.10f * Sin(v * 5) + .16f * v) * (.3f + u)), 20, 34, -Vector3.UnitZ, (u, v) => new(u * .42f, v * 1.5f), (u, v) => new(Abs(u - .5f) < .3f && Abs(v - .22f) < .085f && Vector2.Distance(new(u * .42f, v * 1.55f), new(.21f, .34f)) is < .115f and > .06f ? new(.10f, .11f, .16f) : new(.62f, .58f, .50f), 1), null, (u, v) => v > .45f && Maker.Wave(u * 5, v * 7, 1530) > .55f - .5f * (v - .45f)); break;
            case Carries.Pack: m.Box(Looks.Cedar, new(.42f, .52f, .24f), new Vector3(0, 1.10f, -.36f), new(.6f, .52f, .44f), .02f); m.Slab(Looks.Mat, new(0, 1.42f, -.36f), new(.52f, .17f, .28f), 0, new(.75f, .68f, .55f), 4); foreach (float y in (float[])[.95f, 1.24f]) m.Tube(Looks.Rope, [new(-.22f, y, -.23f), new(-.225f, y, -.49f), new(.225f, y, -.49f), new(.22f, y, -.23f)], _ => .008f, null, 6); break;
        }
        if (i == Turned) Mitten(m, cloth, new(-.17f, 1.21f, .02f), new(-.33f, 1.16f, .17f), new(-.25f, 1.43f, .34f));
        // Somebody comes by every winter with a red thread. The last one has none.
        if (i >= 0) { Vector3 knot = what is Carries.Spear or Carries.Kneels ? new(.21f, 1.30f, .375f) : new(.03f, 1.20f, .185f); fine.Lash(Looks.Red, knot, Vector3.UnitY, .021f, .006f, 3); foreach (int s in (int[])[-1, 1]) fine.Cord(Looks.Red, .0042f, knot + new Vector3(0, 0, .02f), knot + new Vector3(s * .03f + .05f, -.05f, .05f), knot + new Vector3(s * .025f + .10f, -.13f - .02f * s, .03f)); }
    }
    private static void Blade(Maker m, Vector3 at, Vector3 way) { m.Log(Looks.Iron, at - way * .10f, at + way * .02f, .019f, .016f, default, null, .01f, 8); m.Tube(Looks.Steel, [at, at + way * .05f, at + way * .15f, at + way * .21f], t => t < .3f ? .013f + .02f * t : .022f * (1 - t) + .001f, null, 4); }

    /// <summary>The snow on one man. The wind has laid it against the side that it came from, on whatever stood there.</summary>
    private static void Drifted(Snow snow, Vector3 at, Man man, int i, float fresh)
    {
        float tall = i < 0 ? 1.04f : Tall(i), down = i < 0 ? .03f : Down(i), lean = i < 0 ? .04f : Lean(i), from = Atan2(Wind.X, Wind.Z); int seed = i + 60; var ahead = man.Ahead; float turn = Atan2(ahead.X, ahead.Z);
        Vector3 Axis(float y) => at + new Vector3(0, (y - down) * tall, 0) + ahead * (Sin(lean) * y * tall); snow.At = Matrix4x4.Identity;
        // A crust over breast and shoulders, which is thickest where the wind hits, and comes to nothing at both sides.
        if (i >= 0) snow.Sheet(44, 26, (u, v) =>
        {
            float a = from + (u - .5f) * 3.3f, y = 1.36f - 1.05f * v, side = Cos((u - .5f) * PI), local = a - turn, rx = float.Lerp(.17f, .37f, Pow(v, .5f)), rz = rx * .82f, r = rx * rz / Sqrt(Pow(rz * Sin(local), 2) + Pow(rx * Cos(local), 2));
            float clots = Maker.Wave(u * 6 + seed, v * 5, 1540), knots = Maker.Wave(u * 17 + seed, v * 15, 1544), shelf = .045f * Pow(Fract(v * 3.1f + .12f * clots + .1f * seed), 2);
            float thick = fresh * side * (.070f + .042f * clots + .014f * knots + shelf) - .035f * (1 - side) - .055f * Smooth(.15f, .75f, Maker.Wave(u * 9 + seed * 3, v * 3.5f, 1545)) * (.4f + v) - .06f * Pow(v, 8) - (1 - fresh) * .10f; return Axis(y) + new Vector3(Sin(a), 0, Cos(a)) * (r + thick);
        }, (_, v) => new(.05f, 0, 0, 1 - .3f * v), null, p => Axis((p.Y - at.Y) / tall + down) with { Y = p.Y - .02f });
        // The hat carries a cushion that leans over the edge on the side without wind.
        if (i >= 0)
        {
            float tilt = i == Turned ? .05f : .20f + .22f * Dice(i, 12), deep = .055f + .075f * Dice(i, 15); var top = Axis(1.485f) + ahead * (.035f * tall); bool bare = i == 14;
            for (int s = 0; s < 2; s++) { int under = s; snow.Sheet(26, 8, (u, v) => { float a = u * Tau, r = (bare ? .115f : .285f) * v * tall, x = Sin(a) * r, z = Cos(a) * r, y = (bare ? .115f - .10f * v * v : .168f * (1 - Pow(v, 1.25f))) * tall - (Sin(a - turn + PI / 2) is var q ? Cos(a - turn) * r * Tan(tilt) : 0); float h = under == 1 ? -.004f : deep * Sqrt(Max(0, 1 - Pow(v, 5))) * (1 + .3f * Maker.Wave(x * 9 + seed, z * 9, 1541) + .10f * Maker.Wave(x * 27, z * 27 + seed, 1546)); return top + new Vector3(x, y + h, z) - Wind * (under == 0 ? .03f * v : 0); }, (_, _) => new(0, 0, 0, 1)); }
        }
        // And round the feet lies a drift, with a long tail behind.
        snow.Sheet(36, 14, (u, v) => { float a = u * Tau, tail = .5f + .5f * Cos(a - from - PI), r = v * (.40f + .62f * Pow(tail, 3) + .09f * Maker.Wave(Cos(a) * 2 + seed, Sin(a) * 2, 1542)) * (.6f + .4f * fresh); var p = at + new Vector3(Sin(a) * r, 0, Cos(a) * r); return p with { Y = at.Y + (Ground.Height(p.X + Center.X, p.Z + Center.Z) - Center.Y - at.Y) + (.24f * fresh + .05f) * Pow(Cos(v * PI / 2), 1.7f) * (1 + .2f * Maker.Wave(p.X * 3, p.Z * 3, 1543)) - .02f * v * v - .17f * Smooth(.80f, 1, v) }; }, (_, v) => new(0, 0, 0, .75f + .25f * v));
    }

    private static readonly Vector3 Center = Men.Aggregate(Vector3.Zero, (a, m) => a + m.Feet) / 40;
    private static readonly Lazy<(House All, House New, Mesh Snow, Mesh Hat)> Made = new(() =>
    {
        var snow = new Snow(); for (int i = 0; i < Men.Length; i++) Drifted(snow, Men[i].Feet - Center, Men[i], i, .65f + .5f * Dice(i, 16)); Drifted(snow, New.Feet - Center, New, -1, .22f);
        var cap = new Snow { At = Matrix4x4.CreateRotationY(Atan2(New.Ahead.X, New.Ahead.Z)) }; cap.Sheet(26, 9, (u, v) => { float a = u * Tau, r = .275f * v; return new(Sin(a) * r, 1.52f + .178f * (1 - Pow(v, 1.25f)) + Cos(a) * r * .05f + .038f * Sqrt(Max(0, 1 - Pow(v, 6))), .055f + Cos(a) * r); });
        var all = new House("yunomori-forty", (m, fine, _) => { for (int i = 0; i < Men.Length; i++) { int k = i; foreach (var (to, first) in ((Maker, bool)[])[(m, true)]) Put(m, Men[k].Feet - Center - new Vector3(0, Down(k) * Tall(k), 0), Atan2(Men[k].Ahead.X, Men[k].Ahead.Z), q => { var was = fine.At; fine.At = q.At; One(q, fine, k); fine.At = was; }, Lean(k), 0, Tall(k)); } }, 14) { Plain = 20, FineLayer = Shades.Fine };
        var last = new House("yunomori-forty-new", (m, fine, _) => { One(m, fine, -1, false); Frozen(fine); }, 1.5f); return (all, last, snow.Done(), cap.Done());
    });
    public static void Ahead() { while (Made.Value.All.Ahead() || Made.Value.New.Ahead()) { } Likeness.Faces("frozen"); }

    private static readonly Vector3 Lips = new(0, 1.378f, .125f);
    /// <summary>Clear ice fills his mouth to the teeth, and one thread of it has run over the lip.</summary>
    private static void Frozen(Maker m)
    {
        m.Stone(Snow.Ice, Lips + new Vector3(.001f, .007f, -.063f), new(.050f, .044f, .042f), 0, .15f, new(.10f, .10f, .10f), 16); m.Tube(Snow.Ice, [Lips + new Vector3(.010f, -.012f, -.052f), Lips + new Vector3(.012f, -.029f, -.034f), Lips + new Vector3(.011f, -.044f, -.028f), Lips + new Vector3(.010f, -.062f, -.027f), Lips + new Vector3(.009f, -.090f, -.026f)], t => .0068f * (1 - t) + .0012f, new(.15f, .15f, .15f), 8);
    }

    public static void Solids(Plan plan) { foreach (var man in Men.Append(New)) plan.Post(man.Feet, .30f, 1.7f); }

    private static Likeness? _face;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Center, 16, 170)) return; var (all, last, snow, cap) = Made.Value; all.Draw(canvas, Matrix4x4.CreateTranslation(Center)); last.Draw(canvas, His);
        canvas.Scene.Batches.Add(new(snow, [new(Matrix4x4.CreateTranslation(Center), Vector4.One)]) { StaticTransforms = true, Id = "yunomori-forty-snow", ShadowCascades = 0b0011, Layers = Shades.Fine });
        if (!Off(w)) canvas.Scene.Batches.Add(new(cap, [new(Matrix4x4.CreateTranslation(New.Feet), Vector4.One)]) { StaticTransforms = true, Id = "yunomori-forty-cap", ShadowCascades = 1, Layers = Shades.Fine });
        if (Vector3.Distance(canvas.Eye, New.Feet) > 30 || !Likeness.Here("frozen")) return;
        var face = _face ??= new("frozen"); face["jawOpen"] = .95f; face["eyeBlinkLeft"] = .28f; face["eyeBlinkRight"] = .34f; face["browInnerUp"] = .7f; face["mouthStretchLeft"] = .25f; face["mouthStretchRight"] = .25f; face.Gaze = new(.05f, -.16f); face.Turn = new(.05f, -.12f, .04f); face.Alone(canvas, Matrix4x4.CreateTranslation(0, .080f, 0) * His);
    }
}
