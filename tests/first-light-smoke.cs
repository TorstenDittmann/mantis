// Check the First Light replay on the CPU and the same tick in its web export.
// Usage: dotnet run tests/first-light-smoke.cs -- [EXPORT_FOLDER]
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

string[] stages = ["shadow", "depth", "opaque", "transparent", "atmosphere", "motion", "postProcess"];
const int Tick = 120;

return await Check.Run(async () =>
{
    Check.That(args.Length <= 1, "usage: first-light-smoke.cs [EXPORT_FOLDER]");
    var folder = args.Length == 1 ? Path.GetFullPath(args[0]) : Path.Combine(Repo.Root, "artifacts", "first-light");
    Check.That(File.Exists(Path.Combine(folder, "index.html")), $"Expected a web export in {folder}");

    JsonNode Mantis(params string[] options) => Cli.Json(TimeSpan.FromSeconds(600), [.. options, "--project", "samples/FirstLight"]);
    var info = Mantis("check");
    Check.That((string?)info["scenario"] == "First Light" && (int)info["replayTicks"]! == 2160, info);
    Check.That(info["renderGraph"]!["3d"]!.AsArray().Select(n => (string)n!["stage"]!).SequenceEqual(stages), info["renderGraph"]);
    var surfaces = info["shaderMaterials"]!["3d"]!["materials"]!.AsArray().Select(m => (string)m!["surface"]!).ToHashSet();
    Check.That(surfaces.IsSupersetOf(["sky", "ground", "bark", "steel", "wool", "hair", "rock", "water"]), string.Join(", ", surfaces));
    var replay = Mantis("run", "--no-build", "--trace", "--verify");
    var frames = replay["frames"]!.AsArray();
    // The film never completes. The camera holds on the sunrise while the cloth keeps moving.
    Check.That((bool)replay["verified"]! && !(bool)replay["completed"]! && (int)replay["tick"]! == 2160, "replay");
    Check.That((double)frames[0]!["state"]!["dawn"]! == 0 && (double)frames[^1]!["state"]!["dawn"]! == 1, "dawn");

    await using var site = await StaticSite.Start(folder);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    Rgb image;
    await using (browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 }, DeviceScaleFactor = 1 });
        page.SetDefaultTimeout(300000);
        var errors = Browser.Errors(page);
        // capture=1 keeps the frame readable, as headless browsers cannot read a WebGPU canvas.
        await page.GotoAsync($"{site.Url}?quality=review&profile=1&capture=1&tick={Tick}");
        await page.WaitForSelectorAsync("body[data-ready], #notice.error");
        if (await page.Locator("#notice.error").CountAsync() > 0)
            throw new CheckFailed(await page.Locator("#notice").InnerTextAsync());
        var (snapshot, profile, _) = await Cinematic.ReadState(page);
        Check.That(profile["stages"]!.AsArray().Select(s => (string)s!).SequenceEqual(stages) && (int)profile["tick"]! == Tick, profile);
        Check.That(JsonNode.DeepEquals(snapshot, frames[Tick]), (snapshot, frames[Tick]));
        image = await Browser.Frame(page);
        Check.That(image.Width == 640 && image.Height == 360, (image.Width, image.Height));
        Check.That(errors.Count == 0, string.Join("\n", errors));
    }
    // Forest, sky, mist and pollen: a lit frame has far more than a few hundred colours.
    Check.That(image.HasMoreColorsThan(4096), "Expected a detailed forest frame");
    var (r, g, b) = image.Crop(260, 40, 380, 120).Mean();
    Check.That(b > r && Math.Round(r) + Math.Round(g) + Math.Round(b) > 150, $"Expected a pale blue dawn sky, got ({r:0}, {g:0}, {b:0})");
    Console.WriteLine($"Passed First Light CPU replay and browser tick {Tick} with {surfaces.Count} surface functions.");
});
