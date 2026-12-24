// CI weather -c Release: Check that films and games prepare their shaders before play
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false

// Finds the shaders that a game only needs in the middle of its recorded run. Building one there holds the picture, so a
// game with many of them should draw them in Looks. Prints the ticks. Fails when a game here needs any after its opening.
// dotnet run tests/late-shaders.cs -c Release [-- GAME ...] [--every TICKS]

using System.Diagnostics;
using System.Runtime.Loader;
using Mantis.Game;
using Mantis.Native;

string root = Environment.CurrentDirectory;
var names = args.ToList();
int every = 10;
if (names.IndexOf("--every") is >= 0 and var at)
{
    every = int.Parse(names[at + 1]);
    names.RemoveRange(at, 2);
}
if (names.Count == 0) names = ["Ridgeway", "BridgeWakes", "Crossing", "Portcullis", "Undercroft"];

string work = Directory.CreateTempSubdirectory("mantis-late-shaders-").FullName;
int late = 0;
try
{
    foreach (string name in names) late += Scan(name);
}
finally { Directory.Delete(work, true); }
Console.WriteLine(late == 0 ? "Late shaders passed." : $"{late} shaders are built during play.");
return late == 0 ? 0 : 1;

int Scan(string name)
{
    string files = Path.Combine(work, name);
    using (var build = Process.Start("dotnet", ["build", Path.Combine(root, "samples", name, "Game.csproj"), "-c", "Release", "-o", files, "-v", "q", "-nologo"]))
    {
        build.WaitForExit();
        if (build.ExitCode != 0) throw new Exception($"{name} did not build.");
    }
    var context = new AssemblyLoadContext(name);
    context.Resolving += (c, n) => Path.Combine(files, n.Name + ".dll") is var path && File.Exists(path) ? c.LoadFromAssemblyPath(path) : null;
    var type = context.LoadFromAssemblyPath(Path.Combine(files, "Game.dll")).GetTypes().First(t => t is { Name: "ProjectGame", IsAbstract: false });
    var game = (Game)Activator.CreateInstance(type)!;
    var session = new GameSession(game, 0);
    using var host = new NativeHost(160, 90, true, name, "auto");
    game.Output = new(160, 90);

    const float Aspect = 16f / 9;
    int known = 0, start;
    foreach (var scene in session.Opening(true, Aspect)) known = host.Prepare(scene);
    start = known;
    if (game.Tick != 0) throw new Exception($"{name}: its looks changed the game.");
    var found = new List<string>();
    while (session.Step())
    {
        if (game.Tick % every != 0) continue;
        int now = host.Prepare(game.Draw(true, Aspect, 0, 1));
        if (now > known) found.Add($"{now - known} at {game.Tick}");
        known = now;
    }
    Console.WriteLine($"{name}: {start} pipelines at the start, {known - start} later{(found.Count == 0 ? "" : ": ")}{string.Join(", ", found)} (to tick {game.Tick})");
    return known - start;
}
