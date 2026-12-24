// Draw a bust with long simulated hair and a cape whose layers stay apart, on the desktop and in the browser.
//
// The bust turns by half a turn in a quarter of a second, teleports and turns at once, stands in the wind and rests. Both
// hosts must show the same hair, and a simulation that only gets basic arithmetic must end in the same bits. A seek must
// draw the frame that playing up to it draws. Hair on the move must reach the motion vectors, and hair at rest must not.
// Usage: dotnet run tests/hair-motion-smoke.cs -- [--out NEW_DIRECTORY]
// CI materials: Turn and teleport a head with long hair and a cape, seek, let them rest, and match them to the last bit on Vulkan and WebGPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

// Keep these in step with hair-motion-fixture.cs.
int[] ticks = [60, 126, 134, 245];
const int Width = 480, Height = 360, Threshold = 24;
// Strands are thinner than a pixel and grow by sines, which round differently in the browser.
const double HostShare = .03;

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "hair-motion-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-hair-motion-");
    string native = Path.Combine(scratch.Path, "native"), browser = Path.Combine(scratch.Path, "browser");
    RenderProbe.Build(native, "hair-motion", web: false);
    string Run(string mode, params int[] at) => RenderProbe.Native(native, TimeSpan.FromMinutes(3), [$"{Width}", $"{Height}", mode, .. at.Select(t => $"{t}")]);
    byte[] Shot(string mode, int tick) => File.ReadAllBytes(Path.Combine(native, $"{mode}-{tick}.png"));

    var state = (string)RenderProbe.Lines(Run("run"))[^1]["state"]!;
    Run("seek");
    Check.That(Shot("run", ticks[^1]).AsSpan().SequenceEqual(Shot("seek", ticks[^1])), "a seek draws another frame than playing up to it");
    Console.WriteLine("a seek draws the same frame");

    // A lock that the wind left on the edge of a shoulder can slide off some seconds later, so the rest is a long one.
    Run("motion", 126, 129, 2397, 2400);
    var (turning, resting) = (Moving(native, 129), Moving(native, 2400));
    Console.WriteLine($"{turning:0.0%} of pixels move in the turn and {resting:0.00%} at rest");
    Check.That(turning > .05, ("the hair did not reach the motion pass", turning));
    Check.That(resting < .0005, ("something moves after a long rest", resting));

    RenderProbe.Build(browser, "hair-motion", web: true);
    var page = (await RenderProbe.WebGpu(browser, "hair-motion", [("run", (object?)new JsonObject { ["width"] = Width, ["height"] = Height })]))["run"]!;
    Check.Equal(state, (string)page["state"]!);
    Console.WriteLine("hair and a heap of cloth are the same to the last bit in both");
    for (int i = 0; i < ticks.Length; i++)
    {
        var (web, desktop) = (Convert.FromBase64String((string)page["frames"]![i]!), Shot("run", ticks[i]));
        if (output != null)
        {
            File.WriteAllBytes(Path.Combine(output, $"{ticks[i]}-browser.png"), web);
            File.WriteAllBytes(Path.Combine(output, $"{ticks[i]}-desktop.png"), desktop);
        }
        var (a, b) = (Rgb.FromPng(web), Rgb.FromPng(desktop));
        double share = (double)a.CountPixelsDifferingBy(b, Threshold) / (a.Width * a.Height);
        Console.WriteLine($"tick {ticks[i]}: browser and desktop differ in {share:0.00%} of pixels");
        Check.That(share <= HostShare, (ticks[i], share));
    }
});

static double Moving(string folder, int tick)
{
    var bytes = File.ReadAllBytes(Path.Combine(folder, $"motion-{tick}.motion"));
    var values = new float[bytes.Length / 4];
    Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
    return values.Chunk(4).Count(m => Math.Abs(m[0]) * Width / 2 > .25 || Math.Abs(m[1]) * Height / 2 > .25) / (values.Length / 4.0);
}
