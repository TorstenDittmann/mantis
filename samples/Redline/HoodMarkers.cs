using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame
{
    delegate void HoodAdd(Mesh mesh, Vector3 pos, Vector4 color, float scale = 1, float yaw = 0, Vector3? size = null);

    // One mesh per complete fixture, including raised lettering, trim and woodwork.
    // A kilometre board has only two digits. Reuse their outlines along the route.
    readonly Dictionary<(int Stage, int Mark), Mesh> hoodSigns = [];
    readonly Dictionary<string, Mesh> hoodLetters = [];

    void HoodFurniture(int s, int side, Font font, HoodAdd add)
    {
        int stage = car.Stage;
        if (s < 23 || s > Length) return;
        int since = FromGate(s, stage);
        int next = s < GateAt(stage, 1) ? GateAt(stage, 1) : s < GateAt(stage, 2) ? GateAt(stage, 2) : Length;
        int approach = next - s;
        if (since < 23 || approach < 6) return;

        // The clocks, marshals and grandstands have their own clear zone.
        // A short corridor of coloured sail flags signals each timing line.
        int mark;
        if (since is 25 or 33 || approach is 13 or 21 or 29 or 37)
            mark = -1;
        else if (side > 0 && s % 1000 == 0)
            mark = s / 1000;
        else if ((since == 49 && side > 0) || (s % 2000 == 1367 && side < 0 && since > 100 && approach > 100))
            mark = 0;
        else if (s % 1000 is 451 or 461 or 471 && side == ((s / 1000 + stage) % 2 == 0 ? 1 : -1)
            && since > 100 && approach > 100)
            mark = -1;
        else return;

        if (!hoodSigns.TryGetValue((stage, mark), out var mesh))
        {
            mesh = HoodSign(stage, mark, font);
            hoodSigns.Add((stage, mark), mesh);
        }
        float offset = side * (mark == 0 ? 7.46f : 6.34f);
        if (Abs(Barrier(s, side, stage) - offset) < .32f) offset += side * .46f;
        float yaw = mark == -1 ? side * (.27f + .16f * Sin(.89f * s)) : -side * .19f;
        add(mesh, At(s, offset, Rise(s, offset)), Vector4.One, yaw: yaw);
    }

    Mesh HoodSign(int stage, int mark, Font font)
    {
        var p = new ScenicPanels();
        Vector4 route = stage switch
        {
            3 => new(.97f, .254f, .027f, 1),     // burnt orange
            4 => new(.013f, .539f, .791f, 1),   // glacier blue
            _ => new(.984f, .652f, .031f, 1)    // goldenrod
        };
        Vector4 bark = new(.166f, .078f, .037f, 1), timber = new(.344f, .197f, .103f, 1);
        Vector4 spruce = new(.009f, .074f, .056f, 1), metal = new(.367f, .374f, .353f, 1);

        void Rect(float x, float y, float z, float width, float height, Vector4 color)
            => p.Panel(new(x, y, z), new(x + width, y, z), new(x + width, y + height, z),
                new(x, y + height, z), color);

        // Uprights and routed sign blanks are solid, including the back seen
        // in the mirror. Position the origin at the front lower left corner.
        void Block(float x, float y, float z, float width, float height, float depth, Vector4 color)
        {
            Rect(x, y, z, width, height, color);
            Rect(x + width, y, z - depth, -width, height, color);
            float top = y + height, right = x + width, back = z - depth;
            p.Panel(new(x, y, z), new(x, top, z), new(x, top, back), new(x, y, back), color);
            p.Panel(new(right, y, back), new(right, top, back), new(right, top, z), new(right, y, z), color);
            p.Panel(new(x, top, z), new(right, top, z), new(right, top, back), new(x, top, back), color);
            p.Panel(new(x, y, back), new(right, y, back), new(right, y, z), new(x, y, z), color);
        }

        void Type(string text, float size, float x, float y, Vector4 color)
        {
            // Each inscription has a fixed type size across all three routes.
            if (!hoodLetters.TryGetValue(text, out var letters))
                hoodLetters.Add(text, letters = Solid.Text(text, font, size, .014f, true).Mesh);
            p.Lettering(letters, new(x, y, .028f), color);
        }

        if (mark < 0)
        {
            // Tensioned cloth, soft curved crown, stitched hem and two light
            // chevrons. Use the same shape for both verges and both faces.
            Block(-.036f, -.45f, .034f, .072f, 4.35f, .068f, Coal);
            Block(-.082f, -.22f, .078f, .164f, .81f, .156f, metal);
            Block(-.047f, .7f, .046f, .094f, .28f, .092f, route);
            Vector3 Sail(float u, float v)
            {
                float height = 1.18f + 2.7f * v - .33f * u * u * v + .22f * u * (1 - v);
                return new(u * (.79f + .106f * Sin(v * PI)), height, .115f * u * Sin(6 * u + 5 * v));
            }
            for (int i = 0; i < 8; i++)
            for (int j = 0; j < 14; j++)
            {
                float u = i / 8f, v = j / 14f;
                float r = (i + 1) / 8f, t = (j + 1) / 14f;
                int stripe = j - Math.Min(i, 7 - i);
                Vector4 color = j is 0 or 13 ? spruce : stripe is 4 or 7 ? Snow : route;
                p.Panel(Sail(u, v), Sail(r, v), Sail(r, t), Sail(u, t), color, true);
            }
            return p.Finish();
        }

        if (mark > 0)
        {
            Block(-.086f, -.46f, -.082f, .172f, 3.08f, .168f, bark);
            Block(-.118f, .72f, -.061f, .236f, .135f, .201f, metal);
            Block(-.511f, 1.34f, 0, 1.022f, 1.304f, .084f, Snow);
            Rect(-.474f, 1.38f, .006f, .948f, 1.225f, spruce);
            Rect(-.474f, 2.19f, .011f, .948f, .415f, route);
            Type("KM", .34f, 0, 2.277f, Coal);
            Type((mark / 10).ToString(), .573f, -.207f, 1.565f, Snow);
            Type((mark % 10).ToString(), .573f, .207f, 1.565f, Snow);
            return p.Finish();
        }

        // Original trailhead sign. Cedar posts, routed border, corner bolts
        // and three racing stripes picked out against the dark enamel.
        foreach (float center in new[] { -1.18f, 1.18f })
        {
            Block(center - .108f, -.72f, -.13f, .216f, 3.93f, .216f, bark);
            Rect(center - .067f, .13f, -.123f, .043f, 1.2f, timber);
            Block(center - .123f, .82f, -.112f, .246f, .115f, .257f, metal);
            Block(center - .126f, 3.16f, -.11f, .252f, .079f, .252f, timber);
        }
        Block(-1.72f, 1.35f, 0, 3.44f, 1.68f, .139f, timber);
        Rect(-1.653f, 1.417f, .006f, 3.306f, 1.546f, Snow);
        Rect(-1.62f, 1.45f, .012f, 3.24f, 1.48f, spruce);
        Rect(-1.62f, 1.45f, .017f, 3.24f, .115f, route);
        foreach (float x in new[] { -1.54f, 1.54f })
        foreach (float y in new[] { 1.64f, 2.82f })
            Block(x - .026f, y - .026f, .041f, .052f, .052f, .031f, metal);
        for (int i = 0; i < 3; i++)
        {
            float x = -1.369f + .22f * i;
            p.Panel(new(x - .017f, 2.49f, .018f), new(x + .119f, 2.49f, .018f),
                new(x + .292f, 2.78f, .018f), new(x + .156f, 2.78f, .018f), i == 0 ? route : Snow);
        }
        Rect(-1.44f, 2.333f, .018f, 2.88f, .021f, timber);
        Type("MOUNT HOOD", .294f, .422f, 2.505f, Snow);
        Type(Names[stage], stage == 3 ? .293f : .362f, 0, 1.856f, Snow);
        return p.Finish();
    }
}
