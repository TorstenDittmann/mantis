// dotnet run tests/website-previews.cs -- website/build [--live]
// Run against the static build with or without the optional WebGPU exports.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    var root = Path.GetFullPath(args[0]);
    await using var site = await StaticSite.Start(root);
    var (pw, chromium) = await Browser.Launch("--disable-gpu-watchdog");
    using var driver = pw;
    await using var browser = chromium;
    var page = await browser.NewPageAsync(new() { ReducedMotion = ReducedMotion.Reduce, ViewportSize = new() { Width = 1280, Height = 900 } });
    var errors = Browser.Errors(page);
    page.Response += (_, response) => { if (response.Status >= 400) errors.Add(response.Url); };
    page.SetDefaultTimeout(60000);
    ILocator Button(string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
    async Task InspectLayout()
    {
        Check.That(await page.EvaluateAsync<bool>("document.body.scrollWidth <= innerWidth"), page.Url);
        Check.That(errors.Count == 0, string.Join("\n", errors));
    }

    await page.GotoAsync(site.Url);
    await page.Locator(".scr").ScrollIntoViewIfNeededAsync();
    await Button("The Expedition").ClickAsync();
    await page.Locator(".scr video[aria-label='The Expedition']").WaitForAsync();
    Check.Equal(0, await page.Locator("video[src]").CountAsync());
    await Button("Play reel").ClickAsync();
    await page.WaitForFunctionAsync("document.querySelector('video').currentTime > 0");
    await Button("Pause reel").ClickAsync();
    await page.WaitForFunctionAsync("document.querySelector('video').paused");
    await Button("Spanbreaker").ClickAsync();
    await page.Locator(".scr video[aria-label=Spanbreaker]").WaitForAsync();
    Check.Equal(0, await page.Locator("video[src]").CountAsync());
    await InspectLayout();

    await page.GotoAsync(site.Url + "showcase.html");
    var cards = page.Locator("button.fv, button.sm2");
    int works = await cards.CountAsync();
    Check.That(works > 0);
    await Button("Preview Oathbreaker").ClickAsync();
    var dialog = page.Locator("dialog[open]");
    await dialog.WaitForAsync();
    await page.WaitForFunctionAsync("document.querySelector('dialog video')?.currentTime > 0");
    Check.Equal(1920, await dialog.Locator("video").EvaluateAsync<int>("v => v.videoWidth"));
    await page.Keyboard.PressAsync("Escape");
    await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    Check.Equal(0, await page.Locator("video[src]").CountAsync());
    int views = 0;
    for (var i = 0; i < works; i++)
    {
        var card = cards.Nth(i);
        var name = await card.GetAttributeAsync("aria-label");
        await card.ClickAsync();
        await dialog.WaitForAsync();
        Check.Equal(name, "Preview " + await dialog.Locator("h2").InnerTextAsync());
        var choices = dialog.Locator(".strip button");
        int count = Math.Max(1, await choices.CountAsync());
        for (var j = 0; j < count; j++)
        {
            if (j > 0) await choices.Nth(j).ClickAsync();
            await page.WaitForFunctionAsync("""
                () => {
                    const image = document.querySelector('dialog .stage img');
                    return image ? image.complete && image.naturalWidth > 0 : document.querySelector('dialog video')?.readyState >= 1;
                }
                """);
            views++;
        }
        await InspectLayout();
        await Button("Close preview").ClickAsync();
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Detached });
    }
    Console.WriteLine($"Opened {works} previews and checked {views} views.");

    await page.SetViewportSizeAsync(390, 844);
    await page.Locator(".flt button").Last.ClickAsync();
    var filtered = await page.Locator("article:visible .kind").AllTextContentsAsync();
    Check.That(filtered.Count > 0 && filtered.All(text => text == "Sample"));
    Check.That(await page.EvaluateAsync<bool>("""
        () => {
            const filters = document.querySelector('.flt');
            const first = document.querySelector('.sg article:not([hidden])');
            return filters.scrollWidth <= filters.clientWidth &&
                first.getBoundingClientRect().top >= filters.getBoundingClientRect().bottom;
        }
        """), "Phone filters obscure the gallery");
    await Button("Preview Wilderness").ClickAsync();
    await dialog.WaitForAsync();
    await page.Keyboard.PressAsync("ArrowRight");
    Check.Equal("true", await dialog.Locator(".strip button").Nth(1).GetAttributeAsync("aria-pressed"));
    await InspectLayout();
    await page.Keyboard.PressAsync("Escape");

    await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
    await page.SetViewportSizeAsync(1280, 900);
    await page.GotoAsync(site.Url + "features.html");
    await page.Locator("#water").FocusAsync();
    await page.WaitForFunctionAsync("document.querySelector('#water video').currentTime > 0");
    await page.Locator("#weather").FocusAsync();
    await page.WaitForFunctionAsync("document.querySelector('#weather video').currentTime > 0");
    Check.Equal(1, await page.EvaluateAsync<int>("[...document.querySelectorAll('video')].filter(v => !v.paused).length"));
    await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
    await page.WaitForFunctionAsync("[...document.querySelectorAll('video')].every(v => v.paused)");
    await InspectLayout();

    await page.SetViewportSizeAsync(390, 844);
    await page.GotoAsync(site.Url + "start.html");
    await page.Locator(".demo img").ScrollIntoViewIfNeededAsync();
    await page.WaitForFunctionAsync("document.querySelector('.demo img').naturalWidth > 0");
    Check.That(await page.Locator(".demo figcaption").EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"),
        "The caption of the first game is clipped");
    await InspectLayout();

    // Keep a stalled game launch escapable. The curtain stands in for the large game download.
    foreach (var name in new[] { "Oathbreaker", "Spanbreaker" })
    {
        if (!File.Exists(Path.Combine(root, "public", "games", name, "index.html"))) continue;
        await page.RouteAsync($"**/public/games/{name}/index.html", route =>
            route.FulfillAsync(new() { ContentType = "text/html", Body = "<body>Starting</body>" }));
        await page.GotoAsync(site.Url + name.ToLowerInvariant() + ".html");
        await Button("Watch preview").WaitForAsync();
        if (!await Button("Play").IsVisibleAsync()) continue;
        await Button("Watch preview").ClickAsync();
        await page.WaitForFunctionAsync("document.querySelector('video')?.currentTime > 0");
        Check.Equal(0, await page.Locator("iframe").CountAsync());
        await Button("Close preview").ClickAsync();
        await Button("Play").ClickAsync();
        await page.Locator("iframe").WaitForAsync();
        await Button("Close game").ClickAsync();
        Check.Equal(0, await page.Locator("iframe,video").CountAsync());
        await InspectLayout();
    }

    if (!args.Contains("--live") && File.Exists(Path.Combine(root, "public/armor/index.html")) &&
        await page.EvaluateAsync<bool>("!!navigator.gpu"))
    {
        // Check the host's input and playback controls even on a machine without an accelerated GPU.
        await page.RouteAsync("**/public/armor/index.html", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = """
                <body><script>
                window.playFilm = active => document.body.dataset.playing = active;
                parent.postMessage("film-ready", location.origin);
                </script></body>
                """
        }));
        await page.GotoAsync(site.Url + "armor.html");
        await Button("Launch scene").ClickAsync();
        await Button("Pause First Light").ClickAsync();
        var frame = page.Frames.Single(f => f != page.MainFrame);
        await frame.WaitForFunctionAsync("document.body.dataset.playing === 'false'");
        var player = page.Locator("iframe");
        Check.Equal("none", await player.EvaluateAsync<string>("e => getComputedStyle(e).pointerEvents"));
        await Button("Orbit camera").ClickAsync();
        Check.Equal("auto", await player.EvaluateAsync<string>("e => getComputedStyle(e).pointerEvents"));
        await Button("Play First Light").ClickAsync();
        await frame.WaitForFunctionAsync("document.body.dataset.playing === 'true'");
        await InspectLayout();
    }

    if (args.Contains("--live"))
    {
        // Headless Chromium cannot screenshot a WebGPU canvas. Ask each export for a readable frame.
        await page.AddInitScriptAsync("""
            if (parent !== window && location.pathname.endsWith('/index.html'))
                history.replaceState(null, '', '?capture=1');
            """);
        // Load the actual exports on demand, including when automatic playback is disabled.
        foreach (var (slug, name, path) in new[] {
            ("pelagic", "Pelagic", "films/Pelagic"), ("ornithopter", "Ornithopter", "films/Ornithopter"),
            ("clerestory", "Clerestory", "films/Clerestory"), ("armor", "First Light", "armor") })
        {
            if (!File.Exists(Path.Combine(root, "public", path, "index.html"))) continue;
            Console.WriteLine($"Launching {name}.");
            await page.GotoAsync(site.Url + slug + ".html");
            await Button("Launch scene").WaitForAsync();
            Check.Equal(0, await page.Locator("iframe").CountAsync());
            await Button("Launch scene").ClickAsync();
            await page.Locator(".player.ready, .note").First.WaitForAsync(new() { Timeout = 130000 });
            Check.Equal(1, await page.Locator(".player.ready").CountAsync());
            var frame = page.Frames.Single(f => f != page.MainFrame);
            await frame.WaitForFunctionAsync("() => +document.body.dataset.tick > 1");
            await Button("Pause " + name).ClickAsync();
            await Button("Play " + name).WaitForAsync();
            int frozen = await frame.EvaluateAsync<int>("+document.body.dataset.tick");
            if (slug == "armor")
            {
                await Button("Orbit camera").ClickAsync();
                Check.Equal("auto", await page.Locator("iframe").EvaluateAsync<string>("e => getComputedStyle(e).pointerEvents"));
            }
            await Task.Delay(300);
            Check.Equal(frozen, await frame.EvaluateAsync<int>("+document.body.dataset.tick"));
            await frame.WaitForFunctionAsync("() => !window.mantisRenderer.busy");
            var picture = Rgb.FromPng(Convert.FromBase64String(await frame.EvaluateAsync<string>("window.mantisRenderer.png()")));
            Check.That(picture.Colors().Count > 256, $"Missing picture from {name}");
            await Button("Play " + name).ClickAsync();
            await frame.WaitForFunctionAsync($"() => +document.body.dataset.tick !== {frozen}");
            await InspectLayout();
            Console.WriteLine($"{name} paused and resumed at tick {frozen}.");
            if (slug == "pelagic")
            {
                await frame.EvaluateAsync("window.dispatchEvent(new ErrorEvent('error', { error: new Error('test') }))");
                await Button("Try again").WaitForAsync();
                await Button("Watch preview").WaitForAsync();
                await Button("Try again").ClickAsync();
                await Button("Cancel").ClickAsync();
                await Button("Launch scene").WaitForAsync();
            }
        }
    }

    // A browser without WebGPU should only request recordings after an explicit gesture.
    await page.AddInitScriptAsync("Object.defineProperty(navigator, 'gpu', {value: undefined})");
    foreach (string scene in new[] { "pelagic", "ornithopter", "clerestory", "armor", "oathbreaker", "spanbreaker" })
    {
        await page.GotoAsync(site.Url + scene + ".html");
        if (scene != "clerestory")
        {
            var watch = Button("Watch preview");
            await watch.WaitForAsync();
            Check.Equal(0, await page.Locator("video[src],iframe").CountAsync());
            await watch.ClickAsync();
            await page.WaitForFunctionAsync("document.querySelector('video').currentTime > 0");
        }
        else await page.Locator(".note").WaitForAsync();
        Check.Equal(0, await page.Locator("iframe").CountAsync());
        await InspectLayout();
    }
    Console.WriteLine("Reel, reduced motion, filters, card playback, first game and fallbacks passed.");
});
