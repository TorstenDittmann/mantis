// Break walls in a street of resident groups: prepared in the background, at once, and while the update waits. Every
// frame must match a street built that way from nothing, sun shadows included. Run with dotnet run tests/groups-smoke.cs.
// Add --measure to time a break on the thread that draws instead.
// CI geometry: Break walls in the background and compare every frame with a street built that way on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-groups-");
    var native = Path.Combine(scratch.Path, "native");
    var web = Path.Combine(scratch.Path, "web");
    RenderProbe.Build(native, "groups", web: false);
    if (args is ["--measure"])
    {
        foreach (var (walls, town) in new[] { (1, 0), (1, 20_000), (20, 0) })
            foreach (var mode in new[] { "now", "background" })
                Console.Write(RenderProbe.Native(native, TimeSpan.FromMinutes(3), "measure", mode, $"{walls}", $"{town}"));
        return;
    }
    Check.That(args.Length == 0, "usage: dotnet run tests/groups-smoke.cs [--measure]");
    JsonNode[] Run(string mode) => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), mode));
    Compare(false, native, Run("fresh"), Run("swap"));

    var churn = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(3), "churn", "1000"))[0];
    Check.That((bool)churn["same"]!, "1,000 replacements left GPU buffers behind");
    // A swap holds the old and the new pages for a moment.
    Check.That((long)churn["peak"]! < 3 * (long)churn["bytes"]!, churn.ToJsonString());
    Console.WriteLine("native: 1,000 replacements returned to the same GPU buffers");

    RenderProbe.Build(web, "groups", web: true);
    var results = await RenderProbe.WebGpu(web, "groups",
        [("fresh", new { mode = "fresh", frames = 4 }), ("swap", new { mode = "swap", frames = 30 })]);
    JsonNode[] Results(string mode) => [.. results[mode]!.AsArray().Select(n => n!)];
    Compare(true, web, Results("fresh"), Results("swap"));
});

static void Compare(bool web, string folder, JsonNode[] fresh, JsonNode[] swap)
{
    var platform = web ? "web" : "native";
    Check.Equal(4, fresh.Length);
    Check.Equal(30, swap.Length);
    Rgb Load(JsonNode result, string name) => RenderProbe.Frame(result, web, Path.Combine(folder, name + ".png"), null, "");
    var states = fresh.Select((result, i) => Load(result, $"fresh-{i}")).ToArray();
    for (int i = 1; i < states.Length; i++)
        Check.That(states[i].CountPixelsDifferingBy(states[i - 1], 8) > 60, (platform, i, "the hole is not visible"));
    int shown = 0, first = 0;
    for (int i = 0; i < swap.Length; i++)
    {
        var image = Load(swap[i], $"swap-{i}");
        int least = i < 20 ? shown : i < 24 ? 1 : i < 27 ? 2 : 3;
        // In the background frames either state may show, but never a mix, and never the old one again.
        int state = Enumerable.Range(least, i is >= 5 and < 20 ? 2 - least : 1).FirstOrDefault(s => states[s].SameAs(image), -1);
        Check.That(state >= 0, (platform, i, "matches no whole street", states[least].CountPixelsDifferingBy(image, 0)));
        if (state == 1 && first == 0) first = i;
        shown = state;
    }
    Check.That((long)swap[23]["uploadedBytes"]! == 0, "a settled street still uploads");
    Console.WriteLine($"{platform}: {swap.Length} frames matched a street built from nothing. The background break showed after {first - 4} frames");
}
