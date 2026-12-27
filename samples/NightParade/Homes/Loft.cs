using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The room above the teahouse that is yours: two mats, a low window to the mountain, a nail, a shelf and a bowl for a dog. Whoever lived here before had a dog too.
/// X runs from the window wall into the house, Z toward the street, Y up from the floor, all from the middle of the room.
/// The scene that is played here names its points by the properties below. The fact "room.door" = "shut" keeps the door shut, "room.lamp" = "out" puts out the lamp.
/// </summary>
internal static class Loft
{
    public const float X = 1.5f, Z = 1.8f, Sill = .38f, Head = 1.42f; private const float DoorFrom = -1.70f, DoorTo = -.75f, High = 1.74f, WinFrom = .12f, WinTo = 1.68f;
    /// <summary>The window in the measures of the house.</summary>
    public const float WindowFrom = Z + WinFrom, WindowTo = Z + WinTo;
    private static float Dice(int k) => Maker.Dice(k, 510);
    /// <summary>How high the roof is above the floor. It comes down toward the street.</summary>
    private static float Under(float z) => 1.58f + (Z - z) * .40f;

    public static readonly House Made = new("loft", (shell, fine, inside) => { Around(shell); Walls_(inside); Floor(inside); Goods(inside); }, 3);
    private static readonly House Leaf = new("loft-door", (m, _, _) => Door(m), 1) { Casts = 0b0111 }, Light = new("loft-lamp", (m, _, _) => Put(m, LampAt, .3f, Lamp, 0, 0, .72f), 1);
    private static readonly Vector3 LampAt = new(1.12f, 0, 1.02f), BowlAt = new(-1.16f, 0, -.42f), NailAt = new(-.62f, 1.50f, -Z + .02f), BedAt = new(.42f, 0, -.42f);

    public static Homestead Home => _home ??= Make(); private static Homestead? _home;
    private static Homestead Make()
    {
        var (h, at) = Momiji.Tea; return new() { House = Made, At = at.On(-h.X + X, Dress.Rise, h.Z - Z), Turn = at.Turn, Aloft = true, Near = 9, Room = new(X, 0, Z), Daylit = .40f, Walls = Boxes };
    }

    // ---------------------------------------------------------------- the points for a scene, in the world

    /// <summary>The foot of the stair and its landing.</summary>
    public static Vector3 Foot { get { var (h, at) = Momiji.Tea; var (x, z) = Dress.Foot(h); return Ground.On(at.On(x, 0, z + .35f)); } }
    public static Vector3 Landing => Home.On(-X - .62f, 0, (DoorFrom + DoorTo) / 2);
    /// <summary>In the door, on the floor. Out of it one goes along <see cref="West"/>.</summary>
    public static Vector3 Doorway => Home.On(-X, 0, (DoorFrom + DoorTo) / 2);
    /// <summary>How far somebody is from the back wall of the room towards its door and the stair: below nought in the room, above it on the landing.</summary>
    public static float Out(Vector3 p) => Vector3.Dot(p - Doorway, West) / West.Length();
    private static Vector3 Sill_ => Doorway - Vector3.Normalize(West) * .7f;
    /// <summary>The next point on the way up into the room or down out of it, or null where none lies between.</summary>
    public static Vector3? Way(Vector3 p, bool rises)
    {
        bool high = p.Y > Middle.Y - .5f; float beside = MathF.Abs(Vector3.Dot(p - Doorway, Vector3.Cross(West, Vector3.UnitY))) / West.Length();
        if (rises) return !high ? Vector2.Distance(new(p.X, p.Z), new(Foot.X, Foot.Z)) < 1.3f || p.Y > Foot.Y + .4f ? Landing : Foot : Out(p) < -.25f ? null : Sill_;
        return !high ? p.Y > Foot.Y + .5f ? Foot + (Foot - Landing) with { Y = 0 } * .3f : null : Out(p) > .12f ? Foot : beside > .45f && Out(p) < -.4f ? Sill_ : Landing;
    }
    public static Vector3 West => Home.On(-1, 0, 0) - Home.On(0, 0, 0);
    public static Vector3 Middle => Home.On(0, 0, 0);
    /// <summary>Where the head lies, and where the feet do. From the pillow one sees the mountain in the window.</summary>
    public static Vector3 Pillow => Home.On(1.18f, .16f, BedAt.Z); public static Vector3 Feet => Home.On(-.36f, .10f, BedAt.Z);
    public static Vector3 Window => Home.On(-X, (Sill + Head) / 2, (WinFrom + WinTo) / 2);
    public static Vector3 Nail => Home.On(NailAt.X, NailAt.Y, NailAt.Z + .06f);
    public static Vector3 Bowl => Home.On(BowlAt.X, .05f, BowlAt.Z);
    public static Vector3 Flame => Home.On(LampAt.X, .24f, LampAt.Z);
    /// <summary>The places on the shelf, one for each hunt: ape, mill, lantern, otama, and one that is free.</summary>
    public static Vector3 Shelf(int i) => Home.On(.08f + i * .30f, 1.195f, -Z + .15f);
    public static bool Shut(ProjectGame game) => game.Fact("room.door") == "shut";
    /// <summary>Whether the lamp burns: from dusk to dawn, unless somebody has blown it out.</summary>
    public static bool Burns(ProjectGame game) => game.Fact("room.lamp") != "out" && game.Hour is > 17 or < 6.4f && game.Fact("room.lamp") != "out";

    // ---------------------------------------------------------------- the room

    private static void Around(Maker m)
    {
        // The wall to the maple square, with the door and the window in it.
        var wood = new Vector3(.55f, .50f, .45f); Panel(m, Looks.Lime, -X - .03f, -Vector3.UnitX, Splash); foreach (var (a, b, low, high) in ((float, float, float, float)[])[(DoorFrom, DoorTo, 0, High), (WinFrom, WinTo, Sill, Head)])
        {
            m.Timber(Looks.Cedar, new(-X, high + .05f, a - .09f), new(-X, high + .05f, b + .09f), .15f, .10f, Vector3.UnitX, wood, .003f); m.Timber(low > 0 ? Looks.Floor : Looks.Cedar, new(-X, low - .035f, a - .09f), new(-X, low - .035f, b + .09f), .19f, .07f, Vector3.UnitX, low > 0 ? new(1.0f, .86f, .72f) : wood, .002f); foreach (float z in (float[])[a - .04f, b + .04f]) m.Timber(Looks.Cedar, new(-X, low, z), new(-X, high, z), .15f, .08f, Vector3.UnitX, wood, .003f);
        }
        // Two slats keep a child or a drunk from falling out. The lower one is polished by elbows.
        m.Log(Looks.Pillar, new(-X - .06f, Sill + .17f, WinFrom - .03f), new(-X - .06f, Sill + .17f, WinTo + .03f), .021f, .020f, default, new(1.1f, .95f, .8f), .02f, 9); Board(m, -X - .085f, WinTo - .02f, .80f);
        // A little roof over the door.
        for (int i = 0; i < 5; i++) m.Timber(Looks.Shingle, new(-X - .02f, High + .27f, DoorFrom - .02f + i * .245f), new(-X - .58f, High + .14f, DoorFrom - .02f + i * .245f), .24f, .018f, Vector3.UnitZ, new Vector3(.9f) * (.75f + .5f * Dice(i)), .002f); foreach (float z in (float[])[DoorFrom - .06f, DoorTo + .06f]) m.Timber(Looks.Cedar, new(-X, High + .22f, z), new(-X - .54f, High + .10f, z), .05f, .06f, Vector3.UnitZ, wood, .002f); foreach (float z in (float[])[DoorFrom - .06f, DoorTo + .06f]) m.Timber(Looks.Cedar, new(-X - .02f, High - .28f, z), new(-X - .42f, High + .10f, z), .045f, .045f, Vector3.UnitZ, wood, .002f); m.Timber(Looks.Cedar, new(-X - .50f, High + .115f, DoorFrom - .14f), new(-X - .50f, High + .115f, DoorTo + .14f), .04f, .04f, Vector3.UnitX, wood, .002f);
    }
    /// <summary>The shutter that one pushes aside in the morning, open beside the window.</summary>
    private static void Board(Maker m, float x, float z, float wide) { for (int i = 0; i < 4; i++) m.Timber(Looks.Cedar, new(x, Sill - .02f, z + .10f + i * wide / 4 * .0f + i * .045f), new(x, Head + .02f, z + .10f + i * .045f), .044f, .018f, Vector3.UnitZ, new Vector3(.62f, .56f, .50f) * (.85f + .3f * Dice(i + 9)), .001f); }
    private static Vector4 Splash(Vector3 p) { float w = .5f + .5f * Maker.Wave(p.Z * 1.7f, p.Y * 1.3f, 511); return new(Vector3.One * (.78f + .22f * w), 1); }
    private static Vector4 Smoke(Vector3 p) { float w = .5f + .5f * Maker.Wave(p.Z * 1.9f + p.X * 1.4f, p.Y * 1.6f, 512), lamp = Exp(-Vector3.DistanceSquared(p, new(1.5f, 1.4f, 1.0f)) * 5); return new(new Vector3(1.12f, 1.05f, .94f) * (.86f + .2f * w - .10f * p.Y) * (1 - .55f * lamp), 1); }

    /// <summary>The wall with the openings left out, as pieces round them.</summary>
    private static void Panel(Maker m, Look look, float x, Vector3 out_, Func<Vector3, Vector4> tone)
    {
        void Piece(float a, float b, float low, Func<float, float> high) => m.Sheet(look, (u, v) => { float z = float.Lerp(a, b, u); return new(x, float.Lerp(low, high(z), v), z); }, Math.Max(2, (int)((b - a) / .16f)), 10, out_, (u, v) => { float z = float.Lerp(a, b, u); return new Vector2(z, -float.Lerp(low, high(z), v)) ; }, (u, v) => { float z = float.Lerp(a, b, u); return tone(new(x, float.Lerp(low, high(z), v), z)); });
        Piece(-Z, DoorFrom, -.05f, Under); Piece(DoorTo, WinFrom, -.05f, Under); Piece(WinTo, Z, -.05f, Under); Piece(DoorFrom, DoorTo, High, Under); Piece(WinFrom, WinTo, -.05f, _ => Sill); Piece(WinFrom, WinTo, Head, Under);
    }

    private static void Walls_(Maker m)
    {
        Panel(m, Looks.Room, -X + .035f, Vector3.UnitX, Smoke); m.Sheet(Looks.Room, (u, v) => { float z = float.Lerp(-Z, Z, u); return new(X, float.Lerp(0, Under(z), v), z); }, 24, 12, -Vector3.UnitX, (u, v) => new(u * 2 * Z + .3f, -v * Under(float.Lerp(-Z, Z, u))), (u, v) => { float z = float.Lerp(-Z, Z, u); return Smoke(new(X, float.Lerp(0, Under(z), v), z)); }); m.Sheet(Looks.Room, (u, v) => new(float.Lerp(-X, X, u), v * Under(-Z), -Z), 20, 14, Vector3.UnitZ, (u, v) => new(u * 2 * X + .6f, -v * Under(-Z) + .4f), (u, v) => Smoke(new(float.Lerp(-X, X, u), v * Under(-Z), -Z)));
        // Toward the street: paper from the knee up, patched where a finger has been.
        float low = .24f, high = 1.44f; m.Flat(Looks.Room, new(-X, 0, Z - .02f), new(2 * X, 0, 0), new(0, low, 0), -Vector3.UnitZ, null, 9, 2, 0, Smoke); m.Flat(Looks.Room, new(-X, high, Z - .02f), new(2 * X, 0, 0), new(0, .3f, 0), -Vector3.UnitZ, null, 9, 2, 0, Smoke); foreach (float y in (float[])[low, high]) m.Timber(Looks.Smoked, new(-X, y, Z - .05f), new(X, y, Z - .05f), .07f, .06f, Vector3.UnitZ, null, .002f);
        m.Sheet(Looks.Paper, (u, v) => new(float.Lerp(-X, X, u), float.Lerp(low, high, v), Z - .035f), 24, 10, -Vector3.UnitZ, (u, v) => new(u * 3, v * 1.2f), (u, v) => new(new Vector3(.80f, .71f, .56f) * (.88f + .12f * Maker.Wave(u * 9, v * 4, 513)), 1)); for (int i = 1; i < 13; i++) m.Timber(Looks.Hinoki, new(-X + i * 2 * X / 13, low, Z - .045f), new(-X + i * 2 * X / 13, high, Z - .045f), .0135f, .018f, Vector3.UnitX, new(.62f, .52f, .42f), .0004f); for (int i = 1; i < 6; i++) m.Timber(Looks.Hinoki, new(-X, low + i * .2f, Z - .047f), new(X, low + i * .2f, Z - .047f), .0135f, .015f, Vector3.UnitY, new(.62f, .52f, .42f), .0004f);
        foreach (var (px, py) in ((float, float)[])[(-.58f, .74f), (.35f, 1.13f), (.80f, .52f)]) m.Turned(Looks.Sheet, new(px, py, Z - .037f), [new(0, .0012f), new(.036f, .001f), new(.038f, 0)], new(1.0f, .95f, .84f), 7, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -PI / 2));
        // Posts, and the roof as it is from below: boards, rafters, a beam across that one's head knows.
        foreach (var (px, pz) in ((float, float)[])[(-X + .02f, -Z + .02f), (X - .02f, -Z + .02f), (-X + .02f, 0), (X - .02f, 0), (-X + .02f, Z - .05f), (X - .02f, Z - .05f)]) m.Timber(Looks.Smoked, new(px, 0, pz), new(px, Under(pz), pz), .11f, .11f, Vector3.UnitX, null, .004f, default, .008f);
        for (int i = 0; i < 12; i++) m.Timber(Looks.Sootboard, new(-X + .125f + i * .25f, Under(-Z - .05f) + .02f, -Z - .05f), new(-X + .125f + i * .25f, Under(Z) + .02f, Z), .246f, .018f, Vector3.UnitX, new Vector3(1.1f, 1.0f, .9f) * (.75f + .45f * Dice(i + 20)), .0001f); for (int i = 0; i < 6; i++) m.Log(Looks.Smoked, new(-X + .22f + i * .52f, Under(-Z) - .035f, -Z), new(-X + .20f + i * .52f, Under(Z) - .035f, Z), .036f, .030f, default, null, .04f, 9); m.Log(Looks.Smoked, new(-X, 2.02f, -.02f), new(X, 2.05f, .02f), .085f, .078f, new(0, .05f, 0), null, .05f, 14);
    }

    private static void Floor(Maker m)
    {
        // Boards with gaps, bright where one walks from the door to the bed.
        for (int i = 0; i < 20; i++) { float z = -Z + .09f + i * .18f; float seam = -X + 2 * X * (.25f + .5f * Dice(i + 40)); foreach (var (a, b) in ((float, float)[])[(-X, seam - .002f), (seam + .002f, X)]) m.Timber(Looks.Cedar, new(a, -.017f, z), new(b, -.017f, z), .1745f, .034f, Vector3.UnitZ, new Vector3(.80f, .66f, .54f) * (.72f + .4f * Dice(i * 3 + (a < seam ? 1 : 2) + 60)), .0012f); }
        m.Flat(Looks.Dark, new(-X, -.030f, -Z), new(2 * X, 0, 0), new(0, 0, 2 * Z), Vector3.UnitY); m.Timber(Looks.Pillar, new(-X - .02f, .008f, DoorFrom), new(-X - .02f, .008f, DoorTo), .17f, .03f, Vector3.UnitX, new(1.2f, 1.0f, .84f), .002f);
        // Two mats. The one under the window has faded in a strip.
        for (int i = 0; i < 2; i++) { float z = -.42f + i * .915f; m.Box(Looks.Tatami, new(1.82f, .045f, .895f), new Vector3(.42f, .0225f, z), i == 0 ? new(.86f, .80f, .62f) : new(.95f, .86f, .64f), .006f); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Border, new(1.82f, .0455f, .032f), new Vector3(.42f, .0235f, z + s * .432f), null, .003f); }
        // Hair of a dog that was yellow, and that is gone, in the gaps by the door and where it slept.
        for (int i = 0; i < 260; i++) { bool sleeps = i % 3 > 0; float z = -Z + .18f * (1 + (int)(18 * (sleeps ? .30f + .12f * Dice(i + 100) : Dice(i + 100)))), x = sleeps ? -1.32f + .55f * Dice(i + 400) : -X + 1.1f * Dice(i + 400), a = Dice(i + 700) * Tau, l = .010f + .022f * Dice(i + 1000); m.Tube(Looks.Straw, [new(x, -.002f, z), new(x + Cos(a) * l * .5f, .004f + .004f * Dice(i), z + Sin(a) * l * .3f), new(x + Cos(a) * l, .001f, z + Sin(a) * l * .5f)], _ => .00045f, new(1.5f, 1.15f, .62f), 3); }
    }

    private static void Goods(Maker m)
    {
        // The bed: a thin mattress, a cover turned back, a hard roll for the neck.
        Put(m, new(BedAt.X, .045f, BedAt.Z), -PI / 2, q =>
        {
            q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 8), Pow(Abs(v * 2 - 1), 12)); return new((u - .5f) * .80f, .060f * (1 - e) + .004f + .008f * Maker.Wave(u * 5, v * 9, 514), (v - .5f) * 1.72f); }, 26, 44, Vector3.UnitY, (u, v) => new(u, v * 2), (_, _) => new(1.05f, .98f, .86f, 1));
            q.Sheet(Looks.Quilt, (u, v) => { float fold = Max(0, .30f - v), z = (v - .32f) * 1.30f + fold * 1.7f, y = .088f + .032f * Maker.Wave(u * 6 + v * 2, v * 5, 515) + .015f * Maker.Wave(u * 14, v * 11 + u * 5, 516) + .11f * Sin(Math.Clamp(fold / .30f, 0, 1) * PI) - .075f * Pow(Abs(u * 2 - 1), 10) - .06f * Pow(Max(0, v * 2 - 1), 12); return new((u - .5f) * 1.02f + .03f * Sin(v * 6), Max(y, float.Lerp(.010f, .079f + .006f * Maker.Wave(u * 9, v * 9, 518), Math.Clamp((.47f - Abs((u - .5f) * 1.02f)) / .07f, 0, 1) * Math.Clamp((.92f - Abs(z)) / .08f, 0, 1))), z); }, 44, 50, Vector3.UnitY, (u, v) => new(u * 1.05f, v * 1.4f), (u, v) => new(new Vector3(6.4f, 4.3f, 3.2f) * (1 + .25f * Maker.Wave(u * 5, v * 6, 517)), 1));
            q.Tube(Looks.Hemp, [new(-.17f, .110f, -.74f), new(0, .114f, -.75f), new(.17f, .110f, -.74f)], t => .056f * (.8f + .2f * Sin(PI * t)), new(.62f, .52f, .44f), 14, null, 0, true);
        });
        // The shelf is empty at first, and its dust shows where somebody else's things stood.
        m.Timber(Looks.Cedar, new(-.18f, 1.18f, -Z + .13f), new(1.30f, 1.18f, -Z + .13f), .21f, .028f, Vector3.UnitZ, new(.78f, .66f, .55f), .001f); foreach (float x in (float[])[-.02f, 1.14f]) { m.Timber(Looks.Smoked, new(x, 1.16f, -Z + .03f), new(x, 1.16f, -Z + .21f), .035f, .035f, null, null, .001f); m.Timber(Looks.Smoked, new(x, 1.00f, -Z + .02f), new(x, 1.15f, -Z + .19f), .028f, .028f, Vector3.UnitX, null, .001f); } foreach (var (x, r) in ((float, float)[])[(.38f, .036f), (.98f, .042f), (1.22f, .030f)]) m.Turned(Looks.Rubbed, new(x, 1.1935f, -Z + .14f), [new(0, .0012f), new(r, .0012f), new(r + .001f, 0)], new(.92f, .78f, .62f), 22);
        // The nail for the scroll, and round it the pale shape of what hung there.
        m.Flat(Looks.Room, new(NailAt.X - .19f, .62f, -Z + .0025f), new(.38f, 0, 0), new(0, .86f, 0), Vector3.UnitZ, new(1.36f, 1.28f, 1.12f), 5, 9, .001f); m.Tube(Looks.Iron, [NailAt - new Vector3(0, .004f, .02f), NailAt + new Vector3(0, .004f, .045f)], _ => .0040f, null, 7, null, 0, true); m.Turned(Looks.Iron, NailAt + new Vector3(0, .004f, .045f), [new(0, 0), new(.0095f, .001f), new(.008f, .005f), new(0, .006f)], null, 9, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
        // The bowl by the door, chipped, with a ring of old water.
        m.Turned(Looks.Jar, BowlAt, [new(0, .010f), new(.055f, .006f), new(.060f, 0), new(.072f, .004f), new(.088f, .030f), new(.092f, .052f), new(.086f, .053f), new(.078f, .030f), new(.058f, .014f), new(0, .013f)], new(1.1f, 1.0f, .9f), 26, null, .02f);
        // A folded cover, a chest, a hat of rushes on a peg, a straw coat, and a fan somebody forgot.
        Put(m, new(1.18f, 0, -1.42f), 0, q => Chest(q, .56f, .38f, .32f)); for (int i = 0; i < 3; i++) { int k = i; Put(m, new(1.18f, .385f + i * .062f, -1.42f), .05f * (i - 1), q => q.Sheet(k == 1 ? Looks.Quilt : Looks.Hemp, (u, v) => { float a = v * Tau; float c = Cos(a), s = Sin(a); return new((u - .5f) * .50f, .031f + Sign(s) * Pow(Abs(s), .5f) * .030f, Sign(c) * Pow(Abs(c), .35f) * .145f); }, 8, 30, Vector3.UnitY, (u, v) => new(u * .5f, v * .5f), (_, _) => new(.92f, .86f, .76f, 1), (u, v, n) => { var o = new Vector3(0, Sin(v * Tau), Cos(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; })); }
        m.Timber(Looks.Smoked, new(X - .02f, 1.36f, -.75f), new(X - .02f, 1.36f, .85f), .05f, .03f, Vector3.UnitY, null, .001f); for (int i = 0; i < 4; i++) m.Log(Looks.Smoked, new(X - .02f, 1.36f, -.6f + i * .42f), new(X - .13f, 1.39f, -.6f + i * .42f), .010f, .009f, default, null, .02f, 7);
        Put(m, new(X - .10f, 1.30f, -.18f), 0, q => { q.Sheet(Looks.Mat, (u, v) => { float a = u * Tau, r = .27f * v; return new(-.20f * (1 - v) * (1 + .15f * (1 - v)) + .006f * Sin(a * 24), Cos(a) * r, Sin(a) * r); }, 48, 9, -Vector3.UnitX, (u, v) => new(u * 1.6f, v * .34f), (_, v) => new(new Vector3(.95f, .82f, .60f) * (.8f + .25f * v), 1)); q.Tube(Looks.Rope, [.. Enumerable.Range(0, 25).Select(i => new Vector3(0, Cos(i * Tau / 24) * .27f, Sin(i * Tau / 24) * .27f))], _ => .006f, null, 6); });
        for (int row = 5; row >= 0; row--) for (int i = 0; i < 110; i++)
        {
            float s = i / 109f - .5f, wide = .10f + .045f * row, y = 1.33f - row * .085f, z = .44f + s * 2 * wide, bulge = (.045f + .012f * row) * Sqrt(Max(0, 1 - 4 * s * s)) + .025f; int k = i + row * 130;
            m.Stalk(Looks.Straw, new(X - bulge, y, z), new(X - bulge - .022f - .014f * Dice(k + 1300), y - .15f - .05f * Dice(k + 1500), z + s * .05f + .012f * (Dice(k + 1700) - .5f)), .0042f, new Vector3(.86f, .68f, .42f) * (.55f + .5f * Dice(k + 1900)) * (.75f + .05f * row), new(-.008f, 0, 0));
        }
        m.Tube(Looks.Rope, [new(X - .03f, 1.37f, .44f), new(X - .075f, 1.345f, .37f), new(X - .085f, 1.335f, .44f), new(X - .075f, 1.345f, .51f), new(X - .03f, 1.37f, .44f)], _ => .008f, null, 7);
        // Below the window, scratched small into the sill: a mountain and eleven strokes. Somebody has counted nights.
        void Cut(Vector3 a, Vector3 b) => m.Timber(Looks.Comb, a, b, .0034f, .003f, Vector3.UnitX + new Vector3(0, .01f, .02f), new(1.2f, 1.0f, .8f), .0001f); var sill = new Vector3(-X + .055f, Sill + .0005f, .40f); Cut(sill + new Vector3(.02f, 0, 0), sill + new Vector3(-.03f, 0, .035f)); Cut(sill + new Vector3(-.03f, 0, .035f), sill + new Vector3(-.008f, 0, .055f)); Cut(sill + new Vector3(-.008f, 0, .055f), sill + new Vector3(-.018f, 0, .066f)); Cut(sill + new Vector3(-.018f, 0, .066f), sill + new Vector3(.02f, 0, .10f)); for (int i = 0; i < 11; i++) Cut(sill + new Vector3(.018f, 0, .16f + i * .013f), sill + new Vector3(-.014f, 0, .161f + i * .013f));
        _ = m;
    }

    /// <summary>The door leaf, in its shut place. Low on its inner side a dog has asked to be let out, for years.</summary>
    private static void Door(Maker m)
    {
        const float wide = DoorTo - DoorFrom + .05f; float x = -X + .075f, a = DoorFrom - .025f; for (int i = 0; i < 6; i++) m.Timber(Looks.Cedar, new(x, .012f, a + wide * (i + .5f) / 6), new(x, High + .02f, a + wide * (i + .5f) / 6), wide / 6 - .003f, .020f, Vector3.UnitZ, new Vector3(.92f, .82f, .70f) * (.8f + .35f * Dice(i + 30)), .0015f); foreach (int s in (int[])[-1, 1]) foreach (float y in (float[])[.10f, .92f, 1.64f]) m.Timber(Looks.Cedar, new(x + s * .016f, y, a), new(x + s * .016f, y, a + wide), .06f, .016f, Vector3.UnitY, new(.74f, .66f, .56f), .0002f);
        foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Iron, new(x + s * .012f, .98f, a + wide - .09f), [new(.026f, 0), new(.024f, .004f), new(.018f, .002f), new(0, .001f)], null, 16, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * PI / 2));
        for (int i = 0; i < 90; i++) { float z = a + .10f + (wide - .34f) * Dice(i + 200) * Dice(i + 230) + .30f, y = .56f - .34f * Dice(i + 260), l = .05f + .12f * Dice(i + 290); z = Min(z, a + wide - .06f); for (int k = 0; k < 3; k++) m.Timber(Looks.Cedar, new(x + .0102f, y - k * .012f, z + k * .009f), new(x + .0102f, y - l * (1 - .2f * k), z + k * .009f + .03f * (Dice(i + 320) - .4f)), .0020f, .0014f, Vector3.UnitZ, new Vector3(1.25f, 1.0f, .78f) * (.7f + .4f * Dice(i + 350)), .0001f); }
    }

    // ---------------------------------------------------------------- what the hunts leave

    /// <summary>One thing for each finished hunt, in the order of the shelf. The middle of its foot is at zero.</summary>
    private static readonly (string Hunt, House Thing)[] Kept =
    [
        ("ape", new("shelf-lacquer", (m, _, _) =>
        {
            // A splinter of the red litter, with the marks of teeth in it.
            Put(m, default, .5f, q => { q.Timber(Looks.Bar, new(-.10f, .012f, 0), new(.055f, .013f, .004f), .042f, .016f, Vector3.UnitY, null, .002f); for (int i = 0; i < 7; i++) q.Timber(Looks.Comb, new(.05f, .009f + .0015f * (i % 3), -.018f + i * .006f), new(.072f + .035f * Dice(i + 5), .010f + .004f * Dice(i), -.019f + i * .0064f), .0055f, .004f, Vector3.UnitY, new Vector3(1.0f, .82f, .62f) * (.8f + .3f * Dice(i + 12)), .0004f); foreach (int i in (int[])[0, 1, 2, 3]) q.Turned(Looks.Dark, new(-.055f + i * .021f, .0204f, -.006f + .006f * Sin(i * 2)), [new(0, .0008f), new(.0052f, .0006f), new(.0055f, 0)], null, 9); });
        }, 1)),
        ("mill", new("shelf-sandal", (m, _, _) =>
        {
            // The rush sandal of a child, as long as a finger, and with room for four toes.
            Put(m, default, -.35f, q => { q.Sheet(Looks.Rope, (u, v) => { float a = v * Tau, z = (u - .5f) * .105f, w = .021f * Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 3.5f))) * (1 + .15f * u); return new(Cos(a) * w, .006f + Sin(a) * .0055f + .0012f * Sin(u * 90), z); }, 40, 14, Vector3.UnitY, (u, v) => new(u * .5f, v * .25f), (_, _) => new(1.0f, .86f, .60f, 1), (u, v, n) => Vector3.Dot(n, new(Cos(v * Tau), Sin(v * Tau), 0)) < 0 ? -n : n); foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Hemp, [new(0, .011f, .030f), new(s * .010f, .024f, .014f), new(s * .017f, .019f, -.010f), new(s * .018f, .010f, -.026f)], _ => .0022f, new(.72f, .16f, .10f), 7); });
        }, 1)),
        ("lantern", new("shelf-cup", (m, _, _) => m.Turned(Looks.Celadon, default, [new(0, .012f), new(.020f, .013f), new(.030f, .030f), new(.0315f, .052f), new(.0335f, .053f), new(.034f, .050f), new(.032f, .026f), new(.022f, .006f), new(.0185f, 0), new(0, 0)], null, 26), 1)),
        ("otama", new("shelf-pin", (m, _, _) =>
        {
            // A hairpin with a glass bead. It lies on a folded cloth.
            m.Box(Looks.Hemp, new(.11f, .010f, .075f), new Vector3(0, .005f, 0), new(.80f, .74f, .68f), .003f); m.Tube(Looks.Pillar, [new(-.062f, .0135f, .012f), new(0, .0145f, -.002f), new(.058f, .0155f, -.014f)], t => .0012f + .0026f * t, new(.75f, .24f, .15f), 9, null, 0, true); m.Turned(Looks.Bar, new(.060f, .010f, -.0145f), [new(0, 0), new(.006f, .002f), new(.0085f, .0075f), new(.006f, .013f), new(0, .015f)], null, 16);
        }, 1)),
        // A tea kettle, no larger than a fist. It stays warm, and by morning it has turned round.
        ("leaves", new("shelf-kettle", (m, _, _) => Yokai.SixStones.Shelf(m), 1)),
    ];

    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 clay = new(.26f, .18f, .11f), wood = new(.17f, .105f, .065f), dark = new(.06f, .045f, .035f), mats = new(.36f, .29f, .15f), paper = new(.62f, .55f, .43f); (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c); const float t = .08f;
        yield return Box(-X, X, -.3f, 0, -Z, Z, wood); yield return Box(-.49f, 1.33f, 0, .045f, -.87f, .95f, mats); yield return Box(X, X + t, 0, 3.2f, -Z, Z, clay); yield return Box(-X, X, 0, 3.2f, -Z - t, -Z, clay); yield return Box(-X, X, 0, 1.7f, Z, Z + t, paper);
        yield return Box(-X - t, -X, 0, 3.2f, -Z, DoorFrom, clay); yield return Box(-X - t, -X, 0, 3.0f, DoorTo, WinFrom, clay); yield return Box(-X - t, -X, 0, 1.7f, WinTo, Z, clay); yield return Box(-X - t, -X, High, 3.2f, DoorFrom, DoorTo, clay); yield return Box(-X - t, -X, 0, Sill, WinFrom, WinTo, clay); yield return Box(-X - t, -X, Head, 2.4f, WinFrom, WinTo, clay);
        yield return (new(0, Under(0) + .05f, 0), new(2 * X, .08f, Z * 2 * 1.08f), Atan(.40f), dark);
    }

    public static void Solids(Townhouse h, Homestead at, Plan plan)
    {
        plan.Post(Stake, .10f, 1.9f); var board = Stake + new Vector3(0, 1.36f, 0); plan.Handles.Add(new("loft.sign", board, "Read the board", g => { g.Facts["loft.sign"] = "1"; g.Cue("rub", board, .3f); g.Tell("“The hunter.” The stair beside it leads up to your room. The door is open, and a bowl for the dog stands ready.", 340); }) { Reach = 2.4f, When = g => g.Fact("loft.sign") == "" });
        var (sx, sz) = Dress.Foot(h); const float up = Dress.Rise; float step = Dress.Run / Dress.Steps; for (int i = 0; i < Dress.Steps; i++) at.Solid(plan, sx, sz - (i + .5f) * step, .94f, step, -.2f, (i + 1) * up / Dress.Steps); at.Solid(plan, sx + .02f, sz - Dress.Run - .56f, 1.2f, 1.12f, up - .3f, up);
        // The rail keeps one on the stair, and on the landing.
        at.Solid(plan, sx - .50f, sz - Dress.Run - .56f, .08f, 1.12f, up, up + .95f); at.Solid(plan, sx, sz - Dress.Run - 1.15f, 1.1f, .08f, up, up + .95f);
        float x = -h.X + X, z = h.Z - Z; void Box(float x0, float x1, float z0, float z1, float low, float high) => at.Solid(plan, x + (x0 + x1) / 2, z + (z0 + z1) / 2, x1 - x0, z1 - z0, up + low, up + high); const float t = .06f, top = 2.4f;
        Box(-X, X, -.1f, Z + .05f, -.28f, 0); Box(-X, X, Z - .04f, Z + .1f, 0, top); Box(X - .02f, X + .1f, -Z, Z, 0, top); Box(-X, X, -Z - .1f, -Z + .02f, 0, top); Box(-X - t, -X + t, DoorTo, Z, 0, top); Box(-X - t, -X + t, -Z, DoorFrom, 0, top); Box(-X - t, -X + t, DoorFrom, DoorTo, High + .05f, top); Box(.88f, 1.48f, -1.6f, -1.24f, 0, .58f);
        // What is behind the walls of the room.
        Box(X + .1f, 2 * h.X - X, -h.Z - z, .05f, 0, 1.7f); Box(-X - .05f, X + .1f, -h.Z - z - .05f, -Z - .1f, 0, 1.7f);
    }

    public static void Draw(Canvas canvas, ProjectGame game, float far)
    {
        if (far > 120) return; Made.Draw(canvas, Home.Place); if (Waits(game)) Below(canvas); if (far > 45) return; Named.Draw(canvas, Matrix4x4.CreateRotationY(Momiji.Tea.At.Turn) * Matrix4x4.CreateTranslation(Stake));
        // It opens for whoever stands before it, unless a scene holds it shut.
        var door = Doorway; float near = Vector3.Distance(game.Hunter.Feet, door), open = Shut(game) ? 0 : Math.Clamp((2.1f - near) / .9f, 0, 1); float pass = Math.Clamp(canvas.Time - _seen, 0, 2) * 2.6f; _seen = canvas.Time; _open += Math.Clamp(open - _open, -pass, pass); Leaf.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, _open * .84f) * Home.Place, RenderPass.Both, true);
        for (int i = 0; i < Kept.Length && far < 14; i++) if (game.Fact("hunt." + Kept[i].Hunt) is "killed" or "bound" or "settled" && (Kept[i].Hunt != "leaves" || game.Fact("hunt.leaves") == "bound")) Kept[i].Thing.Draw(canvas, Matrix4x4.CreateTranslation(.08f + i * .30f, 1.1945f, -Z + .15f) * Home.Place, RenderPass.Color);
        bool burns = Burns(game); Light.Draw(canvas, Home.Place, RenderPass.Color); if (!burns) return; float flicker = 1 + .05f * Sin(canvas.Time * 9) + .03f * Sin(canvas.Time * 23);
        if (far < 30) canvas.Lights.Add(LocalLight.Point(Flame, new Vector3(1, .58f, .26f) * .24f * flicker, 6.5f, far < 8) with { Scatter = .2f, Falloff = 1.5f });
    }
    private static float _open, _seen;

    /// <summary>Whether somebody has put a lamp at the foot of the stair for the hunter who comes home from the pond: as long as the first night up here is still ahead.</summary>
    public static bool Waits(ProjectGame game) => game.Hour is > 17 or < 6.4f && game.Fact("hunt.night") != "none" && game.Fact("hunt.mill") is "killed" or "bound" or "settled";
    /// <summary>A stake beside the lowest step, with a board on it: 狩人, the hunter. Nobody else sleeps up there, and nothing else in the game says so.</summary>
    private static readonly House Named = new("loft-sign", (m, fine, _) =>
    {
        var old = new Vector3(.60f, .53f, .46f); m.Timber(Looks.Cedar, new(0, -.25f, 0), new(.02f, 1.78f, 0), .085f, .075f, Vector3.UnitX, old, .004f); m.Timber(Looks.Cedar, new(-.24f, 1.80f, 0), new(.27f, 1.83f, 0), .13f, .045f, Vector3.UnitZ, old, .003f);
        m.Timber(Looks.Cedar, new(.01f, 1.01f, .062f), new(.01f, 1.71f, .062f), .30f, .035f, Vector3.UnitX, new(1.45f, 1.22f, .92f), .003f); Brushed.Write(fine, "狩人", new(-.105f, 1.655f, .083f), new(.23f, 0, 0), new(0, -.265f, 0), .13f);
    }, 1.3f);
    private static Vector3 Stake { get { var (h, tea) = Momiji.Tea; var (x, z) = Dress.Foot(h); return Ground.On(tea.On(x - .78f, 0, z + .05f)); } }
    private static void Below(Canvas canvas)
    {
        var (h, tea) = Momiji.Tea; var (x, z) = Dress.Foot(h); var at = Ground.On(tea.On(x + .74f, 0, z + .20f)); float flicker = 1 + .05f * Sin(canvas.Time * 8) + .03f * Sin(canvas.Time * 21);
        Light.Draw(canvas, Matrix4x4.CreateTranslation(-LampAt) * Matrix4x4.CreateTranslation(at), RenderPass.Color);
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .26f, 0), new Vector3(1, .56f, .24f) * .55f * flicker, 9) with { Scatter = .35f, Falloff = 1.5f });
    }
}
