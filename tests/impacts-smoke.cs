// Replay a wall impact before, during and after destruction on the desktop and in the browser, seeking forward and back
// and cutting between two cameras, and check that every frame matches a cold render of the same time and camera: the
// event's trail, ribbons, particles, debris, scorch and shock ring are rebuilt, never started a second time.
//
// The fixture (tests/impacts-fixture.cs) records one ImpactEvent before every frame. "replay" keeps one ImpactEffects
// through the steps below. "cold" builds a new set for each step. "none" draws no effects. Replay and cold frames must
// agree, apart from the order of overlapping particles of one emitter, which a seek can change. The effects must change
// the frame wherever they run, and the stats of both modes must be equal, with at most one decal.
// Usage: dotnet run tests/impacts-smoke.cs -- [--out NEW_DIRECTORY]
// CI physics: Replay a wall impact with seeks and camera cuts and match every frame with a cold render on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Scene seconds and camera. The impact is at 2 s and the trail appears at 1.5 s.
(double Time, int Camera)[] steps =
[
    (1.2, 0), (1.75, 0), (1.95, 0), (2.03, 0), (2.25, 0), (2.25, 1), (2.6, 1), (3.5, 1), (12, 1),
    (1.75, 0), (2.03, 1), (2.03, 0), (2.6, 0), (1.2, 1), (2.25, 0), (12, 0)
];
const int Width = 384, Height = 256;
// Pixels whose channels differ by more than Threshold between the replay and a cold render, out of every pixel.
const int Threshold = 12;
const double OrderShare = .004;
string[] modes = ["replay", "cold", "none"];
string[] counts = ["events", "active", "trails", "ribbons", "emitters", "particles", "debris", "decals", "distortions", "batches"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "impacts-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-impacts-");
    var fixture = new JsonObject
    {
        ["Steps"] = new JsonArray([.. steps.Select(s => new JsonObject { ["Time"] = s.Time, ["Camera"] = s.Camera })])
    };
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "impacts", web: false);
    var lines = new Dictionary<string, JsonNode[]>();
    foreach (var mode in modes)
    {
        lines[mode] = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(240), fixture.ToJsonString(),
            $"{Width}", $"{Height}", mode));
        Check.Equal(steps.Length, lines[mode].Length);
    }
    Stats(lines["replay"], lines["cold"], "desktop");
    for (var i = 0; i < steps.Length; i++)
        Agree([.. modes.Select(mode => File.ReadAllBytes(Path.Combine(native, $"{mode}-{i}.png")))], i, "desktop", output);

    RenderProbe.Build(browser, "impacts", web: true);
    var web = await RenderProbe.WebGpu(browser, "impacts", modes.Select(mode => (mode, (object?)new JsonObject
    {
        ["width"] = Width, ["height"] = Height, ["fixture"] = fixture.DeepClone(), ["mode"] = mode
    })));
    Stats([.. web["replay"]!["stats"]!.AsArray().Select(n => n!)], [.. web["cold"]!["stats"]!.AsArray().Select(n => n!)], "browser");
    // The browser draws the same layers as the desktop at every step.
    for (var i = 0; i < steps.Length; i++)
        foreach (var key in counts)
            Check.That((int)web["replay"]!["stats"]![i]![key]! == (int)lines["replay"][i][key]!,
                ("browser and desktop", key, steps[i], web["replay"]!["stats"]![i]!.ToJsonString(), lines["replay"][i].ToJsonString()));
    for (var i = 0; i < steps.Length; i++)
        Agree([.. modes.Select(mode => Convert.FromBase64String((string)web[mode]!["frames"]![i]!))], i, "browser", output);
});

void Stats(JsonNode[] replay, JsonNode[] cold, string host)
{
    for (var i = 0; i < steps.Length; i++)
    {
        foreach (var key in counts)
            Check.That((int)replay[i][key]! == (int)cold[i][key]!, (host, key, steps[i], replay[i].ToJsonString(), cold[i].ToJsonString()));
        var (time, _) = steps[i];
        int decals = (int)replay[i]["decals"]!;
        Check.Equal(1, (int)replay[i]["events"]!);
        Check.That(decals == (time >= 2 ? 1 : 0), (host, "decals", steps[i], decals));
        Check.That((int)replay[i]["emitters"]! <= 2, (host, "emitters", steps[i]));
        Check.That((int)replay[i]["trails"]! == (time is >= 1.5 and < 2.12 ? 1 : 0), (host, "trails", steps[i]));
        Console.WriteLine($"{host} {time,5}s camera {steps[i].Camera}: {(int)replay[i]["active"]!} active, {(int)replay[i]["trails"]!} trail, " +
            $"{(int)replay[i]["ribbons"]!,2} ribbons, {(int)replay[i]["emitters"]!} emitters of {(int)replay[i]["particles"]!,3} particles, " +
            $"{(int)replay[i]["debris"]!,2} debris, {decals} decal, {(int)replay[i]["distortions"]!} ring");
    }
}

void Agree(byte[][] pngs, int index, string host, string? output)
{
    var (replay, cold, none) = (Rgb.FromPng(pngs[0]), Rgb.FromPng(pngs[1]), Rgb.FromPng(pngs[2]));
    var label = $"{host}-{index:00}-{steps[index].Time}s-camera{steps[index].Camera}";
    if (output is not null)
        for (var m = 0; m < modes.Length; m++)
            File.WriteAllBytes(Path.Combine(output, $"{label}-{modes[m]}.png"), pngs[m]);
    double share = (double)replay.CountPixelsDifferingBy(cold, Threshold) / (Width * Height);
    double drawn = (double)replay.CountPixelsDifferingBy(none, Threshold) / (Width * Height);
    Check.That(share <= OrderShare, (label, "the replay differs from a cold render", share, replay.MaxChannelDifference(cold)));
    // Before the shell appears nothing is drawn. From the trail on, the effects change the frame.
    if (steps[index].Time < 1.5) Check.That(drawn == 0, (label, "effects drawn before the event", drawn));
    else Check.That(drawn > .001, (label, "the effects are missing", drawn));
    Console.WriteLine($"{label}: {share:0.000%} of pixels differ from a cold render, the effects cover {drawn:0.0%}");
}
