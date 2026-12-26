// Draw German, Russian and Chinese text from TTF, OTF and WOFF2 fonts on the desktop (Vulkan) and in the
// browser (WebGPU), then compare the captures with each other and the ink of each line with a CPU rasterizer.
//
// The fixture draws over black. Each line's ink, the sum of its pixels' strongest channel, must match
// the coverage a CPU rasterizer gives the same glyphs at the same size, and the two hosts must agree
// pixel by pixel within the small differences of two GPU rasterizers. A second frame draws a settings
// screen of interface widgets with an open dropdown and the focus ring; the hosts must agree on it too.
// Usage: dotnet run tests/fonts-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Draw German, Russian and Chinese font text and an interface screen, match a CPU rasterizer and compare Vulkan with WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360;
string[] files = ["NotoSans-Regular.ttf", "NotoSans-Bold.otf", "NotoSans-CondensedBold.woff2", "NotoSansSC-Regular.otf"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "fonts-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-fonts-");
    var fonts = files.Select(f => Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Repo.Tests, "fixtures", "fonts", f)))).ToArray();
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "fonts", web: false);
    var request = new JsonObject { ["fonts"] = new JsonArray([.. fonts.Select(f => (JsonNode)f)]) };
    var report = RenderProbe.Lines(RenderProbe.NativeWithInput(native, TimeSpan.FromSeconds(120), request.ToJsonString()))[^1];
    Console.WriteLine($"native: {report["glyphs"]} glyphs on {report["pages"]} page(s), {report["uiTextures"]} interface textures");
    var vulkan = Rgb.Load(Path.Combine(native, "0.png"));
    Check.That(vulkan.SameAs(Rgb.Load(Path.Combine(native, "1.png"))), "a second native frame changed");
    Save(output, "vulkan", vulkan);
    Ink(vulkan, report, "vulkan");
    var vulkanUi = Rgb.Load(Path.Combine(native, "ui.png"));
    Check.That(vulkanUi.SameAs(Rgb.Load(Path.Combine(native, "ui-full.png"))), "cached widget layout changed pixels");
    Save(output, "vulkan-ui", vulkanUi);
    Widgets(vulkanUi, "vulkan");

    RenderProbe.Build(browser, "fonts", web: true);
    var result = (await RenderProbe.WebGpu(browser, "fonts", [("fonts", new { fonts })]))["fonts"]!;
    var webgpuUi = Rgb.FromPng(Convert.FromBase64String((string)result["ui"]!));
    var webgpu = RenderProbe.Frame(result, web: true, "", output, "webgpu");
    Save(output, "webgpu-ui", webgpuUi);
    Ink(webgpu, report, "webgpu");
    Widgets(webgpuUi, "webgpu");
    Compare(vulkan, webgpu, "text");
    Compare(vulkanUi, webgpuUi, "widgets");
});

static void Save(string? output, string name, Rgb image)
{
    if (output is not null) File.WriteAllBytes(Path.Combine(output, name + ".png"), image.Png());
}

static void Ink(Rgb image, JsonNode report, string host)
{
    Check.That(image.Width == Width && image.Height == Height, (host, image.Width, image.Height));
    foreach (var box in report["boxes"]!.AsArray())
    {
        int x = (int)box!["x"]!, y = (int)box["y"]!, w = (int)box["w"]!, h = (int)box["h"]!;
        double expected = (double)box["ink"]!, ink = 0;
        for (int py = y; py < Math.Min(Height, y + h); py++)
            for (int px = x; px < Math.Min(Width, x + w); px++)
            {
                var (r, g, b) = image.Pixel(px, py);
                ink += Math.Max(r, Math.Max(g, b)) / 255.0;
            }
        double ratio = ink / expected;
        int emboldened = (int)box["emboldened"]!;
        Console.WriteLine($"{host}: line at ({x}, {y}) {(int)box["lines"]!} line(s), {emboldened} emboldened, ink {ink:F0} of {expected:F0} ({ratio:P1})");
        // The CPU reference draws regular strokes, so a line with synthetic bold glyphs carries more ink.
        Check.That(ratio > .95 && ratio < (emboldened > 0 ? 1.25 : 1.05), (host, x, y, ink, expected));
    }
    // Text outside the clip box never draws: the row below it stays black left of the panels.
    for (int px = 260; px < 420; px++)
        for (int py = 292; py < 330; py++)
            Check.That(image.Pixel(px, py) == (0, 0, 0), (host, "clipped text leaked", px, py));
    // The clipped line still shows its start.
    Check.That(Enumerable.Range(16, 200).Any(px => image.Pixel(px, 306).R > 128), (host, "clipped text missing"));
    // The panel fills with its blue and keeps its rounded corner transparent.
    Check.That(image.Pixel(600, 320) is (> 15 and < 35, > 40 and < 60, > 105 and < 125), (host, "panel", image.Pixel(600, 320)));
    Check.That(image.Pixel(441, 281) == (0, 0, 0), (host, "corner", image.Pixel(441, 281)));
}

// The settings screen: its backdrop, the dialog panel, the focus ring's gold and light text all show.
static void Widgets(Rgb image, string host)
{
    Check.That(image.Width == Width && image.Height == Height, (host, image.Width, image.Height));
    int ring = 0, text = 0;
    for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var (r, g, b) = image.Pixel(x, y);
            if (r > 220 && g is > 170 and < 230 && b < 120) ring++;
            if (r > 200 && g > 200 && b > 200) text++;
        }
    Console.WriteLine($"{host}: widgets frame has {ring} focus ring pixels and {text} light text pixels");
    Check.That(ring > 100, (host, "focus ring", ring));
    Check.That(text > 1000, (host, "widget text", text));
    Check.That(image.Pixel(4, 4) is (< 20, < 25, < 35), (host, "backdrop", image.Pixel(4, 4)));
}

static void Compare(Rgb a, Rgb b, string frame)
{
    int different = 0, worst = 0;
    for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var (r1, g1, b1) = a.Pixel(x, y);
            var (r2, g2, b2) = b.Pixel(x, y);
            int d = Math.Max(Math.Abs(r1 - r2), Math.Max(Math.Abs(g1 - g2), Math.Abs(b1 - b2)));
            worst = Math.Max(worst, d);
            if (d > 24) different++;
        }
    Console.WriteLine($"{frame}: vulkan and webgpu: {different} pixels differ by more than 24 levels, the largest difference is {worst}");
    Check.That(different <= Width * Height / 2000, (different, worst));
}
