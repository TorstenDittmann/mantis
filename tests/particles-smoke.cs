// Run particle emitters on the desktop and in the browser and check that the GPU program moves every particle where
// the CPU says it is, then stress concurrent emitters, record particle counts, check cleanup and the cheaper review path.
//
// The fixture draws four emitters (glowing sparks that bounce, lit soft smoke, accumulated dust that dies on the floor
// and pebbles that slide) three ways: moved by the particle program on the GPU, frozen at the positions
// ParticleEmitter.Sample computes on the CPU, and not at all. The first two must agree and differ from the third.
// The stress run starts 72 emitters through one ParticleSet with a 16,000 particle budget, at full detail and at a
// quarter, until all of them have finished.
// Usage: dotnet run tests/particles-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Match GPU particles with the CPU model and stress concurrent emitters on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Resolve = """
    // The dust layer: RGB is color times opacity, alpha the opacity.
    void resolve(inout vec4 color, ResolveInput i) {
        float a = 1. - exp(-1.6 * i.layer.a);
        color = vec4(i.layer.rgb / max(i.layer.a, 1e-4) * a, a);
    }

    """;
double[] times = [.3, .75, 1.3, 2.1];
double[] stressTimes = [.5, 1.5, 3, 4.5, 6, 7.5, 9, 10.5, 12];
const int Width = 384, Height = 256;
// Pixels whose channels differ by more than Threshold between the GPU and the CPU positions, out of every pixel.
const int Threshold = 10;
const double EdgeShare = .006;
string[] modes = ["gpu", "cpu", "none"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "particles-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-particles-");
    var root = scratch.Path;
    var fixture = new JsonObject
    {
        ["Resolve"] = Convert.ToBase64String(Prepare(root)),
        ["Times"] = new JsonArray([.. times.Select(t => JsonValue.Create(t))]),
    };
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "particles", web: false);
    var lines = new Dictionary<string, JsonNode[]>();
    foreach (var mode in modes)
    {
        lines[mode] = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(180), fixture.ToJsonString(),
            $"{Width}", $"{Height}", mode));
        Check.Equal(times.Length, lines[mode].Length);
    }
    // One particle program covers the glowing, lit and accumulated emitters: its transparent and accumulation programs.
    Check.That((int)lines["gpu"][^1]["surfacePipelines"]! == 2, lines["gpu"][^1].ToJsonString());
    for (var i = 0; i < times.Length; i++)
        Agree([.. modes.Select(mode => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png")))], $"desktop {times[i]}s", output);

    var stress = fixture.DeepClone().AsObject();
    stress["Times"] = new JsonArray([.. stressTimes.Select(t => JsonValue.Create(t))]);
    var fullLines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), stress.ToJsonString(),
        $"{Width}", $"{Height}", "stress"));
    var reviewLines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(300), stress.ToJsonString(),
        $"{Width}", $"{Height}", "review"));
    if (output is not null)
        foreach (var png in Directory.GetFiles(native, "*.png").Where(f => Path.GetFileName(f).StartsWith("stress") || Path.GetFileName(f).StartsWith("review")))
            File.Copy(png, Path.Combine(output, "desktop-" + Path.GetFileName(png)));
    var full = Stress(fullLines, "desktop full");
    var review = Stress(reviewLines, "desktop review");
    Review(full, review, native, output);

    RenderProbe.Build(browser, "particles", web: true);
    var requests = modes.Select(mode => (mode, (object?)new JsonObject
    {
        ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["mode"] = mode
    })).Append(("stress", new JsonObject
    {
        ["width"] = Width, ["height"] = Height, ["fixture"] = stress.DeepClone(), ["mode"] = "stress"
    }));
    var web = await RenderProbe.WebGpu(browser, "particles", requests);
    for (var i = 0; i < times.Length; i++)
        Agree([.. modes.Select(mode => Convert.FromBase64String((string)web[mode]!["frames"]![i]!))], $"browser {times[i]}s", output);
    // The browser runs the same set: the same counts at the same times, and an empty set at the end.
    var browserStats = web["stress"]!["stats"]!.AsArray();
    for (var i = 0; i < stressTimes.Length; i++)
        foreach (var key in new[] { "emitters", "alive", "reserved", "reused", "rejected", "released", "slots" })
            Check.That((int)browserStats[i]![key]! == (int)full[i][key]!, (key, stressTimes[i], browserStats[i]!.ToJsonString(), full[i].ToJsonString()));
    var lastWeb = Rgb.FromPng(Convert.FromBase64String((string)web["stress"]!["frames"]!.AsArray()[^1]!));
    var peakWeb = Rgb.FromPng(Convert.FromBase64String((string)web["stress"]!["frames"]![3]!));
    Check.That(peakWeb.MeanDifference(lastWeb) > 1, "browser stress frames show no particles");
    if (output is not null)
        File.WriteAllBytes(Path.Combine(output, "browser-stress-4.5s.png"), Convert.FromBase64String((string)web["stress"]!["frames"]![3]!));
    Console.WriteLine("browser: stress counts match the desktop at every time");
});

static byte[] Prepare(string root)
{
    var folder = Path.Combine(root, "project");
    Directory.CreateDirectory(Path.Combine(folder, "Art"));
    File.WriteAllText(Path.Combine(folder, "Game.csproj"), "<Project />");
    File.WriteAllText(Path.Combine(folder, "Art", "dust.glsl"), Resolve);
    File.WriteAllText(Path.Combine(folder, "Art", "prepare.json"),
        """{ "resolves": { "dust": "dust.glsl" }, "license": "Test fixture" }""");
    var report = Cli.Json("prepare", "--project", folder);
    Check.That((string?)report["status"] == "prepared", report.ToJsonString());
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "Assets", "manifest.json")))!;
    return File.ReadAllBytes(Path.Combine(folder, "Assets", (string)manifest["resolves"]!["dust"]!));
}

// Share of pixels whose largest channel difference exceeds Threshold.
static double Differing(Rgb a, Rgb b) => (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);

void Agree(byte[][] pngs, string label, string? output)
{
    var (gpu, cpu, none) = (Rgb.FromPng(pngs[0]), Rgb.FromPng(pngs[1]), Rgb.FromPng(pngs[2]));
    var share = Differing(gpu, cpu);
    var worst = gpu.MaxChannelDifference(cpu);
    var drawn = Differing(gpu, none);
    if (output is not null)
        for (var m = 0; m < modes.Length; m++)
            File.WriteAllBytes(Path.Combine(output, $"{label.Replace(' ', '-')}-{modes[m]}.png"), pngs[m]);
    Check.That(share <= EdgeShare, (label, share, worst));
    Check.That(drawn > .02, (label, "the particles are missing", drawn));
    Console.WriteLine($"{label}: {share:0.00%} of pixels differ from the CPU positions (max {worst}/255), particles cover {drawn:0.0%}");
}

JsonNode[] Stress(JsonNode[] frames, string label)
{
    Check.Equal(stressTimes.Length, frames.Length);
    foreach (var f in frames)
    {
        Check.That((int)f["reserved"]! <= 16_000 && (int)f["pooled"]! <= 16_000 && (int)f["slots"]! <= (int)f["reserved"]!, f.ToJsonString());
        Console.WriteLine($"{label} {(double)f["time"]!,5}s: {(int)f["emitters"]!,2} emitters, {(int)f["alive"]!,5} particles, " +
            $"{(int)f["reserved"]!,5} reserved, {(int)f["pooled"]!,5} pooled, {(int)f["reused"]!,2} reused, " +
            $"{(int)f["rejected"]!,2} rejected, {(int)f["released"]!,2} released, {(int)f["batches"]!,2} draws of {(int)f["slots"]!,5} slots, " +
            $"{(int)f["uploaded"]! / 1024,5} KiB uploaded, {(double)f["cpuMs"]!:0.00} ms CPU");
    }
    // Every emitter that started is released once it has finished, and the pools get reused.
    var last = frames[^1];
    Check.That((int)last["emitters"]! == 0 && (int)last["alive"]! == 0 && (int)last["reserved"]! == 0 && (int)last["batches"]! == 0,
        (label, "emitters were not cleaned up", last.ToJsonString()));
    Check.That((int)last["released"]! + (int)last["rejected"]! == 72, last.ToJsonString());
    Check.That((int)last["reused"]! > 0, (label, "no pool was reused", last.ToJsonString()));
    bool thin = label.Contains("review");
    Check.That(frames.Max(f => (int)f["alive"]!) > (thin ? 1500 : 6000), (label, "the stress run is too light"));
    // At full detail the budget turns emitters away. A quarter of the pool always fits.
    Check.That(thin ? (int)last["rejected"]! == 0 : (int)last["rejected"]! > 0, (label, "rejections", last.ToJsonString()));
    return frames;
}

void Review(JsonNode[] full, JsonNode[] review, string native, string? output)
{
    // The quarter-detail review keeps about a quarter of the particles in quarter-size pools, so it uploads less over the
    // whole run. Individual frames depend on how many slots changed and which pools just became visible.
    int Uploaded(JsonNode[] frames) => frames.Sum(f => (int)f["uploaded"]!);
    Console.WriteLine($"desktop uploads over {full.Length} frames: {Uploaded(full)} bytes full, {Uploaded(review)} bytes review");
    Check.That(Uploaded(review) < Uploaded(full) * .75, ("review uploads", Uploaded(review), Uploaded(full)));
    for (var i = 0; i < full.Length; i++)
    {
        int a = (int)full[i]["alive"]!, b = (int)review[i]["alive"]!;
        if (a < 400) continue;
        // The full run turns some emitters away that the review keeps, so allow more than a quarter.
        Check.That(b > a * .15 && b < a * .5, ("review particles", stressTimes[i], a, b));
    }
    // It still looks like the same scene: its particles change the frame about as much as the full set does.
    var empty = Rgb.Load(Path.Combine(native, $"stress-{full.Length - 1}.png"));
    var whole = Rgb.Load(Path.Combine(native, "stress-3.png"));
    var thin = Rgb.Load(Path.Combine(native, "review-3.png"));
    double fullChange = whole.MeanDifference(empty), reviewChange = thin.MeanDifference(empty), apart = whole.MeanDifference(thin);
    Check.That(fullChange > 1, ("the stress frame shows no particles", fullChange));
    Check.That(reviewChange > fullChange * .5 && apart < fullChange, ("review frame", fullChange, reviewChange, apart));
    Console.WriteLine($"review at {(double)full[3]["time"]!}s: particles change the frame by {reviewChange:0.00} against {fullChange:0.00} " +
        $"at full detail; the two differ by {apart:0.00}");
}
