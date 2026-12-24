// WORLD-10. Look for cracks between chunks of sculpted ground at mixed detail levels, dig, fill and smooth it, evict it, and move
// bodies and a character in it, on the desktop and in the browser. Every triangle and the physics must have the same bits.
// Usage: dotnet run tests/caves-smoke.cs -- [--out NEW_DIRECTORY]
// CI geometry: Look for cracks in a cave at mixed detail levels, dig in it, and compare its bits on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Mismatched = 4, Dug = 5, Returned = 6;
int[] frames = [0, 1, 2, 3, Mismatched, Dug, Returned];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "caves-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-caves-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "caves", web: false);
    RenderProbe.Build(browser, "caves", web: true);
    var first = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(90), [.. frames.Select(f => f.ToString())]));
    var desktop = Verify(first, false);
    var pages = await RenderProbe.WebGpu(browser, "caves", [("run", new { frames })]);
    JsonNode[] second = [.. pages["run"]!.AsArray().Select(r => r!)];
    var web = Verify(second, true);
    foreach (var frame in frames)
    {
        // Drawn and solid triangles, bodies and the character are the same bits in .NET and WebAssembly.
        Check.Equal((string)first[frame]["digest"]!, (string)second[frame]["digest"]!);
        int changed = desktop[frame].CountChanged(web[frame], 8);
        Check.That(changed < 480 * 270 / 100, ("hosts differ", frame, changed));
    }
    Console.WriteLine($"Desktop and browser passed {frames.Length} cave frames without cracks");

    Rgb[] Verify(JsonNode[] results, bool web)
    {
        var host = web ? "browser" : "desktop";
        Check.Equal(frames.Length, results.Length);
        var shots = frames.Select((f, i) => RenderProbe.Frame(results[i], web, Path.Combine(native, $"{i}.png"), output, $"{host}-{f}")).ToArray();
        foreach (var frame in frames)
        {
            int cracks = Background(shots[frame]);
            // The mismatched frame proves that this check sees a crack.
            Check.That(frame == Mismatched ? cracks > 20 : cracks == 0, (host, frame, "background pixels", cracks));
            Console.WriteLine($"{host} frame {frame}: {cracks} background pixels, {results[frame]["triangles"]} triangles");
        }
        Check.That(shots[Dug].CountChanged(shots[0], 8) > 500, (host, "digging changed too little"));
        Check.That(shots[Returned].SameAs(shots[Dug]), (host, "the ground changed after leaving and returning"));
        return shots;
    }
});

// The rock has almost no red, also where it is only partly covered.
static int Background(Rgb image)
{
    int count = 0;
    for (int y = 0; y < image.Height; y++)
        for (int x = 0; x < image.Width; x++)
            if (image.Pixel(x, y) is var (r, g, _) && r > 90 && r > g) count++;
    return count;
}
