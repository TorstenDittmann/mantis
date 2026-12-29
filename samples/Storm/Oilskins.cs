using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Vector3;

namespace MantisProject;

/// <summary>Wet weather work gloves and jacket. The bar passes along X through the origin.
/// The back of the left hand faces up, the thumb is on the right and the wrist is towards +Z.</summary>
internal static class Oilskins
{
    // Work in millimetres until the mesh is cut. The wrist is the pivot shared by the glove and coat.
    public static Vector3 Wrist(bool overhand) => Bend(new(-6, 32, 81), overhand) * .001f;

    // An overhand torch grip deviates towards the thumb. Keep the contact patch on
    // the cylinder fixed while turning the heel and the wrist towards the elbow.
    private static Vector3 Bend(Vector3 p, bool overhand)
    {
        if (!overhand) return p;
        float angle = .73f * Sea.Smooth(27, 98, p.Z);
        return Transform(p, Quaternion.CreateFromAxisAngle(UnitY, angle));
    }

    private static readonly Vector3 Hide = new(.149f, .077f, .037f), Edge = new(.065f, .032f, .017f),
        Rubber = new(.022f, .027f, .033f), Canvas = new(.046f, .063f, .078f),
        Shell = new(.45f, .191f, .022f), Tape = new(.28f, .33f, .32f), Thread = new(.53f, .32f, .14f);

    // Neutralise the colour of each scan so the piping, tape and leather share its grain.
    public static SurfaceMaps Grain(Mesh sample, int midtone)
    {
        var maps = sample.Maps!;
        var image = maps.BaseColor!.Image;
        var pixels = (byte[])image.Pixels.Clone();
        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte tone = (byte)Math.Clamp(220 + 2 * (pixels[i] - midtone), 0, 255);
            pixels[i] = pixels[i + 1] = pixels[i + 2] = tone;
        }
        return new(new(new Atlas(image.Width, image.Height, pixels)), maps.Normal);
    }

    public static Mesh Glove(SurfaceMaps leather, float radius, bool overhand = false)
    {
        var glove = new Pattern(248, overhand);
        // From the heel to the knuckles. Flatten the underside over the handle, fan out
        // the metacarpals, and let the little finger fall behind the other three.
        float extra = radius - 17;
        glove.Loft(UnitX, 48, .73f, (p, a) =>
        {
            float knuckle = Exp(-Pow((p.Z - 2) / 25, 2)), back = Max(0, -Sin(a));
            float ridge = Cos((p.X - 12) * .282f);
            p.Y += knuckle * (extra + p.X * .055f + back * (2.5f * ridge - 1));
            p.Z += knuckle * Max(0, -p.X * .23f);
            float valley = back * knuckle * (.5f - .5f * ridge);
            return (p, 1 - .32f * valley);
        },
            new(new(-6, 32, 105), 26, 20, Edge), new(new(-6, 32, 89), 35, 28, Edge),
            new(new(-6, 32, 76), 33, 25, Hide * .7f), new(new(-6, 32, 70), 34, 25, Hide),
            new(new(-5, 32, 62), 35, 24, Hide * .82f), new(new(-4, 32, 52), 38, 25, Hide),
            new(new(-2, 32, 43), 41, 24, Hide), new(new(0, 32, 33), 44, 23, Hide),
            new(new(1, 32, 23), 46, 21, Hide), new(new(1, 32, 14), 47, 19, Hide),
            new(new(1, 32, 5), 46, 18, Hide), new(new(1, 32, -4), 45, 17, Hide),
            new(new(1, 32, -10), 43, 14, Edge), new(new(1, 32, -15), 37, 5, Edge));

        // Padded back panel. The bound edges and the double row of thread follow the
        // arch of the glove, clear of the four flexing knuckles.
        glove.Loft(UnitX, 40, .64f, (p, a) =>
        {
            p.Y -= .0058f * p.X * p.X;
            p.Z += .004f * p.X * p.X;
            return (p, 1);
        },
            Pad(72, 21, 55, 1, Edge), Pad(68, 27, 55, 3, Rubber), Pad(64, 28, 55, 4, Canvas),
            Pad(55, 30, 55, 4, Canvas), Pad(39, 34, 54, 5, Canvas), Pad(29, 36, 53, 5, Canvas),
            Pad(25, 36, 53, 4, Rubber), Pad(23, 35, 52, 2, Rubber), Pad(22, 33, 51, 1, Edge));
        static Section Pad(float z, float w, float y, float h, Vector3 dye) => new(new(-3, y, z), w, h, dye);
        for (int i = -5; i <= 5; ++i)
        {
            float x = i * 5 - 3;
            Vector3 Seam(float u) => new(u, 58.3f - .0058f * u * u, 30 + .004f * u * u);
            glove.Stitch(Seam(x - 1.65f), Seam(x + 1.65f));
        }

        Finger(34, 11.5f, 2, 2, -3);
        Finger(11, 12, 3, 0, -1);
        Finger(-12, 11.3f, 0, -3, 2);
        Finger(-33, 10, -4, -8, 5);

        void Finger(float x, float width, float height, float reach, float tuck)
        {
            // Keep the proximal phalanx straighter than the two shorter bones. The
            // distal pad turns in below the bar and flattens against the underside.
            Section At(float y, float z, float w, float d, Vector3 dye)
            {
                float bend = Math.Clamp((18 - y) / 44, 0, 1);
                return new(new(x + tuck * bend, y + height * (1 - bend) + extra * Math.Clamp(y / 22, -1, 1),
                    z + reach * bend * bend - extra * Math.Clamp(-z / 24, 0, 1)), w * width, d * width, dye);
            }
            glove.Loft(UnitX, 16, .85f, (p, a) => (p, .64f + .36f * Abs(Sin(a))),
                At(33, 14, 1.15f, 1, Edge), At(35, 1, 1.07f, 1.22f, Hide), At(33, -11, 1.02f, 1.18f, Hide),
                At(28, -21, .99f, 1, Hide), At(20, -28, 1, .96f, Hide), At(15, -30, 1, .94f, Hide),
                At(11, -31, .96f, .90f, Edge), At(8, -31, .95f, .95f, Hide),
                At(-6, -29, .94f, .95f, Hide), At(-13, -26, .94f, .93f, Hide),
                At(-17, -23, .90f, .86f, Edge), At(-20, -20, .91f, .88f, Hide),
                At(-25, -11, .90f, .85f, Hide), At(-26, 1, .86f, .80f, Hide),
                At(-25, 8, .65f, .59f, Hide), At(-24, 11, .15f, .13f, Edge));
        }

        // Sweep the thumb from the fleshy base on the palm side to oppose the index.
        glove.Loft(UnitX, 20, .84f, null,
            new(new(17, 28, 60), 14, 13, Edge), new(new(25, 23, 50), 20, 19, Hide),
            new(new(31, 19, 42), 19, 18, Hide), new(new(38, 14, 34 + extra), 16, 17, Hide),
            new(new(43, 9, 30 + extra), 15, 14, Hide), new(new(45, 3, 28 + extra), 14, 13, Hide),
            new(new(44, -5, 28 + extra), 13, 13, Edge), new(new(40, -12, 26 + extra), 14, 13, Hide),
            new(new(33, -19, 24 + extra), 13, 12, Hide), new(new(25, -25, 19 + extra), 11, 10, Hide),
            new(new(20, -27, 17 + extra), 7, 7, Hide), new(new(18, -28, 16 + extra), 1, 1, Edge));
        return glove.Cut(leather, .89f);
    }

    public static Mesh Sleeve(SurfaceMaps coat)
    {
        var sleeve = new Pattern(390);
        // A low neoprene seal goes under the cuff. Keep its inside closed as the wrist pivots.
        static Section Seal(float z, float w, float h, Vector3 dye) => new(new(0, 0, z), w, h, dye);
        sleeve.Loft(UnitX, 40, .88f, null,
            Seal(-15, 23, 17, Edge), Seal(-10, 35, 26, Edge), Seal(-6, 38, 29, Rubber),
            Seal(-4, 39, 31, Canvas), Seal(0, 40, 32, Rubber), Seal(2, 40, 32, Rubber),
            Seal(3, 40, 32, Edge), Seal(4, 40, 32, Thread), Seal(5, 40, 32, Edge),
            Seal(6, 40, 32, Rubber), Seal(17, 41, 33, Rubber), Seal(18, 41, 33, Canvas),
            Seal(19, 40, 32, Rubber), Seal(26, 39, 32, Rubber), Seal(54, 41, 33, Canvas));

        // The storm flap is gathered at the wrist and cut wider over the forearm.
        // Bias the folds towards the inner elbow, with a flat-felled seam along the outside.
        static Section At(float d, float r, Vector3 dye) => new(new(0, 0, d), r, r * .88f, dye);
        sleeve.Loft(UnitX, 56, .96f, (p, a) =>
        {
            float d = p.Z, gather = Math.Clamp((d - 25) / 47, 0, 1);
            float seam = Exp(-Pow((a - 2.24f) * 12, 2));
            float bias = Sin(3 * a - d * .018f) + .6f * Sin(4 * a + d * .036f);
            float fold = Sin(6 * a + d * .047f + bias);
            float offset = .027f * bias + gather * (.034f * fold + .02f * Sin(9 * a + d * .008f)) + .018f * seam;
            p.X *= 1 + offset;
            p.Y *= 1 + offset;
            p.Z += (2 + gather * 8) * Cos(2 * a + d * .016f) + gather * 2 * Sin(5 * a - d * .02f);
            return (p, 1 + gather * fold * .13f - .45f * seam);
        },
            At(21, 32, Rubber), At(21.5f, 42, Rubber), At(23, 46, Canvas), At(26, 47, Canvas),
            At(29, 47, Rubber), At(30, 47, Shell * .6f), At(33, 49, Shell), At(39, 51, Shell),
            At(43, 50, Shell * .82f), At(46, 48, Shell * .52f), At(53, 52, Shell),
            At(61, 55, Shell), At(69, 55, Shell * .89f), At(84, 51, Shell * .64f),
            At(89, 53, Shell * .82f), At(104, 59, Shell), At(108, 60, Shell * .8f),
            At(110, 60, Edge), At(111, 61, Canvas), At(116, 62, Canvas),
            At(117, 62, Tape), At(128, 63, Tape), At(134, 63, Tape),
            At(135, 63, Canvas), At(140, 62, Canvas), At(141, 61, Rubber), At(143, 60, Shell * .55f),
            At(149, 59, Shell * .72f), At(163, 65, Shell), At(177, 67, Shell), At(186, 66, Shell),
            At(206, 60, Shell * .69f), At(217, 63, Shell), At(236, 72, Shell), At(245, 72, Shell),
            At(261, 67, Shell * .8f), At(287, 73, Shell), At(305, 70, Shell * .8f),
            At(315, 67, Edge), At(320, 72, Canvas), At(345, 78, Canvas), At(367, 76, Canvas),
            At(371, 74, Rubber), At(374, 74, Shell * .65f), At(390, 78, Shell), At(432, 82, Shell),
            // Continue the upper sleeve behind the near plane when looking straight down
            // at a world-space grip. The wrist and forearm keep their original scale.
            At(480, 78, Shell * .82f), At(510, 83, Shell), At(620, 86, Shell), At(1190, 87, Shell));
        return sleeve.Cut(coat, .87f);
    }

    private readonly record struct Section(Vector3 Center, float Width, float Depth, Vector3 Dye);

    private sealed class Pattern(float tile, bool overhand = false)
    {
        private readonly List<Vertex> _points = [];
        private readonly List<uint> _faces = [];

        public void Stitch(Vector3 start, Vector3 end) => Loft(UnitY, 5, 1, null,
            new(start, .58f, .58f, Thread), new(end, .58f, .58f, Thread));

        public void Loft(Vector3 across, int sides, float power,
            Func<Vector3, float, (Vector3 Position, float Shade)>? shape, params Section[] rings)
        {
            uint first = (uint)_points.Count;
            var points = new (Vector3 Position, float Shade)[rings.Length, sides];
            float Curve(float x) => CopySign(Pow(Abs(x), power), x);
            for (int row = 0; row < rings.Length; row++)
            {
                var r = rings[row];
                var forward = Normalize(rings[Math.Min(row + 1, rings.Length - 1)].Center - rings[Math.Max(0, row - 1)].Center);
                var up = Normalize(Cross(forward, across));
                var right = Cross(up, forward);
                for (int i = 0; i < sides; i++)
                {
                    float a = MathF.Tau * i / sides;
                    var p = r.Center + right * (r.Width * Curve(Cos(a))) + up * (r.Depth * Curve(Sin(a)));
                    var (at, tone) = shape?.Invoke(p, a) ?? (p, 1);
                    points[row, i] = (Bend(at, overhand), tone);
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
                    var around = points[row, (i + 1) % sides].Position - points[row, (i + sides - 1) % sides].Position;
                    var length = points[Math.Min(row + 1, rings.Length - 1), col].Position - points[Math.Max(0, row - 1), col].Position;
                    var normal = Normalize(Cross(around, length));
                    var (p, shade) = points[row, col];
                    _points.Add(new(p * .001f, normal, new(r.Dye * shade, 1), new(MathF.Tau * r.Width * i / sides / tile, along / tile)));
                    if (i == sides || row + 1 == rings.Length) continue;
                    uint a = first + (uint)(row * (sides + 1) + i), b = a + (uint)sides + 1;
                    _faces.AddRange([a, a + 1, b, b, a + 1, b + 1]);
                }
            }
        }

        public Mesh Cut(SurfaceMaps fabric, float roughness) => new([.. _points], [.. _faces])
        {
            Material = new PbrMaterial(Vector4.One, 0, roughness, NormalScale: .76f),
            Maps = fabric, Uv1 = [.. _points.Select(v => v.UV)]
        };
    }
}
