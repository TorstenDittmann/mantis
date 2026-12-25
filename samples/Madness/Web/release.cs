#:property PublishAot=false
// dotnet run samples/Madness/Web/release.cs -- OUT
// Build the page that players get, with `mantis export web --player`, and put the fonts of its curtain beside it.
// Prepare the project first, see README.md. Needs the wasm-tools workload.
using System.Diagnostics;
using System.Runtime.CompilerServices;

if (args.Length != 1) throw new ArgumentException("Supply an output directory.");
string site = Path.GetFullPath(args[0]), web = Path.GetDirectoryName(Here())!, project = Path.GetDirectoryName(web)!, root = Path.GetFullPath(Path.Combine(project, "../.."));
if (Directory.Exists(site)) throw new InvalidOperationException("Choose a new output directory.");
// The runtime stops at 2 GB unless the linker is told otherwise. The game stays below that, but a page never gives memory back, so one long evening needs room above it.
// MSBuild reads its properties from the environment too.
Environment.SetEnvironmentVariable("EmccMaximumHeapSize", "4294901760");
using (var export = Process.Start(new ProcessStartInfo("dotnet", ["run", "--project", "src/Mantis.Cli", "-c", "Release", "--", "export", "web", "--player", "--project", project, "--out", site, "--aot"]) { WorkingDirectory = root })!)
{
    export.WaitForExit();
    if (export.ExitCode != 0) throw new InvalidOperationException("The web export failed.");
}
foreach (string font in new[] { "fell.woff2", "fell-italic.woff2", "typed.ttf" }) File.Copy(Path.Combine(project, "Art/story", font), Path.Combine(site, font));
var files = Directory.GetFiles(site, "*", SearchOption.AllDirectories).Select(f => new FileInfo(f)).ToArray();
Console.WriteLine($"{site}: {files.Length} files, {files.Sum(f => f.Length) / 1e6:0} MB, the largest {files.Max(f => f.Length) / 1e6:0.0} MB");

static string Here([CallerFilePath] string path = "") => path;
