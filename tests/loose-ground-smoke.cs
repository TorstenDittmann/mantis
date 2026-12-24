// LAND-05. Drive a truck, roll a boulder, walk, dig and plough in sand, snow and mud, and look for cracks between near and far squares
// of the ground, on the desktop and in the browser. Every sample and body must have the same bits in both.
// Usage: dotnet run tests/loose-ground-smoke.cs -- [--out NEW_DIRECTORY]
// CI geometry: Drive, dig and plough through loose ground, look for cracks, and compare its bits on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Untouched = 0, Above = 1, Far = 3, Returned = 4;
int[] frames = [Untouched, Above, 2, Far, Returned];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "loose-ground-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-loose-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "loose-ground", web: false);
    RenderProbe.Build(browser, "loose-ground", web: true);
    var first = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [.. frames.Select(f => f.ToString())]));
    var desktop = Verify(first, false);
    var pages = await RenderProbe.WebGpu(browser, "loose-ground", [("run", new { frames })]);
    JsonNode[] second = [.. pages["run"]!.AsArray().Select(r => r!)];
    var web = Verify(second, true);
    foreach (var frame in frames)
    {
        Check.Equal((string)first[frame]["digest"]!, (string)second[frame]["digest"]!);
        int changed = desktop[frame].CountChanged(web[frame], 8);
        Check.That(changed < 640 * 360 / 100, ("hosts differ", frame, changed));
    }
    Console.WriteLine($"Desktop and browser passed {frames.Length} frames of loose ground without cracks");

    Rgb[] Verify(JsonNode[] results, bool web)
    {
        var host = web ? "browser" : "desktop";
        Check.Equal(frames.Length, results.Length);
        var shots = frames.Select((f, i) => RenderProbe.Frame(results[i], web, Path.Combine(native, $"{i}.png"), output, $"{host}-{f}")).ToArray();
        foreach (var frame in frames)
        {
            int cracks = Background(shots[frame]);
            Check.That(cracks == 0, (host, frame, "background pixels", cracks));
            Console.WriteLine($"{host} frame {frame}: {results[frame]["triangles"]} triangles");
        }
        Check.That(shots[Above].CountChanged(shots[Untouched], 8) > 3000, (host, "the work left too little"));
        Check.That(shots[Returned].SameAs(shots[Above]), (host, "the ruts changed after leaving and returning"));
        return shots;
    }
});

// The ground has almost no red, also where it is only partly covered.
static int Background(Rgb image)
{
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (image.Pixel(x, y) is var (r, g, _) && r > 90 && r > g) count++;
    return count;
}
