using System.Numerics;
using static MantisProject.Layout;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>Where every stone, chest and bone of the crypt lies.</summary>
internal static class CryptStones
{
    /// <summary>Parts that are drawn together: the stairs from the ward, the rooms, and the shaft of the stairs up to the chapel.</summary>
    public enum Part { Stairs, Rooms, Shaft }
    public readonly record struct Piece(Part Part, int Cell, string Name, Matrix4x4 Place, Vector4 Tint);
    public static readonly List<Piece> All = [];
    public static readonly List<(Part Part, Fire Fire)> Flames = [];

    /// <summary>The lines on which the pillars stand, east of the old wall and in the older vault west of it.</summary>
    public static readonly float[] X = [CryptWest, 8.6f, 13.9f, CryptEast], Z = [StairNorth, -14, VaultSouth, -28, CryptNorth], WestX = [VaultWest, -3.5f, CryptWest], WestZ = [VaultSouth, -28, CryptNorth];
    /// <summary>The way up lies in a shaft between two walls, open to the chapel above.</summary>
    public const float ShaftSouth = -28, ShaftWest = 6, ShaftEast = 8, ShaftWall = 5.3f, StairFoot = CryptNorth + 12, DoorX = 15.7f;
    /// <summary>The wall over the foot of the shaft is cut lower than a whole piece, so that a helmet fits under it.</summary>
    public const float Lintel = .78f;
    /// <summary>Chests of stone: the middle of the foot, its turn and what lies on top.</summary>
    public static readonly (Vector3 At, float Turn, string Lid)[] Chests =
    [
        (new(18.35f, CryptFloor, -11.4f), PI / 2, "knight"), (new(11.1f, CryptFloor, -10.9f), PI / 2, "pushed"), (new(17.0f, CryptFloor, -24.2f), 0, "knight"), (new(11.3f, CryptFloor, -25.6f), PI, "lid"),
        (new(4.0f, CryptFloor, -25.2f), PI / 2, "pushed"), (new(11.3f, CryptFloor, -32.4f), PI / 2, "open"), (new(17.1f, CryptFloor, -32.6f), PI / 2, "lid"), (new(-.9f, CryptFloor, -23.8f), PI / 2, "knight"), (new(-6.2f, CryptFloor, -26.1f), 0, "pushed"),
    ];
    /// <summary>Coffins of oak on the ground: the place, the turn, and where the lid has gone.</summary>
    public static readonly (Vector3 At, float Turn)[] Coffins = [(new(18.95f, CryptFloor, -17.3f), PI / 2 + .06f), (new(3.05f, CryptFloor, -21.6f), PI / 2 - .10f), (new(-8.05f, CryptFloor, -30.6f), -PI / 2 + .04f), (new(-5.0f, CryptFloor, -32.9f), .9f)];
    /// <summary>The coffins and their lids as pieces of <see cref="All"/>.</summary>
    public static readonly (Piece Box, Piece Lid)[] Boxes = new (Piece, Piece)[Coffins.Length];
    /// <summary>The coffins as things that break: two ends, five boards, the two halves of the floor and of the lid.</summary>
    public static Wreck.Thing[] Brittle => [.. Coffins.Select((c, i) => new Wreck.Thing(c.At, c.Turn, new(1.0f, .44f, .32f), "timber", [.. Enumerable.Range(0, 9).Select(k => new Wreck.Part($"coffin_{k}", Boxes[i].Box.Place, Boxes[i].Box.Tint)), .. Enumerable.Range(0, 2).Select(k => new Wreck.Part($"lid_{k}", Boxes[i].Lid.Place, Boxes[i].Lid.Tint))], 0, 1))];
    /// <summary>Skulls and long bones that lie loose, around the bones on the ground, before the heaps and in the coffins.</summary>
    public static Wreck.Part[] Kicked
    {
        get
        {
            var all = new List<Wreck.Part>(); void Add(string name, Matrix4x4 place, float dust = .3f) => all.Add(new(name, place, new(Any(place.M41, place.M43), 0, dust, 0)));
            void Around(float x, float z, float reach, int count, int seed)
            {
                for (int k = 0; k < count; k++)
                {
                    float luck = Any(seed, k), turn = 2 * PI * (k + luck) / count, far = reach * (.85f + .5f * Any(k, seed, 1)), rolled = Any(k, seed, 2); string name = k % 3 == 2 ? "long_bone" : k % 3 == 1 ? "skull" : "skull_jaw";
                    Add(name, (name == "long_bone" ? Identity : name == "skull" && rolled < .5f ? CreateTranslation(0, -.10f, 0) * CreateRotationZ(rolled < .25f ? 1.4f : -1.4f) * CreateTranslation(0, .088f, 0) : CreateRotationX(-.10f)) * CreateRotationY(luck * 19) * CreateTranslation(x + far * Cos(turn), CryptFloor, z + far * Sin(turn)));
                }
            }
            for (int i = 0; i < Loose.Length; i++) Around(Loose[i].At.X, Loose[i].At.Z, Loose[i].Reach, 5, i + 1);
            Around(9.35f, -19.4f, .3f, 1, 21); Around(14.6f, -27.3f, .3f, 1, 22); Around(-3.0f, -27.4f, .3f, 1, 23); Around(3.6f, -34.1f, .7f, 5, 24); Around(-7.4f, -34.6f, .7f, 4, 25); Around(18.5f, -34.6f, .6f, 4, 26); Around(3.3f, -14.6f, .6f, 4, 27);
            for (int i = 0; i < Coffins.Length; i++)
            {
                var place = CreateRotationY(Coffins[i].Turn) * CreateTranslation(Coffins[i].At); Add("skull_jaw", CreateRotationX(-1.2f) * CreateRotationY(-PI / 2) * CreateTranslation(-.76f, .19f, .01f) * place, .7f);
                foreach (var (x, z, turn) in ((float, float, float)[])[(.30f, .09f, .05f), (.28f, -.10f, -.07f), (.70f, .07f, -.04f), (.68f, -.07f, .06f), (-.28f, .19f, .12f)]) Add("long_bone", CreateRotationY(turn) * CreateTranslation(x, .125f, z) * place, .7f);
            }
            return [.. all];
        }
    }
    /// <summary>Bones on the ground that crack when somebody treads on them, and how far they reach.</summary>
    public static readonly (Vector3 At, float Reach, string Name)[] Loose =
    [
        (new(13.5f, CryptFloor, -16.9f), .75f, "scatter0"), (new(9.8f, CryptFloor, -22.6f), .85f, "scatter1"), (new(16.4f, CryptFloor, -13.9f), .85f, "scatter1"), (new(-4.4f, CryptFloor, -28.9f), .75f, "scatter0"),
        (new(4.9f, CryptFloor, -18.2f), .85f, "scatter1"), (new(-1.2f, CryptFloor, -31.6f), .75f, "scatter0"), (new(14.6f, CryptFloor, -29.0f), .75f, "scatter0"),
    ];

    public static float Any(float a, float b = 0, float c = 0) { float s = Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f; return s - Floor(s); }
    private static int Cell(float x, float z) => (int)Floor((x + 10) / 7.5f) + 8 * (int)Floor((-z - 8) / 7.5f);

    // Seed, soot, dust, water. Low stones have drunk more of it.
    private static void Stone(Part part, string name, Matrix4x4 place, float soot = .12f, float dust = .5f, float wet = .15f) => All.Add(new(part, Cell(place.M41, place.M43), name, place, new(Any(place.M41, place.M42, place.M43), soot, dust, wet)));
    private static void Thing(Part part, string name, Matrix4x4 place, float dust = .5f, float lit = 0, float burnt = 0) => All.Add(new(part, Cell(place.M41, place.M43), name, place, new(Any(place.M43, place.M41, place.M42), burnt, dust, lit)));
    private static void Light(Part part, string name, Matrix4x4 place) { Thing(part, name, place, .1f, 1); foreach (var fire in Candlelight.Of(name, place)) Flames.Add((part, fire with { Light = fire.Light * 1.7f })); }

    static CryptStones() { Vaults(); Walls(); Ground(); Steps(); Graves(); Lights(); }

    // ---- pillars, arches and vaults
    private static void Vaults()
    {
        for (int i = 0; i < X.Length; i++) foreach (float z in Z) Pier(X[i], z, i);
        for (int i = 0; i < 2; i++) foreach (float z in WestZ) Pier(WestX[i], z, i + 5);
        for (int i = 0; i + 1 < X.Length; i++) for (int k = 0; k + 1 < Z.Length; k++) Bay(X[i], X[i + 1], Z[k + 1], Z[k], i == 0 && k == 3);
        for (int i = 0; i + 1 < WestX.Length; i++) for (int k = 0; k + 1 < WestZ.Length; k++) Bay(WestX[i], WestX[i + 1], WestZ[k + 1], WestZ[k], false);
        for (int k = 0; k < Z.Length; k++) for (int i = 0; i + 1 < X.Length; i++) Across(X[i], X[i + 1], Z[k], i == 0 && k == 4);
        foreach (float z in WestZ) for (int i = 0; i + 1 < WestX.Length; i++) Across(WestX[i], WestX[i + 1], z, false);
        foreach (float x in X) for (int k = 0; k + 1 < Z.Length; k++) Along(x, Z[k + 1], Z[k]);
        for (int i = 0; i < 2; i++) for (int k = 0; k + 1 < WestZ.Length; k++) Along(WestX[i], WestZ[k + 1], WestZ[k]);
    }
    private static void Pier(float x, float z, int row) => Stone(Part.Rooms, $"crypt_pier{(int)(Any(x, z) * 1.6f)}", CreateRotationY(PI / 2 * (int)(Any(z, x, row) * 4)) * CreateTranslation(x, CryptFloor, z), .10f);
    private static string Kind(float depth) => depth > 7 ? "long" : "short";
    private static void Bay(float west, float east, float north, float south, bool half)
    {
        float wide = (east - west) / 2 / CryptPlan.HalfX; foreach (int sx in (int[])[-1, 1]) foreach (int sz in (int[])[-1, 1]) if (!half || sx < 0) Stone(Part.Rooms, $"crypt_vault_{Kind(south - north)}", CreateScale(sx * wide, 1, sz) * CreateTranslation((west + east) / 2, CryptFloor, (north + south) / 2), .30f, 0, .1f);
    }
    private static void Across(float west, float east, float z, bool half) { foreach (int s in (int[])[-1, 1]) if (!half || s < 0) Stone(Part.Rooms, "crypt_band_short", CreateScale(s * (east - west) / 2 / CryptPlan.Short, 1, 1) * CreateTranslation((west + east) / 2, CryptFloor, z), .22f, 0, .1f); }
    private static void Along(float x, float north, float south) { foreach (int s in (int[])[-1, 1]) Stone(Part.Rooms, $"crypt_band_{Kind(south - north)}", CreateScale(s, 1, 1) * CreateRotationY(PI / 2) * CreateTranslation(x, CryptFloor, (north + south) / 2), .22f, 0, .1f); }

    // ---- walls. Turn: 0 looks south, a half turn north, a quarter east
    private static void Row(Part part, Vector3 from, Vector3 to, float turn, Func<int, string?> what, float low = 0)
    {
        float length = Vector3.Distance(from, to); int count = Math.Max(1, (int)Round(length / CryptPlan.Module)); float wide = length / count / CryptPlan.Module;
        for (int i = 0; i < count; i++)
        {
            if (what(i) is not { } name) continue; var place = CreateScale(wide, 1, 1) * CreateRotationY(turn) * CreateTranslation(Vector3.Lerp(from, to, (i + .5f) / count) + new Vector3(0, low, 0)); Stone(part, name, place);
            if (name.StartsWith("crypt_graves")) Fill(part, name[^1] - '0', place, i); if (name == "crypt_wall") throw new InvalidOperationException("A plain wall needs a number.");
        }
    }
    // Which shelves of each kind of wall are open.
    private static readonly int[][] Open = [[0, 2], [1], [0]];
    private static void Fill(Part part, int kind, Matrix4x4 wall, int seed)
    {
        foreach (int shelf in Open[kind])
        {
            float luck = Any(wall.M41, shelf, wall.M43 + seed); if (luck < .12f) continue; bool turned = Any(shelf, wall.M41, seed) < .5f; var at = CreateRotationY(turned ? PI : 0) * CreateTranslation(0, CryptPlan.Shelves[shelf] + .008f, -.29f);
            if (luck < .72f) Thing(part, $"rest{(luck < .42f ? 0 : 1)}", CreateScale(.87f) * at * wall, .75f); else if (luck < .86f) Thing(part, "heap", CreateScale(.62f, .50f, .36f) * at * wall, .7f);
            else for (int k = 0; k < 4; k++) Thing(part, "skull", CreateRotationY((Any(k, seed, shelf) - .5f) * 1.1f) * CreateTranslation(-.48f + .32f * k + .05f * Any(k, shelf), CryptPlan.Shelves[shelf], -.16f - .06f * Any(k, seed)) * wall, .7f);
        }
    }
    private static string Mixed(float seed, float graves) => Any(seed, 5) < graves ? $"crypt_graves{(int)(Any(seed, 9) * 3)}" : Any(seed, 7) < .35f ? "crypt_recess" : $"crypt_graves{(int)(Any(seed, 2) * 3)}";
    private static void Walls()
    {
        void Line(float x0, float z0, float x1, float z1, float turn, float seed, float graves = .75f) => Row(Part.Rooms, new(x0, CryptFloor, z0), new(x1, CryptFloor, z1), turn, i => Mixed(seed * 17 + i, graves));
        // South wall, with the door of the stairs in it.
        Line(X[1], StairNorth, X[0], StairNorth, PI, 1); Line(X[2], StairNorth, X[1], StairNorth, PI, 2, 1); Row(Part.Rooms, new(CryptEast, CryptFloor, StairNorth), new(DoorX + 2.40f, CryptFloor, StairNorth), PI, _ => "crypt_graves2");
        Stone(Part.Stairs, "crypt_door", CreateScale(-1, 1, 1) * CreateRotationY(PI) * CreateTranslation(DoorX, CryptFloor, StairNorth)); Stone(Part.Stairs, "crypt_door", CreateTranslation(DoorX, CryptFloor, StairNorth + 1), .05f, .8f, .3f);
        for (int k = 0; k + 1 < Z.Length; k++) { Line(CryptEast, Z[k + 1], CryptEast, Z[k], -PI / 2, 3 + k); if (k < 2) Line(CryptWest, Z[k], CryptWest, Z[k + 1], PI / 2, 7 + k); }
        Line(X[1], CryptNorth, X[2], CryptNorth, 0, 9); Line(X[2], CryptNorth, CryptEast, CryptNorth, 0, 10, 1); Line(X[1], CryptNorth, X[1], ShaftSouth, PI / 2, 11);
        for (int k = 0; k < 2; k++) { Line(WestX[k], CryptNorth, WestX[k + 1], CryptNorth, 0, 12 + k); Line(WestX[k + 1], VaultSouth, WestX[k], VaultSouth, PI, 14 + k); Line(VaultWest, WestZ[k], VaultWest, WestZ[k + 1], PI / 2, 16 + k); }
        // The ossuary beside the shaft: its walls are made of the dead.
        for (int k = 0; k < 2; k++)
        {
            float y = CryptFloor + k * CryptPlan.Storey; Thing(Part.Rooms, "stack", CreateScale((ShaftWall - CryptWest) / 2, 1, 1) * CreateTranslation((ShaftWall + CryptWest) / 2, y, CryptNorth + .16f), .5f);
            for (int i = 0; i < 4; i++) Thing(Part.Rooms, "stack", CreateRotationY(-PI / 2) * CreateTranslation(ShaftWall - .16f, y, ShaftSouth - 1 - 2 * i), .5f);
        }
        Row(Part.Rooms, new(ShaftWall, CryptFloor, CryptNorth), new(ShaftWall, CryptFloor, ShaftSouth), -PI / 2, i => $"crypt_wall{i % 3}", CryptPlan.Storey);
        // The shaft up to the chapel, and the free ends of its walls.
        for (int storey = 0; storey < 3; storey++)
        {
            float low = -1.2f + storey * CryptPlan.Storey; Row(Part.Shaft, new(ShaftWest, CryptFloor, ShaftSouth), new(ShaftWest, CryptFloor, CryptNorth), PI / 2, i => low + CryptPlan.Storey < 2 + i ? null : $"crypt_wall{(i + storey) % 3}", low); Row(Part.Shaft, new(ShaftEast, CryptFloor, CryptNorth), new(ShaftEast, CryptFloor, ShaftSouth), -PI / 2, i => low + CryptPlan.Storey < 5 - i ? null : $"crypt_wall{(i + storey + 1) % 3}", low);
        }
        Stone(Part.Shaft, "crypt_wall1", CreateScale(1, Lintel, 1) * CreateRotationY(PI) * CreateTranslation((ShaftWest + ShaftEast) / 2, -CryptPlan.Storey * Lintel, ShaftSouth - .30f));
        Stone(Part.Rooms, "crypt_end", CreateTranslation((ShaftWall + ShaftWest) / 2, CryptFloor, ShaftSouth)); Stone(Part.Rooms, "crypt_end", CreateScale(.9f, 1, 1) * CreateTranslation(ShaftEast + .32f, CryptFloor, ShaftSouth));
        foreach (float x in (float[])[ShaftWest - .15f, ShaftEast + .15f]) Stone(Part.Rooms, "crypt_cheek", CreateRotationY(PI / 2) * CreateTranslation(x, CryptFloor, StairFoot - 2), .05f, .4f, .3f);
        // The stairs from the ward run between plain walls under the open sky.
        for (int storey = 0; storey < 3; storey++)
        {
            float low = -1.2f + storey * CryptPlan.Storey, length = StairSouth - StairNorth - 1; string? Wall(float along) => low + CryptPlan.Storey < along * .5f ? null : $"crypt_wall{(int)(Any(along, storey) * 3)}"; int count = (int)Round(length / 2);
            Row(Part.Stairs, new(StairWest, CryptFloor, StairSouth), new(StairWest, CryptFloor, StairNorth + 1), PI / 2, i => Wall((count - i - 1) * 2), low); Row(Part.Stairs, new(StairEast, CryptFloor, StairNorth + 1), new(StairEast, CryptFloor, StairSouth), -PI / 2, i => Wall(i * 2), low);
        }
    }

    // ---- the ground
    /// <summary>How far the ground has sunk, up to four centimetres. Water stands where it is deep.</summary>
    public static float Sunk(float x, float z) { float a = Sin(x * .53f + 1.7f) * Cos(z * .47f + .6f) + .6f * Sin(x * .31f - z * .83f + 2.1f); return .040f * Math.Clamp(.5f + .62f * a, 0, 1); }
    private static void Ground()
    {
        void Tile(float x, float z)
        {
            float h00 = Sunk(x - 1, z - 1), h10 = Sunk(x + 1, z - 1), h01 = Sunk(x - 1, z + 1), h11 = Sunk(x + 1, z + 1); int turn = (int)(Any(x, z, 3) * 4); var tilt = Identity; tilt.M12 = -(h10 + h11 - h00 - h01) / 4; tilt.M32 = -(h01 + h11 - h00 - h10) / 4;
            Stone(Part.Rooms, $"crypt_floor{(int)(Any(z, x) * 4)}", CreateRotationY(PI / 2 * turn) * tilt * CreateTranslation(x, CryptFloor - (h00 + h10 + h01 + h11) / 4, z), 0, .10f, .55f);
        }
        for (float z = StairNorth + 1; z > CryptNorth; z -= 2) for (float x = CryptWest + 1; x < CryptEast; x += 2) if (z < StairNorth || x is > 13 and < 19) if (!(x == 7 && z < StairFoot)) Tile(x, z);
        for (float z = VaultSouth - 1; z > CryptNorth; z -= 2) for (float x = CryptWest - 1; x > VaultWest - 1; x -= 2) Tile(x, z);
    }
    private static void Steps()
    {
        for (int i = 0; i < 36; i++)
        {
            // Snow has blown onto the upper steps.
            Stone(Part.Stairs, $"crypt_step{i & 1}", CreateScale((i / 2 & 1) == 0 ? 1 : -1, 1, 1) * CreateRotationY(PI) * CreateTranslation((StairWest + StairEast) / 2, -(i + .5f) * CryptPlan.Riser, StairSouth - (i + 1) * CryptPlan.Tread), 0, Math.Clamp(1.3f - i * .06f, .1f, 1), .2f + .01f * i);
            Stone(Part.Shaft, $"crypt_stair{i & 1}", CreateScale((i / 2 & 1) == 0 ? 1 : -1, 1, 1) * CreateTranslation((ShaftWest + ShaftEast) / 2, CryptFloor + (i + .5f) * CryptPlan.Riser, StairFoot - i * CryptPlan.Tread), 0, .3f, .4f - .01f * i);
        }
    }

    // ---- the dead
    private static void Graves()
    {
        foreach (var (at, turn, lid) in Chests)
        {
            var place = CreateRotationY(turn) * CreateTranslation(at); float top = .74f, luck = Any(at.X, at.Z); Stone(Part.Rooms, "crypt_chest", place, 0, .6f, .35f);
            if (lid == "knight") Stone(Part.Rooms, "crypt_knight", CreateTranslation(0, top, 0) * place, 0, .7f, .1f); else if (lid == "lid") Stone(Part.Rooms, "crypt_lid", CreateRotationY(.02f) * CreateTranslation(0, top, .01f) * place, 0, .7f, .1f);
            else
            {
                Thing(Part.Rooms, "rest1", CreateTranslation(0, .165f, 0) * place, .8f);
                if (lid == "pushed") Stone(Part.Rooms, "crypt_lid", CreateRotationY(.24f - .08f * luck) * CreateTranslation(-.10f, top, .33f) * place, 0, .7f, .1f); else Stone(Part.Rooms, "crypt_lid", CreateTranslation(0, 0, .44f) * CreateRotationX(1.02f) * CreateTranslation(.22f, .01f, .56f) * place, 0, .5f, .3f);
            }
        }
        for (int i = 0; i < Coffins.Length; i++)
        {
            var (at, turn) = Coffins[i]; var place = CreateRotationY(turn) * CreateTranslation(at); int first = All.Count; Thing(Part.Rooms, "coffin", place, .35f, 0, .1f);
            // One lid leans on its coffin, the next lies beside it.
            Thing(Part.Rooms, "coffin_lid", i % 2 == 0 ? CreateTranslation(0, 0, -.37f) * CreateRotationX(-1.05f) * CreateRotationY(.05f) * CreateTranslation(.12f, .02f, .62f) * place : CreateRotationY(.35f) * CreateTranslation(.25f, .012f, .85f) * place, .4f, 0, .1f);
            Boxes[i] = (All[first], All[first + 1]);
        }
        foreach (var (at, _, name) in Loose) Thing(Part.Rooms, name, CreateRotationY(Any(at.X, at.Z) * 6) * CreateTranslation(at), .2f);
        foreach (var (x, z, size) in ((float, float, float)[])[(2.75f, -34.9f, 1), (4.5f, -35.3f, .8f), (2.7f, -31.4f, .75f), (-8.2f, -35.3f, 1), (19.3f, -35.3f, .95f), (12.8f, -8.75f, .7f), (19.35f, -20.6f, .7f), (-2.8f, -35.35f, .7f), (2.7f, -13.9f, .7f)]) Thing(Part.Rooms, "heap", CreateScale(size) * CreateRotationY(Any(x, z) * 6) * CreateTranslation(x, CryptFloor - .02f, z), .5f);
        // Roots find the crowns of the vaults and the joints near the walls.
        foreach (var (x, z, which) in ((float, float, int)[])[(16.9f, -17.2f, 0), (5.1f, -10.8f, 0), (11.4f, -31.0f, 1), (-6.1f, -32.3f, 0), (15.8f, -25.2f, 1), (-.6f, -23.0f, 1), (5.0f, -23.6f, 1), (18.2f, -31.2f, 0), (11.6f, -16.4f, 1), (3.4f, -32.6f, 1)])
        {
            var (west, east, north, south) = Room(x, z); float high = CryptPlan.Ceiling(x - (west + east) / 2, z - (north + south) / 2, (east - west) / 2, (south - north) / 2); Thing(Part.Rooms, $"roots{which}", CreateRotationY(Any(x, z) * 6) * CreateTranslation(x, CryptFloor + high + .03f, z), .1f);
        }
    }
    /// <summary>The bay around a point.</summary>
    public static (float West, float East, float North, float South) Room(float x, float z)
    {
        var (xs, zs) = x < CryptWest ? (WestX, WestZ) : (X, Z); int i = 0, k = 0; while (i < xs.Length - 2 && x > xs[i + 1]) i++; while (k < zs.Length - 2 && z < zs[k + 1]) k++; return (xs[i], xs[i + 1], zs[k + 1], zs[k]);
    }

    // ---- candles mark the way
    private static void Lights()
    {
        void Hill(int which, float x, float y, float z) => Light(Part.Rooms, $"hill{which}", CreateRotationY(Any(x, z) * 6) * CreateTranslation(x, CryptFloor + y - .008f, z));
        // From the stairs to the shaft.
        Hill(0, 13.35f, 0, -9.05f); Hill(2, 17.95f, 0, -8.75f); Hill(1, 8.55f, 0, -19.05f); Hill(2, 9.4f, 0, -20.35f); Hill(0, 5.25f, 0, -23.35f); Hill(2, 8.75f, 0, -23.55f);
        // Beside the dead, where somebody still comes to pray.
        Hill(2, 3.55f, 0, -29.3f); Hill(1, 3.7f, 0, -33.9f); Hill(2, 1.45f, 0, -28.7f); Hill(0, -8.45f, 0, -23.6f); Hill(2, 18.42f, 1.03f, -12.2f); Hill(2, 13.2f, 0, -14.55f); Hill(0, 2.6f, 0, -14.6f); Hill(1, 14.75f, 0, -28.75f); Hill(0, 11.2f, 0, -35.35f); Hill(2, -3.0f, 0, -35.3f); Hill(2, 19.35f, 0, -28.9f); Hill(1, 18.6f, 0, -18.55f); Hill(2, -.9f, 0, -20.6f);
        Light(Part.Rooms, "tree", CreateRotationY(.5f) * CreateTranslation(18.9f, CryptFloor, -26.6f)); Light(Part.Rooms, "tree", CreateRotationY(1.2f) * CreateTranslation(-8.3f, CryptFloor, -34.2f));
        foreach (var (name, at, _) in Braziers) if (name == "crypt") Light(Part.Rooms, "brazier", CreateTranslation(at));
    }
}
