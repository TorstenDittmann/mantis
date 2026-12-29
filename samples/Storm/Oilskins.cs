using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Vector3;

namespace MantisProject;

/// <summary>The captain's left grip and wet-weather sleeve, using the materials from the ship's set.</summary>
internal static class Oilskins
{
    // The handle runs along X through the origin. Build the patterns in millimetres.
    public static readonly Vector3 Cuff = new(-.082f, .054f, -.020f);
    public static readonly Vector3 Arm = Normalize(new(-.85f, .15f, -.26f));

    public static Mesh Glove(Mesh leather)
    {
        var glove = new Pattern(350);
        // The heel of the hand rolls out of the wrist into the arch across the knuckles.
        glove.Tube(UnitY, 24,
            new(new(-99, 57, -25), 22, 24), new(new(-85, 54, -21), 36, 37),
            new(new(-72, 52, -17), 33, 35), new(new(-62, 48, -14), 29, 31, .77f),
            new(new(-49, 42, -10), 26, 33), new(new(-35, 37, -6), 22, 34),
            new(new(-14, 36, -4), 20, 34), new(new(7, 35, -4), 18, 32),
            new(new(23, 33, -4), 16, 30), new(new(35, 30, -4), 14, 26),
            new(new(43, 27, -5), 10, 19), new(new(47, 26, -5), 1, 2));

        // The index and middle fingers take the load. The little finger is shorter
        // and draws in as it curls. Allow the leather to bunch at each joint.
        Finger(-34, 11.5f, 1.01f, 1, 2);
        Finger(-11, 12.2f, 1.07f, 3, 1);
        Finger(12, 11.1f, .99f, 0, -2);
        Finger(33, 9.6f, .87f, -3, -5);

        void Finger(float x, float radius, float length, float rise, float tuck)
        {
            Ring At(float bend, float reach, float size, float tone = 1)
            {
                float a = bend * length, r = 17 + radius + reach;
                float root = Max(0, 1 - bend * .65f);
                var p = new Vector3(x + tuck * bend * .29f, r * Cos(a) + rise * root, r * Sin(a));
                return new(p, radius * size, (radius + 1) * size, tone);
            }
            glove.Tube(UnitX, 14,
                At(.17f, 6, 1.05f), At(.49f, 6, 1.14f), At(.72f, 4, 1),
                At(.98f, 2, .96f), At(1.14f, 2, 1.06f), At(1.29f, 2, 1.07f),
                At(1.44f, 1, .97f, .78f), At(1.59f, .5f, .99f), At(1.95f, .6f, .94f),
                At(2.16f, 1, .97f), At(2.31f, 1, .98f), At(2.5f, 0, .87f, .78f),
                At(2.77f, -.6f, .91f), At(3.07f, -1, .86f), At(3.26f, -1, .69f),
                At(3.38f, -1, .42f), At(3.44f, -1, .06f));
        }

        // Oppose the fingers from behind the bar and meet the curled index fingertip.
        glove.Tube(UnitX, 16,
            new(new(-43, 42, -19), 19, 18), new(new(-48, 29, -24), 18, 18),
            new(new(-50, 15, -27), 15, 16), new(new(-51, 1, -29), 14, 14),
            new(new(-50, -11, -27), 14, 14), new(new(-46, -22, -21), 12, 12, .8f),
            new(new(-41, -29, -13), 12, 12), new(new(-35, -32, -6), 10, 10),
            new(new(-32, -34, -2), 7, 7), new(new(-30, -35, 0), .8f, .8f));
        return glove.Cut(leather);
    }

    public static Mesh[] Sleeve(Mesh coat, Mesh band)
    {
        var cloth = new Pattern(600);
        var tape = new Pattern(1000);
        // The reflective strips lie on the rolled cuff and over the longer diagonal folds.
        static Ring At(float distance, float radius, float tone = 1) =>
            new(Cuff * 1000 + Arm * distance, radius, radius * .94f, tone, distance);
        tape.Tube(UnitY, 32, At(-11, 36, .54f), At(-8, 43), At(-3, 45), At(7, 45), At(10, 43, .63f));
        cloth.Tube(UnitY, 32,
            At(8, 42, .58f), At(13, 48), At(19, 51), At(23, 49), At(26, 44, .6f),
            At(32, 49), At(41, 54), At(49, 53), At(59, 48, .78f), At(67, 51),
            At(83, 59), At(96, 60), At(112, 55), At(121, 57), At(132, 58, .74f));
        tape.Tube(UnitY, 32,
            At(130, 58, .58f), At(133, 60), At(138, 61), At(154, 63), At(170, 62),
            At(175, 63), At(179, 60, .61f));
        cloth.Tube(UnitY, 32,
            At(177, 60, .62f), At(183, 64), At(197, 66), At(216, 61, .8f),
            At(227, 64), At(242, 71), At(254, 70), At(271, 62, .73f),
            At(295, 69), At(327, 74), At(345, 71), At(366, 76), At(430, 78), At(900, 82));
        return [cloth.Cut(coat), tape.Cut(band)];
    }

    private readonly record struct Ring(Vector3 Center, float Width, float Depth, float Tone = 1, float? Sleeve = null);

    private sealed class Pattern(float tile)
    {
        private readonly List<Vertex> _points = [];
        private readonly List<uint> _faces = [];

        public void Tube(Vector3 across, int sides, params Ring[] rings)
        {
            uint first = (uint)_points.Count;
            var points = new Vector3[rings.Length, sides];
            for (int row = 0; row < rings.Length; row++)
            {
                var r = rings[row];
                var forward = Normalize(rings[Math.Min(row + 1, rings.Length - 1)].Center - rings[Math.Max(0, row - 1)].Center);
                var up = Normalize(Cross(forward, across));
                var right = Cross(up, forward);
                for (int i = 0; i < sides; i++)
                {
                    float a = MathF.Tau * i / sides;
                    var radius = right * (r.Width * Cos(a)) + up * (r.Depth * Sin(a));
                    var p = r.Center + radius;
                    if (r.Sleeve is { } d)
                    {
                        // Wet cloth buckles on the bias. Carry the folds through the reflective tape.
                        float fold = Sin(a * 3 + d * .026f) + .6f * Cos(5 * a - d * .044f);
                        p += radius * (.038f * fold) + Arm * (Min(12, d * .09f + 2) * Sin(2 * a + d * .011f));
                    }
                    points[row, i] = p;
                }
            }
            float along = 0;
            for (int row = 0; row < rings.Length; row++)
            {
                if (row > 0) along += Distance(rings[row - 1].Center, rings[row].Center);
                var r = rings[row];
                for (int i = 0; i <= sides; i++)
                {
                    int col = i % sides;
                    var around = points[row, (i + 1) % sides] - points[row, (i + sides - 1) % sides];
                    var length = points[Math.Min(row + 1, rings.Length - 1), col] - points[Math.Max(0, row - 1), col];
                    var normal = Normalize(Cross(around, length));
                    float tone = r.Tone * (r.Sleeve != null && col % (sides / 2) == 0 ? .72f : 1);
                    _points.Add(new(points[row, col] * .001f, normal, new(tone, tone, tone, 1),
                        new(MathF.Tau * rings[0].Width * i / sides / tile, along / tile)));
                    if (i == sides || row + 1 == rings.Length) continue;
                    uint a = first + (uint)(row * (sides + 1) + i), b = a + (uint)sides + 1;
                    _faces.AddRange([a, a + 1, b, b, a + 1, b + 1]);
                }
            }
        }

        public Mesh Cut(Mesh fabric) => new([.. _points], [.. _faces])
        {
            Material = fabric.Material, Maps = fabric.Maps, Uv1 = [.. _points.Select(v => v.UV)]
        };
    }
}
