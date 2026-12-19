// Build the site-local cinema players. Run from any directory.
// Usage: dotnet run website/export.cs -- [--reuse]
// --reuse patches existing exports without rebuilding the CLI or exporting again.
using System.Diagnostics;
using System.Runtime.CompilerServices;

var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
Directory.SetCurrentDirectory(root);
var framework = System.Xml.Linq.XDocument.Load("Directory.Build.props").Descendants("TargetFramework").First().Value;
var publicFolder = Path.Combine("website", "static", "public");
var cli = Path.Combine("src", "Mantis.Cli", "bin", "Release", framework, "mantis.dll");
var reuse = args.Contains("--reuse");
if (!reuse)
    Run("build", "src/Mantis.Cli", "-c", "Release");
foreach (var name in new[] { "Pelagic", "Ornithopter", "Clerestory", "FirstLight" })
{
    var output = name == "FirstLight" ? Path.Combine(publicFolder, "armor") : Path.Combine(publicFolder, "films", name);
    if (!reuse)
        Run(cli, "export", "web", "--project", "samples/" + name, "--out", output);
    // Signal a blocked module download immediately, before the player can start.
    var page = Path.Combine(output, "index.html");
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
    if (js.Contains("window.playFilm"))
        continue;
    // Keep the upstream standalone player unchanged. Only site embeds use this API.
    var start = js.IndexOf("function cinematic(", StringComparison.Ordinal);
    var end = js.IndexOf("\n}", start, StringComparison.Ordinal);
    var film = js[start..end];
    const string Schedule = "requestAnimationFrame(frame);";
    if (film.Split(Schedule).Length - 1 != 2)
        throw new InvalidOperationException("Review the updated cinema playback loop before exporting.");
    var first = film.IndexOf(Schedule, StringComparison.Ordinal);
    film = film[..first] + "pending = " + film[first..];
    film = film.Replace("else " + Schedule, """
        else if (window === parent) requestAnimationFrame(frame);
            else {
                window.playFilm = active => {
                    cancelAnimationFrame(pending);
                    previous = 0;
                    if (active) pending = requestAnimationFrame(frame);
                };
                parent.postMessage('film-ready', location.origin);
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
