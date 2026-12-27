using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>
/// Inside the house in Momiji in which nobody lives: an earth floor where Sohei made paper, a step, and one room with a board on which a game has stopped. Behind the board a wall of paper doors,
/// old and torn. X runs along the front of the house, Z out to the street, and Y is 0 on the street, all from the middle of the house.
/// </summary>
internal static class PaperHouse
{
    private const float Ken = Farmhouse.Ken;
    /// <summary>The floor, the edge of the step, the wall of paper behind the board, and how far the side walls are from the middle.</summary>
    public const float F = .45f, Edge = 1.75f, Wall = -1.95f, X = 2.7f, Front = 3.44f, Lintel = 2.24f, High = 2.66f, Back = -3.3f;
    /// <summary>The middle of the board, how high it is, and how far two of its lines are apart.</summary>
    public static readonly Vector3 Board = new(-.35f, F, -.55f); public const float Top = .285f, Across = .0222f, Along = .0238f;
    public static readonly Vector3 Mine = new(-.35f, F, .23f), His = new(-.35f, F, -1.28f), Lamp = new(.62f, F, -1.02f), Jar = new(-1.42f, F, -1.05f);
    private static float Dice(int k) => Maker.Dice(k, 5200);

    public static Homestead Home => _home ??= Make(); private static Homestead? _home;
    private static Homestead Make() { var at = Momiji.On(33, -26); return new() { House = Room, At = at with { Y = 0 }, Turn = Momiji.Toward(1), Near = 9, Room = new(X, 0, 2.7f), Daylit = .42f, Moonlit = .60f, Window = new(-1.0f, 1.86f, 2.75f), Walls = Boxes, Step = 1.1f }; }
    public static Vector3 On(float x, float y, float z) => Home.On(x, y, z);
    public static Vector3 On(Vector3 p) => Home.On(p.X, p.Y, p.Z);
    /// <summary>A point of the world in the measures of the house.</summary>
    public static Vector3 In(Vector3 world) { var d = world - Home.On(0, 0, 0); var (s, c) = Exact.SinCos(Home.Turn); return new(d.X * c - d.Z * s, d.Y, d.X * s + d.Z * c); }
    public static bool Within(Vector3 p) => Abs(p.X) < X && p.Z is > Wall and < 3.5f && p.Y is > -.5f and < 3;
    /// <summary>Where no tree stands, and where not even grass grows.</summary>
    public static bool Clear(Vector3 p) => Exact.Far(p, Home.At) < 9.5f; public static bool Trodden(Vector3 p) { var o = Home.At; var (s, c) = Exact.SinCos(Home.Turn); float dx = p.X - o.X, dz = p.Z - o.Z, x = dx * c - dz * s, z = dx * s + dz * c; return Math.Abs(x) < 4.4f && z is > -4.4f and < 5.2f || Math.Abs(x + 1.2f - (z - 5) * .12f) < .55f && z is >= 5 and < 16; }
    /// <summary>A place on the board, from the player's left and from the far side, 0 to 18.</summary>
    public static Vector3 Point(int x, int y, float up = 0) => Board + new Vector3((x - 9) * Across, Top + up, (y - 9) * Along);

    private static readonly House Room = new("paper-room", (m, fine, _) => { m.Spare = m.Across = true; Earth(m); Walls(m); Floor(m); Doors(m); Trade(m, fine); }, 5) { Plain = 14, Casts = 0b0001 },
        Table = new("paper-board", (m, _, _) => { m.Spare = true; Goban(m); }, 1) { Casts = 0b0001 }, Shine = new("paper-lamp", (m, _, _) => Put(m, Lamp, .3f, Things.Lamp), 1);
    private static Townhouse Outside => new(2560, [Opening.Bars, Opening.Door, Opening.Bars, Opening.Bars]) { Opens = true, Boards = Looks.Sootboard, Worn = true, Sturdy = true };
    /// <summary>The house from outside, dark at every hour, and the leaf of its door.</summary>
    public static readonly House Shell = new("paper-shell", (m, fine, _) => { var h = Outside; h.Coarse = m.Coarse; Maker day = new(), night = new(); h.Build(m, fine, day, night); m.Take(day); Drying(m, fine); }, 6) { Plain = 26, Casts = 0b0111 },
        Slide = new("paper-slide", (m, _, _) => { Maker day = new(), night = new(); Outside.Leaf(m, day, night, 1, 0); m.Take(day); }, 2) { Casts = 0b0001 };
    public static IEnumerable<House> All => [Shell, Slide, Room, Table, Shine];

    /// <summary>Whether somebody can see into it from here.</summary>
    public static bool Shows(Canvas canvas, ProjectGame w) { var p = In(canvas.Eye); return Within(p) || PaperEyes.Slid(w) && p.Z > 3 && Abs(p.X) < 14 && p.Z < 22; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var at = Home.Place; Room.Draw(canvas, at); Table.Draw(canvas, at); bool burns = PaperEyes.Burns(w); Shine.Draw(canvas, at, RenderPass.Color, false, 0, burns ? 1 : .8f); if (!burns) return;
        float t = canvas.Time, flicker = 1 + .05f * Sin(t * 8.7f) * Sin(t * 2.9f) + .03f * Sin(t * 21); canvas.Lights.Add(LocalLight.Point(On(Lamp + new Vector3(0, .36f, 0)), new Vector3(1, .58f, .26f) * .34f * flicker, 7.5f, true) with { Falloff = 1.25f, Scatter = .1f });
    }

    private static IEnumerable<(Vector3, Vector3, float, Vector3)> Boxes()
    {
        Vector3 clay = new(.34f, .27f, .20f), wood = new(.20f, .13f, .08f), mat = new(.42f, .36f, .22f), paper = new(.55f, .48f, .37f), earth = new(.16f, .12f, .09f);
        foreach (int s in (int[])[-1, 1]) yield return (new(s * (X + .06f), 1.35f, .7f), new(.12f, 2.8f, 5.6f), 0, clay);
        yield return (new(0, 1.35f, Wall - .06f), new(X * 2, 2.8f, .10f), 0, paper); yield return (new(-2.25f, 1.3f, 3.52f), new(.9f, 2.8f, .1f), 0, clay); yield return (new(1.35f, 1.3f, 3.52f), new(2.7f, 2.8f, .1f), 0, clay); yield return (new(-.9f, 2.5f, 3.52f), new(1.8f, .5f, .1f), 0, clay);
        yield return (new(0, F / 2, (Wall + Edge) / 2), new(X * 2, F, Edge - Wall), 0, mat); yield return (new(0, -.06f, 2.65f), new(X * 2, .12f, 1.8f), 0, earth); yield return (new(0, High + .06f, .8f), new(X * 2, .1f, 5.6f), 0, wood);
    }

    /// <summary>What one bumps into: the outer walls with a gap for the door, the step, the board and the wall of paper.</summary>
    public static void Solids(Plan plan)
    {
        var at = Home; var h = Outside;
        void Box(float x0, float x1, float z0, float z1, float low, float high) => at.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); float x = h.X + .05f, z = h.Z;
        Box(-x, -X, -z, z, -.3f, h.Plate); Box(X, x, -z, z, -.3f, h.Plate); Box(-X, X, -z - .05f, Wall, -.3f, h.Plate); Box(-X, -1.78f, z - .16f, z + .05f, -.3f, h.Plate); Box(-.86f, X, z - .16f, z + .05f, -.3f, h.Plate); Box(-1.78f, -.86f, z - .16f, z + .05f, 2.2f, h.Plate);
        Box(-X, X, Wall, Edge, -.3f, F); Box(-1.9f, -.6f, Edge, Edge + .42f, -.3f, .23f); Box(-X, X, z - .30f, z + .10f, -.3f, .16f);
        Box(Board.X - .23f, Board.X + .23f, Board.Z - .24f, Board.Z + .24f, F, F + Top); Box(Lamp.X - .12f, Lamp.X + .12f, Lamp.Z - .12f, Lamp.Z + .12f, F, F + .7f); Box(.75f, X, 2.15f, 3.3f, -.3f, .78f); Box(1.98f, X, -.86f, -.36f, F, F + .2f);
    }

    // ---------------------------------------------------------------- the room

    /// <summary>Outside boards lean on the wall, on which his last sheets were to dry. They have hung there since.</summary>
    private static void Drying(Maker m, Maker fine)
    {
        for (int k = 0; k < 7; k++)
        {
            float x = k < 5 ? .42f + k * .60f : -3.35f + (k - 5) * .62f, lean = .30f + .10f * Dice(k + 300), z = 3.60f + lean + .20f, high = 1.72f + .10f * Dice(k + 310), roll = .05f * (Dice(k + 320) - .5f); var foot = new Vector3(x, .02f, z + .16f); var top = new Vector3(x + roll, high, 3.60f + .24f); var up = Vector3.Normalize(top - foot); var front = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, up)); if (front.Z < 0) front = -front;
            m.Timber(Looks.Rubbed, foot, top, .47f, .024f, Vector3.UnitX, new Vector3(1.1f, .98f, .85f) * (.7f + .3f * Dice(k + 330)), .002f); if (m.Coarse) continue;
            for (int s = 0; s < 2; s++)
            {
                float from = .16f + s * .78f, gone = Dice(k * 2 + s + 340); int own = k * 2 + s; if (gone > .82f) continue; Vector3 At(float u, float v) { float loose = Pow(Max(0, v - .45f - .35f * gone) / .5f, 2) * (.10f + .16f * gone); return foot + up * (from + .66f * (1 - v)) + new Vector3((u - .5f) * .40f, 0, 0) + front * (.0145f + loose * (.6f + .4f * Sin(u * 5 + own)) + .002f * Maker.Wave(u * 6, v * 9, (uint)(5340 + own))); }
                fine.Sheet(Looks.Sheet, At, 8, 12, front, (u, v) => new(u, v), (u, v) => new(new Vector3(.62f, .56f, .45f) * (.8f + .3f * Maker.Wave(u * 3 + own, v * 4, 5341)) * (1 - .35f * v), 1), null, (u, v) => gone > .35f && v > .80f + .13f * Maker.Wave(u * 7 + own, 1, 5342));
            }
        }
    }

    private static Vector4 Smoke(Vector3 p, uint seed) { float w = .5f + .5f * Maker.Wave(p.X * 1.3f + p.Z * 1.7f, p.Y * 1.5f, seed), low = Exp(-Max(0, p.Y - F) * 3.2f); return new(new Vector3(.92f, .84f, .74f) * (.80f + .30f * w) * (1 - .10f * p.Y) * (1 - .22f * low), 1); }

    private static void Walls(Maker m)
    {
        // Loam on both sides, a post for each bay, and a rail at the height of the doors.
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Room, (u, v) => new(s * X, float.Lerp(-.05f, High, v), float.Lerp(Wall, Front, u)), 30, 14, new(-s, 0, 0), (u, v) => new(u * 5.4f + s, -v * 2.7f), (u, v) => Smoke(new(s * X, float.Lerp(0, High, v), float.Lerp(Wall, Front, u)), 5201));
            for (int i = 0; i < 4; i++) { float z = Wall + .04f + i * 1.8f; m.Timber(Looks.Smoked, new(s * (X - .02f), 0, z), new(s * (X - .02f), High, z), .12f, .12f, Vector3.UnitZ, null, .004f, default, .009f); }
            m.Timber(Looks.Smoked, new(s * (X - .035f), Lintel, Wall), new(s * (X - .035f), Lintel, Edge), .05f, .11f, Vector3.UnitY, null, .003f);
        }
        // The front from within: loam, paper behind the bars, and the gap in which the door slides.
        void Piece(float a, float b, float low, float high) => m.Sheet(Looks.Room, (u, v) => new(float.Lerp(a, b, u), float.Lerp(low, high, v), Front), Math.Max(2, (int)((b - a) / .18f)), Math.Max(2, (int)((high - low) / .2f)), -Vector3.UnitZ, (u, v) => new(float.Lerp(a, b, u), -float.Lerp(low, high, v)), (u, v) => Smoke(new(float.Lerp(a, b, u), float.Lerp(low, high, v), Front), 5202));
        Piece(-X, -1.78f, -.05f, High); Piece(-1.78f, 0, 2.18f, High); Piece(0, X, -.05f, .66f); Piece(0, X, 2.16f, High); foreach (float x in (float[])[-1.80f, .02f, 1.8f]) m.Timber(Looks.Smoked, new(x, 0, Front - .02f), new(x, High, Front - .02f), .13f, .10f, Vector3.UnitX, null, .004f);
        for (int i = 0; i < 2; i++) Farmhouse.Paper(m, new Farmhouse.Bay(new(1.78f + i * .9f, 0, Front), -Vector3.UnitX, -Vector3.UnitZ), .02f, .66f, .86f, 1.5f, .01f, 3, 5, 0, 5210 + i); Farmhouse.Paper(m, new Farmhouse.Bay(new(.88f, 0, Front), -Vector3.UnitX, -Vector3.UnitZ), .02f, .66f, .84f, 1.5f, .01f, 3, 5, 0, 5214);
        m.Timber(Looks.Smoked, new(-1.8f, 2.19f, Front - .03f), new(X, 2.19f, Front - .03f), .10f, .08f, Vector3.UnitZ, null, .003f); m.Timber(Looks.Cedar, new(0, .64f, Front - .03f), new(X, .64f, Front - .03f), .09f, .05f, Vector3.UnitZ, new(.7f, .6f, .5f), .002f); m.Timber(Looks.Floor, new(-1.74f, .13f, Front), new(-.02f, .13f, Front), .26f, .07f, Vector3.UnitZ, new(1.1f, 1, .9f), .003f);
        // Above: boards black with smoke, beams across, and one that runs the other way.
        for (int i = 0; i < 18; i++) m.Timber(Looks.Sootboard, new(-X + .15f + i * .30f, High + .02f, Wall - .05f), new(-X + .15f + i * .30f, High + .02f, Front), .296f, .02f, Vector3.UnitX, new Vector3(1.2f, 1.08f, .95f) * (.7f + .5f * Dice(i)), .0002f); for (int i = 0; i < 7; i++) m.Log(Looks.Smoked, new(-X, High - .06f, Wall + .35f + i * .82f), new(X, High - .05f, Wall + .33f + i * .82f), .052f, .046f, default, null, .04f, 9);
        // The strokes on the post beside the board: two rows, one for each of them. On the right row the last one was cut with a harder hand.
        float px = X - .085f; for (int row = 0; row < 2; row++) for (int i = 0; i < 46; i++) { float y = F + .52f + i * .0165f + (i / 5) * .009f, z = Wall + 1.80f + (row == 0 ? .012f : .064f); if (row == 0 && i == 45) continue; bool hard = i == 45; m.Timber(Looks.Comb, new(px, y, z), new(px, y + .003f * (Dice(i + row * 60) - .5f), z + .036f), hard ? .0062f : .0034f, .003f, Vector3.UnitY, hard ? new(2.2f, 1.7f, 1.2f) : new(1.0f, .8f, .62f), .0001f); }
    }

    private static void Earth(Maker m)
    {
        // Trodden earth, damp for thirty years from wet paper, and the stone on which one takes off the shoes.
        m.Sheet(Looks.Loam, (u, v) => { float x = float.Lerp(-X, X, u), z = float.Lerp(Edge - .05f, Front + .02f, v); return new(x, .020f + .010f * Maker.Wave(x * 2, z * 2, 5203) - .012f * Exp(-Pow((x + 1.3f) * 1.6f, 2)), z); }, 30, 12, Vector3.UnitY, (u, v) => new(u * 5.4f, v * 1.8f), (u, v) => new(new Vector3(.62f, .56f, .50f) * (.75f + .3f * Maker.Wave(u * 7, v * 3, 5204)), 1));
        m.Slab(Looks.Granite, new(-1.25f, .11f, Edge + .21f), new(1.25f, .24f, .40f), 0, new(.80f, .76f, .72f), 5, p => .010f * Exp(-p.X * p.X * 9)); m.Timber(Looks.Smoked, new(-X, F - .06f, Edge - .01f), new(X, F - .06f, Edge - .01f), .14f, .13f, Vector3.UnitZ, new(1.2f, 1.1f, 1), .004f); m.Flat(Looks.Dark, new(-X, 0, Edge - .03f), new(X * 2, 0, 0), new(0, F, 0), Vector3.UnitZ);
        // His sandals, side by side on the stone, and the second pair of prints in the dust next to them.
        for (int i = 0; i < 2; i++) Put(m, new(-.86f + i * .105f, .232f, Edge + .20f), PI / 2 + .04f * i, q => Sandal(q, .235f));
    }

    private static void Floor(Maker m)
    {
        // A strip of boards at the edge, then mats. In front of the board two hollows, where two people knelt every evening for eleven years.
        for (int i = 0; i < 3; i++) m.Timber(Looks.Floor, new(-X, F - .018f, Edge - .10f - i * .148f), new(X, F - .018f, Edge - .10f - i * .148f), .146f, .036f, Vector3.UnitZ, new Vector3(1.0f, .88f, .76f) * (.8f + .3f * Dice(i + 30)), .0015f);
        float from = Edge - .47f; void Mat(float x, float z, float wide, float deep, int k)
        {
            bool turned = wide < deep; float Hollow(float px, float pz) { float d = 0; foreach (var at in (Vector3[])[Mine, His]) d += Exp(-(Pow((px - at.X) / .24f, 2) + Pow((pz - at.Z) / .19f, 2))); return -.012f * d; }
            m.Sheet(Looks.Tatami, (u, v) => { float px = x + u * wide, pz = z + v * deep; return new(px, F + .002f + Hollow(px, pz), pz); }, (int)(wide * 14), (int)(deep * 14), Vector3.UnitY, (u, v) => turned ? new(v * deep, u * wide) : new(u * wide, v * deep), (u, v) => { float px = x + u * wide, pz = z + v * deep, worn = Clamp01(-Hollow(px, pz) * 70); return new(new Vector3(.80f, .71f, .50f) * (.80f + .18f * Dice(k + 40) + .10f * Maker.Wave(px * 3, pz * 3, 5205)) * (1 + .28f * worn), 1); });
            foreach (int s in (int[])[0, 1]) { if (turned) m.Box(Looks.Border, new(.030f, .007f, deep), new Vector3(x + (s == 0 ? .015f : wide - .015f), F + .002f, z + deep / 2), new(.8f, .8f, .8f), .002f); else m.Box(Looks.Border, new(wide, .007f, .030f), new Vector3(x + wide / 2, F + .002f, z + (s == 0 ? .015f : deep - .015f)), new(.8f, .8f, .8f), .002f); }
        }
        float d = (from - Wall) / 2; Mat(-X, Wall, .9f, d * 2, 0); Mat(-1.8f, Wall, 1.8f, d, 1); Mat(-1.8f, Wall + d, 1.8f, d, 2); Mat(0, Wall, 1.8f, d, 3); Mat(0, Wall + d, 1.8f, d, 4); Mat(1.8f, Wall, .9f, d * 2, 5);
    }
    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);

    /// <summary>Six doors of paper behind the board. The paper itself is <see cref="PaperEyes"/>' affair, so there is only the wood.</summary>
    private static void Doors(Maker m)
    {
        m.Timber(Looks.Smoked, new(-X, Lintel + .03f, Wall + .01f), new(X, Lintel + .03f, Wall + .01f), .14f, .10f, Vector3.UnitY, null, .003f); m.Sheet(Looks.Room, (u, v) => new(float.Lerp(-X, X, u), float.Lerp(Lintel + .07f, High, v), Wall - .01f), 24, 4, Vector3.UnitZ, (u, v) => new(u * 5.4f, -v * .4f), (u, v) => Smoke(new(float.Lerp(-X, X, u), Lintel + .2f * v, Wall), 5206)); m.Timber(Looks.Floor, new(-X, F + .004f, Wall + .01f), new(X, F + .004f, Wall + .01f), .12f, .03f, Vector3.UnitZ, new(.95f, .85f, .74f), .002f);
        // Behind everything lies wood, as thick as a hand, so that neither the sun nor the moon finds a gap.
        void Shut(float x0, float x1, float y0, float y1, float z0, float z1) => m.Box(Looks.Sooty, new(x1 - x0, y1 - y0, z1 - z0), new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(.12f, .10f, .09f), 0);
        Shut(-X - .16f, X + .16f, -.2f, High + .2f, Wall - .30f, Wall - .16f); foreach (int s in (int[])[-1, 1]) Shut(s < 0 ? -X - .16f : X + .02f, s < 0 ? -X - .02f : X + .16f, -.2f, High + .2f, Wall - .3f, Front + .06f); Shut(-X - .16f, X + .16f, High + .035f, High + .2f, Wall - .3f, Front + .06f); Shut(-X, X, F - .30f, F - .03f, Wall - .3f, Edge - .05f); Shut(-X, X, -.22f, -.03f, Edge - .1f, Front + .1f);
        for (int i = 0; i < Doors_; i++)
        {
            var (x, z) = Leaf(i); var wood = new Vector3(.50f, .39f, .29f) * (.85f + .25f * Dice(i + 70)); float y = F + .02f, h = Lintel - F - .03f;
            foreach (float u in (float[])[Rim / 2, Wide - Rim / 2]) m.Timber(Looks.Hinoki, new(x + u, y, z), new(x + u, y + h, z), Rim, .028f, Vector3.UnitX, wood, .0008f); foreach (float v in (float[])[.03f, h - .022f, Foot]) m.Timber(Looks.Hinoki, new(x + Rim, y + v, z), new(x + Wide - Rim, y + v, z), v == Foot ? .036f : .055f, .027f, Vector3.UnitY, wood, .0008f);
            m.Timber(Looks.Hinoki, new(x + Wide / 2, y + .05f, z - .004f), new(x + Wide / 2, y + Foot - .016f, z - .004f), Wide - Rim * 2, .008f, Vector3.UnitX, wood * .8f, .0006f);
            for (int c = 1; c < Cells; c++) { float u = Rim + (Wide - 2 * Rim) * c / Cells; m.Timber(Looks.Hinoki, new(x + u, y + Foot, z + .004f), new(x + u, y + h - .05f, z + .004f), .0120f, .016f, Vector3.UnitX, wood, .0004f); }
            for (int r = 1; r < Rows; r++) { float v = Foot + (h - .05f - Foot) * r / Rows; m.Timber(Looks.Hinoki, new(x + Rim, y + v, z + .006f), new(x + Wide - Rim, y + v, z + .006f), .0120f, .014f, Vector3.UnitY, wood, .0004f); }
        }
    }
    public const int Doors_ = 6, Cells = 4, Rows = 6; private const float Wide = .912f, Rim = .032f, Foot = .30f;
    private static (float X, float Z) Leaf(int i) => (-X + .02f + i * .894f, Wall + (i % 2 == 0 ? .030f : -.004f));
    /// <summary>One window of paper between the bars: its lower left corner and how large it is.</summary>
    public static (Vector3 At, Vector2 Size) Cell(int leaf, int across, int up)
    {
        var (x, z) = Leaf(leaf); float w = (Wide - 2 * Rim) / Cells, h = (Lintel - F - .03f - .05f - Foot) / Rows; return (new(x + Rim + across * w, F + .02f + Foot + up * h, z - .003f), new(w, h));
    }

    // ---------------------------------------------------------------- what he left

    private static void Trade(Maker m, Maker fine)
    {
        // The trough in which he dipped his screens. The water has dried up, and the last sheet with it.
        float tx = 1.72f, tz = 2.72f; var wet = new Vector3(.62f, .52f, .42f); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Damp, new(tx - .88f, .56f, tz + s * .46f), new(tx + .88f, .56f, tz + s * .46f), .42f, .045f, Vector3.UnitY, wet, .004f); m.Timber(Looks.Damp, new(tx + s * .88f, .56f, tz - .46f), new(tx + s * .88f, .56f, tz + .46f), .42f, .045f, Vector3.UnitY, wet, .004f); foreach (int t in (int[])[-1, 1]) m.Timber(Looks.Damp, new(tx + s * .78f, 0, tz + t * .40f), new(tx + s * .78f, .5f, tz + t * .40f), .08f, .08f, null, wet, .004f); }
        m.Flat(Looks.Damp, new(tx - .87f, .40f, tz - .45f), new(1.74f, 0, 0), new(0, 0, .90f), Vector3.UnitY, new(.45f, .38f, .32f), 6, 4, .006f); m.Sheet(Looks.Sheet, (u, v) => new(tx - .62f + u * .8f, .418f + .035f * Pow(Abs(u * 2 - 1), 3) + .03f * Pow(Abs(v * 2 - 1), 3) * (.5f + Dice((int)(u * 5))), tz - .3f + v * .55f), 14, 10, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.72f, .62f, .46f, 1));
        // The screen lies across it, and a pile of sheets under a stone waits for a buyer.
        for (int i = 0; i < 2; i++) { foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Hinoki, new(tx - .45f + i * .50f, .80f + .05f * i, tz + s * .30f), new(tx + .27f + i * .50f, .80f + .03f * i, tz + s * .30f), .035f, .025f, Vector3.UnitZ, new(.7f, .56f, .43f), .001f); m.Timber(Looks.Hinoki, new(tx - .09f + s * .36f + i * .50f, .80f + .04f * i, tz - .30f), new(tx - .09f + s * .36f + i * .50f, .80f + .04f * i, tz + .30f), .035f, .025f, Vector3.UnitX, new(.7f, .56f, .43f), .001f); } }
        for (int i = 0; i < 26; i++) { int k = i; float y = F + i * .0062f; m.Sheet(Looks.Sheet, (u, v) => new(2.02f + u * .60f + .012f * (Dice(k + 100) - .5f), y + .006f * Pow(Abs(u * 2 - 1), 6) * Dice(k + 130), -.82f + v * .42f + .012f * (Dice(k + 160) - .5f)), 6, 4, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(new Vector3(.92f, .84f, .68f) * (.8f + .2f * Dice(k + 190)), 1)); } m.Stone(Looks.Field, new(2.32f, F + .195f, -.62f), new(.17f, .10f, .13f), .7f, .4f, new(.7f), 14);
        // The last sheets that he made still hang to dry along the wall, as long as doors, and beside them his coat and his hat.
        m.Bamboo(Looks.Bamboo, new(-X + .16f, 2.22f, -1.55f), new(-X + .16f, 2.24f, 1.45f), .016f, new(.8f, .7f, .55f), 8);
        for (int i = 0; i < 3; i++) { int k = i; float z = -1.12f + i * .74f, l = 1.32f - .16f * i; m.Sheet(Looks.Sheet, (u, v) => new(-X + .19f + .030f * Sin(u * 5 + k * 2) * v + .05f * v * v * (k == 1 ? 1 : .3f), 2.225f - v * l, z + (u - .5f) * .60f), 10, 14, Vector3.UnitX, (u, v) => new(u * .6f, v * l), (u, v) => new(new Vector3(1.08f, .98f, .78f) * (.86f + .12f * Maker.Wave(u * 3 + k, v * 4, 5209) - .10f * v), 1)); }
        Put(m, new(X - .10f, 1.98f, 1.12f), -PI / 2, q => Three.Robe(q, Looks.Indigo, new(1.5f, 1.45f, 1.35f), .86f, 7, 1.12f)); m.Tube(Looks.Smoked, [new(X, 1.96f, 1.12f), new(X - .13f, 1.99f, 1.12f)], _ => .012f, null, 7, null, 0, true); Put(m, new(X - .05f, 1.86f, .50f), -PI / 2, Hat);
        // Bundles of mulberry bark hang from the beam.
        for (int b = 0; b < 4; b++) { float x = .55f + b * .52f, z = 3.05f; fine.Cord(Looks.Hemp, .004f, new(x, High - .1f, z), new(x, 2.28f, z)); for (int i = 0; i < 34; i++) { float a = i * 2.4f, r = .055f * Sqrt(i / 34f); fine.Stalk(Looks.Straw, new(x + Cos(a) * r * .5f, 2.30f, z + Sin(a) * r * .5f), new(x + Cos(a) * r * 1.6f, 1.80f - .10f * Dice(i + b * 40), z + Sin(a) * r * 1.6f), .013f, new Vector3(.62f, .47f, .32f) * (.6f + .5f * Dice(i + b * 40 + 9)), new(.01f, 0, 0)); } }
        // Two cushions, both worn. Dust lies on the nearer one. On the other one there is none, and nobody says why.
        foreach (var (at, old) in ((Vector3, bool)[])[(Mine, true), (His, false)]) m.Sheet(Looks.Indigo, (u, v) => { float px = u * 2 - 1, pz = v * 2 - 1, e = Max(0, 1 - Pow(Abs(px), 5)) * Max(0, 1 - Pow(Abs(pz), 5)), dip = Exp(-(px * px + pz * pz) * 3); return at + new Vector3(px * .25f, .004f + (old ? .030f : .034f) * Sqrt(e) - .013f * dip + .003f * Maker.Wave(px * 5, pz * 5, 5207), pz * .24f); }, 22, 22, Vector3.UnitY, (u, v) => new(u * .5f, v * .5f), (u, v) => { float r = (u - .5f) * (u - .5f) + (v - .5f) * (v - .5f); return new((old ? new Vector3(2.5f, 2.0f, 1.55f) : new Vector3(1.0f, .95f, .95f)) * (.85f + .5f * Exp(-r * 22)), 1); });
        // The wine: a jar, and two cups. One is empty. The other was filled, and dried up like that.
        Put(m, Jar, 0, q => Things.Jar(q, .20f, false)); foreach (int s in (int[])[0, 1]) { var at = Jar + new Vector3(.20f + s * .13f, 0, .10f - s * .17f); m.Turned(Looks.Bowl, at, [new(0, .005f), new(.017f, .004f), new(.018f, 0), new(.020f, .001f), new(.036f, .020f), new(.040f, .032f), new(.037f, .032f), new(.033f, .020f), new(0, .009f)], new(.86f, .80f, .70f), 22); if (s == 1) m.Turned(Looks.Rubbed, at + new Vector3(0, .0165f, 0), [new(0, 0), new(.029f, 0), new(.031f, .003f)], new(.30f, .13f, .06f), 18); }
        // The two bowls for the stones.
        foreach (var (x, z) in ((float, float)[])[(Board.X + .34f, Board.Z + .20f), (Board.X - .34f, Board.Z - .22f)]) m.Turned(Looks.Pillar, new(x, F, z), [new(0, .008f), new(.045f, 0), new(.066f, .022f), new(.072f, .050f), new(.062f, .078f), new(.055f, .080f), new(.058f, .056f), new(.050f, .045f), new(0, .044f)], new(.9f, .7f, .5f), 26);
        for (int i = 0; i < 60; i++) { bool white = i % 2 == 0; float a = i * 2.4f, r = .046f * Sqrt(Dice(i + 220)); var at = new Vector3(white ? Board.X - .34f : Board.X + .34f, F + .048f + .010f * Dice(i + 250), white ? Board.Z - .22f : Board.Z + .20f) + new Vector3(Cos(a) * r, 0, Sin(a) * r); Stone(fine, at, white); }
    }
    /// <summary>A lens of slate or of shell.</summary>
    public static void Stone(Maker m, Vector3 at, bool white) => m.Turned(white ? Looks.Celadon : Looks.Black, at, [new(0, 0), new(.0060f, .0006f), new(.0098f, .0030f), new(.0104f, .0043f), new(.0098f, .0056f), new(.0060f, .0080f), new(0, .0086f)], white ? new(1.9f, 1.65f, 1.85f) : new(1.1f), 14);

    private static void Goban(Maker m)
    {
        // One block of kaya on four feet like buds, yellow once and now the colour of honey, black where hands reached over it.
        float wx = .212f, wz = .227f; m.Box(Looks.Rubbed, new(wx * 2, .165f, wz * 2), new Vector3(Board.X, F + Top - .0825f, Board.Z), new(1.35f, 1.08f, .74f), .004f); m.Flat(Looks.Rubbed, new(Board.X - wx + .004f, F + Top + .00005f, Board.Z - wz + .004f), new(wx * 2 - .008f, 0, 0), new(0, 0, wz * 2 - .008f), Vector3.UnitY, new(1.45f, 1.27f, .98f)); foreach (int s in (int[])[-1, 1]) foreach (int t in (int[])[-1, 1]) m.Turned(Looks.Pillar, new(Board.X + s * .155f, F, Board.Z + t * .165f), [new(0, 0), new(.016f, 0), new(.030f, .018f), new(.041f, .055f), new(.040f, .085f), new(.030f, .105f), new(.028f, .121f)], new(1.1f, .74f, .44f), 18);
        for (int i = 0; i < 19; i++) { m.Box(Looks.Sooty, new(Across * 18 + .0012f, .0003f, i is 0 or 18 ? .0014f : .0009f), new Vector3(Board.X, F + Top + .0001f, Board.Z + (i - 9) * Along), new(.05f), 0); m.Box(Looks.Sooty, new(i is 0 or 18 ? .0014f : .0009f, .0003f, Along * 18 + .0012f), new Vector3(Board.X + (i - 9) * Across, F + Top + .0001f, Board.Z), new(.05f), 0); }
        foreach (int x in (int[])[3, 9, 15]) foreach (int y in (int[])[3, 9, 15]) m.Turned(Looks.Sooty, Point(x, y), [new(0, .0005f), new(.0021f, .0004f), new(.0022f, 0)], new(.05f), 9);
    }
}
