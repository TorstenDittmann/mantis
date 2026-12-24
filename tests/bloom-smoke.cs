// Check HDR bloom against a CPU reference of the same filter chain on SDL and WebGPU.
// Usage: dotnet run tests/bloom-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Compare HDR bloom with a filter-chain reference on Vulkan and in the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// A dark room with a red lamp strip and a green LED above the threshold, a dim panel below the
// soft knee and a white panel inside it. Bounds are pixels from the top left.
const int Width = 256, Height = 144;
(int[] Bounds, double[] Radiance)[] quads =
[
    ([0, 0, Width, Height], [.02, .018, .025]),
    ([24, 30, 150, 34], [6, 1.2, .4]),
    ([200, 40, 204, 44], [.3, 5, .8]),
    ([24, 90, 90, 120], [.4, .4, .4]),
    ([150, 90, 230, 120], [.9, .9, .9]),
];
var standard = new Glow(1, .8, .7, .5);
(string Name, int Stops, Glow? Glow, int Block)[] shots =
[
    ("off", 0, null, 1),
    ("default", 0, standard, 1),
    ("silent", 0, standard with { Intensity = 0 }, 1),
    ("dark", -2, standard, 1),
    ("wide", 0, new Glow(.5, 1.5, 1, 0), 1),
    ("blocks", 0, standard, 4),
    ("again", 0, null, 1),
];
var study = new JsonObject
{
    ["Width"] = Width,
    ["Height"] = Height,
    ["Quads"] = new JsonArray([.. quads.Select(q => new JsonObject
    {
        ["Bounds"] = new JsonArray([.. q.Bounds.Select(b => JsonValue.Create(b))]),
        ["Radiance"] = new JsonArray([.. q.Radiance.Select(r => JsonValue.Create(r))]),
    })]),
    ["Shots"] = new JsonArray([.. shots.Select(s => new JsonObject
    {
        ["Stops"] = s.Stops,
        ["Bloom"] = s.Glow is { } g ? new JsonObject
        {
            ["Threshold"] = g.Threshold, ["Intensity"] = g.Intensity, ["Scatter"] = g.Scatter, ["Softness"] = g.Softness,
        } : null,
        ["PixelSize"] = s.Block,
    })]),
};

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "bloom-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-bloom-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "bloom", web: false);
    var requests = new List<(string, object?)>();
    foreach (var quality in new[] { "review", "cinematic" })
    {
        var lines = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(90), study.ToJsonString(), quality));
        Verify(lines, "sdl-" + quality, output, native);
        requests.Add(("web-" + quality, new JsonObject { ["quality"] = quality, ["study"] = study.DeepClone() }));
    }
    RenderProbe.Build(browser, "bloom", web: true);
    foreach (var (name, frames) in await RenderProbe.WebGpu(browser, "bloom", requests))
        Verify([.. frames!.AsArray().Select(f => f!)], name, output, null);
});

static int Levels(int width, int height)
{
    var n = 1;
    while (n < 7 && Math.Min(width >> (n + 1), height >> (n + 1)) >= 2)
        n++;
    return n;
}

Image World()
{
    var image = new Image(Width, Height);
    foreach (var (bounds, radiance) in quads)
        for (var y = bounds[1]; y < bounds[3]; y++)
            for (var x = bounds[0]; x < bounds[2]; x++)
                for (var c = 0; c < 3; c++)
                    image[x, y, c] = radiance[c];
    return image;
}

// A 13-tap filtered halving.
static Image Downsample(Image source, int w, int h) => Image.Filter(source, w, h, tap =>
{
    var inner = tap(-1, -1) + tap(1, -1) + tap(-1, 1) + tap(1, 1);
    var corners = tap(-2, -2) + tap(2, -2) + tap(-2, 2) + tap(2, 2);
    var edges = tap(0, -2) + tap(-2, 0) + tap(2, 0) + tap(0, 2);
    return tap(0, 0) * .125 + inner * .125 + corners * .03125 + edges * .0625;
});

// A 3x3 tent upsample.
static Image Upsample(Image source, int w, int h) => Image.Filter(source, w, h, tap =>
{
    var total = tap(0, 0) * 4 + (tap(1, 0) + tap(-1, 0) + tap(0, 1) + tap(0, -1)) * 2;
    total += tap(1, 1) + tap(-1, -1) + tap(1, -1) + tap(-1, 1);
    return total / 16;
});

static Image Bloom(Image radiance, double exposure, Glow glow)
{
    double threshold = glow.Threshold, knee = glow.Threshold * glow.Softness;
    var sizes = Enumerable.Range(0, Levels(Width, Height)).Select(i => (W: Math.Max(1, Width >> (i + 1)), H: Math.Max(1, Height >> (i + 1)))).ToArray();
    var first = Downsample(radiance, sizes[0].W, sizes[0].H);
    for (var p = 0; p < first.Width * first.Height; p++)
    {
        var rgb = Enumerable.Range(0, 3).Select(c => Math.Min(Math.Max(first.Data[p * 3 + c], 0) * exposure, 256)).ToArray();
        var brightness = rgb.Max();
        var soft = Math.Clamp(brightness - threshold + knee, 0, 2 * knee);
        soft = soft * soft / (4 * knee + 1e-5);
        var scale = Math.Max(soft, brightness - threshold) / Math.Max(brightness, 1e-5);
        for (var c = 0; c < 3; c++)
            first.Data[p * 3 + c] = rgb[c] * scale;
    }
    var down = new List<Image> { first };
    foreach (var (w, h) in sizes[1..])
        down.Add(Downsample(down[^1], w, h));
    var scatter = .05 + .9 * glow.Scatter;
    var result = down[^1];
    for (var i = down.Count - 2; i >= 0; i--)
    {
        var up = Upsample(result, sizes[i].W, sizes[i].H);
        result = new Image(up.Width, up.Height);
        for (var k = 0; k < up.Data.Length; k++)
            result.Data[k] = down[i].Data[k] * (1 - scatter) + up.Data[k] * scatter;
    }
    return result;
}

static double Encode(double x)
{
    x = Math.Clamp(x, 0, 1);
    return x <= .0031308 ? 12.92 * x : 1.055 * Math.Pow(x, 1 / 2.4) - .055;
}

Image Reference(int stops, Glow? glow, int block)
{
    var exposure = Math.Pow(2, stops);
    var radiance = World();
    var x = new Image(Width, Height);
    for (var k = 0; k < x.Data.Length; k++)
        x.Data[k] = radiance.Data[k] * exposure;
    if (glow is { Intensity: > 0 })
    {
        var glowing = Image.Filter(Bloom(radiance, exposure, glow), Width, Height, tap => tap(0, 0));
        for (var k = 0; k < x.Data.Length; k++)
            x.Data[k] += glowing.Data[k] * glow.Intensity;
    }
    var image = new Image(Width, Height);
    for (var k = 0; k < x.Data.Length; k++)
    {
        var v = x.Data[k];
        var mapped = Math.Clamp(v * (2.51 * v + .03) / (v * (2.43 * v + .59) + .14), 0, 1);
        image.Data[k] = Math.Round(255 * Encode(mapped));
    }
    if (block <= 1)
        return image;
    // Each block repeats the pixel at its center, glow included.
    var blocks = new Image(Width, Height);
    for (var py = 0; py < Height; py++)
        for (var px = 0; px < Width; px++)
            for (var c = 0; c < 3; c++)
                blocks[px, py, c] = image[Math.Min(px / block * block + block / 2, Width - 1), Math.Min(py / block * block + block / 2, Height - 1), c];
    return blocks;
}

void Verify(JsonNode[] frames, string name, string? output, string? native)
{
    var worst = new List<double>();
    var images = new Dictionary<string, Image>();
    int? count = null;
    Check.Equal(shots.Length, frames.Length);
    for (var i = 0; i < shots.Length; i++)
    {
        var (data, (shot, stops, glow, block)) = (frames[i], shots[i]);
        var label = $"{name}-{shot}";
        var actual = Image.From(RenderProbe.Frame(data, native is null, native is null ? "" : Path.Combine(native, $"{i}.png"), output, label));
        var expected = Reference(stops, glow, block);
        if (output is not null && name.StartsWith("sdl-review"))
        {
            var rgba = new byte[Width * Height * 4];
            for (var p = 0; p < Width * Height; p++)
            {
                for (var c = 0; c < 3; c++)
                    rgba[p * 4 + c] = (byte)expected.Data[p * 3 + c];
                rgba[p * 4 + 3] = 255;
            }
            File.WriteAllBytes(Path.Combine(output, $"reference-{shot}.png"), PngWriter.Encode(Width, Height, rgba));
        }
        var (error, at) = (0.0, 0);
        for (var k = 0; k < actual.Data.Length; k++)
            if (Math.Abs(actual.Data[k] - expected.Data[k]) is var e && e > error)
                (error, at) = (e, k);
        var pixel = at / 3;
        Check.That(error <= 3, (label, (pixel % Width, pixel / Width),
            string.Join(",", expected.Data[(pixel * 3)..(pixel * 3 + 3)]), string.Join(",", actual.Data[(pixel * 3)..(pixel * 3 + 3)])));
        worst.Add(error);
        images[shot] = actual;
        Check.That((string?)data["status"] == "active", (label, data.ToJsonString()));
        var expectedLevels = glow is null ? 0 : Levels(Width, Height);
        Check.That((int)data["levels"]! == expectedLevels, (label, data.ToJsonString()));
        // The chain adds a halving and an upsample target per level, less one upsample.
        var targets = (int)data["count"]!;
        if (glow is null)
        {
            count ??= targets;
            Check.That(targets == count, (label, data.ToJsonString()));
        }
        else
            Check.That(targets == count + 2 * expectedLevels - 1, (label, data.ToJsonString(), count));
    }
    // Glow must reach past the strip and the LED, fade with distance and not light the dim panel.
    var (on, off) = (images["default"], images["off"]);
    Check.That(on[80, 40, 0] - off[80, 40, 0] >= 20, (name, on[80, 40, 0], off[80, 40, 0]));
    Check.That(on[210, 42, 1] - off[210, 42, 1] >= 10, (name, on[210, 42, 1], off[210, 42, 1]));
    var dim = Enumerable.Range(0, 3).Select(c => on[50, 105, c] - off[50, 105, c]).ToArray();
    Check.That(dim.Max(Math.Abs) <= 2, (name, string.Join(",", dim)));
    var corner = Enumerable.Range(0, 3).Select(c => on[4, 140, c] - off[4, 140, c]).Max();
    Check.That(0 <= corner && corner <= 12, (name, corner));
    Check.That(images["silent"].Data.SequenceEqual(off.Data), name);
    Check.That(images["again"].Data.SequenceEqual(off.Data), name);
    Console.WriteLine($"{name}: {frames.Length} frames, max error {worst.Max():0}/255");
}

record Glow(double Threshold, double Intensity, double Scatter, double Softness);

/// <summary>A linear RGB image of doubles, row by row.</summary>
sealed class Image(int width, int height)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public double[] Data { get; } = new double[width * height * 3];

    public double this[int x, int y, int c]
    {
        get => Data[(y * Width + x) * 3 + c];
        set => Data[(y * Width + x) * 3 + c] = value;
    }

    public static Image From(Rgb rgb)
    {
        var image = new Image(rgb.Width, rgb.Height);
        for (var k = 0; k < image.Data.Length; k++)
            image.Data[k] = rgb.Pixels[k];
        return image;
    }

    /// <summary>Bilinear, clamped to the edge, with texel centers at (i + .5) / size.</summary>
    public Vector Sample(double u, double v)
    {
        double x = u * Width - .5, y = v * Height - .5;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        Vector At(int i, int j)
        {
            var p = (Math.Clamp(j, 0, Height - 1) * Width + Math.Clamp(i, 0, Width - 1)) * 3;
            return new(Data[p], Data[p + 1], Data[p + 2]);
        }
        return (At(x0, y0) * (1 - fx) + At(x0 + 1, y0) * fx) * (1 - fy)
            + (At(x0, y0 + 1) * (1 - fx) + At(x0 + 1, y0 + 1) * fx) * fy;
    }

    /// <summary>
    /// A w x h image whose pixels combine taps of the source, each offset by whole source texels from the
    /// destination pixel's center.
    /// </summary>
    public static Image Filter(Image source, int w, int h, Func<Func<int, int, Vector>, Vector> filter)
    {
        var result = new Image(w, h);
        for (var j = 0; j < h; j++)
            for (var i = 0; i < w; i++)
            {
                double u = (i + .5) / w, v = (j + .5) / h;
                var color = filter((dx, dy) => source.Sample(u + (double)dx / source.Width, v + (double)dy / source.Height));
                (result[i, j, 0], result[i, j, 1], result[i, j, 2]) = (color.R, color.G, color.B);
            }
        return result;
    }
}

readonly record struct Vector(double R, double G, double B)
{
    public static Vector operator +(Vector a, Vector b) => new(a.R + b.R, a.G + b.G, a.B + b.B);
    public static Vector operator *(Vector a, double s) => new(a.R * s, a.G * s, a.B * s);
    public static Vector operator /(Vector a, double s) => new(a.R / s, a.G / s, a.B / s);
}
