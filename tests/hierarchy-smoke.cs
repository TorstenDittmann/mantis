// dotnet run tests/hierarchy-smoke.cs
// CI geometry: Compare hierarchical visibility with full geometry on both backends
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
        Compare(false, native, quality, Run("frustum"), Run("direct"), Run("hiz"));
    }
    RenderProbe.Build(web, "hierarchy", web: true);
    var results = await RenderProbe.WebGpu(web, "hierarchy", from quality in qualities
        from mode in new[] { "frustum", "direct", "hiz" } select (quality + mode, (object?)new { mode, quality }));
    foreach (string quality in qualities)
    {
        JsonNode[] Frames(string mode) => [.. results[quality + mode]!.AsArray().Select(n => n!)];
        Compare(true, web, quality, Frames("frustum"), Frames("direct"), Frames("hiz"));
    }
});

static void Compare(bool web, string folder, string quality, JsonNode[] reference, JsonNode[] direct, JsonNode[] culled)
{
    Check.Equal(web ? 33 : 34, reference.Length);
    Check.Equal(reference.Length, direct.Length);
    Check.Equal(reference.Length, culled.Length);
    var platform = web ? "web" : "native";
    var frames = new List<Rgb>();
    for (int i = 0; i < culled.Length; i++)
    {
        Rgb Load(JsonNode result, string mode) => RenderProbe.Frame(result, web, Path.Combine(folder, $"{mode}-{i}.png"), null, "");
        var a = Load(reference[i], "frustum");
        var cpu = Load(direct[i], "direct");
        var b = Load(culled[i], "hiz");
        frames.Add(b);
        Check.Equal(0L, (long)direct[i]["depthIndexBytes"]!);
        Check.That(!(bool)direct[i]["motionInDepthPass"]!);
        if (i >= 24)
        {
            Check.That(cpu.SameAs(b) && a.SameAs(b), (platform, quality, i, "projected levels",
                cpu.CountPixelsDifferingBy(b, 0), a.CountPixelsDifferingBy(b, 0)));
            if (!web) Check.Equal(i == 26 || i is >= 28 and <= 32 ? 3L : 4L, (long)culled[i]["residentVisible"]!);
            if (i is >= 30 and <= 32)
            {
                Check.Equal(i != 30, (bool)culled[i]["passes"]!["shadow"]!["cascades"]![0]!["redrawn"]!);
                if (i != 30 && !web)
                    Check.Equal(i == 31 ? 36L : 48L, (long)culled[i]["passes"]!["shadow"]!["triangles"]!);
            }
            continue;
        }
        if (i < 11 || i >= 19)
            Check.Equal(36L * sizeof(uint), (long)culled[i]["depthIndexBytes"]!);
        bool shared = i >= 19 && i != 22 && (int)culled[i]["quality"]!["samples"]! == 1;
        Check.Equal(shared, (bool)culled[i]["motionInDepthPass"]!);
        if (i >= 19)
        {
            // Temporal reprojection may round differently at the jittered pixel edge.
            Check.That(b.MaxChannelDifference(cpu) <= 2, (platform, quality, i, b.MaxChannelDifference(cpu)));
            Check.That(b.MaxChannelDifference(a) <= 2, (platform, quality, i, b.MaxChannelDifference(a)));
            Check.That((long)direct[i]["passes"]!["motion"]!["drawCalls"]! > 0);
            Check.Equal(shared, (long)culled[i]["passes"]!["motion"]!["drawCalls"]! == 0);
            if (shared) Check.That((long)culled[i]["drawCalls"]! < (long)reference[i]["drawCalls"]!);
            continue;
        }
        Check.That(cpu.SameAs(b), (platform, quality, i, "selection", cpu.CountPixelsDifferingBy(b, 0), cpu.MaxChannelDifference(b)));
        Check.Equal(i != 9, (long)culled[i]["hierarchicalDepthBytes"]! > 0);
        if (i >= 11)
        {
            // Merging adjacent boxes removes internal faces. Their multisample shading can change
            // even with identical silhouettes. CPU and GPU must agree on every colour sample above.
            var background = a.Pixel(0, 0);
            int silhouette = 0;
            for (int y = 0; y < a.Height; y++)
            for (int x = 0; x < a.Width; x++)
                if ((a.Pixel(x, y) == background) != (b.Pixel(x, y) == background)) silhouette++;
            int houses = i switch { 11 => 8, 12 or 13 or 17 => 2, 18 => 7, _ => 1 };
            if (!web) Check.Equal((long)houses, (long)culled[i]["residentVisible"]!);
            var shadow = (long)culled[i]["passes"]!["shadow"]!["triangles"]!;
            Check.Equal(0, silhouette);
            if (i is 11 or 18) Check.That(a.SameAs(b), (platform, quality, i));
            Console.WriteLine($"{platform} {quality} frame {i} silhouette {silhouette}, RGB {a.CountPixelsDifferingBy(b, 0)}, max {a.MaxChannelDifference(b)}, shadow {shadow}");
            Check.Equal(12L * houses, shadow);
            continue;
        }
        Check.That(a.SameAs(b), (platform, quality, i, a.CountPixelsDifferingBy(b, 0), a.MaxChannelDifference(b)));
        // Every column still casts a shadow, even when the closed wall hides the whole street.
        Check.Equal(231L * 12, (long)culled[i]["passes"]!["shadow"]!["triangles"]!);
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
    Check.That(frames[14].CountPixelsDifferingBy(frames[15], 8) > 10);
    Check.That(frames[15].CountPixelsDifferingBy(frames[16], 8) > 10);
    Console.WriteLine($"{platform} {quality} matched CPU visibility on all {frames.Count} frames");
}
