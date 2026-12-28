// CI geometry: Compare secondary resident visibility and main-camera motion on desktop and exported WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "resident-views-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-resident-views-");
    var native = Path.Combine(scratch.Path, "native");
    var web = Path.Combine(scratch.Path, "web");
    const string name = "resident-views", source = "tests/Support/ResidentDistrict.cs";
    RenderProbe.Build(native, name, false, false, source);
    JsonNode[] Run(string mode) => RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), mode));
    Compare(Run("direct"), Run("gpu"), false);
    byte[] Motion(string mode) => File.ReadAllBytes(Path.Combine(native, mode + ".motion"));
    Check.That(Motion("direct").AsSpan().SequenceEqual(Motion("gpu")), "desktop motion vectors");
    RenderProbe.Build(web, name, true, false, source);
    var results = await RenderProbe.WebGpu(web, name, [("direct", new { mode = "direct" }), ("gpu", new { mode = "gpu" })]);
    JsonNode[] Frames(string mode) => [.. results[mode]!.AsArray().Select(node => node!)];
    Compare(Frames("direct"), Frames("gpu"), true);

    void Compare(JsonNode[] direct, JsonNode[] gpu, bool browser)
    {
        string platform = browser ? "web" : "desktop";
        Check.Equal(17, direct.Length);
        Check.Equal(direct.Length, gpu.Length);
        var images = new List<Rgb>();
        for (int i = 0; i < gpu.Length; i++)
        {
            Rgb Load(JsonNode result, string mode) => RenderProbe.Frame(result, browser,
                Path.Combine(native, $"{mode}-{i}.png"), output, $"{platform}-{mode}-{i}");
            var cpu = Load(direct[i], "direct");
            var image = Load(gpu[i], "gpu");
            images.Add(image);
            Check.That(cpu.SameAs(image), (platform, i, cpu.CountPixelsDifferingBy(image, 0)));
            bool compact = i is not (0 or 9 or 12 or 16);
            long bytes = (long)gpu[i]["viewScratchBytes"]!;
            Check.Equal(compact, bytes > 0);
            Check.Equal(compact, (int)gpu[i]["viewIndirectDrawCalls"]! > 0);
            if (i == 13) Check.That(bytes <= 400 && bytes < (long)gpu[11]["viewScratchBytes"]!, bytes);
            if (browser) Check.That(gpu[i]["viewVisible"] == null);
            else
            {
                foreach (var pass in new[] { "views", "color", "shadow" })
                    Check.That(JsonNode.DeepEquals(direct[i]["passes"]![pass]?["triangles"], gpu[i]["passes"]![pass]?["triangles"]),
                        (platform, i, pass, direct[i]["passes"]![pass], gpu[i]["passes"]![pass]));
                if (i is 10 or 11 or 14) Check.Equal(22L, (long)gpu[i]["viewVisible"]!);
            }
            if (i >= 10) CheckMarkers(image, i);
        }
        // A warm upload cache can keep inactive shadow lists. It must never keep the cameras' ranges.
        foreach (int i in new[] { 12, 16 })
            Check.That((long)gpu[i - 1]["residentScratchBytes"]! - (long)gpu[i]["residentScratchBytes"]!
                >= (long)gpu[i - 1]["viewScratchBytes"]!, (platform, i, "retained view scratch"));
        if (browser) Check.That(direct[2]["motion"] != null && JsonNode.DeepEquals(direct[2]["motion"], gpu[2]["motion"]));
        Check.That(images[14].Crop(0, 0, 384, 128).CountPixelsDifferingBy(images[15].Crop(0, 0, 384, 128), 10) > 100,
            "The secondary-only caster left no shadow on the main wall.");
        Check.That(images[15].SameAs(images[16]), "Removing the cameras lost their last images.");
        Console.WriteLine($"{platform}: {gpu.Length} frames, marker IDs, detail, picking, shadows, motion and scratch matched");
    }
});

static void CheckMarkers(Rgb image, int frame)
{
    for (int view = 0; view < 2; view++)
    {
        bool near = (view == 0) == (frame == 10);
        int first = view * 192 + 16;
        Check.Equal(near && frame < 15, image.Pixel(first, 192).B > 100);
        for (int id = 0; id < 6; id++)
        {
            int x = first + 32 * id;
            Check.Equal(near ? "fine" : id % 2 == 0 ? "absent" : "coarse", Level(x, 160));
            Check.Equal(view == 0 ? "fine" : "coarse", Level(x, 224));
        }
    }
    string Level(int x, int y)
    {
        var (r, g, _) = image.Pixel(x, y);
        return r > g + 30 ? "fine" : g > r + 30 ? "coarse" : "absent";
    }
}
