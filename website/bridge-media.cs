// dotnet run website/bridge-media.cs -c Release with ffmpeg on PATH.
// These are breakdown images and the poster. The player renders the live WebGPU export.
#:project ../samples/BridgeWakes/Game.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;
using System.Diagnostics;
using System.Runtime.CompilerServices;

Directory.SetCurrentDirectory(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
var work = Directory.CreateDirectory(Path.Combine("artifacts", "bridge-" + Guid.NewGuid().ToString("N"))).FullName;
var dest = Directory.CreateDirectory("website/static/images/bridge").FullName;

// Render all the stills during one replay. Both sides of a diagnostic comparison
// share a simulation tick, with a clean temporal history for each exposure.
const int width = 1920, height = 1080;
var film = new ProjectGame();
film.Reset();
film.Output = new(width, height);
using var host = new NativeHost(width, height, true, film.Title, "cinematic");
Console.WriteLine(host.Driver);
void Capture(string name, int tick, DebugView pass = DebugView.None)
{
    if (film.Tick > tick) throw new InvalidOperationException("Keep the stills in playback order");
    while (film.Tick < tick)
        if (!film.Step()) throw new InvalidOperationException($"Film ended before {name}");
    var output = Path.Combine(work, name + ".png");
    host.Debug = pass;
    host.ResetHistory();
    var scene = film.Draw(true, width / (float)height, 0);
    // Exposures can be seconds apart. Never derive shutter motion from
    // transforms left on the GPU by the previous still.
    scene.MotionBlur = null;
    host.Draw(scene, output);
    Console.WriteLine($"{tick} {name}");
    var webp = new ProcessStartInfo("ffmpeg") {
        UseShellExecute = false,
        ArgumentList = { "-loglevel", "error", "-y", "-i", output, "-c:v", "libwebp", "-quality", "92",
            Path.Combine(dest, name + ".webp") }
    };
    using var process = Process.Start(webp)!;
    process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"Failed to encode {name}");
}

Capture("wheel", 95);
Capture("roughness", 95, DebugView.Roughness);
Capture("visor", 310);
Capture("poster", 1028);
Capture("crossing", 1120);
Capture("reflections", 1120, DebugView.Reflections);
Capture("trestle", 1749);
Capture("awaken", 1817);
Capture("launcher", 1840);
Capture("flight", 1944);
Capture("salvo", 2059);
Capture("fold", 2136);
Capture("direct", 2136, DebugView.Direct);
Capture("roar", 2198);
Capture("armed", 3442);
Capture("release", 3501);
Capture("engine-light", 3501, DebugView.Direct);
Capture("clear", 3534);
Capture("catch", 3606);
Capture("grip", 3684);
Capture("jump", 3726);
Capture("normals", 3726, DebugView.Normals);
Capture("infall", 3768);
Capture("eclipse", 3834);
Capture("pulse", 3876);
Capture("empty", 3896);
Capture("landing", 3932);

static string Here([CallerFilePath] string path = "") => path;
