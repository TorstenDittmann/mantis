using System.Numerics;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>Who looks through a door that is a hand's breadth open: a dark hall, and fingers that hold the leaf. The face comes from <see cref="Folk.People"/>.</summary>
internal static class Behind
{
    private static readonly Look Skin = new("ash", default) { Plain = new(new(.40f, .240f, .155f, 1), 0, .55f, default) }, Nail = new("ash", default) { Plain = new(new(.50f, .330f, .250f, 1), 0, .30f, default) };

    /// <summary>A dark hall. X is the left end of the bay, Z the front of the house.</summary>
    public static void Hall(Maker m, float x, float z)
    {
        float back = z - .95f; m.Flat(Looks.Sooty, new(x, .3f, back), new(1.8f, 0, 0), new(0, 2, 0), Vector3.UnitZ, new(.35f)); m.Flat(Looks.Dark, new(x + .05f, .3f, back), new(0, 0, .9f), new(0, 2, 0), Vector3.UnitX); m.Flat(Looks.Dark, new(x + 1.75f, .3f, back), new(0, 0, .9f), new(0, 2, 0), -Vector3.UnitX); m.Flat(Looks.Dark, new(x, 2.2f, back), new(1.8f, 0, 0), new(0, 0, .9f), -Vector3.UnitY); m.Flat(Looks.Floor, new(x, .34f, back), new(1.8f, 0, 0), new(0, 0, .9f), Vector3.UnitY, new(.5f));
        // A step up into the house, and somebody's shoes before it.
        m.Timber(Looks.Smoked, new(x + .06f, .47f, z - .74f), new(x + 1.74f, .47f, z - .74f), .40f, .06f, Vector3.UnitZ, new(.7f), .003f); foreach (int i in (int[])[0, 1]) Things.Put(m, new(x + .62f + i * .11f, .37f, z - .42f), 1.5f + .12f * i, q => Things.Sandal(q, .22f));
    }
    /// <summary>The hand that holds the door.</summary>
    public static void Shape(Maker m, float x, float z, int seed)
    {
        // Four fingers round the edge of the leaf, which stands .15 further than when it is shut. Whose face it is, says Momiji.
        float tall = 1.36f + .10f * Maker.Dice(seed, 520);
        for (int i = 0; i < 4; i++)
        {
            float y = tall - .26f - i * .0188f, edge = x + .222f, reach = i switch { 0 => .030f, 1 => .040f, 2 => .037f, _ => .022f }, thick = i == 3 ? .0070f : .0082f;
            m.Tube(Skin, [new(edge - .040f, y + .006f, z - .035f), new(edge - .020f, y + .004f, z + .022f), new(edge - .006f, y + .002f, z + .0415f), new(edge + reach * .45f, y, z + .0445f), new(edge + reach, y - .002f, z + .0405f)], t => thick * (1.02f - .26f * t + .10f * Exp(-Pow((t - .55f) / .07f, 2)) + .06f * Exp(-Pow((t - .80f) / .05f, 2))), null, 14, null, 0, true);
            m.Sheet(Nail, (u, v) => { float a = (u - .5f) * 2, w = thick * .62f * Sqrt(Max(0, 1 - Pow(Abs(v * 2 - 1), 5))); return new(edge + reach - .0105f + v * .0100f, y - .0015f + a * w, z + .0405f + thick * .80f - .0016f * a * a - .0012f * v); }, 8, 6, Vector3.UnitZ, (u, v) => new(u, v));
        }
    }
}
