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
        var sheet = new Sheet(2048, 2, false); // Each square is one unit wide. A spray of cedar is 1 m long in the world.
        Spray(sheet, new(.5f, .97f), 11, false, 1); Spray(sheet, new(1.5f, .97f), 23, false, 1); Fern(sheet, new(.27f, 1.985f)); Spray(sheet, new(.77f, 1.98f), 37, true, .62f); Sasa(sheet, new(1.262f, 1.97f), 8, .2f); Sasa(sheet, new(1.742f, 1.97f), 29, .55f);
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

    /// <summary>
    /// Bamboo grass, half as wide as it is high: a thin cane that bends, short twigs, and on each of them one to three leaves of uneven length. They leave the twig upward, arch over
    /// and hang by their own weight. In the cold their rims turn pale, wide on one leaf and hardly on the next, and an <paramref name="old"/> plant has torn tips and brown ones.
    /// </summary>
    private static void Sasa(Sheet sheet, Vector2 root, int seed, float old)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); Vector3 green = Matter.Hex(0x35522a), light = Matter.Hex(0x5f7a42), rim = Matter.Hex(0xb9ac86), brown = Matter.Hex(0x7a5a36), cane = Matter.Hex(0x7c7a45); Vector2 at = root; float turn = (R() - .5f) * .12f; int layer = 0;
        void Leaf(Vector2 from, float a, float side, float l, float hang)
        {
            l = Min(l, (.226f - (from.X - root.X) * side) / .84f); // Nothing may reach beyond the card.
            float wide = l * (.105f + .035f * R()), z = .02f + .0032f * layer++, tint = .72f + .5f * R(), pale = .06f + .26f * R() * R(), fold = R() < .25f ? .45f : 1, torn = R() < .35f * old ? .55f + .3f * R() : 1, dry = R() < .3f + .4f * old ? .10f + .3f * R() : 0; var p = from; const int Bits = 30;
            for (int q = 0; q < Bits; q++)
            {
                float s = (q + .5f) / Bits; if (s > torn) break; float w = wide * Pow(Sin(PI * Pow(s, .74f)), .80f) * (torn < 1 && s > torn - .08f ? .55f + .4f * R() : 1), heading = a + side * hang * s * (.55f + .75f * s), over = Math.Clamp((heading * side - 1.1f) / 1.2f, 0, 1); var way = Turned(new(0, -1), heading); var next = p + way * (l / Bits); var out_ = new Vector2(-way.Y, way.X);
                for (int lane = -5; lane <= 5; lane++)
                {
                    float o = lane / 5.5f, x = o < 0 && fold < 1 ? o * fold : o, edge = Math.Clamp((Abs(o) - (1 - pale * (.6f + .8f * R()) - Max(0, s - .75f) * .9f)) / .10f, 0, 1); var c = Vector3.Lerp(green, light, .15f + .35f * s + (lane % 2 == 0 ? .10f : 0) + (lane == 0 ? .35f : 0) + .25f * over); c = Vector3.Lerp(c, rim, .85f * edge); if (s > 1 - dry) c = Vector3.Lerp(c, brown, Min(1, (s - 1 + dry) / .06f) * (.7f + .3f * R())); if (x != o) c *= .72f;
                    float zz = z - .008f * o * o + .02f * s * (1 - s); sheet.Add(new(new(p + out_ * w * x, zz), new(next + out_ * w * x, zz), w * .125f + .0005f, w * .125f + .0005f, c * tint, c * tint) { Flat = .25f, Thin = .75f, Rough = .42f });
                }
                p = next;
            }
        }
        const int Joints = 11;
        for (int j = 0; j < Joints; j++)
        {
            var next = at + Turned(new(0, -1), turn) * .066f; sheet.Add(new(new(at, .01f), new(next, .012f), .0050f - .00032f * j, .0047f - .00032f * j, cane, cane)); at = next; turn = Math.Clamp(turn + (R() - .5f) * .20f - (at.X - root.X) * .8f, -.3f, .3f); if (j < 1 || R() < .06f) continue;
            float side = j % 2 == 0 ? 1 : -1; var hub = at + Turned(new(0, -1), turn + side * (.7f + .3f * R())) * (.02f + .03f * R()); sheet.Add(new(new(at, .012f), new(hub, .014f), .0028f, .0020f, cane, cane)); int leaves = R() < .3f ? 1 : R() < .7f ? 2 : 3;
            for (int k = 0; k < leaves; k++) { float up = side * (.45f + .55f * k + .25f * R()); Leaf(hub, up, side, (.15f + .13f * R()) * (k == 0 ? 1.1f : .9f), 1.1f + 1.0f * R() - .25f * k); }
        }
        // The youngest leaf is still half rolled and stands up.
        Leaf(at, turn + .15f, 1, .16f, .5f); Leaf(at, turn - .35f, -1, .19f, 1.3f);
    }
}
