// Run every example from the gallery using only the exported static files.
// Usage: dotnet run tests/arcade-smoke.cs -- [FOLDER]
// FOLDER is a gallery built by tools/showcase/build.cs, artifacts/arcade by default.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using static Microsoft.Playwright.Assertions;

var folder = Path.GetFullPath(args.Length > 0 ? args[0] : "artifacts/arcade");
if (!File.Exists(Path.Combine(folder, "index.html")))
{
    Console.Error.WriteLine("Build a gallery with tools/showcase/build.cs first.");
    return 1;
}

return await Check.Run(async () =>
{
    await using var site = await StaticSite.Start(folder);
    var url = site.Url.TrimEnd('/');
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var errors = new List<string>();
    foreach (var (slug, title, end) in new[] { ("breakwater", "Breakwater", 729), ("starfall", "Starfall", 1290), ("locked-gate", "The Locked Gate", 225) })
    {
        // A fresh browser context per game, so a software GPU's state never carries over between games.
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 960, Height = 700 } });
        var page = await context.NewPageAsync();
        page.SetDefaultTimeout(45000);
        var found = Browser.Errors(page);
        page.Response += (_, r) =>
        {
            if (r.Status >= 400)
                found.Add(r.Url);
        };
        await page.GotoAsync(url + "/index.html#" + slug);
        await Expect(page.Locator("#title")).ToHaveTextAsync(title);
        await page.WaitForFunctionAsync("document.querySelector(\"#cover\").naturalWidth > 0");
        // Follow the gallery links with readable frames: headless browsers cannot read a WebGPU canvas,
        // and on CI's software WebGPU a presenting page can lose its device in long runs. web-smoke and
        // project-web-smoke cover the presenting page.
        var watch = await page.Locator("#watch").GetAttributeAsync("href");
        var play = await page.Locator("#play").GetAttributeAsync("href");
        Check.That(!string.IsNullOrEmpty(watch) && !string.IsNullOrEmpty(play), (watch, play));
        await page.GotoAsync(Browser.Capture($"{url}/{watch}"));
        await page.WaitForSelectorAsync("body[data-ready]");
        await Expect(page.Locator("h1")).ToHaveTextAsync(title);
        // The replay must advance without input and reach the same result as the CPU run.
        await Expect(page.Locator("#mode")).ToHaveTextAsync("Cleared", new() { Timeout = 90000 });
        await Expect(page.Locator("#tick")).ToHaveTextAsync($"Tick {end}");
        await page.GotoAsync(Browser.Capture($"{url}/{play}"));
        await page.WaitForSelectorAsync("body[data-ready]");
        await Expect(page.Locator("#mode")).ToHaveTextAsync("Live");
        await page.Keyboard.PressAsync("p");
        foreach (var key in new[] { "Digit2", "Digit3" })
        {
            var button = page.Locator(key == "Digit2" ? "#flat" : "#depth");
            byte[] shown;
            // Pressing the view that is already shown draws nothing new.
            if (await button.GetAttributeAsync("aria-pressed") == "true")
            {
                await page.Keyboard.PressAsync(key);
                shown = await Browser.FramePng(page);
            }
            else
                shown = await Browser.FrameAfter(page, () => page.Keyboard.PressAsync(key));
            await Expect(button).ToHaveAttributeAsync("aria-pressed", "true");
            Check.That(Rgb.FromPng(shown).HasMoreColorsThan(32), $"Blank {title} camera for {key}");
        }
        Console.WriteLine($"{title} playable in both views, replay cleared at {end}.");
        errors.AddRange(found);
    }
    Check.That(errors.Count == 0, string.Join('\n', errors));
});
