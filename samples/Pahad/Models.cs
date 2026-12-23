using System.Numerics;
using Mantis.Core;
using static System.MathF;

namespace MantisProject;

/// <summary>Every model in the village, built from code when the game starts. Fronts look south, toward +Z.</summary>
internal static class Models
{
    private const uint Timber = 0x5a3622, Dark = 0x3a2217, Pale = 0x9c7448, Marigold = 0xffa41c, Rust = 0xb5482a;

    private static void Marigolds(Craft c, Vector3 from, Vector3 to, float sag, int count, float size = .055f)
    {
        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            var at = Vector3.Lerp(from, to, t) - new Vector3(0, 4 * sag * t * (1 - t), 0);
            c.With(Stuff.Leaf, i % 5 == 4 ? 0xd8401au : Marigold, .15f);
            c.Ball(at, new(size), 6, 4);
        }
    }

    private static void Plinth(Craft c, float wide, float deep, float high, float down = 2.4f)
    {
        c.With(Stuff.Earth, 0x8d7a62);
        c.Box(new(0, (high - down) / 2 - .02f, 0), new(wide - .16f, high + down, deep - .16f), .04f);
        for (int side = 0; side < 4; side++)
        {
            float across = side % 2 == 0 ? wide : deep, out_ = side % 2 == 0 ? deep : wide;
            using (c.Move(0, 0, 0, side * PI / 2)) c.Wall(new(-across / 2, -down, out_ / 2 - .1f), new(across / 2, -down, out_ / 2 - .1f), high + down, .24f, course: .22f);
        }
        c.With(Stuff.Stone, 0xa59b8b);
        for (float x = -wide / 2 + .3f; x < wide / 2; x += .6f)
            c.Box(new(x, high, deep / 2 - .12f), new(.57f, .08f, .4f), .03f, .012f);
    }

    private static void Door(Craft c, float x, float z, float floor, float wide, float high, uint rgb)
    {
        c.With(Stuff.Wood, Dark);
        c.Box(new(x, floor + high / 2, z - .04f), new(wide, high, .06f), 0);
        c.With(Stuff.Wood, rgb, .05f);
        for (int leaf = -1; leaf <= 1; leaf += 2)
        {
            c.Box(new(x + leaf * wide * .25f, floor + high / 2, z + .01f), new(wide * .47f, high - .04f, .06f), .02f);
            c.Box(new(x + leaf * wide * .25f, floor + high * .7f, z + .05f), new(wide * .3f, high * .36f, .03f), .012f);
            c.Box(new(x + leaf * wide * .25f, floor + high * .25f, z + .05f), new(wide * .3f, high * .32f, .03f), .012f);
        }
        Frame(c, x, z, floor + high / 2, wide, high, sill: false);
        c.With(Stuff.Gold, 0xc9973a);
        c.Ball(new(x + .06f, floor + high * .5f, z + .07f), new(.03f), 6, 4);
    }

    // Frames reach past the opening at the top, as on every old house in the hills.
    private static void Frame(Craft c, float x, float z, float y, float wide, float high, bool sill = true)
    {
        c.With(Stuff.Wood, Timber, .08f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) c.Box(new(x + s * (wide / 2 + .05f), y, z + .05f), new(.11f, high + .06f, .15f), .02f);
        c.Box(new(x, y + high / 2 + .08f, z + .06f), new(wide + .62f, .14f, .2f), .025f);
        c.Box(new(x, y + high / 2 + .19f, z + .05f), new(wide + .38f, .08f, .16f), .02f);
        if (sill) c.Box(new(x, y - high / 2 - .06f, z + .07f), new(wide + .5f, .11f, .22f), .025f);
    }

    private static void Window(Craft c, float x, float z, float y, float wide, float high)
    {
        c.With(Stuff.Glow, 0xffb45a);
        c.Face([new(x - wide / 2, y - high / 2, z), new(x + wide / 2, y - high / 2, z), new(x + wide / 2, y + high / 2, z), new(x - wide / 2, y + high / 2, z)], c.Next());
        Frame(c, x, z, y, wide, high);
        c.With(Stuff.Wood, Timber, .08f);
        for (int i = 1; i < 4; i++) c.Box(new(x - wide / 2 + wide * i / 4, y, z + .03f), new(.035f, high, .04f), 0);
        for (int i = 1; i < 4; i++) c.Box(new(x, y - high / 2 + high * i / 4, z + .035f), new(wide, .035f, .04f), 0);
    }

    private static void Gable(Craft c, float wide, float deep, float wall, float rise, float eave, Stuff stuff, uint roof, uint gable)
    {
        float run = deep / 2 + eave, foot = wall - rise * eave / (deep / 2 + eave) * .9f;
        // The ends under the roof.
        c.With(Stuff.Plaster, gable);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            float x = s * wide / 2;
            Vector3 a = new(x, wall - .02f, deep / 2), b = new(x, wall - .02f, -deep / 2), top = new(x, wall + rise * .84f, 0);
            c.Face(s > 0 ? [a, b, top] : [b, a, top], .5f);
            c.With(Stuff.Wood, Timber);
            c.Beam(new(x + s * .3f, foot + .02f, run - .1f), new(x + s * .3f, wall + rise - .1f, 0), .09f, .13f);
            c.Beam(new(x + s * .3f, foot + .02f, -run + .1f), new(x + s * .3f, wall + rise - .1f, 0), .09f, .13f);
            c.With(Stuff.Plaster, gable);
        }
        bool straw = stuff == Stuff.Thatch;
        float thick = straw ? .2f : .055f, full = wide + .85f;
        c.With(Stuff.Wood, Dark);
        // A dark board under the tiles keeps light out.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 a = new(-full / 2 + .04f, foot, s * run), b = new(full / 2 - .04f, foot, s * run), d = new(full / 2 - .04f, wall + rise, 0), e = new(-full / 2 + .04f, wall + rise, 0);
            c.Face(s > 0 ? [a, b, d, e] : [b, a, e, d], .2f);
            c.Open = .35f;
            c.Face(s > 0 ? [e, d, b, a] : [d, e, a, b], .2f);
            c.Open = 1;
            using (c.Move(0, foot, s * run, s > 0 ? 0 : PI)) c.Slope(full, full, run, wall + rise - foot, stuff, roof, straw ? 6 : 9, straw ? .3f : .46f, thick);
            for (float x = -wide / 2; x <= wide / 2 + .01f; x += wide / 6)
            {
                c.With(Stuff.Wood, Timber);
                c.Beam(new(x, foot - .05f, s * (run - .02f)), new(x, wall + .02f, s * deep / 2), .07f, .09f);
            }
        }
        // The ridge.
        for (float x = -full / 2 + .2f; x < full / 2; x += .4f)
        {
            c.With(stuff, roof, .15f);
            c.Box(new(x, wall + rise + (straw ? .16f : .07f), 0), new(.42f, straw ? .2f : .09f, straw ? .5f : .3f), straw ? .08f : .03f, .015f);
        }
    }

    private static void Pot(Craft c, float x, float y, float z, float size, uint rgb = 0xa3532d)
    {
        c.With(Stuff.Plaster, rgb, .15f);
        using (c.Move(x, y, z, 0, size)) c.Turn([new(.5f, 0), new(.95f, .45f), new(1, .8f), new(.55f, 1.35f), new(.5f, 1.5f), new(.68f, 1.62f), new(.4f, 1.55f)], 9);
    }

    /// <summary>A house in the hills: ochre below, white or blue above, with a veranda, maize under the eave and a low yard wall.</summary>
    public static Craft House(int kind)
    {
        var c = new Craft(100 + kind);
        const float wide = 4.4f, deep = 3, floor = .42f, wall = 2.95f;
        Plinth(c, wide + .9f, deep + 1.3f, floor);
        var (low, high, door) = kind switch { 0 => (0xb0532bu, 0xf0e6d2u, 0x2f6f63u), 1 => (0x5b86a6u, 0xf2ecdeu, 0x8c3a24u), _ => (0xc0793au, 0xefe0c2u, 0x2f5c84u) };
        c.With(Stuff.Plaster, high);
        c.Box(new(0, (floor + wall) / 2 + .3f, -.3f), new(wide, wall - floor - .6f, deep), .07f);
        c.With(Stuff.Plaster, low);
        c.Box(new(0, floor + .42f, -.3f), new(wide + .07f, .9f, deep + .07f), .05f);
        float front = deep / 2 - .3f;
        Door(c, -.15f, front + .02f, floor, .92f, 1.75f, door);
        Window(c, -1.45f, front + .02f, floor + 1.4f, .68f, .8f);
        Window(c, 1.3f, front + .02f, floor + 1.4f, .68f, .8f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            using (c.Move(s * wide / 2, 0, -.3f, s * PI / 2)) Window(c, 0, .02f, floor + 1.45f, .6f, .7f);
        using (c.Move(0, 0, -.3f))
            Gable(c, wide, deep, wall, 1.35f, 1.0f, kind == 2 ? Stuff.Thatch : Stuff.Slate, kind == 2 ? 0xa58a5au : kind == 1 ? 0x72706du : 0x7d6a5cu, high);
        // Veranda posts and their beam.
        c.With(Stuff.Wood, Timber, .1f);
        c.Beam(new(-wide / 2 - .1f, 2.56f, front + .8f), new(wide / 2 + .1f, 2.56f, front + .8f), .12f, .14f);
        for (int i = 0; i < 4; i++)
        {
            float x = -wide / 2 + wide * i / 3;
            c.Box(new(x, floor + .12f, front + .8f), new(.24f, .24f, .24f), .03f);
            c.Box(new(x, 1.5f, front + .8f), new(.12f, 2.05f, .12f), .02f);
            c.Box(new(x, 2.42f, front + .8f), new(.42f, .12f, .14f), .04f);
        }
        // Maize hangs to dry.
        for (int bunch = 0; bunch < 3; bunch++)
            for (int i = 0; i < 9; i++)
            {
                c.With(Stuff.Leaf, 0xe8a92c, .18f);
                c.Ball(new(-1.9f + bunch * 1.75f + c.Wobble(.12f), 2.33f - .055f * i + c.Wobble(.03f), front + .8f + c.Wobble(.08f)), new(.05f, .11f, .05f), 6, 4);
            }
        Marigolds(c, new(-.72f, floor + 1.86f, front + .2f), new(.42f, floor + 1.86f, front + .2f), .14f, 13, .045f);
        Pot(c, 1.9f, floor, front + .45f, .2f);
        Pot(c, 1.52f, floor, front + .4f, .15f, 0x8d6a48);
        // Firewood by the wall.
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < 6 - row % 2; i++)
            {
                c.With(Stuff.Wood, 0x8a6440, .25f);
                using (c.Move(Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(-2.55f - .02f * i, floor + .09f + row * .15f, -1.35f + i * .19f + row % 2 * .09f)))
                    c.Turn([new(0, -.3f), new(.085f, -.3f), new(.085f, .3f), new(0, .3f)], 6);
            }
        c.With(Stuff.Stone, 0xa59b8b);
        c.Box(new(-.15f, .14f, deep / 2 + .85f), new(1.15f, .28f, .42f), .05f, .02f);
        return c;
    }

    /// <summary>A round-cornered paddy behind a stone bank. The crop and its water are separate, because they change.</summary>
    public static Craft Field()
    {
        var c = new Craft(200);
        Rim((x, z, turn, along) =>
        {
            for (float y = -2.4f; y < .1f; y += .24f)
            {
                c.With(Stuff.Stone, 0x978a78, .16f);
                c.Open = Math.Clamp(.75f + .3f * y, .5f, 1);
                using (c.Move(x, 0, z, turn)) c.Box(new(c.Wobble(.05f), y + .12f, c.Wobble(.03f)), new(along * c.Next(.94f, 1.02f), .23f, .34f), .045f, .02f);
            }
            c.Open = 1;
            c.With(Stuff.Leaf, 0x7c8b3a, .2f);
            using (c.Move(x * .97f, .16f, z * .97f, turn)) c.Box(default, new(along * 1.05f, .16f, .42f), .07f, .03f);
        });
        c.With(Stuff.Earth, 0x5c412c);
        Vector3[] rim = Outline(0, .06f);
        for (int i = 0; i < rim.Length; i++) c.Face([new(0, .06f, 0), rim[i], rim[(i + 1) % rim.Length]], .4f, Vector3.UnitY);
        return c;
    }

    public const float FieldWide = 3.3f, FieldDeep = 2.35f;
    private static Vector3[] Outline(float inset, float y)
    {
        var points = new Vector3[28];
        for (int i = 0; i < points.Length; i++)
        {
            float a = -Tau * i / points.Length, cos = Cos(a), sin = Sin(a);
            float r = Pow(Pow(Abs(cos), 3.6f) + Pow(Abs(sin), 3.6f), -1 / 3.6f);
            points[i] = new(cos * r * (FieldWide - inset), y, sin * r * (FieldDeep - inset));
        }
        return points;
    }

    private static void Rim(Action<float, float, float, float> each)
    {
        var points = Outline(0, 0);
        for (int i = 0; i < points.Length; i++)
        {
            var (a, b) = (points[i], points[(i + 1) % points.Length]);
            var way = b - a;
            int parts = Math.Max(1, (int)Round(way.Length() / .5f));
            for (int p = 0; p < parts; p++)
            {
                var at = Vector3.Lerp(a, b, (p + .5f) / parts);
                each(at.X, at.Z, Atan2(-way.Z, way.X), way.Length() / parts);
            }
        }
    }

    public static Craft FieldWater()
    {
        var c = new Craft(201);
        c.With(Stuff.Water, 0x20362c);
        var rim = Outline(.12f, .13f);
        for (int i = 0; i < rim.Length; i++) c.Face([new(0, .13f, 0), rim[i], rim[(i + 1) % rim.Length]], .5f, Vector3.UnitY);
        return c;
    }

    /// <summary>Rice in rows. Height is one at the tips, so an instance can grow it.</summary>
    public static Craft Rice()
    {
        var c = new Craft(202);
        for (float z = -FieldDeep + .35f; z < FieldDeep - .2f; z += .34f)
            for (float x = -FieldWide + .35f; x < FieldWide - .2f; x += .3f)
            {
                if (Pow(Abs(x) / (FieldWide - .25f), 3.6f) + Pow(Abs(z) / (FieldDeep - .25f), 3.6f) > 1) continue;
                float px = x + c.Wobble(.06f), pz = z + c.Wobble(.05f);
                for (int i = 0; i < 5; i++)
                {
                    float a = c.Next(0, Tau), lean = c.Next(.08f, .2f), high = c.Next(.65f, 1);
                    Vector3 way = new(Cos(a), 0, Sin(a)), side = new Vector3(-way.Z, 0, way.X) * .024f, foot = new(px, .1f, pz);
                    c.With(Stuff.Leaf, 0x93ad3e, .2f);
                    c.Open = .55f;
                    c.Face([foot - side, foot + side, foot + way * lean * .55f + new Vector3(0, high * .7f, 0) + side * .7f, foot + way * lean + new Vector3(0, high, 0), foot + way * lean * .55f + new Vector3(0, high * .7f, 0) - side * .7f], c.Next(), new(way.X * .3f, 1, way.Z * .3f));
                }
            }
        c.Open = 1;
        return c;
    }

    internal static void Goat(Craft c, float x, float z, float turn, uint rgb, float size = 1)
    {
        using (c.Move(x, 0, z, turn, size))
        {
            c.With(Stuff.Skin, rgb);
            c.Ball(new(0, .52f, 0), new(.21f, .22f, .4f));
            c.Ball(new(0, .74f, .4f), new(.1f, .22f, .12f), 8, 5);
            c.Ball(new(0, .92f, .54f), new(.09f, .09f, .17f), 8, 5);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            {
                foreach (float at in (ReadOnlySpan<float>)[-.26f, .26f]) c.Post(new(s * .12f, 0, at), .42f, .035f, 6, .05f);
                c.Ball(new(s * .11f, .92f, .44f), new(.07f, .025f, .04f), 6, 4);
            }
            c.With(Stuff.Wood, 0x3a332b);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1]) c.Beam(new(s * .04f, .98f, .5f), new(s * .09f, 1.16f, .36f), .035f);
        }
    }

    internal static void Buffalo(Craft c)
    {
        c.With(Stuff.Skin, 0x3b3431);
        c.Ball(new(0, .62f, 0), new(.42f, .4f, .8f), 12, 8);
        c.Ball(new(0, .78f, .74f), new(.24f, .28f, .34f), 10, 6);
        c.Ball(new(0, .82f, 1.12f), new(.17f, .17f, .27f), 9, 6);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            foreach (float at in (ReadOnlySpan<float>)[-.5f, .5f]) c.Post(new(s * .25f, -.1f, at), .5f, .1f, 7, .13f);
            c.Ball(new(s * .24f, .88f, .92f), new(.14f, .04f, .07f), 6, 4);
            c.With(Stuff.Wood, 0x8a7d6a);
            c.Beam(new(s * .12f, 1, .98f), new(s * .42f, 1.06f, .84f), .07f);
            c.Beam(new(s * .42f, 1.06f, .84f), new(s * .5f, 1.2f, .62f), .05f);
            c.With(Stuff.Skin, 0x3b3431);
        }
        // An egret rides along.
        c.With(Stuff.Plaster, 0xf4f1e8);
        c.Ball(new(0, 1.18f, -.15f), new(.08f, .1f, .17f), 8, 5);
        c.Beam(new(0, 1.24f, -.02f), new(0, 1.46f, .03f), .035f);
        c.Ball(new(0, 1.48f, .06f), new(.035f, .035f, .06f), 6, 4);
        c.With(Stuff.Gold, 0xe0a040);
        c.Beam(new(0, 1.47f, .1f), new(0, 1.46f, .2f), .018f);
    }

    /// <summary>An open shed with straw on top, hay on a rack, and goats.</summary>
    public static Craft Shed()
    {
        var c = new Craft(300);
        Plinth(c, 4.1f, 3.3f, .18f);
        c.With(Stuff.Wood, 0x76512f, .15f);
        foreach (float x in (ReadOnlySpan<float>)[-1.7f, 0, 1.7f])
        {
            c.Beam(new(x, .15f, 1.2f), new(x + c.Wobble(.05f), 2, 1.2f), .13f);
            c.Beam(new(x, .15f, -1.2f), new(x + c.Wobble(.05f), 2, -1.2f), .13f);
        }
        c.Wall(new(-1.8f, .18f, -1.25f), new(1.8f, .18f, -1.25f), 1.4f, .28f);
        using (c.Move(0, 0, 0)) c.Wall(new(-1.8f, .18f, 1), new(-1.8f, .18f, -1.2f), 1, .28f);
        Gable(c, 3.6f, 2.4f, 2, 1.05f, .5f, Stuff.Thatch, 0x9c8354, 0x7a5a38);
        for (int i = 0; i < 60; i++)
        {
            c.With(Stuff.Thatch, 0xbfa05c, .2f);
            var at = new Vector3(1 + c.Wobble(.5f), .35f + c.Next(0, .5f), -.65f + c.Wobble(.3f));
            c.Beam(at, at + new Vector3(c.Wobble(.35f), c.Next(-.1f, .25f), c.Wobble(.35f)), .05f);
        }
        using (c.Move(0, .18f, 0))
        {
            Goat(c, -.7f, .35f, .6f, 0xe9e0cf);
            Goat(c, .45f, .5f, -.4f, 0x6b4a33, .9f);
            Goat(c, -.05f, -.35f, 2.4f, 0x2f2a28, .7f);
        }
        // A cone of straw around a pole, as stands beside every shed.
        using (c.Move(2.75f, 0, .5f))
        {
            c.With(Stuff.Wood, Pale);
            c.Post(new(0, -.4f, 0), 2.9f, .05f);
            for (int row = 0; row < 7; row++)
                for (int i = 0; i < 16; i++)
                {
                    float a = Tau * (i + .5f * (row & 1)) / 16, r = .78f * (1 - row / 7.6f), y = .1f + row * .3f;
                    c.With(Stuff.Thatch, 0xbfa05c, .2f);
                    c.Beam(new(Cos(a) * (r + .1f), y - .2f, Sin(a) * (r + .1f)), new(Cos(a) * r * .8f, y + .3f, Sin(a) * r * .8f), .3f * (1 - row / 11f), .1f, .04f);
                }
        }
        return c;
    }

    public static Craft Trunk(int seed, float height, float girth, int limbs, bool sacred)
    {
        var c = new Craft(seed);
        c.With(Stuff.Wood, 0x7b5c40);
        for (int i = 0; i < (sacred ? 9 : 0); i++)
        {
            // Roots that run into the trunk.
            float a = Tau * i / 9 + c.Wobble(.2f);
            float far = c.Next(1.7f, 2.3f), rise = height * c.Next(.13f, .22f);
            Vector3 P(float r, float y) => new(Cos(a) * girth * r, y, Sin(a) * girth * r);
            c.Beam(P(far, -.2f), P(1.25f, rise * .34f), girth * .34f, girth * .3f, girth * .1f);
            c.Beam(P(1.3f, rise * .3f), P(.62f, rise), girth * .46f, girth * .4f, girth * .14f);
        }
        c.Turn([new(girth * 1.3f, -.2f), new(girth * .98f, height * .1f), new(girth * .8f, height * .26f), new(girth * .72f, height * .42f), new(girth * .84f, height * .56f), new(girth * .35f, height * .74f)], sacred ? 14 : 8);
        for (int i = 0; i < limbs; i++)
        {
            float a = Tau * i / limbs + c.Wobble(.25f), reach = height * c.Next(.3f, .45f), y = height * c.Next(.42f, .6f);
            Vector3 from = new(Cos(a) * girth * .4f, y, Sin(a) * girth * .4f), mid = new(Cos(a) * reach * .55f, y + height * .16f, Sin(a) * reach * .55f), end = new(Cos(a + .15f) * reach, y + height * c.Next(.24f, .36f), Sin(a + .15f) * reach);
            c.Beam(from, mid, girth * .42f, girth * .42f, sacred ? girth * .12f : 0);
            c.Beam(mid, end, girth * .26f, girth * .26f, sacred ? girth * .08f : 0);
        }
        if (sacred)
        {
            // Red and yellow thread, wound around by everybody who asked for something.
            for (int i = 0; i < 9; i++)
            {
                c.With(Stuff.Cloth, i % 3 == 1 ? 0xf3a71bu : 0xc62a1f, .1f);
                float y = height * .16f + i * .07f, r = girth * float.Lerp(.9f, .84f, i / 9f);
                using (c.Move(Matrix4x4.CreateRotationX(c.Wobble(.05f)) * Matrix4x4.CreateTranslation(0, y, 0))) c.Turn([new(r, 0), new(r + .05f, .02f), new(r + .05f, .05f), new(r, .07f)], 14);
            }
        }
        return c;
    }

    public static Craft Crown(int seed, float height, float spread, int leaves, float size, uint rgb, int lumps, uint? bloom = null, float low = 0)
    {
        var c = new Craft(seed);
        var centers = new (Vector3 At, float Radius)[lumps];
        for (int i = 0; i < lumps; i++)
        {
            float a = i * 2.4f + c.Wobble(.2f), r = spread * Sqrt((i + .3f) / lumps) * .72f;
            centers[i] = (new(Cos(a) * r, height * (.88f - .24f * r / spread - low * .5f * (i % 3) / 2 * (r / spread)) + c.Wobble(height * .07f), Sin(a) * r), spread * c.Next(.24f, .36f));
        }
        var core = new Vector3(0, height * .68f, 0);
        for (int i = 0; i < leaves; i++)
        {
            var (at, radius) = centers[i % lumps];
            Vector3 way;
            do way = new(c.Wobble(1), c.Wobble(1), c.Wobble(1)); while (way.LengthSquared() is > 1 or < .01f);
            way = Vector3.Normalize(way);
            // Each limb carries its own cushion of leaves, flat below, with dark gaps between the cushions.
            if (way.Y < 0) way.Y *= .45f;
            float deep = 1 - .55f * c.Next() * c.Next();
            var p = at + way * new Vector3(1, .86f, 1) * radius * deep;
            float covered = 1;
            foreach (var (other, size2) in centers)
            {
                float inside = 1 - Vector3.Distance(p, other) / size2;
                if (other != at && inside > 0) covered -= .75f * inside;
            }
            if (covered < .5f && c.Next() < .7f) continue;
            float light = (.5f + .5f * way.Y) * .6f + .4f * Math.Clamp((p.Y - core.Y) / (height * .3f) + .3f, 0, 1);
            c.Open = Math.Clamp((.2f + .85f * light) * deep * covered, .08f, 1);
            c.With(Stuff.Leaf, bloom is { } flower && c.Next() < .42f ? flower : rgb, .2f);
            c.Leaf(p, Vector3.Lerp(at, core, .25f), size * c.Next(.7f, 1.25f));
        }
        c.Open = 1;
        return c;
    }

    public static Craft PipalTrunk() => Trunk(41, 5.4f, .3f, 5, true);
    public static Craft PipalCrown() => Crown(42, 5.4f, 2.7f, 6000, .13f, 0x64902f, 17);
    public static Craft OldTrunk() => Trunk(31, 8.6f, .62f, 8, true);
    public static Craft OldCrown() => Crown(32, 8.6f, 5.5f, 21000, .155f, 0x5b862c, 34);

    /// <summary>The stone seat around the old tree, where the village meets.</summary>
    public static Craft Chautari()
    {
        var c = new Craft(400);
        foreach (var (radius, low, high) in (ReadOnlySpan<(float, float, float)>)[(3.7f, -1, .42f), (2.65f, .3f, .95f)])
        {
            c.With(Stuff.Stone, 0x9c9284);
            c.Turn([new(radius - .12f, low), new(radius - .12f, high - .04f), new(0, high - .04f)], 28, false);
            for (float y = low; y < high - .1f; y += .24f)
                for (int i = 0; i < 40; i++)
                {
                    float a = Tau * (i + (int)(y * 10) % 2 * .5f) / 40;
                    c.With(Stuff.Stone, 0x9c9081, .15f);
                    using (c.Move(Cos(a) * (radius - .1f), y + .12f, -Sin(a) * (radius - .1f), a + PI / 2)) c.Box(default, new(Tau * radius / 40 - .02f, .225f, .3f), .04f, .02f);
                }
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 26; i++)
                {
                    float a = Tau * (i + ring * .5f) / 26, r = radius - .22f - ring * .52f;
                    c.With(Stuff.Stone, 0xb0a594, .1f);
                    using (c.Move(Cos(a) * r, high, -Sin(a) * r, a + PI / 2)) c.Box(default, new(Tau * r / 26 - .025f, .1f, .5f), .03f, .012f);
                }
        }
        // Steps to the south, and a small shrine with its lamp and flowers.
        for (int i = 0; i < 3; i++)
        {
            c.With(Stuff.Stone, 0xaca08e, .1f);
            c.Box(new(0, .1f + i * .28f - .1f, 4.15f - i * .42f), new(1.7f, .3f, .5f), .04f, .02f);
        }
        using (c.Move(1.25f, .95f, 1.4f, .35f))
        {
            c.With(Stuff.Stone, 0x8f8375);
            c.Box(new(0, .3f, 0), new(.6f, .6f, .5f), .04f);
            c.With(Stuff.Glow, 0xff9a3c);
            c.Box(new(0, .3f, .245f), new(.28f, .34f, .03f), 0);
            c.With(Stuff.Stone, 0x7e7468);
            c.Turn([new(.5f, .6f), new(.42f, .7f), new(.16f, .95f), new(.05f, 1.1f), new(0, 1.12f)], 4, false, PI / 4);
            Marigolds(c, new(-.32f, .62f, .3f), new(.32f, .62f, .3f), .12f, 10, .04f);
        }
        Marigolds(c, new(-2.4f, .92f, 1.25f), new(-.8f, .92f, 2.6f), .1f, 26, .05f);
        return c;
    }

    // A square roof with four slopes, tiles and turned-up corners.
    private static void Tier(Craft c, float y, float half, float top, float rise, uint rgb, int rows)
    {
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 0, 0, side * PI / 2))
            {
                c.With(Stuff.Wood, 0x4a2a1c);
                c.Open = .4f;
                c.Face([new(-half, y, half), new(-top, y + rise, top), new(top, y + rise, top), new(half, y, half)], .3f);
                c.Open = 1;
                c.Face([new(-half, y, half), new(half, y, half), new(top, y + rise, top), new(-top, y + rise, top)], .3f);
                using (c.Move(0, y, half)) c.Slope(2 * half, 2 * top, half - top, rise, Stuff.Brick, rgb, rows, .22f, .06f);
                c.With(Stuff.Gold, 0xd9a441);
                c.Beam(new(-half - .02f, y - .02f, half + .02f), new(half + .02f, y - .02f, half + .02f), .07f, .1f);
                c.With(Stuff.Brick, rgb * 1);
                c.Beam(new(half, y + .05f, half), new(top, y + rise + .06f, top), .14f, .12f, .03f);
                c.With(Stuff.Gold, 0xe3b04a);
                c.Beam(new(half - .05f, y + .04f, half - .05f), new(half + .2f, y + .24f, half + .2f), .08f, .08f, .02f);
                // Carved struts carry the eave, and small bells hang from it.
                for (int i = -1; i <= 1; i++)
                {
                    c.With(Stuff.Wood, i == 0 ? 0x7d2f22u : 0x5f3a24, .1f);
                    c.Beam(new(i * top * .8f, y - .62f, top + .06f), new(i * top * 1.15f, y + .05f, half - .3f), .1f, .13f);
                }
                for (float x = -half + .2f; x < half; x += .36f)
                {
                    c.With(Stuff.Gold, 0xd9a441);
                    c.Ball(new(x, y - .13f, half + .02f), new(.035f, .05f, .035f), 5, 4);
                }
            }
    }

    /// <summary>A temple with two roofs on a stepped base of brick.</summary>
    public static Craft Pagoda()
    {
        var c = new Craft(500);
        Plinth(c, 5, 5, .1f);
        for (int step = 0; step < 3; step++)
        {
            float half = 2.3f - step * .42f, y = .1f + step * .42f;
            for (int side = 0; side < 4; side++)
                using (c.Move(0, 0, 0, side * PI / 2))
                    for (int row = 0; row < 3; row++)
                        for (float x = -half + (row & 1) * .16f; x < half - .05f; x += .32f)
                        {
                            c.With(Stuff.Brick, 0xa4513a, .16f);
                            c.Box(new(Min(x + .16f, half - .12f), y + .065f + row * .125f, half - .1f), new(.31f, .115f, .2f), .015f, .006f);
                        }
            c.With(Stuff.Stone, 0xb8ab98);
            c.Box(new(0, y + .19f, 0), new(2 * half - .15f, .42f, 2 * half - .15f), .02f);
            c.Box(new(0, y + .4f, 0), new(2 * half + .08f, .07f, 2 * half + .08f), .02f);
        }
        for (int i = 0; i < 5; i++)
        {
            c.With(Stuff.Stone, 0xb8ab98, .06f);
            c.Box(new(0, .14f + i * .26f, 2.85f - i * .27f), new(1.05f, .28f, .34f), .03f, .01f);
        }
        const float floor = 1.4f;
        c.With(Stuff.Brick, 0x9d4431);
        c.Box(new(0, floor + .95f, 0), new(1.9f, 1.9f, 1.9f), .03f);
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 0, 0, side * PI / 2))
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    c.With(Stuff.Wood, Timber);
                    c.Box(new(i * 1.15f, floor + .75f, 1.15f), new(.14f, 1.5f, .14f), .025f);
                    c.Box(new(i * 1.15f, floor + 1.5f, 1.15f), new(.3f, .12f, .3f), .03f);
                }
                c.Beam(new(-1.35f, floor + 1.62f, 1.15f), new(1.35f, floor + 1.62f, 1.15f), .13f, .15f);
                Door(c, 0, .97f, floor, .72f, 1.2f, 0x7a2d20);
                // The half moon of gilt over the door.
                c.With(Stuff.Gold, 0xe0ad45);
                using (c.Move(Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateTranslation(0, floor + 1.32f, 1.06f))) c.Turn([new(0, .05f), new(.42f, .05f), new(.46f, 0), new(.46f, -.03f)], 18);
                c.With(Stuff.Glow, 0xffa84c);
                c.Ball(new(.62f, floor + .1f, 1.2f), new(.06f, .07f, .06f), 6, 4);
                c.Ball(new(-.62f, floor + .1f, 1.2f), new(.06f, .07f, .06f), 6, 4);
            }
        Tier(c, floor + 1.95f, 2.15f, .82f, 1.05f, 0xa8452c, 7);
        c.With(Stuff.Brick, 0x9d4431);
        c.Box(new(0, floor + 3.25f, 0), new(1.4f, 1, 1.4f), .03f);
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 0, 0, side * PI / 2)) Window(c, 0, .71f, floor + 3.3f, .5f, .34f);
        Tier(c, floor + 3.75f, 1.45f, .22f, 1.1f, 0xa8452c, 7);
        c.With(Stuff.Gold, 0xf0bd4f);
        using (c.Move(0, floor + 4.85f, 0)) c.Turn([new(.3f, 0), new(.34f, .1f), new(.14f, .18f), new(.24f, .34f), new(.26f, .46f), new(.1f, .6f), new(.13f, .7f), new(.03f, .95f), new(0, 1.05f)], 12);
        Marigolds(c, new(-1.2f, floor + 1.55f, 1.28f), new(1.2f, floor + 1.55f, 1.28f), .22f, 26, .05f);
        return c;
    }

    /// <summary>A white dome with eyes that look four ways. The strings of flags are cloth and drawn apart.</summary>
    public static Craft Stupa()
    {
        var c = new Craft(600);
        Plinth(c, 4.9f, 4.9f, .3f);
        c.With(Stuff.Plaster, 0xf2ede2);
        c.Box(new(0, .5f, 0), new(4.2f, .45f, 4.2f), .06f);
        c.Box(new(0, .82f, 0), new(3.5f, .3f, 3.5f), .05f);
        c.With(Stuff.Plaster, 0xd98b2b);
        c.Box(new(0, .72f, 0), new(4.26f, .05f, 4.26f), .02f);
        c.With(Stuff.Plaster, 0xf6f1e7);
        Span<Vector2> dome = stackalloc Vector2[9];
        for (int i = 0; i < 9; i++) dome[i] = new(1.55f * Cos(i / 8f * PI / 2) + .06f, .95f + 1.32f * Sin(i / 8f * PI / 2));
        c.Turn(dome, 28);
        c.With(Stuff.Plaster, 0xe39a2e);
        c.Turn([new(1.63f, 1.2f), new(1.645f, 1.22f), new(1.63f, 1.3f), new(1.57f, 1.32f)], 28);
        c.With(Stuff.Gold, 0xe9b64a);
        c.Box(new(0, 2.6f, 0), new(.86f, .72f, .86f), .03f);
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 2.62f, 0, side * PI / 2))
            {
                foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                {
                    c.With(Stuff.Plaster, 0xfbf8f0);
                    c.Ball(new(s * .2f, .02f, .435f), new(.13f, .06f, .015f), 10, 4);
                    c.With(Stuff.Plaster, 0x1d3f7a);
                    c.Ball(new(s * .19f, .02f, .445f), new(.05f, .05f, .015f), 8, 4);
                    c.With(Stuff.Plaster, 0x1c1410);
                    c.Beam(new(s * .06f, .1f, .44f), new(s * .2f, .155f, .44f), .025f);
                    c.Beam(new(s * .2f, .155f, .44f), new(s * .35f, .1f, .44f), .025f);
                }
                c.With(Stuff.Plaster, 0xc23a24);
                c.Beam(new(0, .0f, .44f), new(.03f, -.13f, .44f), .025f);
                c.Beam(new(.03f, -.13f, .44f), new(-.03f, -.16f, .44f), .025f);
                c.Ball(new(0, .2f, .44f), new(.03f), 6, 4);
            }
        for (int ring = 0; ring < 11; ring++)
        {
            float r = .4f * (1 - ring / 12.5f), y = 2.98f + ring * .125f;
            c.With(Stuff.Gold, 0xf0c057);
            c.Turn([new(r * .8f, y), new(r, y + .04f), new(r, y + .09f), new(r * .75f, y + .125f)], 14);
        }
        c.With(Stuff.Gold, 0xf5c95f);
        c.Turn([new(.34f, 4.36f), new(.36f, 4.42f), new(.1f, 4.52f), new(.05f, 4.66f), new(.09f, 4.76f), new(0, 4.98f)], 14);
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 0, 0, side * PI / 2 + PI / 4))
            {
                c.With(Stuff.Wood, Pale);
                c.Post(new(0, -.5f, 3.3f), 2.9f, .045f, 6);
            }
        for (int side = 0; side < 4; side++)
            using (c.Move(0, 0, 0, side * PI / 2))
                for (int i = -2; i <= 2; i++)
                {
                    c.With(Stuff.Glow, 0xffab4e);
                    c.Ball(new(i * .75f, .79f, 1.95f), new(.05f, .06f, .05f), 6, 4);
                }
        return c;
    }

    /// <summary>Strings of prayer flags between two points. The texture's Y is how far a corner may blow.</summary>
    public static void Flags(Craft c, Vector3 from, Vector3 to, float sag, float size = .26f)
    {
        uint[] colors = [0x2f62b0, 0xf4efe4, 0xc9302a, 0x2f8f4e, 0xf2b52b];
        float length = Vector3.Distance(from, to);
        int count = (int)(length / (size * 1.12f));
        Vector3 P(float t) => Vector3.Lerp(from, to, t) - new Vector3(0, 4 * sag * t * (1 - t), 0);
        for (int i = 0; i < count; i++)
        {
            var (a, b) = (P(i / (float)count), P((i + 1f) / count));
            c.With(Stuff.Cloth, 0xe8dfcb);
            var up = new Vector3(0, .012f, 0);
            c.Face([a - up, b - up, b + up, a + up], 0);
            c.With(Stuff.Cloth, colors[i % 5], .06f);
            var (l, r) = (Vector3.Lerp(a, b, .06f), Vector3.Lerp(a, b, .94f));
            var down = new Vector3(0, -size * 1.05f, 0);
            for (int k = 0; k < 2; k++) c.Hang(l + down * (k / 2f), r + down * (k / 2f), r + down * ((k + 1) / 2f), l + down * ((k + 1) / 2f), k / 2f, (k + 1) / 2f);
        }
    }

    /// <summary>Washing on a line: shirts, saris and small towels.</summary>
    public static void Hanging(Craft c, Vector3 from, Vector3 to)
    {
        uint[] colors = [0xc8372d, 0xf4efe4, 0x2f8a8a, 0xf2b52b, 0xd9447a, 0x2f62b0, 0xe9dfcb];
        Vector3 P(float t) => Vector3.Lerp(from, to, t) - new Vector3(0, .9f * t * (1 - t), 0);
        c.With(Stuff.Cloth, 0xd8ccb4);
        for (int i = 0; i < 10; i++)
        {
            var up = new Vector3(0, .014f, 0);
            c.Face([P(i / 10f) - up, P((i + 1) / 10f) - up, P((i + 1) / 10f) + up, P(i / 10f) + up], 0);
        }
        float length = Vector3.Distance(from, to);
        for (float at = .2f; at < length - .3f;)
        {
            float wide = c.Next(.34f, .62f), high = c.Next(.45f, .85f);
            Vector3 a = P(at / length), b = P(Min((at + wide) / length, 1)), down = new(0, -high, 0);
            c.With(Stuff.Cloth, colors[(int)(at * 5) % colors.Length], .08f);
            for (int k = 0; k < 3; k++) c.Hang(a + down * (k / 3f), b + down * (k / 3f), b + down * ((k + 1) / 3f), a + down * ((k + 1) / 3f), k / 3f, (k + 1) / 3f);
            at += wide + .1f;
        }
    }

    public static Craft StupaFlags()
    {
        var c = new Craft(601);
        for (int side = 0; side < 4; side++)
        {
            float a = side * PI / 2 + PI / 4;
            Flags(c, new(0, 4.4f, 0), new(Sin(a) * 3.3f, 2.35f, Cos(a) * 3.3f), .45f);
        }
        return c;
    }

    /// <summary>Four poles, a striped awning and three towers of steamers.</summary>
    public static Craft Stall()
    {
        var c = new Craft(700);
        Plinth(c, 3.4f, 2.6f, .12f);
        foreach (int x in (ReadOnlySpan<int>)[-1, 1])
        {
            c.With(Stuff.Wood, 0xb08a4e, .1f);
            c.Post(new(x * 1.45f, .1f, .95f), 2.05f, .055f, 7);
            c.Post(new(x * 1.45f, .1f, -.95f), 2.55f, .055f, 7);
        }
        // The awning sags between its poles.
        const int stripes = 9;
        for (int i = 0; i < stripes; i++)
        {
            c.With(Stuff.Cloth, i % 2 == 0 ? 0xcf3b2bu : 0xf6ecd6u);
            float a = -1.75f + 3.5f * i / stripes, b = a + 3.5f / stripes;
            Vector3 P(float x, float t) => new(x, 2.68f - .62f * t - .16f * Sin(PI * t) * (1 - x * x / 4), -1.2f + 2.6f * t);
            for (int k = 0; k < 5; k++)
            {
                c.Open = 1;
                c.Face([P(a, (k + 1) / 5f), P(b, (k + 1) / 5f), P(b, k / 5f), P(a, k / 5f)], .4f);
                c.Open = .5f;
                c.Face([P(a, k / 5f), P(b, k / 5f), P(b, (k + 1) / 5f), P(a, (k + 1) / 5f)], .4f);
            }
            c.Open = 1;
            var (l, r) = (P(a, 1), P(b, 1));
            c.Face([l + new Vector3(0, -.12f, 0), (l + r) / 2 + new Vector3(0, -.24f, .02f), r + new Vector3(0, -.12f, 0), r, l], .4f);
        }
        c.With(Stuff.Wood, 0x8a5b34);
        c.Box(new(0, .55f, .55f), new(2.7f, .8f, .5f), .03f);
        for (int i = 0; i < 9; i++)
        {
            c.With(Stuff.Wood, i % 2 == 0 ? 0x2f7d76u : 0x3a8f86, .08f);
            c.Box(new(-1.2f + i * .3f, .55f, .82f), new(.28f, .74f, .04f), .012f);
        }
        c.With(Stuff.Wood, 0xa9763f);
        c.Box(new(0, .98f, .58f), new(2.95f, .08f, .75f), .025f);
        for (int tower = 0; tower < 3; tower++)
            using (c.Move(-.9f + tower * .62f, 1.02f, .5f))
                for (int i = 0; i < 4 - tower; i++)
                {
                    c.With(Stuff.Gold, 0xb9b7b0, .05f);
                    c.Turn([new(.22f, i * .15f), new(.24f, i * .15f + .02f), new(.24f, i * .15f + .12f), new(.25f, i * .15f + .14f), new(0, i * .15f + .17f)], 14);
                }
        // Plates of momo, chilies and a pot of tea.
        for (int plate = 0; plate < 2; plate++)
            using (c.Move(.68f + plate * .46f, 1.03f, .66f))
            {
                c.With(Stuff.Gold, 0xc7c5bd);
                c.Turn([new(0, 0), new(.17f, .01f), new(.2f, .04f)], 14);
                for (int i = 0; i < 7; i++)
                {
                    float a = Tau * i / 6;
                    c.With(Stuff.Plaster, 0xf4ead6, .04f);
                    c.Ball(new(i == 6 ? 0 : Cos(a) * .1f, .055f, i == 6 ? 0 : Sin(a) * .1f), new(.048f, .045f, .048f), 6, 4);
                }
            }
        foreach (float x in (ReadOnlySpan<float>)[-.8f, .1f, .95f])
        {
            c.With(Stuff.Wood, 0x7a4c2b, .1f);
            c.Post(new(x, .12f, 1.32f), .42f, .16f, 9);
        }
        c.With(Stuff.Glow, 0xffa347);
        c.Ball(new(-1.2f, 1.85f, .9f), new(.11f, .14f, .11f), 9, 6);
        c.Ball(new(1.2f, 1.85f, .9f), new(.11f, .14f, .11f), 9, 6);
        Marigolds(c, new(-1.45f, 2.05f, 1), new(1.45f, 2.05f, 1), .2f, 32, .045f);
        return c;
    }

    /// <summary>A stone tap: spring water from a carved spout into a paved basin.</summary>
    public static Craft Tap()
    {
        var c = new Craft(800);
        Plinth(c, 3.3f, 2.7f, .06f);
        for (int row = 0; row < 6; row++)
            for (int i = 0; i < 6; i++)
            {
                c.With(Stuff.Stone, 0x978c7e, .14f);
                c.Box(new(-1.25f + i * .5f + (row & 1) * .2f - .1f, .2f + row * .28f, -.95f), new(.49f, .27f, .42f), .04f, .015f);
            }
        c.With(Stuff.Stone, 0xada191);
        c.Box(new(0, 1.82f, -.93f), new(3.1f, .16f, .62f), .04f);
        c.Box(new(0, 1.98f, -.93f), new(2.3f, .16f, .5f), .04f);
        c.Turn([new(0, 2.0f), new(.3f, 2.04f), new(.22f, 2.26f), new(.06f, 2.44f), new(0, 2.5f)], 4, false, PI / 4);
        // The spout is a makara with a curled snout.
        c.With(Stuff.Gold, 0xb07f3a);
        c.Beam(new(0, .98f, -.8f), new(0, 1.02f, -.42f), .17f, .17f, .05f);
        c.Ball(new(0, 1.08f, -.38f), new(.11f, .1f, .14f), 8, 5);
        c.Beam(new(0, 1.12f, -.32f), new(0, 1.24f, -.2f), .06f);
        c.With(Stuff.Water, 0x9fc4c9);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f, b = (i + 1) / 6f;
            Vector3 P(float t) => new(0, .97f - .8f * t * t, -.3f + .26f * t);
            c.Beam(P(a), P(b), .055f + .02f * a, .055f, .02f);
        }
        c.With(Stuff.Stone, 0x857b6e);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) c.Box(new(s * 1.02f, .2f, .02f), new(.24f, .32f, 1.5f), .04f, .015f);
        c.Box(new(0, .2f, .78f), new(2.28f, .32f, .24f), .04f, .015f);
        c.With(Stuff.Water, 0x2f5a58);
        c.Face([new(-.92f, .24f, .68f), new(.92f, .24f, .68f), new(.92f, .24f, -.74f), new(-.92f, .24f, -.74f)], .5f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            c.With(Stuff.Glow, 0xffa347);
            c.Ball(new(s * 1.2f, 1.96f, -.8f), new(.05f, .06f, .05f), 6, 4);
        }
        Pot(c, 1.2f, .4f, .55f, .16f, 0xc88a3c);
        Pot(c, -1.3f, .08f, 1.05f, .2f, 0xb87a34);
        return c;
    }

    /// <summary>The bridge over the stream, five meters along X.</summary>
    public static Craft Bridge()
    {
        var c = new Craft(900);
        for (int i = 0; i < 20; i++)
        {
            float t = i / 19f, x = -3.1f + 6.2f * t;
            c.With(Stuff.Wood, 0x8f6137, .2f);
            c.Box(new(x, .32f * Sin(PI * t) + .1f, c.Wobble(.03f)), new(.29f, .09f, 1.7f), .02f, .008f);
        }
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f, b = (i + 1) / 6f;
                Vector3 P(float t, float y) => new(-3.1f + 6.2f * t, .32f * Sin(PI * t) + y, s * .78f);
                c.With(Stuff.Wood, 0x6b4527, .1f);
                c.Beam(P(a, 0), P(b, 0), .16f, .2f);
                c.Beam(P(a, .78f), P(b, .78f), .08f, .09f);
                c.Beam(P(a, .05f), P(a, .84f), .1f);
            }
            c.Beam(new(3.1f, .05f, s * .78f), new(3.1f, .84f, s * .78f), .1f);
            foreach (int e in (ReadOnlySpan<int>)[-1, 1]) c.Wall(new(e * 3.1f - .45f, -1, s * .8f), new(e * 3.1f + .45f, -1, s * .8f), 1.1f, .4f);
        }
        return c;
    }

    // People. The parts turn around their joints: hips, shoulders and neck are at the origin of each.
    public static Craft Body()
    {
        var c = new Craft(1000);
        c.With(Stuff.Cloth, 0xffffff);
        c.Turn([new(.21f, -.42f), new(.2f, -.1f), new(.15f, .12f), new(.185f, .4f), new(.12f, .52f), new(.06f, .56f)], 10, squash: .74f);
        return c;
    }
    public static Craft Sash()
    {
        var c = new Craft(1001);
        c.With(Stuff.Cloth, 0xffffff);
        c.Turn([new(.165f, .06f), new(.185f, .08f), new(.185f, .18f), new(.17f, .2f)], 10, squash: .8f);
        c.Beam(new(-.12f, .5f, .07f), new(.13f, .1f, .15f), .1f, .03f);
        return c;
    }
    public static Craft Head()
    {
        var c = new Craft(1002);
        c.With(Stuff.Skin, 0x9a6440);
        c.Ball(new(0, .14f, 0), new(.105f, .13f, .115f), 10, 7);
        c.Ball(new(0, .13f, .112f), new(.018f, .03f, .025f), 5, 4);
        c.With(Stuff.Skin, 0x1d1512);
        c.Ball(new(0, .185f, -.02f), new(.115f, .115f, .122f), 10, 6);
        return c;
    }
    /// <summary>The slanted cap of the hills.</summary>
    public static Craft Topi()
    {
        var c = new Craft(1003);
        c.With(Stuff.Cloth, 0xffffff);
        c.Turn([new(.128f, .2f), new(.128f, .3f), new(.09f, .37f), new(0, .39f)], 10);
        return c;
    }
    public static Craft Limb(bool leg)
    {
        var c = new Craft(leg ? 1004 : 1005);
        c.With(leg ? Stuff.Cloth : Stuff.Cloth, 0xffffff);
        float length = leg ? .5f : .4f, r = leg ? .075f : .05f;
        c.Turn([new(0, -length), new(r * .85f, -length + .02f), new(r, -.05f), new(r * .8f, .04f), new(0, .06f)], 7);
        c.With(Stuff.Skin, leg ? 0x4a3020u : 0x9a6440u);
        c.Ball(new(0, -length - .03f, leg ? .05f : 0), leg ? new(.055f, .04f, .11f) : new(.045f, .06f, .045f), 6, 4);
        return c;
    }
    /// <summary>A basket carried by a strap over the forehead.</summary>
    public static Craft Basket()
    {
        var c = new Craft(1006);
        c.With(Stuff.Thatch, 0xc09050);
        using (c.Move(0, -.02f, -.27f)) c.Turn([new(.08f, -.1f), new(.13f, .1f), new(.2f, .5f), new(.21f, .52f), new(.17f, .48f), new(0, .44f)], 9);
        for (int i = 0; i < 14; i++)
        {
            c.With(Stuff.Leaf, 0x7f9c3a, .25f);
            c.Ball(new(c.Wobble(.12f), .5f + c.Next(0, .1f), -.27f + c.Wobble(.12f)), new(.08f, .06f, .08f), 5, 4);
        }
        return c;
    }
    public static Craft Bird()
    {
        var c = new Craft(1007);
        c.With(Stuff.Skin, 0x211d1e);
        c.Ball(default, new(.07f, .06f, .24f), 6, 4);
        c.Face([new(-.05f, .02f, .12f), new(-.62f, .02f, -.02f), new(-.05f, .02f, -.1f)], 1, Vector3.UnitY);
        c.Face([new(.05f, .02f, .12f), new(.05f, .02f, -.1f), new(.62f, .02f, -.02f)], 1, Vector3.UnitY);
        return c;
    }
    /// <summary>A festival rocket that flies toward -Z.</summary>
    public static Craft Rocket()
    {
        var c = new Craft(1020);
        using (c.Move(Matrix4x4.CreateRotationX(-PI / 2)))
        {
            c.With(Stuff.Cloth, 0xc8372d);
            c.Turn([new(0, -.16f), new(.055f, -.16f), new(.055f, .1f)], 10);
            c.With(Stuff.Cloth, 0xe9b23a);
            c.Turn([new(.058f, -.02f), new(.058f, .03f)], 10);
            c.With(Stuff.Cloth, 0x2f6fa8);
            c.Turn([new(.066f, .1f), new(0, .24f)], 10);
            c.With(Stuff.Wood, 0xb98a55);
            c.Post(new(.06f, -.62f, 0), .6f, .009f, 5);
        }
        return c;
    }

    /// <summary>A bamboo tube for festival rockets, wrapped in cloth and hung with marigolds. It points to -Z.</summary>
    public static Craft Launcher()
    {
        var c = new Craft(1021);
        using (c.Move(Matrix4x4.CreateRotationX(-PI / 2)))
        {
            // Four joints of bamboo, dark inside.
            for (int i = 0; i < 4; i++)
            {
                float y = -.34f + .23f * i;
                c.With(Stuff.Wood, 0xa8a052, .08f);
                c.Turn([new(.058f, y), new(.052f, y + .012f), new(.05f, y + .1f), new(.052f, y + .205f), new(.058f, y + .218f), new(.058f, y + .23f)], 22);
            }
            c.With(Stuff.Wood, 0x1c130c);
            c.Turn([new(.058f, .58f), new(.044f, .582f), new(.044f, .4f), new(0, .4f)], 22);
            c.With(Stuff.Wood, 0x241a10);
            c.Turn([new(0, -.341f), new(.058f, -.34f)], 22);
            foreach (var (y, high, rgb) in (ReadOnlySpan<(float, float, uint)>)[(-.2f, .07f, 0xc8372d), (.03f, .1f, 0xa82a2a), (.14f, .025f, 0xe9b23a), (.5f, .04f, 0xc8372d)])
            {
                c.With(Stuff.Cloth, rgb);
                c.Turn([new(.052f, y), new(.06f, y + .006f), new(.06f, y + high), new(.052f, y + high + .006f)], 22);
            }
            // Marigolds around the mouth.
            for (int i = 0; i < 15; i++)
            {
                float a = Tau * i / 15;
                c.With(Stuff.Leaf, i % 3 == 0 ? 0xf6b51eu : 0xf07a12u, .12f);
                c.Ball(new(Cos(a) * .064f, .47f + .006f * Sin(a * 5), Sin(a) * .064f), new(.017f, .015f, .017f), 7, 5);
            }
        }
        // A grip, a sight and the fuse.
        c.With(Stuff.Wood, 0x6b4527);
        c.Box(new(0, -.13f, -.02f), new(.035f, .13f, .045f), .012f);
        c.Box(new(0, .085f, -.3f), new(.012f, .04f, .012f), .003f);
        c.With(Stuff.Gold, 0xd9a13a);
        c.Ball(new(0, .112f, -.3f), new(.011f, .011f, .011f), 6, 5);
        for (int i = 0; i < 9; i++)
        {
            c.With(Stuff.Leaf, 0xf28a14, .12f);
            float t = i / 8f;
            c.Ball(new(-.05f - .025f * Sin(PI * t), -.06f - .075f * Sin(PI * t), -.12f - .3f * t), new(.015f, .014f, .015f), 6, 4);
        }
        return c;
    }

    /// <summary>A hand on the launcher with the sleeve behind it.</summary>
    public static Craft Hand(bool left)
    {
        var c = new Craft(left ? 1022 : 1023);
        Vector3 palm = left ? new(-.02f, -.085f, -.3f) : new(.004f, -.15f, -.015f), elbow = left ? new(-.34f, -.34f, .1f) : new(.13f, -.36f, .3f);
        c.With(Stuff.Skin, 0x9a6440);
        c.Ball(palm, left ? new(.05f, .028f, .05f) : new(.032f, .045f, .042f), 9, 6);
        for (int i = 0; i < 4; i++)
        {
            if (left)
            {
                float z = palm.Z - .036f + .024f * i;
                c.Beam(new(.02f, -.09f, z), new(.074f, -.045f, z - .004f), .02f, .022f, .008f);
                c.Beam(new(.074f, -.047f, z - .004f), new(.083f, .004f, z - .004f), .018f, .02f, .007f);
            }
            else
            {
                float y = -.105f - .024f * i;
                c.Beam(new(.025f, y, -.035f), new(-.008f, y, -.058f), .021f, .021f, .008f);
                c.Beam(new(-.006f, y, -.058f), new(-.03f, y, -.03f), .019f, .019f, .007f);
            }
        }
        c.Beam(left ? new(-.05f, -.085f, -.32f) : new(-.02f, -.1f, -.01f), left ? new(-.075f, -.03f, -.335f) : new(-.028f, -.075f, -.05f), .023f, .023f, .009f);
        // The arm, then a sleeve with a border.
        var way = Vector3.Normalize(elbow - palm);
        c.Beam(palm + way * .02f, palm + way * .15f, .046f, .042f, .018f);
        void Sleeve(float from, float to, float width, uint rgb)
        {
            c.With(Stuff.Cloth, rgb);
            c.Beam(palm + way * from, palm + way * to, width, width * .94f, width * .4f);
        }
        Sleeve(.1f, .128f, .085f, 0xe9b23a);
        Sleeve(.12f, .62f, .092f, 0x2f6fa8);
        return c;
    }

    /// <summary>A clay lamp for the festival.</summary>
    public static Craft Diyo()
    {
        var c = new Craft(1008);
        c.With(Stuff.Plaster, 0xa3532d);
        c.Turn([new(.05f, 0), new(.11f, .05f), new(.1f, .06f), new(0, .04f)], 8);
        c.With(Stuff.Flame, 0xffb347);
        c.Turn([new(0, .05f), new(.032f, .1f), new(.022f, .17f), new(0, .25f)], 6);
        return c;
    }
    public static Craft Rock(int seed)
    {
        var c = new Craft(seed);
        for (int i = 0; i < 3; i++)
        {
            c.With(Stuff.Stone, 0x8b8276, .1f);
            float s = c.Next(.45f, 1);
            using (c.Move(c.Wobble(.5f), s * .2f, c.Wobble(.5f), c.Next(0, 6), s)) c.Box(default, new(1.1f, .9f, .9f), .22f, .14f);
        }
        return c;
    }
    /// <summary>A low bush of leaves that starts at the ground, or a fern with fronds that bow outward.</summary>
    public static Craft Bush(int seed, bool fern, uint rgb, uint? bloom = null)
    {
        var c = new Craft(seed);
        if (fern)
        {
            for (int f = 0; f < 11; f++)
            {
                float a = Tau * f / 11 + c.Wobble(.25f), length = c.Next(.55f, .85f);
                for (int k = 1; k < 8; k++)
                    foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                    {
                        float t = k / 8f, r = length * t, half = .17f * (1.05f - t) * (t < .2f ? .6f : 1);
                        Vector3 way = new(Cos(a), 0, Sin(a)), side = new(-way.Z, 0, way.X), at = way * r + new Vector3(0, .62f * Sin(t * 2.3f) * length, 0);
                        c.Open = .3f + .7f * t;
                        c.With(Stuff.Leaf, rgb, .15f);
                        c.Face([at - way * .035f, at + side * s * half + way * .05f, at + way * .06f], c.Next(), Vector3.Normalize(Vector3.UnitY + way * .4f + side * s * .2f));
                    }
            }
            return c;
        }
        for (int i = 0; i < 120; i++)
        {
            float a = c.Next(0, Tau), up = c.Next(), r = Sqrt(1 - up * up) * c.Next(.75f, 1);
            float lump = 1 + .22f * Sin(a * 3 + seed) + .12f * Sin(a * 5 + up * 4);
            Vector3 at = new Vector3(Cos(a) * r, up * .85f + .03f, Sin(a) * r) * (.62f * lump);
            c.Open = Math.Clamp(.2f + .85f * up, 0, 1);
            c.With(Stuff.Leaf, bloom is { } flower && c.Next() < .24f ? flower : rgb, .2f);
            c.Leaf(at, new(0, .05f, 0), .15f * c.Next(.7f, 1.3f));
        }
        return c;
    }

    /// <summary>A tree seen from far away, one unit high: a few ragged skirts, or a few lumps.</summary>
    public static Craft Faraway(int seed, bool pine)
    {
        var c = new Craft(seed);
        c.With(Stuff.Leaf, pine ? 0x3a6231u : 0x5a7f2e);
        const int sides = 5;
        void Skirt(Vector3 middle, float radius, float height, float open, float round)
        {
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++) ring[i] = middle + new Vector3(Cos(Tau * i / sides), 0, Sin(Tau * i / sides)) * radius * c.Next(.75f, 1.2f) + new Vector3(0, c.Wobble(.05f), 0);
            var top = middle + new Vector3(0, height, 0);
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % sides], half = Vector3.Lerp(a, top, .5f) + (a - middle) * round, next = Vector3.Lerp(b, top, .5f) + (b - middle) * round;
                var n = (a + b) / 2 - middle + new Vector3(0, radius * .7f, 0);
                c.Open = open;
                if (round == 0)
                {
                    c.Face([a, top, b], c.Next(), n);
                    continue;
                }
                c.Face([a, half, next, b], c.Next(), n);
                c.Open = Min(1, open * 1.5f);
                c.Face([half, top, next], c.Next(), n + new Vector3(0, radius, 0));
            }
        }
        if (pine) for (int i = 0; i < 3; i++) Skirt(new(0, .08f + .28f * i, 0), .48f - .13f * i, .4f, .5f + .14f * i, 0);
        else for (int i = 0; i < 2; i++) Skirt(new(c.Wobble(.3f), .2f + .24f * i, c.Wobble(.3f)), .64f - .1f * i, .48f, .5f + .2f * i, .38f);
        return c;
    }

    /// <summary>A boulder that water and frost have rounded.</summary>
    public static Craft Boulder(int seed)
    {
        var c = new Craft(seed);
        c.With(Stuff.Stone, 0x8b8276);
        var bumps = new TerrainNoise((uint)seed, 0, new(1.3f, .3f, 2), new TerrainLayer(.55f, .1f, 2));
        float gold = (1 + Sqrt(5)) / 2;
        Vector3[] p = [new(-1, gold, 0), new(1, gold, 0), new(-1, -gold, 0), new(1, -gold, 0), new(0, -1, gold), new(0, 1, gold), new(0, -1, -gold), new(0, 1, -gold), new(gold, 0, -1), new(gold, 0, 1), new(-gold, 0, -1), new(-gold, 0, 1)];
        int[] f = [0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1];
        Vector3 Out(Vector3 v)
        {
            v = Vector3.Normalize(v);
            return v * (1 + bumps.Height(v.X * 1.7f + v.Y, v.Z * 1.7f - v.Y * .8f));
        }
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = Vector3.Normalize(p[f[i]]), b = Vector3.Normalize(p[f[i + 1]]), d = Vector3.Normalize(p[f[i + 2]]), ab = a + b, bd = b + d, da = d + a;
            foreach (var (x, y, z) in (ReadOnlySpan<(Vector3, Vector3, Vector3)>)[(a, ab, da), (ab, b, bd), (da, bd, d), (ab, bd, da)])
            {
                Vector3 u = Out(x), v = Out(y), w = Out(z);
                // Edges stay a little visible, as on broken rock.
                var flat = Vector3.Normalize(Vector3.Cross(v - u, w - u));
                c.Open = Math.Clamp(.75f + .35f * flat.Y, .45f, 1);
                c.Face([u, v, w], .37f, Vector3.Normalize(flat + .5f * Vector3.Normalize(u + v + w)));
            }
        }
        return c;
    }

    /// <summary>A stone for a wall, one meter in each direction, with a rough face toward +Z. Nobody sees its back.</summary>
    public static Craft Cobble(int seed, bool whole)
    {
        var c = new Craft(seed);
        c.With(Stuff.Stone, 0x958a79);
        float J(float size) => c.Wobble(size);
        Vector3[] rim = [new(-.5f + J(.05f), -.5f + J(.07f), .3f), new(.5f + J(.05f), -.5f + J(.07f), .3f), new(.5f + J(.05f), .5f + J(.07f), .3f), new(-.5f + J(.05f), .5f + J(.07f), .3f)];
        var face = rim.Select(r => new Vector3(r.X * .8f + J(.05f), r.Y * .72f + J(.06f), .5f + J(.1f))).ToArray();
        var back = rim.Select(r => r with { Z = -.5f }).ToArray();
        float roll = c.Next();
        c.Face([face[0], face[1], face[2]], roll);
        c.Face([face[0], face[2], face[3]], roll);
        for (int i = 0; i < 4; i++)
        {
            if (!whole && i != 2) continue;
            int k = (i + 1) % 4;
            c.Open = i == 0 ? .5f : i == 2 ? 1 : .7f;
            c.Face([rim[i], rim[k], face[k], face[i]], roll);
            c.Open *= .45f;
            if (i == 2) c.Face([back[i], back[k], rim[k], rim[i]], roll);
        }
        c.Open = 1;
        return c;
    }

    public static Craft Slab(int seed)
    {
        var c = new Craft(seed);
        c.With(Stuff.Stone, 0xb1a592, .08f);
        c.Turn([new(.5f, -.3f), new(.5f, .03f), new(.44f, .07f), new(0, .075f)], 6 + seed % 3, false, c.Next(0, 3));
        return c;
    }
    public static Craft Stair()
    {
        var c = new Craft(1400);
        c.With(Stuff.Stone, 0xa99d8a, .08f);
        c.Box(new(-.27f, -.22f, 0), new(.52f, .6f, .44f), .04f, .02f);
        c.Box(new(.27f, -.22f, 0), new(.5f, .6f, .44f), .04f, .02f);
        return c;
    }
}
