// Times the ray tracing prototype (NEXT-02) against the rasterized path and writes one table.
// Usage: dotnet run tools/ray-query/measure.cs -- LIBRARY OUT [--frames 240] [--width 1920] [--height 1080] [--rounds 2] [--only TEXT] [--probe]
// --probe draws only a few tiny frames with each path.
// LIBRARY is the patched wgpu-native. Build src/Mantis.Cli in Release first, and run it from the root of the repository.
using System.Diagnostics;
using System.Globalization;

if (args.Length < 2) { Console.Error.WriteLine("usage: measure.cs LIBRARY OUT [--frames N] [--width W] [--height H] [--rounds N] [--only TEXT]"); return 2; }
string library = Path.GetFullPath(args[0]), output = Path.GetFullPath(args[1]);
string Option(string name, string other) => Array.IndexOf(args, name) is var i and > 0 && i + 1 < args.Length ? args[i + 1] : other;
string frames = Option("--frames", "240"), width = Option("--width", "1920"), height = Option("--height", "1080"), only = Option("--only", "");
int rounds = int.Parse(Option("--rounds", "2"), CultureInfo.InvariantCulture);
if (!File.Exists(library)) { Console.Error.WriteLine("No library at " + library); return 2; }
Directory.CreateDirectory(output);

(string Name, string[] Arguments, string[] Variants)[] scenes =
[
    ("Courtyard", ["--tick", "1000"], ["", "shadows", "shadows,nomaps", "shadows,nomaps,raw", "shadows,nomaps,rebuild", "shadows,nomaps,replace"]),
    ("CourtyardRain", ["--seed", "2", "--tick", "1852"], ["", "reflections", "shadows,reflections,nomaps"]),
    // The arch breaks and falls within these ticks.
    ("Tumbledown", ["--tick", "5250"], ["", "shadows,nomaps", "shadows,nomaps,rebuild", "shadows,nomaps,replace"]),
    // The blast opens the vault at 420, and live light follows.
    ("Undercroft", ["--tick", "400"], ["", "bounce", "shadows", "bounce,shadows"])
];
// A shader that never ends can freeze the whole computer, so the traced paths first draw a few tiny frames. The first
// run that takes too long ends the series, because a second one next to a stuck GPU is what brings the desktop down.
string probe = Path.Combine(output, "probe.csv");
foreach (string variant in (string[])["", "shadows", "bounce", "reflections"])
{
    // The wet ground of the second seed reflects.
    string[] place = variant switch { "bounce" => ["Undercroft", "420", "0"], "reflections" => ["Courtyard", "1852", "2"], _ => ["Courtyard", "100", "0"] };
    var (code, _, errors) = Run(["benchmark", "--project", "samples/" + place[0], "--seed", place[2], "--quality", "standard", "--frames", "4", "--width", "320", "--height", "180", "--tick", place[1]], variant, probe, 60);
    Console.WriteLine($"probe {(variant == "" ? "today" : variant)}: exit {code} {errors[..Math.Min(errors.Length, 600)]}");
    if (code != 0) return 1;
}
if (args.Contains("--probe")) return 0;

var results = new Dictionary<(string, string), List<Row>>();
for (int round = 0; round < rounds; round++)
    foreach (var (name, extra, variants) in scenes)
    {
        if (only.Length > 0 && !name.Contains(only, StringComparison.OrdinalIgnoreCase)) continue;
        // Every second round runs backwards, so a machine that warms up favors nobody.
        foreach (string variant in round % 2 == 0 ? variants : variants.Reverse())
        {
            string label = $"{name}-{(variant == "" ? "today" : variant.Replace(',', '+'))}-{round}";
            string log = Path.Combine(output, label + ".csv");
            File.Delete(log);
            var (code, text, errors) = Run(["benchmark", "--project", "samples/" + name.Replace("Rain", ""),
                "--quality", "standard", "--frames", frames, "--width", width, "--height", height, .. extra], variant, log, 300);
            File.WriteAllText(Path.Combine(output, label + ".json"), text);
            if (code != 0 || !File.Exists(log))
            {
                Console.WriteLine($"FAILED {label}: exit {code} {errors[..Math.Min(errors.Length, 600)]}. The series ends here.");
                return 1;
            }
            // The measured frames come last. The first few of them still compile programs.
            var rows = File.ReadAllLines(log).Skip(1).Select(Row.Parse).TakeLast(int.Parse(frames, CultureInfo.InvariantCulture) - 20).ToList();
            if (!results.TryGetValue((name, variant), out var all)) results[(name, variant)] = all = [];
            all.AddRange(rows);
            Console.WriteLine($"{label}: wait {Median(rows, r => r.Wait):0.00} ms, submit {Median(rows, r => r.Submit):0.00} ms");
        }
    }

using var table = new StringWriter(CultureInfo.InvariantCulture);
table.WriteLine("| Scene | Variant | GPU wait median | p95 | worst | Submit median | p95 | Follow scene (CPU) median | worst | Live light scene worst | Objects | Triangles | Most triangles built in a frame |");
table.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
foreach (var ((name, variant), rows) in results)
    table.WriteLine(string.Create(CultureInfo.InvariantCulture, $"| {name} | {(variant == "" ? "today" : variant)} | {Median(rows, r => r.Wait):0.00} | {At(rows, r => r.Wait, .95):0.00} | {rows.Max(r => r.Wait):0.00} | {Median(rows, r => r.Submit):0.00} | {At(rows, r => r.Submit, .95):0.00} | {Median(rows, r => r.Update):0.000} | {rows.Max(r => r.Update):0.00} | {rows.Max(r => r.Light):0.00} | {rows.Max(r => r.Objects)} | {rows.Max(r => r.Triangles)} | {rows.Max(r => r.Built)} |"));
File.WriteAllText(Path.Combine(output, "table.md"), table.ToString());
Console.WriteLine(table);
return 0;

(int Code, string Text, string Errors) Run(string[] arguments, string rays, string log, int seconds)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardError = true, RedirectStandardOutput = true };
    foreach (string a in (string[])["src/Mantis.Cli/bin/Release/net11.0/mantis.dll", .. arguments]) start.ArgumentList.Add(a);
    start.Environment["MANTIS_WGPU"] = library;
    start.Environment["MANTIS_RAYS"] = rays;
    start.Environment["MANTIS_RAYS_LOG"] = log;
    start.Environment["MANTIS_RENDER_SCALE"] = "1";
    start.Environment["MANTIS_PIPELINE_CACHE"] = "0";
    using var process = Process.Start(start)!;
    var text = process.StandardOutput.ReadToEndAsync();
    var errors = process.StandardError.ReadToEndAsync();
    if (process.WaitForExit(seconds * 1000)) return (process.ExitCode, text.Result, errors.Result);
    process.Kill(entireProcessTree: true);
    return (-1, "", $"stopped after {seconds} s. Start nothing else that traces until this process is gone");
}

static double Median(List<Row> rows, Func<Row, double> value) => At(rows, value, .5);
static double At(List<Row> rows, Func<Row, double> value, double share)
{
    var sorted = rows.Select(value).Order().ToArray();
    return sorted[Math.Min(sorted.Length - 1, (int)(share * sorted.Length))];
}

record Row(int Objects, int Triangles, int Built, double Update, double Light, double Submit, double Wait)
{
    public static Row Parse(string line)
    {
        var p = line.Split(',');
        double Number(int i) => double.Parse(p[i], CultureInfo.InvariantCulture);
        return new((int)Number(1), (int)Number(2), (int)Number(3), Number(6), Number(7), Number(8), Number(9));
    }
}
