// CI headless -c Release -- BridgeWakes: Compare the first frame with and without incremental loading
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false

// Runs what games build behind the loading bar and prints the longest steps. The share that is done must grow to 1, the
// simulation must stand still, and the first picture must be the same as that of a game that skipped the steps.
// dotnet run tests/loading-steps.cs -c Release [-- GAME ...]

using System.Diagnostics;
using System.Runtime.Loader;
using Mantis.Game;
using Mantis.Rendering;

string root = Environment.CurrentDirectory;
string[] names = args.Length > 0 ? args : ["Spanbreaker", "BridgeWakes", "Wilderness"];
string work = Directory.CreateTempSubdirectory("mantis-loading-steps-").FullName;
try
{
    foreach (string name in names) Load(name);
}
finally { Directory.Delete(work, true); }
Console.WriteLine("Loading steps passed.");

void Load(string name)
{
    string files = Path.Combine(work, name);
    using (var build = Process.Start("dotnet", ["build", Path.Combine(root, "samples", name, "Game.csproj"), "-c", "Release", "-o", files, "-v", "q", "-nologo"]))
    {
        build.WaitForExit();
        if (build.ExitCode != 0) throw new Exception($"{name} did not build.");
    }

    // Each copy of the game has its own statics, so the second one builds everything again.
    GameSession Start(string copy)
    {
        var context = new AssemblyLoadContext(copy);
        context.Resolving += (c, n) => Path.Combine(files, n.Name + ".dll") is var path && File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
        var type = context.LoadFromAssemblyPath(Path.Combine(files, "Game.dll")).GetTypes().First(t => t is { Name: "ProjectGame", IsAbstract: false });
        return new((Game)Activator.CreateInstance(type)!, 0);
    }

    var stepped = Start(name);
    var state = stepped.Game.State.ToJsonString();
    var clock = Stopwatch.StartNew();
    var steps = new List<double>();
    float share = 0;
    foreach (float done in stepped.Game.Loading())
    {
        steps.Add(clock.Elapsed.TotalMilliseconds);
        clock.Restart();
        if (!(done >= share && done <= 1.001f)) throw new Exception($"{name}: step {steps.Count} went from {share} to {done}.");
        share = done;
    }
    if (steps.Count < 2 || share < .95f) throw new Exception($"{name}: stopped after {steps.Count} steps at {share}.");
    if (stepped.Game.State.ToJsonString() != state) throw new Exception($"{name}: loading changed the game.");
    clock.Restart();
    var first = Picture(stepped);
    double drawn = clock.Elapsed.TotalMilliseconds;
    if (!first.SequenceEqual(Picture(Start(name + " at once")))) throw new Exception($"{name}: the first picture differs from one without steps.");
    Console.WriteLine($"{name}: {steps.Count} steps in {steps.Sum():0} ms, the longest {string.Join(", ", steps.OrderDescending().Take(5).Select(s => $"{s:0}"))} ms, then the first picture in {drawn:0} ms with {first.Length} batches");
}

static string[] Picture(GameSession session)
{
    var scene = session.Game.DrawFrame(true, 16f / 9, 0);
    return [.. scene.Batches.Select(b => $"{b.Id} {b.Mesh.Vertices.Length} {b.Mesh.Indices.Length} {b.Instances.Length} {b.Passes}")];
}
