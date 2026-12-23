using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;
using static MantisProject.Room;

namespace MantisProject;

/// <summary>The workshop itself: its walls, the bench, the furniture and everything that only stands there.</summary>
internal static class Interior
{
    private const float Quarter = PI / 2;
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static readonly Vector3 Chalk = new(.98f, .94f, .86f), Oak = Carpenter.Tone(0xd2b999), Dark = Carpenter.Tone(0xa48c72), Pine = Carpenter.Tone(0xf0ddbd);

    /// <summary>Where the drum of the music box turns.</summary>
    public static readonly Matrix4x4 Drum = CreateRotationY(Quarter) * CreateTranslation(MusicBox + new Vector3(-.02f, .062f, 0));

    public static void Build(Carpenter m)
    {
        Shell(m);
        Bench(m);
        Door(m);
        Box(m);
        Clutter(m);
    }

    /// <summary>A wall in half-meter panels, darker toward the floor and the ceiling.</summary>
    private static void Wall(Carpenter m, Vector3 from, Vector3 along, Vector3 up, float width, float height, Vector3 normal, Stuff stuff = Stuff.Brick)
    {
        int nu = Math.Max(1, (int)Round(width / .5f)), nv = Math.Max(1, (int)Round(height / .4f));
        Vertex At(int i, int j)
        {
            var p = from + along * (width * i / nu) + up * (height * j / nv);
            float shade = 1 - .12f * Exp(-(Top - p.Y) / .3f) + .05f * Sin(p.X * 2.3f + p.Z * 1.7f + p.Y * 1.1f);
            var tint = Vector3.Lerp(new Vector3(.62f, .53f, .42f), Chalk, Math.Clamp(shade, 0, 1.1f));
            return new(p, normal, new(tint, 1), default);
        }
        for (int i = 0; i < nu; i++)
        for (int j = 0; j < nv; j++) m.Quad(stuff, At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
    }

    private static void Shell(Carpenter m)
    {
        const float outer = North - Thick;
        // Boards of different widths, nailed down in two or three lengths, over the dark.
        m.Quad(Stuff.Cord, new(West - .1f, -.024f, North - .1f), new(East + .1f, -.024f, North - .1f), new(East + .1f, -.024f, South + .1f), new(West - .1f, -.024f, South + .1f), Y, new(.02f, .017f, .014f));
        for (float x = West; x < East - .01f;)
        {
            float wide = East - x < .3f ? East - x : m.Range(.13f, .2f), joint = North + m.Range(.9f, 2.4f);
            while (x + wide > West && joint < South + 2)
            {
                float from = joint - 2.3f < North ? North : joint - 2.3f, to = MathF.Min(joint, South);
                if (to - from > .02f)
                {
                    float sag = m.Range(.0003f, .0022f);
                    var tone = Oak * m.Range(.62f, .95f) * Vector3.Lerp(Vector3.One, new(1.06f, .97f, .86f), m.Range(0, 1));
                    m.Box(Stuff.Floor, new(x + .0014f, -.022f, from + .001f), new(x + wide - .0014f, -sag, to - .001f), tone, .003f);
                    foreach (float z in (ReadOnlySpan<float>)[from + .03f, (from + to) / 2, to - .03f])
                    foreach (float side in (ReadOnlySpan<float>)[.026f, wide - .026f])
                        m.Disc(Stuff.Iron, new(x + side + m.Range(-.004f, .004f), .0004f - sag, z + m.Range(-.008f, .008f)), m.Range(.0032f, .0045f), 7, Carpenter.Tone(0x3c3631));
                }
                joint += 2.3f;
            }
            x += wide;
        }
        Wall(m, new(West, -.03f, South), -Z, Y, South - North, Top + .03f, X);
        Wall(m, new(East, -.03f, North), Z, Y, South - North, Top + .03f, -X);
        Wall(m, new(East, -.03f, South), -X, Y, East - West, Top + .03f, -Z);
        // The north wall inside and out, its reveals and the threshold.
        foreach (float z in (ReadOnlySpan<float>)[North, outer])
        {
            var (n, stuff) = z == North ? (Z, Stuff.Brick) : (-Z, Stuff.Yard);
            float low = z == North ? -.03f : Ground, west = z == North ? West : West - Thick, east = z == North ? East : East + Thick, top = z == North ? Top : Top + .45f;
            Wall(m, new(west, low, z), X, Y, OpenWest - west, top - low, n, stuff);
            Wall(m, new(OpenEast, low, z), X, Y, east - OpenEast, top - low, n, stuff);
            Wall(m, new(OpenWest, Lintel, z), X, Y, OpenEast - OpenWest, top - Lintel, n, stuff);
        }
        Wall(m, new(OpenWest, 0, North), -Z, Y, Thick, Lintel, X);
        Wall(m, new(OpenEast, 0, North), -Z, Y, Thick, Lintel, -X);
        m.Box(Stuff.Timber, new(OpenWest - .12f, Lintel - .02f, North - .22f), new(OpenEast + .12f, Lintel + .16f, North + .05f), Dark, .012f);
        m.Box(Stuff.Timber, new(OpenWest - .1f, 0, North - .02f), new(OpenWest, Lintel, North + .045f), Dark, .01f);
        m.Box(Stuff.Timber, new(OpenEast, 0, North - .02f), new(OpenEast + .1f, Lintel, North + .045f), Dark, .01f);
        m.Box(Stuff.Timber, new(OpenWest, -.08f, North - Thick - .04f), new(OpenEast, .028f, North + .03f), Oak * .8f, .01f);
        // A roof that lets no light in, boards under it and four beams.
        m.Box(Stuff.Timber, new(West - Thick - .3f, Top + .3f, outer - .45f), new(East + Thick + .3f, Top + .45f, South + Thick + .3f), Dark, 0);
        for (int i = 0; i < 24; i++)
        {
            float z0 = North - .02f + i * (South - North + .04f) / 24;
            m.Box(Stuff.Timber, new(West - .02f, Top, z0), new(East + .02f, Top + .03f, z0 + .205f), Oak * m.Range(.5f, .85f), .006f);
        }
        foreach (float x in (ReadOnlySpan<float>)[-2.3f, -.75f, .8f, 2.35f]) m.Box(Stuff.Timber, new(x - .07f, Top - .17f, North), new(x + .07f, Top, South), Dark, .02f);
        // The outside of the other walls keeps the sun out.
        m.Box(Stuff.Yard, new(West - Thick, Ground, outer + .01f), new(West - .02f, Top + .3f, South + Thick), Chalk);
        m.Box(Stuff.Yard, new(East + .02f, Ground, outer + .01f), new(East + Thick, Top + .3f, South + Thick), Chalk);
        m.Box(Stuff.Yard, new(West, Ground, South + .02f), new(East, Top + .3f, South + Thick), Chalk);
        // Skirting.
        foreach (var (a, b) in (ReadOnlySpan<(Vector3, Vector3)>)[(new(West, 0, North), new(West + .02f, .13f, South)), (new(East - .02f, 0, North), new(East, .13f, South)),
            (new(West, 0, South - .02f), new(Room.Door.X - .5f, .13f, South)), (new(Room.Door.X + .5f, 0, South - .02f), new(East, .13f, South)),
            (new(West, 0, North), new(OpenWest - .1f, .13f, North + .02f)), (new(OpenEast + .1f, 0, North), new(East, .13f, North + .02f))])
            m.Box(Stuff.Timber, a, b, Dark, .004f);
        // The hook of the lamp.
        m.Turn(Stuff.Iron, Hook with { Y = Top - .19f }, 12, Carpenter.Tone(0x4a4642), false, (.004f, 0), (.02f, .004f), (.022f, .018f), (.004f, .021f));
    }

    private static void Bench(Carpenter m)
    {
        // Three thick planks on two trestles, a shelf beneath and a rail for the tools behind it.
        float depth = (BenchEast - West) / 3;
        for (int i = 0; i < 3; i++)
            m.Box(Stuff.Bench, new(West + i * depth + .002f, BenchTop - .085f, BenchNorth), new(West + (i + 1) * depth - .002f, BenchTop, BenchSouth), Pine * new Vector3(1, .93f, .84f) * m.Range(.4f, .52f), .006f);
        foreach (float z in (ReadOnlySpan<float>)[BenchNorth + .14f, (BenchNorth + BenchSouth) / 2, BenchSouth - .14f])
        {
            foreach (float x in (ReadOnlySpan<float>)[West + .09f, BenchEast - .12f]) m.Box(Stuff.Timber, new(x - .045f, 0, z - .045f), new(x + .045f, BenchTop - .085f, z + .045f), Oak * .85f, .006f);
            m.Box(Stuff.Timber, new(West + .09f, BenchTop - .2f, z - .02f), new(BenchEast - .12f, BenchTop - .085f, z + .02f), Oak * .75f, .004f);
        }
        m.Box(Stuff.Timber, new(BenchEast - .1f, BenchTop - .21f, BenchNorth + .05f), new(BenchEast - .07f, BenchTop - .087f, BenchSouth - .05f), Oak * .8f, .004f);
        for (int i = 0; i < 5; i++) m.Box(Stuff.Timber, new(West + .06f + i * .15f, .17f, BenchNorth + .1f), new(West + .2f + i * .15f, .2f, BenchSouth - .1f), Oak * m.Range(.6f, .8f), .003f);
        // The tool board, with a peg for everything that hangs on it.
        for (int i = 0; i < 6; i++) m.Box(Stuff.Timber, new(West, 1.22f + i * .145f, -1.2f), new(West + .022f, 1.361f + i * .145f, .72f), Oak * m.Range(.62f, .8f), .003f);
        void Peg(float y, float z) => m.Beam(Stuff.Timber, new(West + .02f, y, z), new(West + .1f, y + .018f, z), .014f, .014f, Pine * .8f, .004f, Z);
        foreach (var (y, z) in (ReadOnlySpan<(float, float)>)[(1.742f, -.228f), (1.742f, -.172f), (1.76f, .032f), (1.76f, .088f), (1.86f, -.565f), (1.9f, .335f), (1.9f, .425f), (1.735f, -.9f), (1.735f, -.82f)]) Peg(y, z);
        // A shelf above it.
        m.Box(Stuff.Timber, new(West, 2.16f, -1.45f), new(West + .24f, 2.19f, .9f), Oak * .8f, .004f);
        foreach (float z in (ReadOnlySpan<float>)[-1.2f, -.28f, .65f]) m.Beam(Stuff.Iron, new(West + .01f, 1.98f, z), new(West + .2f, 2.155f, z), .012f, .02f, Carpenter.Tone(0x3a3836), 0, Z);
    }

    private static void Door(Carpenter m)
    {
        var at = Room.Door with { Y = 0 };
        for (int i = 0; i < 5; i++) m.Box(Stuff.Painted, at + new Vector3(-.42f + i * .168f, .02f, -.04f), at + new Vector3(-.255f + i * .168f, 2.02f, .01f), Oak * m.Range(.85f, 1), .004f);
        foreach (float x in (ReadOnlySpan<float>)[-.5f, .42f]) m.Box(Stuff.Timber, at + new Vector3(x, 0, -.06f), at + new Vector3(x + .08f, 2.12f, .01f), Dark, .008f);
        m.Box(Stuff.Timber, at + new Vector3(-.5f, 2.04f, -.062f), at + new Vector3(.5f, 2.14f, .01f), Dark, .008f);
        foreach (float y in (ReadOnlySpan<float>)[.3f, 1.7f])
        {
            m.Box(Stuff.Painted, at + new Vector3(-.41f, y, -.062f), at + new Vector3(.41f, y + .12f, -.04f), Oak * .8f, .004f);
            m.Box(Stuff.Iron, at + new Vector3(.02f, y + .04f, -.068f), at + new Vector3(.42f, y + .08f, -.062f), Carpenter.Tone(0x3a3836), .001f);
            for (int i = 0; i < 4; i++) m.Turn(Stuff.Iron, at + new Vector3(.07f + i * .1f, y + .06f, -.0685f), 8, Carpenter.Tone(0x4a4642), false, (.0062f, -.002f), (.0062f, .002f));
        }
        m.Box(Stuff.Iron, at + new Vector3(-.39f, .96f, -.05f), at + new Vector3(-.33f, 1.14f, -.043f), Carpenter.Tone(0x4a4642), .001f);
        m.Beam(Stuff.Brass, at + new Vector3(-.36f, 1.06f, -.045f), at + new Vector3(-.36f, 1.06f, -.095f), .014f, .014f, Carpenter.Tone(0xc79a4b));
        m.Beam(Stuff.Brass, at + new Vector3(-.367f, 1.06f, -.095f), at + new Vector3(-.25f, 1.055f, -.09f), .014f, .018f, Carpenter.Tone(0xc79a4b), .004f);
    }

    /// <summary>A walnut box with its lid open. The drum inside turns while it plays.</summary>
    private static void Box(Carpenter m)
    {
        var walnut = Carpenter.Tone(0x9a6a48);
        void Part(float x0, float y0, float z0, float x1, float y1, float z1, Vector3 color, Stuff stuff = Stuff.Fine) =>
            m.Box(stuff, MusicBox + new Vector3(x0, y0, z0), MusicBox + new Vector3(x1, y1, z1), color, .002f);
        Part(-.085f, 0, -.105f, .085f, .012f, .105f, walnut);
        Part(-.085f, .012f, -.105f, -.075f, .085f, .105f, walnut);
        Part(.075f, .012f, -.105f, .085f, .085f, .105f, walnut);
        Part(-.075f, .012f, -.105f, .075f, .085f, -.095f, walnut);
        Part(-.075f, .012f, .095f, .075f, .085f, .105f, walnut);
        Part(-.072f, .012f, -.093f, .072f, .02f, .093f, Carpenter.Tone(0xb08a45), Stuff.Brass);
        m.Block(Stuff.Fine, CreateTranslation(0, .085f, 0) * CreateRotationZ(-.28f) * CreateTranslation(MusicBox + new Vector3(.092f, .085f, 0)), new(.01f, .17f, .21f), walnut, .003f);
        // The comb and the bearings.
        for (int i = 0; i < 24; i++) Part(.012f, .06f, -.05f + i * .0042f, .055f - .0006f * i, .0615f, -.0468f + i * .0042f, new(.75f, .76f, .78f), Stuff.Iron);
        Part(.045f, .02f, -.054f, .062f, .06f, .054f, Carpenter.Tone(0xb08a45), Stuff.Brass);
        foreach (float z in (ReadOnlySpan<float>)[-.064f, .058f]) Part(-.03f, .02f, z, -.01f, .075f, z + .006f, Carpenter.Tone(0xb08a45), Stuff.Brass);
        // The key on its side.
        m.Beam(Stuff.Brass, MusicBox + new Vector3(-.085f, .045f, .05f), MusicBox + new Vector3(-.11f, .045f, .05f), .006f, .006f, Carpenter.Tone(0xc79a4b));
        m.Beam(Stuff.Brass, MusicBox + new Vector3(-.112f, .045f, .032f), MusicBox + new Vector3(-.112f, .045f, .068f), .014f, .004f, Carpenter.Tone(0xc79a4b), .001f, X);
    }

    /// <summary>The frosted globe of the small lamp over the drawers.</summary>
    public static readonly Vector3 Sconce = new(East - .14f, 1.78f, -.62f);

    private static void Clutter(Carpenter m)
    {
        m.Turn(Stuff.Brass, Sconce - Y * .075f, 20, Carpenter.Tone(0xc79a4b), false, (.012f, -.03f), (.02f, 0), (.045f, .02f), (.04f, .03f));
        m.Beam(Stuff.Brass, Sconce - Y * .1f, Sconce with { X = East } - Y * .1f, .012f, .012f, Carpenter.Tone(0xc79a4b), .002f);
        m.Beam(Stuff.Brass, Sconce - Y * .1f, Sconce - Y * .075f, .012f, .012f, Carpenter.Tone(0xc79a4b));
        m.Beam(Stuff.Brass, Sconce with { X = East - .012f } - Y * .1f, Sconce with { X = East } - Y * .1f, .07f, .07f, Carpenter.Tone(0xc79a4b), .004f);
        // Plans on the wall and on the bench.
        m.Card(Stuff.Paper, new(West + .024f, 1.68f, -1.47f), Z * -.2f, Y * .28f, X, Vector3.One);
        m.Card(Stuff.Paper, new(-.95f, 1.62f, South - .004f), X * -.3f, Y * .4f, -Z, Vector3.One);
        m.Card(Stuff.Paper, new(-2.62f, BenchTop + .002f, -.55f), Vector3.Normalize(new(.12f, 0, -1)) * .2f, Vector3.Normalize(new(-1, 0, -.12f)) * .27f, Y, Vector3.One);
        // Shavings from the plane, most of them under the bench's edge.
        for (int i = 0; i < 90; i++)
        {
            bool top = i < 22;
            float a = m.Range(0, Tau), r = m.Range(0, 1);
            var at = top ? new Vector3(-2.5f + .2f * Cos(a) * r, BenchTop + .001f, -1.05f + .42f * Sin(a) * r) : new Vector3(-1.95f + .55f * Cos(a) * r, .001f, -.85f + .95f * Sin(a) * r);
            m.Shaving(at, m.Range(0, Tau), m.Range(.006f, .021f), m.Range(.012f, .034f), m.Range(.6f, 2.2f), Carpenter.Tone(0xd0b995) * m.Range(.6f, 1));
        }
        // Offcuts on the shelf of the bench, billets against the wall and two pencils.
        for (int i = 0; i < 9; i++)
            m.Block(Stuff.Timber, CreateRotationY(m.Range(-.12f, .12f)) * CreateTranslation(-2.88f + i % 3 * .19f, .2f + .025f + i / 3 * .05f, -.75f), new(.12f, .048f, m.Range(.5f, .85f)), Pine * m.Range(.6f, 1), .003f);
        for (int i = 0; i < 5; i++)
            m.Beam(Stuff.Timber, new(-2.95f + i * .1f, 0, North + .2f + .02f * (i % 2)), new(-2.99f + i * .1f, 1.25f + .22f * (i * 3 % 4), North + .03f), .075f, .03f, Pine * m.Range(.55f, .95f), .003f);
        m.Beam(Stuff.Enamel, new(-2.42f, BenchTop + .004f, -.42f), new(-2.55f, BenchTop + .004f, -.3f), .008f, .008f, Carpenter.Tone(0xb8402c), .002f);
        m.Beam(Stuff.Enamel, new(-2.44f, BenchTop + .004f, -.72f), new(-2.31f, BenchTop + .004f, -.77f), .008f, .008f, Carpenter.Tone(0x2f5c8a), .002f);
        // A try square.
        m.Box(Stuff.Fine, new(-2.95f, BenchTop, -.2f), new(-2.8f, BenchTop + .02f, -.17f), Carpenter.Tone(0x9a6a48), .002f);
        m.Box(Stuff.Iron, new(-2.95f, BenchTop + .008f, -.17f), new(-2.92f, BenchTop + .0105f, .06f), new(.62f, .63f, .65f));
        // Boxes and bundled wood fill the bookcase.
        foreach (var (at, size) in (ReadOnlySpan<(Vector3, Vector3)>)[(new(1.86f, .957f, 2.18f), new(.34f, .16f, .3f)), (new(1.95f, .657f, 2.18f), new(.5f, .2f, .32f)), (new(2.52f, .657f, 2.2f), new(.42f, .13f, .3f)), (new(2.6f, .387f, 2.18f), new(.36f, .19f, .33f))])
            m.Box(Stuff.Timber, at - new Vector3(size.X / 2, 0, size.Z / 2), at + new Vector3(size.X / 2, size.Y, size.Z / 2), Pine * m.Range(.5f, .8f), .006f);
        for (int i = 0; i < 10; i++)
            m.Block(Stuff.Timber, CreateTranslation(1.76f + i % 5 * .1f, .405f + i / 5 * .04f, 2.2f), new(.09f, .036f, .4f), Pine * m.Range(.6f, 1), .003f);
        // Cobwebs hang in the corners under the ceiling and below the beams.
        foreach (var (at, right, down) in (ReadOnlySpan<(Vector3, Vector3, Vector3)>)[
            (new(West, Top, North), Vector3.Normalize(new(1, 0, .9f)), -Y), (new(East, Top, North), Vector3.Normalize(new(-1, 0, 1.2f)), -Y), (new(East, Top, South), Vector3.Normalize(new(-1.1f, 0, -1)), -Y),
            (new(West, Top, South), Vector3.Normalize(new(1, 0, -1.3f)), -Y), (new(-2.23f, Top, North + .01f), Vector3.Normalize(new(1, 0, .7f)), -Y), (new(West + .03f, 2.16f, .9f), Vector3.Normalize(new(.35f, 0, .7f)), -Y)])
        {
            float size = m.Range(.26f, .46f);
            var normal = Vector3.Normalize(Vector3.Cross(right, down));
            m.Card(Stuff.Web, at + (right + down) * size * .5f, right * size * .5f, -down * size * .5f, normal, new(.8f, .78f, .72f));
        }
    }

    /// <summary>One board of the north wall about its middle, its nails, and its plain shape for the live light.</summary>
    public static (Mesh Wood, Mesh Nails, Mesh Plain) Plank(Carpenter m, int i)
    {
        var random = new Random(i + 40);
        m.Block(Stuff.Timber, Identity, new(BoardWidth - .008f, BoardHeight, BoardThick), Oak * (.72f + .26f * random.NextSingle()), .006f);
        foreach (float y in (ReadOnlySpan<float>)[-1.07f, -1.02f, 1.02f, 1.07f])
        foreach (float side in (ReadOnlySpan<float>)[-1, 1])
        {
            float x = (.13f + .06f * random.NextSingle()) * (random.Next(2) * 2 - 1), z = side * (BoardThick / 2 - .0008f);
            // A square head, driven in at an angle.
            m.Block(Stuff.Iron, CreateRotationZ(random.NextSingle()) * CreateRotationX(.1f * random.NextSingle()) * CreateTranslation(x, y, z), new(.011f, .011f, .004f), Carpenter.Tone(0x4a413a), .001f);
        }
        return (m.Single(Stuff.Timber), m.Single(Stuff.Iron), m.Plain().Mesh);
    }

    /// <summary>The scans that never move. A turn of zero faces +Z.</summary>
    private static readonly (string Name, Vector3 At, float Turn, float Scale)[] Places =
    [
        ("vice", new(-2.36f, BenchTop + .086f, .58f), Quarter, 1),
        ("drawers", new(2.72f, 0, (ChestNorth + ChestSouth) / 2), -Quarter, ChestScale),
        ("shelves", new(2.25f, 0, South - .3f), PI, 1),
        ("crate", new(2.65f, 0, .68f), .06f, .95f), ("press", new(2.7f, .325f, .7f), -Quarter - .2f, .8f),
        ("rack", new(East, 1.15f, 1.25f), -Quarter, .8f),
        ("ladder", new(-2.45f, 0, 1.95f), .35f, 1.2f), ("broom", new(-1.55f, .13f, South - .12f), PI, 1),
        ("herb", new(2.62f, ChestTop, -1.12f), .8f, 1), ("pot", new(2.75f, ChestTop, -.14f), 0, .7f),
        ("ukulele", new(2.5f, .1f, South - .27f), PI + .15f, .5f), ("torch", new(2.72f, 1.655f, South - .32f), PI, .95f), ("oilcan", new(2.76f, .787f, South - .36f), 2.6f, .9f),
        ("ukulele", new(-.35f, 1.35f, South - .04f), PI, 1), ("ukulele", new(-1.5f, 1.45f, South - .04f), PI, 1.15f),
        // The bookcase, from the top down.
        ("lantern", new(1.95f, 2.073f, South - .3f), 2.7f, .95f), ("basket", new(2.55f, 2.062f, South - .3f), .2f, 1),
        ("books", new(2.27f, 1.655f, South - .3f), PI, 1), ("gluepot", new(2.1f, 1.262f, South - .32f), .4f, .6f),
        ("can", new(1.76f, 1.262f, South - .34f), 1.1f, 1), ("polish", new(1.9f, 1.262f, South - .29f), 4, 1), ("tin", new(2.33f, 1.262f, South - .32f), 2.8f, 1), ("can", new(2.52f, 1.262f, South - .3f), 5.2f, 1.1f), ("polish", new(2.68f, 1.262f, South - .36f), 2.2f, .9f),
        ("can", new(2.26f, .957f, South - .33f), 3, 1), ("tin", new(2.45f, .957f, South - .3f), .5f, .9f), ("polish", new(2.6f, .957f, South - .35f), 1, 1), ("can", new(2.75f, .957f, South - .31f), 2, .9f),
        // The shelf over the tools.
        ("can", new(West + .1f, 2.19f, -1.31f), 1.5f, 1), ("polish", new(West + .12f, 2.19f, -1.15f), 1.2f, 1), ("tin", new(West + .11f, 2.19f, -.93f), .2f, .95f), ("can", new(West + .12f, 2.19f, -.72f), 2.9f, .9f),
        ("gluepot", new(West + .13f, 2.19f, -.47f), 1, .5f), ("polish", new(West + .1f, 2.19f, -.27f), 2, 1.1f), ("can", new(West + .11f, 2.19f, -.11f), 4.4f, 1.05f), ("tin", new(West + .12f, 2.19f, .12f), 3.3f, 1),
        ("can", new(West + .1f, 2.19f, .37f), .4f, 1), ("can", new(West + .13f, 2.19f, .53f), 5, .85f), ("polish", new(West + .1f, 2.19f, .7f), 1.8f, 1),
        // On the bench and below it.
        ("notebook", new(-2.72f, BenchTop + .002f, -1.62f), .15f, .8f), ("gluepot", new(-2.93f, BenchTop, -.98f), .7f, .5f), ("screwdriver", new(-2.42f, BenchTop + .013f, -.18f), 0, 1), ("screwdrivers", new(-2.98f, BenchTop + .013f, -.5f), .25f, 1),
        ("can", new(-3f, BenchTop, .62f), 2, 1), ("toolbox", new(-2.62f, .2f, .38f), Quarter + .15f, 1), ("basket", new(-2.7f, .2f, -1.32f), Quarter, 1),
        ("hacksaw", new(-.95f, 1.02f, South - .02f), PI, 1),
        // The yard.
        ("fern", new(-2.2f, Ground + .02f, -3.7f), .5f, 1.1f), ("fern", new(3.1f, Ground + .02f, -3.9f), 2.2f, 1.2f), ("fern", new(-3.6f, Ground + .02f, -8.7f), 4, 1.6f), ("fern", new(4.6f, Ground + .02f, -9.2f), 1, 1.7f),
        ("fern", new(-4.9f, Ground + .02f, -5.6f), 3, 1.4f), ("fern", new(5.8f, Ground + .02f, -6.1f), 5, 1.3f),
        ("clay", new(-1.55f, Ground, -3.25f), 0, 1.4f), ("herb", new(-1.55f, Ground + .27f, -3.25f), 2, 1.3f), ("clay", new(-1.95f, Ground, -3.1f), 2, 1.1f), ("herb", new(-1.95f, Ground + .2f, -3.1f), 4, 1),
        ("clay", new(2.45f, Ground, -3.15f), 1, 1.2f), ("watering", new(2.95f, Ground, -3.2f), 2.2f, 1.3f)
    ];

    // The small things on the shelves cast no shadow that anybody sees, and the lamp draws every caster six times.
    public static IEnumerable<string> Names => Places.Select(p => p.Name);

    public static void Place(List<Batch> batches)
    {
        foreach (string name in Names.Distinct())
        {
            var here = Places.Where(p => p.Name == name).Select(p =>
                // A screwdriver lies down.
                new Instance((name == "screwdriver" ? CreateRotationX(Quarter) : Identity) * CreateScale(p.Scale) * CreateRotationY(p.Turn) * CreateTranslation(p.At), Vector4.One)).ToArray();
            foreach (var part in Scenes.Load(name)) batches.Add(new(part, here) { Id = name, Passes = name is "books" or "basket" or "can" or "tin" or "polish" or "notebook" or "screwdrivers" ? RenderPass.Color : RenderPass.Both });
        }
    }
}
