using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// The garden before the hut. For years nobody has pulled a weed. One pulls them out in three places, draws three ridges with the hoe and puts in the seed. Then it grows by itself, by the days:
/// radish in the ridge toward the road, and behind it cucumbers that climb up their canes.
/// </summary>
internal static class OwnGarden
{
    public const int Steps = 7; private const float Half = 1.55f, Side = 1.25f; private static readonly Vector2 Mid = new(4.35f, 7.1f);
    private static float Low(float x, float z) => Mountain.Hermit.Low(Mid.X + x, Mid.Y + z) - Mountain.Hermit.Low(Mid.X, Mid.Y); private static float Dice(int k) => Maker.Dice(k, 2590);
    public static Vector3 Middle => new(Mid.X, Mountain.Hermit.Low(Mid.X, Mid.Y), Mid.Y);
    private static Vector3 At(float x, float z, float up = 0) => new(x, Low(x, z) + up, z);
    /// <summary>Where the hands are in each step, over the ground.</summary>
    public static Vector3 Works(int step) { var p = step < 3 ? At(-Half + Half * 2 * (step + .5f) / 3, .35f, .45f) : step < 6 ? At(0, Row(step - 3), .12f) : At(-.3f, .2f, .35f); return Middle + p; }
    private static float Row(int i) => .80f - .80f * i;

    /// <summary>One third of it: silver grass that has died and come again, dock, and brambles over all.</summary>
    public static readonly House[] Weeds = [.. Enumerable.Range(0, 3).Select(i => new House("own-weeds-" + i, (m, fine, _) =>
    {
        float from = -Half + i * Half * 2 / 3, wide = Half * 2 / 3; for (int c = 0; c < 24; c++)
        {
            float cx = from + wide * Dice(c + i * 50), cz = -Side + 2 * Side * (c + Dice(c + i * 50 + 20)) / 24; int n = (int)((m.Coarse ? 8 : 20) * (.4f + 1.2f * Dice(c + i * 50 + 60))); for (int k = 0; k < n; k++)
            {
                int q = k + c * 60 + i * 900; float a = Dice(q + 100) * Tau, r = .17f * Sqrt(Dice(q + 1000)), l = (.22f + .60f * Dice(q + 2000)) * (.55f + .75f * Dice(c + i * 50 + 40)); bool dry = Dice(q + 3000) < .25f + .4f * Dice(c + i * 50 + 70); var foot = At(cx + Cos(a) * r, cz + Sin(a) * r, -.02f); var way = new Vector3(Cos(a) * .55f + .25f * (Dice(q + 4500) - .5f), 1, Sin(a) * .55f + .25f * (Dice(q + 4700) - .5f));
                m.Stalk(dry ? Looks.Grey : Looks.Green, foot, foot + Vector3.Normalize(way) * l, dry ? .007f : .010f, (dry ? new Vector3(1.0f, .86f, .60f) : new(.62f, .82f, .50f)) * (.65f + .5f * Dice(q + 4000)), new(Cos(a) * .20f * l, -.16f * l, Sin(a) * .20f * l));
            }
        }
        for (int c = 0; c < 6; c++) { var foot = At(from + wide * Dice(c + i * 9 + 5000), -Side + 2 * Side * Dice(c + i * 9 + 5100)); for (int k = 0; k < 8; k++) Leaf(fine, foot + new Vector3(0, .03f, 0), k * 2.4f + c, .20f + .14f * Dice(k + c * 9 + 5200), .075f, .55f, new Vector3(1.0f, .82f, .75f) * (.7f + .4f * Dice(k + c * 9 + 5300))); m.Stalk(Looks.Cane, foot, foot + new Vector3(.05f, .62f + .2f * Dice(c + 5400), .02f), .010f, new(1.4f, .7f, .45f), new(.02f, 0, 0)); for (int k = 0; k < 40; k++) { float t = .55f + .45f * k / 40; var p = foot + new Vector3(.05f * t, (.62f + .2f * Dice(c + 5400)) * t, .02f * t); fine.Stalk(Looks.Grey, p, p + new Vector3(.035f * Cos(k * 2.4f), .012f, .035f * Sin(k * 2.4f)), .009f, new(.75f, .38f, .22f), default); } }
        for (int c = 0; c < 3; c++) { float z = -Side + 2 * Side * Dice(c + i * 5 + 5600); m.Tube(Looks.Cane, [.. Enumerable.Range(0, 9).Select(k => { float t = k / 8f; return At(from - .15f + (wide + .3f) * t, z + .3f * Sin(t * 3 + c), .02f + .42f * Sin(t * PI) + .05f * Sin(t * 9)); })], t => .006f - .003f * t, new(.9f, .6f, .5f), 6); }
    }, 1.8f) { Plain = 5 })];
    /// <summary>A leaf on its stem: it rises, spreads and hangs over at its end.</summary>
    internal static void Leaf(Maker m, Vector3 foot, float a, float l, float w, float rise, Vector3 tint) { var way = new Vector3(Cos(a), 0, Sin(a)); var side = new Vector3(-Sin(a), 0, Cos(a)); m.Sheet(Looks.Leafy, (u, v) => { float s = (u - .5f) * 2 * w * Sin(PI * Pow(v, .8f)); return foot + way * (l * v) + side * s + new Vector3(0, l * (rise * 1.5f * v - rise * 1.3f * v * v) + .25f * Abs(s) + .010f * Sin(v * 19), 0); }, m.Coarse ? 6 : 4, m.Coarse ? 9 : 6, Vector3.UnitY, (u, v) => new(u * w, v * l), (u, v) => new(tint * (.8f + .5f * Abs(u - .5f)), 1)); }

    /// <summary>The bare earth under it, still full of roots.</summary>
    public static readonly House Soil = new("own-soil", (m, fine, _) =>
    {
        m.Sheet(Looks.Doma, (u, v) => { float a = u * Tau, q = Pow(Pow(Abs(Cos(a)), 6) + Pow(Abs(Sin(a)), 6), -1 / 6f), x = Cos(a) * q * v * (Half + .1f) + .05f * Maker.Wave(u * 9, v * 3, 2591) * v, z = Sin(a) * q * v * (Side + .1f) + .05f * Maker.Wave(u * 11, v * 3, 2592) * v; return At(x, z, .045f * Smooth(1, .85f, v) - .05f * Smooth(.96f, 1, v) + .018f * Maker.Wave(x * 5, z * 5, 2593)); }, 72, 30, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * Half, Sin(u * Tau) * v * Side), (u, v) => new(new Vector3(.62f, .52f, .44f) * (.8f + .3f * Maker.Wave(u * 20, v * 7, 2594)), 1));
        for (int k = 0; k < 70; k++) { var p = At((Dice(k + 6000) * 2 - 1) * Half, (Dice(k + 6100) * 2 - 1) * Side, .03f); m.Stone(Looks.Doma, p, new Vector3(.05f, .035f, .045f) * (.5f + Dice(k + 6200)), k, .5f, new(.55f, .46f, .39f), 6); float a = Dice(k + 6300) * Tau; fine.Stalk(Looks.Grey, p, p + new Vector3(Cos(a) * .07f, .03f, Sin(a) * .07f), .003f, new(.7f, .55f, .4f), default); }
    }, 1.8f) { Throws = false };
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>What was pulled out lies at the edge, with its roots up, and dries.</summary>
    public static readonly House Heap = new("own-heap", (m, _, _) => { for (int k = 0; k < 420; k++) { float a = Dice(k + 6500) * Tau, r = .38f * Sqrt(Dice(k + 6900)), y = (.34f - .6f * r * r) * Dice(k + 7300), t = Dice(k + 7700) * Tau, l = .16f + .22f * Dice(k + 8100); var p = new Vector3(Cos(a) * r, y, Sin(a) * r); m.Stalk(k % 3 == 0 ? Looks.Green : Looks.Grey, p, p + new Vector3(Cos(t) * l, .05f * (Dice(k + 8500) - .3f), Sin(t) * l), .008f, new Vector3(.95f, .85f, .55f) * (.5f + .5f * Dice(k + 8900)), new(0, -.03f, 0)); } for (int k = 0; k < 14; k++) m.Stone(Looks.Doma, new(.35f * (Dice(k + 9000) - .5f), .26f * Dice(k + 9050), .35f * (Dice(k + 9100) - .5f)), new Vector3(.08f, .06f, .07f), k, .6f, new(.5f, .42f, .36f), 7); }, .6f);
    public static readonly House Hoe = new("own-hoe", (m, _, _) => Things.Hoe(m), .8f);
    public static readonly House[] Ridges = [.. Enumerable.Range(0, 3).Select(i => new House("own-ridge-" + i, (m, _, _) =>
    {
        m.Sheet(Looks.Doma, (u, v) => { float x = (u * 2 - 1) * (Half - .08f), end = Smooth(0, .07f, Min(u, 1 - u)), across = v * 2 - 1, up = Exp(-across * across * 3.4f); return At(x, Row(i) + across * .40f + .03f * Maker.Wave(x * 2, i, 2595), -.02f + end * (.19f * up + .022f * Maker.Wave(x * 7, across * 3 + i * 5, 2596) + .012f * Maker.Wave(x * 19, across * 9, 2597))); }, 90, 18, Vector3.UnitY, (u, v) => new(u * Half * 2, v * .85f), (u, v) => { float across = v * 2 - 1; return new(new Vector3(.52f, .43f, .36f) * (.62f + .42f * Exp(-across * across * 2.5f) + .14f * Maker.Wave(u * 40, v * 6, 2598)), 1); });
        for (int k = 0; k < 26; k++) m.Stone(Looks.Doma, At((Dice(k + i * 30 + 9200) * 2 - 1) * (Half - .15f), Row(i) + .32f * (Dice(k + i * 30 + 9300) * 2 - 1), .07f), new Vector3(.055f, .04f, .05f) * (.5f + Dice(k + 9400)), k, .5f, new(.46f, .38f, .32f), 6);
    }, 1.7f) { Throws = false })];
    /// <summary>What stands on it on the day on which it was sown, on the next, on the one after, and from the third on.</summary>
    public static readonly House[] Grows = [.. Enumerable.Range(0, 4).Select(g => new House("own-grows-" + g, (m, fine, _) =>
    {
        const float tall = 1.62f; float high = g switch { 0 => 0, 1 => .07f, 2 => .60f, _ => 1 };
        for (int r = 1; r < 3; r++)
        {
            // Two canes lean against each other over the ridge, and one lies in the forks.
            float z = Row(r); m.Spare = true; for (int c = 0; c < 6; c++) foreach (int s in (int[])[-1, 1]) { float x = -Half + .28f + c * (Half * 2 - .56f) / 5; var foot = At(x, z + s * .20f, .02f); var top = At(x + .03f * s, z - s * .05f, tall + .10f * Dice(c + r * 9 + s + 9500)); m.Bamboo(Looks.Bamboo, foot, top, .0095f, new Vector3(1.15f, 1.02f, .74f) * (.8f + .3f * Dice(c + r * 7 + 9600)), 7); if (s > 0) m.Lash(Looks.Rope, At(x, z, tall - .10f), Vector3.UnitY, .024f, .004f, 3, false); }
            m.Bamboo(Looks.Bamboo, At(-Half + .12f, z, tall - .06f), At(Half - .12f, z, tall - .05f), .010f, new(1.1f, .98f, .7f), 7); if (g == 0) continue;
            for (int c = 0; c < 6; c++) foreach (int s in (int[])[-1, 1])
            {
                int k = (c * 2 + (s + 1) / 2 + r * 20) * 50; float x = -Half + .28f + c * (Half * 2 - .56f) / 5, l = high * (.85f + .25f * Dice(k)); Vector3 Vine(float t) { float a = t * 9 + k; return At(x + .035f * Cos(a) + .05f * t * Sin(t * 5 + k), z + s * (.20f - .24f * t * l), .03f + t * l * tall); }
                if (g > 1) m.Tube(Looks.Green, [.. Enumerable.Range(0, 11).Select(i => Vine(i / 10f))], t => .0055f - .003f * t, new(.8f, 1.05f, .7f), 6); int leaves = g == 1 ? 3 : (int)((m.Coarse ? 20 : 28) * l); for (int i = 0; i < leaves; i++) { float t = g == 1 ? 1 : (i + .5f) / leaves, a = i * 2.4f + k, big = (m.Coarse ? 1.22f : 1) * (g == 1 ? .028f : .115f * (1 - .45f * t)) * (.75f + .5f * Dice(k + i + 1)); var p = Vine(t); var way = new Vector3(Cos(a), .15f, Sin(a) + s * .7f); Broad(m, p, Vector3.Normalize(way), big, g == 1 ? .02f : .08f, new Vector3(.95f, 1.15f, .72f) * (.62f + .55f * Dice(k + i + 25))); }
                if (g < 2) continue; for (int i = 0; i < (g == 2 ? 2 : 4); i++) { var p = Vine(.35f + .16f * i + .1f * Dice(k + i + 60)) + new Vector3(.04f * (Dice(k + i + 70) - .5f), 0, s * .06f); for (int f = 0; f < 5; f++) { float a = f * Tau / 5; fine.Stalk(Looks.Flower, p, p + new Vector3(Cos(a) * .026f, .006f, s * .012f + Sin(a) * .026f), .020f, new(1.9f, 1.35f, .10f), new(0, .006f, 0)); } }
                if (g == 3 && Dice(k + 80) < .72f) { var p = Vine(.30f + .3f * Dice(k + 81)) + new Vector3(0, -.13f, s * .055f); var hangs = Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateRotationY(k) * Matrix4x4.CreateTranslation(p); var fruit = new Maker(); Tale.Cucumber.Grow(fruit, .20f + .05f * Dice(k + 82), k % 90); m.Join(fruit.Less(m.Coarse ? .05f : .16f), hangs); }
            }
        }
        if (g == 0) return; for (int c = 0; c < 15; c++) { var foot = At(-Half + .22f + c * (Half * 2 - .44f) / 14, Row(0) + .05f * (Dice(c + 9700) - .5f), .165f); if (g == 3) m.Tube(Looks.Flour, [foot - new Vector3(0, .05f, 0), foot + new Vector3(0, .05f, 0)], q => .028f - .008f * q, new(.66f, .66f, .56f), 10, null, 0, true); int n = g == 1 ? 2 : 9; for (int i = 0; i < n; i++) Leaf(m, foot + new Vector3(0, g == 3 ? .045f : 0, 0), i * 2.4f + c, g switch { 1 => .035f, 2 => .15f, _ => .27f } * (.75f + .5f * Dice(i + c * 9 + 9750)), g switch { 1 => .014f, 2 => .030f, _ => .044f }, 1.1f, new Vector3(1.0f, 1.25f, .75f) * (.75f + .5f * Dice(i + c * 9 + 9900))); }
    }, 1.9f) { Plain = 5 })];
    /// <summary>The leaf of a cucumber: five blunt corners, on a stem, and it hangs a little.</summary>
    private static void Broad(Maker m, Vector3 at, Vector3 way, float r, float stem, Vector3 tint) { var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var up = Vector3.Cross(side, way); var c = at + way * stem + new Vector3(0, stem * .3f, 0); m.Stalk(Looks.Green, at, c, .004f, new(.8f, 1, .7f), default); m.Sheet(Looks.Leafy, (u, v) => { float a = u * Tau, q = v * r * (.86f + .16f * Cos(a * 5) + .05f * Cos(a * 15)) * (1 - .35f * Pow(Max(0, -Cos(a)), 6)); return c + way * (Cos(a) * q + r * .55f) + side * (Sin(a) * q) + up * (.12f * q * Sin(a * 5) - q * q / r * .35f) - new Vector3(0, .30f * (Cos(a) * q + r * .6f), 0); }, m.Coarse ? 5 : 9, m.Coarse ? 1 : 2, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * r, Sin(u * Tau) * v * r), (_, v) => new(tint * (1.2f - .35f * v), 1)); }
    /// <summary>Before the door of Granny Suma: seed in small bags of paper.</summary>
    public static readonly House Seeds = new("own-seed-stall", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .17f, 0, 0), new(s * .17f, .30f, 0), .24f, .025f, Vector3.UnitZ, new(.7f)); m.Timber(Looks.Cedar, new(-.24f, .315f, 0), new(.24f, .315f, 0), .28f, .026f, Vector3.UnitZ, new(.85f, .78f, .7f)); Things.Put(m, new(0, .33f, 0), 0, q => Things.Basket(q, .15f, .07f));
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .034f * Sqrt(i); var p = Matrix4x4.CreateRotationX(-.5f + .5f * Dice(i + 9950)) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(Cos(a) * r, .385f + .012f * Dice(i + 9960), Sin(a) * r); m.Box(Looks.Sheet, new(.055f, .085f, .014f), p, new Vector3(1.1f, 1.02f, .86f) * (.8f + .3f * Dice(i + 9970)), .003f); }
        OwnDoor.Priced(m, new(.34f, 0, -.04f), "六文");
    }, 1);
    public static House[] Pieces => [.. Weeds, Soil, Heap, Hoe, .. Ridges, .. Grows, Seeds];

    /// <param name="done">Three places without weeds, three ridges, and sown.</param>
    /// <param name="days">Since it was sown.</param>
    public static void Draw(Canvas canvas, Matrix4x4 here, int done, int days, float pulls)
    {
        var at = Matrix4x4.CreateTranslation(Middle) * here; for (int i = Math.Min(done, 3); i < 3; i++) Weeds[i].Draw(canvas, at);
        // The last ones that were pulled still lift out of the earth.
        if (done is > 0 and < 4 && pulls < 1) Weeds[done - 1].Draw(canvas, Matrix4x4.CreateScale(1 - .5f * pulls, 1 - .35f * pulls, 1 - .5f * pulls) * Matrix4x4.CreateTranslation(1.2f * pulls * pulls, .55f * Sin(pulls * PI), 0) * at, moves: true);
        if (done > 0) { Soil.Draw(canvas, at); float s = .55f + .22f * Math.Min(done, 3); Heap.Draw(canvas, Matrix4x4.CreateScale(s) * Matrix4x4.CreateTranslation(At(Half + .55f, -.4f)) * at); }
        for (int i = 0; i < Math.Clamp(done - 3, 0, 3); i++) Ridges[i].Draw(canvas, at); if (done >= Steps) Grows[Math.Clamp(days, 0, 3)].Draw(canvas, at);
        Hoe.Draw(canvas, Matrix4x4.CreateRotationX(-.14f) * Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(At(-Half - .24f, -.5f, .02f)) * at);
    }
}
