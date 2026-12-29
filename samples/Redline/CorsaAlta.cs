using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

public sealed partial class ProjectGame
{
    static bool HoodGrove(int s, int side)
    {
        // Forest breaks at the opening and at intervals along the traverse.
        float clearing = Sin(s * .023f + side * .9f) + .61f * Cos(s * .056f - side * 1.7f);
        return (s is < -32 or > 79) && clearing > -.442f;
    }

    // The contact solver and the visual tree line use the same spacing.
    static bool RoadTree(int stage, int s, int side) => stage switch
    {
        1 => s % 2 == 0 && (s + side * 2) % 10 == 0 && (side * AltaBank(s) > -.31f || s % 6 == 0),
        >= 3 => HoodGrove(s, side) && (s % 6 == 0 || s % 14 == 0),
        _ => true
    };

    // The cut changes sides as the pass winds around the mountainside.
    // Preserve a shallow crown across the paved lane under the tyres.
    static float AltaBank(float s) => Math.Clamp(.208f + .872f * Cos(s / 92) + .245f * Sin(s / 47), -1, 1);
    static float AltaRise(float s, float x)
    {
        float d = Abs(x);
        float grit = .0027f * Sin(.74f * s + x) + .0016f * Cos(1.95f * s - .44f * x);
        if (d < 4.6f) return grit + .023f - .0022f * d * d;
        float bank = AltaBank(s) * Sign(x);
        float cut = Max(0, d - 9.95f);
        float texture = Sin(.157f * s + .26f * x) + .77f * Sin(x * .713f - s * .281f);
        float shoulder = (Min(1, (d - 4.6f) / 2) * (.076f * texture + .09f * bank));
        float slope = bank * (.641f + .206f * Sin(s / 28)) + .124f * Sin(x / 16 + s / 21);
        return grit - .02355f + shoulder + cut * slope * (1 - .56f * Math.Clamp((d - 27) / 62, 0, 1))
            + Min(1.82f, cut * .124f) * texture;
    }

    Mesh? altaFlag, pennants, farmstead, ranges, rivola, cenero;
    readonly DynamicInstances skyline = new(1);

    void AltaHorizon(Scene scene, float station)
    {
        // Far terrain represents kilometres within the camera's 550 m clip.
        // Compress relative travel, preserving the lateral view on a bend.
        skyline[0] = new(CreateTranslation(0, .034f * station, -.979f * station - 18), Vector4.One);
        scene.Batches.Add(skyline.Bind(ranges ??= Ranges(), RenderPass.Color));
    }

    Mesh Ranges()
    {
        const int samples = 608, bands = 9;
        var v = new Vertex[3 * samples * (bands + 1)];
        var f = new uint[3 * samples * bands * 6];
        var erosion = new Random(47829);
        int at = 0;
        for (int layer = 0; layer < 3; layer++)
        {
            int offset = layer * samples * (bands + 1);
            for (int i = 0; i < samples; i++)
            {
                float theta = Tau * i / samples;
                float a = theta + 2.19f * layer;
                float spine = .651f + .133f * Sin(5 * a) + .106f * Cos(9 * a - 1) + .089f * Cos(19 * a + 1)
                    + .053f * Sin(43 * a) + .046f * Sin(74 * a) + .019f * Cos(135 * a)
                    - .033f * Abs(Sin(197 * a)) + .037f * erosion.NextSingle();
                float peak = (layer == 0 ? 23 : layer == 1 ? 58 : 107) * spine;
                for (int row = 0; row <= bands; row++)
                {
                    float t = row / (float)bands;
                    t *= 1.73f - .73f * t;
                    float fold = .52f * Cos(13 * a + t) + .29f * Sin(29 * a - 2.6f * t) + .195f * Cos(70 * a + 3 * t);
                    float cleft = Sin(a * 96 - 9 * t + 2 * fold);
                    float r = 114 + layer * 103 + 111 * t + 21 * fold + 3.67f * cleft;
                    float y = float.Lerp(-52, peak, t) + t * (1 - t) * (38 * Cos(31 * a + t)
                        + 21 * cleft + 27 * (erosion.NextSingle() - .5f));
                    var position = new Vector3(r * Sin(theta), y, -r * Cos(theta));
                    Vector3 c = layer switch
                    {
                        0 => new(.381f, .517f, .435f),
                        1 => new(.513f, .606f, .651f),
                        _ => new(.688f, .788f, 1.024f)
                    };
                    float grains = .84f + .19f * fold + .124f * cleft + .26f * erosion.NextSingle();
                    Vector2 strata = new(position.X + .574f * position.Z, position.Y + .342f * position.Z);
                    v[offset + row * samples + i] = new(position, default, new(c * grains, 1), strata * .021f);
                }
            }
            for (int row = 0; row <= bands; row++)
                for (int i = 0; i < samples; i++)
                {
                    int k = offset + row * samples + i;
                    int right = i == samples - 1 ? k + 1 - samples : k + 1;
                    int left = i == 0 ? k - 1 + samples : k - 1;
                    var across = v[right].Position - v[left].Position;
                    var slope = v[row == bands ? k : k + samples].Position - v[row == 0 ? k : k - samples].Position;
                    var facet = Vector3.Normalize(Vector3.Cross(across, slope));
                    v[k] = v[k] with { Normal = Vector3.Normalize(facet + Vector3.UnitY * (1.13f + .36f * layer)) };
                    if (row == bands) continue;
                    f[at++] = (uint)k; f[at++] = (uint)right; f[at++] = (uint)(k + samples);
                    f[at++] = (uint)right; f[at++] = (uint)(right + samples); f[at++] = (uint)(k + samples);
                }
        }
        return new(v, f)
        {
            Material = new PbrMaterial(Vector4.One, 0, .96f, new(.036f, .062f, .096f), .38f),
            Maps = bankMap, Uv1 = new Vector2[v.Length]
        };
    }

    // The markings follow the same metre samples as the asphalt, including
    // the crown. Keep a single colour draw per section without shadow casters.
    Mesh AsphaltPaint(int start)
    {
        List<Vertex> vertices = [];
        List<uint> triangles = [];
        for (int s = start; s < start + 100; s++)
        {
            float tilt = Height(s + 1) - Height(s);
            var normal = Vector3.Normalize(new(0, 1, tilt));
            void Mark(float x, float width, Vector4 color)
            {
                uint first = (uint)vertices.Count;
                void Point(int m, float d)
                {
                    float wear = .758f + .143f * Sin(m * 2.735f + d) + .087f * Sin(d * 14 + m * 1.6f);
                    vertices.Add(new(At(m, d, AltaRise(m, d) + .008f), normal,
                        color * new Vector4(wear, wear, wear, 1), default));
                }
                Point(s, x); Point(s, x + width); Point(s + 1, x); Point(s + 1, x + width);
                triangles.AddRange([first, first + 1, first + 2, first + 1, first + 3, first + 2]);
            }
            Mark(-3.917f, .112f, Snow);
            Mark(3.805f, .112f, Snow);
            if ((s + 160) % 8 < 3) Mark(-.047f, .094f, Snow);
            float corner = Bend(s);
            if (Abs(corner) > .235f) Mark(corner < 0 ? -4.426f : 3.981f, .445f, (s + 220) % 4 < 2 ? Ember : Snow);
        }
        return new([.. vertices], [.. triangles]) { Material = new PbrMaterial(Vector4.One, 0, .761f) };
    }

    // Opaque coloured cloth and masonry are built once per event, then
    // instanced with the roadside. A single vertex format serves both.
    sealed class ScenicPanels
    {
        readonly List<Vertex> vertices = [];
        readonly List<uint> triangles = [];
        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color, bool reverse = false)
        {
            Vector3 n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            uint i = (uint)vertices.Count;
            vertices.Add(new(a, n, color, default));
            vertices.Add(new(b, n, color, default));
            vertices.Add(new(c, n, color, default));
            vertices.Add(new(d, n, color, default));
            triangles.AddRange([i, i + 1, i + 2, i, i + 2, i + 3]);
            if (reverse) Panel(d, c, b, a, color);
        }

        public void Lettering(Mesh letters, Vector3 position, Vector4 color)
        {
            uint first = (uint)vertices.Count;
            foreach (var v in letters.Vertices) vertices.Add(v with { Position = v.Position + position, Color = color });
            foreach (uint i in letters.Indices) triangles.Add(first + i);
        }

        public Mesh Finish() => Geometry.RemoveDegenerateTriangles(new Mesh([.. vertices], [.. triangles])
        {
            Material = new PbrMaterial(Vector4.One, 0, .84f)
        });
    }

    // Two fictional period liveries. Bake the raised type, cut vinyl and
    // backing into a single panel per design for every roadside placement.
    static Mesh SponsorBoard(Font type, bool red)
    {
        var panels = new ScenicPanels();
        Vector4 yellow = new(.993f, .602f, .057f, 1), scarlet = new(.693f, .013f, .009f, 1);
        Vector4 baseColor = red ? scarlet : yellow, ink = red ? Snow : new(.015f, .048f, .087f, 1);
        panels.Panel(new(-1.635f, 0, 0), new(1.635f, 0, 0), new(1.635f, .723f, 0), new(-1.635f, .723f, 0), baseColor, true);
        for (int i = 0; i < 3; i++)
        {
            float x = -1.55f + i * .133f;
            panels.Panel(new(x, .136f, .005f), new(x + .087f, .136f, .005f),
                new(x + .272f, .589f, .005f), new(x + .185f, .589f, .005f), i == 0 ? red ? yellow : scarlet : ink);
        }
        panels.Lettering(Solid.Text(red ? "RIVOLA" : "CENERO", type, .593f, .019f, true).Mesh,
            new(.251f, .158f, .014f), ink);
        return panels.Finish();
    }

    static Vector4 AltaCloth(int i) => i switch
    {
        0 => new(.009f, .281f, .098f, 1),
        1 => Snow,
        _ => new(.776f, .019f, .012f, 1)
    };

    static Mesh Tricolour()
    {
        var panels = new ScenicPanels();
        Vector3 Hem(float u, float v) => new(1.875f * u, -1.18f * v - .074f * u + .093f * u * Sin(6.74f * u + v),
            u * (.238f * Sin(11 * u + v) + .053f * Sin(23.5f * u - 2 * v)));
        for (int i = 0; i < 15; i++)
            for (int j = 0; j < 3; j++)
                panels.Panel(Hem(i / 15f, j / 3f), Hem((i + 1) / 15f, j / 3f),
                    Hem((i + 1) / 15f, (j + 1) / 3f), Hem(i / 15f, (j + 1) / 3f), AltaCloth(i / 5), true);
        return panels.Finish();
    }

    static Mesh Bunting()
    {
        var panels = new ScenicPanels();
        Vector3 Line(float x) => new(x, .013f * (x * x - 40), 0);
        var depth = Vector3.UnitY * .021f;
        for (int i = 0; i < 21; i++)
        {
            float x = (i - 10) * .6f;
            var a = Line(x - .302f);
            var b = Line(x + .302f);
            panels.Panel(a, b, b + depth, a + depth, Coal, true);
            var tip = Line(x) + new Vector3(.055f, -.34f, .084f + .163f * Cos(i * 2));
            panels.Panel(Line(x - .205f), Line(x + .205f), tip + .015f * Vector3.UnitX, tip, AltaCloth(i % 3), true);
        }
        return panels.Finish();
    }

    static Mesh HillHouse()
    {
        var panels = new ScenicPanels();
        Vector4 plaster = new(.742f, .503f, .278f, 1), shutters = new(.044f, .105f, .075f, 1);
        for (int side = 0; side < 4; side++)
        {
            var rot = CreateRotationY(side * PI / 2);
            float half = side % 2 == 0 ? 4.8f : 3.15f, z = side % 2 == 0 ? 3.15f : 4.8f;
            Vector3 Point(float x, float y, float depth) => Vector3.Transform(new(x, y, depth), rot);
            void Wall(float x, float y, float w, float h, float bias, Vector4 tint) =>
                panels.Panel(Point(x, y, z + bias), Point(x + w, y, z + bias),
                    Point(x + w, y + h, z + bias), Point(x, y + h, z + bias), tint);
            Wall(-half, -7, half * 2, 12.317f, 0, plaster);
            Wall(-half, -.12f, half * 2, .42f, .022f, new(.412f, .312f, .211f, 1));
            int columns = side % 2 == 0 ? 3 : 2;
            for (int i = 0; i < columns; i++)
                for (int j = 0; j < 2; j++)
                {
                    float x = (i - (columns - 1) * .5f) * 2.755f, y = .834f + 2.37f * j;
                    bool door = columns == 3 && i == 1 && j == 0;
                    Wall(x - .832f, door ? -.02f : y, 1.664f, door ? 2.153f : 1.213f, .038f, shutters);
                    Wall(x - .418f, door ? -.026f : y, .836f, door ? 2.187f : 1.221f, .054f, Coal);
                    Wall(x - .582f, y + 1.204f, 1.164f, .111f, .078f, Snow);
                }
            panels.Panel(Point(-half - .214f, 5.23f, z + .214f), Point(half + .214f, 5.23f, z + .214f),
                Point(.39f * half, 6.67f, .39f * z), Point(-.39f * half, 6.67f, .39f * z),
                new(.401f, .082f, .036f, 1));
        }
        panels.Panel(new(-1.879f, 6.67f, 1.238f), new(1.879f, 6.67f, 1.238f),
            new(1.879f, 6.67f, -1.238f), new(-1.879f, 6.67f, -1.238f), new(.34f, .07f, .034f, 1));
        return panels.Finish();
    }
}
