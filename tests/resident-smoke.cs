// Compare resident GPU compaction against direct CPU runs, including camera and shadow passes,
// picking IDs, motion, edits, a held camera, eviction and re-entry. Run with dotnet run tests/resident-smoke.cs.
// CI geometry: Compare resident direct and indirect draws on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-residents-");
    var native = Path.Combine(scratch.Path, "native");
    var web = Path.Combine(scratch.Path, "web");
    RenderProbe.Build(native, "resident", web: false);
    JsonNode[] Run(string mode) => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), mode));
    Compare(false, native, Run("ordinary"), Run("direct"), Run("gpu"));
    RenderProbe.Build(web, "resident", web: true);
    var results = await RenderProbe.WebGpu(web, "resident",
        [("ordinary", new { mode = "ordinary" }), ("direct", new { mode = "direct" }), ("gpu", new { mode = "gpu" })]);
    JsonNode[] Results(string mode) => [.. results[mode]!.AsArray().Select(n => n!)];
    Compare(true, web, Results("ordinary"), Results("direct"), Results("gpu"));
});

static void Compare(bool web, string folder, JsonNode[] ordinary, JsonNode[] direct, JsonNode[] gpu)
{
    Check.Equal(9, ordinary.Length);
    Check.Equal(9, direct.Length);
    Check.Equal(9, gpu.Length);
    var platform = web ? "web" : "native";
    var frames = new List<Rgb>();
    for (int i = 0; i < gpu.Length; i++)
    {
        var (a, b) = (direct[i], gpu[i]);
        Rgb Load(JsonNode result, string mode) => RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), null, "");
        var reference = Load(ordinary[i], "ordinary");
        var cpu = Load(a, "direct");
        var image = Load(b, "gpu");
        frames.Add(image);
        Check.That(reference.SameAs(image), (platform, i, "ordinary vs GPU", reference.CountPixelsDifferingBy(image, 0)));
        Check.That(cpu.SameAs(image), (platform, i, "different pixels", cpu.CountPixelsDifferingBy(image, 0)));
        Check.Equal((long)a["passes"]!["shadow"]!["triangles"]!, (long)b["passes"]!["shadow"]!["triangles"]!);
        if (i == 7)
        {
            Check.That(b["residentCandidates"] == null, "the empty scene did not release its resident pages");
            continue;
        }
        Check.That((int)b["indirectDrawCalls"]! > 0);
        Check.That((long)b["residentCandidates"]! >= 431);
        Check.Equal(!web, (bool)b["trianglesIncludeIndirect"]!);
        if (web) Check.That(b["residentVisible"] == null);
        if (!web)
        {
            var visible = (long)b["residentVisible"]!;
            Check.That(visible > 50 && visible < 300, visible);
            Check.Equal(visible * 12, (long)b["passes"]!["color"]!["triangles"]!);
        }
        if (i == 0)
        {
            // Direct draws take each run of what is in view on its own. The GPU needs only a few draws for all of them.
            int Draws(JsonNode result) => (int)result["passes"]!["color"]!["drawCalls"]!;
            Check.That(Draws(b) < 10 && Draws(b) * 10 < Draws(a), (platform, Draws(a), Draws(b)));
        }
        if (i == 5) Check.Equal(0, (int)b["uploadedBytes"]!);
    }
    Check.That(frames[3].CountPixelsDifferingBy(frames[4], 0) > 100);
    Check.That(frames[6].SameAs(frames[8]));
    Console.WriteLine($"{platform}: ordinary, resident CPU and resident GPU matched across {frames.Count} frames");
}
