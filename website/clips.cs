// dotnet run website/clips.cs -- [CLIP...]     With no names it records every clip.
//   --frames N     record only the first N frames of each shot, to check a shot or time a computer
//   --compact      make small, silent previews of all existing recordings, including Touchdown. Only needs ffmpeg.
// Records the clips of the website into static/previews. It needs ffmpeg on PATH, a graphics card and the CLI, built with
// dotnet build src/Mantis.Cli -c Release. Oathbreaker also needs its assets prepared: dotnet run samples/Oathbreaker/Art/recipes.cs
// and then mantis prepare --project samples/Oathbreaker.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

Directory.SetCurrentDirectory(Path.Combine(Path.GetDirectoryName(Here())!, ".."));
if (args is ["--compact"])
{
    var folder = Directory.CreateDirectory("website/static/public/previews");
    foreach (var source in Directory.GetFiles("website/static/previews", "*.mp4").Order())
    {
        using var file = File.OpenRead(source);
        var hash = Convert.ToHexStringLower(SHA256.HashData(file))[..8];
        var name = Path.GetFileNameWithoutExtension(source);
        var target = Path.Combine(folder.FullName, $"{name}.{hash}.mp4");
        if (File.Exists(target)) continue;
        // Keep the full cut. Limit decode work on small screens and leave the 1080p original for the large reel.
        var temp = target + ".part.mp4";
        Run("ffmpeg", ["-loglevel", "error", "-y", "-threads", "2", "-i", source, "-an", "-filter_threads", "2", "-vf", "fps=30,scale=768:-2:flags=bicubic,format=yuv420p",
            "-c:v", "libx264", "-threads", "3", "-preset", "veryfast", "-crf", "20", "-maxrate", "2M", "-bufsize", "4M", "-movflags", "+faststart", temp]);
        File.Move(temp, target);
        Console.WriteLine($"{name}  {file.Length / 1e6:F1} MB to {new FileInfo(target).Length / 1e6:F1} MB");
    }
    return;
}
const int width = 1920, height = 1080;

Clip[] clips =
[
    // The castle from the road up to the throne: three seconds for each place.
    new("castle", "Oathbreaker", 30, "16M",
        Castle("pass", "6,-7,156:10,8,30:50>4,-4,138:10,9,30:46"),
        Castle("bridge", "9,9,106:1,7,38:50>5,9,84:0,7,38:50"),
        Castle("walls", "-21,13,29:-19,12,-10:52>-20,13.5,18:-17,12,-20:52"),
        Castle("chapel", "0,3,-14:0,5,-40:58>0,3.2,-18:0,5.4,-40:56"),
        Castle("hall", "-1.2,3.4,-45:3,7.2,-70:54>-1.5,3.6,-47.4:1.5,7.4,-72:53")),
    new("pillar", "Oathbreaker", 30, "16M", new Shot(0, 300) { With = new() { ["OATH_STAGE"] = "hall", ["OATH_STILL"] = "0", ["OATH_BREAK"] = "3", ["OATH_EYE"] = "2.5,2.4,-51.5:9,6.4,-64:50" } }),
    // The start, a slipstream, a charge cell, the broken bridge, the last lap and the leap.
    new("race", "Spanbreaker", 30, "16M", new(345, 555), new(1412, 1562), new(3010, 3130), new(6205, 6415), new(8950, 9130), new(9130, 9330)),
    new("onsen", "Onsen", 30, "14M", new Shot(0, 720)),
    new("face", "Footlight", 30, "14M", new Shot(0, 720)),
    new("motion", "Drillyard", 30, "14M", new Shot(1382, 2102)),
    new("Pelagic", "Pelagic", 60, "16M", new Shot(0, 600)),
    new("Ornithopter", "Ornithopter", 60, "16M", new Shot(0, 600)),
    new("Fire", "Tinderbox", 30, "14M", new Shot(344, 824)),
    new("Water", "Tidewater", 30, "14M", new Shot(2260, 2740)),
    new("Vehicle", "Overland", 30, "14M", new Shot(1010, 1490)),
    new("Cloth", "FirstLight", 30, "14M", new Shot(640, 1120)),
    new("day", "Courtyard", 30, "14M", new Shot(1500, 1980)),
    new("sunset", "Courtyard", 30, "14M", new Shot(1500, 1980) { Seed = 1 }),
    new("rain", "Courtyard", 30, "14M", new Shot(1500, 1980) { Seed = 2 }),
    // The ridge at sunrise, the cliff, the edge and her face in the sun.
    new("climb", "Expedition", 30, "16M", new(1500, 1620), new(2860, 3010), new(4180, 4270), new(5010, 5190)),
    // Dunes, a slipface, the mud of the lake and the snow on the pass, seen from beside the truck.
    new("truck", "Slipface", 30, "16M",
        Truck(640, 760, "-7,0.4,3:0,0.5,0.5:48>-7,0.5,0.6:0,0.5,0.3:48"),
        Truck(1180, 1330, "5,0.6,8:0,0.4,0:50>5.5,0.9,6.4:0,0.4,0:50"),
        Truck(2840, 2960, "-5,0.3,-7:0,0.2,2:52>-5.6,0.5,-5.6:0,0.2,1.6:52"),
        Truck(4950, 5100, "4.5,0,5.5:0,0.2,0:52>5,0.3,6.6:0,0.3,0:52")),
    // A whole year, so its bitrate stays lower to keep the file below 50 MB.
    new("year", "Ridgeway", 30, "9M", new Shot(0, 2568)),
];

var names = new List<string>(); int limit = int.MaxValue;
for (int i = 0; i < args.Length; i++) if (args[i] == "--frames") limit = int.Parse(args[++i]); else names.Add(args[i]);
if (names.FirstOrDefault(n => clips.All(c => c.Name != n)) is { } unknown) throw new ArgumentException($"There is no clip '{unknown}'. The clips are {string.Join(", ", clips.Select(c => c.Name))}.");
var cli = Path.GetFullPath("src/Mantis.Cli/bin/Release/net11.0/mantis.dll");
if (!File.Exists(cli)) throw new FileNotFoundException("Build the CLI first: dotnet build src/Mantis.Cli -c Release", cli);

foreach (var clip in clips.Where(c => names.Count == 0 || names.Contains(c.Name)))
{
    var clock = Stopwatch.StartNew(); int stride = 60 / clip.Rate, count = 0;
    var work = Directory.CreateDirectory(Path.Combine("artifacts", $"clip-{clip.Name}-{Guid.NewGuid():N}")).FullName; var film = Directory.CreateDirectory(Path.Combine(work, "film")).FullName;
    for (int s = 0; s < clip.Shots.Length; s++)
    {
        // Smoothing over time and reflections need some frames before the first one that is kept.
        var shot = clip.Shots[s]; int lead = Math.Min(6, shot.From / stride), length = Math.Min(limit, (shot.Until - shot.From) / stride), from = shot.From - lead * stride;
        var frames = Path.Combine(work, $"shot{s}");
        Run("dotnet", [cli, "sequence", "--project", $"samples/{clip.Sample}", "--out", frames, "--seed", $"{shot.Seed}", "--tick", $"{from}", "--until", $"{from + (lead + length) * stride - 1}", "--stride", $"{stride}",
            "--quality", "cinematic", "--width", $"{width}", "--height", $"{height}"], shot.With);
        foreach (var frame in Directory.GetFiles(frames, "*.png").Order().Skip(lead)) File.Move(frame, Path.Combine(film, $"{count++:D6}.png"));
    }
    var target = $"website/static/previews/{clip.Name}.mp4";
    if (limit < int.MaxValue) target = Path.Combine(work, clip.Name + ".mp4");
    // The colours are converted and tagged as BT.709, so that browsers do not have to guess.
    Run("ffmpeg", ["-loglevel", "error", "-y", "-framerate", $"{clip.Rate}", "-i", Path.Combine(film, "%06d.png"), "-vf", "scale=out_color_matrix=bt709:out_range=tv,format=yuv420p",
        "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-maxrate", clip.Peak, "-bufsize", "32M", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv", "-movflags", "+faststart", target]);
    if (limit == int.MaxValue) Directory.Delete(work, true);
    Console.WriteLine($"{clip.Name}: {count} frames, {new FileInfo(target).Length / 1e6:F1} MB, {clock.Elapsed.TotalSeconds:F0} s, {target}");
}

static Shot Castle(string stage, string eye) => new(30, 210) { With = new() { ["OATH_STAGE"] = stage, ["OATH_STILL"] = "0", ["OATH_EYE"] = eye + "@30-210" } };
static Shot Truck(int from, int until, string eye) => new(from, until) { With = new() { ["SLIP_EYE"] = $"{eye}@{from}-{until}" } };
static void Run(string file, string[] words, Dictionary<string, string>? with = null)
{
    var start = new ProcessStartInfo(file, words) { RedirectStandardOutput = true }; foreach (var (key, value) in with ?? []) start.Environment[key] = value;
    using var process = Process.Start(start)!; var said = process.StandardOutput.ReadToEnd(); process.WaitForExit();
    if (process.ExitCode != 0) throw new InvalidOperationException($"{file} {string.Join(' ', words)} failed.\n{said}");
}
static string Here([CallerFilePath] string path = "") => path;

/// <summary>Ticks of a sample, the last one not included.</summary>
record Shot(int From, int Until) { public int Seed; public Dictionary<string, string>? With; }
record Clip(string Name, string Sample, int Rate, string Peak, params Shot[] Shots);
