// Change rectangles of an interface image, the scene atlas, a mapped material and a cutout with a cached
// shadow on the desktop (Vulkan) and in the browser (WebGPU). Every frame must equal, bit for bit, one drawn
// from new images with the same pixels, and the upload must stay close to the changed area.
// Material images that gave up their pixels must draw the same, free them, and return from their reload function.
// Usage: dotnet run tests/images-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Change parts of interface, material, atlas and cutout images and match full uploads on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Steps = 7;
return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "images-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-images-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "images", web: false);
    // The engine is built by now, so the browser build can run beside the desktop frames.
    var web = Task.Run(() => RenderProbe.Build(browser, "images", web: true));
    var report = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(120)));
    // Bytes of the changed rectangles: three images of one picture, or the leaf alone.
    int[] changed = [0, 63 * 4 * 3, (25 + 9 + 1 + 602 + 900) * 4 * 3, 40 * 12 * 4 * 3, 480 * 4, 0, 0];
    for (int step = 0; step < Steps; step++)
    {
        int uploaded = (int)report[step]["uploaded"]!, still = (int)report[step]["still"]!, whole = (int)report[step]["whole"]!;
        Console.WriteLine($"step {step}: {uploaded} bytes uploaded for {changed[step]} changed, {whole} for new images");
        Check.That(still == 0, (step, "a still frame uploaded", still));
        if (step == 0) continue;
        int reloads = (int)report[step]["reloads"]!, alive = (int)report[step]["alive"]!;
        Check.That(reloads == (step == 6 ? 2 : 0) && alive == 0, (step, "dropped images", reloads, alive));
        if (step >= 5) continue;
        // Step 3 changes more places than the history keeps apart, so some rectangles join.
        int limit = step == 3 ? whole / 10 : changed[step] + 1024;
        Check.That(uploaded >= changed[step] * 9 / 10 && uploaded <= limit, (step, uploaded, limit));
    }
    await web;
    Compare("vulkan", output, (step, kind) => File.ReadAllBytes(Path.Combine(native, $"{kind}-{step}.png")));
    var frames = (await RenderProbe.WebGpu(browser, "images", [("images", new { steps = Steps })]))["images"]!["frames"]!.AsArray();
    Compare("webgpu", output, (step, kind) => Convert.FromBase64String((string)frames[step]![kind]!));
});

static void Compare(string host, string? output, Func<int, string, byte[]> read)
{
    Rgb? before = null;
    for (int step = 0; step < Steps; step++)
    {
        byte[] kept = read(step, "kept"), copy = read(step, "copy");
        if (output is not null)
        {
            File.WriteAllBytes(Path.Combine(output, $"{host}-{step}-kept.png"), kept);
            File.WriteAllBytes(Path.Combine(output, $"{host}-{step}-copy.png"), copy);
        }
        var image = Rgb.FromPng(kept);
        int different = image.CountPixelsDifferingBy(Rgb.FromPng(copy), 1);
        int moved = before is null ? 0 : image.CountPixelsDifferingBy(before, 1);
        Console.WriteLine($"{host} step {step}: {moved} pixels changed, {different} differ from new images");
        Check.That(image.SameAs(Rgb.FromPng(copy)), (host, step, different));
        Check.That(before is null || (step < 5 ? moved > 20 : moved == 0), (host, step, "changed pixels", moved));
        // Each consumer of the picture changes by itself: mapped levels, interface image and scene atlas.
        if (before is not null && step < 4)
            foreach (var (part, x, y, right, bottom) in new[] { ("material", 0, 0, 312, 185), ("interface", 206, 220, 359, 312), ("atlas", 0, 236, 202, 360) })
                Check.That(image.Crop(x, y, right, bottom).CountPixelsDifferingBy(before.Crop(x, y, right, bottom), 8) > 5, (host, step, part));
        before = image;
    }
}
