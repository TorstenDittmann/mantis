using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static MantisProject.Level;
using static MantisProject.Mason;

namespace MantisProject;

/// <summary>Everything in the square that stands still, laid out from the measurements in <see cref="Level"/>.</summary>
internal static class Architecture
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Vector3 Honey = Tone(0xd6c6ac), Pale = Tone(0xe2dacb), Ochre = Tone(0xdab98c), Rose = Tone(0xd2a58e),
        Cream = Tone(0xe6d6b8), OakBrown = Tone(0x6d4a2f), DarkOak = Tone(0x4a3222), Shutter = Tone(0x4f6e68), Iron = Tone(0x4b4d50),
        Clay = Tone(0xb8693f), Dark = Tone(0x20201f);

    public static List<Batch> Build(Mesh lantern)
    {
        var m = new Mason(311);
        Ground(m);
        NorthRange(m);
        Passage(m);
        Terrace(m);
        EastRange(m);
        SouthRange(m);
        Hall(m);
        Fountain(m);
        Greenery(m);
        Skyline(m);
        var batches = new List<Batch>();
        lantern = Finishes.Apply(new Mesh(lantern.Vertices, lantern.Indices) { Material = new(new(.32f, .3f, .28f, 1), .6f, .5f) },
            Finishes.Find(typeof(ProjectGame).Assembly, "iron"), .3f);
        m.Submit(batches);
        batches.Add(new(lantern, [.. Lamps.Select(p => new Instance(p, Vector4.One))]) { Id = "lanterns" });
        Props.Place(batches);
        Shadows(batches);
        return batches;
    }

    /// <summary>Wall lanterns. The model's back plate hangs 36 cm behind its glass.</summary>
    public static readonly Matrix4x4[] Lamps =
    [
        CreateScale(1.25f) * CreateTranslation(-2.55f, 2.75f, North + .47f),
        CreateScale(1.25f) * CreateTranslation(2.55f, 2.75f, North + .47f),
        CreateScale(1.15f) * CreateRotationY(-PI / 2) * CreateTranslation(East - .43f, 2.5f, -1.2f),
        CreateScale(1.15f) * CreateRotationY(-PI / 2) * CreateTranslation(East - .43f, 2.5f, 7),
        CreateScale(1.1f) * CreateRotationY(PI / 2) * CreateTranslation(-ArchHalf + .41f, 2.15f, -9.4f),
    ];

    private static Vector3 Mottle(float u, float v, Vector3 color, float damp = 1)
    {
        // Two octaves of value noise, with damp rising from the ground and streaks below the eaves.
        float n = Noise(u * .7f, v * .5f) * .6f + Noise(u * 2.3f + 9, v * 1.7f) * .4f;
        float foot = Exp(-v * 1.7f) * (.35f + .45f * Noise(u * 1.3f, 4)) * damp;
        float streak = Math.Clamp((v - 5.6f) / 1.8f, 0, 1) * Noise(u * 3.1f, 2) * .3f;
        var tint = color * (.84f + .26f * n);
        return Vector3.Lerp(tint, tint * new Vector3(.45f, .43f, .4f), Math.Clamp(foot + streak, 0, .8f));
    }

    internal static float Noise(float x, float y)
    {
        static float Hash(int i, int j)
        {
            uint h = (uint)(i * 374761393 + j * 668265263);
            h = (h ^ h >> 13) * 1274126177;
            return (h ^ h >> 16) / (float)uint.MaxValue;
        }
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = x - i, v = y - j;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u), float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    // Solid masses that only the shadow maps see. They close the gaps behind single-sided walls.
    private static void Shadows(List<Batch> batches)
    {
        var solid = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices);
        var boxes = new List<Instance>();
        void Add(float x0, float y0, float z0, float x1, float y1, float z1) => boxes.Add(new(
            CreateScale(x1 - x0, y1 - y0, z1 - z0) * CreateTranslation((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Vector4.One));
        const float foot = -.4f;
        Add(-12, foot, HallFront + .05f, -ArchHalf - .02f, Eaves, North - .1f);
        Add(ArchHalf + .02f, foot, HallFront + .05f, 9, Eaves, North - .1f);
        Add(-2, ArchCrown + .03f, HallFront + .05f, 2, Eaves, North - .1f);
        Add(East + .26f, foot, North, East + 1.2f, Eaves, South);
        Add(-12, foot, South + .26f, 9, Eaves, South + 1.2f);
        Add(TerraceBack + .1f, foot, North + .1f, West - .1f, TerraceTop - .12f, South - .1f);
        // The hall, with its west wall in pieces around the two windows.
        Add(-HallHalf - .5f, HallTop + .02f, HallBack - .5f, HallHalf + .5f, HallTop + .5f, HallFront);
        Add(HallHalf + .02f, foot, HallBack - .5f, HallHalf + .5f, HallTop + .2f, HallFront);
        Add(-HallHalf - .5f, foot, HallBack - .5f, HallHalf + .5f, HallTop + .2f, HallBack - .02f);
        const float inner = -HallHalf - .02f, outer = -HallHalf - .48f;
        Add(outer, foot, HallBack, inner, 1.28f, HallFront);
        Add(outer, 3.52f, HallBack, inner, HallTop + .2f, HallFront);
        Add(outer, foot, HallBack, inner, HallTop, HallBack + 1.58f);
        Add(outer, foot, HallBack + 2.72f, inner, HallTop, HallBack + 4.48f);
        Add(outer, foot, HallBack + 5.62f, inner, HallTop, HallFront);
        batches.Add(new(solid, [.. boxes]) { Passes = RenderPass.Shadow });
    }

    private static void Ground(Mason m)
    {
        m.Passes = RenderPass.Color;
        // Lime mortar under the setts, a finger's width below their tops.
        for (int i = -9; i < 9; i++)
        for (int j = -8; j < 10; j++)
            m.Quad(Stuff.Sett, new(i, -.028f, j), new(i + 1, -.028f, j), new(i + 1, -.028f, j + 1), new(i, -.028f, j + 1), Y,
                Tone(0x5d574c) * (.75f + .4f * Noise(i * .8f, j * .8f)));
        Vector3[] granite = [Tone(0x8d877d), Tone(0x7c776f), Tone(0x9b9284), Tone(0x86796b), Tone(0x6f6d6a), Tone(0xa39a8a)];
        const float along = .2f, across = .142f;
        for (int j = 0; j * across < 16.2f; j++)
        for (int i = 0; i * along < 16.3f; i++)
        {
            float x = West + (i + .5f * (j & 1)) * along + m.Range(-.008f, .008f), z = North + (j + .5f) * across;
            if (x > East - .05f || z > South || new Vector2(x - Level.Fountain.X, z - Level.Fountain.Z).Length() < 2.36f) continue;
            // A flagged walk runs from the far edge to the arch, bending past the basin.
            if (Abs(x) < .92f) continue;
            if (x < StairOuter + .2f && z < StairFoot) continue;
            float wear = Noise(x * .55f, z * .55f), damp = Edge(x, z);
            Sett(m, new(x, m.Range(-.004f, .004f), z), along - .016f, across - .015f,
                granite[(int)(m.Range(0, 5.99f))] * (.7f + .42f * wear) * damp);
        }
        for (int j = 0; j < 27; j++)
        {
            float z = North + .3f + j * .6f, split = m.Range(-.35f, .35f);
            Flag(m, new(-.9f, 0, z - .3f), new(split, 0, z + .3f), Honey * m.Range(.5f, .68f));
            Flag(m, new(split, 0, z - .3f), new(.9f, 0, z + .3f), Honey * m.Range(.5f, .68f));
        }
        // Two rings of wedge stones around the basin.
        foreach (var (r0, r1, count) in new[] { (1.5f, 1.94f, 26), (1.95f, 2.36f, 32) })
            for (int i = 0; i < count; i++)
            {
                float a0 = i * Tau / count + .003f, a1 = (i + 1) * Tau / count - .003f;
                Vector3 P(float r, float a) => Level.Fountain + new Vector3(Sin(a) * r, .004f, Cos(a) * r);
                m.Quad(Stuff.Flagstone, P(r0, a0), P(r1 - .006f, a0), P(r1 - .006f, a1), P(r0, a1), Y, Honey * m.Range(.46f, .66f));
            }
        // Passage and hall floors, on a bed of mortar.
        m.Quad(Stuff.Sett, new(-ArchHalf - .2f, -.03f, HallFront), new(ArchHalf + .2f, -.03f, HallFront), new(ArchHalf + .2f, -.03f, North + .1f), new(-ArchHalf - .2f, -.03f, North + .1f), Y, Tone(0x5d574c));
        m.Quad(Stuff.Sett, new(-HallHalf, -.03f, HallBack), new(HallHalf, -.03f, HallBack), new(HallHalf, -.03f, HallFront), new(-HallHalf, -.03f, HallFront), Y, Tone(0x5d574c));
        m.Quad(Stuff.Sett, new(TerraceBack, TerraceTop - .03f, North), new(West, TerraceTop - .03f, North), new(West, TerraceTop - .03f, South), new(TerraceBack, TerraceTop - .03f, South), Y, Tone(0x5d574c));
        for (float z = North - .35f; z > HallBack - .3f; z -= .7f)
        for (float x = -HallHalf + .4f; x < HallHalf; x += .8f)
        {
            bool passage = z > HallFront;
            if (passage && Abs(x) > ArchHalf + .3f) continue;
            float jitter = m.Range(.42f, .6f);
            Flag(m, new(MathF.Max(x - .4f, passage ? -ArchHalf : -9), 0, z - .35f), new(MathF.Min(x + .4f, passage ? ArchHalf : 9), 0, z + .35f),
                (passage ? Honey : Clay) * jitter);
        }
        m.Passes = RenderPass.Both;

        static float Edge(float x, float z)
        {
            float d = MathF.Min(MathF.Min(x - West, East - x), MathF.Min(z - North, South - z));
            return .55f + .45f * Math.Clamp(d / .7f, 0, 1);
        }
    }

    // A worn sett: a flat crown and four shoulders whose normals round it off.
    private static void Sett(Mason m, Vector3 center, float length, float width, Vector3 color)
    {
        var tint = new Vector4(color, 1);
        float a = length / 2, b = width / 2, tilt = m.Range(-.018f, .018f), roll = m.Range(-.018f, .018f);
        Vertex Top(float sx, float sz) => new(center + new Vector3(sx * (a - .02f), sx * tilt * a + sz * roll * b, sz * (b - .02f)),
            Vector3.Normalize(new(sx * .09f - tilt, 1, sz * .09f - roll)), tint, default);
        Vertex Foot(float sx, float sz) => new(center + new Vector3(sx * a, -.03f, sz * b), Vector3.Normalize(new(sx * .8f, 1, sz * .8f)),
            tint * new Vector4(.55f, .55f, .55f, 1), default);
        m.Quad(Stuff.Sett, Top(-1, -1), Top(1, -1), Top(1, 1), Top(-1, 1));
        Span<(float, float)> ring = [(-1, -1), (1, -1), (1, 1), (-1, 1)];
        for (int i = 0; i < 4; i++)
        {
            var (p, q) = (ring[i], ring[(i + 1) % 4]);
            m.Quad(Stuff.Sett, Top(p.Item1, p.Item2), Top(q.Item1, q.Item2), Foot(q.Item1, q.Item2), Foot(p.Item1, p.Item2));
        }
    }

    private static void Flag(Mason m, Vector3 min, Vector3 max, Vector3 color)
    {
        float h = m.Range(0, .006f);
        m.Box(Stuff.Flagstone, new(min.X + .006f, -.05f, min.Z + .006f), new(max.X - .006f, h, max.Z - .006f), color, .012f);
    }

    /// <summary>A shuttered window in a facade. Origin is the foot of the wall, along runs to its right.</summary>
    private static void Window(Mason m, Vector3 origin, Vector3 along, Vector3 normal, Opening o, Vector3 shutter, float swing, bool lit)
    {
        var turn = new Matrix4x4(along.X, 0, along.Z, 0, 0, 1, 0, 0, normal.X, 0, normal.Z, 0, 0, 0, 0, 1);
        float w = o.U1 - o.U0, h = o.V1 - o.V0;
        var middle = origin + along * (o.U0 + w / 2) + Y * (o.V0 + h / 2);
        void Put(Stuff stuff, float u, float v, float out_, Vector3 size, Vector3 color, float bevel = 0) =>
            m.Block(stuff, turn with { Translation = middle + along * u + Y * v + normal * out_ }, size, color, bevel);
        // Dressed stone surround.
        Put(Stuff.Limestone, 0, h / 2 + .1f, .02f, new(w + .42f, .2f, .12f), Pale * .85f, .012f);
        Put(Stuff.Limestone, 0, -h / 2 - .07f, .07f, new(w + .5f, .14f, .3f), Pale * .8f, .015f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Put(Stuff.Limestone, s * (w / 2 + .09f), 0, .015f, new(.18f, h, .1f), Pale * .82f, .012f);
            // A hinged leaf with raked louvres.
            var hinge = CreateRotationY(-s * swing) * CreateTranslation(s * (w / 2 + .02f), 0, .09f) *
                (turn with { Translation = middle });
            float leaf = w / 2;
            void Slat(float u, float v, Vector3 size, float rake) =>
                m.Block(Stuff.Paint, CreateRotationX(rake) * CreateTranslation(s * u, v, 0) * hinge, size, shutter * m.Range(.8f, 1.05f), .004f);
            Slat(.03f, 0, new(.06f, h - .02f, .045f), 0);
            Slat(leaf - .03f, 0, new(.06f, h - .02f, .045f), 0);
            foreach (float v in (ReadOnlySpan<float>)[-h / 2 + .05f, 0, h / 2 - .05f]) Slat(leaf / 2, v, new(leaf - .1f, .08f, .045f), 0);
            for (float v = -h / 2 + .13f; v < h / 2 - .1f; v += .062f) Slat(leaf / 2, v, new(leaf - .11f, .052f, .012f), .7f);
        }
        // Casement, set back in the reveal.
        const float back = -.2f;
        Put(Stuff.Pane, 0, 0, back - .03f, new(w, h, .01f), lit ? Tone(0x5b4a35) : Tone(0x1d2426));
        // Net curtains, drawn to either side behind the glass.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < 5; i++)
                Put(Stuff.Pane, s * (w / 2 - .03f - i * .06f), 0, back - .024f + .002f * (i % 2), new(.05f, h, .004f), Cream * m.Range(.22f, .34f));
        foreach (float u in (ReadOnlySpan<float>)[-w / 2 + .035f, 0, w / 2 - .035f]) Put(Stuff.Paint, u, 0, back, new(.07f, h, .05f), Cream * .8f, .006f);
        foreach (float v in (ReadOnlySpan<float>)[-h / 2 + .035f, -h / 6, h / 6, h / 2 - .035f]) Put(Stuff.Paint, 0, v, back, new(w, .05f, .045f), Cream * .8f, .006f);
    }

    private static void Quoins(Mason m, Vector3 foot, Vector3 along, Vector3 normal, float height)
    {
        var turn = new Matrix4x4(along.X, 0, along.Z, 0, 0, 1, 0, 0, normal.X, 0, normal.Z, 0, 0, 0, 0, 1);
        for (int i = 0; i * .42f < height - .3f; i++)
        {
            float w = i % 2 == 0 ? .62f : .4f;
            m.Block(Stuff.Limestone, turn with { Translation = foot + along * (w / 2) + Y * (.21f + i * .42f) + normal * .02f },
                new(w, .405f, .1f), Honey * m.Range(.72f, .95f), .018f);
        }
    }

    private static void Cornice(Mason m, Vector3 a, Vector3 b, Vector3 normal)
    {
        var along = Vector3.Normalize(b - a);
        var turn = new Matrix4x4(along.X, 0, along.Z, 0, 0, 1, 0, 0, normal.X, 0, normal.Z, 0, 0, 0, 0, 1);
        float length = Vector3.Distance(a, b);
        m.Block(Stuff.Limestone, turn with { Translation = (a + b) / 2 + normal * .06f - Y * .16f }, new(length, .16f, .16f), Pale * .8f, .02f);
        m.Block(Stuff.Limestone, turn with { Translation = (a + b) / 2 + normal * .13f - Y * .02f }, new(length, .13f, .3f), Pale * .85f, .02f);
        // Mortar closes the hollow behind the tiles.
        m.Block(Stuff.Clay, turn with { Translation = (a + b) / 2 + normal * .14f + Y * .075f }, new(length, .13f, .3f), Clay * .35f);
        // Clay tiles in two staggered courses along the eaves, then the plain slope behind them.
        for (int i = 0; i * .23f < length; i++)
        {
            var p = a + along * (.115f + i * .23f);
            var tint = Vector3.Lerp(Clay, Tone(0x9a6a4e), m.Range(0, 1)) * m.Range(.75f, 1.1f);
            for (int row = 0; row < 4; row++)
            {
                var start = p + normal * (.42f - row * .4f) + Y * (.045f + row * .16f);
                Tile(m, start, start - normal * .46f + Y * .185f, along, .1f, tint * m.Range(.85f, 1.1f));
            }
        }
        var eave = normal * .38f + Y * .035f;
        var ridge = -normal * 1.9f + Y * .96f;
        Slope(m, a + eave, b + eave, b + ridge, a + ridge, .62f);
    }

    // A roof of photographed tiles. The first two corners lie along the eave.
    private static void Slope(Mason m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float shade)
    {
        var n = Vector3.Normalize(Vector3.Cross(b - a, d - a));
        if (n.Y < 0) n = -n;
        var tint = new Vector4(new Vector3(shade), 1);
        float u = a.X + a.Z, width = Vector3.Distance(a, b), rise = Vector3.Distance(a, d);
        m.Quad(Stuff.Roof, new(a, n, tint, new(u + .01f, .01f)), new(b, n, tint, new(u + width, .01f)), new(c, n, tint, new(u + width, -rise)), new(d, n, tint, new(u, -rise)));
    }

    // Half of a tapered barrel tile, open below.
    private static void Tile(Mason m, Vector3 low, Vector3 high, Vector3 side, float radius, Vector3 color)
    {
        var axis = Vector3.Normalize(high - low);
        var up = Vector3.Normalize(Vector3.Cross(axis, side));
        if (up.Y < 0) up = -up;
        var tint = new Vector4(color, 1);
        const int steps = 5;
        Vertex At(Vector3 p, float r, int i)
        {
            float t = i * PI / steps;
            var n = side * Cos(t) + up * Sin(t);
            return new(p + n * r, n, tint, default);
        }
        for (int i = 0; i < steps; i++) m.Quad(Stuff.Clay, At(low, radius, i), At(low, radius, i + 1), At(high, radius * .84f, i + 1), At(high, radius * .84f, i));
        // The thickness that shows at the eave.
        for (int i = 0; i < steps; i++)
        {
            var (p, q) = (At(low, radius, i).Position, At(low, radius, i + 1).Position);
            m.Quad(Stuff.Clay, p, q, low + (q - low) * .8f, low + (p - low) * .8f, -axis, color * .7f);
        }
    }

    private static void NorthRange(Mason m)
    {
        var origin = new Vector3(TerraceBack, 0, North);
        float X0(float x) => x - TerraceBack;
        Opening[] windows =
        [
            new(X0(-5.2f), 4.75f, X0(-4.1f), 6.35f), new(X0(-.55f), 4.85f, X0(.55f), 6.35f), new(X0(4.1f), 4.75f, X0(5.2f), 6.35f),
            new(X0(4.1f), 1.05f, X0(5.2f), 2.75f), new(X0(-10.3f), 3.3f, X0(-9.3f), 4.7f)
        ];
        var arch = new Opening(X0(-ArchHalf), 0, X0(ArchHalf), ArchCrown);
        m.Wall(Stuff.Plaster, origin, X, Z, East - TerraceBack, Eaves, [.. windows, arch], .24f, (u, v) => Mottle(u, v, Ochre));
        foreach (var w in windows)
            for (int s = 0; s < 1; s++)
                Window(m, origin, X, Z, w, Shutter, w.V0 < 2 ? 2.6f : m.Range(1.9f, 2.9f), w.V0 > 4.8f);
        // Fill the corners between the round arch and its rectangular hole.
        const int steps = 20;
        for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < steps; i++)
            {
                Vector3 On(int k) => new(side * ArchHalf * Cos(k * PI / 2 / steps), ArchSpring + ArchHalf * Sin(k * PI / 2 / steps), North);
                var corner = new Vector3(side * ArchHalf, ArchCrown, North);
                Vertex V(Vector3 p) => new(p, Z, new(Mottle(X0(p.X), p.Y, Ochre), 1), default);
                m.Triangle(Stuff.Plaster, V(corner), V(On(i)), V(On(i + 1)));
            }
        // Voussoirs, keystone, impost and pilaster stones.
        const int stones = 15;
        for (int i = 0; i < stones; i++)
        {
            float a = (i + .5f) * PI / stones;
            bool key = i == stones / 2;
            float r = ArchHalf + (key ? .3f : .235f);
            var place = CreateRotationZ(a - PI / 2) * CreateTranslation(Cos(a) * r, ArchSpring + Sin(a) * r, North - .06f);
            float w = r * PI / stones - .012f;
            m.Block(Stuff.Limestone, place, new(w, key ? .66f : .5f, key ? .46f : .34f), Honey * m.Range(.78f, 1), .022f);
        }
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            for (int i = 0; i < 5; i++)
                m.Block(Stuff.Limestone, CreateTranslation(s * (ArchHalf + (i % 2 == 0 ? .28f : .21f)), .22f + i * .43f, North - .05f),
                    new(i % 2 == 0 ? .6f : .46f, .42f, .34f), Honey * m.Range(.74f, .96f), .02f);
            m.Block(Stuff.Limestone, CreateTranslation(s * (ArchHalf + .2f), ArchSpring - .07f, North - .03f), new(.62f, .15f, .46f), Pale * .9f, .02f);
        }
        // Plinth, string course and quoins.
        m.Box(Stuff.Limestone, new(StairOuter + .16f, 0, North - .1f), new(-ArchHalf - .6f, .5f, North + .07f), Honey * .62f, .02f);
        m.Box(Stuff.Limestone, new(ArchHalf + .6f, 0, North - .1f), new(East, .5f, North + .07f), Honey * .62f, .02f);
        m.Box(Stuff.Limestone, new(TerraceBack, 4.34f, North - .1f), new(East, 4.5f, North + .09f), Pale * .78f, .02f);
        Cornice(m, new(TerraceBack, Eaves, North), new(East, Eaves, North), Z);
        // The gable wall above the hall roof stays plain. Only the skyline sees it.
        m.Wall(Stuff.Plaster, new(TerraceBack, 0, HallFront), X, -Z, East - TerraceBack, Eaves,
            [new(X0(-HallHalf), 0, X0(HallHalf), HallTop)], 0, (u, v) => Ochre * .8f);
    }

    private static void Passage(Mason m)
    {
        // Coursed ashlar to the springing, then a plastered barrel vault with two stone ribs.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            for (int row = 0; row < 5; row++)
            {
                float z = North - .22f;
                for (int i = row % 2; z > DoorZ + .1f; i++)
                {
                    float length = MathF.Min(i % 2 == 0 ? .88f : .62f, z - DoorZ);
                    m.Block(Stuff.Limestone, CreateTranslation(s * (ArchHalf + .1f), .23f + row * .46f, z - length / 2),
                        new(.22f, .452f, length - .008f), Honey * m.Range(.62f, .88f) * (row == 0 ? .75f : 1), .012f);
                    z -= length;
                }
            }
        // Mortar behind the stones, so no joint shows the sky.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            m.Quad(Stuff.Soot, new(s * (ArchHalf + .06f), -.05f, North - .05f), new(s * (ArchHalf + .06f), -.05f, DoorZ - .1f), new(s * (ArchHalf + .06f), ArchCrown, DoorZ - .1f),
                new(s * (ArchHalf + .06f), ArchCrown, North - .05f), X * -s, Tone(0x5d574c));
        const int steps = 24;
        for (int k = 0; k < 9; k++)
        for (int i = 0; i < steps; i++)
        {
            float z0 = North - .1f - k * .5f, z1 = z0 - .5f;
            Vertex At(int j, float z)
            {
                float a = j * PI / steps;
                var n = new Vector3(-Cos(a), -Sin(a), 0);
                var p = new Vector3(Cos(a) * ArchHalf, ArchSpring + Sin(a) * ArchHalf, z);
                return new(p, n, new(Cream * (.6f + .3f * Noise(z * 1.4f, j * .4f)), 1), default);
            }
            m.Quad(Stuff.Plaster, At(i, z0), At(i + 1, z0), At(i + 1, z1), At(i, z1));
        }
        foreach (float z in (ReadOnlySpan<float>)[-8.9f, -10.7f])
            for (int i = 0; i < 13; i++)
            {
                float a = (i + .5f) * PI / 13;
                m.Block(Stuff.Limestone, CreateRotationZ(a - PI / 2) * CreateTranslation(Cos(a) * 1.7f, ArchSpring + Sin(a) * 1.7f, z),
                    new(1.7f * PI / 13 - .008f, .16f, .3f), Honey * m.Range(.7f, .9f), .012f);
            }
        // The imported doorway is narrower than the vault, so close the lunette above it.
        for (int i = 0; i < steps; i++)
        {
            Vector3 On(int j) => new(Cos(j * PI / steps) * ArchHalf, ArchSpring + Sin(j * PI / steps) * ArchHalf, DoorZ - .02f);
            Vertex V(Vector3 p) => new(p, Z, new(Mottle(p.X + 5, p.Y, Cream), 1), default);
            var (p, q) = (On(i), On(i + 1));
            if (p.Y < 3.6f && q.Y < 3.6f) continue;
            m.Quad(Stuff.Plaster, V(p), V(q), V(q with { Y = 3.55f }), V(p with { Y = 3.55f }));
        }
        m.Box(Stuff.Limestone, new(-.62f, -.02f, DoorZ - .32f), new(.62f, .035f, DoorZ + .2f), Honey * .55f, .015f);
    }

    private static void Terrace(Mason m)
    {
        // The retaining wall is coursed rubble: rows of uneven blocks with dark joints behind.
        m.Quad(Stuff.Limestone, new(West - .03f, 0, StairFoot - 4.7f), new(West - .03f, 0, South), new(West - .03f, TerraceTop, South),
            new(West - .03f, TerraceTop, StairFoot - 4.7f), X, Tone(0x4c4438));
        float[] rows = [0, .34f, .62f, .96f, 1.22f, 1.55f, 1.84f, 2.14f];
        for (int r = 0; r + 1 < rows.Length; r++)
            for (float z = North; z < South - .05f;)
            {
                float length = MathF.Min(m.Range(.32f, .78f), South - z);
                if (South - z - length < .2f) length = South - z;
                var color = Vector3.Lerp(Honey, Tone(0xa89a86), m.Range(0, 1)) * m.Range(.6f, .95f) * (r == 0 ? .7f : 1);
                m.Block(Stuff.Limestone, CreateTranslation(West - .05f + m.Range(-.012f, .012f), (rows[r] + rows[r + 1]) / 2, z + length / 2),
                    new(.14f, rows[r + 1] - rows[r] - .014f, length - .014f), color, .024f);
                z += length;
            }
        // Coping and paving.
        for (float z = North; z < South - .1f; z += 1)
            m.Box(Stuff.Limestone, new(West - .42f, TerraceTop - .26f, z + .004f), new(West + .05f, TerraceTop, z + .996f), Pale * m.Range(.72f, .9f), .018f);
        for (float z = North + .35f; z < South; z += .7f)
        for (float x = TerraceBack + .35f; x < West - .4f; x += .7f)
            Flag(m, new(x - .35f, 0, z - .35f), new(MathF.Min(x + .35f, West - .42f), 0, z + .35f), TerraceTop, Tone(0xb78a68) * m.Range(.55f, .8f));
        // Stair treads.
        for (int i = 0; i < Steps; i++)
        {
            float z1 = StairFoot - i * Tread, z0 = i == Steps - 1 ? North : z1 - Tread;
            m.Box(Stuff.Limestone, new(West, MathF.Max(0, i * Riser - .1f), z0 - (i == Steps - 1 ? 0 : .02f)), new(StairOuter, (i + 1) * Riser, z1),
                Pale * m.Range(.62f, .8f), .018f);
        }
        // Outer flank and its sloped coping.
        var flank = new Vector3(StairOuter + .07f, 0, 0);
        for (int i = 0; i < Steps; i++)
        {
            float z1 = StairFoot - i * Tread, z0 = i == Steps - 1 ? North + .07f : z1 - Tread;
            m.Box(Stuff.Plaster, new(StairOuter, 0, z0), new(StairOuter + .14f, (i + 1) * Riser + .8f, z1), Mottle(i * .3f, 1, Ochre));
        }
        m.Beam(Stuff.Limestone, flank with { Y = Riser + .72f, Z = StairFoot + .02f }, flank with { Y = TerraceTop + .72f, Z = LandingZ }, .22f, .28f, Pale * .82f, .02f);
        m.Beam(Stuff.Limestone, flank with { Y = TerraceTop + .7f, Z = LandingZ }, flank with { Y = TerraceTop + .7f, Z = North }, .22f, .12f, Pale * .82f, .02f);
        // Gate posts at the foot of the stair.
        foreach (float x in (ReadOnlySpan<float>)[West + .08f, StairOuter + .07f])
        {
            m.Box(Stuff.Limestone, new(x - .11f, 0, GateZ - .11f), new(x + .11f, 2.05f, GateZ + .11f), Honey * .8f, .02f);
            m.Box(Stuff.Limestone, new(x - .15f, 2.05f, GateZ - .15f), new(x + .15f, 2.14f, GateZ + .15f), Pale * .85f, .02f);
        }
        Balustrade(m, TrellisSouth, South);
        Balustrade(m, LandingZ, TrellisNorth);
        // Back parapet with clay pots along it.
        m.Box(Stuff.Plaster, new(TerraceBack - .3f, TerraceTop, North), new(TerraceBack, TerraceTop + .92f, South), Ochre * .85f);
        for (float z = North; z < South - .1f; z += 1)
            m.Box(Stuff.Limestone, new(TerraceBack - .36f, TerraceTop + .92f, z + .004f), new(TerraceBack + .05f, TerraceTop + 1, z + .996f), Pale * m.Range(.75f, .9f), .015f);

        static void Balustrade(Mason m, float z0, float z1)
        {
            const float x = West - .15f;
            m.Box(Stuff.Limestone, new(x - .13f, TerraceTop, z0), new(x + .13f, TerraceTop + .12f, z1), Pale * .78f, .015f);
            m.Box(Stuff.Limestone, new(x - .15f, TerraceTop + .82f, z0), new(x + .15f, TerraceTop + .95f, z1), Pale * .84f, .025f);
            int bays = Math.Max(1, (int)Round((z1 - z0) / 2.4f));
            for (int i = 0; i <= bays; i++)
            {
                float z = float.Lerp(z0 + .16f, z1 - .16f, i / (float)bays);
                m.Box(Stuff.Limestone, new(x - .17f, TerraceTop, z - .16f), new(x + .17f, TerraceTop + 1, z + .16f), Pale * .82f, .025f);
                if (i == bays) continue;
                float next = float.Lerp(z0 + .16f, z1 - .16f, (i + 1) / (float)bays), gap = next - z - .32f;
                int count = Math.Max(1, (int)(gap / .24f));
                for (int k = 0; k < count; k++)
                    m.Turn(Stuff.Limestone, new(x, TerraceTop + .12f, z + .16f + gap * (k + .5f) / count), 10, Pale * m.Range(.74f, .88f), false,
                        (.075f, 0), (.075f, .05f), (.045f, .08f), (.078f, .2f), (.07f, .28f), (.036f, .45f), (.034f, .56f), (.055f, .62f), (.07f, .65f), (.07f, .7f));
            }
        }
        static void Flag(Mason m, Vector3 min, Vector3 max, float top, Vector3 color) =>
            m.Box(Stuff.Flagstone, new(min.X + .006f, top - .08f, min.Z + .006f), new(max.X - .006f, top + m.Range(-.004f, .002f), max.Z - .006f), color, .01f);
    }

    private static void EastRange(Mason m)
    {
        // Seen from the square the wall runs from south to north.
        var origin = new Vector3(East, 0, North);
        Opening[] windows =
        [
            new(1.7f, 4.6f, 2.8f, 6.2f), new(5.2f, 4.6f, 6.3f, 6.2f), new(8.9f, 4.6f, 10, 6.2f), new(12.8f, 4.6f, 13.9f, 6.2f),
            new(2, 1, 3.3f, 2.8f), new(12.9f, 1, 14.2f, 2.8f)
        ];
        // Shop front behind the awning, with its own timber frame, and a narrow house door.
        var shop = new Opening(8.9f, .45f, 12.3f, 2.5f);
        var house = new Opening(6.7f, 0, 7.8f, 2.35f);
        m.Wall(Stuff.Plaster, origin, Z, -X, South - North, Eaves, [.. windows, shop, house], .24f, (u, v) => Mottle(u + 30, v, Rose));
        for (int i = 0; i < windows.Length; i++) Window(m, origin, Z, -X, windows[i], Tone(0x6d7f8a), i == 1 ? 1.2f : m.Range(2, 2.9f), i is 1 or 3);
        const float x = East + .2f;
        m.Quad(Stuff.Glass, new(x, .45f, 1.9f), new(x, .45f, 5.3f), new(x, 2.5f, 5.3f), new(x, 2.5f, 1.9f), -X, Vector3.One);
        // The display behind the glass: a boarded alcove with one shelf.
        m.Box(Stuff.Oak, new(x, .4f, 1.85f), new(x + .85f, .5f, 5.35f), OakBrown);
        m.Box(Stuff.Oak, new(x + .3f, 1.3f, 1.9f), new(x + .8f, 1.34f, 5.3f), OakBrown, .005f);
        for (int i = 0; i < 17; i++) m.Box(Stuff.Paint, new(x + .8f, .45f, 1.9f + i * .2f + .002f), new(x + .83f, 2.6f, 1.9f + (i + 1) * .2f - .002f), Tone(0xb9a582) * m.Range(.85f, 1), .004f);
        foreach (float z in (ReadOnlySpan<float>)[1.86f, 5.3f]) m.Box(Stuff.Paint, new(x, .45f, z), new(x + .85f, 2.6f, z + .04f), Tone(0xb9a582) * .9f);
        m.Box(Stuff.Paint, new(x, 2.5f, 1.85f), new(x + .85f, 2.55f, 5.35f), Tone(0xb9a582) * .8f);
        for (int i = 0; i <= 4; i++) m.Box(Stuff.Paint, new(x - .08f, .45f, 1.9f + i * .85f - .04f), new(x + .02f, 2.5f, 1.9f + i * .85f + .04f), Tone(0x31483f), .008f);
        foreach (float y in (ReadOnlySpan<float>)[.45f, 1.95f, 2.42f]) m.Box(Stuff.Paint, new(x - .08f, y, 1.9f), new(x + .02f, y + .08f, 5.3f), Tone(0x31483f), .008f);
        m.Box(Stuff.Paint, new(East - .06f, 2.52f, 1.6f), new(East + .1f, 2.95f, 5.6f), Tone(0x2c4139), .015f);
        m.Box(Stuff.Limestone, new(East - .05f, 0, 1.8f), new(East + .24f, .46f, 5.4f), Honey * .6f, .015f);
        m.Box(Stuff.Soot, new(x + .84f, .4f, 1.8f), new(x + .88f, 2.65f, 5.4f), Dark);
        // House door: vertical planks.
        for (int i = 0; i < 6; i++)
            m.Box(Stuff.Paint, new(East + .16f, .02f, -.3f + i * 1.1f / 6 + .003f), new(East + .21f, 2.35f, -.3f + (i + 1) * 1.1f / 6 - .003f), Tone(0x7a3b2e) * m.Range(.8f, 1), .006f);
        m.Box(Stuff.Soot, new(East + .205f, 0, -.35f), new(East + .23f, 2.4f, .85f), Dark);
        m.Box(Stuff.Limestone, new(East - .18f, 0, -.5f), new(East + .2f, .14f, 1), Pale * .7f, .02f);
        foreach (float z in (ReadOnlySpan<float>)[-.41f, .91f]) m.Box(Stuff.Limestone, new(East - .05f, .1f, z - .1f), new(East + .1f, 2.5f, z + .1f), Pale * .8f, .015f);
        m.Box(Stuff.Limestone, new(East - .08f, 2.36f, -.6f), new(East + .1f, 2.62f, 1.1f), Pale * .82f, .015f);
        // Awning: striped linen on iron arms, sagging a little between them.
        for (int i = 0; i < 16; i++)
        {
            float z0 = 1.6f + i * .25f, z1 = z0 + .25f;
            var stripe = i % 2 == 0 ? Tone(0xa8452f) : Tone(0xe9dfc8);
            float Sag(float z) => .05f * Sin((z - 1.6f) / 4 * PI);
            Vector3 P(float t, float z) => new(float.Lerp(East - .05f, 5.75f, t), float.Lerp(3.05f, 2.58f, t) - Sag(z) * Sin(t * PI), z);
            for (int k = 0; k < 5; k++)
            {
                var n = Vector3.Normalize(new(-.2f, 1, 0));
                m.Quad(Stuff.Linen, P(k / 5f, z0), P(k / 5f, z1), P((k + 1) / 5f, z1), P((k + 1) / 5f, z0), n, stripe);
                m.Quad(Stuff.Linen, P(k / 5f, z0) - n * .008f, P(k / 5f, z1) - n * .008f, P((k + 1) / 5f, z1) - n * .008f, P((k + 1) / 5f, z0) - n * .008f, -n, stripe * .8f);
            }
            var (a, b) = (P(1, z0), P(1, z1));
            foreach (int face in (ReadOnlySpan<int>)[-1, 1])
                m.Quad(Stuff.Linen, a + X * face * .004f, b + X * face * .004f, b + X * face * .004f - Y * (i % 2 == 0 ? .2f : .16f), a + X * face * .004f - Y * .18f, X * face, stripe);
        }
        foreach (float z in (ReadOnlySpan<float>)[1.62f, 5.58f])
        {
            m.Beam(Stuff.Iron, new(East, 2.5f, z), new(5.78f, 2.56f, z), .025f, .025f, Iron, .004f);
            m.Beam(Stuff.Iron, new(East, 1.9f, z), new(6.7f, 2.52f, z), .02f, .02f, Iron, .004f);
        }
        m.Box(Stuff.Limestone, new(East - .08f, 3.62f, North), new(East + .1f, 3.76f, South), Pale * .78f, .02f);
        m.Box(Stuff.Limestone, new(East - .06f, 0, North), new(East + .1f, .45f, -.62f), Honey * .6f, .02f);
        m.Box(Stuff.Limestone, new(East - .06f, 0, 5.4f), new(East + .1f, .45f, South), Honey * .6f, .02f);
        Quoins(m, new(East, 0, North), Z, -X, Eaves);
        Cornice(m, new(East, Eaves, North), new(East, Eaves, South), -X);
    }

    private static void SouthRange(Mason m)
    {
        var origin = new Vector3(TerraceBack, 0, South);
        float X0(float x) => x - TerraceBack;
        Opening[] windows =
        [
            new(X0(-6.3f), 4.7f, X0(-5.2f), 6.3f), new(X0(-2.8f), 4.7f, X0(-1.7f), 6.3f), new(X0(1.7f), 4.7f, X0(2.8f), 6.3f),
            new(X0(5.2f), 4.7f, X0(6.3f), 6.3f), new(X0(-5), 1, X0(-3.7f), 2.8f), new(X0(3.9f), 1, X0(5.2f), 2.8f)
        ];
        var gate = new Opening(X0(-1.5f), 0, X0(1.5f), 3.1f);
        m.Wall(Stuff.Plaster, origin, X, -Z, East - TerraceBack, Eaves, [.. windows, gate], .24f, (u, v) => Mottle(u + 60, v, Cream));
        foreach (var w in windows) Window(m, origin, X, -Z, w, Tone(0x7a5a43), m.Range(1.9f, 2.9f), false);
        // Carriage doors, shut.
        m.Box(Stuff.Soot, new(-1.55f, 0, South + .215f), new(1.55f, 3.15f, South + .24f), Dark);
        for (int i = 0; i < 16; i++)
            m.Box(Stuff.Oak, new(-1.5f + i * 3 / 16f + .004f, .03f, South + .16f), new(-1.5f + (i + 1) * 3 / 16f - .004f, 3.1f, South + .22f), OakBrown * m.Range(.7f, 1.05f), .008f);
        foreach (float y in (ReadOnlySpan<float>)[.5f, 1.6f, 2.7f]) m.Box(Stuff.Iron, new(-1.45f, y, South + .13f), new(1.45f, y + .07f, South + .17f), Iron, .006f);
        foreach (float gx in (ReadOnlySpan<float>)[-1.68f, 1.68f]) m.Box(Stuff.Limestone, new(gx - .18f, 0, South - .07f), new(gx + .18f, 3.1f, South + .1f), Honey * .8f, .02f);
        m.Box(Stuff.Limestone, new(-2, 3.1f, South - .1f), new(2, 3.5f, South + .1f), Honey * .85f, .025f);
        m.Box(Stuff.Limestone, new(West, 0, South - .06f), new(-1.86f, .45f, South + .1f), Honey * .6f, .02f);
        m.Box(Stuff.Limestone, new(1.86f, 0, South - .06f), new(East, .45f, South + .1f), Honey * .6f, .02f);
        m.Box(Stuff.Limestone, new(TerraceBack, 3.9f, South - .08f), new(East, 4.04f, South + .1f), Pale * .78f, .02f);
        Cornice(m, new(TerraceBack, Eaves, South), new(East, Eaves, South), -Z);
    }

    private static void Hall(Mason m)
    {
        // Two deep windows on the west side let the afternoon in.
        Opening[] lights = [new(1.6f, 1.3f, 2.7f, 3.5f), new(4.5f, 1.3f, 5.6f, 3.5f)];
        float depth = HallFront - HallBack;
        Vector3 Lime(float u, float v) => Mottle(u + 11, v, Cream, .5f) * .92f;
        m.Wall(Stuff.Plaster, new(-HallHalf, 0, HallBack), Z, X, depth, HallTop, lights, .5f, Lime);
        m.Wall(Stuff.Plaster, new(HallHalf, 0, HallBack), Z, -X, depth, HallTop, [], 0, Lime);
        m.Wall(Stuff.Plaster, new(-HallHalf, 0, HallBack), X, Z, HallHalf * 2, HallTop, [], 0, Lime);
        // The front wall opens onto the back of the imported doorway.
        m.Wall(Stuff.Plaster, new(-HallHalf, 0, HallFront), X, -Z, HallHalf * 2, HallTop,
            [new(HallHalf - .94f, 0, HallHalf + .94f, 3.3f)], 0, Lime);
        // Outer skin of the west wall, so the windows have a street side that casts shadows.
        m.Wall(Stuff.Plaster, new(-HallHalf - .5f, 0, HallBack), Z, -X, depth, HallTop, lights, 0, (u, v) => Ochre * .8f);
        foreach (var o in lights)
        {
            float z = HallBack + (o.U0 + o.U1) / 2;
            m.Box(Stuff.Oak, new(-HallHalf - .32f, o.V0, z - .02f), new(-HallHalf - .28f, o.V1, z + .02f), DarkOak, .005f);
            foreach (float y in (ReadOnlySpan<float>)[2.05f, 2.8f]) m.Box(Stuff.Oak, new(-HallHalf - .32f, y, z - .55f), new(-HallHalf - .28f, y + .04f, z + .55f), DarkOak, .005f);
            m.Box(Stuff.Limestone, new(-HallHalf - .5f, o.V0 - .08f, z - .65f), new(-HallHalf + .07f, o.V0, z + .65f), Pale * .75f, .015f);
        }
        // Skirting.
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            m.Box(Stuff.Oak, new(MathF.Min(side * HallHalf, side * (HallHalf - .025f)), -.05f, HallBack), new(MathF.Max(side * HallHalf, side * (HallHalf - .025f)), .14f, HallFront), DarkOak, .006f);
            m.Box(Stuff.Oak, new(MathF.Min(side * .95f, side * HallHalf), -.05f, HallFront - .025f), new(MathF.Max(side * .95f, side * HallHalf), .14f, HallFront), DarkOak, .006f);
            m.Box(Stuff.Oak, new(MathF.Min(side * 1.3f, side * HallHalf), -.05f, HallBack), new(MathF.Max(side * 1.3f, side * HallHalf), .14f, HallBack + .025f), DarkOak, .006f);
        }
        // Oak ceiling.
        for (float x = -HallHalf; x < HallHalf - .05f; x += .23f)
            m.Box(Stuff.Oak, new(x + .003f, HallTop - .05f, HallBack), new(x + .227f, HallTop, HallFront), OakBrown * m.Range(.6f, .85f));
        for (float z = HallBack + .6f; z < HallFront; z += 1.2f)
            m.Box(Stuff.Oak, new(-HallHalf, HallTop - .32f, z - .1f), new(HallHalf, HallTop - .05f, z + .1f), DarkOak * m.Range(.85f, 1.15f), .02f);
        m.Box(Stuff.Oak, new(-.15f, HallTop - .6f, HallBack), new(.15f, HallTop - .32f, HallFront), DarkOak, .025f);
        // Hearth: stone jambs, a hood, a sooty back and split logs.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < 3; i++)
                m.Box(Stuff.Limestone, new(MathF.Min(s * .9f, s * 1.3f), i * .42f + .002f, HallBack), new(MathF.Max(s * .9f, s * 1.3f), (i + 1) * .42f - .004f, HallBack + .55f), Honey * m.Range(.65f, .85f), .02f);
        m.Box(Stuff.Limestone, new(-1.42f, 1.26f, HallBack), new(1.42f, 1.5f, HallBack + .68f), Pale * .8f, .025f);
        for (int s = -1; s <= 1; s += 2)
            m.Quad(Stuff.Plaster, new(s * 1.25f, 1.5f, HallBack), new(s * 1.25f, 1.5f, HallBack + .58f), new(s * .6f, HallTop, HallBack + .3f), new(s * .6f, HallTop, HallBack),
                Vector3.Normalize(new(s * 3, .65f, 0)), Cream * .75f);
        m.Quad(Stuff.Plaster, new(-1.25f, 1.5f, HallBack + .58f), new(1.25f, 1.5f, HallBack + .58f), new(.6f, HallTop, HallBack + .3f), new(-.6f, HallTop, HallBack + .3f),
            Vector3.Normalize(new(0, .28f, 3)), Cream * .75f);
        m.Quad(Stuff.Soot, new(-.9f, 0, HallBack + .02f), new(.9f, 0, HallBack + .02f), new(.9f, 1.26f, HallBack + .02f), new(-.9f, 1.26f, HallBack + .02f), Z, Tone(0x1c1816));
        for (int i = 0; i < 5; i++)
        {
            float a = -.5f + i * .25f;
            m.Beam(Stuff.Oak, new(a * .7f, .12f, HallBack + .5f), new(-a * .5f, .22f + .05f * (i % 2), HallBack + .12f), .1f, .1f, Tone(0x2f211a), .025f);
        }
        // Table and bench.
        for (int i = 0; i < 5; i++)
            m.Box(Stuff.Oak, new(.75f, .73f, -16.75f + i * .22f + .003f), new(2.65f, .8f, -16.75f + (i + 1) * .22f - .003f), OakBrown * m.Range(.85f, 1.15f), .008f);
        foreach (float x in (ReadOnlySpan<float>)[.88f, 2.52f])
        foreach (float z in (ReadOnlySpan<float>)[-16.62f, -15.78f])
            m.Turn(Stuff.Oak, new(x, 0, z), 10, OakBrown * .9f, false, (.045f, 0), (.045f, .1f), (.03f, .14f), (.05f, .4f), (.032f, .62f), (.05f, .66f), (.05f, .73f));
        m.Box(Stuff.Oak, new(.85f, .42f, -15.4f), new(2.55f, .47f, -15.1f), OakBrown, .012f);
        foreach (float x in (ReadOnlySpan<float>)[1, 2.4f]) m.Box(Stuff.Oak, new(x - .03f, 0, -15.36f), new(x + .03f, .42f, -15.14f), DarkOak, .008f);
        // An open book on the table.
        for (int s = -1; s <= 1; s += 2)
            m.Block(Stuff.Linen, CreateRotationZ(s * .09f) * CreateTranslation(1.42f + s * .105f, .825f, -15.95f), new(.2f, .025f, .28f), Tone(0xd9cba9), .004f);
        // The lantern that ends the visit: a brass foot, four posts and a cap around its wick.
        var lamp = Level.HallLamp with { Y = .8f };
        m.Turn(Stuff.Brass, lamp, 20, Tone(0xc79a4b), false, (.075f, 0), (.08f, .012f), (.06f, .03f), (.03f, .045f), (.02f, .19f), (.012f, .2f));
        m.Turn(Stuff.Brass, lamp, 20, Tone(0xc79a4b), false, (.085f, .43f), (.09f, .445f), (.05f, .5f), (.02f, .53f), (.022f, .56f));
        for (int i = 0; i < 4; i++)
        {
            float a = i * PI / 2 + PI / 4;
            m.Beam(Stuff.Brass, lamp + new Vector3(Sin(a) * .068f, .02f, Cos(a) * .068f), lamp + new Vector3(Sin(a) * .078f, .44f, Cos(a) * .078f), .008f, .008f, Tone(0xc79a4b));
        }
        // Firewood in the basket.
        for (int i = 0; i < 4; i++)
            m.Beam(Stuff.Oak, new(1.52f + i * .1f, .12f + .05f * (i & 1), HallBack + .25f), new(1.5f + i * .13f, .15f + .06f * (i & 1), HallBack + .62f), .085f, .08f, Tone(0x8a6c50), .025f);
        // A woven rug between the door and the table.
        for (int i = 0; i < 24; i++)
            m.Box(Stuff.Linen, new(-1.1f, .004f, -14.9f + i * .095f), new(1.1f, .018f, -14.9f + (i + 1) * .095f), i % 6 == 1 ? Tone(0xb09a78) : i % 3 == 0 ? Tone(0x5c3a34) : Tone(0x74483c));
    }

    private static void Fountain(Mason m)
    {
        var c = Level.Fountain;
        const int sides = 8;
        // Octagonal basin with a moulded rim, dark lining and a stepped foot.
        m.Turn(Stuff.Limestone, c, sides, Honey * .72f, true, (1.5f, 0), (1.5f, .1f), (1.4f, .14f), (1.36f, .2f), (1.36f, .42f), (1.4f, .47f), (1.47f, .52f), (1.47f, .6f), (1.42f, .63f), (1.24f, .63f), (1.2f, .6f), (1.2f, .1f));
        for (int i = 0; i < sides; i++)
        {
            float a = i * Tau / sides;
            m.Block(Stuff.Limestone, CreateRotationY(a) * CreateTranslation(c + new Vector3(Sin(a) * 1.38f, .31f, Cos(a) * 1.38f)), new(.16f, .3f, .12f), Pale * .75f, .02f);
        }
        m.Turn(Stuff.Limestone, c, 20, Pale * .74f, false, (.34f, .1f), (.34f, .5f), (.26f, .56f), (.15f, .64f), (.12f, .8f), (.17f, .95f), (.12f, 1.06f), (.13f, 1.16f), (.32f, 1.22f), (.62f, 1.34f), (.72f, 1.44f), (.74f, 1.5f), (.7f, 1.52f), (.6f, 1.42f), (.2f, 1.36f), (.09f, 1.4f), (.08f, 1.6f), (.14f, 1.7f), (.16f, 1.8f), (.1f, 1.92f), (.03f, 2.02f));
        m.Passes = RenderPass.Color;
        m.Disc(Stuff.Water, c + Y * .5f, 1.22f, 32, Tone(0x26383a));
        m.Disc(Stuff.Water, c + Y * 1.475f, .65f, 24, Tone(0x26383a));
        m.Passes = RenderPass.Both;
    }

    private static void Greenery(Mason m)
    {
        Vector3[] ivy = [new(.62f, .8f, .5f), new(.5f, .7f, .42f), new(.78f, .9f, .55f), new(.42f, .6f, .36f), new(.9f, .88f, .5f)];
        // Trellis: oak battens the traveller climbs, on the terrace wall.
        for (int i = 0; i <= 8; i++)
            m.Box(Stuff.Oak, new(West, .15f + i * .26f, TrellisNorth + .1f), new(West + .045f, .19f + i * .26f, TrellisSouth - .1f), OakBrown * m.Range(.7f, 1), .006f);
        for (int i = 0; i < 5; i++)
        {
            float z = TrellisNorth + .15f + i * .425f;
            m.Box(Stuff.Oak, new(West + .03f, 0, z - .022f), new(West + .065f, 2.34f, z + .022f), OakBrown * m.Range(.7f, 1), .006f);
        }
        // Ivy hangs beside the trellis and spills over the balustrade.
        void Ivy(Vector3 min, Vector3 max, Vector3 normal, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(m.Range(min.X, max.X), m.Range(min.Y, max.Y), m.Range(min.Z, max.Z));
                // Clumps: thin out where the noise is low.
                float u = normal.X != 0 ? p.Z : p.X;
                float across = (u - (normal.X != 0 ? min.Z : min.X)) / (normal.X != 0 ? max.Z - min.Z : max.X - min.X) * 2 - 1, up = (p.Y - min.Y) / (max.Y - min.Y) * 2 - 1;
                // The gardener keeps the windows clear.
                if (normal.Z != 0 && p.X < 5.85f && (p.Y > 4.6f || p.Y < 2.95f)) continue;
                float rim = across * across * across * across + .8f * up * up * up * up;
                if (Noise(u * 1.1f + 3, p.Y * .8f) * .55f + Noise(u * 3.3f, p.Y * 2.1f) * .45f < .2f + .62f * rim + .2f * MathF.Max(0, -up) * Abs(across)) continue;
                var n = Vector3.Normalize(normal + new Vector3(m.Range(-.5f, .5f), m.Range(-.1f, .7f), m.Range(-.5f, .5f)));
                var hang = new Vector3(m.Range(-.6f, .6f) * (1 - Abs(normal.X)), -1, m.Range(-.6f, .6f) * (1 - Abs(normal.Z)));
                float size = m.Range(.07f, .125f), depth = m.Range(.02f, .13f);
                p += normal * depth;
                // Leaves near the wall stand in the shade of the others.
                m.Leaf(Stuff.Ivy, p, p + Vector3.Normalize(hang) * size + normal * .025f, n, size * 1.05f, ivy[(int)m.Range(0, 4.99f)] * m.Range(.75f, 1.15f) * (.45f + 4.6f * depth), IvyLeaves[i % 3]);
            }
        }
        Ivy(new(West, .3f, 2.1f), new(West, 3.35f, 5.4f), X, 7000);
        Ivy(new(West, .8f, -1.9f), new(West, 3.3f, -.1f), X, 3000);
        Ivy(new(2.9f, 2.4f, North), new(8, 7, North), Z, 7000);
        Ivy(new(East, 3, -7), new(East, 6.8f, -5.3f), -X, 3200);
        // An olive in a stone bed.
        var tree = Level.Tree;
        foreach (var (dx, dz, sx, sz) in new[] { (0f, .66f, 1.5f, .18f), (0, -.66f, 1.5f, .18f), (.66f, 0, .18f, 1.14f), (-.66f, 0, .18f, 1.14f) })
            m.Block(Stuff.Limestone, CreateTranslation(tree + new Vector3(dx, .25f, dz)), new(sx, .5f, sz), Honey * .75f, .025f);
        m.Quad(Stuff.Earth, tree + new Vector3(-.6f, .42f, -.6f), tree + new Vector3(.6f, .42f, -.6f), tree + new Vector3(.6f, .42f, .6f), tree + new Vector3(-.6f, .42f, .6f), Y, Vector3.One);
        // The terrace post that carries the key.
        m.Box(Stuff.Oak, new(-10.75f, TerraceTop, 4.55f), new(-10.65f, TerraceTop + 1.25f, 4.65f), DarkOak, .012f);
        m.Box(Stuff.Oak, new(-10.76f, TerraceTop + .85f, 4.42f), new(-10.64f, TerraceTop + 1.12f, 4.78f), OakBrown, .012f);
    }

    // Three leaves in the geranium's picture: left, top, right and bottom.
    private static readonly Vector4[] IvyLeaves = [new(.005f, .005f, .46f, .33f), new(.52f, .005f, .81f, .25f), new(.44f, .37f, .82f, .64f)];

    private static void Skyline(Mason m)
    {
        // Neighbors, a bell tower and cypresses beyond the terrace. They receive light but stay out of the shadow maps.
        m.Passes = RenderPass.Color;
        void House(float x, float z, float w, float d, float h, Vector3 wall)
        {
            var c = new Vector3(x, 0, z);
            m.Box(Stuff.Plaster, c + new Vector3(-w / 2, -4, -d / 2), c + new Vector3(w / 2, h, d / 2), wall * .85f);
            float shade = m.Range(.62f, .85f);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                Slope(m, c + new Vector3(s * (w / 2 + .3f), h - .15f, -d / 2 - .3f), c + new Vector3(s * (w / 2 + .3f), h - .15f, d / 2 + .3f),
                    c + new Vector3(0, h + w * .24f, d / 2 + .3f), c + new Vector3(0, h + w * .24f, -d / 2 - .3f), shade);
            // Ridge tiles, a chimney and the fascia under the eave.
            m.Beam(Stuff.Clay, c + new Vector3(0, h + w * .24f, -d / 2 - .32f), c + new Vector3(0, h + w * .24f, d / 2 + .32f), .24f, .14f, Clay * .7f, .05f);
            m.Box(Stuff.Plaster, c + new Vector3(w * .2f, h, d * .2f), c + new Vector3(w * .2f + .7f, h + w * .24f + .7f, d * .2f + .5f), wall * .7f, .02f);
            m.Box(Stuff.Clay, c + new Vector3(w * .2f - .08f, h + w * .24f + .7f, d * .2f - .08f), c + new Vector3(w * .2f + .78f, h + w * .24f + .8f, d * .2f + .58f), Clay * .7f, .02f);
            m.Box(Stuff.Limestone, c + new Vector3(w / 2 - .05f, h - .34f, -d / 2 - .1f), c + new Vector3(w / 2 + .12f, h - .1f, d / 2 + .1f), Pale * .75f);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                m.Triangle(Stuff.Plaster, V(-w / 2, h, s), V(w / 2, h, s), V(0, h + w * .24f, s));
            Vertex V(float dx, float y, int s) => new(c + new Vector3(dx, y, s * d / 2), Z * s, new(wall * .85f, 1), default);
            for (float dz = -d / 2 + 1; dz < d / 2 - .5f; dz += 2)
            {
                // A framed window between open shutters.
                var o = c + new Vector3(w / 2, h - 1.5f, dz);
                var shutter = (w > 7.5f ? Shutter : Tone(0x7a5a43)) * m.Range(.8f, 1.1f);
                m.Box(Stuff.Limestone, o + new Vector3(-.05f, -.72f, -.46f), o + new Vector3(.04f, .72f, .46f), Pale * .8f);
                m.Box(Stuff.Pane, o + new Vector3(-.05f, -.6f, -.35f), o + new Vector3(.05f, .6f, .35f), Tone(0x39423f));
                foreach (float v in (ReadOnlySpan<float>)[-.2f, .2f]) m.Box(Stuff.Paint, o + new Vector3(0, v - .02f, -.35f), o + new Vector3(.07f, v + .02f, .35f), Cream * .8f);
                m.Box(Stuff.Paint, o + new Vector3(0, -.6f, -.025f), o + new Vector3(.07f, .6f, .025f), Cream * .8f);
                foreach (int s in (ReadOnlySpan<int>)[-1, 1])
                    for (int i = 0; i < 9; i++) m.Box(Stuff.Paint, o + new Vector3(0, -.62f + i * .138f, s * .6f - .19f), o + new Vector3(.07f, -.62f + i * .138f + .115f, s * .6f + .19f), shutter);
            }
        }
        House(-20, 6, 7, 8, 3.4f, Cream);
        House(-22, -4, 8, 9, 4.2f, Rose);
        House(-31, 1, 8, 10, 6, Ochre);
        House(-19, 15, 8, 7, 3.8f, Ochre);
        House(-33, 14, 9, 9, 5.2f, Cream);
        // Campanile.
        var tower = new Vector3(-29, 0, -11);
        m.Box(Stuff.Limestone, tower + new Vector3(-1.9f, -4, -1.9f), tower + new Vector3(1.9f, 11.6f, 1.9f), Honey * .8f, .05f);
        m.Box(Stuff.Limestone, tower + new Vector3(-2.15f, 11.6f, -2.15f), tower + new Vector3(2.15f, 12, 2.15f), Pale * .8f, .05f);
        foreach (int sx in (ReadOnlySpan<int>)[-1, 1])
        foreach (int sz in (ReadOnlySpan<int>)[-1, 1])
            m.Box(Stuff.Limestone, tower + new Vector3(sx * 1.45f - .4f, 12, sz * 1.45f - .4f), tower + new Vector3(sx * 1.45f + .4f, 14.6f, sz * 1.45f + .4f), Honey * .8f, .04f);
        m.Turn(Stuff.Brass, tower + Y * 12.7f, 14, Tone(0x8a7350), false, (.6f, 0), (.5f, .25f), (.36f, .8f), (.2f, 1));
        m.Box(Stuff.Limestone, tower + new Vector3(-2.15f, 14.6f, -2.15f), tower + new Vector3(2.15f, 15, 2.15f), Pale * .8f, .05f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 P(int k, float r) => tower + new Vector3(Sin(k * PI / 2 + PI / 4) * r, 15, Cos(k * PI / 2 + PI / 4) * r);
            var top = tower + Y * 17.6f;
            Slope(m, P(i, 3.2f), P(i + 1, 3.2f), top + (P(i + 1, 3.2f) - P(i, 3.2f)) * .01f, top, .75f);
        }
        // Cypresses: overlapping branchlets that all reach upward around a narrow core.
        foreach (var (x, z, h) in new[] { (-17.4f, -.6f, 7.6f), (-18, 10.8f, 8.6f), (-24.5f, 2.2f, 8.5f), (-25, -8.5f, 9.5f), (-17.8f, 2, 6.2f) })
        {
            m.Turn(Stuff.Oak, new(x, -4, z), 7, Tone(0x54483c), false, (.16f, 0), (.12f, 5));
            for (int i = 0; i < 1300; i++)
            {
                float v = m.Range(0, 1), a = m.Range(0, Tau);
                float r = .82f * Pow(1 - v, .55f) * MathF.Min(1, v * 5 + .5f) * (1 + .16f * Sin(a * 3 + x + v * 9)), deep = m.Range(.55f, 1);
                var outward = new Vector3(Sin(a), 0, Cos(a));
                var p = new Vector3(x, -1.4f + v * (h + 1), z) + outward * r * deep;
                float size = m.Range(.34f, .56f);
                m.Leaf(Stuff.Cypress, p, p + Vector3.Normalize(outward * .3f + Y) * size, outward + new Vector3(m.Range(-.4f, .4f), .25f, m.Range(-.4f, .4f)), size * .7f,
                    new Vector3(m.Range(.7f, 1), m.Range(.75f, 1), m.Range(.6f, .85f)) * (deep * 1.5f - .5f), new(.12f, 0, .88f, 1));
            }
        }
        Land(m);
        m.Passes = RenderPass.Both;
    }

    // The country around the town: flat ground that rises into wooded hills. Single trees are only spots of color.
    private static void Land(Mason m)
    {
        const int spokes = 72, rings = 16;
        float Rise(float x, float z)
        {
            float r = Sqrt(x * x + z * z), far = Math.Clamp((r - 45) / 90, 0, 1);
            return -4.2f + far * far * (3 - 2 * far) * (6 + 26 * Noise(x * .018f + 4, z * .018f + 9) + 7 * Noise(x * .06f, z * .06f));
        }
        Vertex At(int i, int j)
        {
            float a = i % spokes * Tau / spokes, r = 8 + 162 * Pow(j / (float)rings, 1.5f), x = Sin(a) * r, z = Cos(a) * r;
            var n = Vector3.Normalize(new(Rise(x - 1, z) - Rise(x + 1, z), 2, Rise(x, z - 1) - Rise(x, z + 1)));
            float field = Noise(x * .07f + 20, z * .07f), wood = Noise(x * .11f, z * .11f + 30);
            var color = Vector3.Lerp(Tone(0x8a8a52), Tone(0x9f9462), field);
            color = Vector3.Lerp(color, Tone(0x4a573f), Math.Clamp(wood * 3.2f - 1.2f, 0, 1));
            return new(new(x, Rise(x, z), z), n, new(Vector3.Lerp(color * .5f, Tone(0x7b8a90), Math.Clamp(r / 300, 0, .5f)), 1), default);
        }
        for (int i = 0; i < spokes; i++)
        for (int j = 0; j < rings; j++) m.Quad(Stuff.Soot, At(i, j), At(i, j + 1), At(i + 1, j + 1), At(i + 1, j));
        for (int i = 0; i < 1700; i++)
        {
            float a = m.Range(0, Tau), r = 58 + 96 * Sqrt(m.Range(0, 1)), x = Sin(a) * r, z = Cos(a) * r;
            if (Noise(x * .11f, z * .11f + 30) < m.Range(.3f, .75f)) continue;
            float size = m.Range(1.1f, 2.3f), tall = m.Range(0, 1) < .2f ? 2.6f : m.Range(.8f, 1.2f);
            if (tall > 2) size *= .5f;
            // The crown is a handful of large branchlets. From here nothing smaller shows.
            var color = Vector3.Lerp(new Vector3(.75f, .85f, .55f), new(1, 1, .8f), m.Range(0, 1));
            var foot = new Vector3(x, Rise(x, z) - .3f, z);
            for (int k = 0; k < 13; k++)
            {
                float b = k * 2.4f + a, lift = k / 13f;
                var outward = new Vector3(Sin(b), 0, Cos(b));
                var p = foot + (Y * lift * 1.5f * tall + outward * .8f * (1 - lift * .8f)) * size;
                m.Leaf(Stuff.Cypress, p, p + (Y * (.5f + .35f * tall) + outward * .3f) * size, outward + Y * .5f, size * 1.15f, color * (.6f + .4f * lift), new(.12f, 0, .88f, 1));
            }
        }
    }
}
