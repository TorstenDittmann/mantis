using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;
using static System.MathF;

namespace MantisProject;

/// <summary>The pass, the bridge, the gatehouse, the ward, the walls and the bell tower.</summary>
internal sealed partial class Outside : Place
{
    private Masonry? _stone;
    private Keep? _keep;
    private ResidentScene? _land;
    private readonly Gatehouse _gate = new();
    private readonly BellTower _tower = new();

    public override void Lay(Level level) => LaySolids(level);
    public override void Reset() => _tower.Reset();
    public override void Tick(World world) { _gate.Tick(world); _tower.Tick(world); }
    public override string? Offer(World world, Vector3 feet, float yaw) => BellTower.Offer(feet);
    public override void Use(World world, Vector3 feet, float yaw) => BellTower.Use(world, feet);

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (scene.LodPixelError == 0) scene.LodPixelError = 1;
        if (Hidden(world, sight)) return;
        if (_land == null) Build();
        _keep!.AppendTo(scene); _land!.AppendTo(scene); _stone!.AppendTo(scene); _gate.Draw(scene, sight, sight.Blend); _tower.Draw(scene, sight, sight.Blend);
        foreach (var c in PassThings.Cairns) sight.Fires.Add(new(Flame.Blue, new(c.X, Pass.Road(c.Z) + .50f, c.Z), 1.15f));
        Sanctuary.Lights(sight);
        foreach (var c in Ward.Candles) sight.Fires.Add(new(Flame.Candle, c + new Vector3(0, .1f, 0)));
    }

    /// <summary>Deep in the crypt, and in the hall and on its stairs while its vault still holds, nothing of the outside can be seen.</summary>
    private static bool Hidden(World world, in Sight sight)
    {
        var eye = sight.Eye; if (eye.Y < -1 && eye.Z < StairNorth - 5 && eye.Z > CryptNorth - 1) return true;
        if (world.Level.Holes.Count > 0 || eye.Z < HallNorth || eye.Y > HallTall) return false;
        // On the stairs one can still look back into the chapel, and up through its roof.
        return eye.Z < HallSouth - 2 ? Abs(eye.X) < HallHalf : eye.Z < ChapelNorth - 1 && Abs(eye.X) < AnteHalf && eye.Y > -.5f && sight.Forward.Z < -.8f;
    }

    private void Build()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew(); var far = new Gothic(); var land = new ResidentScene();
        // Only walls and ground keep light away. Things that stand about would darken themselves.
        var stone = new Masonry(StoneLook.Weathered) { Light = new(_walls) };
        PassThings.Build(stone); Crossing.Build(stone, far); Gatehouse.Build(stone);
        Curtain.Build(stone); Ward.Build(stone); BellTower.Build(stone); Sanctuary.Build(stone, far);
        long laid = clock.ElapsedMilliseconds; stone.Finish(); long finished = clock.ElapsedMilliseconds;
        Pass.Rocks(land); PassThings.Firs(land);
        var ground = new Shape(); Pass.Ground(ground); Crossing.Ground(ground); Gatehouse.Ground(ground); Ward.Ground(ground); Curtain.Ground(ground); BellTower.Ground(ground); land.Add(new Batch(ground.Finish(StoneLook.Ground), [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        Distant(far, land); _keep = new(); _stone = stone; _land = land;
        if (Environment.GetEnvironmentVariable("OATH_COUNT") != null) Console.Error.WriteLine($"outside: {stone.StoneCount} stones, {stone.Triangles:N0} triangles; laid {laid} ms, finished {finished} ms, all {clock.ElapsedMilliseconds} ms");
    }

    // The parts that nobody reaches, with painted joints.
    private static void Distant(Gothic g, ResidentScene land)
    {
        void Add(Shape s, ShaderMaterial look) { if (s.Vertices.Count > 0) land.Add(new Batch(s.Finish(look), [new(Matrix4x4.Identity, Vector4.One)])); }
        Add(g.Walls, StoneLook.Courses.With("tone", new Vector4(.145f, .145f, .145f, .9f)).With("other", new Vector4(.19f, .175f, .15f, .8f))); Add(g.Dark, StoneLook.Courses.With("tone", new Vector4(.02f, .02f, .02f, 1)).With("other", new Vector4(.02f, .02f, .02f, 0)));
        Add(g.Roofs, StoneLook.Courses.With("tone", new Vector4(.055f, .06f, .072f, .62f)).With("other", new Vector4(.075f, .07f, .072f, .6f)).With("span", new Vector4(3, .8f, .34f, .7f)));
    }
}
