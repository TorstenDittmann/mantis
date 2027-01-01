using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// The sports car, in meters. It stands on the floor at the origin and faces +Z. The body is the zero surface of one smooth
/// function, so its lacquer has no seams. Each vertex carries its distance to the edges of glass, doors and lids, and
/// Art/paint.glsl draws those edges sharp at any distance.
/// </summary>
internal static class Coupe
{
    public const float Front = 1.3f, Rear = -1.22f, Wheel = .325f;
    /// <summary>The middle of the glass of the left headlamp. The right one mirrors it.</summary>
    public static readonly Vector3 Lamp = new(.57f, .565f, 1.985f);

    // ---- Outlines: place along the car, then height or half the width.

    private static readonly Vector2[] Hood = [new(-2.4f, .68f), new(-2.1f, .78f), new(-1.7f, .855f), new(-1.2f, .885f), new(-.6f, .875f), new(.1f, .87f), new(.7f, .845f), new(1.2f, .785f), new(1.7f, .69f), new(2, .595f), new(2.3f, .46f)];
    private static readonly Vector2[] Side = [new(-2.4f, .64f), new(-2.05f, .76f), new(-1.6f, .845f), new(-1.15f, .87f), new(-.6f, .82f), new(0, .79f), new(.6f, .8f), new(1.25f, .84f), new(1.7f, .79f), new(2.05f, .68f), new(2.4f, .5f)];
    private static readonly Vector2[] Roof = [new(-2.2f, .74f), new(-1.9f, .85f), new(-1.5f, .97f), new(-1, 1.105f), new(-.5f, 1.18f), new(-.2f, 1.185f), new(.02f, 1.145f), new(.35f, 1.005f), new(.72f, .825f), new(1, .68f), new(1.6f, .35f)];

    // A smooth line through the points.
    private static float Line(Vector2[] points, float at)
    {
        int i = 1;
        while (i < points.Length - 1 && at > points[i].X) i++;
        Vector2 a = points[i - 1], b = points[i], before = points[Math.Max(i - 2, 0)], after = points[Math.Min(i + 1, points.Length - 1)];
        float wide = b.X - a.X, t = Math.Clamp((at - a.X) / wide, 0, 1);
        float into = i > 1 ? (b.Y - before.Y) / (b.X - before.X) : (b.Y - a.Y) / wide, outOf = i < points.Length - 1 ? (after.Y - a.Y) / (after.X - a.X) : (b.Y - a.Y) / wide;
        float t2 = t * t, t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * a.Y + (t3 - 2 * t2 + t) * wide * into + (3 * t2 - 2 * t3) * b.Y + (t3 - t2) * wide * outOf;
    }

    // The larger and the smaller of two distances, rounded where they meet.
    private static float Most(float a, float b, float round)
    {
        // The third power keeps the curvature even, so that reflections run over the edge without a kink.
        round *= 1.35f;
        float h = Max(round - Abs(a - b), 0) / round;
        return Max(a, b) + h * h * h * round / 6;
    }
    private static float Least(float a, float b, float round) => -Most(-a, -b, round);
    // Zero below zero and straight up above it, with a soft bend.
    private static float Rise(float x) => .5f * (x + Sqrt(x * x + .0025f));
    private static float Bell(float x) => Exp(-x * x);

    private static float Shell(float x, float y, float z)
    {
        // Fenders rise over the wheels, and the hood lies lower between them.
        float top = Line(Hood, z) - .05f * x * x + .085f * Bell((x - .61f) / .2f) * Bell((z - 1.5f) / .62f)
            + .06f * Bell((x - .66f) / .2f) * Bell((z + 1.2f) / .6f);
        float above = Max(y - .5f, 0), below = Max(.5f - y, 0);
        float wide = Line(Side, z) - .42f * above * above - .55f * below * below;
        float nose = 2.17f - .36f * x * x - 1.1f * (y - .42f) * (y - .42f), tail = 2.2f - .2f * x * x - .9f * (y - .62f) * (y - .62f);
        float body = Most((y - top) * .96f, (x - wide) * .96f, .17f);
        body = Most(body, Most(.17f - y, Most(.8f * (z - nose), .8f * (-z - tail), .05f), .12f), .11f);
        return body;
    }

    // Half the width of the cabin. Below the windows it draws in and disappears in the body.
    private static float Shoulder(float y, float z) => .742f - .5f * Rise(y - .84f) - .4f * Rise(.78f - y)
        - .16f * Max(z - .1f, 0) * Max(z - .1f, 0) - .09f * Max(-z - .4f, 0) * Max(-z - .4f, 0);

    private static float Cabin(float x, float y, float z)
    {
        float top = Line(Roof, z) - .09f * x * x;
        float wide = Shoulder(y, z);
        return Max(Most((y - top) * .88f, (x - wide) * .9f, .13f), Max(.72f - y, -2.05f - z));
    }

    // What is cut out of the body: arches over the wheels, the mouth and a bowl for each lamp. Positive outside them.
    private static float Arch(float y, float z) => Min(Length(y - .33f, z - Front), Length(y - .34f, z - Rear)) - .352f;
    private static float Arches(float x, float y, float z) => Max(Arch(y, z), .5f - x);
    private static float Mouth(float x, float y, float z) =>
        Max((Pow(Pow(Abs(x / .43f), 2.6f) + Pow(Abs((y - .375f) / .085f), 2.6f), 1 / 2.6f) - 1) * .085f, 1.93f - z);
    private static float Bowl(float x, float y, float z) => Max(Length(x - Lamp.X, y - Lamp.Y) - .092f, 1.9f - z);
    private static float Length(float a, float b) => Sqrt(a * a + b * b);

    private static float Body(Vector3 p)
    {
        float x = Sqrt(p.X * p.X + 1e-5f);
        float body = Least(Shell(x, p.Y, p.Z), Cabin(x, p.Y, p.Z), .05f);
        body = Most(body, -Arches(x, p.Y, p.Z), .025f);
        if (p.Z > 1.7f) body = Most(body, -Min(Mouth(x, p.Y, p.Z), Bowl(x, p.Y, p.Z)), .018f);
        return body;
    }

    private static Vector3 Slope(Vector3 p)
    {
        const float e = .0015f;
        return new Vector3(Body(p + new Vector3(e, 0, 0)) - Body(p - new Vector3(e, 0, 0)), Body(p + new Vector3(0, e, 0)) - Body(p - new Vector3(0, e, 0)),
            Body(p + new Vector3(0, 0, e)) - Body(p - new Vector3(0, 0, e))) / (2 * e);
    }

    // A rounded rectangle, negative inside.
    private static float Plate(float x, float y, float halfX, float halfY, float round)
    {
        x = Abs(x) - halfX + round;
        y = Abs(y) - halfY + round;
        return Length(Max(x, 0), Max(y, 0)) + Min(Max(x, y), 0) - round;
    }

    // Distances that the paint shader reads. Color: side glass, other glass, holes and the rubber below the doors. Texture
    // coordinates: doors, and the hood with the tail lid.
    private static (Vector4 Color, Vector2 Uv) Marks(Vector3 p)
    {
        float x = Abs(p.X), y = p.Y, z = p.Z, roof = Line(Roof, z) - .09f * x * x;
        float side = Min(Min(y - .905f, roof - .062f - y), Min(z + 1.02f + .5f * (y - .9f), .6f - z));
        float wide = Shoulder(y, z);
        float ahead = Min(Min(wide - .075f - x, y - .885f), z - .035f), behind = Min(Min(wide - .1f - x, y - .965f), -.78f - z);
        // The side glass must not reach over the edge of the roof, nor the others down the side.
        bool flank = x > wide - .055f;
        float holes = -Min(Arches(x, y, z) - .014f, z > 1.6f ? Min(Mouth(x, y, z), Bowl(x, y, z)) : 1);
        float door = Plate(z + .2f - .1f * (y - .6f), y - .6f, .56f, .335f, .09f);
        float lids = Min(Plate(x, z - 1.3f, .5f - .1f * Max(z - 1, 0), .5f, .08f), Plate(x, z + 1.93f, .5f, .14f, .07f));
        // Values beyond 3 cm do not matter. Without the limit they would change too fast where one part takes over from another.
        static float Near(float away) => Math.Clamp(away, -.03f, .03f);
        return (new(flank ? Near(side) : -.03f, flank ? -.03f : Near(Max(ahead, behind)), Near(holes), Near(.215f - y)), new(Near(door), Near(lids)));
    }

    // ---- The mesh: one vertex in each cell that the surface crosses, moved onto the surface.

    public static Mesh Paintwork()
    {
        const float cell = .021f;
        const int nx = 92, ny = 54, nz = 220, block = 6;
        var origin = new Vector3(-.5f * nx, 0, -.5f * nz) * cell + new Vector3(0, .1f, 0);
        int sx = nx + 1, sy = ny + 1, sz = nz + 1;
        var values = new float[sx * sy * sz];
        Array.Fill(values, 1);
        int At(int x, int y, int z) => (z * sy + y) * sx + x;
        Vector3 Place(int x, int y, int z) => origin + new Vector3(x, y, z) * cell;
        // Most blocks lie far from the surface.
        for (int bz = 0; bz < sz; bz += block)
            for (int by = 0; by < sy; by += block)
                for (int bx = 0; bx < sx; bx += block)
                {
                    float middle = Body(Place(bx, by, bz) + new Vector3(.5f * (block - 1) * cell));
                    bool near = Abs(middle) < .9f * block * cell * 1.35f;
                    for (int z = bz; z < Math.Min(bz + block, sz); z++)
                        for (int y = by; y < Math.Min(by + block, sy); y++)
                            for (int x = bx; x < Math.Min(bx + block, sx); x++) values[At(x, y, z)] = near ? Body(Place(x, y, z)) : middle;
                }
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        var numbers = new int[values.Length];
        Array.Fill(numbers, -1);
        Span<float> corner = stackalloc float[8];
        for (int z = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    int inside = 0;
                    for (int c = 0; c < 8; c++) if ((corner[c] = values[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))]) < 0) inside++;
                    if (inside is 0 or 8) continue;
                    Vector3 sum = default;
                    int crossings = 0;
                    for (int a = 0; a < 8; a++)
                        for (int bit = 1; bit < 8; bit <<= 1)
                        {
                            int b = a | bit;
                            if (a == b || corner[a] < 0 == corner[b] < 0) continue;
                            float t = corner[a] / (corner[a] - corner[b]);
                            sum += Vector3.Lerp(new(a & 1, a >> 1 & 1, a >> 2), new(b & 1, b >> 1 & 1, b >> 2), t);
                            crossings++;
                        }
                    var start = Place(x, y, z) + sum / crossings * cell;
                    var p = start;
                    Vector3 slope = Vector3.UnitY;
                    for (int step = 0; step < 4; step++)
                    {
                        slope = Slope(p);
                        float steep = slope.LengthSquared();
                        if (steep < 1e-6f) break;
                        p -= slope * (Body(p) / Max(steep, .1f));
                        p = Vector3.Clamp(p, start - new Vector3(.7f * cell), start + new Vector3(.7f * cell));
                    }
                    var (color, uv) = Marks(p);
                    numbers[At(x, y, z)] = vertices.Count;
                    vertices.Add(new(p, Vector3.Normalize(Slope(p)), color, uv));
                }
        // A quad around each edge that the surface crosses.
        for (int z = 1; z < nz; z++)
            for (int y = 1; y < ny; y++)
                for (int x = 1; x < nx; x++)
                {
                    bool here = values[At(x, y, z)] < 0;
                    if (here != values[At(x + 1, y, z)] < 0) Quad(here, At(x, y - 1, z - 1), At(x, y, z - 1), At(x, y, z), At(x, y - 1, z));
                    if (here != values[At(x, y + 1, z)] < 0) Quad(here, At(x - 1, y, z - 1), At(x - 1, y, z), At(x, y, z), At(x, y, z - 1));
                    if (here != values[At(x, y, z + 1)] < 0) Quad(here, At(x - 1, y - 1, z), At(x, y - 1, z), At(x, y, z), At(x - 1, y, z));
                }
        return Geometry.RemoveDegenerateTriangles(new([.. vertices], [.. indices]));

        void Quad(bool outward, int a, int b, int c, int d)
        {
            int ia = numbers[a], ib = numbers[b], ic = numbers[c], id = numbers[d];
            if ((ia | ib | ic | id) < 0) return;
            if (outward) (ib, id) = (id, ib);
            // The shorter diagonal follows the shape more closely.
            if (Vector3.DistanceSquared(vertices[ia].Position, vertices[ic].Position) <= Vector3.DistanceSquared(vertices[ib].Position, vertices[id].Position))
                indices.AddRange([(uint)ia, (uint)ib, (uint)ic, (uint)ia, (uint)ic, (uint)id]);
            else indices.AddRange([(uint)ib, (uint)ic, (uint)id, (uint)ib, (uint)id, (uint)ia]);
        }
    }

    // ---- Parts

    public static Solid Tire { get; } = Solid.Turned([new(.215f, -.095f), new(.29f, -.108f), new(.318f, -.09f), new(.325f, -.06f), new(.325f, .06f), new(.318f, .09f), new(.29f, .108f), new(.215f, .095f)], 64, 40, ring: true);
    public static Solid Rim { get; } = Solid.Turned([new(.19f, -.1f), new(.222f, -.1f), new(.224f, .1f), new(.212f, .104f), new(.2f, .085f), new(.192f, .02f)], 64, 40, ring: true);
    public static Solid Hub { get; } = Solid.Turned([new(0, .02f), new(.062f, .02f), new(.062f, .05f), new(.045f, .066f), new(.022f, .068f), new(.018f, .094f), new(0, .098f)], 32, 30);
    public static Solid Disc { get; } = Solid.Turned([new(0, -.03f), new(.15f, -.03f), new(.15f, -.012f), new(0, -.012f)], 48, 30);
    public static Solid Spoke { get; } = Solid.RoundedBox(new(.155f, .022f, .046f), .009f, 3);
    /// <summary>Glass over a lamp, 1 wide and with its front at Y = .25.</summary>
    public static Solid Lens { get; } = Solid.Turned([new(0, -.1f), new(.5f, -.1f), new(.5f, 0), new(.46f, .1f), new(.34f, .19f), new(.17f, .24f), new(0, .25f)], 40, 30);
    public static Solid Bezel { get; } = Solid.Torus(.5f, .05f, 48, 12);
    public static Solid Pipe { get; } = Solid.Turned([new(.022f, 0), new(.03f, 0), new(.03f, .16f), new(.022f, .16f)], 24, 30, ring: true);
    public static Solid Mirror { get; } = Solid.Sphere(1, 32, 16);

    /// <summary>A thin strip along the edge of the arch over a wheel.</summary>
    public static Mesh ArchTrim(int side, float z)
    {
        var line = new Vector3[49];
        for (int i = 0; i < line.Length; i++)
        {
            var (sin, cos) = SinCos(float.Lerp(-.36f, PI + .36f, i / (line.Length - 1f)));
            float y = (z > 0 ? .33f : .34f) + .353f * sin, along = z + .353f * cos, inside = .4f, outside = 1;
            for (int step = 0; step < 20; step++)
            {
                float x = (inside + outside) / 2;
                if (Shell(x, y, along) < 0) inside = x; else outside = x;
            }
            line[i] = new(side * (inside - .004f), y, along);
        }
        const int around = 12;
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < line.Length; i++)
        {
            var ahead = Vector3.Normalize(line[Math.Min(i + 1, line.Length - 1)] - line[Math.Max(i - 1, 0)]);
            var right = Vector3.Normalize(Vector3.Cross(ahead, Vector3.UnitX));
            var up = Vector3.Cross(right, ahead);
            for (int k = 0; k <= around; k++)
            {
                var (sin, cos) = SinCos(Tau * k / around);
                var normal = right * cos + up * sin;
                vertices.Add(new(line[i] + normal * .0095f, normal, Vector4.One, default));
                if (i == 0 || k == 0) continue;
                uint b = (uint)vertices.Count - 1, a = b - around - 1;
                indices.AddRange([a - 1, b - 1, b, a - 1, b, a]);
            }
        }
        return new([.. vertices], [.. indices]);
    }

    /// <summary>A wheel at the origin with its face toward +X, as parts with their places.</summary>
    public static IEnumerable<(Solid Shape, string Finish, Matrix4x4 Place)> WheelParts()
    {
        var outward = CreateRotationZ(-PI / 2);
        yield return (Tire, "rubber", outward);
        yield return (Rim, "chrome", outward);
        yield return (Hub, "chrome", outward);
        yield return (Disc, "iron", outward);
        for (int i = 0; i < 10; i++)
        {
            // Pairs of thin spokes that lean toward each other.
            float a = (i / 2 + (i % 2 == 0 ? -.13f : .13f)) * Tau / 5;
            yield return (Spoke, "chrome", CreateRotationZ(-.16f) * CreateTranslation(.125f, .05f, 0) * CreateRotationY(a) * outward);
        }
    }
}
