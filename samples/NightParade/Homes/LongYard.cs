using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>What stands around the yard of the monastery: the gate with the rack of fans, a low wall, the kitchen, the line with nine habits, and the ground that nine people sweep in one direction.</summary>
internal static class LongYard
{
    public const float Gate = 23, Side = 21, South = -9, KitchenF = .42f;
    private static float Dice(int k) => Maker.Dice(k, 2710);
    private static readonly Look Wood = new("cedar", new Wear(.5f, .4f, .12f) { Uneven = 1, Tint = new(.46f, .40f, .35f, .6f) }, .9f), Shade = new("cedar", new Wear(.5f, .1f) { Tint = new(.27f, .23f, .20f, .6f) }), Bark = new("cedar", new Wear(.5f, .1f, .45f) { Uneven = 1, Relief = 1.4f, Tint = new(.42f, .36f, .31f, .5f) }),
        Polished = new("floor", new Wear(.05f, .8f) { Uneven = .3f, Tint = new(1.05f, .92f, .78f, .8f) }), Swept = new("granite", new Wear(.10f, 0) { Uneven = .5f, Relief = 1.5f, Tint = new(1.02f, .97f, .90f, .75f) }, .42f), Grain = new("fieldstone", new Wear(.05f, 0) { Uneven = .6f, Tint = new(.95f, .89f, .81f, .7f) }, .3f), Habit = new("canvas", new Wear(.25f, .3f) { Uneven = .7f, Tint = new(.27f, .19f, .13f, .35f), Both = true });

    // ---------------------------------------------------------------- a small roof of bark with a ridge along X

    private static void Small(Maker m, float half, float deep, float eave, float peak, int seed, float thick = .16f)
    {
        Vector3 At(int s, float t, float d) => new(t * half, eave + peak * (.6f * d + .4f * d * d) + .10f * t * t * t * t * (1 - d), s * deep * (1 - d));
        foreach (int s in (int[])[-1, 1])
        {
            var out_ = new Vector3(0, 1, s);
// Single slabs, as on the great roof: a tone and a torn foot for each, and every second row begins with half a slab.
            int beds = Math.Max(3, (int)(deep / .42f)), slabs = Math.Max(3, (int)(half * 2 / .95f)); if (m.Coarse) slabs = Math.Max(2, slabs / 2);
            m.Sheet(Bark, (u, v) => At(s, u * 2 - 1, v), Math.Max(4, slabs / 2), beds, out_, (u, v) => new(u * half * 2, v * deep), (_, _) => new Vector4(.36f, .32f, .34f, .4f));
            for (int j = 0; j < beds; j++) for (int i = 0; i <= slabs; i++)
            {
                int k = seed * 977 + (s + 1) * 400 + j * 40 + i; float off = j % 2 * .5f, u0 = Math.Clamp((i - off + .10f * (Dice(k + 200) - .5f)) / slabs, 0, 1), u1 = Math.Clamp((i + 1 - off + .10f * (Dice(k + 201) - .5f)) / slabs - .012f, 0, 1); if (u1 - u0 < .01f) continue;
                float low = j / (float)beds, bed = 1f / beds, l = low - (j == 0 ? 0 : bed * (.05f + .26f * Dice(k + 300))), r = low - (j == 0 ? 0 : bed * (.05f + .26f * Dice(k + 400))), high = Math.Min(1, low + bed * 1.05f), body = .035f + .022f * Dice(k + 500); bool moss = Dice(k + 600) > .72f; var tone = new Vector4((moss ? new Vector3(.62f, .74f, .42f) : new Vector3(.88f, .80f, .74f)) * (.62f + .60f * Dice(k)), .8f);
                m.Sheet(Bark, (u, v) => { float w = Max(0, v * 3 - 1) / 2, d = float.Lerp(float.Lerp(l, r, u), high, w); return At(s, float.Lerp(u0, u1, u) * 2 - 1, Max(0, d)) + new Vector3(0, v < .32f ? v * 3 * body : body * (1 - .8f * w), 0); }, m.Coarse ? 3 : 2, m.Coarse ? 9 : 3, out_, (u, v) => new(float.Lerp(u0, u1, u) * half * 2 + k * .37f, (low + v * bed) * deep), (_, v) => v < .3f ? tone with { X = tone.X * .5f, Y = tone.Y * .46f, Z = tone.Z * .5f } : tone);
            }
            m.Sheet(Looks.Ends, (u, v) => At(s, u * 2 - 1, 0) + new Vector3(0, .03f - v * thick, -s * .05f * v * v), Math.Max(6, (int)(half * 5)), 3, new(0, 0, s), (u, v) => new(u * half * 2, v * thick), (_, v) => new(new Vector3(.68f, .56f, .46f) * (1 - .4f * v), 1));
            m.Sheet(Shade, (u, v) => At(s, u * 2 - 1, v) - new Vector3(0, thick - .02f, 0), 6, 4, -out_, (u, v) => new(u * half * 2, v * deep));
            foreach (int e in (int[])[-1, 1]) for (int i = 0; i < 4; i++) m.Timber(Wood, At(s, e, i / 4f) + new Vector3(e * .02f, -.07f, 0), At(s, e, (i + 1) / 4f) + new Vector3(e * .02f, -.07f, 0), thick + .05f, .05f, Vector3.UnitY, new(.95f, .87f, .79f), .001f);
        }
        m.Box(Shade, new(half * 2 + .16f, .14f, .30f), new Vector3(0, eave + peak + .05f, 0), new(1.2f, 1.1f, 1), .03f); m.Timber(Wood, new(-half - .14f, eave + peak + .14f, 0), new(half + .14f, eave + peak + .14f, 0), .36f, .05f, Vector3.UnitZ, new(.8f, .74f, .68f), .003f);
    }

    // ---------------------------------------------------------------- the gate and the wall

    /// <summary>The rack stands along the way in. The pegs are half an arm apart, and the last one is empty.</summary>
    public const float RackX = -3.35f, RackZ = 20.6f, Peg = .36f, Pegs = 1.10f;
    public static Vector3 PegAt(int i) => new(RackX, Pegs, RackZ - i * Peg);

    private static void Entrance(Maker m, Maker fine)
    {
        var tone = new Vector3(1.05f, .96f, .87f);
        foreach (int s in (int[])[-1, 1])
        {
            foreach (var (z, r) in ((float, float)[])[(Gate, .20f), (Gate - 1.75f, .13f)]) { m.Slab(Looks.Granite, new(s * 2.0f, .05f, z), new(r * 3.6f, .30f, r * 3.6f), 0, new(.75f), 6, null, 22); m.Log(Wood, new(s * 2.0f, .18f, z), new(s * 2.0f, 3.30f, z), r, r * .92f, default, tone, .012f, 16); }
            foreach (float y in (float[])[.55f, 2.75f]) m.Timber(Wood, new(s * 2.0f, y, Gate + .30f), new(s * 2.0f, y, Gate - 2.05f), .16f, .09f, Vector3.UnitY, tone, .003f); m.Timber(Wood, new(s * 2.0f, 3.36f, Gate + .95f), new(s * 2.0f, 3.36f, Gate - 2.55f), .20f, .16f, Vector3.UnitY, tone, .003f);
            // The leaves of the gate stand open against the posts. Grass has grown before them.
            for (int i = 0; i < 6; i++) { float z = Gate - .22f - (i + .5f) * .29f; m.Timber(Wood, new(s * 1.74f, .26f, z), new(s * 1.74f, 2.62f, z), .282f, .05f, Vector3.UnitZ, Vector3.One * (.82f + .3f * Dice(i + s * 7 + 20)), .003f); } foreach (float y in (float[])[.45f, 1.45f, 2.42f]) { m.Timber(Wood, new(s * 1.70f, y, Gate - .22f), new(s * 1.70f, y, Gate - 1.96f), .13f, .04f, Vector3.UnitY, new(.9f, .82f, .74f), .002f); for (int i = 0; i < 6; i++) m.Add(Looks.Iron, Nail.Mesh, Matrix4x4.CreateTranslation(s * 1.676f, y, Gate - .36f - i * .29f)); }
            for (int i = 0; i < 22; i++) { var at = new Vector3(s * (1.60f + .12f * Dice(i + 60)), 0, Gate - .3f - 1.7f * Dice(i + 90)); for (int k = 0; k < 7; k++) { float a = Dice(i * 7 + k + 120) * Tau, h = .12f + .22f * Dice(i * 7 + k + 300); fine.Stalk(k % 3 == 0 ? Looks.Straw : Looks.Green, at, at + new Vector3(Cos(a) * h * .4f, h, Sin(a) * h * .4f - h * .25f), .0035f, k % 3 == 0 ? new(.85f, .72f, .46f) : new(.7f, .85f, .5f)); } }
        }
        m.Timber(Wood, new(-2.75f, 2.98f, Gate), new(2.75f, 2.98f, Gate), .34f, .26f, Vector3.UnitY, tone, .006f, new(0, .05f, 0)); m.Timber(Wood, new(-2.5f, 3.38f, Gate), new(2.5f, 3.38f, Gate), .20f, .20f, Vector3.UnitY, tone, .003f); m.Timber(Wood, new(-2.4f, 2.98f, Gate - 1.75f), new(2.4f, 2.98f, Gate - 1.75f), .18f, .12f, Vector3.UnitY, tone, .003f); m.Timber(Wood, new(-1.8f, .10f, Gate), new(1.8f, .10f, Gate), .12f, .24f, Vector3.UnitY, tone * .8f, .008f, new(0, -.03f, 0));
        foreach (float z in (float[])[Gate + .9f, Gate - 2.5f]) m.Timber(Wood, new(-2.9f, 3.54f, z), new(2.9f, 3.54f, z), .15f, .14f, Vector3.UnitY, tone * .9f, .003f);
        Put(m, new(0, 0, Gate - .80f), 0, q => { for (float x = -2.8f; x < 2.9f; x += .35f) foreach (int s in (int[])[-1, 1]) q.Timber(Shade, new(x, 3.52f, s * 2.20f), new(x, 4.88f, s * .06f), .07f, .08f, Vector3.UnitX, new(1.4f, 1.28f, 1.15f), .001f); Small(q, 3.05f, 2.35f, 3.66f, 1.50f, 3, .24f); }); foreach (int s in (int[])[-1, 1]) m.Sheet(Shade, (u, v) => new(s * 2.86f, 3.5f + v * 1.4f, Gate - .80f + (u - .5f) * 4.1f * (1 - v)), 2, 2, new(s, 0, 0), (u, v) => new(u * 4, v * 1.4f), (_, _) => new(1.1f, 1, .9f, 1));
        // The rack: a rail on three posts under a roof of its own.
        Put(m, new(RackX, 0, RackZ - 4.5f * Peg), PI / 2, q =>
        {
            foreach (float x in (float[])[-1.95f, 1.95f]) { q.Slab(Looks.Field, new(x, .02f, 0), new(.34f, .20f, .34f), x, new(.75f), 4, null, 14); q.Timber(Wood, new(x, .08f, 0), new(x, 2.16f, 0), .11f, .11f, Vector3.UnitX, tone, .003f); q.Timber(Wood, new(x, 2.10f, -.55f), new(x, 2.10f, .55f), .10f, .08f, Vector3.UnitY, tone, .002f); }
            q.Timber(Wood, new(-2.10f, Pegs - .13f, 0), new(2.10f, Pegs - .13f, 0), .10f, .12f, Vector3.UnitY, tone, .003f); q.Timber(Wood, new(-2.0f, .45f, 0), new(2.0f, .45f, 0), .09f, .07f, Vector3.UnitY, tone, .003f); q.Timber(Wood, new(-2.2f, 2.2f, 0), new(2.2f, 2.2f, 0), .10f, .10f, Vector3.UnitY, tone, .002f); Small(q, 2.35f, .72f, 2.20f, .36f, 8, .09f);
        });
        for (int i = 0; i < 10; i++) { var p = PegAt(i); m.Tube(i == 9 ? Polished : Wood, [p - new Vector3(0, .10f, 0), p + new Vector3(0, i == 9 ? .13f : .035f, 0)], t => i == 9 ? .017f - .004f * t : .009f, i == 9 ? new(1.5f, 1.25f, 1.0f) : new(.8f, .72f, .64f), 12, null, 0, true); }
        // The cord of the empty peg is red, and tied twice.
        var last = PegAt(9); for (int i = 0; i < 2; i++) fine.Lash(Looks.Thread, last + new Vector3(0, .015f + .028f * i, 0), Vector3.UnitY, .0165f, .0032f, 2);
        // A basin beside the way, filled to the brim, and a ladle across it.
        m.Slab(Looks.Basin, new(3.1f, .30f, 19.6f), new(.95f, .66f, .72f), .2f, new(.85f), 5, null, 40); m.Turned(Looks.Dark, new(3.1f, .612f, 19.6f), [new(0, 0), new(.255f, .008f), new(.255f, .012f), new(0, .010f)], null, 28); m.Turned(Looks.Water, new(3.1f, .628f, 19.6f), [new(0, 0), new(.270f, 0), new(.262f, .002f), new(0, .002f)], null, 32); Put(fine, new(3.1f, .66f, 19.55f), .5f, Ladle);
    }
    private static readonly Mantis.Rendering.Solid Nail = Mantis.Rendering.Solid.Sphere(.022f, 8, 5);

    private static readonly (Vector2 A, Vector2 B)[] Runs = [(new(-Side, Gate), new(-2.35f, Gate)), (new(2.35f, Gate), new(Side, Gate)), (new(Side, Gate), new(Side, South)), (new(-Side, South), new(-Side, Gate))];
    /// <summary>The wall in one, or only a piece of the stones it stands on: they are many, and only those that are close need to be good.</summary>
    private static void Wall(Maker m, int only = -1, int part = 0, int parts = 1)
    {
        int k = 0;
        for (int run = 0; run < Runs.Length; run++)
        {
            if (only >= 0 && run != only) { k += 400; continue; } var (a, b) = Runs[run];
            float l = Vector2.Distance(a, b); var way = new Vector3((b - a).X / l, 0, (b - a).Y / l); var out_ = new Vector3(-way.Z, 0, way.X); if (out_.Z < -.5f || Abs(way.Z) > .5f && out_.X * a.X < 0) out_ = -out_; Vector3 P(float s, float y, float o) => new Vector3(a.X, y, a.Y) + way * s + out_ * o; int seed = run * 400 + 100; k = seed;
            // Three courses of field stones, clay with straw in it, and a small roof that keeps the rain off.
            if (only >= 0) { for (int row = 0; row < 2; row++) for (float s = .1f; s < l;) { float wide = .34f + .30f * Dice(++k); if ((int)(s / l * parts) == part) foreach (int o in (int[])[-1, 1]) m.Stone(Looks.Field, P(s + wide / 2, .10f + row * .24f, o * .20f), new(wide * 1.22f, .34f + .06f * Dice(k + 900), .32f), Atan2(-way.Z, way.X), .5f, Vector3.One * (.66f + .3f * Dice(k + 500)), 9); s += wide; } continue; }
            foreach (int o in (int[])[-1, 1]) m.Sheet(Looks.Clay, (u, v) => P(u * l, .40f + v * 1.28f, o * (.215f - .035f * v) + o * .012f * Maker.Wave(u * l * .9f + seed, v * 2, 2730)), (int)(l * 1.6f), 4, out_ * o, (u, v) => new(u * l, v * 1.28f), (u, v) => { float wet = Math.Clamp(.55f - v + .35f * Maker.Wave(u * l * .7f, seed, 2731), 0, 1), run_ = Pow(Max(0, Maker.Wave(u * l * 2.1f, 3 + seed, 2732)), 2) * v; return new(Vector3.Lerp(new(1.12f, 1.04f, .92f), new(.66f, .66f, .52f), Math.Clamp(wet + run_, 0, 1)), 1); });
            for (float s = 1.4f; s < l - .5f; s += 3.1f) foreach (int o in (int[])[-1, 1]) m.Timber(Wood, P(s, .42f, o * .20f), P(s, 1.72f, o * .175f), .13f, .05f, way, new(.9f, .82f, .74f), .003f);
            var middle = P(l / 2, 0, 0); float turn = Atan2(-way.Z, way.X); Put(m, middle, turn, q => Small(q, l / 2 + .12f, .52f, 1.70f, .30f, seed / 100, .08f));
        }
    }
    /// <summary>Outside, below the wall to the north, somebody has set sandals in a row. All of them are for the left foot.</summary>
    private static void Left(Maker fine)
    {
        fine.Across = true; for (int i = 0; i < Sandals; i++) { float x = 7.4f + i * .335f, z = Gate + .72f + .03f * (Dice(i + 1500) - .5f); float old = i / (float)Sandals; Put(fine, new(x, .012f + .010f * old, z), PI / 2 + .07f * (Dice(i + 1540) - .5f), q => Sandal(q, .24f + .02f * Dice(i + 1580))); if (old < .55f) for (int n = 0; n < 5; n++) { float a = Dice(i * 5 + n + 1620) * Tau; fine.Stalk(n % 2 == 0 ? Looks.Straw : Looks.Green, new(x + .05f * (Dice(i * 5 + n + 1830) - .5f), 0, z + .10f * (Dice(i * 5 + n + 2040) - .5f)), new(x + Cos(a) * .05f, .10f + .12f * Dice(i * 5 + n + 2250) * (1 - old), z + Sin(a) * .05f), .003f, n % 2 == 0 ? new(.85f, .72f, .46f) : new(.7f, .85f, .5f)); } }
    }
    public const int Sandals = 38;

    // ---------------------------------------------------------------- the ground

    /// <summary>The ten mats, as they lie before the hall. The last one is the free one.</summary>
    public static readonly Vector3[] Mats = [new(-3.6f, 0, -4.4f), new(-1.2f, 0, -4.4f), new(1.2f, 0, -4.4f), new(3.6f, 0, -4.4f), new(-4.8f, 0, -1.9f), new(-2.4f, 0, -1.9f), new(0, 0, -1.9f), new(2.4f, 0, -1.9f), new(4.8f, 0, -1.9f), new(0, 0, .7f)];
    private const float YardX = 19.6f, YardNear = 21.4f, YardFar = -11.2f;

    private const float Ridge = .42f;
    private static float Bent(float x, float z) { float o = .18f * Maker.Wave(x * .35f, z * .22f, 2741); foreach (var q in Mats) { float dx = x - q.X, dz = z - q.Z; o += dx * .62f * Exp(-(dx * dx + dz * dz) / 1.1f); } return o; }
    private static float Feet(float x, float z) => Exp(-x * x / .9f) * Math.Clamp((z - 1.5f) / 2, 0, 1);
    private static float Bed(float x, float z) { float edge = Min(Min(YardX - Abs(x), YardNear - z), z - YardFar); return .016f * Math.Clamp(edge * 1.6f, -.6f, 1) + .006f * Maker.Wave(x * .7f, z * .7f, 2740); }
    private static float High(float x, float z) => .034f * (1 - .75f * Feet(x, z)) * Math.Clamp(Min(Min(YardX - Abs(x), YardNear - z), z - YardFar) * 1.6f, 0, 1);
    /// <summary>Where a grain of gravel lies, or nothing outside of the gravel and on stones and mats. The grains roll into the grooves.</summary>
    public static Vector3? Lies(float x, float z)
    {
        if (Abs(x) > YardX - .2f || z > YardNear - .2f || z < YardFar + .2f || Abs(x) < .78f && z > 2.6f) return null; foreach (var q in Mats) if (Abs(x - q.X) < .46f && Abs(z - q.Z) < .46f) return null;
        float at = (x + Bent(x, z) + YardX) / Ridge; at -= Floor(at); float high = at < .13f ? .1f : at < .34f ? float.Lerp(.1f, .92f, (at - .13f) / .21f) : at < .6f ? .96f : float.Lerp(1, 0, (at - .6f) / .4f); return new(x, Bed(x, z) + High(x, z) * high, z);
    }
    /// <summary>A few grains of the gravel, for the ground right before one's feet.</summary>
    public static readonly House Grains = new("long-grains", (m, _, _) => { for (int i = 0; i < 6; i++) { float a = i * 2.4f, r = .16f * Sqrt(Dice(i + 23200)), w = .014f + .018f * Dice(i + 23220) * Dice(i + 23240); m.Stone(Grain, new(Cos(a) * r, w * .12f, Sin(a) * r), new(w * 1.3f, w * .8f, w), a, .4f, Vector3.One * (.65f + .6f * Dice(i + 23260)), 5); } }, 1);

    private static void Yard(Maker m, Maker fine)
    {
        // Every stroke of nine brooms goes to the hall. They bend around the mats, as water does around stones. The mesh follows the ridges, so that each of them has an edge.
        int ridges = (int)(YardX * 2 / Ridge); (float At, float High)[] cut = [(0, 0), (.13f, .10f), (.34f, .92f), (.60f, 1), (.84f, .30f)]; const int inner = 24, outer = 12;
        (float X, float High) Along(float u, float z)
        {
            float c = u * ridges * cut.Length; int k = Math.Min((int)c, ridges * cut.Length - 1), n = k % cut.Length; float t = c - k; var from = cut[n]; var to = n + 1 < cut.Length ? cut[n + 1] : (1, 0); float goal = (k / cut.Length + float.Lerp(from.At, to.Item1, t)) * Ridge - YardX, x = goal; for (int i = 0; i < 9; i++) x = goal - Bent(x, z); return (Math.Clamp(x, -YardX, YardX), float.Lerp(from.High, to.Item2, t));
        }
        float Z(float v) { float r = v * (inner + outer); return r < outer - 4 ? float.Lerp(YardNear, 2.6f, r / (outer - 4)) : r < outer - 4 + inner ? float.Lerp(2.6f, -6.6f, (r - outer + 4) / inner) : float.Lerp(-6.6f, YardFar, (r - outer + 4 - inner) / 4); }
        Vector3 At(float u, float v) { float z = Z(v); var (x, high) = Along(u, z); return new(x, Bed(x, z) + High(x, z) * high, z); }
        m.Sheet(Swept, At, ridges * cut.Length, inner + outer, Vector3.UnitY, (u, v) => { var q = At(u, v); return new(q.X, q.Z); }, (u, v) =>
        {
            float z = Z(v); var (x, high) = Along(u, z); float old = .5f + .5f * Maker.Wave(x * .23f, z * .23f, 2742), edge = Math.Clamp(Min(YardX - Abs(x), YardNear - z) / 1.2f, 0, 1), feet = Feet(x, z), low = (1 - high) * (1 - .75f * feet);
            return new(new Vector3(1, .97f, .92f) * (.90f - .30f * low + .12f * old) * float.Lerp(.55f, 1, edge) * (1 - .16f * feet), 1);
        });
        // Flat stones from the gate to the last mat.
        for (int i = 0; i < 22; i++) { float z = 21.2f - i * .86f; m.Slab(Looks.Granite, new(.16f * (Dice(i + 2500) - .5f), .012f, z), new(1.25f + .25f * Dice(i + 2520), .13f, .74f), .08f * (Dice(i + 2540) - .5f), Vector3.One * (.70f + .2f * Dice(i + 2560)), 5, null, 16); }
        for (int i = 0; i < 10; i++) { int me = i; float turn = .05f * (Dice(i + 2580) - .5f); Put(m, Mats[i] + new Vector3(0, .028f, 0), turn, q => { q.Sheet(Looks.Tatami, (u, v) => new((u - .5f) * .74f, .020f - .010f * Exp(-(Pow((u - .5f) * 4, 2) + Pow((v - .55f) * 4, 2))) * (me == 9 ? .1f : 1), (v - .5f) * .74f), 10, 10, Vector3.UnitY, (u, v) => new(u * .74f, v * .74f), (u, v) => new((me == 9 ? new Vector3(1.05f, 1, .80f) : new(.80f, .70f, .54f)) * (1 - (me == 9 ? 0 : .25f) * Exp(-(Pow((u - .5f) * 4, 2) + Pow((v - .55f) * 4, 2)))), 1)); foreach (int s in (int[])[-1, 1]) { q.Box(Looks.Border, new(.05f, .024f, .76f), new Vector3(s * .36f, .010f, 0)); q.Timber(Looks.Mat, new(-.37f, .009f, s * .375f), new(.37f, .009f, s * .375f), .012f, .022f, Vector3.UnitZ, null, .0005f); } }); }
        for (int i = 0; i < 170; i++) { float x = (Dice(i + 19000) * 2 - 1) * 18, z = float.Lerp(20.5f, -10, Pow(Dice(i + 19300), .8f)); Ruin.Leaf(fine, new(x, .05f, z), Dice(i + 19600) * Tau, .055f + .025f * Dice(i + 19900), i + 20200); }
        Poles(m);
        // Two poles and a line.
        foreach (float x in (float[])[LineA, LineB]) { m.Bamboo(Looks.Bamboo, new(x, -.2f, Line), new(x, LineY + .14f, Line), .034f); m.Bamboo(Looks.Bamboo, new(x, .1f, Line + .55f), new(x, LineY - .3f, Line + .03f), .022f); m.Lash(Looks.Rope, new(x, LineY, Line), Vector3.UnitY, .036f, .007f, 3); }
        m.Bamboo(Looks.Bamboo, new(LineA - .3f, LineY + .02f, Line), new(LineB + .3f, LineY + .02f, Line), .021f);
    }
    private static void Corner(Maker m, Maker fine)
    {
        // Brooms that are too short to be used any more lean behind the line. Nobody throws one away.
        for (int i = 0; i < 6; i++) Put(fine, new(Side - .52f, 0, 3.2f + i * .34f), PI / 2 + Dice(i + 20500), Broom, 0, -.16f - .05f * Dice(i + 20520), .72f + .28f * Dice(i + 20540)); Put(m, new(18.6f, 0, 1.2f), 0, q => Basket(q, .42f, .44f)); for (int i = 0; i < 90; i++) { float a = Dice(i + 20600) * Tau, r = .36f * Sqrt(Dice(i + 20700)); Ruin.Leaf(fine, new(18.6f + Cos(a) * r, .40f + .10f * (1 - r * 2) + .04f * Dice(i + 20800), 1.2f + Sin(a) * r), a * 3, .06f, i + 20900); }
    }
    private static void Drift(Maker m, Maker fine)
    {
        // All that was swept lies where it was swept to: a wave of red leaves against the hall, as high as a knee.
        for (int i = 0; i < 2600; i++) { float x = (Dice(i + 3000) * 2 - 1) * 10.6f, near = Pow(Dice(i + 5700), 1.8f); if (Abs(x) < 1.75f) x += Sign(x) * 1.75f; float z = LongHall.Front + LongHall.Out - .55f + near * 1.9f, high = .44f * Exp(-near * 2.6f) * (.55f + .45f * Maker.Wave(x * .7f, 2, 2743) + .2f); Ruin.Leaf(i % 4 == 0 ? m : fine, new(x, .03f + Max(0, high) * Sqrt(Dice(i + 8400)), z), Dice(i + 11100) * Tau, .055f + .03f * Dice(i + 13800), i + 16500); }
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Leafy, (u, v) => { float x = s * (1.7f + u * 9.0f); return new(x, .40f * (1 - v) * (1 - v) * (.6f + .4f * Maker.Wave(x * .7f, 2, 2743) + .15f) * Min(1, u * 8) * Min(1, (1 - u) * 8) + .012f, LongHall.Front + LongHall.Out - .7f + v * 1.7f); }, 24, 6, Vector3.UnitY, (u, v) => new(u * 9, v * 1.7f), (u, v) => new(new Vector3(3.4f, .50f, .55f) * (.55f + .4f * Dice((int)(u * 24) * 7 + (int)(v * 6) + 90)), 1));
    }
    private static float Sign(float x) => x < 0 ? -1 : 1;

    // ---------------------------------------------------------------- nine habits on a line

    public const float LineA = 9.4f, LineB = 17.8f, Line = 6.2f, LineY = 2.05f;
    /// <summary>One habit on the pole: both sleeves are threaded on it, as one dries them. It hangs from its own shoulders, so that it can lean with the wind.</summary>
    public static readonly House Dries = new("long-habit", (m, _, _) =>
    {
        foreach (int back in (int[])[0, 1]) m.Sheet(Habit, (u, v) => { float x = (u - .5f), w = v < .30f ? .64f : float.Lerp(.27f, .33f, (v - .3f) / .7f); float fold = .035f * Sin(u * 19 + back * 2) * v + .02f * Sin(u * 41 + v * 5) * v; return new(x * 2 * w * (v < .30f ? 1 : 1), .025f - v * (Abs(x) * 2 * w > .30f && v < .32f ? 1.25f : 1.28f), (back == 0 ? .035f : -.035f) * (.4f + Sin(v * PI) * 1.4f) + fold); }, 22, 9, new(0, 0, back == 0 ? 1 : -1), (u, v) => new(u * 1.3f, v * 1.3f), (u, v) => new(Vector3.One * ((.82f + .3f * v) * (back == 0 ? 1 : .9f)), 1));
        // A patch, sewn on by somebody who had time.
        m.Sheet(Habit, (u, v) => new(.06f + u * .15f, -.72f - v * .17f, .098f + .012f * Sin(u * 5)), 5, 5, Vector3.UnitZ, (u, v) => new(u * .2f + 3, v * .2f), (_, _) => new(1.5f, 1.35f, 1.1f, 1));
    }, 1);

    /// <summary>A fan on its peg, open. It lies level like the needle of a compass and points along +Z.</summary>
    public static readonly House Fan = new("long-fan", (m, _, _) =>
    {
        const float r0 = .085f, r1 = .275f, span = 1.12f; Vector3 At(float a, float r, float up) => new(Sin(a) * r, r * .16f + up, Cos(a) * r);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Sheet, (u, v) => { float a = (u * 2 - 1) * span, r = float.Lerp(r0, r1, v); return At(a, r, .0075f * (Abs(u * 13 % 1 - .5f) * 2 - .5f) * (.4f + .6f * v) + s * .0006f); }, 26, 2, Vector3.UnitY * s, (u, v) => new(u * .6f, v * .2f), (u, v) => new(new Vector3(1.0f, .94f, .82f) * (.90f + .14f * (1 - v)) * (v > .9f ? .86f : 1), 1));
        for (int i = 0; i <= 13; i++) { float a = (i / 13f * 2 - 1) * span; bool guard = i is 0 or 13; m.Timber(Looks.Cane, At(a, -.018f, 0), At(a, guard ? r1 : r0 + .03f, guard ? .002f : -.003f), guard ? .012f : .007f, .003f, Vector3.Cross(Vector3.UnitY, At(a, 1, 0)), new(1.5f, 1.25f, 1), 0); }
        // One long stroke of the brush across it: wind.
        m.Sheet(Looks.Brush, (u, v) => { float a = float.Lerp(-.78f, .70f, v), r = .185f + .035f * Sin(v * 5.2f) + (u - .5f) * .030f * (1 - Pow(v * 2 - 1, 4) * .7f); return At(a, r, .0082f); }, 2, 26, Vector3.UnitY, (u, v) => new(u * .02f, v * .4f)); m.Turned(Looks.Cane, new(0, -.008f, 0), [new(.007f, 0), new(.007f, .016f), new(0, .018f)], null, 8);
    }, 1);

    /// <summary>The three tall fans in the yard. Each turns on its pole like a flag: pale paper as wide as a door, with a dark rim, so that one can read it by night from the other end.</summary>
    public static readonly Vector3[] Tall = [new(-7, 0, 5), new(7, 0, 5), new(-1.9f, 0, 12)]; public const float TallY = 2.75f;
    public static readonly House Great = new("long-tall-fan", (m, _, _) =>
    {
        const float r0 = .30f, r1 = 1.12f, span = .92f; Vector3 At(float a, float r, float off) => new(off, Sin(a) * r + .10f, Cos(a) * r);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Sheet, (u, v) => At((u * 2 - 1) * span, float.Lerp(r0, r1, v), .020f * (Abs(u * 11 % 1 - .5f) * 2 - .5f) * (.4f + .6f * v) + s * .001f), 22, 5, new(s, 0, 0), (u, v) => new(u * 1.8f, v * .8f), (u, v) => new((v > .90f || Abs(u - .5f) > .485f ? new Vector3(.055f, .040f, .035f) : new Vector3(1.12f, 1.05f, .92f)) * (1 - .10f * Dice((int)(u * 11) + 23000)), 1));
        for (int i = 0; i <= 11; i++) { float a = (i / 11f * 2 - 1) * span; bool guard = i is 0 or 11; foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cane, At(a, -.06f, s * .016f), At(a, guard ? r1 + .03f : r1 * .97f, s * .016f), guard ? .040f : .018f, .010f, Vector3.Cross(Vector3.UnitX, At(a, 1, 0)), new(1.2f, 1, .8f), .0004f); }
        m.Tube(Looks.Black, [.. Enumerable.Range(0, 25).Select(i => At((i / 12f - 1) * span, r1 + .012f, 0))], _ => .020f, null, 7, null, 0, true);
        // A long handle on the other side, for hands, and a ring of iron on the pole.
        m.Timber(Looks.Cane, new(0, .10f, .05f), new(0, -.62f, -.62f), .055f, .045f, Vector3.UnitX, new(1.5f, 1.25f, 1), .002f); m.Turned(Looks.Iron, new(0, -.10f, 0), [new(.062f, 0), new(.075f, .01f), new(.075f, .19f), new(.062f, .20f)], null, 14); m.Lash(Looks.Rope, new(0, .10f, 0), Vector3.UnitY, .066f, .010f, 4);
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Brush, (u, v) => { float a = float.Lerp(-.66f, .60f, v), r = .74f + .13f * Sin(v * 5.2f) + (u - .5f) * .11f * (1 - Pow(v * 2 - 1, 4) * .7f); return At(a, r, s * .024f); }, 2, 26, new(s, 0, 0), (u, v) => new(u * .06f, v * 1.4f));
    }, 2);
    private static void Poles(Maker m) { foreach (var p in Tall) { m.Slab(Looks.Granite, p + new Vector3(0, .05f, 0), new(.52f, .26f, .52f), p.X, new(.8f), 6, null, 22); m.Log(Wood, p + new Vector3(0, .1f, 0), p + new Vector3(0, TallY + .22f, 0), .066f, .052f, default, new(1, .92f, .84f), .02f, 12); m.Turned(Looks.Iron, p + new Vector3(0, TallY + .20f, 0), [new(.056f, 0), new(.058f, .03f), new(.02f, .09f), new(0, .10f)], null, 12); } }

    // ---------------------------------------------------------------- the kitchen, in a frame of its own: X to the right of its front and Z out into the yard

    private static readonly ThatchRoof Thatch = new() { Long = 5.35f, Deep = 4.15f, Eave = 2.62f, Ridge = 6.75f, Gable = 5.35f, Top = 3.05f };
    public const float KX = 4.1f, KZ = 2.9f; private const float Ken = 2.05f, Plate = 2.9f;
    /// <summary>Where the stove burns, where the clapper hangs, and the ten places along the edge of the veranda.</summary>
    public static readonly Vector3 Fire = new(-2.9f, .20f, -1.05f), Clapper = new(-1.72f, 1.95f, KZ + .62f);
    public static Vector3 Place(int i) => new(-1.72f + i * .62f, KitchenF, KZ + .78f);
    public static Vector3 BowlAt(int i) => Place(i) + new Vector3(.31f, .012f, .06f);

    private static void Cook(Maker m, Maker fine)
    {
        m.Spare = fine.Spare = true;
        var tone = new Vector3(1, .92f, .84f);
        // Clay over stones, posts at every ken, one bay without a wall: there the stove is, and the smoke comes out as well.
        for (int side = 0; side < 4; side++)
        {
            bool x = side < 2; int s = side % 2 == 0 ? 1 : -1; int bays = x ? 4 : 3; float w = x ? Ken : KZ * 2 / 3; for (int i = 0; i <= bays; i++) { float t = -(x ? KX : KZ) + i * w; var p = x ? new Vector3(t, 0, s * KZ) : new Vector3(s * KX, 0, t); if (!x && i % bays == 0) continue; m.Slab(Looks.Field, p with { Y = .03f }, new(.36f, .22f, .36f), i, new(.72f), 4, null, 14); m.Timber(Wood, p with { Y = .1f }, p with { Y = Plate }, .14f, .14f, Vector3.UnitX, tone, .004f); }
            var a = x ? new Vector3(-KX - .3f, Plate, s * KZ) : new Vector3(s * KX, Plate, -KZ - .3f); var b = x ? a with { X = KX + .3f } : a with { Z = KZ + .3f }; m.Timber(Wood, a, b, .20f, .16f, Vector3.UnitY, tone, .004f); if (side != 0) m.Timber(Wood, a with { Y = 1.95f }, b with { Y = 1.95f }, .11f, .10f, Vector3.UnitY, tone, .003f);
            if (side == 0) continue; var from = x ? new Vector3(-KX, .12f, s * KZ) : new Vector3(s * KX, .12f, -KZ); var along = x ? new Vector3(KX * 2, 0, 0) : new Vector3(0, 0, KZ * 2); var out_ = x ? new Vector3(0, 0, s) : new Vector3(s, 0, 0);
            m.Flat(Looks.Clay, from + out_ * .03f, along, new(0, Plate - .15f, 0), out_, null, 20, 10, .012f, p => new(Vector3.One * float.Lerp(.60f, 1.05f, Math.Clamp(p.Y / 1.1f + .25f * Maker.Wave(p.X + p.Z, p.Y, 2750), 0, 1)), 1)); m.Flat(Looks.Sooty, from - out_ * .03f, along, new(0, Plate - .15f, 0), -out_, new(.8f, .74f, .66f), 8, 6, .008f, p => new(Vector3.One * float.Lerp(1, .35f, Math.Clamp(p.Y / 2.4f, 0, 1)), 1));
        }
        // The room with the raised floor: paper doors to the yard, and before them a veranda that is as long as nine people and one more.
        m.Flat(Looks.Dark, new(-Ken, 0, KZ + .02f), new(KX + Ken, 0, 0), new(0, KitchenF - .10f, 0), Vector3.UnitZ); m.Timber(Wood, new(-Ken, KitchenF - .04f, KZ), new(KX, KitchenF - .04f, KZ), .14f, .12f, Vector3.UnitY, tone * .8f, .003f); m.Timber(Wood, new(-Ken, 2.02f, KZ), new(KX, 2.02f, KZ), .14f, .12f, Vector3.UnitY, tone, .003f); m.Flat(Looks.Clay, new(-Ken, 2.08f, KZ + .02f), new(KX + Ken, 0, 0), new(0, .78f, 0), Vector3.UnitZ, null, 12, 3, .008f); Doors(m);
        m.Flat(Looks.Sooty, new(-Ken, 0, -KZ), new(0, 0, KZ * 2), new(0, Plate, 0), -Vector3.UnitX, new(.62f, .56f, .50f), 10, 8, .010f, p => new(Vector3.One * float.Lerp(1, .4f, Math.Clamp(p.Y / 2.4f, 0, 1)), 1)); m.Flat(Looks.Dark, new(-Ken + .06f, 0, -KZ), new(0, 0, KZ * 2), new(0, Plate, 0), Vector3.UnitX);
        for (int i = 0; i < 25; i++) { float w = (KX + Ken + .1f) / 25, x = -Ken - .02f + (i + .5f) * w; m.Timber(Looks.Floor, new(x, KitchenF - .03f, KZ + .02f), new(x, KitchenF - .045f, KZ + 1.06f), w - .006f, .05f, Vector3.UnitX, new Vector3(.70f, .62f, .55f) * (.8f + .4f * Dice(i + 21100)), .0009f); } m.Timber(Wood, new(-Ken, KitchenF - .13f, KZ + .96f), new(KX + .05f, KitchenF - .13f, KZ + .96f), .12f, .10f, Vector3.UnitY, tone * .8f, .003f); for (int i = 0; i < 5; i++) { float x = -Ken + .1f + i * 1.5f; m.Slab(Looks.Field, new(x, .02f, KZ + .96f), new(.28f, .16f, .28f), i, new(.72f), 4, null, 12); m.Log(Wood, new(x, .08f, KZ + .96f), new(x, KitchenF - .18f, KZ + .96f), .055f, .05f, default, tone * .8f, .03f, 8); }
        m.Across = true;
        // The kitchen itself: earth, a stove of clay with two mouths, wood, a jar.
        m.Flat(Looks.Doma, new(-KX, .02f, -KZ), new(KX - Ken, 0, 0), new(0, 0, KZ * 2 + .5f), Vector3.UnitY, new(.8f, .74f, .66f), 8, 16, .010f);
        m.Sheet(Looks.Stove, (u, v) => { float a = (u - .5f) * PI * 1.12f, h = v < .8f ? v / .8f : 1, r = v < .8f ? 1 : 1 - (v - .8f) / .2f; float x = Fire.X + Sin(a) * .86f * (.94f + .06f * (1 - h)) * r, z = Fire.Z + Pow(Max(0, Cos(a)), .6f) * .48f * r - .5f; float mouth = Exp(-Pow((x - Fire.X + .02f) / .17f, 4) - Pow((h * .62f - .14f) / .17f, 4)); return new(x, .02f + h * .62f, z - .22f * mouth * (v < .8f ? 1 : 0)); }, 44, 22, new(0, .6f, 1), (u, v) => new(u * 2.2f, v), (u, v) => { float a = (u - .5f) * PI * 1.12f, soot = Exp(-Pow(a / .30f, 2)) * Exp(-Pow((v - .42f) / .30f, 2)); return new(Vector3.One * float.Lerp(1, .10f, soot), 1); });
        Put(m, new(Fire.X, .60f, Fire.Z - .42f), .4f, q => { Kettle(q, .27f, false); q.Turned(Looks.Floor, new(0, .27f, 0), [new(0, .04f), new(.25f, .04f), new(.262f, .028f), new(.262f, 0), new(0, 0)], new(1.3f, 1.1f, .9f), 28); q.Timber(Looks.Floor, new(-.19f, .33f, 0), new(.19f, .33f, 0), .04f, .05f, null, new(1.1f, .95f, .8f), .002f); });
        for (int i = 0; i < 4; i++) m.Log(Looks.Coal, new(Fire.X - .09f + i * .06f, .09f + i % 2 * .04f, Fire.Z - .30f), new(Fire.X - .12f + i * .08f, .07f, Fire.Z + .16f + .1f * i), .028f, .032f, default, null, .1f, 7); for (int i = 0; i < 8; i++) { var p = new Vector3(Fire.X - .1f + .2f * Dice(i + 21200), .07f, Fire.Z - .25f + .15f * Dice(i + 21220)); m.Stone(Looks.Ember, p, new(.05f, .035f, .06f), i, .7f, null, 8); }
        Put(m, new(-KX + .38f, .03f, .4f), 0, q => Jar(q, .72f)); Put(m, new(-KX + .38f, .80f, .42f), .9f, Ladle); Put(m, new(-KX + .32f, .03f, 1.75f), PI / 2, q => Firewood(q, 1.5f, .95f, .40f)); foreach (float y in (float[])[1.35f, 1.72f]) m.Timber(Looks.Smoked, new(-KX + .2f, y, -.9f), new(-KX + .2f, y, 1.5f), .28f, .028f, Vector3.UnitX, null, .002f); for (int i = 0; i < 11; i++) { int n = i; Put(m, new(-KX + .2f, (i < 7 ? 1.365f : 1.735f), -.75f + (i % 7) * .34f), i, q => { if (n % 3 == 0) Jar(q, .22f + .08f * Dice(n + 21240), n % 2 == 0); else for (int k = 0; k < 4; k++) Put(q, new(0, k * .022f, 0), k, w => Bowl(w, n % 2 == 0 ? Looks.Red : Looks.Bowl, .068f, .056f)); }); }
        m.Across = false; fine.Across = true;
        // White radishes dry under the eaves, ten strings, and the clapper for the meals in its cloth.
        m.Bamboo(Looks.Bamboo, new(-KX - .2f, 2.42f, KZ + .72f), new(KX + .2f, 2.42f, KZ + .72f), .022f); for (int i = 0; i < 10; i++) { float x = -.9f + i * .52f; fine.Cord(Looks.Rope, .004f, new(x, 2.42f, KZ + .72f), new(x + .01f, 2.25f, KZ + .72f), new(x, 2.10f, KZ + .72f)); for (int k = 0; k < 3; k++) fine.Turned(Looks.Sheet, new(x + (k - 1) * .035f, 1.94f - .03f * k, KZ + .72f + .02f * (k % 2)), [new(0, 0), new(.010f, .05f), new(.024f, .15f), new(.027f, .22f), new(.014f, .245f), new(0, .25f)], new(1.0f, .94f, .80f), 10); }
        foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .006f, new(Clapper.X + s * .16f, 2.40f, KZ + .70f), new(Clapper.X + s * .17f, 2.2f, Clapper.Z + .03f), new(Clapper.X + s * .17f, Clapper.Y + .16f, Clapper.Z)); m.Timber(Looks.Hinoki, Clapper + new Vector3(-.24f, .04f, 0), Clapper + new Vector3(.24f, .04f, 0), .26f, .045f, Vector3.UnitY, new(.9f, .74f, .58f), .004f);
        m.Sheet(Looks.Quilt, (u, v) => { float a = u * Tau, x = (v - .5f) * .34f; return Clapper + new Vector3(x, .04f + Sin(a) * (.150f + .012f * Sin(a * 5 + v * 7)), Cos(a) * (.045f + .012f * Sin(a * 3 + v * 9))); }, 30, 9, Vector3.UnitZ, (u, v) => new(u * .7f, v * .34f), (_, _) => new(1.1f, 1, .9f, 1), (u, v, n) => { var o = new Vector3(0, Sin(u * Tau), Cos(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => { float a = i * Tau / 16; return Clapper + new Vector3(s * .10f, .04f + Sin(a) * .160f, Cos(a) * .060f); })], _ => .005f, null, 5);
        Thatch.Build(m, fine, 700); fine.Across = true; Farmhouse.Rafters(m, fine, Thatch, KX, KZ);
        // Nine bowls are the right way up.
        for (int i = 0; i < 9; i++) { int n = i; Put(fine, BowlAt(i), i, q => Bowl(q, n % 3 == 1 ? Looks.Black : Looks.Red, .062f, .058f)); }
    }
    [ThreadStatic] private static Maker? _lit;
    private static void Doors(Maker m)
    {
        for (int i = 0; i < 6; i++) { float w = (KX + Ken - .2f) / 6, x = -Ken + .1f + i * w, z = KZ + (i % 2 == 0 ? .025f : -.02f); if (_lit is { } lit) { lit.Sheet(Looks.Lit, (u, v) => new(x + .03f + u * (w - .06f), KitchenF + .36f + v * 1.17f, z - .008f), 4, 5, Vector3.UnitZ, (u, v) => new(u * w, v * 1.2f), (u, v) => new(new Vector3(1, .84f, .66f) * (.30f + .62f * Exp(-Pow((x + u * w - .6f) / 1.7f, 2) - Pow((v - .15f) * 1.3f, 2))), 1)); continue; }
            foreach (float u in (float[])[.016f, w - .016f]) m.Timber(Looks.Hinoki, new(x + u, KitchenF + .03f, z), new(x + u, 1.96f, z), .032f, .028f, Vector3.UnitX, new(.62f, .52f, .42f), .0008f); foreach (float y in (float[])[KitchenF + .05f, KitchenF + .35f, 1.94f]) m.Timber(Looks.Hinoki, new(x + .03f, y, z), new(x + w - .03f, y, z), .045f, .027f, Vector3.UnitY, new(.62f, .52f, .42f), .0008f); m.Flat(Looks.Hinoki, new(x + .03f, KitchenF + .05f, z - .004f), new(w - .06f, 0, 0), new(0, .30f, 0), Vector3.UnitZ, new(.5f, .42f, .34f));
            for (int k = 1; k < 4; k++) m.Timber(Looks.Hinoki, new(x + k * w / 4, KitchenF + .36f, z + .004f), new(x + k * w / 4, 1.93f, z + .004f), .012f, .016f, Vector3.UnitX, new(.62f, .52f, .42f), .0004f); for (int k = 1; k < 6; k++) m.Timber(Looks.Hinoki, new(x + .03f, KitchenF + .36f + k * .196f, z + .006f), new(x + w - .03f, KitchenF + .36f + k * .196f, z + .006f), .012f, .014f, Vector3.UnitY, new(.62f, .52f, .42f), .0004f);
            m.Sheet(Looks.Paper, (u, v) => new(x + .03f + u * (w - .06f), KitchenF + .36f + v * 1.17f, z - .004f + .002f * Sin(u * 4 * PI) * Sin(v * 6 * PI)), 12, 12, Vector3.UnitZ, (u, v) => new(u * w + i * .3f, v * 1.2f), (u, v) => new(new Vector3(.95f, .89f, .78f) * (.92f + .10f * Maker.Wave(u * 3 + i, v * 3, 2751)), 1)); m.Flat(Looks.Dark, new(x + .03f, KitchenF + .36f, z - .03f), new(w - .06f, 0, 0), new(0, 1.17f, 0), Vector3.UnitZ); }
    }

    public static readonly House Kitchen = new("long-kitchen", (m, fine, _) => Cook(m, fine), 7) { Plain = 13 };
    public static readonly House Panes = new("long-kitchen-panes", (m, _, _) => { _lit = m; Doors(m); _lit = null; }, 5);
    public static readonly House Tenth = new("long-bowl", (m, _, _) => Bowl(m, Looks.Red, .062f, .058f), 1);
    public static readonly House Front = new("long-gate", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(0, 0, -Gate); Entrance(m, fine); }, 6) { Plain = 15 };
    public static readonly House Walls = new("long-wall", (m, _, _) => Wall(m), 30);
    /// <summary>The stones below the wall, in ten pieces, each seen from its own middle.</summary>
    public static readonly (House Made, Vector3 At)[] Stones = [.. (((int Run, int Part, int Parts)[])[(0, 0, 2), (0, 1, 2), (1, 0, 2), (1, 1, 2), (2, 0, 3), (2, 1, 3), (2, 2, 3), (3, 0, 3), (3, 1, 3), (3, 2, 3)]).Select(p => { var at = Vector2.Lerp(Runs[p.Run].A, Runs[p.Run].B, (p.Part + .5f) / p.Parts); return (new House($"long-stones-{p.Run}{p.Part}", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(-at.X, 0, -at.Y); Wall(m, p.Run, p.Part, p.Parts); }, 5.5f) { Plain = 11 }, new Vector3(at.X, 0, at.Y)); })];
    public static readonly Vector3 LeftAt = new(7.4f + Sandals * .1675f, 0, Gate + .7f), SweptAt = new(0, 0, LongHall.Front + LongHall.Out + .4f);
    public static readonly House Lefts = new("long-left", (m, _, _) => { m.At = Matrix4x4.CreateTranslation(-LeftAt); Left(m); }, 6.5f) { Plain = 12 };
    public static readonly Vector3 CornerAt = new(19.6f, 0, 2.4f);
    public static readonly House Worn = new("long-worn", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-CornerAt); Corner(m, fine); }, 2.5f) { Plain = 9 };
    public static readonly House Heap = new("long-heap", (m, fine, _) => { m.At = fine.At = Matrix4x4.CreateTranslation(-SweptAt); Drift(m, fine); }, 9) { Throws = false, Plain = 9 };
    public static readonly House Ground = new("long-yard", (m, fine, _) => Yard(m, fine), 24) { Throws = false };

    public static void Solids(Homestead home, Homestead kitchen, Plan plan)
    {
        void Solid(float x, float z, float wide, float deep, float low, float high) => home.Solid(plan, x, z, wide, deep, low, high); void Inner(float x, float z, float wide, float deep, float low, float high) => kitchen.Solid(plan, x, z, wide, deep, low, high);
        foreach (int s in (int[])[-1, 1]) { Solid(s * 2.0f, Gate, .40f, .40f, -.3f, 3.4f); Solid(s * 1.86f, Gate - 1.0f, .40f, 2.0f, -.3f, 3.0f); Solid(s * (Side + 2.35f) / 2, Gate, Side - 2.35f, .48f, -1, 2.0f); Solid(s * Side, (Gate + South) / 2, .48f, Gate - South, -1, 2.0f); }
        Solid(RackX, RackZ - 4.5f * Peg, .24f, 4.0f, -.2f, Pegs - .02f); foreach (float z in (float[])[1.95f, -1.95f]) Solid(RackX, RackZ - 4.5f * Peg + z, .14f, .14f, -.2f, 2.3f); Solid(3.1f, 19.6f, .95f, .72f, -.2f, .63f); foreach (float x in (float[])[LineA, LineB]) Solid(x, Line + .1f, .2f, .3f, -.2f, 2.1f); Solid(18.6f, 1.2f, .8f, .8f, -.2f, .45f); foreach (var p in Tall) Solid(p.X, p.Z, .16f, .16f, -.2f, 2.9f);
        Inner(0, -KZ, KX * 2 + .1f, .22f, -.3f, Plate); foreach (int s in (int[])[-1, 1]) Inner(s * KX, 0, .22f, KZ * 2, -.3f, Plate); Inner(-Ken, 0, .18f, KZ * 2, -.3f, Plate); Inner((KX - Ken) / 2, KZ, KX + Ken, .16f, -.3f, Plate); Inner((KX - Ken) / 2, KZ + .53f, KX + Ken + .1f, 1.06f, -.3f, KitchenF); Inner(-KX, KZ, .18f, .18f, -.3f, Plate);
        Inner(Fire.X, Fire.Z - .35f, 1.75f, 1.1f, -.2f, .64f); Inner(-KX + .34f, .9f, .60f, 2.4f, -.2f, 1.0f); Inner(0, 0, KX * 2 + 1.6f, KZ * 2 + 1.6f, 2.9f, 3.5f);
    }
}
