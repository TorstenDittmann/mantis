// Light a room with live probes on the desktop and in the browser and compare it with a CPU bake of the same probes,
// in daylight and at night. Checks that the light rests, that a reset repeats it and that moving on costs nothing.
// Usage: dotnet run tests/live-light-smoke.cs -- [--out NEW_DIRECTORY]
// Add --measure [WIDTH HEIGHT FRAMES] instead for the time that the light adds to a frame, one JSON line per hall and state.
// CI lighting: Trace light probes on the GPU by day and by night and match a bake on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 480, Height = 300;
const int Probes = 14 * 4 * 6;
double[] room = [.6, 1.9, 2.1, 3.9, 1.1, -.5], back = [4.7, 1.2, 1.9, 0, 1.5, -1], yard = [-6.6, 2.1, 2.6, -1.5, 1.1, 0];
// Null resets the history, as a replay seek does.
(string Name, double[] Camera, bool Night, string Light, int Tick)?[] shots =
[
    ("room-day-none", room, false, "none", 0), ("room-day-baked", room, false, "baked", 0), ("room-day-live", room, false, "live", 0),
    ("back-day-baked", back, false, "baked", 1), ("back-day-live", back, false, "live", 1),
    ("back-day-probes-baked", back, false, "baked", 1), ("back-day-probes-live", back, false, "live", 1),
    ("yard-day-baked", yard, false, "baked", 1), ("yard-day-live", yard, false, "live", 1),
    ("room-night-baked", room, true, "baked", 1), ("room-night-live", room, true, "live", 1), ("back-night-baked", back, true, "baked", 1),
    ("back-night-live", back, true, "live", 2), null, ("room-day-live", room, false, "live", 5000)
];
double[] Request((string Name, double[] Camera, bool Night, string Light, int Tick)? shot) => shot is { } s
    ? [.. s.Camera, s.Night ? 1 : 0, s.Light switch { "live" => 2, "baked" => 1, _ => 0 }, s.Tick, (double)Width / Height, 1, 0, .. s.Name.Contains("probes") ? [1.0] : Array.Empty<double>()] : [];

return await Check.Run(async () =>
{
    if (args is ["--measure", ..])
    {
        using var folder = new RenderProbe.Scratch("mantis-live-light-");
        string probe = Path.Combine(folder.Path, "native");
        RenderProbe.Build(probe, "live-light", web: false);
        Console.Write(RenderProbe.Native(probe, TimeSpan.FromMinutes(5), ["measure", .. args.Length == 4 ? args[1..] : ["1920", "1080", "300"]]));
        return;
    }
    var output = RenderProbe.OutDirectory(args, "live-light-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-live-light-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "live-light", web: false);
    double[][] requests = [.. shots.Select(Request)];
    var lines = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120),
        [Width.ToString(), Height.ToString(), .. requests.Select(r => JsonSerializer.Serialize(r))]));
    var stats = new JsonNode?[shots.Length];
    for (int i = 0, next = 0; i < shots.Length; i++) if (shots[i] != null) stats[i] = lines[next++];
    var first = Verify("desktop", stats, native, output, web: false);

    RenderProbe.Build(browser, "live-light", web: true);
    var request = new
    {
        width = Width, height = Height, shots = requests,
        bakes = new[] { "day", "night", "standing", "breached" }
            .Select(n => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(native, n + ".mlight")))).ToArray()
    };
    var results = (await RenderProbe.WebGpu(browser, "live-light", [("room", request)]))["room"]!.AsArray().ToArray();
    var second = Verify("browser", results, browser, output, web: true);
    var worst = 0;
    foreach (var (shot, image) in first)
    {
        // Lavapipe and SwiftShader may cover a silhouette or shadow edge pixel differently.
        var strays = image.CountPixelsDifferingBy(second[shot], 4);
        worst = Math.Max(worst, strays);
        Check.That(strays <= Width * Height / 200, (shot, strays));
    }
    Console.WriteLine($"Desktop and browser agree. At most {worst} pixels differ by more than 4/255");
});

Dictionary<string, Rgb> Verify(string host, JsonNode?[] results, string folder, string? output, bool web)
{
    Check.Equal(shots.Length, results.Length);
    var views = new Dictionary<string, Rgb>();
    for (var i = 0; i < shots.Length; i++)
    {
        if (shots[i] is not { } shot) continue;
        var image = RenderProbe.Frame(results[i]!, web, Path.Combine(folder, $"{i}.png"), output, $"{host}-{i}-{shot.Name}");
        var updates = (int)results[i]!["updates"]!;
        // Other light, another box or a reset settle in one frame. A light that rests costs nothing.
        var starts = shot.Light == "live" && (i == 0 || shots[i - 1] is not { } before || before.Light != "live");
        Check.Equal(starts ? Probes * 70 : 0, updates);
        if (views.TryGetValue(shot.Name, out var earlier)) Check.That(earlier.SameAs(image), (host, shot.Name, "changed after a reset"));
        views[shot.Name] = image;
    }
    foreach (var name in views.Keys.Where(n => n.EndsWith("-live")))
    {
        var (live, baked) = (views[name], views[name.Replace("-live", "-baked")]);
        var (mean, high) = Difference(live, baked);
        Console.WriteLine(FormattableString.Invariant($"{host} {name}: brightness {mean:+0.00;-0.00} of 255 against the bake, 99% of pixels within {high}"));
        // The bake follows every bounce. Live light reads the later ones from its probes, which loses a little.
        Check.That(mean is > -3 and < 1 && high <= 12, (host, name, mean, high));
    }
    // The probe view gives each cell the light of one probe, so flat walls show few colors. One probe is inside the block.
    foreach (var name in new[] { "back-day-probes-baked", "back-day-probes-live" })
    {
        var pixels = views[name].Pixels.Chunk(3).ToArray();
        int colors = pixels.Select(p => (p[0], p[1], p[2])).Distinct().Count(), inside = pixels.Count(p => p is [255, 0, 255]);
        Console.WriteLine($"{host} {name}: {colors} colors, {inside} pixels at a probe inside the block");
        Check.That(colors < 400 && inside > 100, (host, name, colors, inside));
    }
    // The comparison means something only where the light matters.
    Check.That(Difference(views["room-day-none"], views["room-day-baked"]).High > 40, host);
    return views;
}

static (double Mean, int High) Difference(Rgb a, Rgb b)
{
    var (x, y) = (a.Pixels, b.Pixels);
    var worst = new int[x.Length / 3];
    double sum = 0;
    for (var i = 0; i < x.Length; i++)
    {
        sum += x[i] - y[i];
        worst[i / 3] = Math.Max(worst[i / 3], Math.Abs(x[i] - y[i]));
    }
    Array.Sort(worst);
    return (sum / x.Length, worst[worst.Length * 99 / 100]);
}
