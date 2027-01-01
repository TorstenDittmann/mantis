// Build samples/<game>/Game.csproj in Release first. Run twice in separate processes with the same empty-then-warm cache.
// dotnet run tests/shader-route.cs -c Release -- Courtyard|Undercroft CACHE [PNG_DIRECTORY]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;

if (args.Length is < 2 or > 3 || args[0] is not ("Courtyard" or "Undercroft"))
    throw new ArgumentException("Expected Courtyard|Undercroft CACHE [PNG_DIRECTORY]");
string name = args[0];
Environment.SetEnvironmentVariable("MANTIS_PIPELINE_CACHE", args[1]);
if (args.Length == 3) Directory.CreateDirectory(args[2]);
var type = Assembly.LoadFrom(Path.GetFullPath($"samples/{name}/bin/Release/net11.0/Game.dll")).GetTypes()
    .Single(t => t.Name == "ProjectGame");
const int Width = 192, Height = 108, Count = 12;
const float Aspect = (float)Width / Height;
using var host = new NativeHost(Width, Height, true, name, "standard") { ProfileFrames = true };
var menu = new Scene { ClearColor = new(.1f, .1f, .2f, 1) };
var game = (Game)Activator.CreateInstance(type)!;
game.Output = new(Width, Height);
Scene Picture()
{
    var scene = game.Draw(true, Aspect, 0, 1);
    // Turn reflections off in the hall and on again in the square.
    if (name == "Courtyard" && game.Tick >= 2600) scene.Reflections = null;
    return scene;
}
GameSession Start(int seed, int tick)
{
    var session = new GameSession(game, seed);
    session.Seek(tick);
    return session;
}

// Two known looks, then a cut to the combination. The cellar instead prepares its standard opening and breach.
(int Seed, int Tick)[] route = name == "Courtyard" ? [(3, 0), (2, 2600), (2, 71), (3, 2003), (3, 2600)] : [(0, 0), (0, 120), (0, 420), (0, 540)];
var clock = Stopwatch.StartNew();
if (name == "Courtyard")
{
    foreach (var (seed, tick) in route.Take(2))
    {
        Start(seed, tick);
        host.Prepare(Picture());
    }
}
else foreach (var look in Start(0, 0).Opening(true, Aspect)) host.Prepare(look);
host.Prepare(menu);
double plan = clock.Elapsed.TotalMilliseconds;
host.BuildPrepared(wait: true);
double build = clock.Elapsed.TotalMilliseconds - plan;
int loading = host.BuiltPipelines.Count;
var frames = new List<double>();
var transitions = new List<double>();
var gpu = new List<double>();
foreach (var (seed, tick) in route)
{
    var session = Start(seed, tick);
    host.ResetHistory();
    for (int i = 0; i < Count; i++)
    {
        clock.Restart();
        if (i > 0) session.Step();
        host.Draw(Picture());
        double ms = clock.Elapsed.TotalMilliseconds;
        if (tick != 0 || i > 0) frames.Add(ms);
        if (i == 0 && tick != 0) transitions.Add(ms);
        if (i >= 5 && host.GpuBetweenPassesMs is { } between)
            gpu.Add(between + host.TimedStages.Sum(s => host.GpuStageMs(s) ?? 0));
    }
    if (args.Length == 3) host.Draw(Picture(), Path.Combine(args[2], $"{name}-{seed}-{tick}.png"));
    clock.Restart();
    host.Draw(menu);
    transitions.Add(clock.Elapsed.TotalMilliseconds);
}
double At(List<double> times, double fraction) => times.Order().ElementAt((int)Math.Ceiling(times.Count * fraction) - 1);
var builds = host.BuiltPipelines;
Console.WriteLine(JsonSerializer.Serialize(new
{
    name, host.Driver, host.Startup, plan, build, loading, host.Pipelines.Warmed, host.Pipelines.WarmMs, host.Pipelines.Unused,
    costly = builds.Take(loading).Count(b => b.Ms > 1000d / 60),
    late = builds.Count - loading, slow = builds.Skip(loading).Count(b => b.Ms > 1000d / 60),
    worst = transitions.Max(), p95 = At(frames, .95), p99 = At(frames, .99),
    gpuMedian = gpu.Count > 0 ? At(gpu, .5) : (double?)null, timestamps = gpu.Count,
    builds = builds.Select((b, i) => new { phase = i < loading ? "load" : "play", b.Name,
        fragment = b.FragmentSignature.ToString("x"), vertex = b.VertexSignature.ToString("x"), b.Ms, b.Drawn })
}));
