// Check HDR exposure, tone mapping, grading and attachment formats on the desktop and in the browser.
// Usage: dotnet run tests/hdr-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Check HDR exposure, tone mapping, display conversion and the HUD
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Include both sides of the sRGB decode knee (10,11) and the output transfer
// knee after tone mapping. A white display clips all four panes in legacy mode.
const int Width = 320, Height = 192;
const double Sun = 1.25;
byte[] ramp = [0, 1, 5, 8, 9, 10, 11, 12, 15, 24, 32, 46, 51, 64, 96, 128, 160, 192, 224, 255];
double[] tint = [.37, .71, .92], pane = [3.1, 2.5, 1.8];
(string Layer, int[] Bounds, double[] Color)[] quads =
[
    Quad([0, 0, Width, 24], [1, 1, 1], "ramp"),
    Quad([0, 24, Width, 174], [.031, .019, .013]),
    Quad([0, 174, Width, 188], [.014, .009, .008]),
    Quad([44, 40, 276, 157], [.008, .006, .004]),
    Quad([40, 157, 280, 161], [.071, .045, .022]),
    Quad([51, 47, 157, 96], [1.1, 1.3, 1.6]),
    Quad([163, 47, 269, 96], [1.9, 2.4, 2.8]),
    Quad([51, 102, 157, 150], [6.9, 6.5, 5.6]),
    Quad([163, 102, 269, 150], pane),
    Quad([163, 132, 269, 150], [.05, .29, .72], "glass", .5),
    Quad([8, 32, 70, 44], [.03, .12, .14], "hud"),
    Quad([11, 35, 53, 41], [.22, .91, .76], "hud"),
    Quad([55, 35, 67, 41], [1, .66, .17], "hud"),
    Quad([151, 98, 169, 100], [1, .79, .26], "hud"),
    Quad([159, 90, 161, 108], [1, .79, .26], "hud"),
];
(string Name, double? Stops, bool Grade)[] shots =
[
    ("legacy", null, false), ("low", -2, false), ("high", 1.25, false), ("grade", -2, true),
    ("zero", 0, false), ("legacy-grade", null, true), ("off", null, false), ("restored", -2, false),
];
var study = new JsonObject
{
    ["Width"] = Width,
    ["Height"] = Height,
    ["Ramp"] = Convert.ToBase64String(ramp),
    ["Sun"] = Sun,
    ["Tint"] = new JsonArray([.. tint.Select(v => (JsonNode)v)]),
    ["Quads"] = new JsonArray([.. quads.Select(q => (JsonNode)new JsonObject
    {
        ["Layer"] = q.Layer,
        ["Bounds"] = new JsonArray([.. q.Bounds.Select(v => (JsonNode)v)]),
        ["Color"] = new JsonArray([.. q.Color.Select(v => (JsonNode)v)]),
    })]),
    ["Shots"] = new JsonArray([.. shots.Select(s => (JsonNode)new JsonObject { ["Stops"] = s.Stops, ["Grade"] = s.Grade })]),
};

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "hdr-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-hdr-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "hdr", web: false);
    var requests = new List<(string Key, object? Args)>();
    var qualities = new Dictionary<string, string>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), study.ToJsonString(), quality));
        Verify(lines, "sdl-" + quality, quality, output, native);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = study.DeepClone() }));
        qualities["web-" + quality] = quality;
    }
    RenderProbe.Build(browser, "hdr", web: true);
    foreach (var (name, frames) in await RenderProbe.WebGpu(browser, "hdr", requests))
        Verify([.. frames!.AsArray().Select(f => f!)], name, qualities[name], output, null);
});

static (string, int[], double[]) Quad(int[] bounds, double[] rgb, string layer = "room", double alpha = 1) =>
    (layer, bounds, [.. rgb, alpha]);

static double Decode(int value)
{
    var x = value / 255.0;
    return x <= .04045 ? x / 12.92 : Math.Pow((x + .055) / 1.055, 2.4);
}

static double Encode(double x)
{
    x = Math.Clamp(x, 0, 1);
    return x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055;
}

// An RGBA reference image, as Rgb with an alpha channel.
Rgb Reference(double? stops, bool grade)
{
    // RGB arithmetic remains double precision until the final byte conversion.
    int Component(int index, double radiance, double alpha)
    {
        var t = grade ? tint[index] : 1;
        double front = Sun * radiance, back = Sun * pane[index];
        if (stops is null)
            // The original RGBA8 path blends and tints already-encoded RGB.
            return (int)Math.Round(255 * t * (alpha * Encode(front) + (1 - alpha) * Encode(back)));
        // The transparent strip overlays the lower right pane. Its source and
        // destination must blend in scene-linear space before exposure.
        var x = Math.Max(0, alpha * front + (1 - alpha) * back) * Math.Pow(2, stops.Value);
        var curve = (2.51 * x * x + .03 * x) / (2.43 * x * x + .59 * x + .14);
        return (int)Math.Round(255 * Encode(t * Math.Min(1, curve)));
    }
    int[] Pixel(double[] color, double alpha = 1) =>
        [Component(0, color[0], alpha), Component(1, color[1], alpha), Component(2, color[2], alpha), 255];

    var rgb = new byte[Width * Height * 3];
    var alphaChannel = new byte[Width * Height];
    Array.Fill(alphaChannel, (byte)96);
    void Paste(int[] color, int left, int top, int right, int bottom)
    {
        for (var y = top; y < bottom; y++)
            for (var x = left; x < right; x++)
            {
                var p = y * Width + x;
                (rgb[p * 3], rgb[p * 3 + 1], rgb[p * 3 + 2], alphaChannel[p]) = ((byte)color[0], (byte)color[1], (byte)color[2], (byte)color[3]);
            }
    }
    foreach (var (layer, bounds, color) in quads)
    {
        if (layer == "ramp")
        {
            var dx = Width / ramp.Length;
            for (var i = 0; i < ramp.Length; i++)
            {
                var v = Decode(ramp[i]);
                Paste(Pixel([v, v, v]), i * dx, 0, (i + 1) * dx, 24);
            }
        }
        else
        {
            var value = layer == "hud" ? [.. color.Select(v => (int)Math.Round(v * 255))] : Pixel(color[..3], color[3]);
            Paste(value, bounds[0], bounds[1], bounds[2], bounds[3]);
        }
    }
    return new Rgb(Width, Height, rgb, alphaChannel);
}

static void Targets(JsonNode data, string label, string quality, string status, bool post)
{
    var (active, ms) = (status == "active", (int)data["samples"]!);
    Check.That((string?)data["status"] == status && (string?)data["format"] == (active ? "rgba16f" : "rgba8"), (label, data.ToJsonString()));
    Check.That((bool)data["post"]! == post, (label, data.ToJsonString()));
    Check.That(data["reason"] is null, (label, data.ToJsonString()));
    Check.That(ms >= 1 && (ms == 1 || quality == "cinematic"), (label, data.ToJsonString()));
    // Color and depth are separate. An MSAA path also retains one single-sample
    // texture for the resolve.
    var color = active ? 8 : 4;
    var count = 2 + (post ? 1 : 0) + (ms > 1 ? 2 : 0);
    var perPixel = 8 + (post ? color : 0) + (ms > 1 ? (color + 4) * ms : 0);
    var shadow = quality == "review" ? 1024L : 2048L;
    var total = (long)Width * Height * perPixel + 4 * shadow * shadow;
    Check.That((int)data["count"]! == count + 1 && (long)data["bytes"]! == total, (label, data.ToJsonString(), total));
}

void Verify(JsonNode[] frames, string name, string quality, string? output, string? native)
{
    var errors = new List<int>();
    var samples = new SortedSet<int>();
    var previous = new Dictionary<string, byte[]>();
    Check.Equal(shots.Length, frames.Length);
    for (var i = 0; i < shots.Length; i++)
    {
        var (data, (shot, stops, grade)) = (frames[i], shots[i]);
        var label = $"{name}-{shot}";
        var status = stops is null ? "off" : "active";
        // The browser runs the desktop renderer, so its targets match the desktop's.
        var actual = RenderProbe.Frame(data, native is null, native is null ? "" : Path.Combine(native, $"{i}.png"), output, label);
        Targets(data, label, quality, status, stops is not null || grade);
        if (native is null)
        {
            // No stale half-float target survives a switch back to RGBA8.
            var floats = (int)data["floats"]!;
            Check.That(floats > 0 == (status == "active"), (label, floats, data.ToJsonString()));
            data.AsObject().Remove("floats");
        }
        if (status == "active")
            samples.Add((int)data["samples"]!);
        var expected = Reference(stops, grade);
        Check.That(actual.Width == Width && actual.Height == Height, (label, actual.Width, actual.Height));
        if (output is not null && name == "sdl-review")
            File.WriteAllBytes(Path.Combine(output, $"reference-{shot}.png"), Png(expected));
        // The browser canvas is opaque. Native PNGs also probe alpha in
        // the uncovered four-pixel strip at the foot of the room.
        var withAlpha = native is not null;
        byte[] Bytes(Rgb image) => withAlpha ? [.. image.Pixels, .. image.Alpha ?? Enumerable.Repeat((byte)255, image.Width * image.Height)] : image.Pixels;
        // Require bit-for-bit stability across exposure and profile changes.
        var hud = Bytes(actual.Crop(8, 32, 70, 44));
        Check.That(hud.SequenceEqual(previous.TryAdd("hud", hud) ? hud : previous["hud"]), label);
        if (shot is "legacy" or "low")
            previous[shot] = Bytes(actual);
        else if (shot is "off" or "restored")
            Check.That(Bytes(actual).SequenceEqual(previous[shot == "off" ? "legacy" : "low"]), label);
        var worst = 0;
        (int X, int Y) at = default;
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
            {
                var (e, a) = (expected.Pixel4(x, y), actual.Pixel4(x, y));
                var d = Math.Max(Math.Max(Math.Abs(e.R - a.R), Math.Abs(e.G - a.G)), Math.Max(Math.Abs(e.B - a.B), withAlpha ? Math.Abs(e.A - a.A) : 0));
                if (d > worst)
                    (worst, at) = (d, (x, y));
            }
        Check.That(worst <= 2, (label, at, expected.Pixel4(at.X, at.Y), actual.Pixel4(at.X, at.Y)));
        errors.Add(worst);
    }
    // This probe targets the Linux software drivers used in CI. Require a real
    // multisample HDR resolve in the cinematic run, alongside single sampling.
    if (quality == "cinematic")
        Check.That(samples.Min > 1, (name, string.Join(",", samples)));
    Console.WriteLine($"{name}: {frames.Length} frames, HDR samples [{string.Join(", ", samples)}], max error {errors.Max()}/255");
}

static byte[] Png(Rgb image)
{
    var rgba = new byte[image.Width * image.Height * 4];
    for (var p = 0; p < image.Width * image.Height; p++)
        (rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2], rgba[p * 4 + 3]) = (image.Pixels[p * 3], image.Pixels[p * 3 + 1], image.Pixels[p * 3 + 2], image.Alpha?[p] ?? 255);
    return Mantis.TestSupport.PngWriter.Encode(image.Width, image.Height, rgba);
}
