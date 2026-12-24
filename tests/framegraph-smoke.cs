// Exercise every frame graph stage on the desktop and in the browser with live attachment accounting.
// Usage: dotnet run tests/framegraph-smoke.cs
// CI geometry: Check render graph output, resizing and attachment release
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Light = 1, Alpha = 2, Post = 4, Hud = 8, All = Light | Alpha | Post | Hud;
// Toggle each attachment independently. Repeat a fully enabled frame, resize
// while everything is live, then shrink back to a single opaque pass.
(int W, int H, int Flags)[] cases =
[
    .. new[] { 0, Post, Alpha | Hud, Alpha | Post | Hud, All, All }.Select(f => (120, 80, f)),
    .. new[] { All, All ^ Post, All, All ^ Light, Alpha | Hud, Light, 0 }.Select(f => (192, 112, f)),
    (120, 80, 0),
];
string[] presets = ["review", "cinematic"];

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-framegraph-");
    var native = Path.Combine(scratch.Path, "native");
    RenderProbe.Build(native, "framegraph", web: false);
    var captures = presets.ToDictionary(q => q, q => Desktop(native, q));
    var browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(browser, "framegraph", web: true);
    var frames = cases.Select(c => new object[] { c.W, c.H, c.Flags, Points(c.W, c.H).Select(p => new[] { p.X, p.Y }).ToArray() }).ToArray();
    var results = await RenderProbe.WebGpu(browser, "framegraph", [.. presets.Select(q => (q, (object?)new { quality = q, frames }))]);
    foreach (var (quality, node) in results)
    {
        var web = node!.AsArray().Select(r => r!).ToArray();
        Verify(web, quality, native: false);
        for (var i = 0; i < web.Length; i++)
            foreach (var (a, b) in captures[quality][i]["pixels"]!.AsArray().Zip(web[i]["pixels"]!.AsArray()))
                Check.That(Enumerable.Range(0, 3).All(c => Math.Abs((int)a![c]! - (int)b![c]!) <= 3), (quality, i, a!.ToJsonString(), b!.ToJsonString()));
    }
});

static (int X, int Y)[] Points(int width, int height) =>
    [.. Enumerable.Range(0, 6).Select(i => ((2 * i + 1) * width / 12, height / 4)), (width / 12, 3 * height / 4)];

static void Pixels(JsonArray actual, int flags, string context)
{
    (int, int, int) blue = (0, 0, 255);
    var row = new[] { blue, blue, blue, blue, blue, (204, 102, 51), (255, 0, 255) };
    if ((flags & Alpha) != 0)
        (row[2], row[3]) = ((128, 0, 128), (64, 128, 64));
    if ((flags & Hud) != 0)
        row[4] = (255, 204, 51);
    Check.Equal(row.Length, actual.Count);
    for (var i = 0; i < row.Length; i++)
    {
        var pixel = actual[i]!.AsArray().Select(v => (int)v!).ToArray();
        var hud = i == 4 && (flags & Hud) != 0;
        // Emissive surfaces still receive the lit shader's shoulder and vignette.
        var tolerance = (flags & Light) != 0 && i != 5 && !hud ? 18 : 2;
        double[] scale = (flags & Post) != 0 && !hud ? [.25, .5, .75] : [1, 1, 1];
        int[] expected = [row[i].Item1, row[i].Item2, row[i].Item3];
        for (var c = 0; c < 3; c++)
            Check.That(Math.Abs(pixel[c] - expected[c] * scale[c]) <= tolerance * scale[c] + 1, (context, i, string.Join(",", pixel), string.Join(",", expected), scale[c]));
        // Both hosts capture the frame's actual RGBA.
        var alpha = i == 5 ? 64 : 255;
        Check.That(Math.Abs(pixel[3] - alpha) <= 1, (context, i, string.Join(",", pixel), alpha));
    }
}

void Breakdown(JsonNode result, string context, int flags, int index)
{
    // Each batch draws two instances of a quad, including one clipped offscreen.
    // Shadow draws reuse the opaque buffers. Post uses a generated fullscreen triangle.
    var passes = new (string Name, int Count, int Triangles)[]
    {
        ("shadow", (flags & Light) != 0 ? 2 : 0, (flags & Light) != 0 ? 8 : 0), ("opaque", 2, 8),
        ("transparent", (flags & Alpha) != 0 ? 3 : 0, (flags & Alpha) != 0 ? 12 : 0),
        ("postprocess", (flags & Post) != 0 ? 1 : 0, (flags & Post) != 0 ? 1 : 0),
        ("hud", (flags & Hud) != 0 ? 1 : 0, (flags & Hud) != 0 ? 4 : 0),
        // Views, the atmosphere, motion, occlusion and the accumulation layer are covered by
        // views-smoke, atmosphere-smoke, temporal-smoke, reflections-smoke,
        // accumulation-smoke and splats-smoke.
        ("depth", 0, 0), ("views", 0, 0), ("atmosphere", 0, 0), ("motion", 0, 0),
        ("occlusion", 0, 0), ("accumulate", 0, 0), ("resolve", 0, 0), ("splats", 0, 0),
    };
    var expectedPasses = new JsonObject();
    foreach (var (name, count, triangles) in passes)
        expectedPasses[name] = new JsonArray(count, triangles);
    Check.That(JsonNode.DeepEquals(result["passes"], expectedPasses), context);
    Check.That(result["stages"]!.AsArray().Select(s => ((string)s!).ToLowerInvariant())
        .SequenceEqual(passes.Where(p => p.Count > 0).Select(p => p.Name)), context);
    Check.That((int)result["draws"]! == passes.Sum(p => p.Count), context);
    Check.That((int)result["triangles"]! == passes.Sum(p => p.Triangles), context);
    var batches = passes.Where(p => p.Name is "opaque" or "transparent" or "hud").Sum(p => p.Count);
    var geometry = batches * (4 * 48 + 6 * 4 + 2 * 80);
    // Same flags reuse the same geometry even when the targets resize.
    var uploaded = index > 0 && cases[index - 1].Flags == flags ? 0 : geometry;
    if (index == 0)
        uploaded += 4; // Atlas.White uploaded once.
    Check.That((int)result["atlas"]! == 4 && (int)result["geometry"]! == geometry && (int)result["uploaded"]! == uploaded, context);
}

void Verify(JsonNode[] results, string quality, bool native)
{
    var previous = new HashSet<(string, int, int, int)>();
    var released = 0;
    Check.Equal(cases.Length, results.Length);
    for (var i = 0; i < cases.Length; i++)
    {
        var ((w, h, flags), result) = (cases[i], results[i]);
        var context = $"{(native ? "desktop" : "browser")} {quality} frame {i} ({w}, {h}, {flags}): {result.ToJsonString()}";
        Breakdown(result, context, flags, i);
        Pixels(result["pixels"]!.AsArray(), flags, context);
        var samples = (int)result["samples"]!;
        Check.That(samples == 1 || (quality == "cinematic" && samples > 1), context);
        // Name each live allocation by role, size and samples. A shadow map survives
        // viewport changes, while all window-sized storage must be replaced.
        var active = new HashSet<(string, int, int, int)>();
        if ((flags & Light) != 0)
        {
            var side = quality == "review" ? 1024 : 2048;
            active.Add(("shadow", side, side, 1));
        }
        // The browser runs the desktop renderer, so it holds the same targets.
        active.UnionWith([("color", w, h, 1), ("depth", w, h, 1)]);
        if ((flags & Light) != 0 && samples > 1)
            active.UnionWith([("msColor", w, h, samples), ("msDepth", w, h, samples)]);
        if ((flags & Post) != 0)
            active.Add(("world", w, h, 1));
        released += previous.Except(active).Count();
        Check.That((int)result["targets"]! == active.Count && (int)result["releases"]! == released, (context, string.Join(" ", active), released));
        Check.That((long)result["targetBytes"]! == active.Sum(a => 4L * a.Item2 * a.Item3 * a.Item4), (context, string.Join(" ", active)));
        previous = active;
    }
    Console.WriteLine($"{(native ? "desktop" : "browser")} {quality} {results.Max(r => (int)r["samples"]!)}x, {results.Length} frames, {released} releases");
}

JsonNode[] Desktop(string folder, string quality)
{
    var frames = RenderProbe.Lines(RenderProbe.NativeWindow(folder, TimeSpan.FromSeconds(90),
        [quality, .. cases.Select(c => $"{c.W},{c.H},{c.Flags}")]));
    Check.Equal(cases.Length, frames.Length);
    for (var i = 0; i < cases.Length; i++)
    {
        var (w, h, _) = cases[i];
        var image = Rgb.Load(Path.Combine(folder, $"{i}.png"));
        Check.That(image.Width == w && image.Height == h, (i, image.Width, image.Height, w, h));
        var pixels = new JsonArray();
        foreach (var (x, y) in Points(w, h))
        {
            var (r, g, b, a) = image.Pixel4(x, y);
            pixels.Add(new JsonArray((int)r, (int)g, (int)b, (int)a));
        }
        frames[i]["pixels"] = pixels;
    }
    Verify(frames, quality, native: true);
    return frames;
}
