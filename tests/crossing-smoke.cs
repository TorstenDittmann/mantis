// Check a local Crossing export or the same static files served over HTTPS.
// Usage: dotnet run tests/crossing-smoke.cs -- [FOLDER | URL]
// FOLDER is a web export of samples/Crossing, artifacts/crossing by default.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using static Microsoft.Playwright.Assertions;

var target = args.Length > 0 ? args[0] : "artifacts/crossing";
StaticSite? site = null;
string url;
if (target.StartsWith("https://", StringComparison.Ordinal) || target.StartsWith("http://", StringComparison.Ordinal))
{
    var link = new Uri(target);
    url = link.GetLeftPart(UriPartial.Path);
}
else
{
    var folder = Path.GetFullPath(target);
    if (!File.Exists(Path.Combine(folder, "index.html")))
    {
        Console.Error.WriteLine($"Expected a web export in {folder}");
        return 1;
    }
    site = await StaticSite.Start(folder);
    url = site.Url;
}

try
{
    return await Check.Run(async () =>
    {
        var errors = new List<string>();
        var wasm = new List<string>();
        var (playwright, browser) = await Browser.Launch();
        using var _ = playwright;
        await using var __ = browser;
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
        page.SetDefaultTimeout(90000);
        page.PageError += (_, e) => errors.Add(e);
        page.Console += (_, m) =>
        {
            if (m.Type == "error" && m.Text.StartsWith("WebGPU:", StringComparison.Ordinal))
                errors.Add(m.Text);
        };
        page.Response += (_, r) =>
        {
            if (r.Status >= 400)
                errors.Add($"{r.Status} {r.Url}");
            else if (r.Ok && new Uri(r.Url).AbsolutePath.EndsWith(".wasm", StringComparison.Ordinal))
            {
                wasm.Add(r.Url);
                var mime = (r.Headers.GetValueOrDefault("content-type") ?? "").Split(';')[0].Trim().ToLowerInvariant();
                if (mime != "application/wasm")
                    errors.Add($"Unexpected MIME '{mime}' for {r.Url}");
            }
        };
        page.RequestFailed += (_, r) => errors.Add($"{r.Failure} {r.Url}");

        async Task Visit(string link)
        {
            await page.GotoAsync(link);
            await page.WaitForSelectorAsync("body[data-ready], #notice.error");
            Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
            await Expect(page).ToHaveTitleAsync("The Crossing");
            Check.Equal(0, await page.Locator("header:visible, footer:visible, button:visible, .notice:visible").CountAsync());
            var box = await page.Locator("canvas").BoundingBoxAsync();
            Check.That(box is { X: 0, Y: 0, Width: 960, Height: 540 }, box);
            Check.That(errors.Count == 0, string.Join('\n', errors));
        }

        // capture=1 keeps the frame readable, as headless browsers cannot read a WebGPU canvas.
        await Visit(url + "?tick=60&capture=1");
        var image = await Browser.Frame(page);
        Check.That(image.Width == 960 && image.Height == 540 && image.HasMoreColorsThan(256), "Missing lit scene");
        await Expect(page.Locator("body")).ToHaveAttributeAsync("data-tick", "60");
        Check.That(wasm.Count > 0, "No WebAssembly responses");
        await Visit(url);
        var tick = await page.Locator("body").GetAttributeAsync("data-tick");
        await page.WaitForFunctionAsync("first => document.body.dataset.tick !== first", tick);
        Check.That(errors.Count == 0, string.Join('\n', errors));
        Console.WriteLine("Passed Crossing fullscreen, pinned scene, WebGPU, WASM and hands-free playback checks.");
    });
}
finally
{
    if (site is not null)
        await site.DisposeAsync();
}
