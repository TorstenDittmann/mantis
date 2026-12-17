using System.Numerics;
using static System.MathF;

namespace MantisProject;

internal sealed partial class Workshop
{
    private static Part Case()
    {
        var work = new Lathe();
        var center = -1.62f * Z;
        work.Grid(Velvet, 56, 34, (u, v) =>
        {
            var offset = (u - .5f) * 32 * X + (v - .5f) * 28 * Y;
            float glow = Exp(-.12f * offset.LengthSquared());
            return new(center + offset, Z, Vector4.Lerp(Dye(0x080e1c), Dye(0x21435b), glow), default);
        });
        // A midnight clock dial with an openwork brass register and a dark blue edge.
        var dial = center + Z * .048f;
        work.Tube(Steel, dial, new(0, .49f, .02f), .177f, Blue);
        foreach (float r in new[] { 2.118f, 2.23f, 2.58f })
            work.Ring(Brass, dial, X * r, Y * r, .015f, 0xa76a37, 108);
        work.Ring(Steel, dial, X * 2.67f, Y * 2.67f, .076f, 0x1d2b49, 108);
        for (int i = 0; i < 120; i++)
        {
            float a = i * Tau / 120;
            var p = dial + Polar(a) * 2.163f;
            bool major = i % 5 == 0;
            work.Block(Brass, p, new(major ? .123f : .039f, .012f, .02f), a, 0xac7145);
            if (major)
            {
                var x = Polar(a);
                var y = Polar(a + PI / 2);
                work.Ring(Brass, dial + x * 2.406f, .17f * x, .103f * y, .013f, 0x96562d, 18);
                work.Orb(Glaze, dial + 2.406f * x, new(.041f), Enamel, 10);
            }
        }
        foreach (int side in Signs)
        {
            var x = side * X;
            foreach (int vertical in Signs)
            {
                var y = vertical * Y;
                var origin = dial + x * 3.93f + y * .063f;
                for (int j = 0; j < 3; j++)
                {
                    float r = 1.36f + j * .27f;
                    work.Ring(Brass, origin + y * r, -x * r, -y * r, .014f, 0x7d4823, 32, .395f, PI / 2);
                }
                work.Ring(Brass, origin - x * .31f + y * .358f, x * .265f, y * .265f,
                    .014f, 0x91542e, 22, -PI / 2, PI * 1.29f);
            }
            work.Tube(Brass, dial + 4.073f * x - 4 * Y, dial + 4.073f * x + 4 * Y, .018f, 0x7f4625);
        }
        return work.Finish();
    }
}
