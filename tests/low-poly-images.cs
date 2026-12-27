// Compare saved hardware captures without drawing more frames.
// dotnet run tests/low-poly-images.cs -- VULKAN D3D12 THREE VULKAN_AFTER [VULKAN_FINAL]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    Check.That(args.Length is 4 or 5, "Expected VULKAN D3D12 THREE VULKAN_AFTER [VULKAN_FINAL]");
    string[] labels = ["Vulkan", "D3D12", "Three", "VulkanAfter", "Final"];
    const int vulkan = 0, d3d = 1, three = 2, after = 3, final = 4;
    var files = args.Select(folder => Directory.GetFiles(folder, "*.png")
        .Select(path => Path.GetFileNameWithoutExtension(path)).ToHashSet(StringComparer.Ordinal)).ToArray();
    var pairs = new List<object>();

    void Compare(string test, int a, string left, int b, string right)
    {
        var x = Rgb.Load(Path.Combine(args[a], left + ".png"));
        var y = Rgb.Load(Path.Combine(args[b], right + ".png"));
        Check.That(x.Width == y.Width && x.Height == y.Height, $"{left} vs {right}");
        bool same = x.SameAs(y);
        pairs.Add(new
        {
            test, left = $"{labels[a]}/{left}", right = $"{labels[b]}/{right}",
            width = x.Width, height = x.Height, same,
            differentPixels = same ? 0 : x.CountPixelsDifferingBy(y, 0),
            percentOver8 = same ? 0 : Math.Round(100.0 * x.CountPixelsDifferingBy(y, 8) / (x.Width * x.Height), 6),
            rgbMae = same ? 0 : Math.Round(x.MeanDifference(y), 6),
            maxChannelRms = same ? 0 : Math.Round(x.MaxChannelRms(y), 6),
            peak = same ? 0 : x.MaxChannelDifference(y)
        });
    }

    void Common(string test, int a, int b)
    {
        foreach (string name in files[a].Intersect(files[b]).Order(StringComparer.Ordinal))
            Compare(test, a, name, b, name);
    }

    foreach (string size in new[] { "640x360", "1280x720", "1920x1080" })
    {
        for (int host = 0; host < args.Length; host++)
        {
            string suffix = host == three ? size : $"review-{size}";
            string left = $"Grid-individual-{suffix}", right = $"Grid-grouped-{suffix}";
            if (host == final && (!files[host].Contains(left) || !files[host].Contains(right))) continue;
            Compare("batching", host, left, host, right);
        }
        foreach (int host in new[] { vulkan, d3d })
        foreach (string mode in new[] { "Grid-individual", "Grid-grouped", "FirHollow-smooth", "FirHollow-faceted" })
            Compare("three", host, $"{mode}-review-{size}", three, $"{mode}-{size}");
    }

    foreach (int host in new[] { vulkan, d3d })
        Compare("three", host, "FirHollow-no-shadow-review-1920x1080", three, "FirHollow-faceted-no-shadows-1920x1080");
    Common("backend", vulkan, d3d);
    Common("beforeAfter", vulkan, after);
    if (args.Length == 5)
    {
        Common("beforeFinal", vulkan, final);
        Common("afterFinal", after, final);
    }

    static string Forest(string mode) => $"FirHollow-{mode}-cinematic-1920x1080";
    for (int host = 0; host < args.Length; host++)
    {
        // Earlier sweeps predate some diagnostics. The final sweep can cover only selected modes.
        foreach (string mode in new[] { "half-ao", "no-ao", "no-msaa", "clusters", "occluders" })
            if (files[host].Contains(Forest("faceted")) && files[host].Contains(Forest(mode)))
                Compare(mode, host, Forest("faceted"), host, Forest(mode));
        if (files[host].Contains(Forest("redraw")) && files[host].Contains(Forest("reuse")))
            Compare("shadowCache", host, Forest("redraw"), host, Forest("reuse"));
    }
    Console.WriteLine(JsonSerializer.Serialize(pairs));
    return Task.CompletedTask;
});
