// Check streamed geometry and in-place vertex edits on SDL and in the browser, on the same WebGPU renderer.
// Usage: dotnet run tests/geometry-smoke.cs
// CI geometry: Check geometry eviction on both rendering backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-geometry-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "geometry", web: false);
    // The fixture checks buffers, bytes, uploads and staging after every frame and saves the colored ones.
    RenderProbe.Native(native, TimeSpan.FromSeconds(90));
    var images = Directory.GetFiles(native, "*.png");
    Check.Equal(15, images.Length);
    foreach (var path in images)
    {
        var parts = Path.GetFileNameWithoutExtension(path).Split('-');
        var png = Rgb.Load(path);
        var actual = new[] { 32, 96 }.Select(x => png.Pixel(x, 40)).Select(p => $"{p.R:x2}{p.G:x2}{p.B:x2}").ToArray();
        Check.That(actual.SequenceEqual([parts[1], parts[2]]), (Path.GetFileName(path), string.Join(", ", actual)));
    }
    // The order of the triangles may not change what they show.
    var scattered = Rgb.Load(Path.Combine(native, "scattered"));
    var lit = scattered.Pixel(32, 40);
    Check.That(lit.R > 60 && lit.G < 30, $"{lit}");
    Check.That(File.ReadAllBytes(Path.Combine(native, "scattered")).SequenceEqual(File.ReadAllBytes(Path.Combine(native, "ordered"))));
    Console.WriteLine("Passed SDL geometry streaming and vertex updates");
    RenderProbe.Build(browser, "geometry", web: true);
    var checkedFrames = (await RenderProbe.WebGpu(browser, "geometry", [("stream", null)]))["stream"]!.AsArray();
    Check.Equal(15, checkedFrames.Count);
    Console.WriteLine($"Passed web geometry streaming and vertex updates, {checkedFrames.Count} frames checked by pixel");
});
