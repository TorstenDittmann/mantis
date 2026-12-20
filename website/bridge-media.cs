// dotnet run website/bridge-media.cs from a Release checkout with ffmpeg on PATH.
// These are breakdown media and the poster. The player always renders the live WebGPU export.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
Directory.SetCurrentDirectory(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
var work = Directory.CreateDirectory(Path.Combine("artifacts", "bridge-" + Guid.NewGuid().ToString("N"))).FullName;
var dest = Directory.CreateDirectory("website/static/images/bridge").FullName;
const string project = "samples/BridgeWakes";
const string cli = "src/Mantis.Cli/bin/Release/net11.0/mantis.dll";
var built = false;
void Capture(string name, int tick, string? pass = null)
{
    var output = Path.Combine(work, name + ".png");
    Run("dotnet", [cli, "capture", "--project", project, "--tick", tick.ToString(),
        "--width", "1920", "--height", "1080", "--quality", "cinematic", "--out", output,
        .. (pass == null ? Array.Empty<string>() : new[] { "--pass", pass }),
        .. (built ? new[] { "--no-build" } : Array.Empty<string>())]);
    built = true;
    Run("ffmpeg", "-loglevel", "error", "-y", "-i", output, "-c:v", "libwebp", "-quality", "92",
        Path.Combine(dest, name + ".webp"));
}
Capture("poster", 1028);
foreach (var (shot, tick, channel) in new[] { ("wheel", 95, "roughness"), ("crossing", 1120, "reflections"),
    ("fold", 2136, "direct"), ("jump", 3704, "normals") })
{
    Capture(shot, tick);
    Capture(channel, tick, channel);
}
// The scrolling feature uses the same camera and film clock as the premiere.
foreach (var (name,tick) in new[] {
    ("roar",2198), ("visor",310), ("trestle",1749), ("awaken",1817), ("salvo",2059),
    ("armed",3442), ("release",3501), ("clear",3534), ("catch",3606), ("blast",3797),
    ("failure",3848), ("fall",3878), ("landing",3932)
}) Capture(name,tick);
Capture("engine-light",3501,"direct");
Capture("failure-normals",3848,"normals");

static void Run(string exe, params string[] arguments)
{
    var start = new ProcessStartInfo(exe) { UseShellExecute = false };
    foreach (string arg in arguments) start.ArgumentList.Add(arg);
    foreach (string key in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(key);
    using var process = Process.Start(start)!;
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"{exe} failed with {process.ExitCode}");
}
static string Here([CallerFilePath] string path = "") => path;
