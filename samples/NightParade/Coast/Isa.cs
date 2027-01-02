using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Coast;

/// <summary>
/// The house of Isa, who decides when the boats go out: one room on stilts, black with tar as high as the highest tide, under a roof that a net holds down.
/// Four seats lie around the fire. Three live here. Before the fourth stands a bowl of water, filled to the brim, and nobody says for whom.
/// X runs along its front, Z out to the sea, and Y is 0 on the ground under its middle.
/// </summary>
internal static partial class Isa
{
    private const float Ken = Farmhouse.Ken, X = 2.5f * Ken, Z = 1.5f * Ken, F = .95f, Plate = F + 2.42f, Lintel = F + 1.92f, Out = 1.05f, Pit = .46f;
    /// <summary>The middle of the hearth, and the seat that is too many: the first one for who comes in from the sea.</summary>
    private static readonly Vector3 Fire = new(.9f, F, -.10f), Spare = Fire + new Vector3(-.02f, 0, 1.12f);
    private static readonly ThatchRoof Reed = new() { Long = X + 1.18f, Deep = Z + 1.22f, Eave = Plate + .06f, Ridge = Plate + 4.10f, Gable = Plate + 2.65f, Top = X - 1.55f, Hand = .42f, Straw = Shed.Salted };

    private static readonly Look Post = new("cedar", new Wear(.7f, .5f, .15f, .4f) { Uneven = 1, Relief = 1.3f, Tint = new(.70f, .69f, .67f, 1) }), Tar = new("smoked", new Wear(.5f, .3f, .05f, .7f) { Uneven = 1, Tint = new(.55f, .52f, .50f, 1) }), Board = new("cedar", new Wear(.7f, .35f, .12f, .4f) { Uneven = 1, Tint = new(.64f, .63f, .61f, 1) });
    private static readonly Look Shell = new("glaze", new Wear(.35f, .4f) { Uneven = .8f, Relief = .6f, Tint = new(.95f, .74f, .56f, .5f) }), Fish = new("glaze", new Wear(.2f, .3f) { Uneven = .9f, Tint = new(.40f, .33f, .24f, .4f) }), Squid = new("washi", new Wear(.25f, 0) { Uneven = .7f, Both = true, Thin = new(.62f, .30f, .13f), Tint = new(.70f, .46f, .30f, .5f) });
    private static readonly Look Damp = new("straw", new Wear(.5f, 0, 0, 1) { Uneven = .5f, Both = true, Tint = new(.20f, .17f, .13f, .85f) }), Brim = new("ash", default) { Plain = new(new(.36f, .345f, .31f, 1), .2f, .05f) }, Drop = new("ash", default) { Plain = new(new(.03f, .028f, .025f, 1), 0, .06f) };
    private static float Dice(int k) => Maker.Dice(k, 970); internal const float Floor = F;

    /// <summary>It looks a little toward the end of the pier.</summary>
    public static readonly Homestead Home = new()
    {
        House = new("coast-isa", (m, fine, inside) => { Frame(m, fine); Walls(m, fine); Reed.Build(m, fine, 420); Shed.Forks(m, fine, Reed, 40); Corners(m); Shed.Drape(m, new(X + .34f, Plate - .30f, -Z + .4f), new(X + .34f, Plate - .45f, Z - .5f), 1.35f, 9); Farmhouse.Rafters(m, inside, Reed, X, Z); Shed.Net(m, fine, Reed, 8, 300); Around(m, fine); Room(inside); }, 8) { Plain = 19, Within = Shades.Rooms },
        At = Amagaura.On(14.5f, 0, -41.5f), Turn = Amagaura.Turn - .30f, Walls = Boxes, Room = new(X, 0, Z), Hearth = Fire + new Vector3(0, -.10f, 0), Near = 22,
        Lamps = [(Fire + new Vector3(.02f, .17f, .05f), new Vector3(1, .50f, .20f) * .48f, 9, true), (Fire + new Vector3(.06f, .44f, .30f), new Vector3(1, .52f, .22f) * .16f, 3.2f, false), (new(-1.75f, F + .36f, -1.95f), new Vector3(1, .60f, .27f) * .16f, 6, false)]
    };
    private static float Low(float x, float z) { var p = Home.On(x, 0, z); return Ground.Height(p.X, p.Z) - Home.On(0, 0, 0).Y; }

    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); const float t = .08f;
        Box(-X, X, -Z, Z, F - .3f, F); Box(-X, X, Z, Z + Out, F - .3f, F - .03f);
        // Who is thin could crawl under it, but there is nothing except nets and crabs.
        Box(-X, X, -Z, Z + Out - .15f, -1, F - .25f); foreach (var (z, y) in Steps) Box(Fire.X - .62f, Fire.X + .62f, z - .22f, z + .22f, -1, y);
        Box(-X - t, X + t, -Z - t, -Z + t, F, Plate); foreach (int s in (int[])[-1, 1]) Box(s * X - t, s * X + t, -Z, Z, F, Plate);
        Box(-X, -X + 2 * Ken, Z - t, Z + t, F, Plate); Box(X - Ken, X, Z - t, Z + t, F, Plate);
        Box(Fire.X - Pit, Fire.X + Pit, Fire.Z - Pit, Fire.Z + Pit, F, F + .5f); Box(-X, -X + .75f, -1.0f, 2.2f, F, F + .8f); Box(2.4f, X, -Z, -Z + .55f, F, F + 1); Box(-3.6f, -2.2f, -Z, -Z + .5f, F, F + .7f); Box(3.3f, X, .5f, Z - .2f, F, F + .5f);
        Box(-X + .1f, -X + 1.6f, Z + .1f, Z + .5f, F, F + .9f);
    }
    /// <summary>Where one climbs up: how far out, and how high above the ground under the house.</summary>
    private static readonly (float Z, float Y)[] Steps = [(Z + Out + .22f, .60f), (Z + Out + .60f, .26f), (Z + Out + .98f, -.06f)];

    /// <summary>The room as boxes, for the light that bounces.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.13f, .085f, .055f), floor = new(.20f, .125f, .08f), earth = new(.12f, .11f, .10f), straw = new(.055f, .040f, .028f), paper = new(.72f, .66f, .54f); const float t = .06f;
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-20, 20, -.6f, 0, -20, 20, earth); yield return Box(-X, X, F - .12f, F, -Z, Z + Out, floor); yield return Box(-X, X, F, Plate, -Z - t, -Z + t, wood); foreach (int s in (int[])[-1, 1]) yield return Box(s * X - t, s * X + t, F, Plate + .4f, -Z, Z, wood);
        yield return Box(-X, -X + Ken, F, Plate, Z - t, Z + t, wood); yield return Box(X - Ken, X, F, Plate, Z - t, Z + t, wood); yield return Box(-X, X, Lintel, Plate, Z - t, Z + t, wood); for (float x = -X + Ken; x < -X + 2 * Ken - .1f; x += .45f) yield return Box(x, x + .31f, F, Lintel, Z - .03f, Z + .03f, paper);
        float rise = Reed.Ridge - Reed.Eave, run = Reed.Deep, slope = Sqrt(rise * rise + run * run), pitch = Atan2(rise, run); foreach (int s in (int[])[-1, 1]) yield return (new(0, (Reed.Ridge + Reed.Eave) / 2 - .1f, s * run / 2), new(Reed.Long * 2 - 1.5f, .3f, slope), s * pitch, straw);
        foreach (int s in (int[])[-1, 1]) yield return Box(s * Reed.Top - .2f, s * Reed.Top + .2f, Plate + .6f, Reed.Ridge, -1.8f, 1.8f, straw);
    }

    // ---------------------------------------------------------------- the house

    private static void Frame(Maker m, Maker fine)
    {
        for (int i = 0; i <= 5; i++) foreach (float z in (float[])[-Z, -.9f, .9f, Z])
        {
            float x = -X + i * Ken, low = Low(x, z); int k = i * 5 + (int)(z * 2) + 30; bool wall = (i is 0 or 5 || Abs(z) > 1) && !(i == 3 && z > 1); var tone = new Vector3(1, .97f, .93f) * (.8f + .3f * Dice(k));
            // Stilts on stones, black as high as the sea ever came.
            m.Stone(Looks.Field, new(x, low + .04f, z), new Vector3(.82f, .46f, .72f) * (.85f + .35f * Dice(k + 3)), Dice(k + 1) * 6, .85f, new Vector3(.70f, .72f, .74f) * (.85f + .3f * Dice(k + 4)), 9); m.Log(Tar, new(x + .05f * (Dice(k + 2) - .5f), low + .16f, z), new(x, F - .16f, z), .185f, .140f, new(.10f * (Dice(k + 5) - .5f), 0, .10f * (Dice(k + 6) - .5f)), tone, .09f, 9);
            if (wall) m.Timber(Post, new(x, F - .16f, z), new(x, Plate, z), .135f, .135f, Vector3.UnitX, tone, .006f, default, .012f);
        }
        foreach (float z in (float[])[-Z, -.9f, .9f, Z]) m.Log(Tar, new(-X - .25f, F - .20f, z), new(X + .25f, F - .20f, z), .098f, .090f, default, new(1.2f, 1.15f, 1.1f), .05f, 10);
        foreach (int s in (int[])[-1, 1]) { m.Timber(Post, new(-X - .35f, Plate + .02f, s * Z), new(X + .35f, Plate + .02f, s * Z), .16f, .19f, Vector3.UnitZ, null, .008f); m.Timber(Post, new(s * X, Plate, -Z - .2f), new(s * X, Plate, Z + .2f), .15f, .18f, Vector3.UnitX, null, .008f); }
        // Braces against the wind and the waves.
        foreach (int s in (int[])[-1, 1]) { m.Log(Tar, new(s * X, Low(s * X, -.9f) + .3f, -.9f), new(s * X, F - .25f, .9f), .055f, .050f, default, null, .05f, 8); m.Log(Tar, new(s * (X - .05f), Low(s * X, Z) + .3f, Z), new(s * (X - Ken), F - .25f, Z), .055f, .050f, default, null, .05f, 8); }
        // The boards of the room, rubbed by knees, and those outside, bleached by salt.
        int n = 0; for (float x = -X; x < X - .02f; n++) { float w = Min(.21f + .10f * Dice(n + 100), X - x); float hole = Abs(x + w / 2 - Fire.X) < Pit - .08f + w / 2 ? Pit - .05f : 0;
            // Where the hearth is, a board ends at its frame. Those beside it are cut narrower.
            if (hole > 0 && x < Fire.X - hole) w = Fire.X - hole - x; else if (hole > 0 && x < Fire.X + hole) w = Min(w, Fire.X + hole - x); else hole = 0; hole = x + w / 2 > Fire.X - Pit + .05f && x + w / 2 < Fire.X + Pit - .05f ? Pit - .05f : 0;
            // Boards this old have no gaps left, and an edge that catches the fire would sparkle at a distance.
            void Laid(float a, float b) { m.Flat(Looks.Floor, new(x, F, b), new(0, 0, a - b), new(w, 0, 0), Vector3.UnitY, Vector3.One * (.66f + .50f * Dice(n + 140)), 6); m.Flat(Tar, new(x, F - .04f, b), new(0, 0, a - b), new(w, 0, 0), -Vector3.UnitY); }
            if (hole > 0) { Laid(-Z, Fire.Z - hole); Laid(Fire.Z + hole, Z); } else Laid(-Z, Z); x += w;
        }
        for (int r = 0; r < 5; r++) { float z = Z + .12f + r * .205f; m.Timber(Board, new(-X - .12f, F - .055f, z), new(X + .12f, F - .055f, z), .196f, .045f, Vector3.UnitZ, new Vector3(1.55f, 1.45f, 1.32f) * (.8f + .35f * Dice(r + 180)), .003f, default, .006f); }
        for (int i = 0; i <= 5; i += 1) { float x = -X + i * Ken, z = Z + Out - .10f, low = Low(x, z); m.Stone(Looks.Field, new(x, low + .03f, z), new(.42f, .28f, .40f), Dice(i + 190) * 6, .7f, new(.62f, .62f, .60f), 12); m.Log(Tar, new(x, low + .12f, z), new(x, F - .09f, z), .085f, .078f, default, null, .05f, 10); if (i is 0 or 2 or 4 or 5) m.Log(Post, new(x, F - .04f, z), new(x, Reed.Under(x, z) - .20f, z), .062f, .054f, new(.03f * (Dice(i + 195) - .5f), 0, 0), new(1, .95f, .9f), .05f, 10); }
        m.Log(Post, new(-X - .5f, Reed.Under(0, Z + Out - .1f) - .15f, Z + Out - .1f), new(X + .5f, Reed.Under(0, Z + Out - .1f) - .15f, Z + Out - .1f), .064f, .058f, default, new(.9f, .85f, .8f), .04f);
        // Three steps of stone from the beach. The middle one has been broken and laid again.
        foreach (var (z, y) in Steps) { float low = Low(Fire.X, z) - .15f; if (y > low + .05f) m.Slab(Looks.Granite, new(Fire.X + .03f * z % .05f, (y + low) / 2, z), new(1.30f, y - low, .46f), .02f, new(.80f, .79f, .76f), 6, p => .025f * Exp(-p.X * p.X * 9), sides: 12); }
    }

    /// <summary>Outside, at each corner and along the sides, a trunk that the sea has brought, and two that carry the eaves.</summary>
    private static void Corners(Maker m)
    {
        foreach (int s in (int[])[-1, 1])
        {
            foreach (float z in (float[])[-Z, -.9f, .9f, Z]) { int k = s * 4 + (int)(z * 2) + 400; m.Log(Post, new(s * (X + .10f), F - .20f, z), new(s * (X + .08f), Plate + .08f, z), .150f, .105f, new(0, 0, .16f * (Dice(k) - .5f)), new Vector3(1, 1.01f, 1.03f) * (.8f + .35f * Dice(k + 1)), .10f, 8); }
            m.Log(Post, new(s * (X + .06f), Plate, -Z - .62f), new(s * (X + .06f), Plate + .05f, Z + .70f), .16f, .12f, new(0, .08f, 0), new(.92f, .93f, .95f), .09f, 9); m.Log(Post, new(-X - .72f, Plate + .05f, s * (Z + .07f)), new(X + .80f, Plate + .03f, s * (Z + .07f)), .125f, .155f, new(0, .07f, 0), new(.9f, .91f, .93f), .09f, 9);
        }
    }

    private static void Wall(Maker m, Farmhouse.Bay b, float wide, float low, float high, int seed)
    {
        // Broad boards from a wreck and from the forest, tarred at the foot. Moss is stuffed where the wind found a way.
        float at = .02f; for (int k = seed; at < wide - .04f; k++) { float w = Min(.19f + .26f * Dice(k + 200), wide - .02f - at), top = high - .02f * Dice(k + 240); var tone = Vector3.One * (.60f + .62f * Dice(k + 280)); m.Timber(Board, b.On(at + w / 2, low, .02f), b.On(at + w / 2 + .006f * (Dice(k + 320) - .5f), top, .02f), w - .004f - .006f * Dice(k + 360), .026f, b.Along, tone, .003f, default, .004f); at += w; }
        foreach (float y in (float[])[low + .28f, high - .25f]) m.Timber(Looks.Smoked, b.On(0, y, -.03f), b.On(wide, y, -.03f), .07f, .045f, Vector3.UnitY, null, .003f);
    }

    private static void Walls(Maker m, Maker fine)
    {
        for (int i = 0; i < 5; i++) if (i != 1) Wall(m, Farmhouse.Back(X - i * Ken, -Z), Ken, F - .12f, Plate, i * 20); else { var b = Farmhouse.Back(X - i * Ken, -Z); Wall(m, b, Ken, F - .12f, F + 1.05f, 20); Wall(m, b, Ken, F + 1.70f, Plate, 31); for (float q = .08f; q < Ken; q += .105f) m.Bamboo(Looks.Bamboo, b.On(q, F + 1.0f, .0f), b.On(q, F + 1.75f, .0f), .013f, new(.6f, .52f, .42f), 7); }
        for (int i = 0; i < 3; i++) { Wall(m, Farmhouse.Left(-Z + i * Ken, -X), Ken, F - .12f, Plate, 100 + i * 20); Wall(m, Farmhouse.Right(Z - i * Ken, X), Ken, F - .12f, Plate, 160 + i * 20); }
        // Front: boards, paper, twice open, boards. The shutters for the storm stand pushed behind each other.
        Wall(m, Farmhouse.Front(-X, Z), Ken, F - .06f, Plate, 220); Wall(m, Farmhouse.Front(X - Ken, Z), Ken, F - .06f, Plate, 240); for (int i = 1; i < 4; i++) { var b = Farmhouse.Front(-X + i * Ken, Z); Wall(m, b, Ken, Lintel + .06f, Plate, 260 + i * 20); m.Timber(Post, b.On(0, Lintel, .01f), b.On(Ken, Lintel, .01f), .13f, .12f, Vector3.UnitY, null, .004f); }
        m.Timber(Looks.Floor, new(-X + Ken, F + .012f, Z), new(X - Ken, F + .012f, Z), .16f, .03f, Vector3.UnitZ, new(1.1f, 1.05f, 1), .001f);
        Doors((x, z, k) => Farmhouse.Paper(m, Farmhouse.Front(-X + Ken, Z), x, F + .03f, .90f, Lintel - F - .10f, z, 3, 6, .34f, 700 + k));
        for (int s = 0; s < 2; s++) { var b = Farmhouse.Front(X - Ken, Z); Wall(m, new(b.On(.06f + s * .05f, 0, .10f + s * .045f), b.Along, b.Out), .92f, F + .02f, Lintel - .04f, 330 + s * 9); }
    }
    private static void Doors(Action<float, float, int> each) { each(.02f, .03f, 0); each(.88f, -.015f, 1); each(.80f, .075f, 2); }

    /// <summary>Its paper with the fire behind it, the same shapes a finger behind the frames.</summary>
    private static readonly House Panes = new("coast-isa-panes", (m, _, _) => Doors((x, z, k) =>
    {
        if (k == 1) return; var b = Farmhouse.Front(-X + Ken, Z); float low = F + .37f, high = Lintel - F - .50f; m.Sheet(Looks.Lit, (u, v) => b.On(x + .032f + u * .836f, low + v * high, z - .0045f), 6, 8, b.Out, (u, v) => new(u * .84f, v * high), (u, v) => { float near = Exp(-Pow((b.On(x + u * .84f, 0).X - Fire.X + .9f) / 1.6f, 2)); return new(new Vector3(1, .86f, .70f) * (.10f + .55f * near) * (.40f + .7f * Exp(-Pow((v - .15f) * 1.5f, 2))), 1); });
    }), 4) { Layers = 1 << 5 };

    /// <summary>What one sees through the bars of the window in the back: the wall of the room in the light of the fire.</summary>
    private static readonly House Hatch = new("coast-isa-hatch", (m, _, _) => { var b = Farmhouse.Back(X - Ken, -Z); m.Sheet(Looks.Lit, (u, v) => b.On(u * Ken, F + 1.02f + v * .72f, -.05f), 8, 5, b.Out, (u, v) => new(u * Ken, v * .72f), (u, v) => new(new Vector3(1, .80f, .60f) * (.16f + .42f * Exp(-Pow((u - .55f) * 2.2f, 2) - v * v)), 1)); }, 4) { Layers = 1 << 5 };

    // ---------------------------------------------------------------- what stands and hangs outside

    private static void Around(Maker m, Maker fine)
    {
        // Squid on a line under the eaves. Against the light of the room one sees the bone in them.
        float z = Z + Out - .10f, y = Reed.Under(0, z) - .34f; Vector3 Line(float x) => new(x, y - .10f * Sin(PI * (x + X) / (2 * Ken)), z); var line = new Vector3[25]; for (int i = 0; i <= 24; i++) line[i] = Line(-X + 2 * Ken * i / 24); fine.Tube(Looks.Rope, line, _ => .005f, null, 5, null, 0, false, .05f);
        for (int i = 0; i < 13; i++) { if (i == 8) continue; float x = -X + .28f + i * .255f; Put(fine, Line(x), .5f * (Dice(i + 400) - .5f), Dried, .06f * (Dice(i + 410) - .5f), .10f * (Dice(i + 420) - .5f), .85f + .3f * Dice(i + 430)); }
        // The shell she blows when the boats may go. For nine years it has hung with its mouth to the wall.
        Put(fine, new(-X + 2 * Ken, F + 1.52f, Z + .16f), .35f, Conch, 0, .2f); fine.Cord(Looks.Dyed, .006f, new Vector3(-X + 2 * Ken - .02f, F + 1.86f, Z + .08f), new Vector3(-X + 2 * Ken - .10f, F + 1.59f, Z + .20f)); fine.Cord(Looks.Dyed, .006f, new Vector3(-X + 2 * Ken + .02f, F + 1.86f, Z + .08f), new Vector3(-X + 2 * Ken + .055f, F + 1.565f, Z + .15f));
        // Driftwood for the fire, a jar, floats, oars along the wall, and a net over the rail.
        Put(fine, new(-X + .15f, F - .03f, Z + .34f), 0, q => Firewood(q, 1.35f, .82f, .34f)); Put(fine, new(X - .45f, F - .03f, Z + .55f), 0, q => Jar(q, .62f)); Put(fine, new(X - 1.05f, F - .03f, Z + .42f), .7f, q => Tub(q, .19f, .24f, true, .75f)); Put(fine, new(X - 1.52f, F - .03f, Z + .36f), 1.4f, q => Tub(q, .15f, .13f));
        foreach (float d in (float[])[0, .13f]) { m.Log(Post, new(X + .22f, Low(X, -1.6f) + .2f, -1.9f + d * 2), new(X + .16f, 2.75f, -1.2f + d), .034f, .026f, default, new(1.4f, 1.3f, 1.2f), .03f, 9); m.Timber(Post, new(X + .175f, 2.15f, -1.38f + d), new(X + .150f, 3.05f, -1.08f + d), .13f, .022f, Vector3.UnitZ, new(1.4f, 1.3f, 1.2f), .003f, default, .008f); }
        Put(fine, new(-X - .10f, F + .75f, .6f), -PI / 2, Cape); Put(fine, new(-X - .10f, F + 1.62f, 1.35f), -PI / 2, Hat); Put(fine, new(-X - .12f, F + 1.62f, .60f), -PI / 2, Hat);
        // Under the floor lies what may get wet.
        for (int i = 0; i < 9; i++) { float x = -X + .8f + i * .93f, zz = -1.6f + 3.2f * Dice(i + 440), r = .15f + .10f * Dice(i + 450); if (i % 3 == 0) Put(fine, new(x, Low(x, zz), zz), i, q => Tub(q, r * 1.2f, r * 1.5f)); else if (i % 3 == 1) Put(fine, new(x, Low(x, zz), zz), i, q => Jar(q, r * 2.4f, false)); else m.Log(Looks.Cedar, new(x - .8f, Low(x - .8f, zz) + .09f, zz), new(x + .7f, Low(x + .7f, zz) + .08f, zz + .4f), .085f, .06f, new(0, .05f, .06f), new(.95f, .9f, .85f), .12f, 9); }
        // Sandals: one pair for a grown woman, two for children. They stand with their toes to the sea.
        foreach (float d in (float[])[0, .10f]) { Put(fine, new(Fire.X + .30f + d, F - .030f, Z + .74f), PI / 2 + .04f - d, q => Sandal(q, .235f)); Put(fine, new(Fire.X + .62f + d * .8f, F - .030f, Z + .70f), PI / 2 - .10f + d, q => Sandal(q, .165f)); Put(fine, new(Fire.X + .86f + d * .8f, F - .030f, Z + .78f), PI / 2 + .30f + d * 2, q => Sandal(q, .145f)); }
    }

    /// <summary>A squid, split and dried flat: a kite, a neck, and ten arms that have curled.</summary>
    internal static void Dried(Maker m)
    {
        m.Sheet(Squid, (u, v) => { float s = u * 2 - 1, w = v < .28f ? .085f * Sin(v / .28f * PI / 2) + .012f : .062f - .012f * (v - .28f), curl = .018f * s * s * Sin(v * 5); return new(s * w, -.01f - v * .235f, curl + .008f * Sin(v * 11 + s * 2)); }, 10, 16, Vector3.UnitZ, (u, v) => new(u * .2f, v * .25f), (u, v) => new(new Vector3(1, .90f, .80f) * (.95f - .45f * Exp(-Pow((u - .5f) * 14, 2)) + .10f * Maker.Wave(u * 6, v * 8, 971)), 1));
        for (int i = 0; i < 8; i++) { float x = -.038f + i * .011f, l = .10f + .05f * Dice(i + 460); m.Tube(Squid, [new(x, -.24f, 0), new(x * 1.2f, -.24f - l * .5f, .010f * (i % 3 - 1)), new(x * 1.5f + .012f * (Dice(i + 470) - .5f), -.24f - l, .022f * (Dice(i + 480) - .3f))], t => .0042f * (1 - .7f * t), null, 5); }
    }

    /// <summary>A triton's trumpet as long as a forearm: a tube that winds round an axis and grows, with its mouth open below. Its axis is X.</summary>
    public static void Conch(Maker m)
    {
        const float turns = 6.33f; Vector3 Around(float t, float q)
        {
            // Each turn is a third larger than the one before it, and rides on its shoulder.
            float grow = Pow(1.46f, (t - 1) * turns), a = t * turns * Tau, r = .058f * grow, mid = .040f * grow, x = .16f - .335f * grow, last = Max(0, t - .95f) / .05f; float bead = 1 + .06f * Sin(a * 7) * Max(0, Sin(q * Tau)) + .035f * Sin(q * Tau * 5); r *= (1 + .16f * last * last) * bead;
            var out_ = new Vector3(0, Cos(a), Sin(a)); float c = Cos(q * Tau), s = Sin(q * Tau); return new Vector3(x, 0, 0) + out_ * (mid + r * c) + new Vector3(r * 1.35f * s, 0, 0);
        }
        m.Sheet(Shell, (u, v) => Around(u, v), 180, 16, Vector3.UnitY, (u, v) => new(u * 3, v * .3f), (u, v) => { float spot = Maker.Wave(u * 60, v * 9, 972), band = .5f + .5f * Sin(v * Tau * 5); return new(Vector3.Lerp(new(1.05f, .92f, .78f), new(.42f, .20f, .11f), Math.Clamp(spot * 1.6f + band * .3f, 0, 1)), 1); }, (u, v, n) => { var p = Around(u, v); float a = u * turns * Tau, grow = Pow(1.46f, (u - 1) * turns); var mid = new Vector3(.16f - .335f * grow, .040f * grow * Cos(a), .040f * grow * Sin(a)); return Vector3.Dot(n, p - mid) < 0 ? -n : n; });
        // Inside it is the colour of a tongue, and its lip is thick.
        var lip = new Vector3[25]; for (int i = 0; i <= 24; i++) lip[i] = Around(1, i / 24f); m.Tube(Shell, lip, _ => .0065f, new(1.1f, .95f, .82f), 7); m.Sheet(Shell, (u, v) => { float t = .90f + .10f * u, a = t * turns * Tau, grow = Pow(1.46f, (t - 1) * turns); var mid = new Vector3(.16f - .335f * grow, .040f * grow * Cos(a), .040f * grow * Sin(a)); return Vector3.Lerp(Around(t, v), mid, .06f + .75f * Pow(1 - u, 3)); }, 24, 20, -Vector3.UnitY, (u, v) => new(u * .2f, v * .3f), (u, _) => new(new Vector3(1.15f, .55f, .42f) * (.25f + .75f * u), 1), (u, v, n) => { var p = Around(.9f + .1f * u, v); var mid = new Vector3(.16f - .335f, .040f * Cos(turns * Tau), .040f * Sin(turns * Tau)); return Vector3.Dot(n, p - mid) > 0 ? -n : n; });
        // A mouthpiece of bamboo on the point, and a net of cord that has been mended.
        m.Bamboo(Looks.Cane, new(.150f, 0, 0), new(.215f, 0, 0), .010f, null, 9); m.Lash(Looks.Dyed, new(.150f, 0, 0), Vector3.UnitX, .013f, .003f, 4); m.Lash(Looks.Dyed, new(.055f, 0, 0), Vector3.UnitX, .040f, .0035f, 2, false); m.Lash(Looks.Dyed, new(-.10f, 0, 0), Vector3.UnitX, .096f, .0035f, 1, false);
    }

    // ---------------------------------------------------------------- the room

    private static void Room(Maker m)
    {
        // Beams with poles across them. What has to stay dry lies up there.
        for (int i = 0; i <= 5; i++) { float x = -X + i * Ken; if (i is 0 or 5) continue; m.Log(Looks.Smoked, new(x, Plate + .14f, -Z - .15f), new(x, Plate + .14f, Z + .15f), .115f, .10f, new(0, .20f + .10f * Dice(i + 500), 0), null, .08f, 12); }
        foreach (float z in (float[])[-1.5f, -1.2f, 1.45f]) m.Bamboo(Looks.Cane, new(-X + .2f, Plate + .40f, z), new(X - .2f, Plate + .42f, z), .024f, new(.7f, .6f, .5f)); m.Log(Looks.Smoked, new(-X, Plate + .40f, Fire.Z), new(X, Plate + .40f, Fire.Z), .085f, .080f, default, null, .06f, 12);
        for (int k = 0; k < 3; k++) { float cx = -2.6f + k * 2.4f; int kk = k; m.Sheet(Looks.Wrap, (u, v) => { float a = v * Tau, x = (u - .5f) * 1.5f, r = .11f * (1 - .5f * Pow(Abs(u * 2 - 1), 4)) * (1 + .10f * Maker.Wave(u * 6 + kk, v * 3, 973)); return new(cx + x, Plate + .52f + r * .7f * Sin(a), -1.35f + r * 1.5f * Cos(a)); }, 24, 14, Vector3.UnitY, (u, v) => new(u * 1.5f, v * .7f), (u, v) => new(.55f, .50f, .44f, 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Sin(a), Cos(a))) < 0 ? -n : n; }); }
        Farmhouse.Pithole(m, Fire, Plate + .40f - F);
        // Fish on skewers lean toward the embers. There are four, and one is the largest.
        for (int i = 0; i < 4; i++) { float a = -.9f + i * .55f + PI * .75f, s = i == 2 ? 1.2f : 1; var foot = Fire + new Vector3(Cos(a) * .27f, -.12f, Sin(a) * .27f); var way = Vector3.Normalize(new Vector3(-Cos(a) * .35f, 1, -Sin(a) * .35f)); m.Tube(Looks.Bamboo, [foot, foot + way * .36f * s], _ => .0035f, null, 6); Broiled(m, foot + way * .10f, foot + way * (.10f + .20f * s), new(-Sin(a), 0, Cos(a)), .024f * s, i); }
        // Three seats that are used, each with what its owner left beside it: a pipe, a top, a doll.
        var used = new Maker(); Put(used, Fire + new Vector3(.05f, 0, -.98f), 2, Seat, 0, 0, 1.08f); Put(used, Fire + new Vector3(-1.02f, 0, -.10f), .4f, Seat, 0, 0, .80f); Put(used, Fire + new Vector3(1.00f, 0, .02f), 1.3f, Seat, 0, 0, .74f); m.Take(used.Tone(_ => new(.56f, .50f, .44f)));
        void Meal(Vector3 at, float turn, bool child) => Put(m, at, turn, q => { q.Box(Looks.Black, new(.30f, .012f, .24f), new Vector3(0, .008f, 0), new(1.5f, 1.4f, 1.3f), .004f); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Black, new(.30f, .022f, .008f), new Vector3(0, .018f, s * .118f), null, .003f); Put(q, new(-.075f, .014f, .03f), 0, b => Bowl(b, Looks.Red, child ? .050f : .058f, .052f)); Put(q, new(.065f, .014f, -.03f), 0, b => Bowl(b, Looks.Celadon, .045f, .040f)); foreach (float d in (float[])[0, .010f]) q.Tube(Looks.Black, [new(-.09f, .034f, .092f + d), new(.10f, .034f, .094f + d * .4f)], t => .0036f - .0016f * t, null, 6); });
        Meal(Fire + new Vector3(.62f, 0, -.90f), .1f, false); Meal(Fire + new Vector3(-1.0f, 0, -.58f), 1.5f, true); Meal(Fire + new Vector3(1.0f, 0, -.44f), -1.5f, true);
        m.Tube(Looks.Cane, [Fire + new Vector3(-.36f, .014f, -.86f), Fire + new Vector3(-.24f, .014f, -.74f)], _ => .005f, null, 8); m.Tube(Looks.Steel, [Fire + new Vector3(-.24f, .014f, -.74f), Fire + new Vector3(-.21f, .015f, -.71f), Fire + new Vector3(-.205f, .028f, -.705f)], t => .0055f + .004f * t, null, 8, null, 0, true);
        Put(m, Fire + new Vector3(-1.05f, .012f, .32f), 0, q => q.Turned(Looks.Red, default, [new(0, 0), new(.004f, .006f), new(.030f, .030f), new(.031f, .038f), new(.008f, .044f), new(.004f, .070f), new(0, .071f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.15f)));
        Put(m, Fire + new Vector3(1.10f, .02f, .36f), .6f, q => { q.Lash(Looks.Straw, new(0, .02f, 0), Vector3.UnitX, .020f, .006f, 6); foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Straw, [new(0, .02f, 0), new(-.05f, .018f, s * .035f), new(-.10f, .008f, s * .05f)], _ => .010f, null, 7); q.Turned(Looks.Linen, new(.045f, .024f, 0), [new(0, -.022f), new(.018f, -.014f), new(.023f, 0), new(.018f, .015f), new(0, .022f)], null, 14); });
        Put(m, new(-1.75f, F, -1.95f), .2f, Lamp);
        // To the left one cooks and works: jars, tubs, a board with a knife, and the net that Isa mends when she cannot sleep.
        for (int i = 0; i < 4; i++) { float s = .58f - .09f * Dice(i + 520); Put(m, new(-X + .38f, F, -.75f + i * .56f), i, q => Jar(q, s, i != 2)); } Put(m, new(-X + .42f, F, 1.75f), .3f, q => Tub(q, .24f, .28f, false, .6f)); Put(m, new(-X + 1.05f, F, 2.15f), 1, q => Tub(q, .19f, .14f));
        Put(m, new(-2.9f, F, -Z + .30f), 0, q => { q.Timber(Looks.Hinoki, new(-.62f, .42f, 0), new(.62f, .42f, 0), .40f, .035f, Vector3.UnitZ, null, .001f); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Hinoki, new(.035f, .41f, .36f), new Vector3(s * .54f, .205f, 0)); q.Box(Looks.Clean, new(.46f, .030f, .24f), new Vector3(-.18f, .452f, .02f)); Broiled(q, new(-.34f, .485f, .03f), new(-.06f, .483f, .0f), Vector3.UnitZ, .030f, 9); q.Box(Looks.Steel, new(.19f, .032f, .003f), Matrix4x4.CreateRotationX(PI / 2) * Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(.22f, .442f, .06f), null, .001f); q.Tube(Looks.Hinoki, [new(.30f, .445f, .025f), new(.41f, .445f, -.02f)], _ => .010f, null, 8, null, 0, true); for (int i = 0; i < 4; i++) { int k = i; Put(q, new(.50f, .44f + i * .020f, -.09f), i, b => Bowl(b, k % 2 == 0 ? Looks.Bowl : Looks.Red, .062f, .052f)); } });
        foreach (float y in (float[])[F + 1.12f, F + 1.50f]) { m.Timber(Looks.Smoked, new(-X + .17f, y, -1.7f), new(-X + .17f, y, .8f), .24f, .024f, Vector3.UnitX, null, .002f); for (int i = 0; i < 8; i++) { int k = i + (int)(y * 40); float s = .10f + .10f * Dice(k + 540); if (Dice(k + 550) > .8f) continue; Put(m, new(-X + .17f, y + .012f, -1.55f + i * .31f), i, q => { if (k % 2 == 0) Jar(q, s, k % 4 == 0); else for (int h = 0; h < 3; h++) { int hh = h; Put(q, new(0, h * .020f, 0), h, b => Bowl(b, k % 3 == 0 ? Looks.Celadon : Looks.Bowl, .060f - .002f * hh, .050f)); } }); } }
        Hung(m, -X + Ken - .02f, -1.55f, .75f);
        // Straw mats round the fire, and what is wet on a line over the bedding: one grown, two small.
        foreach (var (a, b, w, d) in ((float, float, float, float)[])[(-.72f, -.05f, .92f, 1.9f), (2.42f, -.05f, .92f, 1.9f), (Fire.X, 1.14f, 1.9f, .92f), (Fire.X, -1.24f, 1.9f, .92f)]) m.Sheet(Looks.Mat, (u, v) => { float x = (u - .5f) * w, z = (v - .5f) * d, lift = .012f * Pow(Abs(u * 2 - 1), 16) * Maker.Wave(a * 3 + v * 2, b, 980); return new(a + x, F + .006f + .003f * Maker.Wave(x * 5 + a, z * 5, 981) + Max(0, lift), b + z); }, 26, 26, Vector3.UnitY, (u, v) => w > d ? new(v * d, u * w) : new(u * w, v * d), (u, v) => new(Vector3.One * (.80f + .12f * Maker.Wave(u * 3 + a, v * 3 + b, 982)), 1));
        m.Cord(Looks.Rope, .006f, new Vector3(X - .26f, F + 2.12f, -1.75f), new Vector3(X - .26f, F + 1.98f, .1f), new Vector3(X - .26f, F + 2.12f, 2.0f)); Put(m, new(X - .26f, F + 2.01f, -.85f), -PI / 2 + .05f, q => Jacket(q, 1, Looks.Indigo)); Put(m, new(X - .26f, F + 1.985f, .22f), -PI / 2 - .04f, q => Jacket(q, .64f, Looks.Hemp)); Put(m, new(X - .26f, F + 2.03f, 1.12f), -PI / 2 + .06f, q => Jacket(q, .55f, Looks.Indigo));
        // To the right one sleeps: bedding rolled up behind a chest, and the shelf of the house's god.
        Put(m, new(3.45f, F, -Z + .33f), 0, q => Chest(q, 1.30f, .92f, .44f)); Put(m, new(3.20f, F + .92f, -Z + .33f), .4f, q => Jar(q, .19f, false)); for (int i = 0; i < 3; i++) { int k = i; m.Sheet(i == 1 ? Looks.Hemp : Looks.Indigo, (u, v) => { float a = v * Tau, r = .135f * (1 + .05f * Maker.Wave(u * 5 + k, v * 4, 974)), q = Pow(Abs(u * 2 - 1), 8); return new(X - .36f - k % 2 * .24f + r * (1 - .35f * q) * 1.2f * Cos(a), F + .12f + (k == 2 ? .22f : 0) + r * (1 - .35f * q) * .88f * Sin(a), .62f + u * 1.55f); }, 26, 26, Vector3.UnitY, (u, v) => new(u * 1.55f, v * .85f), (u, v) => new(Vector3.One * (k == 1 ? .55f : 1), 1), (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(Cos(a), Sin(a), 0)) < 0 ? -n : n; }); }
        Put(m, new(.15f, F + 1.78f, -Z + .22f), 0, Farmhouse.Altar);
    }

    /// <summary>A small fish with its skin blistered, from tail to head.</summary>
    private static void Broiled(Maker m, Vector3 tail, Vector3 head, Vector3 side, float r, int seed)
    {
        var way = head - tail; var up = Vector3.Normalize(Vector3.Cross(way, side)); m.Sheet(Fish, (u, v) => { float a = v * Tau, t = u, fin = t < .14f ? (1 - t / .14f) : 0, body = Pow(Max(0, Sin(PI * Pow(Math.Clamp((t - .06f) / .94f, 0, 1), .75f))), .8f); return tail + way * t + side * (.006f * Sin(t * 9 + seed)) + up * Cos(a) * (r * body * 1.25f + r * fin * .9f + .002f) + side * Sin(a) * (r * body * .62f + .0014f); }, 34, 16, up, (u, v) => new(u * .25f, v * .1f), (u, v) => { float burnt = Math.Clamp(.5f + .9f * Maker.Wave(u * 9 + seed, v * 5, 975), 0, 1), gill = Exp(-Pow((u - .80f) * 40, 2)); return new(Vector3.Lerp(new(1.35f, 1.15f, .85f), new(.24f, .16f, .10f), burnt * .8f) * (1 - .6f * gill), 1); }, (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, up * Cos(a) + side * Sin(a)) < 0 ? -n : n; });
    }

    /// <summary>A net hung from a beam to dry, between those who eat and the jars. The fire draws it on the wall.</summary>
    private static void Hung(Maker m, float x, float z0, float z1)
    {
        const int rows = 26; float top = Plate + .10f; for (int s = -1; s <= 1; s += 2) for (int i = -12; i < 36; i++)
        {
            var line = new List<Vector3>(); for (int q = 0; q <= rows; q++) { float v = q / (float)rows, u = (i + s * q * .5f) / 24f; if (u is < 0 or > 1) continue; float fall = 1.75f + .35f * Sin(PI * u) + .10f * Maker.Wave(u * 6, 1, 983), pleat = .055f * Sin(u * 31) * (.35f + .65f * v) + .05f * Maker.Wave(u * 9, v * 3, 984); line.Add(new(x + pleat, top - v * fall, float.Lerp(z0, z1, u) + .03f * Cos(u * 31) * v)); }
            if (line.Count > 2) m.Tube(Looks.Rope, line.ToArray(), _ => .0042f, new(.70f, .54f, .40f), 3, null, i, false, .05f);
        }
        for (int i = 0; i < 9; i++) { float u = (i + .5f) / 9, fall = 1.75f + .35f * Sin(PI * u) + .10f * Maker.Wave(u * 6, 1, 983); m.Stone(Looks.Field, new(x + .055f * Sin(u * 31), top - fall - .02f, float.Lerp(z0, z1, u)), new(.045f, .06f, .045f), i, .4f, null, 8); }
    }

    /// <summary>A short jacket with its sleeves over a line.</summary>
    private static void Jacket(Maker m, float size, Look look)
    {
        // Body and sleeves hang in folds of their own. In front it is open, and a darker band runs along the edge.
        void Cloth(float x0, float x1, float drop, int s, int k) => m.Sheet(look, (u, v) => { float x = float.Lerp(x0, x1, u), side = Abs(x) / .62f; return new Vector3(x * (1 - .05f * v), -v * drop - .07f * side * side - .02f * v * Maker.Wave(x * 5, k, 986), s * (.010f + .045f * v) + (.030f * Sin(x * 17 + k + s) + .016f * Maker.Wave(x * 7, v * 2 + k, 985)) * v) * size; }, 18, 12, new(0, 0, s), (u, v) => new(float.Lerp(x0, x1, u) * size, v * drop * size), (u, v) => { float x = Abs(float.Lerp(x0, x1, u)); return new(Vector3.One * (1.10f - .30f * v) * (s > 0 && x < .075f ? .45f : 1), 1); });
        foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) { Cloth(e * .30f, e * (s > 0 ? .012f : 0), .84f, s, e + 3); Cloth(e * .29f, e * .62f, .37f, s, e * 2 + 9); }
    }

    /// <summary>A net in a heap with a needle in it. She has been at the same hole for a long time.</summary>
    private static void Mending(Maker m, Vector3 at)
    {
        float High(float x, float z) { float d = Sqrt(x * x * .7f + z * z * 1.3f) / .62f; return .20f * Max(0, 1 - d * d) * (1 + .35f * Maker.Wave(x * 5, z * 5, 976)) + .008f; }
        for (int s = 0; s < 2; s++) for (int i = 0; i < 26; i++) { var line = new Vector3[34]; float o = -.70f + i * .056f; for (int q = 0; q < 34; q++) { float t = -.75f + q * .0455f, x = s == 0 ? o + t * .55f : o - t * .55f, z = t * .72f; x += .05f * Maker.Wave(t * 4 + i * .4f, s * 7, 977); z += .05f * Maker.Wave(t * 4, i * .5f + s * 5, 978); float over = Sqrt(x * x * .7f + z * z * 1.3f); if (over > .66f) { x *= .66f / over; z *= .66f / over; } line[q] = at + new Vector3(x, High(x, z) + .003f * (q % 2), z); } m.Tube(Looks.Rope, line, _ => .0032f, new(.62f, .48f, .36f), 3, null, i, false, .05f); }
        for (int i = 0; i < 6; i++) { float a = i * .5f; m.Box(Looks.Hinoki, new(.05f, .10f, .035f), Matrix4x4.CreateRotationZ(1.4f) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(at + new Vector3(.62f * Cos(a), .03f, .50f * Sin(a)))); } m.Box(Looks.Clean, new(.19f, .006f, .022f), Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateRotationZ(.15f) * Matrix4x4.CreateTranslation(at + new Vector3(.12f, .235f, .1f)));
    }
    /// <summary>The net while nobody works on it.</summary>
    public static readonly House Heap = new("coast-net", (m, _, _) => Mending(m, new(-1.62f, F, .95f)), 1.2f);

    // ---------------------------------------------------------------- the seat too many

    private static void Water(Maker m, bool full)
    {
        // A wide pale bowl on a tray of its own, turned toward who will sit there. The water stands higher than the rim, and does not run over.
        const float r = .105f, high = .066f; m.Box(Looks.Black, new(.34f, .014f, .30f), new Vector3(0, .008f, 0), new(1.4f, 1.3f, 1.2f), .004f); foreach (int s in (int[])[-1, 1]) { m.Box(Looks.Black, new(.34f, .026f, .008f), new Vector3(0, .020f, s * .148f), null, .003f); m.Box(Looks.Black, new(.008f, .026f, .30f), new Vector3(s * .168f, .020f, 0), null, .003f); }
        if (!full) { Ring(m); return; }
        Put(m, new(0, .016f, 0), 0, q => Bowl(q, Looks.Bowl, r, high, new(1.5f, 1.46f, 1.38f)));
        m.Sheet(Brim, (u, v) => { float a = u * Tau, d = v * r * .985f; return new(d * Cos(a), .016f + high + .0030f * Sqrt(Max(0, 1 - v * v * v * v)) - .0008f, d * Sin(a)); }, 48, 14, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.30f, .33f, .34f), new(1, .97f, .92f), v * v * v), 1));
    }
    private static House Made(string part, Action<Maker> build) => new("coast-seat-" + part, (m, _, _) => build(m), 1.2f);
    private static readonly Vector3 Bowled = new(.44f, 0, -.13f);
    private static readonly House Waits = Made("waits", m => { Put(m, default, .3f, Seat); Put(m, Bowled, 0, q => Water(q, true)); });
    /// <summary>In the first light it is wet, and a few drops lie between it and the door.</summary>
    private static readonly House Wet = Made("wet", m =>
    {
        Put(m, default, .3f, q => { var dry = new Maker { At = q.At }; Seat(dry); q.Take(dry); q.Sheet(Damp, (u, v) => { float a = u * Tau, r = .205f * v * (1 + .10f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 979)); return new(r * Cos(a) + .01f, .0375f + .003f * Abs(Sin(PI * v * 9.6f)) - .012f * v * v * v * v - .008f * Exp(-r * r * 90), r * Sin(a)); }, 64, 26, Vector3.UnitY, (u, v) => new(u * 1.3f, v * 1.1f)); }); Put(m, Bowled, 0, q => Water(q, true));
        for (int i = 0; i < 26; i++) { float t = Dice(i + 600), s = .007f + .020f * Dice(i + 610) * Dice(i + 640), x = -.02f - .10f * t + .20f * (Dice(i + 620) - .5f), z = .22f + t * 1.55f, lap = z + Spare.Z > Z ? -.03f : 0; m.Sheet(Drop, (u, v) => { float a = u * Tau, r = s * v * (1 + .18f * Sin(a * 2 + i)); return new(x + r * Cos(a), lap + .0012f + .0022f * (1 - v * v), z + r * 1.2f * Sin(a)); }, 14, 4, Vector3.UnitY, (u, v) => new(u, v)); }
    });
    /// <summary>Before the children wake somebody turns it over.</summary>
    private static readonly House Turned = Made("turned", m => { Put(m, new(0, .045f, 0), 1.1f, Seat, PI - .02f); Put(m, Bowled, .05f, q => Water(q, false)); });

    /// <summary>Makes one part that is missing.</summary>
    public static bool Ahead() => Home.House.Beside() || Panes.Beside() || Waits.Beside() || Wet.Beside() || Turned.Beside() || Upturned.Beside() || Crab.Beside() || Heap.Beside();

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float hour = w.Hour;
        float far = Vector3.Distance(canvas.Eye, Home.On(0, F, 0)); if (far > 260) return; if (hour is > 16.4f or < 7) Panes.Draw(canvas, Home.Place, RenderPass.Color, light: Homestead.Glow(canvas));
        // The boards of the floor have gaps, and her fire shines through them on the sand between the stilts. Through the window in the back it looks out toward the hills.
        if (far < 60 && hour is > 17.2f or < 6) { float t = canvas.Time, flicker = 1 + .08f * Sin(t * 8.7f) + .06f * Sin(t * 20.3f), seen = Math.Clamp((60 - far) / 12, 0, 1); canvas.Lights.Add(LocalLight.Point(Home.On(Fire.X * .5f, .55f, -.4f), new Vector3(1, .46f, .17f) * (.8f * flicker * seen), 7.5f, false) with { Falloff = 1.2f, Scatter = .1f, Specular = .2f }); Hatch.Draw(canvas, Home.Place, RenderPass.Color, light: Homestead.Glow(canvas)); canvas.Lights.Add(LocalLight.Spot(Home.On(X - 1.5f * Ken, F + 1.4f, -Z - .25f), new Vector3(1, .52f, .21f) * (3f * flicker * seen), 11, Vector3.Normalize(Home.On(0, -.62f, -1) - Home.On(0, 0, 0)), .35f, .95f) with { Falloff = 1.1f, Scatter = .1f, Specular = .2f }); }
        if (far < 24) { Tags.Morning(canvas, w); Tags.Draw(canvas, w); } if (far < 24) (hour is > 4.5f and < 6.2f ? Wet : Day(hour) ? Turned : Waits).Draw(canvas, Matrix4x4.CreateTranslation(Spare) * Home.Place); if (far < 24 && Day(hour)) Lifted(canvas, w);
        if (far < 140) for (int i = 0; i < 2; i++) { var one = (_smoke ??= [.. new[] { -1, 1 }.Select(s => new ParticleEmitter(EffectLibrary.Smoke(.45f, .36f).Layers[0].Effect, 37 + (uint)s, Home.On(s * (Reed.Top - .1f), Reed.Gable + .5f, 0), 0))])[i]; one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }
    private static ParticleEmitter[]? _smoke;
}
