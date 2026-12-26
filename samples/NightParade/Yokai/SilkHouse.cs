using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>
/// The house of <see cref="Silk"/>: long and steep, with a loft for silkworms under the reed. On the left the earth floor with the trays and the stair, behind the torn paper a room with mats, and on the right
/// the room that nobody has seen. X runs along the front, Z toward the road, and Y is 0 on the land under its middle.
/// </summary>
internal static class SilkHouse
{
    private const float Ken = Farmhouse.Ken; public const float X = 3.5f * Ken, Z = 2 * Ken, F = .5f, Lintel = 2.32f, Plate = 2.95f, Loft = 2.90f, Screen = 1.9f, Low = 1.0f;
    private static float Dice(int k) => Maker.Dice(k, 4100);
    private static readonly ThatchRoof Roof = new() { Long = X + 1.15f, Deep = Z + 1.20f, Eave = 2.62f, Ridge = 9.0f, Gable = 5.9f, Top = 5.0f };
    /// <summary>The stair and the hole over it.</summary>
    private const int Steps = 12; private const float Foot = -1.40f, Tread = .25f, StairZ = -2.90f, HoleFrom = -4.40f, HoleTo = -1.50f, HoleZ = -2.10f;

    public static readonly Homestead Home = new()
    {
        House = new("silk-house", (m, fine, inside) => { m.Spare = m.Across = true; Frame(m); Walls(m); Veranda(m, fine); }, 9) { Plain = 24 },
        At = Isle.Of("silk").At + new Vector3(1.5f, 0, -13f), Turn = .06f, Walls = Boxes, Room = new(X, 0, Z), Near = 20
    };
    private static float Land(float x, float z) { var p = Home.On(x, 0, z); return Ground.Height(p.X, p.Z) - Home.On(0, 0, 0).Y; }

    // The rest is in pieces, so that nobody pays for what cannot be seen: the loft from the yard, the yard from the loft, and the rooms while the paper is whole.
    private static readonly House Land_ = new("silk-land", (m, fine, _) => { m.Spare = true; Around(m, fine); }, 9) { Plain = 24 }, Thatch = new("silk-thatch", (m, fine, _) => { m.Spare = m.Across = fine.Spare = fine.Across = true; Roof.Build(m, new() { Coarse = true }, 0); }, 9) { Plain = 24 }, Stalks = new("silk-stalks", (m, _, _) => { m.Spare = m.Across = true; Roof.Build(new() { Coarse = true }, m, 3000); }, 9) { Plain = 11 },
        Eaves = new("silk-eaves", (m, _, _) => { m.Spare = true; Farmhouse.Rafters(m, new() { Coarse = m.Coarse }, Roof, X, Z); }, 9) { Plain = 14 }, Reeds = new("silk-reeds", (m, _, _) => { m.Spare = true; Farmhouse.Rafters(new() { Coarse = m.Coarse }, m, Roof, X, Z); }, 9) { Plain = 14 },
        Boards = new("silk-boards", (m, _, _) => { m.Spare = true; Upper(m, m); }, 9) { Plain = 24 }, Mats = new("silk-mats", (m, _, _) => { m.Spare = m.Across = true; Rooms(m, false); }, 9) { Plain = 24, Casts = 0b0001 }, Worms = new("silk-worms", (m, _, _) => { m.Spare = m.Across = true; Trays(m); }, 6) { Plain = 14, Casts = 0b0001 };
    /// <summary>The rooms since somebody has bought the house.</summary>
    public static readonly House Kept = new("silk-kept", (m, _, _) => { m.Spare = m.Across = true; Rooms(m, true); Lived(m); }, 9) { Plain = 24, Casts = 0b0001 };
    /// <summary>Whether an eye is up in the loft.</summary>
    internal static bool Up(Vector3 eye) { var p = Silk.In(eye); return Silk.Within(p) && p.Y > 2.5f; }
    public static void Draw(Canvas canvas, bool torn, bool owned = false)
    {
        var at = Home.Place; var p = Silk.In(canvas.Eye); bool within = Silk.Within(p), up = Up(canvas.Eye), sees = within || torn || owned || p.Z < -3.4f && Abs(p.X + 5.5f) < 5; Home.House.Draw(canvas, at); if (Vector3.Distance(canvas.Eye, Home.At) > 200) { Thatch.Draw(canvas, at); Land_.Draw(canvas, at); return; }
        // What is not seen still keeps out the sun. The underside of the thatch is seen from the loft, and through the hole in its floor.
        Thatch.Draw(canvas, at); if (!within) Stalks.Draw(canvas, at); Land_.Draw(canvas, at, up ? RenderPass.Shadow : RenderPass.Both); Eaves.Draw(canvas, at, within && !up ? RenderPass.Shadow : RenderPass.Both); Boards.Draw(canvas, at, sees ? RenderPass.Both : RenderPass.Shadow);
        if (up) Reeds.Draw(canvas, at); if (sees && !up) (owned ? Kept : Mats).Draw(canvas, at); if (within && (!up || p.X < 0) || sees && p.Z < 0) Worms.Draw(canvas, at);
    }

    /// <summary>What somebody keeps free: the house, the yard, and the way to the back.</summary>
    public static bool Stands(float x, float z, float round) { if (Abs(x - Home.At.X) > 24 || Abs(z - Home.At.Z) > 24) return false; var p = Silk.In(new(x, 0, z)); return Abs(p.X) < 8.8f + round && p.Z > -6.4f - round && p.Z < 11.4f + round; }
    /// <summary>Where grass may not grow.</summary>
    public static bool Bare(float x, float z) { if (Abs(x - Home.At.X) > 24 || Abs(z - Home.At.Z) > 24) return false; var p = Silk.In(new(x, 0, z)); return Abs(p.X) < 7.9f && p.Z is > -5.3f and < 5.6f || Path(p) < 1.05f || Vector2.Distance(new(p.X, p.Z), Well) < 1.6f; }
    private static float Path(Vector3 p) => p.Z is > 5 and < 12 ? Abs(p.X - .9f - .25f * Sin(p.Z * .9f)) : 9;
    private static readonly Vector2 Well = new(-3.35f, 7.45f);

    // ---------------------------------------------------------------- what cannot be walked through

    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); const float t = .09f;
        // The outer walls. In the back one there is a gap that a thin person gets through.
        Box(-X, -5.95f, -Z - t, -Z + t, -.5f, Plate + 1); Box(-5.05f, X, -Z - t, -Z + t, -.5f, Plate + 1); foreach (int s in (int[])[-1, 1]) Box(s * X - t, s * X + t, -Z, Z, -.5f, Plate + 1);
        Box(-X, -.9f, Z - t, Z + t, -.5f, Plate + 1); Box(2.7f, X, Z - t, Z + t, F, Plate + 1); Box(-.9f, 2.7f, Screen - .02f, Screen + .02f, Lintel, Plate); foreach (float x in (float[])[-.9f, 2.7f]) Box(x - .07f, x + .07f, Screen, Z, F, Plate);
        // The paper on both sides of the middle, and the low rail that stays when it is torn.
        Box(-.9f, 0, Screen - .05f, Screen + .05f, F, Lintel); Box(1.8f, 2.7f, Screen - .05f, Screen + .05f, F, Lintel);
        // Floors, the veranda and the stone before it.
        Box(-.9f, X, -Z, Z, -.4f, F); Box(-.9f, X + .1f, Z, Z + .92f, .1f, F - .02f); Box(.25f, 1.55f, 4.50f, 5.32f, -.3f, .27f);
        Box(-1.58f, -.9f, -1.03f, -.07f, -.2f, .23f);
        // Her room, and the wall between the mats and the earth floor.
        Box(2.7f - .05f, 2.7f + .05f, -Z, .11f, F, Plate); Box(2.7f - .05f, 2.7f + .05f, 1.01f, Screen, F, Plate); Box(2.7f - .05f, 2.7f + .05f, .11f, 1.01f, Lintel, Plate); Box(1.36f, 1.84f, -3.5f, -2.7f, F, F + .86f); Box(-3.42f, -2.58f, -.28f, .72f, 0, .62f); // One of the four sheets is a door, see CountToTen.Shut. A chest and a stove.
        Box(-.9f - .06f, -.9f + .06f, .9f, Z, F, Plate); Box(-.9f - .06f, -.9f + .06f, -Z, -2.2f, F, Plate);
        // The stair, and the boards of the loft round the hole.
        for (int i = 0; i < Steps * 2; i++) Box(Foot - (i + 1) * Tread / 2, Foot - i * Tread / 2, StairZ - .46f, StairZ + .46f, 0, (i + 1) * Loft / Steps / 2); // Half steps, since a body stands on two of them.
        const float low = Loft - .2f; Box(-X, X, HoleZ, Z, low, Loft); Box(HoleTo, X, -Z, HoleZ, low, Loft); Box(-X, HoleFrom + .02f, -Z, HoleZ, low, Loft);
        Box(HoleFrom, HoleTo + .05f, HoleZ - .03f, HoleZ + .03f, Loft, Loft + .8f); Box(HoleTo, HoleTo + .06f, -Z, HoleZ, Loft, Loft + .8f);
        // Nobody walks where the roof comes down to the floor.
        foreach (int s in (int[])[-1, 1]) { Box(-X, X, s * 3.35f - .25f, s * 3.35f + .25f, Loft, Loft + 1.5f); Box(s * 5.95f - .3f, s * 5.95f + .3f, -Z, Z, Loft, Loft + 1.5f); }
        // Shelves with trays, the kerb of the well, racks and the fence.
        Box(-X, -5.55f, -1.5f, 2.9f, 0, 2.1f); Box(-4.72f, -1.6f, 2.75f, Z, 0, 2.1f); plan.Post(Silk.Yard(Well.X, Well.Y), .62f, .62f);
        foreach (var (a, b, z) in Racks) for (float x = a; x <= b + .01f; x += (b - a)) plan.Post(Silk.Yard(x, z), .12f, 1.8f);
        foreach (var (a, b) in Fences) { float l = b - a; Home.Solid(plan, (a + b) / 2, FenceZ, l, .16f, Land((a + b) / 2, FenceZ) - .3f, Land((a + b) / 2, FenceZ) + .85f); }
    }
    private static readonly (float A, float B, float Z)[] Racks = [(4.35f, 7.45f, 6.55f), (3.75f, 7.05f, 8.55f), (-8.1f, -5.0f, 6.30f)];
    private const float FenceZ = 10.75f; private static readonly (float A, float B)[] Fences = [(-8.6f, -.55f), (2.35f, 8.6f)];
    /// <summary>Skeins that somebody can look at from close by.</summary>
    public static readonly Vector3[] Looks_ = [new(4.95f, 1.25f, 6.45f), new(6.3f, 1.25f, 6.45f), new(4.4f, 1.25f, 8.45f), new(5.7f, 1.25f, 8.45f), new(-7.2f, 1.25f, 6.2f), new(-5.8f, 1.25f, 6.2f)];

    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.10f, .07f, .05f), clay = new(.22f, .17f, .12f), mats = new(.34f, .28f, .15f), earth = new(.12f, .10f, .08f), straw = new(.06f, .045f, .03f), paper = new(.62f, .55f, .43f); const float t = .06f;
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-20, 20, -.6f, 0, -20, 20, earth); yield return Box(-.9f, X, F - .1f, F, -Z, Z, mats); yield return Box(-X, X, 0, Plate, -Z - t, -Z + t, clay); foreach (int s in (int[])[-1, 1]) yield return Box(s * X - t, s * X + t, 0, Plate, -Z, Z, clay);
        yield return Box(-X, -.9f, 0, Plate, Z - t, Z + t, clay); yield return Box(2.7f, X, F, Plate, Z - t, Z + t, paper); yield return Box(-.9f, 0, F, Lintel, Screen - t, Screen + t, paper); yield return Box(1.8f, 2.7f, F, Lintel, Screen - t, Screen + t, paper); yield return Box(-.9f, 2.7f, Lintel, Plate, Screen - t, Screen + t, clay);
        yield return Box(2.7f - t, 2.7f + t, F, Plate, -Z, Screen, paper); yield return Box(-X, X, Loft - .1f, Loft, HoleZ, Z, wood); yield return Box(HoleTo, X, Loft - .1f, Loft, -Z, HoleZ, wood);
        float rise = Roof.Ridge - Roof.Eave, run = Roof.Deep, slope = Sqrt(rise * rise + run * run), pitch = Atan2(rise, run); foreach (int s in (int[])[-1, 1]) yield return (new(0, (Roof.Ridge + Roof.Eave) / 2 - .1f, s * run / 2), new(Roof.Long * 2 - 1.5f, .3f, slope), s * pitch, straw);
    }

    // ---------------------------------------------------------------- the house

    private static readonly Look Beam = new("smoked", new Wear(.35f, .5f) { Uneven = .8f, Tint = new(1.35f, 1.15f, 1.0f, 1) }), Board = new("cedar", new Wear(.55f, .5f, .22f) { Uneven = .95f, Tint = new(.62f, .56f, .50f, 1) }), Deck = new("floor", new Wear(.25f, .5f) { Uneven = .7f, Tint = new(.95f, .80f, .66f, 1) });
    /// <summary>Raw silk: a little yellow in the folds, and light goes into it.</summary>
    public static readonly Look Raw = new("canvas", new Wear(.05f, 0) { Uneven = .35f, Relief = .35f, Both = true, Tint = new(1.02f, .98f, .88f, .3f), Thin = new(.42f, .38f, .30f) }, .22f), Strand = new("canvas", new Wear(0, 0) { Relief = .2f, Tint = new(1.08f, 1.04f, .95f, .1f) }, .3f), Hair = new("lacquer", new Wear(0, 0) { Tint = new(.012f, .010f, .010f, 0) }), Husk = new("canvas", new Wear(.35f, 0) { Uneven = .8f, Relief = .8f, Both = true, Tint = new(.62f, .56f, .45f, .5f), Thin = new(.30f, .25f, .18f) }, .3f),
        Leaf = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.055f, .105f, .028f, .1f), Thin = new(.10f, .20f, .03f) }), Worm = new("washi", new Wear(0, 0) { Tint = new(.86f, .84f, .74f, .1f) });

    private static void Around(Maker m, Maker fine)
    {
        // Beaten earth in the yard, that sinks into the grass where nobody walks.
        m.Sheet(Looks.Loam, (u, v) =>
        {
            float x = (u * 2 - 1) * 8.6f, z = -6.0f + v * 17.9f, house = Max(Abs(x) - 7.3f, Max(-z - 4.9f, z - 5.3f)), way = Path(new(x, 0, z)) - .85f, well = Vector2.Distance(new(x, z), Well) - 1.35f, off = Min(house, Min(way, well)) + .30f * Maker.Wave(x * .8f, z * .8f, 4101) + .10f * Maker.Wave(x * 3, z * 3, 4102); if (z > 11.2f) off += (z - 11.2f) * 1.4f;
            return new(x, Land(x, z) + .055f - .20f * Smooth(-.1f, .5f, off) + .012f * Maker.Wave(x * 1.5f, z * 1.5f, 4103) + .006f * Maker.Wave(x * 5, z * 5, 4104), z);
        }, 46, 48, Vector3.UnitY, (u, v) => default, (u, v) => { float x = Abs(u * 2 - 1) * 8.6f, z = -6 + v * 17.9f; bool dry = x < Roof.Long - .15f && Abs(z) < Roof.Deep - .15f; return dry ? new(1.12f, 1.05f, .96f, 1) : new(.72f, .66f, .58f, .7f); });
        for (int i = 0; i < 9; i++) { float z = 5.95f + i * .62f, x = .9f + .25f * Sin(z * .9f) + .16f * (Dice(i) - .5f); m.Slab(Looks.Granite, new(x, Land(x, z) + .03f, z), new(.74f + .2f * Dice(i + 20), .16f, .46f + .1f * Dice(i + 40)), .3f * (Dice(i + 60) - .5f), new Vector3(.85f + .25f * Dice(i + 80)), 4, null, 20); }
        // A fence of brushwood, tied twice, with a gap where the path comes in.
        foreach (var (a, b) in Fences)
        {
            int n = (int)((b - a) / .062f); for (int i = 0; i < n; i++) { float x = a + (i + .5f) * .062f, g = Land(x, FenceZ), h = .78f + .20f * Dice(i + 300) + .06f * Sin(x * 2); var p = new Vector3(x + .02f * (Dice(i + 500) - .5f), g - .05f, FenceZ + .035f * (Dice(i + 700) - .5f)); m.Tube(Looks.Cane, [p, p + new Vector3(.03f * (Dice(i + 900) - .5f), h * .55f, .02f * (Dice(i + 950) - .5f)), p + new Vector3(.07f * (Dice(i + 1100) - .5f), h, .05f * (Dice(i + 1300) - .5f))], t => .011f - .005f * t, new Vector3(.75f, .66f, .56f) * (.6f + .6f * Dice(i + 1500)), 4); }
            for (float x = a; x <= b + .1f; x += (b - a) / 4) { float g = Land(x, FenceZ); m.Log(Board, new(x, g - .2f, FenceZ), new(x, g + .92f, FenceZ), .042f, .036f, default, null, .06f, 8); }
            foreach (float up in (float[])[.28f, .66f]) foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Bamboo, new(a - .05f, Land(a, FenceZ) + up, FenceZ + s * .035f), new(b + .05f, Land(b, FenceZ) + up, FenceZ + s * .035f), .013f, new(.6f, .52f, .42f), 6);
        }
        foreach (float x in (float[])[-.55f, 2.35f]) { float g = Land(x, FenceZ); m.Log(Board, new(x, g - .3f, FenceZ), new(x, g + 1.55f, FenceZ), .075f, .066f, new(.02f, 0, 0), null, .06f, 12); }
    }
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    private static void Frame(Maker m)
    {
        for (float x = -X; x <= X + .1f; x += Ken) foreach (int z in (int[])[-1, 1]) if (z < 0 || Abs(x - .9f) > .1f) Post(m, x, z * Z); for (float z = -Z + Ken; z < Z - .1f; z += Ken) foreach (int x in (int[])[-1, 1]) Post(m, x * X, z);
        foreach (int z in (int[])[-1, 1]) m.Timber(Beam, new(-X - .28f, Plate + .02f, z * Z), new(X + .28f, Plate + .03f, z * Z), .19f, .24f, Vector3.UnitZ, null, .008f); foreach (int x in (int[])[-1, 1]) m.Timber(Beam, new(x * X, Plate - .19f, -Z - .3f), new(x * X, Plate - .18f, Z + .3f), .18f, .24f, Vector3.UnitX, null, .008f);
        m.Timber(Looks.Damp, new(-X - .16f, .20f, -Z), new(-6.0f, .20f, -Z), .17f, .16f, Vector3.UnitZ, null, .004f); m.Timber(Looks.Damp, new(-5.0f, .20f, -Z), new(X + .16f, .20f, -Z), .17f, .16f, Vector3.UnitZ, null, .004f); m.Timber(Looks.Damp, new(-X - .16f, .20f, Z), new(-.8f, .20f, Z), .17f, .16f, Vector3.UnitZ, null, .004f); foreach (int x in (int[])[-1, 1]) m.Timber(Looks.Damp, new(x * X, .21f, -Z - .14f), new(x * X, .21f, Z + .14f), .17f, .16f, Vector3.UnitX, null, .004f);
        // One trunk over the whole front, which goes its own way. It is the largest thing under the eaves.
        m.Log(Looks.Pillar, new(-X - .75f, Plate - .28f, Z + .16f), new(X + .85f, Plate - .20f, Z + .16f), .24f, .15f, new(0, .16f, .03f), new(.60f, .53f, .48f), .10f, 11);
        // Two posts as thick as a man, from the earth to the ridge.
        foreach (float x in (float[])[-.9f, 2.7f]) { m.Log(Beam, new(x, 0, -.35f), new(x, 8.4f, 0), .23f, .13f, new(-.26f, 0, .10f), null, .09f, 11); m.Timber(Beam, new(x, Plate - .14f, -Z), new(x, Plate - .13f, Z), .20f, .26f, Vector3.UnitX, null, .010f, new(0, .05f, 0)); }
    }
    private static void Post(Maker m, float x, float z) { int k = (int)(x * 10 + z * 37) + 1500; float r = .125f + .045f * Dice(k); // A trunk as it grew, on a stone of its own.
        m.Stone(Looks.Field, new(x, .04f, z), new Vector3(.72f, .46f, .66f) * (.8f + .4f * Dice(k + 1)), x + z, .7f, null, 12); m.Log(Looks.Pillar, new(x, .16f, z), new(x, Plate + .1f, z), r * 1.1f, r * .75f, new(.12f * (Dice(k + 2) - .5f), 0, Sign(z) * .05f), new Vector3(.62f, .55f, .50f) * (.8f + .35f * Dice(k + 3)), .09f, 9); }

    private static void Wall(Maker m, Farmhouse.Bay b, float low = .28f, bool inside = true) { Farmhouse.Fill(m, b, Max(low, 1.02f), Plate - .10f, false, true, inside); if (low > 1) return; if (inside) m.Flat(Looks.Sooty, b.On(.05f, .28f, -.028f), b.Along * (Ken - .1f), new(0, .76f, 0), -b.Out, null, 4, 3, .006f); Farmhouse.Boarding(m, b, 1.05f, Board); }
    private static void Over(Maker m, Farmhouse.Bay b) { m.Timber(Beam, b.On(-.02f, Lintel + .03f), b.On(Ken + .02f, Lintel + .03f), .15f, .12f, b.Out, null, .003f); Farmhouse.Fill(m, b, Lintel + .09f, Plate - .1f, false, false); }
    private static Farmhouse.Bay Alcove => new(new(-.9f, 0, Screen), Vector3.UnitX, Vector3.UnitZ);
    private static Farmhouse.Bay Her => new(new(2.7f, 0, -1.7f), Vector3.UnitZ, -Vector3.UnitX);

    private static void Walls(Maker m)
    {
        // The front from the left: a barred window, the door that nobody opens, a wall, the open place where she reels, and paper.
        var window = Farmhouse.Front(-X); Farmhouse.Boarding(m, window, 1.05f, Board); Farmhouse.Fill(m, window, 2.10f, Plate - .1f, false, false); m.Flat(Looks.Sooty, window.On(.05f, .28f, -.028f), window.Along * (Ken - .1f), new(0, .84f, 0), -window.Out, null, 4, 3, .006f); foreach (float y in (float[])[1.12f, 2.08f]) m.Timber(Looks.Cedar, window.On(.05f, y, .01f), window.On(Ken - .05f, y, .01f), .075f, .14f, Vector3.UnitY, new(.7f, .64f, .58f), .003f); for (float x = .135f; x < Ken - .1f; x += .098f) m.Timber(Looks.Cedar, window.On(x, 1.12f, .03f), window.On(x, 2.08f, .03f), .034f, .034f, window.Along + window.Out, new(.7f, .64f, .58f), .002f);
        Farmhouse.Paper(m, window, .07f, 1.16f, Ken / 2 - .05f, .88f, -.045f, 2, 3, 0, 5); Farmhouse.Paper(m, window, .88f, 1.16f, Ken / 2 - .05f, .88f, -.045f, 2, 3, 0, 9);
        var door = Farmhouse.Front(-X + Ken); Over(m, door); for (int i = 0; i < 7; i++) m.Timber(Looks.Cedar, door.On(.15f + i * .25f, .26f, .01f), door.On(.15f + i * .25f, Lintel - .02f, .01f), .245f, .03f, door.Along, new Vector3(.64f, .56f, .48f) * (.85f + .3f * Dice(i + 1700)), .002f); foreach (float y in (float[])[.45f, 1.25f, 2.05f]) m.Timber(Looks.Cedar, door.On(.05f, y, .042f), door.On(Ken - .05f, y, .042f), .09f, .036f, Vector3.UnitY, new(.55f, .48f, .42f), .002f);
        Wall(m, Farmhouse.Front(-X + 2 * Ken)); for (int i = 5; i < 7; i++) Over(m, Farmhouse.Front(-X + i * Ken)); for (int i = 0; i < 2; i++) Over(m, new(new(-.9f + i * Ken, 0, Z), Vector3.UnitX, Vector3.UnitZ));
        for (int i = 0; i < 4; i++) Farmhouse.Paper(m, Farmhouse.Front(2.7f), .08f + i * .867f, F + .035f, .90f, Lintel - F - .075f, i % 2 == 0 ? .03f : -.01f, 2, 4, .34f, i * 7 + 130); m.Timber(Looks.Floor, new(2.75f, F - .02f, Z), new(X - .05f, F - .02f, Z), .17f, .11f, Vector3.UnitZ, null, .001f);
        // The back, with a gap in it beside the trays.
        for (int i = 0; i < 6; i++) Wall(m, Farmhouse.Back(X - i * Ken)); var gap = Farmhouse.Back(X - 6 * Ken); Over(m, gap); m.Timber(Looks.Cedar, gap.On(.55f, .1f), gap.On(.55f, Lintel, 0), .09f, .10f, gap.Along, new(.6f, .54f, .48f), .003f); for (int i = 0; i < 5; i++) m.Timber(Board, gap.On(-.22f + i * .19f, .14f, .09f), gap.On(-.22f + i * .19f, Lintel - .04f, .09f), .186f, .024f, gap.Along, null, .002f); foreach (float y in (float[])[.4f, 2.0f]) m.Timber(Board, gap.On(-.32f, y, .115f), gap.On(.62f, y, .115f), .08f, .03f, Vector3.UnitY, null, .002f); m.Flat(Board, gap.On(1.42f, .1f), gap.Along * .34f, new(0, Lintel - .1f, 0), gap.Out, new(.7f), 2, 6);
        for (int i = 0; i < 4; i++) { Wall(m, Farmhouse.Left(-Z + i * Ken)); Wall(m, Farmhouse.Right(Z - i * Ken)); }
        // The place where she sits: loam at both sides, and the paper at its back.
        foreach (int s in (int[])[0, 1]) { float x = s == 0 ? -.9f : 2.7f; m.Flat(Looks.Room, new(x + (s == 0 ? .05f : -.05f), F, Screen), new(0, 0, Z - Screen), new(0, Plate - F, 0), new(s == 0 ? 1 : -1, 0, 0), null, 6, 8, .004f); m.Flat(Looks.Room, new(x - (s == 0 ? .05f : -.05f), 0, Screen - 1), new(0, 0, Z - Screen + 1), new(0, Plate, 0), new(s == 0 ? -1 : 1, 0, 0), null, 6, 8, .004f); }
        for (int i = 0; i < 2; i++) { var b = new Farmhouse.Bay(new(-.9f + i * Ken, 0, Screen), Vector3.UnitX, Vector3.UnitZ); m.Timber(Beam, b.On(0, Lintel + .02f), b.On(Ken, Lintel + .02f), .11f, .10f, b.Out, null, .002f); m.Flat(Looks.Room, b.On(0, Lintel + .07f, .03f), b.Along * Ken, new(0, Plate - Lintel - .07f, 0), b.Out, null, 4, 3, .004f); m.Flat(Looks.Room, b.On(0, Lintel + .07f, -.03f), b.Along * Ken, new(0, Plate - Lintel - .07f, 0), -b.Out, null, 4, 3, .004f); }
        foreach (float x in (float[])[0, 2.7f]) Farmhouse.Paper(m, Alcove, x + .01f, F + .02f, .88f, Lintel - F - .06f, 0, 2, 4, .34f, (int)(x * 10) + 200); m.Timber(Deck, new(-.9f, F - .01f, Screen), new(2.7f, F - .01f, Screen), .12f, .05f, Vector3.UnitZ, null, .001f);
    }

    private static void Veranda(Maker m, Maker fine)
    {
        for (int i = 0; i < 5; i++) for (int part = 0; part < 2; part++) { float cut = i % 2 == 0 ? 2.2f : 3.1f, a = part == 0 ? -1.0f : cut + .002f, b = part == 0 ? cut - .002f : X + .12f, z = Z + .10f + i * .185f; m.Timber(Deck, new(a, F - .035f - .003f * i, z), new(b, F - .035f - .003f * i, z), .181f, .036f, Vector3.UnitZ, i < 3 ? new(1.02f, 1.08f, 1.0f) : new(.92f, .86f, .8f), .0016f); }
        for (int i = 0; i < 9; i++) m.Timber(Deck, new(-.85f, F - .03f, Screen + .14f + i * .186f), new(2.65f, F - .03f, Screen + .14f + i * .186f), .182f, .036f, Vector3.UnitZ, new Vector3(.94f, 1.0f, .93f) * (.85f + .25f * Dice(i + 1800)), .0014f);
        m.Timber(Looks.Damp, new(-1.0f, F - .115f, Z + .86f), new(X + .12f, F - .115f, Z + .86f), .10f, .12f, Vector3.UnitZ, null, .004f); for (int i = 0; i < 5; i++) { float x = -.88f + i * 1.8f; m.Stone(Looks.Field, new(x, .04f, Z + .86f), new(.34f, .20f, .30f), i, .6f, null, 12); m.Timber(Looks.Damp, new(x, .10f, Z + .86f), new(x, F - .17f, Z + .86f), .10f, .10f, null, null, .004f); }
        m.Slab(Looks.Granite, new(.9f, .08f, 5.02f), new(1.34f, .38f, .62f), .02f, new(1.05f, 1.02f, .98f)); foreach (float x in (float[])[-1.0f, 2.75f, X + .06f]) { float top = Roof.Under(0, Z + .86f) - .16f; m.Stone(Looks.Field, new(x, .04f, Z + .95f), new(.34f, .22f, .34f), x, .6f, null, 12); m.Log(Looks.Cedar, new(x, .12f, Z + .95f), new(x, top, Z + .93f), .066f, .055f, new(.02f, 0, 0), new(.68f, .62f, .56f), .05f); }
        m.Log(Looks.Cedar, new(-1.4f, Roof.Under(0, Z + .93f) - .11f, Z + .93f), new(X + .5f, Roof.Under(0, Z + .93f) - .11f, Z + .93f), .064f, .056f, default, new(.66f, .6f, .54f), .04f);
        _ = fine;
    }

    /// <summary>The boards of the loft, seen from below and from above, and the stair.</summary>
    private static void Upper(Maker m, Maker inside)
    {
        for (float x = -X + .45f; x < X; x += .9f) { bool hole = x is > HoleFrom and < HoleTo; inside.Log(Beam, new(x, Loft - .16f, hole ? HoleZ : -Z), new(x, Loft - .16f, Z), .075f, .068f, default, null, .05f, 9); }
        int n = 0; for (float z = -Z + .11f; z < Z; z += .222f, n++) for (int part = 0; part < 3; part++)
        {
            float seam1 = -2.2f + 1.6f * Dice(n * 3 + 1900), seam2 = 2.0f + 1.6f * Dice(n * 3 + 1901), a = part == 0 ? -X : part == 1 ? seam1 + .003f : seam2 + .003f, b = part == 0 ? seam1 : part == 1 ? seam2 : X; if (z < HoleZ) { if (part == 0) b = HoleFrom; if (part == 1) a = HoleTo; }
            if (b - a > .1f) inside.Timber(Deck, new(a, Loft - .018f, z), new(b, Loft - .018f, z), .217f, .034f, Vector3.UnitZ, new Vector3(.78f, .66f, .56f) * (.7f + .45f * Dice(n * 7 + part + 1950)), .0018f);
        }
        foreach (int s in (int[])[-1, 1]) inside.Timber(Beam, new(Foot + .12f, .02f, StairZ + s * .47f), new(HoleFrom + .02f, Loft - .02f, StairZ + s * .47f), .05f, .24f, new(0, 0, 1), null, .003f);
        for (int i = 0; i < Steps; i++) inside.Timber(Deck, new(Foot - (i + .5f) * Tread, (i + 1) * Loft / Steps - .02f, StairZ - .45f), new(Foot - (i + .5f) * Tread, (i + 1) * Loft / Steps - .02f, StairZ + .45f), Tread + .03f, .038f, Vector3.UnitX, new(.95f, .8f, .68f), .002f);
        foreach (float x in (float[])[HoleFrom, HoleTo]) inside.Timber(Beam, new(x, Loft, HoleZ), new(x, Loft + .82f, HoleZ), .07f, .07f, null, null, .003f); inside.Log(Beam, new(HoleFrom - .05f, Loft + .80f, HoleZ), new(HoleTo + .05f, Loft + .80f, HoleZ), .034f, .03f, default, new(1.2f, 1.1f, 1), .03f, 8); inside.Log(Beam, new(HoleTo, Loft + .80f, HoleZ), new(HoleTo, Loft + .80f, -Z + .2f), .034f, .03f, default, null, .03f, 8);
        // Poles across under the reed. The bundles hang from them, and old threads.
        foreach (int s in (int[])[-1, 1]) foreach (float y in (float[])[5.35f, 6.9f]) { float z = s * (4.58f - (y - 2.12f) / 1.458f - .22f); inside.Log(Beam, new(-X + 1.2f + (y > 6 ? .9f : 0), y, z), new(X - 1.2f - (y > 6 ? .9f : 0), y, z), .055f, .05f, default, null, .05f, 8); }
        for (float x = -4.5f; x < 5; x += 1.8f) inside.Log(Beam, new(x, 5.42f, -2.2f), new(x, 5.42f, 2.2f), .045f, .04f, default, null, .05f, 8);
        for (int i = 0; i < 130; i++) { float x = (Dice(i + 2100) * 2 - 1) * 4.9f, z = (Dice(i + 2300) * 2 - 1) * 2.1f, y = 5.4f, l = .3f + 1.7f * Dice(i + 2500) * Dice(i + 2700), sway = .10f * (Dice(i + 2900) - .5f); inside.Tube(Strand, [new(x, y, z), new(x + sway, y - l * .5f, z + sway), new(x + sway * .6f, y - l, z)], _ => .0042f, new(.8f, .76f, .68f), 3); }
    }

    private static void Rooms(Maker m, bool kept)
    {
        // Mats, and the edge that one steps down from.
        for (int i = 0; i < 2; i++) for (int k = 0; k < 3; k++) { float x = i * Ken, z = -Z + .46f + k * 1.80f; m.Box(Looks.Tatami, new(Ken - .01f, .045f, .90f), new Vector3(x, F - .012f, z), new Vector3(.86f, .78f, .58f) * (.85f + .2f * Dice(i * 3 + k + 3100)), .006f); m.Box(Looks.Tatami, new(Ken - .01f, .045f, .88f), new Vector3(x, F - .012f, z + .90f), new Vector3(.86f, .78f, .58f) * (.85f + .2f * Dice(i * 3 + k + 3120)), .006f); foreach (float s in (float[])[-.43f, .43f, .47f, 1.31f]) m.Box(Looks.Border, new(Ken - .01f, .046f, .034f), new Vector3(x, F - .0115f, z + s), null, .003f); }
        m.Timber(Beam, new(-.9f, F - .10f, -2.2f), new(-.9f, F - .10f, 1.0f), .16f, .22f, Vector3.UnitX, new(1.2f, 1.1f, 1), .003f, default, .02f); m.Slab(Looks.Granite, new(-1.32f, .06f, -.55f), new(.52f, .34f, .95f), .04f); m.Flat(Looks.Room, new(-.96f, 0, -Z), new(0, 0, Z - 2.2f), new(0, Plate, 0), -Vector3.UnitX, null, 6, 8, .004f); m.Flat(Looks.Room, new(-.84f, F, -Z), new(0, 0, Z - 2.2f), new(0, Plate - F, 0), Vector3.UnitX, null, 6, 8, .004f);
        // Her room is shut with four sheets of paper. The rest of that wall is loam.
        for (int i = 0; i < 4; i++) if (!kept || i != 2) Farmhouse.Paper(m, Her, .04f + i * .884f, F + .02f, .90f, Lintel - F - .04f, i % 2 == 0 ? .03f : -.01f, 2, 4, .34f, i * 7 + 330); m.Timber(Beam, Her.On(0, Lintel + .03f), Her.On(3.6f, Lintel + .03f), .13f, .10f, Her.Out, null, .002f); m.Flat(Looks.Room, new(2.67f, F, -Z), new(0, 0, Z - 1.7f), new(0, Plate - F, 0), -Vector3.UnitX, null, 6, 6, .004f); m.Flat(Looks.Room, new(2.67f, Lintel + .08f, -1.7f), new(0, 0, 3.6f), new(0, Plate - Lintel - .08f, 0), -Vector3.UnitX, null, 8, 2, .004f);
        // A chest for clothes stands across the corner, and the clay stove on the earth.
        Put(m, new(1.60f, F + .012f, -3.10f), -PI / 2, q => Chest(q, .80f, .84f, .48f)); Oven(m); if (kept) return;
        // What she needs beside her: baskets of cocoons, a pot, wound silk in stacks.
        foreach (var (x, z, r) in ((float, float, float)[])[(-.35f, 1.25f, .24f), (.28f, 1.42f, .19f), (2.28f, -3.1f, .28f)]) Put(m, new(x, F + .012f, z), x, q => { Basket(q, r, r * .8f); for (int i = 0; i < 13; i++) { float a = i * 2.4f, k = r * .72f * Sqrt((i + .5f) / 13); var c = new Vector3(k * Cos(a), r * .62f + .035f - k * k * .6f, k * Sin(a)); var l = new Vector3(Cos(a * 3), .3f * Sin(a), Sin(a * 3)) * .034f; q.Tube(Raw, [c - l, c - l * .7f, c, c + l * .7f, c + l], t => .001f + .021f * Sqrt(Max(0, 1 - Pow(t * 2 - 1, 2))), new(1.0f, .97f, .88f), 6); } });
        for (int i = 0; i < 9; i++) m.Stone(Raw, new(-.42f + i % 3 * .16f, F + .06f + i / 3 * .085f, -3.25f + .05f * Dice(i + 3300)), new(.15f, .09f, .34f), .1f * (Dice(i + 3310) - .5f), .1f, null, 10);
    }

    /// <summary>Where the fire is in the stove. Its mouth looks at the mats.</summary>
    public static readonly Vector3 Fire = new(-2.80f, .16f, .22f);
    private static void Oven(Maker m)
    {
        // Loam on a ring of stones: a mouth in front, and a hole on top in which the kettle hangs.
        Vector3 c = new(-3.0f, 0, .22f); float Mouth(float a, float y) { float w = Atan2(Sin(a), Cos(a)) / .42f, h = Max(0, y - .20f) / .17f; return y < .05f ? 9 : Sqrt(w * w + h * h); }
        m.Sheet(Looks.Stove, (u, v) => { float a = u * Tau, t = Min(1, v / .72f), y = .60f * Sin(t * PI / 2), r = v < .72f ? 1 - .22f * t * t : .78f - .36f * (v - .72f) / .28f; if (v < .72f && Mouth(a, y) < 1) r *= .62f; return c + new Vector3(Cos(a) * .40f * r + .010f * Maker.Wave(y * 6, a * 2, 4400), y + .012f * Maker.Wave(a * 2, r * 5, 4401), Sin(a) * .48f * r); }, 48, 18, Vector3.UnitY, (u, v) => new(u * 2.6f, v * 1.1f), (u, v) => { float a = u * Tau, y = .60f * Sin(Min(1, v / .72f) * PI / 2), soot = v < .72f ? Math.Clamp(1.8f - Mouth(a, y), 0, 1) * .92f : .25f + .5f * (v - .72f) / .28f; return new(Vector3.Lerp(new(1, .94f, .86f), new(.05f, .04f, .035f), soot), 1); }, (u, v, n) => { var o = new Vector3(Cos(u * Tau), v > .7f ? 3 : .4f, Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        for (int i = 0; i < 11; i++) { float a = .62f + i * (Tau - 1.24f) / 10; m.Stone(Looks.Field, c + new Vector3(Cos(a) * .41f, .035f, Sin(a) * .49f), new(.20f, .13f, .17f), a, .5f, null, 10); }
        m.Flat(Looks.Dark, c + new Vector3(.16f, .03f, -.17f), new(0, 0, .34f), new(0, .34f, 0), Vector3.UnitX); m.Sheet(Looks.Ash, (u, v) => c + new Vector3(.17f + v * .34f, .045f + .04f * (1 - v) * (1 - Abs(u * 2 - 1)), (u - .5f) * .32f), 12, 10, Vector3.UnitY, (u, v) => new(u * .4f, v * .5f)); Put(m, c + new Vector3(0, .60f, 0), .4f, q => Kettle(q, .20f));
    }
    /// <summary>What Mohei has carried in. All of it is new, and he owes for all of it.</summary>
    private static void Lived(Maker m)
    {
        // The back room: mats, loam on the inner side of the wall, and what one gives to a child so that it stays.
        for (int i = 2; i < 4; i++) for (int k = 0; k < 4; k++) { float x = i * Ken + (i == 3 ? .02f : 0), z = -Z + .46f + k * 1.80f; m.Box(Looks.Tatami, new(Ken - .01f, .045f, .90f), new Vector3(x, F - .012f, z), new Vector3(1.0f, 1.0f, .70f) * (.9f + .15f * Dice(i * 3 + k + 3140)), .006f); m.Box(Looks.Tatami, new(Ken - .01f, .045f, .88f), new Vector3(x, F - .012f, z + .90f), new Vector3(1.0f, 1.0f, .70f) * (.9f + .15f * Dice(i * 3 + k + 3160)), .006f); foreach (float s in (float[])[-.43f, .43f, .47f, 1.31f]) m.Box(Looks.Border, new(Ken - .01f, .046f, .034f), new Vector3(x, F - .0115f, z + s), null, .003f); }
        m.Flat(Looks.Room, new(2.73f, F, -Z), new(0, 0, Z - 1.7f), new(0, Plate - F, 0), Vector3.UnitX, null, 6, 6, .004f); m.Flat(Looks.Room, new(2.73f, Lintel + .08f, -1.7f), new(0, 0, 3.6f), new(0, Plate - Lintel - .08f, 0), Vector3.UnitX, null, 8, 2, .004f); m.Flat(Looks.Room, new(2.73f, F, Screen), new(0, 0, Z - Screen), new(0, Plate - F, 0), Vector3.UnitX, null, 5, 6, .004f);
        // The rail on which the door runs, and two hooks of iron outside for the bar.
        m.Timber(Looks.Hinoki, new(2.785f, F + .012f, .10f), new(2.785f, F + .012f, 1.89f), .045f, .024f, Vector3.UnitX, null, .001f); m.Timber(Looks.Hinoki, new(2.785f, Lintel - .02f, .10f), new(2.785f, Lintel - .02f, 1.89f), .05f, .05f, Vector3.UnitX, null, .001f); foreach (float z in (float[])[.05f, 1.07f]) m.Tube(Looks.Iron, [new(2.72f, F + .92f, z), new(2.64f, F + .905f, z), new(2.585f, F + .915f, z), new(2.575f, F + .985f, z)], _ => .010f, null, 7, null, 0, true);
        // Toys with the paper band of the shop still on them, a small bed, a kite, a bowl of beans that nobody has eaten.
        m.Slab(Looks.Indigo, new(4.15f, F + .055f, -2.75f), new(1.25f, .10f, .78f), .03f, new(1.5f, .55f, .5f), 5); m.Slab(Looks.Hemp, new(3.62f, F + .13f, -2.75f), new(.18f, .10f, .40f), .1f, null, 4);
        Put(m, new(5.62f, F + .012f, -1.05f), .5f, q => Tray(q, true)); Put(m, new(5.75f, F + .012f, 1.75f), -2.0f, Lamp);
        for (int i = 0; i < 3; i++) { float x = 5.45f + i * .22f, z = -2.05f - i * .19f; m.Turned(i == 1 ? Looks.Red : Looks.Hinoki, new(x, F + .012f, z), [new(0, 0), new(.004f, 0), new(.007f, .018f), new(.030f, .046f), new(.034f, .060f), new(.010f, .066f), new(.006f, .092f), new(0, .094f)], null, 22); m.Tube(Looks.Sheet, [.. Enumerable.Range(0, 13).Select(k => { float a = k * Tau / 12; return new Vector3(x + .0345f * Cos(a), F + .067f, z + .0345f * Sin(a)); })], _ => .004f, null, 4); }
        for (int i = 0; i < 2; i++) { var p = new Vector3(5.98f, F + .012f, .55f + i * .24f); m.Turned(Looks.Red, p, [new(0, 0), new(.055f, .004f), new(.070f, .045f), new(.062f, .095f), new(.040f, .125f), new(0, .135f)], i == 0 ? null : new(.9f, .85f, .5f), 24); }
        // The kite leans in the corner. It has never been outside.
        m.Sheet(Looks.Sheet, (u, v) => new Vector3(6.18f - .20f * (1 - v), F + .02f + v * .92f, -3.10f + (u - .5f) * .66f + .02f * Sin(v * 5)), 10, 12, -Vector3.UnitX, (u, v) => new(u * .66f, v * .92f), (u, v) => { float r = Sqrt((u - .5f) * (u - .5f) + (v - .56f) * (v - .56f)); return r < .24f ? new(.70f, .06f, .04f, 1) : new(1, .97f, .9f, 1); }); foreach (float z in (float[])[-3.42f, -3.10f, -2.78f]) m.Tube(Looks.Bamboo, [new(6.0f, F + .02f, z), new(6.2f, F + .94f, z)], _ => .004f, null, 5);
        // In front: a brazier, his mother's cushion, rice on credit up to the stair.
        m.Turned(Looks.Jar, new(.55f, F + .012f, -2.95f), [new(0, 0), new(.17f, 0), new(.21f, .10f), new(.22f, .22f), new(.20f, .24f), new(.17f, .20f), new(0, .18f)], new(.6f, .8f, .9f), 32); Put(m, new(Mothers.X, F + .002f, Mothers.Z), 0, Seat);
        for (int i = 0; i < 5; i++) { int k = i; Put(m, new(-.42f + (k > 2 ? .20f : 0) + (k % 3) * .02f, F + .012f + (k > 2 ? .42f : 0), -3.32f + (k > 2 ? k - 3 : k) * .47f), .03f * (k - 2), q => Bale(q)); }
    }
    private static readonly Vector3 Mothers = new(4.25f, F, 4.0f);

    /// <summary>The door of the back room. X is its thickness, Z its width, and it stands on its rail. The strokes are on the side that nobody sees from outside.</summary>
    public static readonly House Slide = new("silk-door", (m, _, _) =>
    {
        const float h = Lintel - F - .05f; for (int i = 0; i < 4; i++) m.Timber(Looks.Hinoki, new(0, .02f, -.345f + i * .23f), new(0, h, -.345f + i * .23f), .228f, .022f, Vector3.UnitZ, new Vector3(.86f, .72f, .56f) * (.86f + .22f * Dice(i + 4420)), .0014f);
        foreach (float y in (float[])[.12f, .98f, h - .12f]) m.Timber(Looks.Hinoki, new(-.022f, y, -.455f), new(-.022f, y, .455f), .07f, .022f, Vector3.UnitY, new(.66f, .54f, .42f), .001f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(0, .01f, s * .445f), new(0, h, s * .445f), .035f, .036f, Vector3.UnitZ, new(.6f, .5f, .4f), .001f);
        // Nine strokes and one across, and again, from the floor up to where a hand of six years reaches. The lowest are the oldest.
        int n = 0; for (int row = 0; row < 9; row++) for (int ten = 0; ten < 4; ten++) { if (row > 6 && ten > 8 - row) continue; float y = .20f + row * .088f + .012f * Dice(row * 7 + ten + 4440), z = .36f - ten * .195f; float old = 1 - row / 9f; var ink = Vector3.Lerp(new(.92f, .74f, .55f), new(.05f, .04f, .035f), old); for (int k = 0; k < 10; k++, n++) { bool across = k == 9; var a = new Vector3(.0125f, y + (across ? .020f : 0), z - (across ? -.006f : k * .0165f)); var b = a + new Vector3(0, across ? .018f : .050f + .014f * Dice(n + 4460), across ? -.160f : .006f * (Dice(n + 4860) - .5f)); m.Timber(Looks.Hinoki, a, b, .0042f, .0024f, Vector3.UnitZ, ink, .0004f); } }
    }, 1.3f) { Casts = 0b0011 };
    /// <summary>The bar, along Z.</summary>
    public static readonly House Bar = new("silk-bar", (m, _, _) => m.Timber(Looks.Cedar, new(0, 0, -.64f), new(0, 0, .64f), .085f, .055f, Vector3.UnitY, new(.62f, .50f, .40f), .004f), .8f) { Casts = 0b0001 }, Ball = new("silk-ball", (m, _, _) =>
    {
        // Silk wound over silk: a dark core, and a flower of red and white threads.
        m.Sheet(Raw, (u, v) => { float a = u * Tau, b = v * PI; return new Vector3(Cos(a) * Sin(b), Cos(b), Sin(a) * Sin(b)) * .070f; }, 26, 18, Vector3.UnitY, (u, v) => new(u * .4f, v * .2f), (_, _) => new(.34f, .035f, .045f, 1), (u, v, n) => { float a = u * Tau, b = v * PI; return Vector3.Dot(n, new(Cos(a) * Sin(b), Cos(b), Sin(a) * Sin(b))) < 0 ? -n : n; });
        for (int i = 0; i < 24; i++) { float t = i * PI / 24; int k = i % 6; var axis = Vector3.Normalize(new(Cos(t * 2), i % 2 * .9f - .45f, Sin(t * 2))); var one = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitY)); var two = Vector3.Cross(axis, one); m.Tube(Strand, [.. Enumerable.Range(0, 25).Select(q => { float a = q * Tau / 24; return (one * Cos(a) + two * Sin(a)) * .0712f; })], _ => .0017f, k < 2 ? new(1, .97f, .88f) : k < 4 ? new(.80f, .10f, .08f) : new(.86f, .60f, .16f), 4); }
    }, .2f) { Casts = 0b0001 };
    /// <summary>What is left of the strokes on the sill once a charm has been laid there.</summary>
    public static readonly House Charm = new("silk-charm", (m, _, _) => { m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * .05f, .002f + .004f * Sin(v * 6), (v - .5f) * .17f), 3, 10, Vector3.UnitY, (u, v) => new(u * .05f, v * .17f), (_, _) => new(1, .94f, .78f, 1)); m.Sheet(Looks.Red, (u, v) => new((u - .5f) * .020f, .0045f + .004f * Sin((.12f + v * .14f) * 6), (v * .14f - .38f) * .17f), 2, 4, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 7; i++) m.Box(Looks.Black, new(.004f + .022f * Dice(i + 4900), .0012f, .0045f), new Vector3(.004f * (Dice(i + 4910) - .5f), .006f, -.025f + i * .0155f), null, .0004f); }, .3f) { Casts = 0 };

    /// <summary>Worms eat day and night. It sounds like rain on leaves.</summary>
    private static void Trays(Maker m)
    {
        void Shelf(Vector3 at, float turn, float wide, int seed) => Put(m, at, turn, q =>
        {
            foreach (int x in (int[])[-1, 0, 1]) foreach (int z in (int[])[-1, 1]) q.Timber(Beam, new(x * wide / 2, 0, z * .30f), new(x * wide / 2, 2.12f, z * .30f), .05f, .05f, null, null, .002f);
            for (int k = 0; k < 5; k++)
            {
                float y = .28f + k * .42f; foreach (int z in (int[])[-1, 1]) q.Bamboo(Looks.Bamboo, new(-wide / 2 - .06f, y - .03f, z * .27f), new(wide / 2 + .06f, y - .03f, z * .27f), .016f, new(.7f, .6f, .48f), 6);
                for (int s = 0; s < 2; s++)
                {
                    float cx = (s - .5f) * wide / 2, half = wide / 4 - .03f; int own = seed + k * 20 + s * 7; q.Timber(Looks.Mat, new(cx - half, y, 0), new(cx + half, y, 0), .58f, .012f, null, new(.8f, .7f, .5f), .002f); foreach (int e in (int[])[-1, 1]) { q.Timber(Looks.Bamboo, new(cx - half, y + .02f, e * .29f), new(cx + half, y + .02f, e * .29f), .014f, .045f, null, new(.7f, .6f, .46f), .002f); q.Timber(Looks.Bamboo, new(cx + e * half, y + .02f, -.29f), new(cx + e * half, y + .02f, .29f), .014f, .045f, null, new(.7f, .6f, .46f), .002f); }
                    for (int i = 0; i < 9; i++) { float a = Dice(own + i * 5) * Tau, l = .085f + .055f * Dice(own + i * 5 + 1); var p = new Vector3(cx + (Dice(own + i * 5 + 2) - .5f) * half * 1.8f, y + .012f + .016f * Dice(own + i * 5 + 3), (Dice(own + i * 5 + 4) - .5f) * .50f); q.Sheet(Leaf, (u, v) => { float x = (u - .5f) * 2, w = Sqrt(Max(0, 1 - x * x)) * (1 - .35f * x); return p + Vector3.Transform(new Vector3(x * l, .010f * x * x + .006f * Abs(v - .5f), (v - .5f) * w * l * 1.2f), Matrix4x4.CreateRotationY(a)); }, 4, 2, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(Vector3.One * (.7f + .6f * Dice(own + i)), 1)); }
                    for (int i = 0; i < 6; i++) { float a = Dice(own + i * 5 + 11) * Tau, b = Dice(own + i * 5 + 12) * 2 - 1; var p = new Vector3(cx + (Dice(own + i * 5 + 13) - .5f) * half * 1.75f, y + .030f + .010f * Dice(own + i), (Dice(own + i * 5 + 14) - .5f) * .48f); var d = new Vector3(Cos(a), 0, Sin(a)); var o = new Vector3(-d.Z, 0, d.X); q.Tube(Worm, [p - d * .042f, p - d * .016f + o * .010f * b + new Vector3(0, .004f, 0), p + d * .016f + o * .015f * b, p + d * .045f + o * .005f * b + new Vector3(0, .014f, 0)], t => .0092f * (1 - .35f * Pow(Abs(t * 2 - 1), 3)), new Vector3(1, 1, .96f) * (.85f + .2f * Dice(i + own)), 5, null, 0, true); }
                }
            }
        });
        Shelf(new(-5.93f, 0, 1.75f), PI / 2, 2.2f, 5000); Shelf(new(-5.93f, 0, -.55f), PI / 2, 1.8f, 5200); Shelf(new(-3.30f, 0, 3.17f), PI, 3.3f, 5400);
    }

    // ---------------------------------------------------------------- the paper that she sits behind

    private static readonly House Whole = new("silk-paper", (m, _, _) => { Farmhouse.Paper(m, Alcove, .905f, F + .02f, .44f, Lintel - F - .06f, 0, 1, 4, .34f, 401); Farmhouse.Paper(m, Alcove, 2.255f, F + .02f, .44f, Lintel - F - .06f, 0, 1, 4, .34f, 402); Farmhouse.Paper(m, Alcove, 1.35f, Low, .90f, Lintel - Low - .04f, 0, 2, 3, 0, 403); m.Flat(Looks.Dark, Alcove.On(1.33f, F, -.05f), Vector3.UnitX * .94f, new(0, Low - F, 0), Vector3.UnitZ); foreach (float x in (float[])[1.35f, 2.25f]) m.Timber(Looks.Hinoki, Alcove.On(x, F, 0), Alcove.On(x, Low, 0), .034f, .03f, Vector3.UnitX, new(.7f, .6f, .5f), .0008f); }, 2) { Casts = 0b0011 };
    /// <summary>The hole that a post leaves in it, in metres from the corner of the middle part.</summary>
    private static bool Hole(float x, float y) { float a = Atan2(y - .85f, x - .9f), r = Sqrt((x - .9f) * (x - .9f) * 1.35f + (y - .85f) * (y - .85f) * .62f); return r < .70f + .10f * Maker.Wave(Cos(a) * 3 + 4, Sin(a) * 3, 4190) + .05f * Maker.Wave(Cos(a) * 11, Sin(a) * 11, 4191); }
    private static readonly House Tear = new("silk-torn", (m, _, _) =>
    {
        const float h = Lintel - F - .04f; var wood = new Vector3(.78f, .66f, .54f); Vector3 On(float x, float y, float z = 0) => Alcove.On(.9f + x, F + .02f + y, z); int k = 0;
        // What is left of the bars ends in splinters, and the paper hangs in rags.
        void Bar(Vector3 a, Vector3 b, float thick) { const int n = 24; int from = -1; for (int i = 0; i <= n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); bool gone = i == n || Hole(p.X, p.Y); if (!gone && from < 0) from = i; if (!gone || from < 0) continue; var s = Vector3.Lerp(a, b, from / (float)n); var e = Vector3.Lerp(a, b, Min(1, (i + .5f * Dice(k++ + 3500)) / n)); if (Vector3.Distance(s, e) > .04f) m.Timber(Looks.Hinoki, On(s.X, s.Y), On(e.X, e.Y, .10f * (Dice(k + 3600) - .7f) * (i < n ? 1 : 0)), thick, .017f, Abs(b.X - a.X) > .1f ? Vector3.UnitY : Vector3.UnitX, wood, .0006f); from = -1; } }
        foreach (float x in (float[])[.016f, .45f, .90f, 1.35f, 1.784f]) Bar(new(x, 0, 0), new(x, h, 0), .032f); for (float x = .15f; x < 1.8f; x += .225f) Bar(new(x, .04f, 0), new(x, h, 0), .0125f); for (float y = .02f; y < h; y += .245f) Bar(new(0, y, 0), new(1.8f, y, 0), y < .1f ? .05f : .0125f);
        // Rags that still hang at the edge. The sheet itself is one of the panes.
        for (int i = 0; i < 34; i++) { float a = i * Tau / 34 + .1f * Dice(i + 4070), x = .9f, y = .85f; for (int q = 0; q < 80 && Hole(x, y); q++) { x += Cos(a) * .012f; y += Sin(a) * .012f; } if (x is < .03f or > 1.77f || y < .06f || y > h - .04f) continue; float w = .05f + .07f * Dice(i + 4110), l = .05f + .13f * Dice(i + 4150) * (Sin(a) > 0 ? 1.3f : .6f), curl = (Dice(i + 4190) - .3f) * 2; var o = new Vector2(Cos(a), Sin(a)) * .02f; m.Sheet(Looks.Paper, (u, v) => { float side = (u - .5f) * w * (1 - v * (.5f + .5f * Dice(i + 4230))); return On(x + o.X + side * Abs(Sin(a)) - Cos(a) * v * l * .4f, y + o.Y + side * Abs(Cos(a)) * 1.2f - v * l, -.008f - .06f * curl * v * v - .02f * Sin(u * 5) * v); }, 6, 8, Vector3.UnitZ, (u, v) => new(u * w, v * l)); }
        for (int i = 0; i < 26; i++) { var p = new Vector3(.9f + (Dice(i + 3700) - .5f) * 2.0f, F + .02f, Screen - .2f - 1.6f * Dice(i + 3750)); float a = Dice(i + 3800) * PI, l = .08f + .3f * Dice(i + 3850); m.Timber(Looks.Hinoki, p, p + new Vector3(Cos(a) * l, .015f + .05f * Dice(i + 3900), Sin(a) * l), .0125f, .016f, Vector3.UnitY, wood, .0006f); }
        for (int i = 0; i < 12; i++) { var p = new Vector3(.9f + (Dice(i + 4000) - .5f) * 2.1f, F + .02f, Screen - .15f - 1.9f * Dice(i + 4020)); float a = Dice(i + 4040) * Tau, s = .07f + .14f * Dice(i + 4060); m.Sheet(Looks.Sheet, (u, v) => p + Vector3.Transform(new Vector3((u - .5f) * s * (1 + .4f * Maker.Wave(v * 5, i, 4193)), .008f + .04f * Abs(Sin(u * 3 + v * 2)) * s * 4, (v - .5f) * s * 1.4f), Matrix4x4.CreateRotationY(a)), 6, 6, Vector3.UnitY, (u, v) => new(u * s, v * s), (_, _) => new(.95f, .88f, .74f, 1)); }
    }, 2) { Casts = 0b0011 };
    public static House Middle(bool torn) => torn ? Tear : Whole;

    /// <summary>The sheets of paper on which one sees her light and her shadow, in metres: X along them from the place of her lamp, Y from the floor.</summary>
    public static IEnumerable<(string Name, Mesh Mesh)> Panes(ShaderMaterial look, ShaderMaterial rent, bool torn)
    {
        Mesh Of(Farmhouse.Bay b, float x0, float x1, float y0, float y1, float z, float lamp, Func<float, float, bool>? gone = null, int nx = 8, int ny = 8)
        {
            var points = new List<Vertex>(); var corners = new List<uint>(); for (int j = 0; j <= ny; j++) for (int i = 0; i <= nx; i++) { float x = float.Lerp(x0, x1, i / (float)nx), y = float.Lerp(y0, y1, j / (float)ny); points.Add(new(b.On(x, y, z), b.Out, new(1, 1, 1, gone == null ? 1 : .5f), new(x - lamp, y - F))); }
            var turn = Vector3.Dot(Vector3.Cross(b.Along, Vector3.UnitY), b.Out) > 0; for (uint j = 0; j < ny; j++) for (uint i = 0; i < nx; i++) { if (gone?.Invoke(float.Lerp(x0, x1, (i + .5f) / nx), float.Lerp(y0, y1, (j + .5f) / ny)) == true) continue; uint a = j * ((uint)nx + 1) + i, c = a + (uint)nx + 1; corners.AddRange(turn ? [a, a + 1, c, a + 1, c + 1, c] : [a, c, a + 1, a + 1, c, c + 1]); } return new([.. points], [.. corners]) { Shading = gone == null ? look : rent };
        }
        const float f = F + .37f, t = Lintel - .09f; yield return ("left", Of(Alcove, .04f, .86f, f, t, -.003f, 1.8f)); yield return ("right", Of(Alcove, 2.74f, 3.56f, f, t, -.003f, 1.8f));
        if (torn) yield return ("torn", Of(Alcove, .92f, 2.68f, F + .05f, t, -.004f, 1.8f, (x, y) => Hole(x - .9f, y - F - .02f) && Hole(x - .84f, y - F - .02f) && Hole(x - .96f, y - F - .02f) && Hole(x - .9f, y - F + .05f) && Hole(x - .9f, y - F - .09f) && Abs(x - 1.8f) < .5f && Abs(y - F - .87f) < .6f, 36, 36)); else { yield return ("low-left", Of(Alcove, .94f, 1.32f, f, t, -.003f, 1.8f)); yield return ("low-right", Of(Alcove, 2.28f, 2.66f, f, t, -.003f, 1.8f)); yield return ("over", Of(Alcove, 1.38f, 2.22f, Low + .03f, t, -.003f, 1.8f)); }
        for (int i = 0; i < 4; i++) yield return ("front" + i, Of(Farmhouse.Front(2.7f), .115f + i * .867f, .945f + i * .867f, F + .40f, Lintel - .09f, (i % 2 == 0 ? .03f : -.01f) - .003f, 1.8f)); for (int i = 0; i < 4; i++) yield return ("her" + i, Of(Her, .075f + i * .884f, .905f + i * .884f, F + .37f, Lintel - .07f, (i % 2 == 0 ? .03f : -.01f) - .003f, 1.8f));
        foreach (float x in (float[])[.105f, .915f]) yield return ("window" + x, Of(Farmhouse.Front(-X), x, x + .78f, 1.20f, 1.99f, -.048f, 9f));
    }

    // ---------------------------------------------------------------- the yard

    /// <summary>A skein as it hangs to dry. It leans toward the house, whatever the wind does.</summary>
    private static void Skein(Maker m, Vector3 at, float leans, int seed)
    {
        float drop = .92f + .16f * Dice(seed), wide = .085f + .02f * Dice(seed + 1); const int strands = 7; Vector3 Line(float t, float a) { float down = Sin(t * PI), side = Cos(t * PI) * .030f; float r = wide * (.45f + .55f * Sin(Min(1, down * 1.4f) * PI / 2)); return at + new Vector3(Cos(a) * r * .8f, .030f * (1 - down) - drop * down * (1 - .16f * leans * down), side + Sin(a) * .022f - .62f * leans * down * down); }
        for (int i = 0; i < strands; i++) { float a = i * 2.4f, w = .6f + .4f * Dice(seed + i + 2); var line = new Vector3[9]; for (int k = 0; k <= 8; k++) line[k] = Line(k / 8f, a) + new Vector3(.006f * Sin(k * 1.3f + i), 0, .005f * Sin(k * 1.9f + i * 2)); m.Tube(Strand, line, t => .0260f * w * (.75f + .35f * Sin(t * PI)), new Vector3(1, .985f, .94f) * (.84f + .22f * Dice(seed + i + 30)), 4); }
        // Tied once, so that it stays one.
        var tie = Line(.62f, 0) + new Vector3(-wide * .8f, 0, 0); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => tie + new Vector3(Cos(i * Tau / 12) * wide * .95f, .01f * Sin(i), Sin(i * Tau / 12) * .045f))], _ => .0045f, new(1.6f, 1.5f, 1.3f), 4);
        // And one hair, that is much longer than the skein.
        var hair = new Vector3[25]; for (int k = 0; k <= 24; k++) { float t = k / 24f; hair[k] = k < 15 ? Line(.05f + .62f * k / 14f, 1.2f) + new Vector3(.02f * Sin(k * .8f), 0, .026f) : hair[k - 1] + new Vector3(.010f * Sin(k * .6f + seed), -.020f, -.012f * leans + .006f * Sin(k)); } m.Tube(Hair, hair, _ => .0011f, null, 3);
    }
    private static House Yard(string name, float leans) => new(name, (m, _, _) =>
    {
        m.Spare = true; int seed = 6000; foreach (var (a, b, z) in Racks)
        {
            foreach (float x in (float[])[a, b]) { float g = Land(x, z); foreach (int s in (int[])[-1, 1]) m.Log(Looks.Bamboo, new(x, g - .1f, z + s * .34f), new(x, g + 1.98f, z - s * .08f), .026f, .022f, default, new(.7f, .6f, .48f), .02f, 8); m.Lash(Looks.Rope, new(x, g + 1.76f, z), Vector3.UnitX, .035f, .006f, 4); }
            float ga = Land(a, z) + 1.80f, gb = Land(b, z) + 1.80f; m.Bamboo(Looks.Bamboo, new(a - .3f, ga, z), new(b + .3f, gb, z), .026f, new(.8f, .7f, .56f), 9); int many = (int)((b - a - .3f) / .27f); for (int i = 0; i < many; i++) { float x = a + .28f + i * .27f; Skein(m, new(x, float.Lerp(ga, gb, (x - a) / (b - a)) + .03f, z), leans * (.85f + .3f * Dice(seed + 9)), seed += 60); }
        }
        // The well: a kerb of stones, a rope, a bucket.
        float low = Land(Well.X, Well.Y); for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++) { float t = (i + row * .5f) * Tau / 9; m.Slab(Looks.Field, new(Well.X + Cos(t) * .52f, low + .08f + row * .19f, Well.Y + Sin(t) * .52f), new(.40f, .215f, .27f), -t + PI / 2, new Vector3(.7f + .4f * Dice(i + row * 9 + 6900)), 4, null, 16); } m.Sheet(Looks.Water, (u, v) => new(Well.X + Cos(u * Tau) * v * .44f, low + .12f, Well.Y + Sin(u * Tau) * v * .44f), 16, 1, Vector3.UnitY, (u, v) => new(u, v)); Put(m, new(Well.X - .75f, Land(Well.X - .75f, Well.Y + .5f), Well.Y + .5f), .5f, q => Tub(q, .15f, .24f, true, .7f));
    }, 11) { Joined = 60, Casts = 0b0011, Plain = 22 };
    /// <summary>The yard as long as she is there, and afterwards, when silk hangs as silk does.</summary>
    public static readonly House Leans = Yard("silk-yard", 1), Hangs = Yard("silk-yard-after", 0);

    /// <summary>What she can pull in, each standing on the point where it stands: one stand of a rack, the post of the well, a stone roller.</summary>
    public static readonly House[] Things_ =
    [
        new("silk-rack", (m, _, _) => { m.Spare = true; foreach (int s in (int[])[-1, 1]) foreach (int x in (int[])[-1, 1]) m.Log(Looks.Bamboo, new(x * .42f, -.05f, s * .30f), new(x * .42f, 1.55f, -s * .07f), .024f, .020f, default, new(.7f, .6f, .48f), .02f, 8); m.Bamboo(Looks.Bamboo, new(-.62f, 1.40f, 0), new(.62f, 1.41f, 0), .024f, new(.8f, .7f, .56f), 9); for (int i = 0; i < 2; i++) Skein(m, new(-.15f + i * .32f, 1.43f, 0), 1, 6950 + i * 60); }, 1.6f),
        new("silk-post", (m, _, _) =>
        {
            // A trunk with a fork, and in the fork the beam with the rope. It is as old as the well, and polished by hands.
            m.Log(Board, new(0, -.5f, 0), new(0, 1.75f, 0), .125f, .105f, new(.03f, 0, .02f), new(1.1f, 1.0f, .9f), .06f, 14); foreach (int s in (int[])[-1, 1]) m.Log(Board, new(0, 1.62f, 0), new(s * .20f, 2.25f, 0), .078f, .05f, new(s * .03f, 0, 0), null, .07f, 10); m.Log(Board, new(-.95f, 1.95f, .10f), new(.75f, 1.74f, -.06f), .052f, .062f, default, new(.9f, .84f, .78f), .05f, 10); m.Lash(Looks.Rope, new(0, 1.82f, 0), Vector3.UnitX, .085f, .009f, 6); m.Lash(Looks.Rope, new(-.90f, 1.945f, .10f), Vector3.UnitX, .058f, .008f, 5); m.Cord(Looks.Rope, .009f, new Vector3(-.90f, 1.88f, .10f), new Vector3(-.93f, 1.3f, .10f), new Vector3(-.92f, .75f, .06f)); m.Slab(Looks.Field, new(.16f, .02f, .10f), new(.40f, .20f, .34f), .4f, null, 4, null, 16);
        }, 2.5f),
        new("silk-roller", (m, _, _) => { m.Tube(Looks.Mill, [new(-.42f, .30f, 0), new(-.40f, .30f, 0), new(.40f, .30f, 0), new(.42f, .30f, 0)], t => t is < .1f or > .9f ? .27f : .30f, null, 30, (t, a) => 1 + .012f * Sin(a * 11), 0, true); foreach (int s in (int[])[-1, 1]) m.Log(Board, new(s * .40f, .30f, 0), new(s * .60f, .30f, 0), .035f, .032f, default, null, .03f, 9); foreach (int s in (int[])[-1, 1]) m.Timber(Board, new(s * .55f, .30f, 0), new(s * .50f, .16f, 1.05f), .06f, .06f, null, null, .003f); m.Timber(Board, new(-.56f, .15f, 1.05f), new(.56f, .15f, 1.05f), .07f, .06f, null, null, .003f); }, 1.3f)
    ];

    /// <summary>Nine pairs on the step and beside it, each a little different.</summary>
    public static readonly House Tenth = new("silk-tenth", (m, _, _) => Pair(m, default, 20, 1.28f), 1) { Casts = 0b0001 };
    private static void Pair(Maker m, Vector3 at, int seed, float large = 1) { foreach (int s in (int[])[-1, 1]) Put(m, at + new Vector3(s * .058f * large, 0, .012f * (Dice(seed + s + 7100) - .5f)), PI / 2 + .10f * (Dice(seed * 2 + s + 7120) - .5f), q => Sandal(q, .205f * large * (.94f + .1f * Dice(seed + 7140)))); }
    public static Vector3 Pairs(int i) => i < 4 ? new(-.42f + i * .27f + (i > 1 ? .02f : 0), 0, 0) : new(-1.05f + (i - 4) * .27f, 0, .36f);

    /// <summary>The reel: a frame with four arms on a low stand, a crank, and a pot in which cocoons swim.</summary>
    public static readonly House Stand = new("silk-reel", (m, _, _) =>
    {
        m.Box(Deck, new(.62f, .05f, .34f), new Vector3(0, .03f, 0)); foreach (int s in (int[])[-1, 1]) { m.Timber(Deck, new(s * .20f, .05f, 0), new(s * .20f, .37f, 0), .05f, .035f, Vector3.UnitZ, null, .001f); m.Timber(Deck, new(s * .20f, .08f, -.12f), new(s * .20f, .24f, 0), .03f, .03f, Vector3.UnitX, null, .001f); }
        m.Turned(Looks.Iron, new(-.62f, 0, .05f), [new(0, .03f), new(.10f, .02f), new(.15f, .07f), new(.165f, .13f), new(.18f, .135f), new(.178f, .145f), new(.155f, .14f), new(.13f, .06f), new(0, .045f)], null, 28); m.Sheet(Looks.Water, (u, v) => new(-.62f + Cos(u * Tau) * v * .150f, .115f, .05f + Sin(u * Tau) * v * .150f), 18, 1, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 17; i++) { float a = i * 2.4f, r = .125f * Sqrt((i + .5f) / 17); m.Stone(Raw, new(-.62f + r * Cos(a), .117f, .05f + r * Sin(a)), new(.036f, .021f, .021f), a * 2, 0, new(1, .97f, .88f), 9); }
    }, 1) { Casts = 0b0001 }, Wheel = new("silk-wheel", (m, _, _) =>
    {
        m.Tube(Deck, [new(-.27f, 0, 0), new(.24f, 0, 0)], _ => .012f, null, 9, null, 0, true); for (int k = 0; k < 4; k++) { float a = k * PI / 2; var d = new Vector3(0, Cos(a), Sin(a)); foreach (float x in (float[])[-.11f, .11f]) m.Timber(Deck, new Vector3(x, 0, 0) + d * .01f, new Vector3(x, 0, 0) + d * .155f, .020f, .012f, Vector3.UnitX, null, .0006f); m.Tube(Deck, [d * .155f + new Vector3(-.14f, 0, 0), d * .155f + new Vector3(.14f, 0, 0)], _ => .0085f, null, 8, null, 0, true); }
        for (int i = 0; i < 16; i++) { float x = -.065f + i * .0085f; m.Tube(Strand, [.. Enumerable.Range(0, 17).Select(k => { float a = k * Tau / 16, r = .163f + .004f * Dice(i + 7200) - .028f * Pow(Sin(a * 2), 2); return new Vector3(x + .002f * Sin(k * 2 + i), Cos(a) * r, Sin(a) * r); })], _ => .0062f, new Vector3(1, .985f, .94f) * (.9f + .15f * Dice(i + 7220)), 4); }
        m.Timber(Deck, new(.235f, 0, 0), new(.235f, -.105f, 0), .026f, .016f, Vector3.UnitZ, null, .0006f); m.Tube(Deck, [new(.24f, -.10f, 0), new(.325f, -.10f, 0)], _ => .0115f, new(1.2f, 1.1f, 1), 10, null, 0, true);
    }, .5f) { Casts = 0b0001 };

    // ---------------------------------------------------------------- the bundles

    public const float Tall = 1.86f; public const int Stages = 6;
    private static readonly Look Felt = new("canvas", default) { Own = () => Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Surface("yokai_cocoon").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { Scatter = new(.03f, .025f, .018f), ScatterDepth = .003f, Translucency = new(.17f, .145f, .105f) }, new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }) };
    /// <summary>One bundle at a stage of being opened, hung up at its top. The slit looks along Z.</summary>
    private static void Bundle(Maker m, int stage, bool cut)
    {
        float wide = stage / (float)(Stages - 1), open = wide * 1.15f; Vector3 At(float u, float v)
        {
            float a = float.Lerp(open, Tau - open, u), y = v * Tall, body = Pow(Sin(PI * Math.Clamp(.055f + .90f * v, 0, 1)), .52f), r = .335f * body * (1 - .13f * Smooth(.62f, .86f, v) + .05f * Sin(v * 9)); r *= 1 + .030f * Maker.Wave(Cos(a) * 2.2f + 5, v * 6 + Sin(a) * 2.2f, 4210) + .034f * Sin(y * 17 + 2.2f * Sin(a + 1)) + .030f * Sin(a * 7 + 5 * v) * Smooth(.70f, .98f, v); float edge = Exp(-Min(u, 1 - u) * 15) * wide;
            r += edge * .085f * body; y -= edge * .10f * v; if (cut) y -= .10f * edge * Maker.Wave(v * 14, u < .5f ? 1 : 9, 4211); return new(Sin(a) * r * 1.02f, y, Cos(a) * r * .86f);
        }
        m.Sheet(Felt, At, 26, 28, Vector3.UnitY, (u, v) => new(u * 2.0f, v * Tall), (u, v) => new(new Vector3(1, .985f, .94f) * (.86f + .14f * Maker.Wave(u * 13, v * 40, 4212)), 1), (u, v, n) => { var p = At(u, v); return Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 ? -n : n; });
        // Broad bands wound round it last, crossing. Where it is open their ends hang down.
        for (int i = 0; i < 7; i++)
        {
            float from = .12f + .76f * (i + .5f * Dice(i + 7300)) / 7, climb = (i % 2 == 0 ? 1 : -1) * (.10f + .20f * Dice(i + 7540)), half = .018f + .034f * Dice(i + 7640); int own = i; Vector3 Band(float u, float v) { float up = Math.Clamp(from + climb * (u - .5f) + (v - .5f) * 2 * half * (1 - .3f * Sin(u * 9 + own)), .01f, .99f); var p = At(u, up); float over = 1.055f - .012f * Pow(Abs(v * 2 - 1), 3); return new(p.X * over, p.Y, p.Z * over); }
            m.Sheet(Felt, Band, 24, 3, Vector3.UnitY, (u, v) => new(u * 2.0f, v * half * 4), (_, _) => new(new Vector3(1.04f, 1.0f, .93f) * (.80f + .32f * Dice(own + 7840)), 0), (u, v, n) => { var p = Band(u, v); return Vector3.Dot(n, new(p.X, 0, p.Z)) < 0 ? -n : n; });
            if (stage > 0) foreach (int e in (int[])[0, 1]) { var p = Band(e, .5f); float l = .10f + .26f * Dice(i * 2 + e + 7420) * wide, w = half * 1.2f, lean = .05f * (Dice(i + e * 9 + 7500) - .5f); m.Sheet(Felt, (u, v) => p + new Vector3((u - .5f) * w * (1 - .7f * v) + lean * v, -l * v, .02f * v + .012f * Sin(v * 4)), 2, 4, Vector3.UnitZ, (u, v) => new(v * l, u * w), (_, _) => new(1, .97f, .90f, 0)); }
        }
        for (int i = 0; i < 7; i++) { float a = i * Tau / 7; m.Tube(Strand, [new(Sin(a) * .10f, Tall - .06f, Cos(a) * .09f), new(Sin(a) * .035f, Tall + .12f, Cos(a) * .03f), new(Sin(a) * .010f, Tall + .75f, 0)], t => .009f - .005f * t, null, 5); }
    }
    public static readonly House[] Whites = [.. Enumerable.Range(0, Stages).Select(k => new House("silk-bundle" + k, (m, _, _) => Bundle(m, k, false), 1.3f) { Casts = 0b0011 })];
    public static readonly House Cut = new("silk-bundle-cut", (m, _, _) => Bundle(m, Stages - 2, true), 1.3f) { Casts = 0b0011 }, Robe = new("silk-robe", (m, _, _) =>
    {
        // A sleeping robe, folded once, with the letter in its sleeve.
        for (int i = 0; i < 3; i++) { int k = i; m.Sheet(Looks.Indigo, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a); return new((u - .5f) * (.52f - .03f * k) + .008f * Maker.Wave(v * 4, u * 3 + k, 4213), .028f + k * .046f + Sign(s) * Pow(Abs(s), .5f) * .024f, Sign(c) * Pow(Abs(c), .35f) * (.19f - .01f * k)); }, 12, 30, Vector3.UnitY, (u, v) => new(u * .5f, v * .6f), (_, _) => new(new Vector3(1.4f, 1.2f, 1.1f) * (1 - .1f * k), 1), (u, v, n) => { var o = new Vector3(0, Sin(v * Tau), Cos(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }); } m.Box(Looks.Sheet, new(.07f, .006f, .20f), Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(.12f, .146f, .02f), new(1.1f, 1.05f, .94f), .001f);
    }, .6f) { Casts = 0b0001 };

    /// <summary>What is made beside the game while one is still far away.</summary>
    public static IEnumerable<House> All => [Home.House, Land_, Thatch, Stalks, Eaves, Boards, Reeds, Mats, Worms, Leans, Whole, Stand, Wheel, .. Things_, .. Whites, Tear, Cut, Robe, Hangs, Tenth];
}
