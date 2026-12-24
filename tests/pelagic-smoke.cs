// Check Pelagic's animated mesh against a recording on both persistent GPU hosts.
// Usage: dotnet run tests/pelagic-smoke.cs
// CI motion: Compare skeletal animation across Vulkan and the browser
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 640, Height = 360;
int[] ticks = [0, 60, 120];
var project = Path.Combine(Repo.Root, "samples", "Pelagic");

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-pelagic-");
    var folder = scratch.Path;
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["XDG_RUNTIME_DIR"] = folder }, timeout: TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    Cli("export", "web", "--out", Path.Combine(folder, "web"));
    var rig = Cli("check", "--no-build")["assets"]!.AsArray().First(a => (string?)a!["Id"] == "manta" && (string?)a["Kind"] == "rig")!;
    Check.That((int)rig["Clips"]!["glide"]! == 4 && (int)rig["Clips"]!["stroke"]! == 4 && (int)rig["Bones"]! > 1, rig);
    var recording = Path.Combine(folder, "run.json");
    var run = Cli("run", "--no-build", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]! && (int)run["tick"]! == 1440, run);
    var data = File.ReadAllBytes(recording);
    var trace = Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    Check.That(JsonNode.DeepEquals(frames[0]!["state"], frames[^1]!["state"]), "Camera and pose must loop seamlessly");
    Check.That(ticks.Select(t => (int)frames[t]!["state"]!["manta"]!["phase"]!).SequenceEqual([0, 1, 2]));
    var beats = frames.Where(f => f!["events"]!.AsArray().Any(e => (string?)e!["kind"] == "wingbeat")).Select(f => (int)f!["tick"]!).ToList();
    Check.That(beats.SequenceEqual(Enumerable.Range(1, 6).Select(i => i * 240)), string.Join(',', beats));
    Console.WriteLine("Verified Pelagic rig, clips and 1440 headless ticks.");

    object[] settings = ["--from", trace, "--width", Width, "--height", Height];
    var sequence = Cli(["sequence", .. settings, "--tick", 0, "--until", 120, "--stride", 60, "--out", Path.Combine(folder, "frames")]);
    Check.That((string?)sequence["runId"] == (string?)run["runId"] && (int)sequence["frames"]! == ticks.Length, sequence);
    var native = Enumerable.Range(0, ticks.Length).Select(n => Rgb.Load(Path.Combine(folder, "frames", $"{n:000000}.png"))).ToList();
    // A cold capture at the same tick must match the host that reused the mesh.
    var cold = Cli(["capture", "--no-build", .. settings, "--tick", 120, "--out", Path.Combine(folder, "cold.png")]);
    Check.That(JsonNode.DeepEquals(cold["state"], frames[120]!["state"]));
    Check.That(Difference(native[^1], Rgb.Load(Path.Combine(folder, "cold.png"))) < .25, "Stale SDL vertices");

    await using var site = await StaticSite.Start(folder);
    var web = await BrowserFrames($"{site.Url}web/?tick=0&trace=../{Path.GetFileName(trace)}", frames);
    for (var i = 0; i < ticks.Length; i++)
    {
        Check.That(native[i].HasMoreColorsThan(256) && web[i].HasMoreColorsThan(256), $"Blank frame at {ticks[i]}");
        var error = Difference(native[i], web[i]);
        Check.That(error < 7, $"Native/web RMS channel error {error:F2} at tick {ticks[i]}");
        Console.WriteLine($"Tick {ticks[i]}: native/web RMS channel error {error:F2} of 255");
    }
    Check.That(Difference(native[0], native[^1]) > 10, "No visible motion");
    Console.WriteLine("Passed Pelagic pose, rewind and native/web render checks.");
});

// Average 4x4 tiles to tolerate different sample coverage near silhouettes.
// RMS keeps a missing wing significant even when most of the reef agrees.
static double Difference(Rgb a, Rgb b)
{
    Check.That(a.Width == Width && a.Height == Height && b.Width == Width && b.Height == Height);
    return a.Shrink(4).MaxChannelRms(b.Shrink(4));
}

async Task<List<Rgb>> BrowserFrames(string url, JsonArray frames)
{
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height } });
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(Browser.Capture(url));
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    Check.Equal(0, await page.Locator("button:visible, header:visible, footer:visible").CountAsync());
    // The browser draws with the desktop's C# renderer, which streams the skinned vertices. Draw each tick
    // directly and read the frame back, independent of animation-frame scheduling.
    await page.EvaluateAsync("""
        async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const canvas = document.querySelector('canvas')
            window.sample = async delta => {
                if (delta < 0) game.Seek(0)
                else if (delta) game.Animate(delta)
                game.Draw(true, canvas.width / canvas.height, 0, 1)
                return JSON.stringify({image: await mantisRenderer.png(), frame: JSON.parse(game.Snapshot())})
            }
        }
        """);
    var pictures = new List<Rgb>();
    var previous = 0;
    foreach (var tick in ticks.Append(0))
    {
        var result = JsonNode.Parse(await page.EvaluateAsync<string>("delta => sample(delta)", tick - previous))!;
        Check.That(JsonNode.DeepEquals(result["frame"], frames[tick]), (tick, result["frame"]));
        pictures.Add(Rgb.FromPng(Convert.FromBase64String((string)result["image"]!)));
        previous = tick;
    }
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Check.That(Difference(pictures[0], pictures[^1]) < .25, "Rewind changed the pose");
    return pictures[..^1];
}
