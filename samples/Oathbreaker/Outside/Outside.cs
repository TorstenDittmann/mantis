using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The pass, the bridge, the gatehouse, the ward, the walls and the bell tower.</summary>
internal sealed partial class Outside : Place
{
    private Masonry? _stone, _door;
    private Keep? _keep;
    private Traces? _traces;
    private Carvings? _carvings;
    private ResidentScene? _land, _far;
    private readonly Gatehouse _gate = new();
    private readonly BellTower _tower = new();
    private readonly Ravens _ravens = new();

    public override void Lay(Level level) => LaySolids(level);
    public override void Reset() { _tower.Reset(); _ravens.Reset(); }
    public override void Tick(World world) { _gate.Tick(world); _tower.Tick(world); _ravens.Tick(world); }
    public override string? Offer(World world, Vector3 feet, float yaw) => BellTower.Offer(feet);
    public override void Use(World world, Vector3 feet, float yaw) => BellTower.Use(world, feet);

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (scene.LodPixelError == 0) scene.LodPixelError = 1;
        if (Hidden(world, sight)) return;
        if (_land == null) Build();
        bool shut = !world.Facts.Contains("chapel-open"), chapel = shut && Enclosed(sight.Eye);
        _keep!.AppendTo(scene); _far!.AppendTo(scene); _stone!.AppendTo(scene, chapel); if (shut) _door!.AppendTo(scene); _tower.Draw(scene, sight, sight.Blend); _ravens.Draw(scene, sight); Sanctuary.Lights(sight); if (chapel) return;
        _land!.AppendTo(scene); _gate.Draw(scene, sight, sight.Blend);
        _traces!.Draw(scene, sight.Eye); _carvings!.Draw(scene, sight.Eye);
        foreach (var c in PassThings.Cairns) sight.Fires.Add(new(Flame.Blue, new(c.X, Pass.Road(c.Z) + .50f, c.Z), 1.15f));
        foreach (var t in Ward.Torches) sight.Fires.Add(new(Flame.Torch, t + Kit.TorchFire(Vector3.UnitZ)));
        foreach (var b in Siege.Baskets) sight.Fires.Add(new(Flame.Brazier, b + new Vector3(0, Kit.BrazierFire, 0), .75f));
        foreach (var c in Ward.Candles) sight.Fires.Add(new(Flame.Candle, c + new Vector3(0, Kit.Wick(c), 0)));
    }

    /// <summary>Deep in the crypt, and in the hall and on its stairs while its vault still holds, nothing of the outside can be seen.</summary>
    private static bool Hidden(World world, in Sight sight)
    {
        // At the foot of the crypt's stairs one sees the ward only when one looks back.
        var eye = sight.Eye; if (eye.Y < -1 && eye.Z < StairNorth + (sight.Forward.Z < -.8f ? 4 : -5) && eye.Z > CryptNorth - 1) return true;
        if (world.Level.Holes.Count > 0 || eye.Z < HallNorth || eye.Y > HallTall) return false;
        // On the stairs one can still look back into the chapel, and up through its roof.
        return eye.Z < HallSouth - 2 ? Abs(eye.X) < HallHalf : eye.Z < ChapelNorth - 1 && Abs(eye.X) < AnteHalf && eye.Y > -.5f && sight.Forward.Z < -.8f;
    }

    /// <summary>On the floor of the chapel or on the stairs behind it. The windows are so high that only the sky, the keep and the bell tower show in them.</summary>
    private static bool Enclosed(Vector3 eye) => Abs(eye.X) < (eye.Z > ChapelNorth ? ChapelHalf : AnteHalf) && eye.Z < ChapelSouth + .5f && eye.Z > AnteNorth && eye.Y is > -1 and < 4.5f;

    private void Build()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); var far = new Gothic(); var land = new ResidentScene();
        // Only walls and ground keep light away. Things that stand about would darken themselves.
        var stone = new Masonry(StoneLook.Weathered) { Light = new(_walls), Walked = Walked };
        PassThings.Build(stone); Stakes.Build(stone); Crossing.Build(stone, far); Gatehouse.Build(stone);
        Curtain.Build(stone); Ward.Build(stone); stone.Seen = true; BellTower.Build(stone); Sanctuary.Build(stone, far); var door = new Masonry(StoneLook.Weathered) { Light = stone.Light }; Sanctuary.BuildDoor(door);
        long laid = clock.ElapsedMilliseconds; stone.Finish(); door.Finish(); long finished = clock.ElapsedMilliseconds;
        Pass.Rocks(land); PassThings.Firs(land);
        var ground = new Shape(); Pass.Ground(ground); Crossing.Ground(ground); Gatehouse.Ground(ground); Ward.Ground(ground); Curtain.Ground(ground); BellTower.Ground(ground); land.Add(new Batch(ground.Finish(StoneLook.Ground), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        _far = new(); Distant(far, _far); _keep = new(); _traces = new(); _carvings = new(); (_stone, _door) = (stone, door); _land = land;
        if (Environment.GetEnvironmentVariable("OATH_COUNT") != null) Console.Error.WriteLine($"outside: {stone.StoneCount} stones, {stone.Triangles:N0} triangles, {stone.Bytes / 1e6f:F0} MB; laid {laid} ms, finished {finished} ms, all {clock.ElapsedMilliseconds} ms");
    }

    // Where the player gets to, in boxes from knee to eye. The road climbs, so it is cut into pieces.
    private static readonly (Vector3 Low, Vector3 High)[] Ways =
    [
        .. Enumerable.Range(0, 14).Select(k => { float z = RoadTop + 6 * k; return (new Vector3(-RoadHalf, Pass.Road(z), z), new Vector3(RoadHalf, Pass.Road(z + 6) + 2, z + 6)); }).Select(b => (Vector3.Min(b.Item1, b.Item2), Vector3.Max(b.Item1, b.Item2))),
        (new(-BridgeHalf, BridgeHeight, GateSouth), new(BridgeHalf, 2, BridgeSouth)), (new(-GateHalf, 0, WardSouth), new(GateHalf, 2, GateSouth)), (new(-WardHalf, 0, WardNorth), new(WardHalf, 2, WardSouth)),
        (new(-WardHalf - WallThick, Walk, TowerSouth), new(-WardHalf, Walk + 2, WardSouth)), (new(TowerWest, Walk, TowerNorth), new(TowerEast, BellFloor + 2, TowerSouth)), (new(TowerEast, Walk, RoofBridgeZ - 1), new(-ChapelHalf, Walk + 2, RoofBridgeZ + 1)), (new(StairWest, CryptFloor, StairNorth), new(StairEast, 2, StairSouth)),
    ];
    private static float Walked(Vector3 p) { float best = 1e9f; foreach (var (low, high) in Ways) best = Min(best, Vector3.Distance(p, Vector3.Clamp(p, low, high))); return best; }

    // The parts that nobody reaches, with painted joints.
    private static void Distant(Gothic g, ResidentScene scene)
    {
        void Add(Shape s, ShaderMaterial look) { if (s.Vertices.Count > 0) scene.Add(new Batch(s.Finish(look), [new(Matrix4x4.Identity, Vector4.One)])); }
        Add(g.Walls, StoneLook.Courses.With("tone", new Vector4(.145f, .145f, .145f, .9f)).With("other", new Vector4(.19f, .175f, .15f, .8f))); Add(g.Dark, StoneLook.Courses.With("tone", new Vector4(.02f, .02f, .02f, 1)).With("other", new Vector4(.02f, .02f, .02f, 0)));
        Add(g.Roofs, StoneLook.Courses.With("tone", new Vector4(.055f, .06f, .072f, .62f)).With("other", new Vector4(.075f, .07f, .072f, .6f)).With("span", new Vector4(3, .8f, .34f, .7f)));
    }
}
