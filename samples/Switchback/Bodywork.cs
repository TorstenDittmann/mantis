using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Shape;

namespace MantisProject;

/// <summary>The car's looks: a wedge with flared arches, a stripe and a wing.</summary>
internal static class Bodywork
{
    private static readonly Vector4 White = Rgb(.86f, .83f, .76f), Stripe = Rgb(.9f, .13f, .02f), Black = Rgb(.018f, .018f, .02f), Teal = Rgb(.02f, .3f, .33f), Silver = Rgb(.55f, .55f, .56f);

    // From tail to nose: how far along, half of the width, and the heights of bottom, shoulder and deck, then the roof's half width and height.
    private static readonly (float Z, float Wide, float Bottom, float Shoulder, float Deck, float Roof, float Top)[] Ribs =
    [
        (-2.08f, .78f, .06f, .33f, .4f, .68f, .42f), (-1.9f, .89f, -.1f, .35f, .45f, .72f, .48f), (-1.25f, .97f, -.13f, .36f, .47f, .7f, .52f),
        (-.95f, .95f, -.15f, .34f, .46f, .66f, .58f), (-.45f, .92f, -.16f, .31f, .43f, .56f, .85f), (.12f, .91f, -.16f, .3f, .41f, .56f, .86f),
        (.86f, .92f, -.16f, .29f, .38f, .7f, .43f), (1.3f, .97f, -.14f, .28f, .35f, .68f, .39f), (1.75f, .93f, -.12f, .2f, .27f, .66f, .3f), (2.12f, .84f, -.06f, .06f, .11f, .6f, .13f)
    ];
    private const int CabinFrom = 3, CabinTo = 6;

    /// <summary>Paint and trim. The glass is a part of its own, because it shines more.</summary>
    public static (Mesh Paint, Mesh Trim, Mesh Glass, Mesh Lamps) Build()
    {
        Shape paint = new(), trim = new(), glass = new(), lamps = new();
        for (int i = 0; i + 1 < Ribs.Length; i++)
        {
            Vector3[] near = Section(i), far = Section(i + 1);
            for (int s = 0; s + 1 < near.Length; s++)
            {
                bool cabin = i is >= CabinFrom and < CabinTo;
                var (into, color) = s switch
                {
                    0 => (trim, Black),
                    1 => (paint, i is 0 or 8 ? White : Teal),
                    2 or 3 => (paint, White),
                    // The side windows, and the screens in front of and behind the roof.
                    4 when cabin => (glass, Vector4.One),
                    5 or 6 when i is CabinFrom or CabinTo - 1 => (glass, Vector4.One),
                    6 => (paint, Stripe),
                    _ => (paint, White)
                };
                Vector3 n0 = Normal(i, s), n1 = Normal(i + 1, s);
                foreach (int side in (ReadOnlySpan<int>)[1, -1])
                {
                    var flip = new Vector3(side, 1, 1);
                    Vector3 a = near[s] * flip, b = near[s + 1] * flip, c = far[s + 1] * flip, d = far[s] * flip;
                    if (side > 0) into.Quad(b, a, d, c, n0, n1, color, color);
                    else into.Quad(a, b, c, d, n0 * flip, n1 * flip, color, color);
                }
            }
        }
        // The flat tail and nose.
        foreach (int end in (ReadOnlySpan<int>)[0, Ribs.Length - 1])
        {
            var rib = Section(end);
            for (int s = 0; s + 1 < rib.Length; s++)
            {
                Vector3 a = rib[s], b = rib[s + 1], c = b with { X = -b.X }, d = a with { X = -a.X };
                if (end == 0) trim.Quad(a, d, c, b, Black);
                else paint.Quad(a, b, c, d, White);
            }
        }

        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            // Pillars.
            paint.Bar(new(side * .82f, .42f, .84f), new(side * .57f, .85f, .13f), .055f, White);
            paint.Bar(new(side * .82f, .45f, -.93f), new(side * .57f, .84f, -.46f), .07f, White);
            trim.Bar(new(side * .885f, .42f, -.2f), new(side * .57f, .85f, -.2f), .045f, Black);
            // Wheel arches: a dark hollow with a painted lip.
            foreach (float z in (ReadOnlySpan<float>)[1.3f, -1.25f])
            {
                var hub = new Vector3(side * .7f, -.16f, z);
                // Recess the center so the stationary cover doesn't hide the spinning spokes.
                trim.Lathe(hub, new(side, 0, 0), 28, (_, _) => Black, (.455f, 0), (.455f, .285f), (.29f, .285f), (.24f, .22f), (0, .22f));
                for (int k = 0; k < 12; k++)
                {
                    float a = k * MathF.PI / 12, b = a + MathF.PI / 12;
                    Vector3 Rim(float angle, float radius, float x) => new(side * x, -.16f + MathF.Sin(angle) * radius, z + MathF.Cos(angle) * radius);
                    Face(Rim(a, .45f, 1.03f), Rim(a, .53f, 1.0f), Rim(b, .53f, 1.0f), Rim(b, .45f, 1.03f));
                    Face(Rim(a, .53f, 1.0f), Rim(a, .56f, .93f), Rim(b, .56f, .93f), Rim(b, .53f, 1.0f));
                    Face(Rim(a, .45f, .95f), Rim(a, .45f, 1.03f), Rim(b, .45f, 1.03f), Rim(b, .45f, .95f));
                }
            }
            // Skirts, mirrors, lamps and the wing's feet.
            trim.Box(new(side * .93f, -.2f, .03f), new(.08f, .07f, 1.65f), Black);
            trim.Bar(new(side * .8f, .39f, .56f), new(side * 1, .5f, .62f), .034f, Black);
            paint.Box(new(side * 1, .5f, .62f), new(.2f, .11f, .1f), Stripe);
            glass.Box(new(side * 1, .5f, .568f), new(.166f, .085f, .01f), White);
            trim.Box(new(side * .56f, .19f, 2.0f), new(.36f, .055f, .1f), Rgb(1, .93f, .78f), Matrix4x4.CreateRotationY(side * .16f));
            // Inset three lenses in each tail light. Carry the stripe over the fascia.
            trim.Box(new(side * .48f, .296f, -2.09f), new(.54f, .128f, .024f), Rgb(.115f, .029f, .02f));
            for (int lens = 0; lens < 3; lens++)
                lamps.Box(new(side * (.31f + .17f * lens), .3f, -2.108f), new(.146f, .063f, .024f), Rgb(1, .025f, .008f));
            for (int i = 0; i < 3; i++)
                trim.Box(new(side * .586f, .108f + i * .034f, -2.095f), new(.34f, .011f, .055f), Rgb(.083f, .096f, .108f), Matrix4x4.CreateRotationX(.4f));
            paint.Box(new(side * .77f, .206f, -2.09f), new(.025f, .26f, .02f), White);
            trim.Bar(new(side * .52f, .44f, -1.72f), new(side * .52f, .8f, -1.9f), .05f, Black);
            trim.Bar(new(side * .52f, .49f, -1.47f), new(side * .52f, .8f, -1.9f), .035f, Black);
            paint.Box(new(side * .92f, .82f, -1.92f), new(.03f, .22f, .44f), Stripe);
            trim.Lathe(new(side * .3f, .02f, -2.02f), -Vector3.UnitZ, 16, (_, _) => Silver, (.085f, 0), (.085f, .14f), (.065f, .14f), (.06f, .02f));
            trim.Box(new(side * .42f, .4f, 1.52f), new(.3f, .03f, .26f), Black, Matrix4x4.CreateRotationX(.17f));

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                if (side > 0) paint.Quad(d, c, b, a, White);
                else paint.Quad(a, b, c, d, White);
            }
        }
        paint.Box(new(0, .83f, -1.92f), new(1.82f, .045f, .36f), Stripe, Matrix4x4.CreateRotationX(-.12f));
        trim.Box(new(0, .815f, -2.096f), new(1.82f, .065f, .026f), Black);
        paint.Box(new(0, .286f, -2.091f), new(.30f, .27f, .026f), Stripe);
        trim.Box(new(0, .285f, -2.111f), new(.164f, .064f, .015f), Black);
        for (int i = -1; i <= 1; i++)
            trim.Box(new(i * .044f, .285f, -2.123f), new(.018f, .042f, .01f), Silver, Matrix4x4.CreateRotationZ(.48f));
        trim.Box(new(0, -.13f, 2.08f), new(1.62f, .04f, .3f), Black);
        trim.Box(new(0, .04f, 2.13f), new(1.1f, .1f, .03f), Black);
        for (int i = 0; i < 5; i++) trim.Box(new((i - 2) * .26f, -.06f, -2.02f), new(.025f, .2f, .3f), Black);
        paint.Box(new(0, .9f, -.12f), new(.34f, .09f, .5f), Stripe);
        trim.Box(new(0, .905f, .135f), new(.28f, .06f, .02f), Black);

        return (paint.Mesh(new(Vector4.One, 0, .22f)), trim.Mesh(new(Vector4.One, .1f, .5f)), glass.Mesh(new(new(.015f, .025f, .03f, 1), .2f, .06f)),
            lamps.Mesh(new(Vector4.One, 0, .22f, Emissive: new(.75f, .032f, .012f))));
    }

    // Half of a rib, from the middle of the floor up to the middle of the roof.
    private static Vector3[] Section(int rib)
    {
        var r = Ribs[rib];
        float round = (r.Top - r.Deck) * .05f + .012f;
        return
        [
            new(0, r.Bottom, r.Z), new(r.Wide * .93f, r.Bottom, r.Z), new(r.Wide, float.Lerp(r.Bottom, r.Shoulder, .45f), r.Z), new(r.Wide * .97f, r.Shoulder, r.Z),
            new(r.Wide * .9f, r.Deck, r.Z), new(r.Roof, r.Top, r.Z), new(.24f, r.Top + round, r.Z), new(0, r.Top + round * 1.3f, r.Z)
        ];
    }

    // Smooth along the car, with a crease along every line of it.
    private static Vector3 Normal(int rib, int strip)
    {
        var sum = Vector3.Zero;
        for (int i = Math.Max(0, rib - 1); i < Math.Min(Ribs.Length - 1, rib + 1); i++)
        {
            Vector3[] near = Section(i), far = Section(i + 1);
            var n = Vector3.Cross(near[strip] - far[strip + 1], near[strip + 1] - far[strip]);
            if (n.LengthSquared() > 1e-10f) sum += Vector3.Normalize(n);
        }
        sum = Vector3.Normalize(sum);
        // Outward: away from the middle of the car.
        var at = Section(rib);
        return Vector3.Dot(sum, (at[strip] + at[strip + 1]) / 2 - new Vector3(0, .15f, at[strip].Z)) < 0 ? -sum : sum;
    }

    /// <summary>A tire on a rim with ten spokes. The outside faces +X.</summary>
    public static (Mesh Tire, Mesh Rim) Wheel()
    {
        const float R = Car.Radius, W = Car.TireWidth / 2;
        Shape tire = new(), rim = new();
        tire.Lathe(default, Vector3.UnitX, 40, (p, s) => p == 3 && s % 2 == 0 ? Rgb(.012f, .012f, .012f) : p == 5 ? Rgb(.5f, .1f, .03f) : Rgb(.028f, .028f, .03f),
            (.05f, -W * .8f), (.24f, -W), (R - .03f, -W), (R, -W * .8f), (R, W * .8f), (R - .03f, W), (.31f, W + .003f), (.255f, W));
        rim.Lathe(default, Vector3.UnitX, 40, (p, _) => p < 2 ? Silver : Black, (.255f, W), (.24f, W - .01f), (.225f, W * .35f), (0, W * .3f));
        for (int i = 0; i < 10; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 10);
            var way = new Vector3(0, cos, sin);
            rim.Bar(new Vector3(W * .95f, 0, 0) + way * .05f, new Vector3(W * .94f, 0, 0) + way * .24f, .032f, Silver);
        }
        rim.Lathe(default, Vector3.UnitX, 12, (_, _) => Stripe, (.06f, W * .4f), (.055f, W * .95f), (0, W));
        return (tire.Mesh(new(Vector4.One, 0, .85f)), rim.Mesh(new(Vector4.One, .75f, .3f)));
    }
}
