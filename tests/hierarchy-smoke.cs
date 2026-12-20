// dotnet run tests/hierarchy-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-hierarchy-");
    var native = Path.Combine(scratch.Path, "native");
    var web = Path.Combine(scratch.Path, "web");
    string[] qualities = ["review", "cinematic"];
    RenderProbe.Build(native, "hierarchy", web: false);
    foreach (string quality in qualities)
    {
        JsonNode[] Run(string mode) => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), mode, quality));
        Compare(false, native, quality, Run("frustum"), Run("hiz"));
    }
    RenderProbe.Build(web, "hierarchy", web: true);
    var results = await RenderProbe.WebGpu(web, "hierarchy", from quality in qualities
        from mode in new[] { "frustum", "hiz" } select (quality + mode, (object?)new { mode, quality }));
    foreach (string quality in qualities)
    {
        JsonNode[] Frames(string mode) => [.. results[quality + mode]!.AsArray().Select(n => n!)];
        Compare(true, web, quality, Frames("frustum"), Frames("hiz"));
    }
});

static void Compare(bool web, string folder, string quality, JsonNode[] reference, JsonNode[] culled)
{
    Check.Equal(11, reference.Length);
    Check.Equal(11, culled.Length);
    var platform = web ? "web" : "native";
    var frames = new List<Rgb>();
    for (int i = 0; i < culled.Length; i++)
    {
        Rgb Load(JsonNode result, string mode) => RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), null, "");
        var a = Load(reference[i], "frustum");
        var b = Load(culled[i], "hiz");
        frames.Add(b);
        Check.That(a.SameAs(b), (platform, quality, i, a.CountPixelsDifferingBy(b, 0), a.MaxChannelDifference(b)));
        Check.Equal(i != 9, (long)culled[i]["hierarchicalDepthBytes"]! > 0);
        if (web) continue;
        long n = (long)culled[i]["residentVisible"]!;
        if (i is 0 or 2) Check.Equal(1L, n);
        if (i == 3) Check.Equal(231L, n);
        if (i == 1) Check.That(n > 2 && n < 200, n);
        if (i == 9) Check.Equal((long)reference[i]["residentVisible"]!, n);
    }
    Check.That(frames[0].CountPixelsDifferingBy(frames[1], 8) > 100);
    Check.That(frames[0].SameAs(frames[2]));
    Check.That(frames[1].SameAs(frames[4]));
    Check.That(frames[8].SameAs(frames[10]));
    Console.WriteLine($"{platform} {quality} matched the frustum reference on all {frames.Count} frames");
}
