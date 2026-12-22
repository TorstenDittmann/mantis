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
/// loads around the courier, so the ridge is evicted while it is at the depot and has to come back with the cut.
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
    private static readonly TerrainPath Cut = new([new(-14, CutFloor, 0), new(14, CutFloor, 0)], width: 8, shoulder: 4);

    internal static float WideHeight(float x, float z) => Cut.Shape(x, z, Height(x, z));
    private static float Height(float x, float z) => Road.Shape(x, z, River.Shape(x, z, Ridge(x, z)));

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
    public TerrainScatter Pines { get; } = new(3, 3.2f, (p, slope) => Room(p, slope, .6f) > .99f ? Math.Clamp(Groves.Height(p.X, p.Z) * 3 - .1f, 0, .8f) : 0)
        { Jitter = .6f, MinScale = .7f, MaxScale = 1.5f };
    private readonly List<ScatterPoint> _trees = [];

    // Append the trunks between two corners. The courier has to walk around them.
    private void Trunks(Vector2 from, Vector2 to)
    {
        _trees.Clear();
        Pines.Collect(_terrain, from, to, _trees);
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

    /// <summary>A gusty day. The gusts cross the hills with the wind and bend the grass before the trees behind it.</summary>
    public static WeatherTimeline Weather { get; } = new(31, new WeatherKey(0) { Wind = new(8, 3), Gusts = 1 });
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
    private string _cut = "";

    public override string Title => "Ridgeway";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => _stage switch { 0 => "Dig through the ridge", 1 => "Break the wall", _ => "" };
    public Terrain Terrain => _terrain;
    public VoxelWorld Voxels => _voxels;
    public NavAgent Courier => _crowd[_agent];
    /// <summary>The courier's feet between the previous tick (0) and the current one (1).</summary>
    public Vector3 Feet(float blend) => Vector3.Lerp(_before, _courier.Feet, blend);
    public bool Outbound => _outbound;
    public int Stage => _stage;
    public Vector3 Place(bool depot) => On(depot ? Depot : Village);

    public override bool IsComplete => _home || Timing.Has("until") && Tick >= Timing.Value("until", 0);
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
    }

    protected override void OnTick(GameInput input)
    {
        _before = _courier.Feet;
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
        Pressed.Touch(_courier.Feet, 1.3f);
        Pressed.Step();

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
        ["terrain"] = new JsonObject
        {
            ["tiles"] = _terrain.Count, ["loaded"] = _loaded, ["evicted"] = _evicted, ["edits"] = _terrain.EditCount, ["cut"] = _cut,
        },
        ["mesh"] = new JsonObject { ["version"] = _mesh.Version, ["tilesBuilt"] = _mesh.TilesBuilt },
    };

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect, (float)(TickAt(blend) / 60), Weather.Wind(TickAt(blend)));
}
