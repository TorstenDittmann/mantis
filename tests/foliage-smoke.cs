// Walk through a forest. Compare TerrainFoliage with plain batches of the same plants pixel by pixel, GPU selection
// with CPU selection, and what detail levels, thinning and cached shadows save, on the desktop and in the browser.
// Usage: dotnet run tests/foliage-smoke.cs -- [--out NEW_DIRECTORY]
//        dotnet run tests/foliage-smoke.cs -- --measure, which only times placing plants while walking over new tiles
// CI scenes: Walk through a scattered forest and compare it with plain batches on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Frames = 9, Held = 6, Dug = 7, Returned = 8;
string[] modes = ["plain", "exact", "tuned", "tuned-direct", "background", "swaying", "wide"];

return await Check.Run(async () =>
{
    bool measure = args is ["--measure"];
    var output = measure ? null : RenderProbe.OutDirectory(args, "foliage-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-foliage-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "foliage", web: false);
    if (measure)
    {
        foreach (var line in RenderProbe.Native(native, TimeSpan.FromMinutes(3), "measure").Split('\n', StringSplitOptions.RemoveEmptyEntries)) Console.WriteLine(line);
        return;
    }
    RenderProbe.Build(browser, "foliage", web: true);
    Verify(modes.ToDictionary(m => m, m => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), m))), false);
    var pages = await RenderProbe.WebGpu(browser, "foliage", modes.Select(m => (m, (object?)new { mode = m })));
    Verify(modes.ToDictionary(m => m, m => pages[m]!.AsArray().Select(r => r!).ToArray()), true);

    void Verify(Dictionary<string, JsonNode[]> results, bool web)
    {
        var host = web ? "browser" : "desktop";
        var shots = results.ToDictionary(r => r.Key, r => r.Value.Select((report, i) =>
            RenderProbe.Frame(report, web, Path.Combine(native, $"{r.Key}-{i}.png"), output, $"{host}-{r.Key}-{i}")).ToArray());
        for (int i = 0; i < Frames; i++)
        {
            Check.That(shots["exact"][i].SameAs(shots["plain"][i]), (host, i, "placed plants differ from plain batches"));
            Check.That(shots["tuned"][i].SameAs(shots["tuned-direct"][i]), (host, i, "the GPU and the CPU selected different plants"));
            Check.That(shots["background"][i].SameAs(shots["tuned"][i]), (host, i, "workers placed different plants"));
            Check.That(shots["swaying"][i].SameAs(shots["tuned"][i]), (host, i, "room for swaying changed the picture"));
            Check.That(shots["wide"][i].SameAs(shots["tuned"][i]), (host, i, "more plants per draw changed the picture"));
            // Smaller shapes and fewer far plants change pixels along outlines, not the picture.
            int changed = shots["tuned"][i].CountChanged(shots["plain"][i], 60);
            Check.That(changed < 480 * 270 / 25, (host, i, "detail levels changed too much", changed));
        }
        Check.That(shots["tuned"][Dug].CountChanged(shots["tuned"][Held], 8) > 5000, (host, "digging changed too little"));
        Check.That(shots["tuned"][Returned].SameAs(shots["tuned"][Dug]), (host, "the forest changed after leaving and returning"));
        // A camera that holds still uploads nothing and reuses the sun's maps.
        foreach (var mode in new[] { "exact", "tuned" })
        {
            Check.Equal(0, (int)results[mode][Held]["uploadedBytes"]!);
            Check.Equal(0, Triangles(results[mode][Held], "shadow"));
        }
        // The GPU still tests plants that sway one by one. Whole blocks would bring those behind the camera in full detail.
        if (!web)
        {
            double still = results["tuned"][..4].Average(r => Triangles(r, "color")), swaying = results["swaying"][..4].Average(r => Triangles(r, "color"));
            Check.That(swaying < still * 1.1, (host, "swaying plants draw too many triangles", swaying, still));
        }
        foreach (var mode in modes)
        {
            var walk = results[mode][..4];
            Console.WriteLine($"{host} {mode}: draws {walk.Average(r => (int)r["drawCalls"]!):0}, " +
                (web ? "" : $"triangles {walk.Average(r => Triangles(r, "color")):0}, ") +
                $"shadow triangles {walk.Average(r => Triangles(r, "shadow")):0}, plants {walk[^1]["plants"]}, " +
                $"instance bytes {walk[^1]["instanceBytes"]}, GPU lists {walk[^1]["residentScratchBytes"] ?? 0}");
        }
        // The browser does not read the counts of the GPU's own draws back.
        if (!web)
            Check.That(results["tuned"][..4].Sum(r => Triangles(r, "color")) * 5 < results["plain"][..4].Sum(r => Triangles(r, "color")),
                (host, "expected a fifth of the triangles"));
        Check.That(results["tuned"][..4].Sum(r => (int)r["drawCalls"]!) * 2 < results["tuned-direct"][..4].Sum(r => (int)r["drawCalls"]!),
            (host, "expected fewer draws from GPU selection"));
        Check.That(results["wide"][..4].Sum(r => (int)r["drawCalls"]!) < results["tuned"][..4].Sum(r => (int)r["drawCalls"]!),
            (host, "expected fewer draws with more plants in each"));
    }

    static int Triangles(JsonNode report, string pass) => (int)report["passes"]![pass]!["triangles"]!;
});
