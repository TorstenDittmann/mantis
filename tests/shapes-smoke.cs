// Draw interface lines, routes, arcs, rings and polygons at one and two pixels per unit on the desktop
// (Vulkan) and in the browser (WebGPU), and compare every pixel with a reference that samples the exact
// outlines 144 times per pixel.
// Usage: dotnet run tests/shapes-smoke.cs -- [--out NEW_DIRECTORY]
// CI post: Compare interface lines, routes, arcs, rings and polygons with an exact reference at 1x and 2x on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "shapes-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-shapes-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "shapes", web: false);
    // The engine is built by now, so the browser build can run beside the desktop frames.
    var web = Task.Run(() => RenderProbe.Build(browser, "shapes", web: true));
    var report = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120)))[^1];
    // Every shape shares one draw. The last fill needs the basic program.
    Check.That((int)report["batches"]! == 2, report.ToJsonString());
    int[] scales = [1, 2];
    var references = scales.ToDictionary(s => s, s => new Rgb(320 * s, 180 * s, File.ReadAllBytes(Path.Combine(native, $"{s}.rgb"))));
    foreach (int scale in scales)
    {
        if (output is not null) File.WriteAllBytes(Path.Combine(output, $"reference-{scale}x.png"), references[scale].Png());
        Compare(RenderProbe.Frame(report, false, Path.Combine(native, $"{scale}.png"), output, $"vulkan-{scale}x"), references[scale], $"vulkan {scale}x");
    }
    await web;
    var frames = await RenderProbe.WebGpu(browser, "shapes", scales.Select(s => (s.ToString(), (object?)new { scale = s })));
    foreach (int scale in scales)
        Compare(RenderProbe.Frame(frames[scale.ToString()]!, true, "", output, $"webgpu-{scale}x"), references[scale], $"webgpu {scale}x");
});

static void Compare(Rgb image, Rgb reference, string name)
{
    Check.That(image.Width == reference.Width && image.Height == reference.Height, (name, image.Width, image.Height));
    int worst = 0, off = 0, far = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
        {
            var (r, g, b) = image.Pixel(x, y);
            var (r2, g2, b2) = reference.Pixel(x, y);
            int d = Math.Max(Math.Abs(r - r2), Math.Max(Math.Abs(g - g2), Math.Abs(b - b2)));
            worst = Math.Max(worst, d);
            if (d > 32) off++;
            if (d <= 64) continue;
            far++;
            Console.WriteLine($"{name}: ({x}, {y}) is {(r, g, b)}, expected {(r2, g2, b2)}");
        }
    Console.WriteLine($"{name}: {off} pixels differ from the reference by more than 32 levels, {far} by more than 64, the largest difference is {worst}");
    // Sharp corners, line ends and curves tighter than a pixel are approximations. A gap, a doubled join or a
    // hard edge would fail many more pixels.
    Check.That(off <= image.Width * image.Height / 500 && far <= 12, (name, off, far, worst));
}
