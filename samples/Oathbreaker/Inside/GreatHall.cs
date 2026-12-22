using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Layout;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>The great hall: ten pillars, a vault on ribs, and the throne at its end.</summary>
internal sealed class GreatHall
{
    private readonly Dictionary<string, Carving> _kit = Fittings.Load("hall").ToDictionary(k => k.Key, k => k.Value.With(Finish.Limestone));
    private readonly Stonework _stones = new();
    /// <summary>The bays from south to north: where each begins, how deep it is and what vaults it has.</summary>
    public static readonly (float South, float North, Vault Nave, Vault Aisle)[] Bays =
        [.. Enumerable.Range(0, 5).Select(i => (HallSouth - 8f * i, HallSouth - 8f * (i + 1), HallPlan.Nave, HallPlan.Aisle)), (PillarZ[^1], HallNorth, HallPlan.Choir, HallPlan.ChoirAisle)];

    public GreatHall()
    {
        // Pillars, and the same pillars half sunk into the walls to carry the outer ribs.
        float[] lines = [HallSouth, .. PillarZ, HallNorth];
        for (int line = 0; line < lines.Length; line++) foreach (float x in (float[])[-15.12f, -PillarX, PillarX, 15.12f])
        {
            float z = line == 0 ? HallSouth + .1f : line == lines.Length - 1 ? HallNorth - .1f : lines[line]; Pillar(line, new(x, HallFloor, z));
        }
        for (int b = 0; b < Bays.Length; b++) Ceiling(b);
        Walls(); Ground(); Furnish();
        Batch Panes(Mesh mesh, IEnumerable<Matrix4x4> places) => new(mesh, [.. places.Select(p => new Instance(p, Vector4.One))]) { Passes = RenderPass.Color };
        for (int k = 0; k < 2; k++) _glass.Add(Panes(Finish.Glass($"lancet{k}", new(-1.5f, 4.9f), new(1.5f, 15.119f)), _windows.Where((_, i) => (i / 2 + i) % 2 == k)));
        _glass.Add(Panes(Finish.Glass("rose", new(-4.6f), new(4.6f)), [CreateTranslation(RoseWindow - new Vector3(0, 0, .63f))]));
    }
    private readonly List<Matrix4x4> _windows = []; private readonly List<Batch> _glass = [];

    /// <summary>Side walls with their windows, the two ends of the aisles and the two ends of the nave.</summary>
    private void Walls()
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
            Stone(0, "wall_door", half * south); for (int k = 0; k < 3; k++) Stone(0, "wall_plain", CreateTranslation(0, k * 3.78f, 0) * aside * south, k * .1f);
            Stone(5, "wall_foot", aside * north); Stone(5, "wall_low", aside * north); Stone(5, "wall_eye", half * north); Stone(5, "wall_low", CreateTranslation(0, 13.02f, 0) * aside * north);
        }
        Stone(5, "rose", CreateTranslation(0, 14, HallNorth - .62f));
    }
    private void Stone(int cell, string name, Matrix4x4 place, float soot = 0, float dust = .5f, float wet = 0) => _stones.Set(cell, new(_kit[name], place, new(Any((int)(place.M41 * 7), (int)(place.M42 * 7), (int)(place.M43 * 7)), soot, dust, wet)));
    private void Window(int cell, Vector3 at, float turn, float wide)
    {
        var place = CreateRotationY(turn) * CreateTranslation(at); foreach (string part in (string[])["wall_foot", "wall_sill", "wall_jamb", "wall_head"]) Stone(cell, part, CreateScale(wide, 1, 1) * place);
        Stone(cell, "tracery", CreateScale(wide, 1, 1) * CreateTranslation(0, 0, -.6f) * place, 0, .3f); _windows.Add(CreateScale(wide, 1, 1) * CreateTranslation(0, 0, -.61f) * place);
    }

    /// <summary>The floor in tiles of four metres, and the steps to the throne.</summary>
    private void Ground()
    {
        for (int row = 0; row < 13; row++) for (int column = 0; column < 8; column++)
        {
            float x = (column - 3.5f) * 4, z = HallSouth - 2 - row * 4; if (z < DaisSouth - 3 && Abs(x) < 4) continue; int pick = (int)(Any(row, column, 4) * 3.4f); if (pick == 1 && Abs(x) < 3) pick = 0;
            Stone(row / 2, $"floor{pick}", CreateRotationY(PI / 2 * (int)(Any(column, row) * 4)) * CreateTranslation(x, HallFloor, z), 0, .15f, .16f);
        }
        foreach (int side in (int[])[-1, 1]) Stone(5, "dais", CreateScale(side, 1, 1) * CreateTranslation(0, HallFloor, HallNorth));
    }

    /// <summary>What one bumps into: pillars with their feet, the benches along the walls and the furniture.</summary>
    public static void Lay(Level level)
    {
        foreach (float z in PillarZ) foreach (int side in (int[])[-1, 1])
        {
            void Post(float x, float deep, float bottom, float top) => level.Box(side * PillarX - x, side * PillarX + x, HallFloor + bottom, HallFloor + top, z - deep, z + deep);
            Post(.99f, .42f, 0, .42f); Post(.42f, .99f, 0, .42f); Post(.72f, .72f, 0, .42f); Post(.90f, .30f, .42f, 1.06f); Post(.30f, .90f, .42f, 1.06f); Post(.66f, .66f, .42f, HallPlan.Spring);
        }
        foreach (int side in (int[])[-1, 1])
        {
            level.Box(side < 0 ? -HallHalf : HallHalf - .42f, side < 0 ? .42f - HallHalf : HallHalf, HallFloor, HallFloor + .5f, HallNorth, HallSouth); float x = side * 11.5f; level.Box(x - 3.5f, x + 3.5f, HallFloor, HallFloor + .5f, HallNorth, HallNorth + .42f); level.Box(x - 3.5f, x + 3.5f, HallFloor, HallFloor + .5f, HallSouth - .42f, HallSouth);
            level.Box(side * 3.1f - .36f, side * 3.1f + .36f, DaisHeight, DaisHeight + 1.1f, -96.56f, -95.84f); foreach (float z in Trees) level.Box(side * 6.35f - .10f, side * 6.35f + .10f, HallFloor, HallFloor + 1.6f, z - .10f, z + .10f);
        }
        level.Box(-.72f, .72f, DaisHeight, DaisHeight + .55f, Throne.Z - .80f, Throne.Z + .15f); level.Box(-.72f, .72f, DaisHeight + .55f, DaisHeight + 3, Throne.Z - .80f, Throne.Z - .52f);
    }
    private static readonly float[] Trees = [-57.35f, -73.35f, -86.65f];

    private static float Any(int a, int b = 0, int c = 0) => Fract(Sin(a * 12.9898f + b * 78.233f + c * 37.719f) * 43758.5453f);
    private static float Fract(float x) => x - Floor(x);
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => CreateRotationY(turn) * CreateTranslation(at);

    private void Pillar(int line, Vector3 foot)
    {
        int id = line * 4 + (int)((foot.X + 20) / 8); float y = foot.Y; void Lay(string name, float turn, float soot = 0, float dust = .4f) => _stones.Set(line, new(_kit[name], Set(foot with { Y = y }, turn), new(Any(id, (int)(y * 10)), soot, dust, 0)));
        Lay("base", PI / 2 * (id % 4)); y += HallPlan.Base;
        for (int k = 0; k < HallPlan.Drums; k++) { Lay($"course{(id * 3 + k * 2 + k / 5) % 5}", PI / 2 * ((id + k * 3) % 4)); y += HallPlan.Drum; }
        Lay("capital", PI / 2 * (id % 4), .15f, .8f);
    }

    /// <summary>The ribs and shells of one bay, over the nave and both aisles.</summary>
    private void Ceiling(int bay)
    {
        var (south, north, nave, aisle) = Bays[bay]; float z = (south + north) / 2; bool choir = bay == Bays.Length - 1; string over = choir ? "choir" : "nave", beside = choir ? "choir_aisle" : "aisle";
        foreach (int side in (int[])[-1, 0, 1])
        {
            var vault = side == 0 ? nave : aisle; var middle = new Vector3(side * (PillarX + aisle.X), HallFloor + HallPlan.Spring, z); string name = side == 0 ? over : beside, plain = side == 0 ? "nave" : "aisle";
            foreach (int sx in (int[])[-1, 1]) foreach (int sz in (int[])[-1, 1])
            {
                var foot = middle + new Vector3(sx * vault.X, 0, sz * vault.Z); int id = bay * 64 + (side + 1) * 16 + (sx + 1) * 2 + (sz + 1) / 2;
                Arch(bay, foot, middle, vault.Diagonal, name + "_rib", side == 0 ? 5 : 3, choir ? 1 : 2, id);
                // One arch across for every line of pillars: this bay lays the one on its northern side.
                if (sz < 0) Arch(bay, foot, foot with { X = middle.X }, vault.Across, plain + "_arch", side == 0 ? 5 : 3, side == 0 ? 2 : 1, id + 7);
                if (side == 0 || sx == side) Arch(bay, foot with { X = side != 0 && sx == side ? side * (HallHalf + .22f) : foot.X }, foot with { X = side != 0 && sx == side ? side * (HallHalf + .22f) : foot.X, Z = z }, vault.Along, choir ? "choir_arcade" : "arcade", 3, choir ? 1 : 2, id + 11);
                foreach (var (key, carving) in _kit) if (key.StartsWith(name + "_shell")) _stones.Set(bay, new(carving, CreateScale(sx, 1, sz) * CreateTranslation(middle), new(Any(id, key[^1]), .10f, .5f, 0)));
            }
            _stones.Set(bay, new(_kit["boss"], CreateRotationY(Any(bay, side) * 6) * CreateTranslation(middle + new Vector3(0, vault.Diagonal.Rise, 0)), new(Any(bay, side, 3), .1f, 0, 0)));
        }
    }

    private void Arch(int bay, Vector3 foot, Vector3 toward, Bow bow, string name, int runs, int kinds, int id)
    {
        var along = Vector3.Normalize(toward - foot); var across = Vector3.Cross(along, Vector3.UnitY); var turn = new Matrix4x4(along.X, along.Y, along.Z, 0, 0, 1, 0, 0, across.X, across.Y, across.Z, 0, 0, 0, 0, 1);
        if (bow.Stilt > 0) { bool heavy = name.EndsWith("arcade"); float tall = heavy ? .5f : 1.9f; _stones.Set(bay, new(_kit[heavy ? "stilt_heavy" : "stilt_slim"], CreateScale(-1, bow.Stilt / tall, 1) * turn * CreateTranslation(foot), new(Any(id, 5), .05f, .3f, 0))); }
        var center = foot + along * bow.Radius + new Vector3(0, bow.Stilt, 0);
        for (int i = 0; i < runs; i++)
        {
            float angle = -PI / 2 + (i + .5f) * bow.Sweep / runs; _stones.Set(bay, new(_kit[$"{name}{(id + i) % kinds}"], CreateRotationZ(-angle) * turn * CreateTranslation(center), new(Any(id, i, 2), .08f, .4f, 0)));
        }
    }

    private readonly Instance[] _lid = [.. Bays.SelectMany(b => new[] { Lid(-15.8f, 15.8f, 22.24f, 22.36f, b.North, b.South), Lid(-15.9f, -15.7f, 19.4f, 22.3f, b.North, b.South), Lid(15.7f, 15.9f, 19.4f, 22.3f, b.North, b.South) }), Lid(-15.9f, 15.9f, 19.4f, 22.3f, HallNorth - .9f, HallNorth - .7f), Lid(-15.9f, 15.9f, 19.4f, 22.3f, HallSouth + .7f, HallSouth + .9f)];
    private static Instance Lid(float west, float east, float bottom, float top, float north, float south) => new(CreateScale(east - west, top - bottom, south - north) * CreateTranslation((west + east) / 2, (bottom + top) / 2, (north + south) / 2), Vector4.One);
    private static readonly Mesh Boards = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.02f, .017f, .015f, 1), 0, .95f) };

    // ---- furniture and lights
    private readonly Dictionary<string, Carving> _fittings = Fittings.Load("fittings").ToDictionary(k => k.Key, k => k.Value.With(Finish.Fitting));
    private readonly List<Fire> _fires = [];
    private void Put(int cell, string name, Matrix4x4 place, float dust = .4f, float lit = 1, float burnt = 0) => _stones.Set(cell, new(_fittings[name], place, new(Any((int)(place.M41 * 9), (int)(place.M43 * 9)), burnt, dust, lit)));
    private void Furnish()
    {
        Put(5, "throne", CreateTranslation(Throne + new Vector3(0, 0, -.35f)), .15f);
        foreach (int side in (int[])[-1, 1])
        {
            Flames(5, "brazier", new(side * 3.1f, DaisHeight, -96.2f), 0); foreach (float z in Trees) Flames(0, "tree", new(side * 6.35f, HallFloor, z), side * PI / 2 + .3f * side);
            foreach (var (x, z, which) in ((float, float, int)[])[(2.55f, -92.55f, 1), (4.75f, -91.55f, 0), (3.4f, -93.4f, 2), (5.4f, -94.3f, 0), (14.62f, -60.6f, 2), (14.6f, -75.2f, 0)]) Flames(5, $"hill{which}", new(side * x, x > 14 ? HallFloor + .5f : z < -93 ? x < 4 ? HallFloor + .8f : HallFloor + .4f : z < -92 ? HallFloor + (x < 3 ? .4f : 0) : HallFloor, z), Any(which, (int)z) * 6);
        }
        foreach (float z in (float[])[-60, -76]) { var ring = new Vector3(0, HallFloor + 7.4f, z); Flames(1, "crown", ring, .2f); float top = HallFloor + HallPlan.Spring + HallPlan.Nave.Diagonal.Rise - .7f; for (float y = ring.Y + 1.99f; y < top; y += .5f) Put(1, "chain", CreateTranslation(0, y, z)); }
    }
    /// <summary>Set something that burns, and remember its flames.</summary>
    private void Flames(int cell, string name, Vector3 at, float turn)
    {
        var place = CreateRotationY(turn) * CreateTranslation(at); Put(cell, name, place);
        void Light(Vector3 wick, float size, float bright = 1) => _fires.Add(new(Flame.Candle, Vector3.Transform(wick, place), size, 1, bright));
        if (name == "brazier") _fires.Add(new(Flame.Brazier, at + new Vector3(0, .98f, 0), .8f)); else if (name == "tree") foreach (var (foot, tall) in Wicks.Tree) Light(foot + new Vector3(0, tall + .004f, 0), 1); else if (name == "crown") foreach (var (foot, tall) in Wicks.Crown) Light(foot + new Vector3(0, tall + .004f, 0), 1.1f);
        else { var hill = Wicks.Hills[name[^1] - '0']; float reach = hill.Max(c => new Vector2(c.Foot.X, c.Foot.Z).Length()); foreach (var (foot, tall, _) in hill) Light(foot + new Vector3(0, Wicks.Mound(new Vector2(foot.X, foot.Z).Length(), reach) + tall + .004f, 0), .9f, .45f); }
    }

    public void Draw(Scene scene, World world, in Sight sight)
    {
        _stones.AppendTo(scene); scene.Batches.AddRange(_glass);
        // Boards over the vault keep the sky out until a bay falls.
        scene.Batches.Add(new(Boards, _lid)); sight.Fires.AddRange(_fires);
    }
}
