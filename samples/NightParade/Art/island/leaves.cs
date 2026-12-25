using System.Numerics;
using static System.MathF;

/// <summary>
/// The sheet of leaves that all plants of the cedar forest cut their cards from. Four squares: two sprays of cedar, a frond of fern beside a spray that has died, and bamboo grass.
/// </summary>
static class Leaves
{
    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    public static void Write(string path)
    {
        var sheet = new Sheet(4096, 2, false); // Each square is one unit wide. A spray of cedar is 1 m long in the world.
        Spray(sheet, new(.5f, .97f), 11, false, 1); Spray(sheet, new(1.5f, .97f), 23, false, 1); Fern(sheet, new(.27f, 1.985f)); Spray(sheet, new(.77f, 1.98f), 37, true, .62f); Sasa(sheet, new(1.5f, 1.97f));
        Console.WriteLine($"{sheet.Count} strokes"); sheet.Draw(); sheet.Write(path);
    }

    /// <summary>A spray of cedar: a twig with side twigs that hang, and each twig is a cord of awl-shaped needles that bend towards its end.</summary>
    private static void Spray(Sheet sheet, Vector2 root, int seed, bool dead, float size)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); Vector3 dark = Matter.Hex(dead ? 0x46301f : 0x18261a), green = Matter.Hex(dead ? 0x65452c : 0x2f4527), fresh = Matter.Hex(dead ? 0x8a6845 : 0x5f7040), wood = Matter.Hex(0x5a3b26);
        void Cord(Vector2 at, float turn, float length, float z, int depth, float curl)
        {
            float step = .0056f * size, r = (depth == 0 ? .0042f : depth == 1 ? .0024f : .0014f) * size; int joints = Math.Max((int)(length / step), 3); float side = R() < .5f ? 1 : -1, tint = .75f + .4f * R();
            for (int j = 0; j < joints; j++)
            {
                float t = (float)j / joints; var way = Turned(new(0, -1), turn); var next = at + way * step; float zz = z + .012f * Sin(t * 3) * size; sheet.Add(new(new(at, zz), new(next, zz), r * (1 - .7f * t), r * (1 - .7f * (t + 1f / joints)), Vector3.Lerp(wood, green, depth == 0 ? t * .8f : .5f + .5f * t), Vector3.Lerp(wood, green, depth == 0 ? t * .8f : .5f + .5f * t)));
                bool bare = depth == 0 && t < .12f;
                if (!bare) for (int q = 0; q < 5; q++)
                {
                    // Five rows of needles around the cord. Those that point at the eye look short.
                    float row = (q + (j % 2) * .5f) * Tau / 5, s = Sin(row), up = Cos(row); if (up < -.65f) continue; float l = size * (.0118f + .0050f * R()) * (1 - .45f * t * t) * (depth == 0 ? 1.1f : 1); float aside = s * (.75f + .2f * R());
                    Vector2 mid = at + Turned(way, aside) * l * .55f * (.45f + .55f * Abs(s) + .2f), tip = mid + Turned(way, aside * .35f) * l * .55f; float za = zz + up * r, zb = zz + up * l * .5f; var c0 = Vector3.Lerp(dark, green, .5f + .5f * up) * tint; var c1 = Vector3.Lerp(green, fresh, Math.Clamp(.25f + .65f * t + .25f * up, 0, 1)) * tint; float w = .0015f * size;
                    sheet.Add(new(new(at, za), new(mid, zb), w, w * .9f, c0, Vector3.Lerp(c0, c1, .6f)) { Thin = .5f, Rough = .5f }); sheet.Add(new(new(mid, zb), new(tip, zb - .001f), w * .9f, w * .15f, Vector3.Lerp(c0, c1, .6f), c1) { Thin = .8f, Rough = .5f });
                }
                if (depth < 2 && t > (depth == 0 ? .07f : .10f) && t < .96f && j % (depth == 0 ? 9 : 4) == 0)
                {
                    float left = length * (1 - t), l = depth == 0 ? Min(left * .72f + .07f * size, .42f * size) * (.70f + .5f * R()) : Min(left * .8f, .085f * size) * (.45f + .8f * R()); Cord(next, turn + side * ((depth == 0 ? .80f : .50f) + .28f * R()), l, zz + (R() - .5f) * .03f * size, depth + 1, -side * (.55f + .4f * R())); side = -side;
                }
                at = next; turn += curl * step / Max(length, .05f) + (R() - .5f) * .05f;
            }
        }
        Cord(root, 0, .88f * size, .05f, 0, .12f);
    }

    /// <summary>A frond of fern, .5 by 1 unit: a rib, leaflets on both sides, and each leaflet cut again.</summary>
    private static void Fern(Sheet sheet, Vector2 root)
    {
        var dice = new Random(4); float R() => dice.NextSingle(); Vector3 dark = Matter.Hex(0x243a18), green = Matter.Hex(0x42602a), light = Matter.Hex(0x748a40), rib = Matter.Hex(0x6a5a2c); const int Pairs = 34; const float Long = .95f; Vector2 last = root;
        for (int j = 1; j <= Pairs + 5; j++)
        {
            float t = (float)j / (Pairs + 5); var at = root + new Vector2(.02f * Sin(t * 4), -Long * t); sheet.Add(new(new(last, .02f), new(at, .02f), .0050f * (1 - .85f * t), .0050f * (1 - .85f * (t + .03f)), rib, Vector3.Lerp(rib, green, t))); last = at; if (j < 5) continue;
            float shape = Sin(PI * Pow(Math.Clamp((t - .10f) / .90f, 0, 1), .62f)); if (j > Pairs + 3) continue; float reach = .225f * Max(shape, .05f); // Widest in the lower third.
            foreach (int side in (int[])[-1, 1])
            {
                float turn = side * (1.32f - .42f * t + .06f * (R() - .5f)), l = reach * (.93f + .12f * R()), tint = .85f + .3f * R(); int bits = Math.Max((int)(l / .0125f), 2); var from = at;
                for (int q = 0; q < bits; q++)
                {
                    float s = (float)q / bits; var way = Turned(new(0, -1), turn - side * .22f * s); var next = from + way * (l / bits); float z = .016f - .006f * s; sheet.Add(new(new(from, z), new(next, z), .0021f * (1 - .7f * s), .0021f * (1 - .7f * s), Vector3.Lerp(rib, green, .4f), green)); float w = .021f * (1 - .80f * Pow(s, 1.5f)) * (.5f + .5f * Min(shape * 1.6f, 1));
                    foreach (int k in (int[])[-1, 1]) { var tip = from + Turned(way, k * (1.02f - .2f * s)) * w; var c = Vector3.Lerp(dark, light, .35f + .4f * s + .2f * t) * tint; sheet.Add(new(new(from, z - .001f), new(tip, z - .003f), .0056f * (1 - .5f * s), .0026f * (1 - .5f * s), c * .8f, c * 1.1f) { Flat = .35f, Thin = .85f, Rough = .55f }); }
                    from = next;
                }
            }
        }
    }

    /// <summary>Bamboo grass: a thin cane with broad leaves in fans. In autumn their rims turn pale.</summary>
    private static void Sasa(Sheet sheet, Vector2 root)
    {
        var dice = new Random(8); float R() => dice.NextSingle(); Vector3 green = Matter.Hex(0x35522a), light = Matter.Hex(0x5f7a42), rim = Matter.Hex(0xa89a70), cane = Matter.Hex(0x7c7a45); var tips = new List<(Vector2 At, float Turn)>(); Vector2 at = root; float turn = 0;
        for (int j = 0; j < 9; j++) { var next = at + Turned(new(0, -1), turn) * .062f; sheet.Add(new(new(at, .01f), new(next, .012f), .0052f - .0004f * j, .0048f - .0004f * j, cane, cane)); at = next; turn += (R() - .5f) * .16f; if (j >= 3) tips.Add((at, turn + (j % 2 == 0 ? 1 : -1) * (.75f + .3f * R()))); } tips.Add((at, turn));
        int layer = 0;
        foreach (var (from, lean) in tips)
        {
            float cl = from == at ? .02f : .06f + .03f * R(); var hub = from + Turned(new(0, -1), lean) * cl; sheet.Add(new(new(from, .012f), new(hub, .014f), .003f, .0022f, cane, cane)); int fan = 4 + dice.Next(3);
            for (int k = 0; k < fan; k++)
            {
                float a = lean + (k - (fan - 1) * .5f) * (.52f + .1f * R()), l = .24f + .12f * R(), wide = .030f + .010f * R(), z = .02f + .0035f * layer++, tint = .8f + .4f * R(); var p = hub; float bend = (R() - .5f) * .5f; const int Bits = 26;
                for (int q = 0; q < Bits; q++)
                {
                    float s = (q + .5f) / Bits, w = wide * Pow(Sin(PI * Pow(s, .62f)), .8f) * (1 - .15f * s); var way = Turned(new(0, -1), a + bend * s); var next = p + way * (l / Bits); var side = new Vector2(-way.Y, way.X);
                    // Broad and nearly flat: lanes beside each other, with the pale rim outside and the rib in the middle.
                    for (int lane = -5; lane <= 5; lane++) { float o = lane / 5.5f; bool edge = Abs(lane) == 5 || s > .95f; var c = (edge ? Vector3.Lerp(light, rim, .75f) : Vector3.Lerp(green, light, .25f + .3f * s + (lane % 2 == 0 ? .12f : 0) + (lane == 0 ? .3f : 0))) * tint; float zz = z - .006f * o * o + .02f * s * s * (1 - s); sheet.Add(new(new(p + side * w * o, zz), new(next + side * w * o, zz), w * .125f + .0006f, w * .125f + .0006f, c, c) { Flat = .25f, Thin = .75f, Rough = .42f }); }
                    p = next;
                }
            }
        }
    }
}
