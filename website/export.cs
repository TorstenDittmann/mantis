// Build the site-local cinema players. Run from any directory.
// Usage: dotnet run website/export.cs -- [--reuse] [--games] [--game NAME] [--films] [--bridge] [--stream] [--stage directory]
// --game exports one game, such as Gloop. The deploy workflow exports them side by side.
// --reuse patches existing exports without rebuilding the CLI or exporting again.
using System.Diagnostics;
using System.Runtime.CompilerServices;

var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
Directory.SetCurrentDirectory(root);
var framework = System.Xml.Linq.XDocument.Load("Directory.Build.props").Descendants("TargetFramework").First().Value;
int stage = Array.IndexOf(args, "--stage");
var publicFolder = stage >= 0 ? Path.GetFullPath(args[stage + 1]) : Path.Combine("website", "static", "public");
var cli = Path.Combine("src", "Mantis.Cli", "bin", "Release", framework, "mantis.dll");
var reuse = args.Contains("--reuse");
if (args.Contains("--stream") && !reuse)
{
    if (!args.Contains("--bridge")) throw new ArgumentException("Streaming is available for --bridge.");
    string work = Path.GetFullPath(Path.Combine("artifacts", "bridge-stream-" + Guid.NewGuid().ToString("N")));
    var mip = Path.Combine(work, "mips");
    var host = Path.Combine(work, "host");
    var ready = Path.Combine(work, "player");
    Run("run", "website/bridge-textures.cs", "-c", "Release", "--", mip);
    // Only the child export builds the game with the smaller embedded resources.
    var current = Environment.GetEnvironmentVariable("MantisMipPreview");
    try
    {
        Environment.SetEnvironmentVariable("MantisMipPreview", Path.Combine(mip, "preview"));
        Run("run", "website/export.cs", "--", "--bridge", "--stage", host);
    }
    finally { Environment.SetEnvironmentVariable("MantisMipPreview", current); }
    Run("run", "website/bridge-package.cs", "--", Path.Combine(host, "films/BridgeWakes"),
        Path.Combine(mip, "detail"), ready);
    var dest = Path.Combine(publicFolder, "films/BridgeWakes");
    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
    if (Directory.Exists(dest))
    {
        if (!File.Exists(Path.Combine(dest, "main.js"))) throw new IOException($"Unexpected directory {dest}");
        Directory.Move(dest, Path.Combine(work, "previous"));
    }
    Directory.Move(ready, dest);
    File.Copy("LICENSE", Path.Combine(publicFolder, "LICENSE.txt"), true);
    File.Copy("samples/BridgeWakes/CREDITS.md", Path.Combine(publicFolder, "bridge-credits.txt"), true);
    Console.WriteLine($"Staged streaming player in {dest}");
    return 0;
}
if (!reuse)
    Run("build", "src/Mantis.Cli", "-c", "Release");
string[] games = ["Oathbreaker", "Spanbreaker", "Hush", "Kerfuffle", "Switchback", "Holdfast", "Deepglow", "Slipface", "Emberdeep", "Halves", "Gloop"];
int one = Array.IndexOf(args, "--game");
if (one >= 0)
{
    if (one + 1 == args.Length || !games.Contains(args[one + 1])) throw new ArgumentException($"--game takes one of {string.Join(", ", games)}.");
    games = [args[one + 1]];
}
if (!reuse && !args.Contains("--bridge") && !args.Contains("--films"))
{
    foreach (var name in games)
    {
        // Their prepared assets are too large for Git.
        if (name == "Oathbreaker") Run("run", "samples/Oathbreaker/Art/recipes.cs");
        if (name == "Hush") Run("run", "samples/Hush/Art/forge.cs", "--", "samples/Hush/Art");
        if (name is "Oathbreaker" or "Hush") Run(cli, "prepare", "--project", "samples/" + name);
        var output = Path.GetFullPath(Path.Combine(publicFolder, "games", name));
        if (Directory.Exists(output))
        {
            if (!File.Exists(Path.Combine(output, "main.js"))) throw new IOException($"Unexpected directory {output}");
            Directory.Delete(output, true);
        }
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        // Oathbreaker and Spanbreaker make their models or textures smaller first.
        if (name is "Oathbreaker" or "Spanbreaker") Run("run", $"samples/{name}/Web/release.cs", "--", output);
        else Run(cli, "export", "web", "--player", "--aot", "--project", "samples/" + name, "--out", output);
    }
}
if (one >= 0 || args.Contains("--games")) return 0;
string[] films = args.Contains("--bridge") ? ["BridgeWakes"]
    : ["BridgeWakes", "Pelagic", "Ornithopter", "Clerestory", "FirstLight"];
foreach (var name in films)
{
    var output = name == "FirstLight" ? Path.Combine(publicFolder, "armor") : Path.Combine(publicFolder, "films", name);
    if (!reuse)
    {
        string[] options = args.Contains("--bridge") ? ["--aot"] : [];
        Run([cli, "export", "web", "--project", "samples/" + name, "--out", output, .. options]);
    }
    // Signal a blocked module download immediately, before the player can start.
    var page = Path.Combine(output, "index.html");
    if (reuse && !args.Contains("--bridge") && !Directory.Exists(output)) continue;
    var html = File.ReadAllText(page);
    if (!html.Contains("film-error"))
    {
        const string Tag = "<script type=\"module\" src=\"./main.js\"></script>";
        if (!html.Contains(Tag))
            throw new InvalidOperationException("Cinema entry point changed");
        File.WriteAllText(page, html.Replace(Tag, """
            <script type="module">
                import('./main.js').catch(() => parent.postMessage('film-error', location.origin));
              </script>
            """));
    }
    var player = Path.Combine(output, "main.js");
    var js = File.ReadAllText(player);
    if (name == "BridgeWakes")
    {
        if (!js.Contains("window.mantisFilm")) throw new InvalidOperationException("Missing premiere host");
        if (!js.Contains("function fail(error) {\n    parent.postMessage"))
            js = js.Replace("function fail(error) {", "function fail(error) {\n    parent.postMessage('film-error', location.origin);");
        foreach (var (query, value, variable) in new[] {
            ("taa", "off", "MANTIS_BRIDGE_TAA"), ("fx", "fast", "MANTIS_BRIDGE_FX")
        })
        {
            if (js.Contains(variable)) continue;
            // Preserve any runtime settings chained before create(), including the GC heap limit.
            const string startHost = "const runtime = await counted(dotnet)";
            if (!js.Contains(startHost)) throw new InvalidOperationException("Review the film runtime setup");
            js = js.Replace(startHost, $"if (params.get('{query}') === '{value}') dotnet.withEnvironmentVariable('{variable}', '{value}');\n    " + startHost);
        }
        // Warm the sparks, concrete chips and lens effects behind the
        // poster. The earlier shot of the claws lacks these materials.
        const string jumpWarmup = "Math.floor(last * .61), 3768, 0";
        js = js.Replace("Math.floor(last * .61), Math.floor(last * .8), 0", jumpWarmup);
        if (!js.Contains(jumpWarmup)) throw new InvalidOperationException("Review the premiere warmup samples");
        // Apply the same entry point on initial playback and replay, including
        // when refreshing an earlier jump-only export with --reuse.
        const string entry = "tick = game.Seek(params.get('jump') === '1' ? 3294 : params.get('salvo') === '1' ? 1770 : 0);";
        js = js.Replace("tick = game.Seek(0);", entry)
            .Replace("tick = game.Seek(params.get('jump') === '1' ? 3294 : 0);", entry);
        File.WriteAllText(player, js);
        continue;
    }
    const string Playback = """
        window.playFilm = active => {
                    cancelAnimationFrame(pending);
                    paused = !active;
                    previous = 0;
                    if (active) pending = requestAnimationFrame(frame);
                };
                // An orbit gesture or a resize still needs one settled picture while paused.
                window.addEventListener('resize', () => {
                    if (paused) renderer.settle(draw).catch(fail);
                });
                // A device can also fail during a later animation frame, after startup resolved.
                window.addEventListener('error', event => {
                    if (event.error) parent.postMessage('film-error', location.origin);
                });
        """;
    const string Ready = "parent.postMessage('film-ready', location.origin);";
    int hook = js.IndexOf("window.playFilm =", StringComparison.Ordinal);
    if (hook >= 0)
    {
        // Update a previously patched player when --reuse follows a change to the embed.
        int signal = js.IndexOf(Ready, hook, StringComparison.Ordinal);
        if (signal < 0) throw new InvalidOperationException("Review the existing cinema playback hook.");
        File.WriteAllText(player, js[..hook] + Playback + "\n        " + js[signal..]);
        continue;
    }
    // Keep the upstream standalone player unchanged. Only site embeds use this API.
    var start = js.IndexOf("function cinematic(", StringComparison.Ordinal);
    var end = js.IndexOf("\n}", start, StringComparison.Ordinal);
    var film = js[start..end];
    const string Schedule = "requestAnimationFrame(frame);";
    // The loop schedules itself while shaders compile and after each frame, and once more to start.
    if (film.Split(Schedule).Length - 1 != 3)
        throw new InvalidOperationException("Review the updated cinema playback loop before exporting.");
    film = film.Replace(Schedule, "pending = " + Schedule);
    film = film.Replace("else pending = " + Schedule, $$"""
        else if (window === parent) requestAnimationFrame(frame);
            else {
                {{Playback}}
                {{Ready}}
            }
        """);
    film = film.Replace("function frame(time)", "let pending = 0;\n    function frame(time)");
    js = js[..start] + film + js[end..];
    js = js.Replace("function fail(error) {", "function fail(error) {\n    parent.postMessage('film-error', location.origin);");
    File.WriteAllText(player, js);
}
File.Copy("LICENSE", Path.Combine(publicFolder, "LICENSE.txt"), overwrite: true);
return 0;

static void Run(params string[] arguments)
{
    var start = new ProcessStartInfo("dotnet", arguments);
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    using var process = Process.Start(start)!;
    process.WaitForExit();
    if (process.ExitCode != 0)
        throw new InvalidOperationException($"dotnet {string.Join(' ', arguments)} exited with {process.ExitCode}");
}

static string ThisFile([CallerFilePath] string path = "") => path;
