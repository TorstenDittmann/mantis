// Draw a level of tiles, shapes and a lamp with Canvas2D into windows of many sizes, on the desktop (Vulkan) and in
// the browser (WebGPU), and compare every pixel with one worked out from the level alone. A gap between two tiles, a
// tile of another size or a blurred texel fails.
// Usage: dotnet run tests/canvas-smoke.cs -- [--out NEW_DIRECTORY]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "canvas-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-canvas-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    var cases = new List<Case>();
    // Every width and height from one to the next multiple of a small view, at steps that share no factor with the tiles.
    for (int i = 0; i < 24; i++) cases.Add(new(320 + i * 37, 180 + i * 23, 350.4f + i * 3.7f, 220.3f + i * 1.3f, i % 4 == 1, i % 4 == 2, i % 4 == 3, false));
    cases.Add(new(1280, 720, 340, 220, false, false, false, true));
    cases.Add(new(967, 541, 340.6f, 220.2f, false, true, false, true));
    int[] web = [0, 5, 10, 15, 24];

    RenderProbe.Build(native, "canvas", web: false);
    // The engine is built by now, so the browser build can run beside the desktop frames.
    var building = Task.Run(() => RenderProbe.Build(browser, "canvas", web: true));
    File.WriteAllText(Path.Combine(native, "cases.json"), JsonSerializer.Serialize(cases, JsonSerializerOptions.Default));
    RenderProbe.Native(native, TimeSpan.FromSeconds(180), "cases.json");
    var references = cases.Select((c, i) => new Rgb(c.Width, c.Height, File.ReadAllBytes(Path.Combine(native, $"{i}.rgb")))).ToArray();
    for (int i = 0; i < cases.Count; i++)
    {
        var png = File.ReadAllBytes(Path.Combine(native, $"{i}.png"));
        if (output is not null)
        {
            File.WriteAllBytes(Path.Combine(output, $"{i}-vulkan.png"), png);
            File.WriteAllBytes(Path.Combine(output, $"{i}-reference.png"), references[i].Png());
        }
        Compare(Rgb.FromPng(png), references[i], cases[i], $"vulkan {i}");
    }
    await building;
    var frames = await RenderProbe.WebGpu(browser, "canvas", web.Select(i => (i.ToString(), (object?)cases[i])));
    foreach (int i in web) Compare(RenderProbe.Frame(frames[i.ToString()]!, true, "", output, $"{i}-webgpu"), references[i], cases[i], $"webgpu {i}");
});

static void Compare(Rgb image, Rgb reference, Case c, string name)
{
    Check.That(image.Width == reference.Width && image.Height == reference.Height, (name, image.Width, image.Height));
    int wrong = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
        {
            var (r, g, b) = image.Pixel(x, y);
            var (r2, g2, b2) = reference.Pixel(x, y);
            // Soft sampling mixes the red and green of neighbor texels. Blue tells the tile and the background apart.
            bool same = c.Smooth ? Math.Abs(b - b2) <= 2 && (b2 != 255 || r == 255) : c.Lit ? Near(r, r2, 6) && Near(g, g2, 6) && Near(b, b2, 6) : Near(r, r2, 1) && Near(g, g2, 1) && Near(b, b2, 1);
            if (same) continue;
            if (wrong++ < 3) Console.WriteLine($"{name}: ({x}, {y}) is {(r, g, b)}, expected {(r2, g2, b2)}");
        }
    Console.WriteLine($"{name}: {c}, {wrong} pixels differ");
    // The reference walks to the lamp in short steps, so pixels right at the edge of a shadow may fall on its other side.
    Check.That(wrong <= (c.Lit ? image.Width * image.Height / 100 : 0), (name, wrong));
}

static bool Near(int a, int b, int by) => Math.Abs(a - b) <= by;

internal readonly record struct Case(int Width, int Height, float X, float Y, bool Bars, bool Fine, bool Smooth, bool Lit);
