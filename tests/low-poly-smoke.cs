// CI geometry: Compare flat shading and instanced draws on Vulkan and browser WebGPU
// Usage: dotnet run tests/low-poly-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-facets-");
    var project = GameProject.Create(Path.Combine(scratch.Path, "Facets"));
    File.Copy(Path.Combine(Repo.Tests, "low-poly-game.cs"), Path.Combine(project.Folder, "Game.cs"), true);
    int[] ticks = [30, 60];
    object[] size = ["--width", 640, "--height", 360, "--quality", "review"];
    var native = new List<View>();
    foreach (int tick in ticks)
    {
        var path = Path.Combine(scratch.Path, $"{tick}.png");
        var profile = project.Json("benchmark", ["--tick", tick - 1, "--frames", 1, .. size]);
        project.Json("capture", ["--no-build", "--tick", tick, "--out", path, .. size]);
        native.Add(new(Rgb.Load(path), profile["measurements"]!["lastFrame"]!));
    }
    Compare("Vulkan", native);
    var frames = project.Json("run", "--trace", "--verify", "--expect-complete")["frames"]!.AsArray();
    var folder = Path.Combine(scratch.Path, "export");
    project.Json("export", "web", "--out", folder, "--no-aot");
    await using var site = await StaticSite.Start(folder);
    Compare("WebGPU", await Cinematic.BrowserViews(site.Url, "Facets", frames, ["opaque"], ticks));
});

static void Compare(string host, IReadOnlyList<View> views)
{
    Check.Equal(512, (int)views[0].Profile["drawCalls"]!);
    Check.Equal(2, (int)views[1].Profile["drawCalls"]!);
    foreach (var view in views) Check.Equal(256 * (8 + 20), (int)view.Profile["triangles"]!);
    Check.That(views[0].Image.Pixels.SequenceEqual(views[1].Image.Pixels), host);
    // On the left face of the first pyramid the normal is proportional to (-1, .5, 1/3)
    // after stretching Z threefold. The basic shader lights it from (-.5, 1, .35).
    var image = views[1].Image;
    Check.Close(235, image.Pixel(8, 15).R, 1);
    Check.Close(235, image.Pixel(7, 20).R, 1);
    Console.WriteLine($"{host} drew 512 objects in 2 calls instead of 512 with identical pixels.");
}
