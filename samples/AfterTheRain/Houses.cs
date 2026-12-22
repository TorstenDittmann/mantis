using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static MantisProject.Mason;
using static MantisProject.Street;

namespace MantisProject;

/// <summary>Everything in the street that stands still: paving, houses, the gate tower and the lantern posts.</summary>
internal static class Houses
{
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Vector3 Honey = Tone(0xc9b89c), Pale = Tone(0xd8cfbf), Clay = Tone(0xa65c39), Cream = Tone(0xd8c8ab),
        Iron = Tone(0x4b4d50), Mortar = Tone(0x4d4840);

    /// <summary>A flat front: its foot, the way it runs and the way it faces.</summary>
    private readonly record struct Front(Vector3 Foot, Vector3 Along, Vector3 Normal)
    {
        public Matrix4x4 Place(float u, float v, float depth) => new(Along.X, 0, Along.Z, 0, 0, 1, 0, 0, Normal.X, 0, Normal.Z, 0,
            Foot.X + Along.X * u + Normal.X * depth, v, Foot.Z + Along.Z * u + Normal.Z * depth, 1);
        public Vector3 Point(float u, float v, float depth) => Foot + Along * u + Vector3.UnitY * v + Normal * depth;
    }

    /// <summary>A front that starts at a Z and ends where the next one starts.</summary>
    private readonly record struct House(float Z, float Height, int Color, int Shutter, bool Shop = false);

    private static readonly House[] Left =
    [
        new(7, 6.9f, 0xb7a07c, 0x3f5a55), new(1.2f, 8.2f, 0xa8765f, 0x5b4636), new(-4.6f, 7.1f, 0xc0b197, 0x40555f), new(-11, 8.8f, 0x9a8a70, 0x4d5a3f),
        new(-17, 7.5f, 0xb58a5c, 0x33504a, true), new(-24, 8.4f, 0xa39a8c, 0x6a3d33), new(-30.4f, 7, 0xb87f62, 0x3f5a55), new(-37, 8.6f, 0xbca57e, 0x40555f),
        new(-43.6f, 7.4f, 0x94836f, 0x5b4636), new(-50, 8.1f, 0xb5936f, 0x33504a), new(-56.2f, 7.2f, 0xaa9f8e, 0x4d5a3f), new(-62, 0, 0, 0)
    ];

    private static readonly House[] Right =
    [
        new(7, 8, 0x9f8f78, 0x5b4636), new(2.6f, 7.2f, 0xb99a6c, 0x33504a), new(-3.6f, 8.6f, 0xa9917c, 0x4d5a3f), new(-9.4f, 7.4f, 0xb0735a, 0x40555f),
        new(-16, 8.3f, 0xbfae8f, 0x6a3d33), new(-22.6f, 7, 0xa28c6d, 0x3f5a55), new(-29, 8.7f, 0xb68e68, 0x33504a), new(-35.6f, 7.6f, 0x9d9486, 0x5b4636),
        new(-42.4f, 8.4f, 0xb4806a, 0x40555f), new(-48.6f, 7.1f, 0xbba987, 0x4d5a3f), new(-55.4f, 8.2f, 0xa48667, 0x3f5a55), new(-62, 0, 0, 0)
    ];

    public static List<Batch> Build(Mesh lantern)
    {
        var m = new Mason(312);
        // Paving and houses only receive shadows. Nothing behind a wall is lit, and what stands in the street does the casting.
        m.Passes = RenderPass.Color;
        Ground(m);
        Row(m, Left, -1);
        Row(m, Right, 1);
        End(m);
        Tower(m);
        m.Passes = RenderPass.Both;
        Posts(m);
        Ropes(m);
        Clutter(m);
        var batches = new List<Batch>();
        m.Submit(batches);
        var iron = Finishes.Apply(new Mesh(lantern.Vertices, lantern.Indices) { Material = new(new(.32f, .3f, .28f, 1), .6f, .5f) },
            Finishes.Find(typeof(ProjectGame).Assembly, "iron"), .3f);
        batches.Add(new(iron, [.. WallLamps.Select(p => new Instance(p, Vector4.One))]) { Id = "wall-lanterns" });
        return batches;
    }

    /// <summary>Wall lanterns beside the gate. The model's back plate hangs 36 cm behind its glass.</summary>
    public static readonly Matrix4x4[] WallLamps =
    [
        CreateScale(1.25f) * CreateTranslation(-2.5f, 2.75f, GateFront + .47f),
        CreateScale(1.25f) * CreateTranslation(2.5f, 2.75f, GateFront + .47f)
    ];

    internal static float Noise(float x, float y)
    {
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = x - i, v = y - j;
        u = u * u * (3 - 2 * u);
        v = v * v * (3 - 2 * v);
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u), float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    private static float Hash(int i, int j)
    {
        uint h = (uint)(i * 374761393 + j * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return (h ^ h >> 16) / (float)uint.MaxValue;
    }

    // ---- Paving

    private static void Ground(Mason m)
    {
        for (float z = South; z > GateBack; z--)
        {
            Vector3 P(float across, float at) => At(across, at, -.045f);
            m.Quad(Stuff.Sett, P(-HalfWidth - .3f, z), P(HalfWidth + .3f, z), P(HalfWidth + .3f, z - 1), P(-HalfWidth - .3f, z - 1), Y, Mortar * (.7f + .4f * Noise(z * .8f, 1)));
        }
        // Small setts laid in arcs, five to the width of the lane. The lane is a little higher in the middle.
        Vector3[] granite = [Tone(0x7d7a74), Tone(0x6b6964), Tone(0x8b857b), Tone(0x77706a), Tone(0x5f6062), Tone(0x94897b)];
        const float pitch = .13f, arc = Lane * 2 / 5, rise = .19f;
        for (int row = 0; row * pitch < South - GateBack + 1; row++)
        for (int i = 0; i * pitch < Lane * 2; i++)
        {
            float across = -Lane + (i + .25f + .5f * (row & 1)) * pitch;
            if (across > Lane - .05f) continue;
            float t = (across + Lane) / arc % 1 * 2 - 1, z = South + .3f - row * pitch - rise * (1 - t * t), turn = Atan(rise * 4 * t / arc);
            if (z > South || z < GateBack || z < GateFront + .15f && Abs(across) > GateHalf + .1f) continue;
            float wear = Noise(across * .8f + 40, z * .5f);
            var place = CreateRotationY(-turn + m.Range(-.05f, .05f)) * CreateTranslation(At(across + m.Range(-.004f, .004f), z, Crown(across) + m.Range(-.005f, .004f)));
            Sett(m, place, (pitch - .012f) * Cos(turn * .8f), pitch - .014f, granite[(int)m.Range(0, 5.99f)] * (.62f + .5f * wear));
        }
        // Curb stones, then flags up to the walls.
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
        {
            for (float z = South; z > GateFront;)
            {
                float length = MathF.Min(m.Range(.7f, 1.1f), z - GateFront);
                Slab(m, side * (Lane + .1f), z - length / 2, .19f, length, Honey * m.Range(.42f, .6f));
                z -= length;
            }
            for (float z = South; z > GateFront;)
            {
                float length = MathF.Min(m.Range(.5f, .8f), z - GateFront), split = m.Range(.4f, .6f), first = Lane + .2f, width = HalfWidth + .1f - first;
                Slab(m, side * (first + width * split / 2), z - length / 2, width * split, length, Honey * m.Range(.36f, .56f));
                Slab(m, side * (first + width * (1 + split) / 2), z - length / 2, width * (1 - split), length, Honey * m.Range(.36f, .56f));
                z -= length;
            }
        }
    }

    private static float Crown(float across) => -.034f * across * across / (Lane * Lane);

    private static void Slab(Mason m, float across, float z, float width, float length, Vector3 color) =>
        m.Block(Stuff.Flagstone, CreateRotationY(-Heading(z)) * CreateTranslation(At(across, z, -.05f + m.Range(-.003f, .003f))), new(width - .01f, .1f, length - .01f), color, .012f);

    // A worn sett: a flat crown and four shoulders whose normals round it off.
    private static void Sett(Mason m, Matrix4x4 place, float length, float width, Vector3 color)
    {
        var tint = new Vector4(color, 1);
        float a = length / 2, b = width / 2, tilt = m.Range(-.016f, .016f), roll = m.Range(-.016f, .016f);
        Vertex Put(Vector3 p, Vector3 n, Vector4 c) => new(Vector3.Transform(p, place), Vector3.Normalize(Vector3.TransformNormal(n, place)), c, default);
        Vertex Top(float sx, float sz) => Put(new(sx * (a - .018f), sx * tilt * a + sz * roll * b, sz * (b - .018f)), new(sx * .06f - tilt, 1, sz * .06f - roll), tint);
        Vertex Foot(float sx, float sz) => Put(new(sx * a, -.032f, sz * b), new(sx * .8f, 1, sz * .8f), tint * new Vector4(.5f, .5f, .5f, 1));
        m.Quad(Stuff.Sett, Top(-1, -1), Top(1, -1), Top(1, 1), Top(-1, 1));
        ReadOnlySpan<(float, float)> ring = [(-1, -1), (1, -1), (1, 1), (-1, 1)];
        for (int i = 0; i < 4; i++)
        {
            var (p, q) = (ring[i], ring[(i + 1) % 4]);
            m.Quad(Stuff.Sett, Top(p.Item1, p.Item2), Top(q.Item1, q.Item2), Foot(q.Item1, q.Item2), Foot(p.Item1, p.Item2));
        }
    }

    // ---- Houses

    private static Vector3 Mottle(float u, float v, Vector3 color, float height)
    {
        // Two octaves of value noise, with damp rising from the ground and streaks below the eaves.
        float n = Noise(u * .7f, v * .5f) * .6f + Noise(u * 2.3f + 9, v * 1.7f) * .4f;
        float foot = Exp(-v * 1.5f) * (.4f + .5f * Noise(u * 1.3f, 4)), streak = Math.Clamp((v - height + 1.9f) / 1.8f, 0, 1) * Noise(u * 3.1f, 2) * .4f;
        var tint = color * (.8f + .3f * n);
        return Vector3.Lerp(tint, tint * new Vector3(.45f, .43f, .4f), Math.Clamp(foot + streak, 0, .8f));
    }

    private static void Row(Mason m, House[] houses, int side)
    {
        for (int i = 0; i + 1 < houses.Length; i++)
        {
            var house = houses[i];
            Vector3 a = At(side * HalfWidth, house.Z), b = At(side * HalfWidth, houses[i + 1].Z), along = Vector3.Normalize(b - a);
            var front = new Front(a, along, Vector3.Normalize(new(-side * -along.Z, 0, -side * along.X)));
            float width = Vector3.Distance(a, b);
            Facade(m, front, width, house, i * 7 + side * 3 + 40);
            // Party walls show above lower neighbors.
            var color = Tone(house.Color) * .7f;
            foreach (float u in (ReadOnlySpan<float>)[0, width])
            {
                var n = u == 0 ? -along : along;
                m.Quad(Stuff.Plaster, front.Point(u, 0, 0), front.Point(u, 0, -4.4f), front.Point(u, house.Height + 2.2f, -4.4f), front.Point(u, house.Height, 0), n, color);
            }
        }
    }

    private static void Facade(Mason m, Front f, float width, House house, int seed)
    {
        int columns = Math.Max(2, (int)((width - .3f) / 2.05f)), door = house.Shop ? columns - 1 : (int)(Hash(seed, 1) * columns);
        float bay = width / columns;
        List<Opening> holes = [];
        List<(Opening Hole, int Kind)> windows = [];
        for (float v = 3.75f; v + 1.9f < house.Height; v += 2.55f)
            for (int c = 0; c < columns; c++)
            {
                float u = (c + .5f) * bay, light = Hash(seed + c * 5, (int)(v * 10));
                windows.Add((new(u - .47f, v, u + .47f, v + 1.45f), light > .87f ? 2 : light > .66f ? 1 : 0));
            }
        var shop = new Opening(.35f, .55f, (columns - 1) * bay - .1f, 2.5f);
        for (int c = 0; c < columns; c++)
        {
            float u = (c + .5f) * bay;
            if (c == door) holes.Add(new(u - .52f, 0, u + .52f, 2.3f));
            else if (!house.Shop) windows.Add((new(u - .47f, 1.05f, u + .47f, 2.45f), Hash(seed + c, 77) > .8f ? 1 : 0));
        }
        if (house.Shop) holes.Add(shop);
        holes.AddRange(windows.Select(w => w.Hole));
        var color = Tone(house.Color);
        m.Wall(Stuff.Plaster, f.Foot, f.Along, f.Normal, width, house.Height, [.. holes], .24f, (u, v) => Mottle(u + seed * 3, v, color, house.Height));
        foreach (var (hole, kind) in windows) Window(m, f, hole, Tone(house.Shutter), kind);
        Door(m, f, (door + .5f) * bay, Tone(house.Shutter) * .8f, seed);
        if (house.Shop) Shop(m, f, shop);
        // Plinth in pieces between the openings, a string course and the eaves.
        float from = .03f;
        foreach (var o in holes.Where(o => o.V0 < .5f).Append(new(width - .03f, 0, width - .03f, 0)))
        {
            if (o.U0 - .12f - from > .1f)
                m.Block(Stuff.Limestone, f.Place((from + o.U0 - .12f) / 2, .24f, -.02f), new(o.U0 - .12f - from, .48f, .16f), Honey * .5f, .02f);
            from = o.U1 + .12f;
        }
        m.Block(Stuff.Limestone, f.Place(width / 2, 3.2f, -.01f), new(width - .02f, .15f, .16f), Pale * .62f, .02f);
        Eaves(m, f, width, house.Height);
        // Every second house drains into a pipe at its edge.
        if ((seed & 1) == 0) return;
        m.Beam(Stuff.Iron, f.Point(.16f, .12f, .09f), f.Point(.16f, house.Height - .3f, .09f), .085f, .085f, Iron, .02f);
        for (float v = .5f; v < house.Height; v += 2) m.Block(Stuff.Iron, f.Place(.16f, v, .06f), new(.15f, .04f, .16f), Iron * .8f);
    }

    /// <summary>A shuttered window. Kind 0 is dark, 1 has a candle behind the curtains and 2 a lamp.</summary>
    private static void Window(Mason m, Front f, Opening o, Vector3 shutter, int kind)
    {
        float w = o.U1 - o.U0, h = o.V1 - o.V0, middle = (o.U0 + o.U1) / 2, center = (o.V0 + o.V1) / 2;
        void Put(Stuff stuff, float u, float v, float depth, Vector3 size, Vector3 color, float bevel = 0) => m.Block(stuff, f.Place(middle + u, center + v, depth), size, color, bevel);
        Put(Stuff.Limestone, 0, h / 2 + .09f, .02f, new(w + .36f, .18f, .12f), Pale * .68f, .012f);
        Put(Stuff.Limestone, 0, -h / 2 - .06f, .07f, new(w + .44f, .12f, .28f), Pale * .62f, .015f);
        // Dark rooms keep their shutters half closed. Lit ones open them wide.
        float swing = kind > 0 ? m.Range(2.7f, 3) : m.Range(1.1f, 3);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
        {
            Put(Stuff.Limestone, s * (w / 2 + .08f), 0, .015f, new(.16f, h, .1f), Pale * .65f);
            var hinge = CreateRotationY(-s * swing) * CreateTranslation(s * (w / 2 + .02f), 0, .09f) * f.Place(middle, center, 0);
            float leaf = w / 2;
            void Slat(float u, float v, Vector3 size, float rake) =>
                m.Block(Stuff.Paint, CreateRotationX(rake) * CreateTranslation(s * u, v, 0) * hinge, size, shutter * m.Range(.8f, 1.05f));
            Slat(.03f, 0, new(.06f, h - .02f, .045f), 0);
            Slat(leaf - .03f, 0, new(.06f, h - .02f, .045f), 0);
            foreach (float v in (ReadOnlySpan<float>)[-h / 2 + .05f, 0, h / 2 - .05f]) Slat(leaf / 2, v, new(leaf - .1f, .08f, .045f), 0);
            for (float v = -h / 2 + .14f; v < h / 2 - .1f; v += .085f) Slat(leaf / 2, v, new(leaf - .11f, .07f, .012f), .7f);
        }
        const float back = -.2f;
        var cloth = kind == 0 ? Cream * .12f : Tone(0xb98a55) * .5f;
        Put(kind switch { 0 => Stuff.Pane, 1 => Stuff.Candle, _ => Stuff.Parlor }, 0, 0, back - .03f, new(w, h, .01f), Tone(0x1d2426));
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < 4; i++) Put(Stuff.Cloth, s * (w / 2 - .03f - i * .055f), 0, back - .02f + .003f * (i % 2), new(.045f, h, .004f), cloth * m.Range(.7f, 1.1f));
        foreach (float u in (ReadOnlySpan<float>)[-w / 2 + .03f, 0, w / 2 - .03f]) Put(Stuff.Paint, u, 0, back, new(.06f, h, .05f), Cream * .6f);
        foreach (float v in (ReadOnlySpan<float>)[-h / 2 + .03f, -h / 6, h / 6, h / 2 - .03f]) Put(Stuff.Paint, 0, v, back, new(w, .045f, .045f), Cream * .6f);
    }

    private static void Door(Mason m, Front f, float u, Vector3 color, int seed)
    {
        void Put(Stuff stuff, float du, float v, float depth, Vector3 size, Vector3 tone, float bevel = 0) => m.Block(stuff, f.Place(u + du, v, depth), size, tone, bevel);
        for (int i = 0; i < 6; i++) Put(Stuff.Paint, -.435f + i * .174f, 1.12f, -.18f, new(.168f, 2.24f, .05f), color * m.Range(.8f, 1), .006f);
        Put(Stuff.Soot, 0, 1.15f, -.215f, new(1.1f, 2.4f, .02f), Tone(0x20201f));
        foreach (float v in (ReadOnlySpan<float>)[.45f, 1.85f]) Put(Stuff.Iron, -.05f, v, -.145f, new(.82f, .05f, .02f), Iron * .7f);
        Put(Stuff.Brass, .36f, 1.05f, -.13f, new(.05f, .05f, .06f), Tone(0xc79a4b), .015f);
        Put(Stuff.Limestone, 0, .05f, .06f, new(1.36f, .12f, .44f), Pale * .5f, .02f);
        foreach (int s in (ReadOnlySpan<int>)[-1, 1]) Put(Stuff.Limestone, s * .62f, 1.2f, .02f, new(.2f, 2.3f, .16f), Pale * .62f, .015f);
        Put(Stuff.Limestone, 0, 2.45f, .03f, new(1.6f, .24f, .18f), Pale * .66f, .015f);
        if ((seed & 3) == 1) Put(Stuff.Limestone, 0, 2.62f, .1f, new(1.76f, .1f, .4f), Pale * .6f, .02f);
    }

    // The baker is still at work: a wide lit window with loaves, under a striped awning.
    private static void Shop(Mason m, Front f, Opening o)
    {
        float w = o.U1 - o.U0, middle = (o.U0 + o.U1) / 2;
        var frame = Tone(0x2c4139);
        void Put(Stuff stuff, float u, float v, float depth, Vector3 size, Vector3 tone, float bevel = 0) => m.Block(stuff, f.Place(u, v, depth), size, tone, bevel);
        for (int i = 0; i < 18; i++) Put(Stuff.Paint, o.U0 + (i + .5f) * w / 18, 1.55f, -.95f, new(w / 18 - .006f, 2.3f, .03f), Tone(0xb9a582) * m.Range(.8f, 1), .004f);
        Put(Stuff.Paint, middle, o.V1 + .05f, -.55f, new(w + .1f, .05f, .84f), Tone(0xb9a582) * .7f);
        foreach (float u in (ReadOnlySpan<float>)[.25f, .75f]) Put(Stuff.Parlor, o.U0 + w * u, o.V1 - .06f, -.5f, new(.5f, .07f, .1f), Vector3.One, .02f);
        Put(Stuff.Paint, middle, o.V0 - .03f, -.55f, new(w, .06f, .8f), Tone(0xb9a582) * .7f);
        Put(Stuff.Oak, middle, 1.36f, -.68f, new(w, .035f, .34f), Tone(0x6d4a2f));
        foreach (float u in (ReadOnlySpan<float>)[o.U0 - .02f, o.U1 + .02f]) Put(Stuff.Paint, u, 1.5f, -.55f, new(.04f, 2.1f, .8f), Tone(0xb9a582) * .7f);
        for (int i = 0; i < 22; i++)
        {
            bool top = i >= 11;
            float u = o.U0 + .25f + (i % 11) * (w - .5f) / 10, r = m.Range(.07f, .1f);
            m.Turn(Stuff.Clay, f.Point(u, top ? 1.38f : o.V0, top ? -.64f : -.42f - .12f * (i % 2)), 10, Tone(0xd9b27c) * m.Range(.8f, 1), false,
                (r * .7f, 0), (r, .03f), (r * .95f, .08f), (r * .6f, .13f), (.004f, .15f));
        }
        int panes = Math.Max(2, (int)Round(w / .9f));
        for (int i = 0; i <= panes; i++) Put(Stuff.Paint, o.U0 + w * i / panes, (o.V0 + o.V1) / 2, -.12f, new(.07f, o.V1 - o.V0, .08f), frame, .008f);
        foreach (float v in (ReadOnlySpan<float>)[o.V0 + .03f, 2.02f, o.V1 - .03f]) Put(Stuff.Paint, middle, v, -.12f, new(w, .07f, .08f), frame, .008f);
        Put(Stuff.Paint, middle, 2.72f, .03f, new(w + .3f, .34f, .1f), frame * .8f, .015f);
        Put(Stuff.Limestone, middle, o.V0 - .06f, .04f, new(w + .2f, .12f, .3f), Honey * .5f, .015f);
        // Awning: striped cloth on iron arms.
        int stripes = (int)(w / .24f);
        for (int i = 0; i < stripes; i++)
        {
            float u0 = o.U0 + w * i / stripes, u1 = o.U0 + w * (i + 1) / stripes;
            var stripe = i % 2 == 0 ? Tone(0x7d3426) : Tone(0xb8ae98);
            Vector3 P(float t, float u) => f.Point(u, float.Lerp(3.05f, 2.62f, t), .03f + 1.25f * t);
            var n = Vector3.Normalize(f.Normal * .33f + Y);
            m.Quad(Stuff.Cloth, P(0, u0), P(0, u1), P(1, u1), P(1, u0), n, stripe);
            m.Quad(Stuff.Cloth, P(0, u0) - n * .01f, P(0, u1) - n * .01f, P(1, u1) - n * .01f, P(1, u0) - n * .01f, -n, stripe);
            foreach (int face in (ReadOnlySpan<int>)[-1, 1])
                m.Quad(Stuff.Cloth, P(1, u0) + f.Normal * face * .004f, P(1, u1) + f.Normal * face * .004f, P(1, u1) + f.Normal * face * .004f - Y * .17f,
                    P(1, u0) + f.Normal * face * .004f - Y * .17f, f.Normal * face, stripe);
        }
        foreach (float u in (ReadOnlySpan<float>)[o.U0 + .03f, o.U1 - .03f])
            m.Beam(Stuff.Iron, f.Point(u, 2.3f, 0), f.Point(u, 2.6f, 1.26f), .025f, .025f, Iron);
    }

    private static void Eaves(Mason m, Front f, float width, float height)
    {
        m.Block(Stuff.Limestone, f.Place(width / 2, height - .16f, .06f), new(width, .16f, .16f), Pale * .6f, .02f);
        m.Block(Stuff.Limestone, f.Place(width / 2, height - .02f, .13f), new(width, .13f, .3f), Pale * .62f, .02f);
        m.Block(Stuff.Clay, f.Place(width / 2, height + .075f, .14f), new(width, .13f, .3f), Clay * .35f);
        // Clay tiles in two courses along the eaves, the plain slope behind them and a gutter in front.
        for (int i = 0; (i + .5f) * .23f < width; i++)
            for (int row = 0; row < 2; row++)
            {
                float u = (i + .5f) * .23f;
                Tile(m, f.Point(u, height + .045f + row * .16f, .42f - row * .4f), f.Point(u, height + .23f + row * .16f, -.04f - row * .4f), f.Along, .1f, Clay * m.Range(.55f, .95f));
            }
        Vector3 a = f.Point(0, height + .035f, .38f), b = f.Point(width, height + .035f, .38f), c = f.Point(width, height + 2.2f, -4.4f), d = f.Point(0, height + 2.2f, -4.4f);
        var n = Vector3.Normalize(Vector3.Cross(b - a, d - a));
        if (n.Y < 0) n = -n;
        var tint = new Vector4(new Vector3(.62f), 1);
        m.Quad(Stuff.Roof, new(a, n, tint, new(.01f, .01f)), new(b, n, tint, new(width, .01f)), new(c, n, tint, new(width, -5.2f)), new(d, n, tint, new(0, -5.2f)));
        m.Beam(Stuff.Iron, f.Point(0, height + .01f, .47f), f.Point(width, height + .01f, .47f), .11f, .08f, Iron * .8f, .02f);
        float stack = width * (.25f + .5f * Hash((int)(height * 10), (int)(width * 10)));
        m.Block(Stuff.Plaster, f.Place(stack, height + 2, -2.6f), new(.7f, 2.4f, .55f), Tone(0x8f7a66) * .7f);
        m.Block(Stuff.Limestone, f.Place(stack, height + 3.24f, -2.6f), new(.86f, .12f, .7f), Pale * .5f);
    }

    // Half of a tapered barrel tile, open below.
    private static void Tile(Mason m, Vector3 low, Vector3 high, Vector3 side, float radius, Vector3 color)
    {
        var up = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(high - low), side));
        if (up.Y < 0) up = -up;
        var tint = new Vector4(color, 1);
        const int steps = 4;
        Vertex On(Vector3 p, float r, int i)
        {
            float t = i * PI / steps;
            var n = side * Cos(t) + up * Sin(t);
            return new(p + n * r, n, tint, default);
        }
        for (int i = 0; i < steps; i++) m.Quad(Stuff.Clay, On(low, radius, i), On(low, radius, i + 1), On(high, radius * .84f, i + 1), On(high, radius * .84f, i));
    }

    // The house behind the start.
    private static void End(Mason m)
    {
        var house = new House(South, 8.4f, 0xa58d70, 0x40555f);
        Facade(m, new(new(-7, 0, South), X, -Z), 14, house, 91);
    }

    // ---- The gate tower

    private static void Tower(Mason m)
    {
        const float width = 13;
        var stone = Tone(0xa89a84);
        var f = new Front(new(-width / 2, 0, GateFront), X, Z);
        float U(float x) => x + width / 2;
        Vector3 Shade(float u, float v) => Mottle(u + 90, v, stone, GateTop);
        m.Wall(Stuff.Plaster, f.Foot, X, Z, width, GateTop, [new(U(-GateHalf), 0, U(GateHalf), GateCrown), new(U(-.4f), 8.9f, U(.4f), 10.3f)], .3f, Shade);
        m.Block(Stuff.Soot, f.Place(U(0), 9.6f, -.4f), new(1, 1.6f, .05f), Tone(0x101214));
        const int steps = 20;
        foreach (int side in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < steps; i++)
            {
                Vector3 On(int k) => new(side * GateHalf * Cos(k * PI / 2 / steps), GateSpring + GateHalf * Sin(k * PI / 2 / steps), GateFront);
                Vertex V(Vector3 p) => new(p, Z, new(Shade(U(p.X), p.Y), 1), default);
                m.Triangle(Stuff.Plaster, V(new(side * GateHalf, GateCrown, GateFront)), V(On(i)), V(On(i + 1)));
            }
        const int stones = 13;
        for (int i = 0; i < stones; i++)
        {
            float a = (i + .5f) * PI / stones, r = GateHalf + .235f;
            bool key = i == stones / 2;
            m.Block(Stuff.Limestone, CreateRotationZ(a - PI / 2) * CreateTranslation(Cos(a) * r, GateSpring + Sin(a) * r, GateFront - .04f),
                new(r * PI / stones - .012f, key ? .66f : .5f, key ? .46f : .34f), Honey * m.Range(.6f, .8f), .022f);
        }
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            for (int i = 0; i < 5; i++)
                m.Block(Stuff.Limestone, CreateTranslation(s * (GateHalf + (i % 2 == 0 ? .28f : .21f)), .22f + i * .43f, GateFront - .03f),
                    new(i % 2 == 0 ? .6f : .46f, .42f, .34f), Honey * m.Range(.55f, .78f), .02f);
        // Passage: walls, a barrel vault and the shut gate at its end.
        foreach (int s in (ReadOnlySpan<int>)[-1, 1])
            m.Wall(Stuff.Plaster, new(s * GateHalf, 0, GateFront), -Z, X * -s, GateFront - GateBack, GateSpring, [], 0, (u, v) => Mottle(u + s, v, stone, 9) * .9f);
        for (int k = 0; k < 9; k++)
        for (int i = 0; i < steps; i++)
        {
            Vertex On(int j, float z)
            {
                float a = j * PI / steps;
                return new(new(Cos(a) * GateHalf, GateSpring + Sin(a) * GateHalf, z), new(-Cos(a), -Sin(a), 0), new(stone * (.6f + .3f * Noise(z * 1.4f, j * .4f)), 1), default);
            }
            float z0 = GateFront - k * .5f;
            m.Quad(Stuff.Plaster, On(i, z0), On(i + 1, z0), On(i + 1, z0 - .5f), On(i, z0 - .5f));
        }
        for (int i = 0; i < 14; i++)
        {
            float x = -GateHalf + (i + .5f) * GateHalf / 7;
            m.Block(Stuff.Oak, CreateTranslation(x, GateCrown / 2, GateBack + .34f), new(GateHalf / 7 - .008f, GateCrown, .08f), Tone(0x6d4a2f) * m.Range(.6f, .9f), .008f);
        }
        foreach (float y in (ReadOnlySpan<float>)[.5f, 1.6f, 2.7f]) m.Block(Stuff.Iron, CreateTranslation(0, y, GateBack + .4f), new(GateHalf * 2, .1f, .03f), Iron * .8f);
        // String courses, a lit clock and the crown of the tower.
        foreach (float y in (ReadOnlySpan<float>)[4.9f, 8.4f]) m.Block(Stuff.Limestone, f.Place(width / 2, y, .02f), new(width, .2f, .24f), Pale * .55f, .025f);
        var hub = new Vector3(0, 6.65f, GateFront);
        const int hours = 48;
        for (int i = 0; i < hours; i++)
        {
            Vector3 On(float r, int k) => hub + new Vector3(Sin(k * Tau / hours) * r, Cos(k * Tau / hours) * r, 0);
            m.Triangle(Stuff.Parlor, new(hub + Z * .06f, Z, Vector4.One, default), new(On(.82f, i) + Z * .06f, Z, Vector4.One, default), new(On(.82f, i + 1) + Z * .06f, Z, Vector4.One, default));
            m.Beam(Stuff.Limestone, On(.92f, i) + Z * .04f, On(.92f, i + 1) + Z * .04f, .2f, .16f, Pale * .55f);
            if (i % 4 == 0) m.Beam(Stuff.Iron, On(.6f, i) + Z * .08f, On(.76f, i) + Z * .08f, i % 12 == 0 ? .06f : .035f, .02f, Iron * .3f);
        }
        // Twenty to eleven.
        foreach (var (angle, length, thick) in ((float, float, float)[])[(Tau * 2 / 3, .66f, .04f), (Tau * 10.67f / 12, .44f, .06f)])
            m.Beam(Stuff.Iron, hub + Z * .1f, hub + new Vector3(Sin(angle) * length, Cos(angle) * length, .1f), thick, .02f, Iron * .3f);
        m.Block(Stuff.Limestone, f.Place(width / 2, GateTop, .05f), new(width, .24f, .4f), Pale * .55f, .03f);
        for (int i = 0; i < 9; i++)
            m.Block(Stuff.Limestone, f.Place(.6f + i * (width - 1.2f) / 8, GateTop + .5f, -.12f), new(.85f, .85f, .4f), stone * m.Range(.6f, .8f), .02f);
    }

    // ---- Ironwork and clutter

    private static void Posts(Mason m)
    {
        for (int i = 0; i < Street.Posts; i++)
        {
            var foot = At(PostAcross, PostZ(i), -.03f);
            m.Turn(Stuff.Iron, foot, 12, Iron * .7f, false, (.17f, 0), (.17f, .1f), (.13f, .16f), (.12f, .5f), (.075f, .62f), (.06f, .7f), (.05f, 1.6f), (.045f, 2.6f),
                (.07f, 2.66f), (.07f, 2.72f), (.035f, 2.78f), (.035f, 3.02f));
            foreach (int s in (ReadOnlySpan<int>)[-1, 1]) m.Beam(Stuff.Iron, foot + Y * 2.69f, foot + new Vector3(s * .34f, 2.69f, 0), .03f, .03f, Iron * .7f);
        }
    }

    private static void Ropes(Mason m)
    {
        for (int i = 0; i < RopeZ.Length; i++)
        {
            // Two straight halves that sag to the hook.
            var hook = At(0, RopeZ[i], RopeHeight);
            foreach (int s in (ReadOnlySpan<int>)[-1, 1]) m.Beam(Stuff.Cloth, At(s * HalfWidth, RopeZ[i], RopeHeight + .5f), hook, .018f, .018f, Tone(0x6b5f4c));
        }
    }

    /// <summary>The iron cage of a street lantern around its flame at the origin.</summary>
    public static Mesh Cage()
    {
        var m = new Mason(5);
        var iron = Iron * .7f;
        m.Turn(Stuff.Iron, default, 6, iron, true, (.05f, -.27f), (.12f, -.25f), (.13f, -.22f), (.115f, -.2f));
        m.Turn(Stuff.Iron, default, 6, iron, true, (.21f, .2f), (.215f, .235f), (.13f, .33f), (.07f, .37f), (.06f, .42f), (.02f, .45f), (.025f, .48f), (.004f, .53f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Tau / 6;
            var out_ = new Vector3(Sin(a), 0, Cos(a));
            m.Beam(Stuff.Iron, out_ * .125f - Y * .22f, out_ * .19f + Y * .21f, .018f, .018f, iron, 0, out_);
        }
        return m.Single(Stuff.Iron);
    }

    /// <summary>The frosted glass around the flame.</summary>
    public static Mesh Globe(PbrMaterial material)
    {
        var m = new Mason(6);
        m.Turn(Stuff.Water, default, 14, Vector3.One, false, (.004f, -.19f), (.06f, -.18f), (.092f, -.1f), (.105f, 0), (.09f, .1f), (.055f, .17f), (.004f, .18f));
        var shape = m.Single(Stuff.Water);
        return new(shape.Vertices, shape.Indices) { Material = material };
    }

    private static void Clutter(Mason m)
    {
        foreach (var (across, z, r) in Barrels)
        {
            var foot = At(across, z, -.01f);
            m.Turn(Stuff.Oak, foot, 18, Tone(0x7a5637) * m.Range(.6f, .85f), false, (r * .8f, 0), (r * .93f, .2f), (r, .45f), (r * .93f, .7f), (r * .8f, .9f));
            m.Disc(Stuff.Oak, foot + Y * .87f, r * .78f, 18, Tone(0x7a5637) * .5f);
            foreach (var (v, wide) in ((float, float)[])[(.06f, .84f), (.24f, .955f), (.62f, .965f), (.8f, .85f)])
                m.Turn(Stuff.Iron, foot + Y * v, 18, Iron * .6f, false, (r * wide + .008f, 0), (r * wide + .012f, .045f));
        }
        foreach (var (across, z, s) in Crates)
        {
            var place = CreateRotationY(-Heading(z) + m.Range(-.1f, .1f)) * CreateTranslation(At(across, z, s / 2));
            var wood = Tone(0x8a6a48);
            for (int k = 0; k < 4; k++)
            {
                float v = -s / 2 + (k + .5f) * s / 4;
                foreach (int side in (ReadOnlySpan<int>)[-1, 1])
                {
                    m.Block(Stuff.Oak, CreateTranslation(0, v, side * s * .47f) * place, new(s, s / 4 - .014f, .025f), wood * m.Range(.5f, .8f), .004f);
                    m.Block(Stuff.Oak, CreateTranslation(side * s * .47f, v, 0) * place, new(.025f, s / 4 - .014f, s * .92f), wood * m.Range(.5f, .8f), .004f);
                }
                m.Block(Stuff.Oak, CreateTranslation(v, s * .48f, 0) * place, new(s / 4 - .014f, .025f, s), wood * m.Range(.5f, .8f), .004f);
            }
            m.Block(Stuff.Soot, place, new(s * .92f, s * .92f, s * .92f), Tone(0x20201f));
        }
    }
}
