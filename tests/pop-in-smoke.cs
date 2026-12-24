// Walk through a forest and measure how much levels of detail change the picture from one frame to the next, when they
// switch at once and when they blend. Compare motion vectors with full detail and shadows between both, on the desktop
// and in the browser.
// Usage: dotnet run tests/pop-in-smoke.cs -- [--out NEW_DIRECTORY]
// CI scenes: Walk through a forest and look for levels of detail that change at once on both backends
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Walk = 32, Smoothed = 41, Motion = 42, Block = 10;
string[] modes = ["full", "switch", "blend"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "pop-in-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-pop-in-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "pop-in", web: false);
    RenderProbe.Build(browser, "pop-in", web: true);
    Verify(modes.AsParallel().Select(m => (m, RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromMinutes(2), m)))).ToDictionary(r => r.m, r => r.Item2), false);
    var pages = await RenderProbe.WebGpu(browser, "pop-in", modes.Select(m => (m, (object?)new { mode = m })));
    Verify(modes.ToDictionary(m => m, m => pages[m]!.AsArray().Select(r => r!).ToArray()), true);

    void Verify(Dictionary<string, JsonNode[]> results, bool web)
    {
        var host = web ? "browser" : "desktop";
        var shots = results.ToDictionary(r => r.Key, r => r.Value.Select((report, i) =>
            RenderProbe.Frame(report, web, Path.Combine(native, $"{r.Key}-{i}.png"), output, $"{host}-{r.Key}-{i:00}")).ToArray());
        var pops = new Dictionary<string, int>();
        foreach (var mode in modes[1..])
        {
            // What the levels add to the picture, averaged over small blocks. It moves with the camera a little each
            // frame. A block that changes by much more in one frame shows a pop.
            var differences = Enumerable.Range(0, Walk).Select(i => Blocks(shots[mode][i], shots["full"][i])).ToArray();
            var changed = Enumerable.Range(1, Walk - 1)
                .Select(i => differences[i].Zip(differences[i - 1]).Count(d => Math.Abs(d.First - d.Second) > 10)).ToArray();
            pops[mode] = changed.Sum();
            Console.WriteLine($"{host} {mode}: {pops[mode]} blocks changed at once in {Walk} frames, " +
                $"flicker {Flicker(mode):f3}, " +
                $"{results[mode][..Walk].Average(r => (int)r["passes"]!["color"]!["triangles"]!):0} triangles");
        }
        Check.That(pops["switch"] > 20 && pops["blend"] * 5 < pops["switch"], (host, "levels change too much at once", pops["switch"], pops["blend"]));
        // Temporal anti-aliasing averages the pattern, so nothing flickers. Compare with the change from walking alone.
        Check.That(Flicker("blend") < Flicker("switch") * 1.25, (host, "the pattern flickers"));
        // The browser runs the same programs but shows no motion.
        if (!web)
        {
            // Nothing in this forest moves, and near things pass faster than far ones. A pixel shows the plant or
            // something behind it, so it never moves faster than with full detail.
            var (moving, full) = (shots["blend"][Motion], shots["full"][Motion]);
            int faster = 0;
            for (int i = 0; i < moving.Pixels.Length; i += 3)
                if (Speed(moving, i) > Speed(full, i) + 3) faster++;
            Check.That(full.HasMoreColorsThan(20), (host, "no motion"));
            Check.That(faster == 0, (host, "dissolving plants have other motion", faster));
            Check.That(moving.CountPixelsDifferingBy(shots["switch"][Motion], 3) > 500, (host, "nothing dissolves"));
        }
        for (int i = 0; i < Motion; i++)
            Check.Equal(Shadow("switch", i), Shadow("blend", i));

        double Flicker(string mode) => shots[mode][Smoothed].MeanDifference(shots[mode][Smoothed - 1]);
        int Shadow(string mode, int frame) => (int)results[mode][frame]["passes"]!["shadow"]!["triangles"]!;
    }

    // How far the red and green channels are from no motion.
    static double Speed(Rgb motion, int i) => Math.Sqrt(Math.Pow(motion.Pixels[i] - 128, 2) + Math.Pow(motion.Pixels[i + 1] - 128, 2));

    static float[] Blocks(Rgb a, Rgb b)
    {
        int columns = a.Width / Block, rows = a.Height / Block;
        var sums = new float[columns * rows];
        for (int y = 0, at = 0; y < rows * Block; y++)
            for (int x = 0; x < columns * Block; x++, at += 3)
                sums[y / Block * columns + x / Block] += (a.Pixels[at] + a.Pixels[at + 1] + a.Pixels[at + 2] -
                    b.Pixels[at] - b.Pixels[at + 1] - b.Pixels[at + 2]) / (3f * Block * Block);
        return sums;
    }
});
