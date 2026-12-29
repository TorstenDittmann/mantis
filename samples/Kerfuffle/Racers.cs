using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Matrix4x4;
using static MantisProject.Shape;

namespace MantisProject;

/// <summary>The karts and who drives them: a ladybird, a blue tit, a tree frog and a bumblebee.</summary>
internal static class Racers
{
    public static readonly string[] Names = ["LADYBIRD", "BLUE TIT", "TREE FROG", "BUMBLEBEE"];
    /// <summary>Paint for the karts and, brighter, for the interface.</summary>
    public static readonly Vector4[] Paint = [Rgb(.72f, .025f, .015f), Rgb(.02f, .15f, .68f), Rgb(.06f, .4f, .04f), Rgb(.9f, .5f, .01f)];
    public static readonly Vector4[] Ink = [new(1, .27f, .2f, 1), new(.33f, .66f, 1, 1), new(.45f, .9f, .3f, 1), new(1, .8f, .16f, 1)];

    private static readonly Vector4 Black = Rgb(.02f, .02f, .022f), White = Rgb(.86f, .84f, .78f), Silver = Rgb(.6f, .6f, .62f);

    /// <summary>The seat of the driver, and the steering column in the driver's space.</summary>
    public static readonly Vector3 Hips = new(0, .3f, -.22f);
    private static readonly Vector3 Hub = new(0, .17f, .45f);
    private static readonly Vector3 RimUp = Vector3.Normalize(new(0, .13f, .14f));

    public static (Mesh Shell, Mesh Trim, Mesh Metal, Mesh Driver) Build(int kart)
    {
        Shape shell = new(), trim = new(), metal = new(), driver = new();
        var paint = Paint[kart];

        // Floor, nose with a stripe, side pods and a tail.
        trim.Box(new(0, -.09f, -.02f), new(.98f, .07f, 1.9f), Black);
        shell.Ball(new(0, .03f, .82f), new(.46f, .24f, .56f), paint, 72, d => d.Y < 0 ? .75f : 1, d => MathF.Abs(d.X) < .2f ? White : paint);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            shell.Ball(new(side * .53f, .06f, .02f), new(.17f, .17f, .5f), paint, 24, null, d => d.Y > .1f && d.Y < .5f ? White : paint);
            // Mudguards.
            shell.Sheet(8, 4, (u, v) =>
            {
                var (sin, cos) = MathF.SinCos(u * 2.4f + .35f);
                return new(side * (.52f + (side > 0 ? 1 - v : v) * .34f), -.06f + sin * .39f, -.7f + cos * -.39f);
            }, (_, _) => paint);
            // Rolled edges catch the light, especially when seen from behind.
            var lip = new Vector3[13];
            for (int i = 0; i < lip.Length; i++)
            {
                var (sin, cos) = MathF.SinCos(.35f + i * .2f);
                lip[i] = new(side * .856f, -.06f + sin * .39f, -.7f - cos * .39f);
            }
            shell.Rod(lip, .013f, .013f, White, 6);
            trim.Ball(new(side * .69f, .116f, -1.054f), new(.1f, .052f, .025f), Black, 14);
            shell.Ball(new(side * .69f, .12f, -1.069f), new(.082f, .036f, .02f), Rgb(1, .063f, .008f), 14);
            metal.Rod([new(side * .3f, .05f, .3f), new(side * .62f, -.05f, .72f)], .04f, .035f, Silver);
            metal.Rod([new(side * .2f, .05f, -.8f), new(side * .62f, -.05f, -.7f)], .05f, .045f, Silver);
            // Pipes that bark into the air.
            metal.Rod([new(side * .24f, .16f, -.82f), new(side * .34f, .2f, -1.05f), new(side * .4f, .42f, -1.2f), new(side * .42f, .56f, -1.25f)], .065f, .085f, Silver, 12);
            trim.Ball(new(side * .425f, .58f, -1.26f), new(.07f, .02f, .07f), Black, 10);
        }
        trim.Rod([new(-.6f, .02f, .98f), new(-.48f, .02f, 1.3f), new(0, .02f, 1.44f), new(.48f, .02f, 1.3f), new(.6f, .02f, .98f)], .075f, .075f, Black, 10);
        trim.Rod([new(-.72f, .06f, -1.12f), new(-.3f, .06f, -1.22f), new(.3f, .06f, -1.22f), new(.72f, .06f, -1.12f)], .07f, .07f, Black, 10);
        metal.Box(new(0, .16f, -.86f), new(.44f, .3f, .36f), Tone(Silver, .75f));
        for (int i = 0; i < 4; i++) metal.Box(new(0, .34f, -.74f - i * .08f), new(.38f, .1f, .03f), Silver);
        // A bucket seat.
        trim.Sheet(8, 10, (u, v) =>
        {
            float a = (v - .5f) * 2.6f, high = u * .66f, r = .36f + .05f * u;
            return new(MathF.Sin(a) * r, .02f + high, -.3f - MathF.Cos(a) * r * .75f - high * .18f);
        }, (_, _) => Black);
        shell.Sheet(8, 10, (u, v) =>
        {
            float a = (v - .5f) * 2.6f, high = u * .67f, r = .39f + .05f * u;
            return new(-MathF.Sin(a) * r, .02f + high, -.3f - MathF.Cos(a) * r * .75f - high * .18f);
        }, (u, _) => u > .85f ? White : paint);
        trim.Box(new(0, .05f, -.25f), new(.5f, .08f, .46f), Black);
        metal.Rod([new(0, .06f, .62f), new(0, .46f, .24f)], .03f, .03f, Silver);
        var wheel = new Vector3[25];
        for (int i = 0; i < wheel.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / (wheel.Length - 1));
            wheel[i] = Hips + Hub + .19f * (Vector3.UnitX * cos + RimUp * sin);
            if (i % 8 == 0 && i < wheel.Length - 1)
                metal.Rod([Hips + Hub, wheel[i]], .02f, .012f, Silver);
        }
        trim.Rod(wheel, .03f, .03f, Black);
        shell.Ball(Hips + Hub, new(.052f), paint, 14);
        // A pennant to find a friend behind the lettuce.
        metal.Rod([new(-.3f, .1f, -.98f), new(-.36f, 1.75f, -1.12f)], .016f, .012f, Silver, 6);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 a = new(-.36f + side * .02f, 1.72f, -1.12f), b = new(-.35f + side * .02f, 1.36f, -1.09f), c = new(-.36f, 1.52f, -1.72f);
            if (side < 0) shell.Quad(a, b, c, c, paint); else shell.Quad(b, a, c, c, paint);
        }

        // Hands and feet stay planted as the torso leans independently of the kart.
        var limbs = new Shape();
        switch (kart)
        {
            case 0: Ladybird(driver); Arms(limbs, Black, .045f, Black); break;
            case 1: BlueTit(driver); Wings(limbs); break;
            case 2: Frog(driver); Arms(limbs, Rgb(.13f, .5f, .04f), .06f, Rgb(.85f, .36f, .05f)); break;
            default: Bee(driver); Arms(limbs, Rgb(.03f, .02f, .015f), .05f, Rgb(.03f, .02f, .015f)); break;
        }
        trim.Add(limbs.Painted(0, .5f), CreateTranslation(Hips));
        return (shell.Painted(0, .2f), trim.Painted(0, .5f), metal.Painted(.85f, .3f), driver.Painted(0, .55f));
    }

    // Drivers sit at the origin and look along Z.
    private static void Eyes(Shape s, Vector3 middle, float apart, float size, float turn = .25f)
    {
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            var at = middle + new Vector3(side * apart, 0, 0);
            s.Ball(at, new(size, size * 1.15f, size * .7f), White, 16);
            s.Ball(at + new Vector3(side * -.02f, -.01f, size * .52f), new(size * .55f, size * .68f, size * .3f), Black, 14);
            s.Ball(at + new Vector3(side * -.02f + size * .18f, size * .25f, size * .78f), new(size * .16f, size * .18f, size * .08f), Rgb(1, 1, 1), 8);
        }
    }

    private static void Grip(Shape s, int side, Vector4 color)
    {
        var outward = Vector3.UnitX * side;
        var front = Vector3.Cross(Vector3.UnitX, RimUp);
        var palm = Hub + .19f * outward;
        s.Ball(palm - .03f * front, new(.052f, .057f, .052f), color, 16);
        // An opposing thumb and four short fingers curl around each side of the wheel.
        s.Rod([palm - .043f * front, palm - .045f * outward, palm - .033f * outward + .039f * RimUp], .025f, .016f, color);
        for (int j = 0; j < 4; j++)
        {
            var at = palm + (.038f - .025f * j) * RimUp;
            s.Rod([at - .037f * front + .028f * outward, at + .043f * outward, at + .03f * outward + .032f * front,
                at + .041f * front], .014f, j == 3 ? .009f : .012f, Tone(color, 1.15f));
        }
    }

    private static void Arms(Shape s, Vector4 color, float width, Vector4 hand)
    {
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            s.Rod([new(side * .24f, .3f, .02f), new(side * .36f, .2f, .22f), new(side * .17f, .2f, .44f)], width, width * .8f, color);
            Grip(s, side, hand);
            s.Rod([new(side * .14f, 0, .1f), new(side * .2f, .04f, .4f), new(side * .18f, -.12f, .7f)], width * 1.1f, width, color);
            s.Ball(new(side * .18f, -.1f, .76f), new(width * 1.2f, width * 1.2f, width * 2), hand, 12);
        }
    }

    private static void Feelers(Shape s, Vector3 from, float high, Vector4 color)
    {
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 a = from + new Vector3(side * .1f, 0, 0), c = a + new Vector3(side * .16f, high, .1f);
            s.Rod([a, a + new Vector3(side * .03f, high * .6f, -.02f), c], .018f, .014f, color, 6);
            s.Ball(c, new(.04f), color, 10);
        }
    }

    private static void Ladybird(Shape s)
    {
        s.Ball(new(0, .24f, 0), new(.27f, .3f, .24f), Black);
        // The shell on its back, in two halves with seven spots.
        Vector3[] spots = [new(.55f, .5f, -.67f), new(-.55f, .5f, -.67f), new(.75f, -.1f, -.65f), new(-.75f, -.1f, -.65f), new(.4f, -.35f, -.85f), new(-.4f, -.35f, -.85f), new(0, .8f, -.6f)];
        s.Ball(new(0, .28f, -.06f), new(.37f, .38f, .3f), default, 56, d => d.Z > .25f ? .8f : 1, d => d.Z > .25f || MathF.Abs(d.X) < .035f || spots.Any(p => Vector3.Distance(Vector3.Normalize(p), d) < .24f) ? Black : Rgb(.72f, .03f, .015f));
        s.Ball(new(0, .7f, .04f), new(.27f, .24f, .24f), Black, 28, null, d => d.Z > 0 && MathF.Abs(d.X) > .5f && d.Y > -.1f && d.Y < .6f ? White : Black);
        Eyes(s, new(0, .73f, .24f), .105f, .085f);
        s.Ball(new(0, .6f, .27f), new(.07f, .025f, .02f), Rgb(.75f, .2f, .15f), 10);
        Feelers(s, new(0, .9f, .08f), .24f, Black);
    }

    private static void BlueTit(Shape s)
    {
        Vector4 blue = Rgb(.04f, .22f, .62f), yellow = Rgb(.88f, .62f, .04f), dark = Rgb(.02f, .04f, .12f);
        s.Ball(new(0, .26f, 0), new(.33f, .36f, .3f), default, 40, null, d => d.Z > -.1f ? MathF.Abs(d.X) < .07f && d.Y < .4f ? dark : yellow : Rgb(.2f, .34f, .16f));
        s.Ball(new(0, .74f, .03f), new(.28f, .26f, .26f), default, 64, null, d =>
            d.Y > .58f ? blue : MathF.Abs(d.Y - .12f - MathF.Abs(d.X) * .1f) < .12f ? dark : d.Y < -.55f ? dark : White);
        s.Lathe(new(0, .7f, .26f), Vector3.UnitZ, 12, (_, _) => Rgb(.12f, .1f, .09f), (.065f, 0), (.045f, .08f), (0, .17f));
        Eyes(s, new(0, .78f, .23f), .115f, .07f);
        // A crest, wings for arms and a long tail over the seat.
        s.Rod([new(0, .96f, .02f), new(0, 1.05f, -.1f), new(0, 1.06f, -.22f)], .07f, .02f, blue);
        s.Rod([new(0, .3f, -.24f), new(0, .5f, -.5f), new(0, .85f, -.78f)], .1f, .06f, blue);
    }

    private static void Wings(Shape s)
    {
        var blue = Rgb(.04f, .22f, .62f);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            s.Ball(new(side * .3f, .3f, .12f), new(.07f, .2f, .27f), blue, 20, null, d => d.Y < -.3f ? White : blue, CreateRotationX(.7f) * CreateRotationY(side * -.3f));
            s.Rod([new(side * .26f, .20f, .24f), new(side * .22f, .17f, .36f), Hub + Vector3.UnitX * (side * .19f)], .063f, .035f, blue);
            Grip(s, side, blue);
            s.Rod([new(side * .13f, 0, .1f), new(side * .18f, .02f, .45f), new(side * .18f, -.12f, .72f)], .035f, .03f, Rgb(.15f, .17f, .25f));
        }
    }

    private static void Frog(Shape s)
    {
        Vector4 green = Rgb(.13f, .5f, .04f), belly = Rgb(.72f, .75f, .42f);
        s.Ball(new(0, .24f, 0), new(.32f, .32f, .28f), default, 32, null, d => d.Z > .35f ? belly : green);
        s.Ball(new(0, .66f, .06f), new(.36f, .21f, .3f), default, 64, null, d => d.Z > 0 && d.Y < -.2f && d.Z > 0 ? belly : green);
        var mouth = new Vector3[9];
        for (int i = 0; i < mouth.Length; i++)
        {
            float x = (i - 4) / 4f * .24f;
            mouth[i] = new(x, .6f + x * x * .9f, .06f + .3f * MathF.Sqrt(1 - x * x / .1296f) * .985f);
        }
        s.Rod(mouth, .014f, .014f, Rgb(.1f, .03f, .02f), 6);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            s.Ball(new(side * .19f, .84f, .08f), new(.13f, .13f, .12f), green, 18);
            s.Ball(new(side * .2f, .86f, .15f), new(.095f, .1f, .08f), Rgb(.9f, .62f, .08f), 16);
            s.Ball(new(side * .2f, .86f, .215f), new(.06f, .035f, .025f), Black, 12);
            s.Ball(new(side * .05f, .72f, .355f), new(.012f, .012f, .01f), Black, 8);
        }
    }

    private static void Bee(Shape s)
    {
        Vector4 yellow = Rgb(.9f, .52f, .02f), dark = Rgb(.03f, .02f, .015f);
        s.Ball(new(0, .26f, -.03f), new(.35f, .38f, .33f), default, 48, d => 1 + .015f * MathF.Sin(d.X * 60) * MathF.Sin(d.Y * 60), d => MathF.Sin(d.Y * 8.5f + 1.2f) > 0 ? yellow : dark);
        s.Ball(new(0, .73f, .04f), new(.27f, .25f, .25f), default, 32, null, d => d.Z > .45f && d.Y < .5f ? Rgb(.85f, .6f, .2f) : dark);
        Eyes(s, new(0, .77f, .24f), .115f, .085f);
        s.Ball(new(0, .63f, .28f), new(.06f, .02f, .02f), Rgb(.3f, .08f, .03f), 10);
        Feelers(s, new(0, .93f, .08f), .2f, dark);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            s.Ball(new(side * .3f, .62f, -.32f), new(.27f, .17f, .025f), Rgb(.7f, .8f, .86f), 20, turn: CreateRotationZ(side * .6f) * CreateRotationY(side * .5f));
    }

    /// <summary>A knobbly tire on a colored rim. The outside faces +X.</summary>
    public static Mesh Wheel(int kart)
    {
        const float R = KartDesign.Radius, W = KartDesign.TireWidth / 2;
        var shape = new Shape();
        var rubber = Rgb(.026f, .026f, .028f);
        shape.Lathe(default, Vector3.UnitX, 36, (p, _) => p is 5 ? Tone(White, .8f) : p > 6 ? Paint[kart] : rubber,
            (.05f, -W * .7f), (.2f, -W), (R - .05f, -W), (R, -W * .6f), (R, W * .6f), (R - .05f, W), (.21f, W + .004f), (.18f, W - .01f), (.16f, W * .5f), (.07f, W * .6f), (.06f, W * 1.05f), (0, W * 1.1f));
        for (int i = 0; i < 18; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 18);
            foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                shape.Box(new(side * W * .42f, (R + .004f) * cos, (R + .004f) * sin), new(W * .7f, .03f, .045f), rubber, CreateRotationX(MathF.Tau * i / 18 + side * .08f));
        }
        for (int i = 0; i < 5; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 5);
            shape.Rod([new(W * .8f, .05f * cos, .05f * sin), new(W * .8f, .19f * cos, .19f * sin)], .03f, .025f, White, 6);
        }
        return shape.Painted(0, .55f);
    }
}
