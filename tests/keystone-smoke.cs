// PHYS-03. Replay Keystone on the CPU, then step the web export through the same ticks. Every state must match,
// including a checksum over each stone and bond. Then draw the hall before the collapse, as a ruin, streamed out and
// streamed in again. Sunlight must reach the floor once the roof is gone, and the ruin must look the same after the return.
// Usage: dotnet run tests/keystone-smoke.cs [-- --out DIR]
// CI physics (Keystone): Collapse Keystone in WebAssembly and stream the ruin out and back
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-keystone-");
    var project = Path.Combine(Repo.Root, "samples", "Keystone");
    var trace = Path.Combine(scratch.Path, "keystone.json");
    var site = Path.Combine(scratch.Path, "site");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    var frames = JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray();
    Cli("export", "web", "--out", site);

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    async Task<Rgb> Draw(int tick)
    {
        await page.GotoAsync($"{server.Url}?tick={tick}&capture=1");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
        return await Browser.Frame(page);
    }

    await Draw(0);
    var states = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = [JSON.parse(game.Snapshot()).state]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                states.push(JSON.parse(game.Snapshot()).state)
            }
            return JSON.stringify(states)
        }
        """, frames.Count - 1))!.AsArray();
    Check.Equal(frames.Count, states.Count);
    for (int tick = 0; tick < frames.Count; tick++)
        Check.That(JsonNode.DeepEquals(states[tick], frames[tick]!["state"]), (tick, states[tick]!.ToJsonString(), frames[tick]!["state"]!.ToJsonString()));
    Console.WriteLine($"Matched the state of all {frames.Count} ticks in Chromium WebAssembly.");

    int Tick(string kind) => (int)frames.Last(f => f!["events"]!.AsArray().Any(e => (string?)e!["kind"] == kind))!["tick"]!;
    var hall = await Draw(Tick("lit") - 10);
    var ruin = await Draw(Tick("left") - 1);
    var gone = await Draw(Tick("left") + 5);
    var back = await Draw(Tick("returned") + 5);
    Check.That(errors.Count == 0, string.Join('\n', errors));
    if (args is ["--out", var output])
        foreach (var (name, image) in new[] { ("hall", hall), ("ruin", ruin), ("gone", gone), ("back", back) })
            File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(output).FullName, name + ".png"), image.Png());
    // The floor of the western bay, seen between two pillars.
    double shaded = Brightness(hall), lit = Brightness(gone), rubble = Brightness(ruin);
    Console.WriteLine($"Floor brightness: {shaded:0} below the roof, {rubble:0} in the ruin, {lit:0} without it.");
    Check.That(lit > 1.6 * shaded && rubble > 1.2 * shaded, (shaded, rubble, lit));
    int differ = Different(ruin, back), absent = Different(ruin, gone);
    Console.WriteLine($"Hall pixels that differ from the ruin: {absent} while streamed out, {differ} after the return.");
    Check.That(differ == 0 && absent > 10000, (differ, absent));
});

// Regions are measured from the center of the picture at a height of 720, because the camera's field of view is vertical.
static Rgb Region(Rgb image, int left, int top, int right, int bottom)
{
    double scale = image.Height / 720.0;
    int X(int x) => (int)(image.Width / 2 + x * scale);
    int Y(int y) => (int)(image.Height / 2 + y * scale);
    return image.Crop(X(left), Y(top), X(right), Y(bottom));
}

static double Brightness(Rgb image) => Region(image, -110, -75, -40, -25).Luma().Mean();

// Over the hall, where no porter walks at these ticks.
static int Different(Rgb a, Rgb b) => Region(a, -200, -240, 150, -40).CountPixelsDifferingBy(Region(b, -200, -240, 150, -40), 1);
