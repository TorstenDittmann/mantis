using System.Numerics;
using static System.MathF;
using static MantisProject.Layout;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>A carved piece in the great hall, where the masons or the servants have left it.</summary>
/// <param name="Cell">Pieces of one cell are drawn together.</param>
/// <param name="Tint">Seed, soot, dust and wetness.</param>
/// <param name="Hangs">One bit for every pillar that it needs. It comes down with the first of them.</param>
/// <param name="Late">Seconds between the pillar's fall and its own.</param>
internal sealed record Stone(int Index, int Cell, string Name, Matrix4x4 Place, Vector4 Tint, int Hangs, float Late)
{
    public bool Furniture => Name is "throne" or "tree" or "crown" or "chain" or "brazier" || Name.StartsWith("hill");
    /// <summary>The table this belongs to or lies on, or -1.</summary>
    public int Table { get; init; } = -1;
}

/// <summary>The list of everything the hall is built of. The rules and the picture read the same one.</summary>
internal static class HallStones
{
    public static readonly List<Stone> All = [];
    /// <summary>Every flame and the piece that carries it.</summary>
    public static readonly List<(Stone Of, Fire Fire)> Flames = [];
    /// <summary>The bays from south to north: where each begins and ends and what vaults it has.</summary>
    public static readonly (float South, float North, Vault Nave, Vault Aisle)[] Bays =
        [.. Enumerable.Range(0, 5).Select(i => (HallSouth - 8f * i, HallSouth - 8f * (i + 1), HallPlan.Nave, HallPlan.Aisle)), (PillarZ[^1], HallNorth, HallPlan.Choir, HallPlan.ChoirAisle)];
    public static readonly float[] Trees = [-54.70f, -70.70f, -86.70f];

    /// <summary>The number of the free pillar at a point, or -1. West comes before east, and they count from the south.</summary>
    public static int Pillar(float x, float z) { int row = Array.FindIndex(PillarZ, p => Abs(p - z) < .5f); return row < 0 || Abs(Abs(x) - PillarX) > .5f ? -1 : row * 2 + (x > 0 ? 1 : 0); }
    public static Vector3 Foot(int pillar) => new(pillar % 2 == 0 ? -PillarX : PillarX, HallFloor, PillarZ[pillar / 2]);

    static HallStones()
    {
        // Pillars, and the same pillars half sunk into the walls to carry the outer ribs.
        float[] lines = [HallSouth, .. PillarZ, HallNorth];
        for (int line = 0; line < lines.Length; line++) foreach (float x in (float[])[-15.12f, -PillarX, PillarX, 15.12f])
            Shaft(line, new(x, HallFloor, line == 0 ? HallSouth + .1f : line == lines.Length - 1 ? HallNorth - .1f : lines[line]));
        for (int b = 0; b < Bays.Length; b++) Ceiling(b);
        Walls(); Ground(); Furnish(); Drape(); for (int t = 0; t < 6; t++) Feast(t);
        foreach (var tree in All.Where(s => s.Name == "tree")) { var foot = tree.Place.Translation; Wood.Add((tree, foot - new Vector3(.10f, 0, .10f), foot + new Vector3(.10f, 1.6f, .10f))); }
    }

    public static float Any(int a, int b = 0, int c = 0) { float s = Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f; return s - Floor(s); }
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => CreateRotationY(turn) * CreateTranslation(at);
    private static Stone Add(int cell, string name, Matrix4x4 place, Vector4 tint, int hangs = 0, float late = 0) { var s = new Stone(All.Count, cell, name, place, tint, hangs, late); All.Add(s); return s; }

    private static void Shaft(int line, Vector3 foot)
    {
        int id = line * 4 + (int)((foot.X + 20) / 8), pillar = Pillar(foot.X, foot.Z), hangs = pillar < 0 ? 0 : 1 << pillar; float y = foot.Y; void Lay(string name, float turn, float soot = 0, float dust = .4f, bool stays = false) => Add(line, name, Set(foot with { Y = y }, turn), new(Any(id, (int)(y * 10)), soot, dust, 0), stays ? 0 : hangs);
        Lay("base", PI / 2 * (id % 4), stays: true); y += HallPlan.Base;
        for (int k = 0; k < HallPlan.Drums; k++) { Lay($"course{(id * 3 + k * 2 + k / 5) % 5}", PI / 2 * ((id + k * 3) % 4)); y += HallPlan.Drum; }
        Lay("capital", PI / 2 * (id % 4), .15f, .8f);
    }

    // The load of a quarter of a bay runs down to one foot. Its stones let go one after the other, those near the pillar first.
    private static float Delay(Vector3 at, Vector3 foot, int seed) => .12f + .10f * Vector2.Distance(new(at.X, at.Z), new(foot.X, foot.Z)) + .28f * Any(seed, 11);

    /// <summary>The ribs and shells of one bay, over the nave and both aisles.</summary>
    private static void Ceiling(int bay)
    {
        var (south, north, nave, aisle) = Bays[bay]; float z = (south + north) / 2; bool choir = bay == Bays.Length - 1; string over = choir ? "choir" : "nave", beside = choir ? "choir_aisle" : "aisle";
        foreach (int side in (int[])[-1, 0, 1])
        {
            var vault = side == 0 ? nave : aisle; var middle = new Vector3(side * (PillarX + aisle.X), HallFloor + HallPlan.Spring, z); string name = side == 0 ? over : beside, plain = side == 0 ? "nave" : "aisle"; int all = 0;
            foreach (int sx in (int[])[-1, 1]) foreach (int sz in (int[])[-1, 1])
            {
                var foot = middle + new Vector3(sx * vault.X, 0, sz * vault.Z); int id = bay * 64 + (side + 1) * 16 + (sx + 1) * 2 + (sz + 1) / 2, pillar = Pillar(foot.X, foot.Z), hangs = pillar < 0 ? 0 : 1 << pillar; all |= hangs;
                Arch(bay, foot, middle, vault.Diagonal, name + "_rib", side == 0 ? 5 : 3, choir ? 1 : 2, id, hangs);
                // One arch across for every line of pillars: this bay lays the one on its northern side.
                if (sz < 0) Arch(bay, foot, foot with { X = middle.X }, vault.Across, plain + "_arch", side == 0 ? 5 : 3, side == 0 ? 2 : 1, id + 7, hangs);
                if (side == 0 || sx == side) { var edge = foot with { X = side != 0 ? side * (HallHalf + .22f) : foot.X }; Arch(bay, edge, edge with { Z = z }, vault.Along, choir ? "choir_arcade" : "arcade", 3, choir ? 1 : 2, id + 11, side == 0 ? hangs : 0); }
                foreach (var (part, seed) in Shells(name))
                {
                    // The hole follows no line: near the middle of the bay some stones hold on to the other side, and some go with a neighbour.
                    var at = middle + new Vector3(sx * seed.X, 0, sz * seed.Y); float border = Min(seed.X / vault.X, seed.Y / vault.Z); int own = hangs; float luck = Any(id, part, 21);
                    if (border < .34f && own != 0 && luck < .30f) own = 0; else if (border < .34f && luck > .72f) { bool overX = seed.X / vault.X < seed.Y / vault.Z; int other = Pillar(middle.X + (overX ? -sx : sx) * vault.X, z + (overX ? sz : -sz) * vault.Z); if (other >= 0) own |= 1 << other; }
                    Add(bay, $"{name}_shell{part}", CreateScale(sx, 1, sz) * CreateTranslation(middle), new(Any(id, part + 48), .10f, .5f, 0), own, Delay(at, foot, id * 9 + part));
                }
            }
            Add(bay, "boss", CreateRotationY(Any(bay, side) * 6) * CreateTranslation(middle + new Vector3(0, vault.Diagonal.Rise, 0)), new(Any(bay, side, 3), .1f, 0, 0), all, .9f);
        }
    }
    /// <summary>Where the quarry has put the middle of each piece of a shell, from the middle of its bay.</summary>
    public static IEnumerable<(int, Vector2)> Shells(string vault) => HallPlan.Seeds[vault].Select((s, i) => (i, s));

    private static void Arch(int bay, Vector3 foot, Vector3 toward, Bow bow, string name, int runs, int kinds, int id, int hangs)
    {
        var along = Vector3.Normalize(toward - foot); var across = Vector3.Cross(along, Vector3.UnitY); var turn = new Matrix4x4(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, across.X, across.Y, across.Z, 0, 0, 0, 0, 1);
        if (bow.Stilt > 0) { bool heavy = name.EndsWith("arcade"); float tall = heavy ? .5f : 1.9f; Add(bay, heavy ? "stilt_heavy" : "stilt_slim", CreateScale(-1, bow.Stilt / tall, 1) * turn * CreateTranslation(foot), new(Any(id, 5), .05f, .3f, 0), hangs, .1f); }
        var center = foot + along * bow.Radius + new Vector3(0, bow.Stilt, 0);
        for (int i = 0; i < runs; i++)
        {
            float angle = -PI / 2 + (i + .5f) * bow.Sweep / runs; Add(bay, $"{name}{(id + i) % kinds}", CreateRotationZ(-angle) * turn * CreateTranslation(center), new(Any(id, i, 2), .08f, .4f, 0), hangs, Delay(foot + along * (bow.Half * (i + .5f) / runs), foot, id * 5 + i));
        }
    }

    /// <summary>Side walls with their windows, the two ends of the aisles and the two ends of the nave.</summary>
    private static void Walls()
    {
        for (int b = 0; b < Bays.Length; b++)
        {
            var (south, north, _, _) = Bays[b]; float z = (south + north) / 2, wide = (south - north) / 8;
            Window(b, new(HallHalf, HallFloor, z), -PI / 2, wide); Window(b, new(-HallHalf, HallFloor, z), PI / 2, wide);
        }
        foreach (int side in (int[])[-1, 1]) { Window(0, new(side * 11.5f, HallFloor, HallSouth), PI, 1); Window(5, new(side * 11.5f, HallFloor, HallNorth), 0, 1); }
        foreach (int side in (int[])[-1, 1])
        {
            var half = CreateScale(side, 1, 1); Matrix4x4 south = CreateRotationY(PI) * CreateTranslation(0, HallFloor, HallSouth), north = CreateTranslation(0, HallFloor, HallNorth), aside = CreateTranslation(side * 4, 0, 0);
            Still(0, "wall_door", half * south); for (int k = 0; k < 3; k++) Still(0, "wall_plain", CreateTranslation(0, k * 3.78f, 0) * aside * south, k * .1f);
            Still(5, "wall_foot", aside * north); Still(5, "wall_low", aside * north); Still(5, "wall_eye", half * north); Still(5, "wall_low", CreateTranslation(0, 13.02f, 0) * aside * north);
        }
        Still(5, "rose", CreateTranslation(0, 14, HallNorth - .62f));
    }
    private static void Still(int cell, string name, Matrix4x4 place, float soot = 0, float dust = .5f, float wet = 0) => Add(cell, name, place, new(Any((int)(place.M41 * 7), (int)(place.M42 * 7), (int)(place.M43 * 7)), soot, dust, wet));
    /// <summary>Where the side windows stand, for their glass.</summary>
    public static readonly List<Matrix4x4> Windows = [];
    private static void Window(int cell, Vector3 at, float turn, float wide)
    {
        var place = CreateRotationY(turn) * CreateTranslation(at); foreach (string part in (string[])["wall_foot", "wall_sill", "wall_jamb", "wall_head"]) Still(cell, part, CreateScale(wide, 1, 1) * place);
        Still(cell, "tracery", CreateScale(wide, 1, 1) * CreateTranslation(0, 0, -.6f) * place, 0, .3f); Windows.Add(CreateScale(wide, 1, 1) * CreateTranslation(0, 0, -.61f) * place);
    }

    /// <summary>The floor in tiles of four metres, and the steps to the throne.</summary>
    private static void Ground()
    {
        for (int row = 0; row < 13; row++) for (int column = 0; column < 8; column++)
        {
            float x = (column - 3.5f) * 4, z = HallSouth - 2 - row * 4; if (z < DaisSouth - 3 && Abs(x) < 4) continue; int pick = (int)(Any(row, column, 4) * 3.4f); if (pick == 1 && Abs(x) < 3) pick = 0;
            Still(row / 2, $"floor{pick}", CreateRotationY(PI / 2 * (int)(Any(column, row) * 4)) * CreateTranslation(x, HallFloor, z), 0, Abs(x) < 8 ? -1 : .15f, .16f);
        }
        foreach (int side in (int[])[-1, 1]) Still(5, "dais", CreateScale(side, 1, 1) * CreateTranslation(0, HallFloor, HallNorth));
    }

    // ---- furniture and lights
    private static Stone Put(int cell, string name, Matrix4x4 place, float dust = .4f, float lit = 1, float burnt = 0, int hangs = 0, float late = 0) => Add(cell, name, place, new(Any((int)(place.M41 * 9), (int)(place.M43 * 9)), burnt, dust, lit), hangs, late);
    private static void Furnish()
    {
        Put(5, "throne", CreateTranslation(Throne + new Vector3(0, 0, -.35f)), .15f);
        foreach (int side in (int[])[-1, 1])
        {
            Candlelight(5, "brazier", new(side * 3.1f, DaisHeight, -96.2f), 0);
            foreach (float z in Trees) Candlelight(0, "tree", new(side * 6.35f, HallFloor, z), side * PI / 2 + .3f * side, 1 << Pillar(side * PillarX, z > -60 ? -56 : z > -80 ? -72 : -88), .55f);
            foreach (var (x, z, which) in ((float, float, int)[])[(2.55f, -92.55f, 1), (4.75f, -91.55f, 0), (3.4f, -93.4f, 2), (5.4f, -94.3f, 0), (14.62f, -60.6f, 2), (14.6f, -75.2f, 0)]) Candlelight(5, $"hill{which}", new(side * x, x > 14 ? HallFloor + .5f : z < -93 ? x < 4 ? HallFloor + .8f : HallFloor + .4f : z < -92 ? HallFloor + (x < 3 ? .4f : 0) : HallFloor, z), Any(which, (int)z) * 6);
        }
        foreach (float z in (float[])[-60, -76])
        {
            int hangs = 0; foreach (int side in (int[])[-1, 1]) foreach (int way in (int[])[-1, 1]) hangs |= 1 << Pillar(side * PillarX, z + 4 * way); var ring = new Vector3(0, HallFloor + 7.4f, z); Candlelight(1, "crown", ring, .2f, hangs, .95f);
            float top = HallFloor + HallPlan.Spring + HallPlan.Nave.Diagonal.Rise - .7f; for (float y = ring.Y + 1.99f; y < top; y += .5f) Put(1, "chain", CreateTranslation(0, y, z), hangs: hangs, late: .95f);
        }
    }
    /// <summary>The carpet to the throne, and the lord's banner beside every pillar.</summary>
    private static void Drape()
    {
        for (int k = 0; k < 10; k++) Still(k / 2, k == 0 ? "runner2" : k is 2 or 5 or 8 ? "runner1" : "runner0", (k & 1) == 1 && k != 5 ? CreateTranslation(.05f * Sin(k * 2.1f), HallFloor, DaisSouth + 2.8f + 38 - 4 * k) : CreateScale(-1, 1, 1) * CreateTranslation(.05f * Sin(k * 2.1f), HallFloor, DaisSouth + 2.8f + 38 - 4 * k), 0, .5f, 0);
        Still(5, "runner_steps", CreateTranslation(0, HallFloor, DaisSouth), .8f, .5f, .1f);
        for (int p = 0; p < 10; p++)
        {
            var foot = Foot(p); float side = Sign(foot.X), y = HallFloor + 8.75f; int hangs = 1 << p; var turn = side > 0 ? Identity : CreateRotationY(PI);
            Put(p / 2, "pole", turn * CreateTranslation(side * (PillarX - 1.78f), y, foot.Z), hangs: hangs, late: .30f); Add(p / 2, $"banner{(p * 2 + p / 4) % 3}", turn * CreateTranslation(side * (PillarX - 1.78f), y, foot.Z), new(Any(p, 5), 0, .5f, .25f * Any(p, 6)), hangs, .34f);
        }
    }

    /// <summary>The furniture one bumps into until it breaks or falls over: the piece, and the corners of its box.</summary>
    public static readonly List<(Stone Of, Vector3 Low, Vector3 High)> Wood = [];
    /// <summary>
    /// A long table against the wall of an aisle, as the last feast left it. Everything on it is a piece of its own, so that it can fly. The tables stand in
    /// the middle of the bays and need the pillars on both sides of them.
    /// </summary>
    private static void Feast(int t)
    {
        int side = t < 3 ? -1 : 1, row = t % 3, cell = 1 + row; float z = -60 - 8 * row, top = HallFloor + .800f; int hangs = 1 << Pillar(side * PillarX, z + 4) | 1 << Pillar(side * PillarX, z - 4);
        // Along the table, across it toward the middle of the hall, and up.
        Vector3 At(float along, float across, float up) => new(side * (13.48f - across), up, z + along); float Luck(int k) => Any(t, k, 7);
        Stone Lay(string name, float along, float across, float turn, float up = 0, float lit = 0) { var s = Add(cell, name, CreateRotationY(turn) * CreateTranslation(At(along, across, top + up)), new(Luck(name.Length + (int)(along * 20)), 0, .55f, lit), 0) with { Table = t }; return All[^1] = s; }
        var table = All[Add(cell, "table", CreateRotationY(PI / 2 * side) * CreateTranslation(At(0, 0, HallFloor)), new(Luck(0), 0, .6f, 0), hangs, 1.80f).Index] with { Table = t }; All[^1] = table; Vector3 middle = At(0, 0, HallFloor); Wood.Add((table, middle + new Vector3(-.47f, 0, -1.70f), middle + new Vector3(.47f, .80f, 1.70f)));
        float cloth = (Luck(1) - .5f) * .8f; if (t != 2) Lay("cover", cloth, 0, PI / 2 * side, -.80f); float On(float along) => t != 2 && Abs(along - cloth) < .58f ? .008f : .001f;
        // Places for eight. Some of the guests got up in a hurry.
        for (int k = 0; k < 8; k++)
        {
            float along = (k / 2 - 1.5f) * .78f + (Luck(k + 10) - .5f) * .12f, across = (k & 1) == 0 ? .27f : -.27f; if (Luck(k + 20) > .20f) Lay("plate", along, across, Luck(k + 30) * 6, On(along));
            if (Luck(k + 40) > .3f) { bool fell = Luck(k + 50) < .3f; float a = along + .19f, c = across * .82f; if (!fell) Lay("goblet", a, c, Luck(k + 60) * 6, On(a)); else { var s = Lay("goblet", a, c, 0); All[^1] = s with { Place = CreateRotationZ(PI / 2 - .05f) * CreateRotationY(Luck(k + 60) * 6) * CreateTranslation(At(a, c, top + On(a) + .042f)) }; } }
        }
        Lay("platter", (t & 1) == 0 ? .36f : -.40f, .02f, PI / 2 + (Luck(3) - .5f) * .5f, On(.36f)); Lay("jug", (t & 1) == 0 ? -.52f : .55f, -.05f, Luck(4) * 6, On(-.5f)); if (t is 1 or 4) Lay("jug", 1.25f, .06f, Luck(5) * 6, On(1.25f));
        foreach (var (along, lit) in ((float, bool)[])[(-1.02f, t is 0 or 2 or 4), (1.02f, t == 3)]) { var holder = Lay("holder", along, .0f, PI / 2 + Luck(6) - .5f, On(along), lit ? 1 : 0); if (lit) foreach (var fire in MantisProject.Candlelight.Of("holder", holder.Place)) Flames.Add((holder, fire)); }
        // Chairs: one still stands at the table, one has gone over backward. Two tables have a bench instead.
        Stone Seat(string name, Matrix4x4 place, Vector3 low, Vector3 high, float late) { var s = Add(cell, name, place, new(Luck(name.Length + 9), 0, .5f, 0), hangs, late); Wood.Add((s, low + HallFloor * Vector3.UnitY, high + HallFloor * Vector3.UnitY)); return s; }
        if (t is 1 or 5) { var at = At(-.35f, .92f, 0); Seat("bench", CreateRotationY(PI / 2 * side + .06f) * CreateTranslation(at with { Y = HallFloor }), at + new Vector3(-.16f, 0, -.95f), at + new Vector3(.16f, .465f, .95f), 1.95f); }
        else { var at = At(-.72f, .94f, 0); Seat("chair", CreateRotationY(side * PI / 2 + (Luck(8) - .5f) * .5f) * CreateTranslation(at with { Y = HallFloor }), at + new Vector3(-.29f, 0, -.29f), at + new Vector3(.29f, .74f, .29f), 1.95f); }
        if (t is not (1 or 3)) { var at = At(.95f, 1.18f, 0); float turn = side * PI / 2 + (Luck(9) - .5f) * .3f; Seat("chair", CreateRotationX(-PI / 2) * CreateRotationY(turn) * CreateTranslation(at with { Y = HallFloor + .262f }), at + new Vector3(side > 0 ? -1.30f : -.02f, 0, -.30f), at + new Vector3(side > 0 ? .02f : 1.30f, .50f, .30f), 2.05f); }
    }

    /// <summary>Set something that burns, and remember its flames.</summary>
    private static void Candlelight(int cell, string name, Vector3 at, float turn, int hangs = 0, float late = 0)
    {
        var place = CreateRotationY(turn) * CreateTranslation(at); var of = Put(cell, name, place, hangs: hangs, late: late); foreach (var fire in MantisProject.Candlelight.Of(name, place)) Flames.Add((of, fire));
    }
}
