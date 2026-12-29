using System.Numerics;
using Mantis.Core;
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
    private static readonly Vector3 Column = Vector3.Cross(Vector3.UnitX, RimUp);

    // Keep the grip and wheel a single rigid object. Solve each elbow separately
    // as the shoulder leans with the driver and the wrist turns with the rim.
    public sealed class Steering(Mesh arms, Mesh controls)
    {
        private readonly Vertex[] _rest = [.. arms.Vertices];
        private readonly DynamicInstances _wheel = new(1);

        private static (Matrix4x4 Upper, Matrix4x4 Lower) Bend(int side, Matrix4x4 torso, Matrix4x4 turn)
        {
            var shoulder = new Vector3(.245f * side, .32f, .043f);
            var elbow = new Vector3(.353f * side, .192f, .22f);
            var wrist = new Vector3(.245f * side, .203f, .405f);
            var a = Vector3.Transform(shoulder, torso);
            var b = Vector3.Transform(wrist, turn);
            // Keep the elbows out of the driver's chest even through full lock.
            var joint = TwoBonePose.Solve(a, b, elbow - shoulder,
                Vector3.Distance(shoulder, elbow), Vector3.Distance(elbow, wrist)).Joint;
            return (Swing(shoulder, a), Swing(wrist, b));

            Matrix4x4 Swing(Vector3 rest, Vector3 target)
            {
                var from = Vector3.Normalize(elbow - rest);
                var to = Vector3.Normalize(joint - target);
                var q = Quaternion.Normalize(new(Vector3.Cross(from, to), 1 + Vector3.Dot(from, to)));
                return CreateTranslation(-rest) * CreateFromQuaternion(q) * CreateTranslation(target);
            }
        }

        public void Append(List<Batch> batches, DynamicInstances body, Matrix4x4 frame, Matrix4x4 upper, float steer)
        {
            var turn = CreateTranslation(-Hub) * CreateFromAxisAngle(Column, steer * .38f) * CreateTranslation(Hub);
            var left = Bend(-1, upper, turn);
            var right = Bend(1, upper, turn);
            var vertices = arms.Vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                var v = _rest[i];
                var arm = v.Position.X > 0 ? right : left;
                // Weight each whole ring equally so the inside of the elbow
                // cannot pinch as it sweeps past the shoulder.
                float t = v.UV.X;
                var joint = t < .25f ? Matrix4x4.Lerp(upper, arm.Upper, Easing.Smooth(t * 4))
                    : t < .75f ? Matrix4x4.Lerp(arm.Upper, arm.Lower, Easing.Smooth((t - .25f) * 2))
                    : Matrix4x4.Lerp(arm.Lower, turn, Easing.Smooth((t - .75f) * 4));
                vertices[i] = v with
                {
                    Position = Vector3.Transform(v.Position, joint) + Hips,
                    Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, joint))
                };
            }
            arms.MarkVerticesChanged();
            _wheel[0] = new(turn * CreateTranslation(Hips) * frame, Vector4.One);
            batches.Add(body.Bind(arms));
            batches.Add(_wheel.Bind(controls));
        }
    }

    public static (Mesh Shell, Mesh Trim, Mesh Metal, Mesh Driver, Steering Steering) Build(int kart)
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
        var controls = new Shape();
        var wheel = new Vector3[33];
        for (int i = 0; i < wheel.Length; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / (wheel.Length - 1));
            wheel[i] = Hub + .19f * (Vector3.UnitX * cos + RimUp * sin);
        }
        foreach (int i in (ReadOnlySpan<int>)[0, 16, 24]) controls.Rod([Hub, wheel[i]], .02f, .012f, Silver);
        controls.Rod(wheel, .028f, .028f, Black, 12);
        controls.Ball(Hub, new(.052f), paint, 16);
        controls.Rod([wheel[8] - Vector3.UnitX * .016f, wheel[8] + Vector3.UnitX * .016f], .029f, .029f, White);
        // A pennant to find a friend behind the lettuce.
        metal.Rod([new(-.3f, .1f, -.98f), new(-.36f, 1.75f, -1.12f)], .016f, .012f, Silver, 6);
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            Vector3 a = new(-.36f + side * .02f, 1.72f, -1.12f), b = new(-.35f + side * .02f, 1.36f, -1.09f), c = new(-.36f, 1.52f, -1.72f);
            if (side < 0) shell.Quad(a, b, c, c, paint); else shell.Quad(b, a, c, c, paint);
        }

        // The driver leans independently of the steering column and pedals.
        var arms = new Shape();
        var legs = new Shape();
        var hand = kart switch
        {
            1 => Rgb(.04f, .22f, .62f), 2 => Rgb(.85f, .29f, .025f), _ => Rgb(.055f, .037f, .03f)
        };
        foreach (int side in (ReadOnlySpan<int>)[-1, 1]) Grip(controls, side, hand);
        switch (kart)
        {
            case 0: Ladybird(driver); Arms(arms, legs, Black, .045f, hand); break;
            case 1: BlueTit(driver); Arms(arms, legs, hand, .055f, hand, bird: true); break;
            case 2: Frog(driver); Arms(arms, legs, Rgb(.13f, .5f, .04f), .06f, hand); break;
            default: Bee(driver); Arms(arms, legs, Rgb(.03f, .02f, .015f), .05f, hand); break;
        }
        trim.Add(legs.Painted(0, .5f), CreateTranslation(Hips));
        return (shell.Painted(0, .2f), trim.Painted(0, .5f), metal.Painted(.85f, .3f), driver.Painted(0, .55f),
            new(arms.Painted(0, .54f), controls.Painted(0, .44f)));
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

    // Rounded, tapered sections turn with the bend at the elbow or finger joint.
    private static void Limb(Shape s, Vector3 across, Vector4 color, int sides,
        params (Vector3 Point, float Width, float Depth, float Tone)[] rings)
    {
        int last = rings.Length - 1;
        var frames = new (Vector3 X, Vector3 Y)[rings.Length];
        for (int i = 0; i <= last; i++)
        {
            var along = Vector3.Normalize(rings[Math.Min(i + 1, last)].Point - rings[Math.Max(i - 1, 0)].Point);
            var up = Vector3.Normalize(Vector3.Cross(along, across));
            frames[i] = (Vector3.Cross(up, along), up);
        }
        int Row(float u) => (int)MathF.Round(u * last);
        s.Sheet(last, sides, (u, v) =>
        {
            int i = Row(u);
            var (sin, cos) = MathF.SinCos(MathF.Tau * v);
            return rings[i].Point + frames[i].X * (rings[i].Width * cos) + frames[i].Y * (rings[i].Depth * sin);
        }, (u, _) => Tone(color, rings[Row(u)].Tone), round: true);
    }

    private static void Grip(Shape s, int side, Vector4 color)
    {
        var outward = Vector3.UnitX * side;
        var palm = Hub + .19f * outward;
        Vector3 P(float x, float y, float z) => palm + outward * x + RimUp * y + Column * z;
        Limb(s, RimUp, color, 14,
            (P(.081f, -.018f, -.084f), .028f, .025f, .75f), (P(.067f, -.014f, -.067f), .037f, .031f, .82f),
            (P(.055f, -.01f, -.055f), .041f, .035f, .95f),
            (P(.026f, 0, -.044f), .06f, .034f, 1), (P(-.005f, 0, -.044f), .056f, .024f, 1),
            (P(-.026f, .005f, -.04f), .044f, .017f, 1), (P(-.038f, .012f, -.037f), 0, 0, .78f));
        Limb(s, RimUp, Tone(color, 1.05f), 12,
            (P(.012f, .015f, -.054f), .026f, .026f, 1), (P(-.021f, .023f, -.043f), .027f, .023f, 1),
            (P(-.043f, .036f, -.022f), .022f, .022f, .9f), (P(-.043f, .052f, .001f), .02f, .02f, 1),
            (P(-.038f, .058f, .014f), .015f, .015f, 1), (P(-.034f, .062f, .023f), 0, 0, 1));

        // Place each digit on its own tangent to the rim. The short little finger
        // closes less, and the thumb meets the index on the inside of the wheel.
        foreach (var (angle, width, length) in (ReadOnlySpan<(float, float, float)>)
            [(.208f, .0145f, 1f), (.064f, .015f, 1.08f), (-.078f, .0135f, .94f), (-.205f, .0115f, .8f)])
        {
            var radial = outward * MathF.Cos(angle) + RimUp * MathF.Sin(angle);
            var tangent = RimUp * MathF.Cos(angle) - outward * MathF.Sin(angle);
            (Vector3, float, float, float) Pad(float bend, float radius, float tone)
            {
                var (sin, cos) = MathF.SinCos(bend * length);
                var p = Hub + radial * .19f + (radial * cos + Column * sin) * (.028f + width);
                return (p, width * radius, width * radius * 1.12f, tone);
            }
            Limb(s, tangent, color, 10, Pad(-1.12f, 1, .9f), Pad(-.64f, 1.09f, 1), Pad(-.18f, 1.02f, 1.1f),
                Pad(.15f, .92f, .8f), Pad(.48f, 1, 1), Pad(.91f, .93f, 1), Pad(1.21f, .89f, .76f),
                Pad(1.56f, .95f, 1), Pad(1.78f, .75f, 1), Pad(1.97f, 0, .82f));
        }
    }

    private static void Arms(Shape s, Shape legs, Vector4 color, float width, Vector4 hand, bool bird = false)
    {
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            (Vector3, float, float, float) At(float x, float y, float z, float r, float tone = 1) =>
                (new(side * x, y, z), width * r, width * r * .92f, tone);
            Limb(s, Vector3.UnitY, color, 16,
                At(.19f, .34f, .016f, .84f), At(.262f, .318f, .056f, 1.32f), At(.314f, .263f, .116f, 1.17f),
                At(.345f, .217f, .174f, .94f), At(.354f, .196f, .206f, .93f, .91f), At(.35f, .187f, .24f, 1),
                At(.329f, .193f, .289f, 1.11f), At(.296f, .204f, .334f, .94f),
                At(.26f, .21f, .378f, .69f, .86f), At(.233f, .201f, .408f, .49f, .8f));
            if (bird)
            {
                legs.Rod([new(side * .13f, 0, .1f), new(side * .18f, .02f, .45f), new(side * .18f, -.12f, .72f)], .035f, .03f, Rgb(.15f, .17f, .25f));
                continue;
            }
            Limb(legs, Vector3.UnitX, color, 12, At(.14f, 0, .1f, 1.32f), At(.18f, .038f, .32f, 1.25f),
                At(.2f, .04f, .4f, 1.1f), At(.2f, .009f, .485f, .96f), At(.18f, -.12f, .7f, .72f));
            legs.Ball(new(side * .18f, -.1f, .76f), new(width * 1.2f, width * 1.2f, width * 2), hand, 12);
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
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            s.Ball(new(side * .3f, .3f, .12f), new(.07f, .2f, .24f), blue, 20, null, d => d.Y < -.3f ? White : blue, CreateRotationX(.7f) * CreateRotationY(side * -.3f));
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
