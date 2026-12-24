using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A courier carries mail from a village to a depot and back over seeded hills. A steep ridge forces a detour until
/// the player digs a cut through it. The cut uncovers an old voxel wall, which the player then breaks. Ground
/// loads around the courier, so the ridge is evicted while it is at the depot and has to come back with the cut. The
/// errand takes a year. Leaves sprout as the courier sets off, turn at the depot and fall on the way back, and it comes
/// home through the snow. The run ends when the next spring has come.
/// </summary>
public sealed class ProjectGame : Game
{
    public const float Radius = 70, Speed = 8, Cell = .5f;
    private const float CutFloor = 3;
    public static readonly Vector3 HalfSize = new(.5f, .8f, .5f);
    private const float StepHeight = .3f;
    private static readonly Vector2 Village = new(-34, 0), Depot = new(104, 6);
    private static readonly TerrainNoise Hills = new(1201, 2, new(70, 5, 3), new(9, .4f, 2));

    // An old road leads over the pass, and a dry riverbed crosses it. Both are part of the generated ground, so they
    // need no edits and continue from tile to tile.
    private static readonly TerrainPath River = TerrainPath.Follow(Ridge, [new(66, -130), new(58, -70), new(63, -25), new(54, 20),
        new(62, 60), new(52, 130)], width: 7, shoulder: 6, depth: 1.2f, smoothing: 40, downhill: true);
    private static readonly TerrainPath Road = TerrainPath.Follow((x, z) => River.Shape(x, z, Ridge(x, z)), [Village, new(-26, 24),
        new(-9, 49), new(14, 52), new(34, 36), new(56, 22), new(80, 14), Depot], width: 2.6f, shoulder: 2, smoothing: 14);
    internal static readonly TerrainPath Cut = new([new(-14, CutFloor, 0), new(14, CutFloor, 0)], width: 8, shoulder: 4);

    internal static float Height(float x, float z) => Road.Shape(x, z, River.Shape(x, z, Ridge(x, z)));

    /// <summary>
    /// The ground as it looks. Ledges and gullies break up the flanks of the ridge, where nobody walks, and everything else
    /// is exactly the ground of the simulation.
    /// </summary>
    internal static float Craggy(float x, float z)
    {
        float height = Height(x, z), across = Math.Clamp(1 - MathF.Abs(x - 3 * Hills.Height(0, z) * .2f) / 11, 0, 1), end = Math.Clamp((42 - z) / 9, 0, 1);
        float flank = Math.Clamp(MathF.Min(across, 1 - across) * 5 - .35f, 0, 1) * end;
        if (flank == 0) return height;
        // Layers of rock: steep faces between ledges that are not quite level.
        float level = height + .9f * Crags.Height(x * .35f, z * .35f), step = level / 2.6f, part = step - MathF.Floor(step);
        float ledge = (MathF.Floor(step) + MathF.Min(1, part * part * (3 - 2 * part) * 1.15f)) * 2.6f - level;
        return height + flank * (.8f * ledge + 1.3f * Crags.Height(x, z));
    }

    private static readonly TerrainNoise Crags = new(9, 0, new TerrainLayer(7, 1, 3, Ridged: true));

    // The ridge ends at a pass in the north.
    private static float Ridge(float x, float z)
    {
        double side = Math.Clamp(1 - Math.Abs(x - 3 * Hills.Height(0, z) * .2) / 11, 0, 1);
        double end = Math.Clamp((44 - z) / 9, 0, 1);
        return (float)(Hills.Height(x, z) + 15 * side * side * (3 - 2 * side) * end * end * (3 - 2 * end));
    }

    // Nothing grows on the paths, in the future cut, around the huts or on steep ground. Trees stand in groves.
    private static readonly TerrainNoise Groves = new(77, 0, new TerrainLayer(38, 1, 2));

    private static float Room(Vector3 at, float slope, float steepest)
    {
        if (slope > steepest) return 0;
        float used = MathF.Max(MathF.Max(Road.Coverage(at.X, at.Z), River.Coverage(at.X, at.Z)), Cut.Coverage(at.X, at.Z));
        foreach (var place in (ReadOnlySpan<Vector2>)[Village, Depot])
            if (Vector2.Distance(place + new Vector2(-1, -4), new(at.X, at.Z)) < 6) return 0;
        return Math.Clamp(1 - used * 1.6f, 0, 1);
    }

    public TerrainScatter Grass { get; } = new(1, .8f, (p, slope) => Room(p, slope, .95f) * Math.Clamp(.75f - Groves.Height(p.X * 2, p.Z * 2), .15f, 1)) { MinScale = .7f, MaxScale = 1.5f };
    public TerrainScatter Shrubs { get; } = new(2, 3.5f, (p, slope) => Room(p, slope, .7f) * (.12f + .5f * MathF.Max(0, Groves.Height(p.X, p.Z))))
        { MinScale = .6f, MaxScale = 1.4f };

    // How likely a tree stands somewhere. The woods close in beyond the valley that the courier crosses.
    private static float Wooded(float x, float z) =>
        Math.Clamp(Groves.Height(x, z) * 3 - .1f + 1.1f * Math.Clamp((MathF.Max(MathF.Abs(z) - 66, MathF.Abs(x - 35) - 125)) / 30, 0, 1), 0, .8f);

    // All trees share one grid of places, so none stands in another. Each place belongs to one kind: pines keep to stands
    // of their own, birches to others, and cherries grow here and there.
    private static readonly TerrainNoise Stands = new(41, 0, new TerrainLayer(46, 1, 2)), Birches = new(43, 0, new TerrainLayer(33, 1, 2));
    private const int Pine = -1, Maple = 0, Birch = 1, Cherry = 2;

    /// <summary>The kind of the tree that stands at a place: -1 for pines, otherwise its number in Plants.Kinds.</summary>
    public int KindAt(Vector3 p)
    {
        float pick = Pick(p), stand = Stands.Height(p.X, p.Z) + .25f * (pick - .5f);
        if (stand > .2f) return Pine;
        if (pick > .87f) return Cherry;
        return Birches.Height(p.X, p.Z) + .5f * (pick - .4f) > .12f ? Birch : Maple;
    }

    // A random number from 0 to 1 for a place.
    private static float Pick(Vector3 p)
    {
        uint h = (uint)((int)MathF.Floor(p.X * 64) * 374761393 + (int)MathF.Floor(p.Z * 64) * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xffffff) / 16777216f;
    }

    private static TerrainScatter Woods(Func<Vector3, bool> grows) =>
        new(3, 3.2f, (p, slope) => Room(p, slope, .6f) > .99f && grows(p) ? Wooded(p.X, p.Z) : 0) { Jitter = .6f, MinScale = .7f, MaxScale = 1.5f };

    /// <summary>Every tree, whatever its kind.</summary>
    private static readonly TerrainScatter All = Woods(static _ => true);
    public TerrainScatter Pines => Trees(Pine);
    public TerrainScatter Trees(int kind) => Woods(p => KindAt(p) == kind);
    /// <summary>Flowers of the open meadow.</summary>
    public TerrainScatter Flowers { get; } = new(5, 1.1f, (p, slope) => Room(p, slope, .7f) * Math.Clamp(Birches.Height(p.X * 2.3f, p.Z * 2.3f + 50) * 1.5f, .02f, .55f)
        * (1 - Wooded(p.X, p.Z))) { Jitter = 1, MinScale = .7f, MaxScale = 1.25f };
    /// <summary>Places where leaves lie in autumn, below the trees that shed them.</summary>
    public TerrainScatter Litter { get; } = new(6, .95f, (p, slope) => slope > .8f ? 0 :
        Math.Clamp(Wooded(p.X, p.Z) * 1.7f - .1f, 0, .92f) * Math.Clamp(1.4f - 4 * Stands.Height(p.X, p.Z), 0, 1)) { Jitter = 1, MinScale = .8f, MaxScale = 1.5f };

    // Stones that broke off the ridge lie at its foot, and the river left others on its banks. They are there to look at, so
    // they keep off the route.
    private static float Rubble(Vector3 p, float slope)
    {
        float foot = MathF.Abs(p.X - 3 * Hills.Height(0, p.Z) * .2f), bank = River.Coverage(p.X, p.Z);
        if (slope > .9f || p.Z < 14 && p.Z > -14 && p.X < 30 || Road.Coverage(p.X, p.Z) > 0 || Cut.Coverage(p.X, p.Z) > 0) return 0;
        foreach (var place in (ReadOnlySpan<Vector2>)[Village, Depot])
            if (Vector2.Distance(place, new(p.X, p.Z)) < 11) return 0;
        // The way from the riverbed to the depot.
        if (p.X > 14 && MathF.Abs(p.Z - 3) < 5) return 0;
        return MathF.Max(Math.Clamp(1 - MathF.Abs(foot - 11.5f) / 4, 0, 1) * (p.Z < 40 ? 1 : 0), .55f * Math.Clamp(1 - MathF.Abs(bank - .3f) * 4, 0, 1)) + .012f;
    }

    private static int Sort(Vector3 p, int kinds) => Math.Min((int)(Pick(p) * kinds), kinds - 1);
    public TerrainScatter Stones(int kind) => new(7, 1.6f, (p, slope) => Sort(p, 7) == kind ? .75f * Rubble(p, slope) : 0) { Jitter = 1, MinScale = .22f, MaxScale = .95f };
    public TerrainScatter Boulders(int kind) => new(8, 5.5f, (p, slope) => Sort(p, 2) == kind ? .5f * Rubble(p, slope) - .01f : 0) { Jitter = 1, MinScale = 1.2f, MaxScale = 3.1f };
    private readonly List<ScatterPoint> _trees = [];

    // Append the trunks between two corners. The courier has to walk around them.
    private void Trunks(Vector2 from, Vector2 to)
    {
        _trees.Clear();
        All.Collect(_terrain, from, to, _trees);
        foreach (var tree in _trees)
            _solids.Add(new(tree.Position + new Vector3(0, 1, 0), new(.16f * tree.Scale, 2, .16f * tree.Scale)));
    }

    /// <summary>Grass, bare rock where it is steep, gravel in the riverbed and dirt on the road and in the cut.</summary>
    public TerrainMaterials Materials { get; }

    public ProjectGame() => Materials = new(
        new TerrainMaterial("grass"),
        new TerrainMaterial("rock", Slope: TerrainBand.Above(.85f, .3f)),
        new TerrainMaterial("gravel", Mask: River.Coverage),
        new TerrainMaterial("dirt", Mask: (x, z) => MathF.Max(Road.Coverage(x, z), _stage > 0 ? Cut.Coverage(x, z) : 0)));

    /// <summary>Grass that the courier and the falling wall press down.</summary>
    public PlantContacts Pressed { get; } = new();

    private Terrain _terrain = null!;
    private VoxelWorld _voxels = null!;
    private NavMesh _mesh = null!;
    private NavCrowd _crowd = null!;
    private CharacterMotor _courier = null!;
    private Vector3 _before;
    private readonly List<PhysicsBox> _solids = [];
    private int _agent, _stage, _loaded, _evicted;
    private bool _outbound, _home, _ridgeLoaded;
    private float _facing, _facingBefore, _walked, _walkedBefore;
    private string _cut = "";

    public override string Title => "Ridgeway";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => _stage switch { 0 => "Dig through the ridge", 1 => "Break the wall", _ => "" };
    public Terrain Terrain => _terrain;
    public VoxelWorld Voxels => _voxels;
    public NavAgent Courier => _crowd[_agent];
    /// <summary>The courier's feet between the previous tick (0) and the current one (1).</summary>
    public Vector3 Feet(float blend) => Vector3.Lerp(_before, _courier.Feet, blend);
    /// <summary>Which way the courier looks, in radians around the vertical axis, and how far it has walked.</summary>
    public (float Facing, float Walked) Stride(float blend) =>
        (_facingBefore + MathF.IEEERemainder(_facing - _facingBefore, MathF.Tau) * blend, float.Lerp(_walkedBefore, _walked, blend));
    public bool Outbound => _outbound;
    public bool Home => _home;
    public int Stage => _stage;
    public Vector3 Place(bool depot) => On(depot ? Depot : Village);

    /// <summary>The tick on which the leaves are out again and the year is full.</summary>
    private static readonly int Spring = Almanac.TickOf(1.1);
    public override bool IsComplete => _home && Tick >= Spring;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use), new(120, GameInput.Use), new(3600, GameInput.None)]);

    private Vector3 On(Vector2 p) => new(p.X, _terrain.Height(p.X, p.Y), p.Y);

    protected override void OnReset()
    {
        _view?.Dispose();
        _view = null;
        Pressed.Clear();
        _terrain = new(Height, capacity: 64);
        _terrain.Stream(Village, Radius);
        // The wall stands on the floor of the future cut, deep inside the ridge.
        _voxels = new(Cell);
        int floor = (int)(CutFloor / Cell);
        for (int y = floor - 2; y < floor + 7; y++)
            for (int z = -11; z < 11; z++)
                for (int x = 0; x < 2; x++) _voxels.Set(x, y, z, (byte)(1 + (x * 5 + y * 3 + z * 7 & 1)));
        _solids.Clear();
        _voxels.Query(PhysicsBox.FromBounds(new(-50), new(50)), _solids);
        Trunks(new(-140, -120), new(210, 140));
        _mesh = new(new(HalfSize + new Vector3(.01f, 0, .01f), StepHeight), CollectionsMarshal.AsSpan(_solids), terrain: _terrain);
        _crowd = new(_mesh);
        _courier = new(On(Village), HalfSize);
        _before = _courier.Feet;
        _agent = _crowd.Add(_courier.Feet, Speed, radius: .5f);
        _stage = _loaded = _evicted = 0;
        _outbound = _ridgeLoaded = true;
        _home = false;
        _cut = "";
        _facing = _facingBefore = _walked = _walkedBefore = 0;
    }

    protected override void OnTick(GameInput input)
    {
        _before = _courier.Feet;
        (_facingBefore, _walkedBefore) = (_facing, _walked);
        if (Almanac.Name(Tick) is var season && season != Almanac.Name(Tick - 1)) Emit(new(season, "year"));
        if (input == GameInput.Use) Work();
        int before = _terrain.Count;
        var tiles = _terrain.Tiles.ToHashSet();
        // One tile per tick spreads the cost. The radius leaves far more ground than a tick of walking needs.
        _terrain.Stream(new(_courier.Feet.X, _courier.Feet.Z), Radius, maxLoads: 1);
        int loaded = _terrain.Tiles.Count(t => !tiles.Contains(t));
        _loaded += loaded;
        _evicted += before + loaded - _terrain.Count;
        CheckTheRidge();

        _crowd.SetGoal(_agent, Place(_outbound));
        _crowd.Step();
        var go = Courier.Velocity;
        // Gather the voxels around the body for this tick's move.
        _solids.Clear();
        var reach = HalfSize + new Vector3(.5f);
        var center = _courier.Feet + Vector3.UnitY * HalfSize.Y;
        _voxels.Query(PhysicsBox.FromBounds(center - reach, center + reach), _solids);
        Trunks(new(center.X - 1, center.Z - 1), new(center.X + 1, center.Z + 1));
        _courier.Traverse(new(go.X, go.Z), CollectionsMarshal.AsSpan(_solids), stepHeight: StepHeight, acceleration: 60, terrain: _terrain);
        _crowd.Place(_agent, _courier.Feet);
        var moved = new Vector2(_courier.Feet.X - _before.X, _courier.Feet.Z - _before.Z);
        _walked += moved.Length();
        if (moved.Length() > .02f) _facing += MathF.IEEERemainder(MathF.Atan2(moved.X, moved.Y) - _facing, MathF.Tau) * .15f;
        Pressed.Touch(_courier.Feet, 1.3f);
        Pressed.Step();

        if (_home) return;
        var goal = Place(_outbound);
        if (Vector2.Distance(new(goal.X, goal.Z), new(_courier.Feet.X, _courier.Feet.Z)) > .5f) return;
        Emit(new(_outbound ? "delivered" : "returned", "courier"));
        if (!_outbound) _home = true;
        _outbound = false;
    }

    private void Work()
    {
        if (_stage == 0)
        {
            // The view asks for the materials again once the ground changes.
            _stage++;
            _terrain.Carve(Cut);
            Emit(new("dug", "ridge"));
        }
        else if (_stage == 1)
        {
            var hole = PhysicsBox.FromBounds(new(0, CutFloor - 1, -2), new(1, CutFloor + 4, 2));
            // One row below the ground too, so no brick shares its plane.
            for (int y = (int)(CutFloor / Cell) - 1; y < (int)(CutFloor / Cell) + 7; y++)
                for (int z = -4; z < 4; z++)
                    for (int x = 0; x < 2; x++) _voxels.Set(x, y, z, 0);
            // Terrain updates the navigation mesh by itself. Voxels are solids, so pass the ones around the hole.
            var (min, max) = _mesh.UpdateBounds(hole);
            _solids.Clear();
            _voxels.Query(PhysicsBox.FromBounds(new(min.X, -50, min.Y), new(max.X, 50, max.Y)), _solids);
            Trunks(min, max);
            _mesh.Update(hole, CollectionsMarshal.AsSpan(_solids));
            _stage++;
            Pressed.Blast(new(.5f, CutFloor, 0), 12);
            Emit(new("broken", "wall"));
        }
        else return;
        _cut = Digest();
    }

    // The ridge tiles must come back exactly as they were left.
    private static readonly TerrainTile[] RidgeTiles = [new(-1, -1), new(0, -1), new(-1, 0), new(0, 0)];

    private void CheckTheRidge()
    {
        bool loaded = RidgeTiles.All(_terrain.Contains);
        if (loaded == _ridgeLoaded) return;
        if (loaded || !RidgeTiles.Any(_terrain.Contains))
        {
            _ridgeLoaded = loaded;
            Emit(new(loaded ? Digest() == _cut ? "restored" : "damaged" : "evicted", "ridge"));
        }
    }

    private string Digest()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var tile in RidgeTiles) hash.AppendData(MemoryMarshal.AsBytes(_terrain.Samples(tile)));
        return Convert.ToHexString(hash.GetHashAndReset())[..16];
    }

    public override JsonObject State => new()
    {
        ["courier"] = new JsonObject
        {
            ["x"] = MathF.Round(_courier.Feet.X, 3), ["y"] = MathF.Round(_courier.Feet.Y, 3), ["z"] = MathF.Round(_courier.Feet.Z, 3),
            ["ground"] = MathF.Round(_terrain.Height(_courier.Feet.X, _courier.Feet.Z), 3), ["grounded"] = _courier.Grounded,
            ["on"] = Materials.Find(_terrain, _courier.Feet.X, _courier.Feet.Z).Name,
            ["errand"] = _outbound ? "to the depot" : "home", ["route"] = MathF.Round(Courier.Path?.Length ?? 0, 2),
        },
        ["year"] = Year(),
        ["terrain"] = new JsonObject
        {
            ["tiles"] = _terrain.Count, ["loaded"] = _loaded, ["evicted"] = _evicted, ["edits"] = _terrain.EditCount, ["cut"] = _cut,
        },
        ["mesh"] = new JsonObject { ["version"] = _mesh.Version, ["tilesBuilt"] = _mesh.TilesBuilt },
    };

    // What the calendar does to the place where the courier stands.
    private JsonObject Year()
    {
        var (weather, ground) = (Almanac.Weather.Conditions(Tick), Almanac.Weather.Surfaces(Tick));
        var tree = Almanac.Season(Tick).At(_courier.Feet);
        return new()
        {
            ["season"] = Almanac.Name(Tick), ["day"] = (int)(Almanac.Day(Tick) % 365), ["temperature"] = MathF.Round(weather.Temperature, 1),
            ["leaves"] = MathF.Round(tree.Leaves, 3), ["turned"] = MathF.Round(tree.Turned, 3), ["wet"] = MathF.Round(ground.Wetness, 3), ["snow"] = MathF.Round(ground.Snow, 3),
        };
    }

    private View? _view;
    public override IEnumerable<ImpostorBake> ImpostorBakes() => [Plants.FarPine, .. Plants.Kinds.Where(k => !k.Blooms).Select(Plants.Far)];
    /// <summary>Hosts prepare the first snow and the first rain while loading. Their shaders are half of the game's.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect) => new[] { 140, 1370 }.Select(tick => (_view ??= new(this)).Draw(this, 1, aspect, tick));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect, TickAt(blend));
}
