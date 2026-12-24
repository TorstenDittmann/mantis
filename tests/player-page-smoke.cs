// Export the starter game with `mantis export web --player`, first with the engine's page and then with a Web/ folder of
// its own. The page must show the game alone, leave the address as it is and still start, finish and start again.
// Usage: dotnet run tests/player-page-smoke.cs
// CI web: Play an export for players without the engine's controls
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-player-page-");
    var project = Path.Combine(scratch.Path, "Ducks");
    Directory.CreateDirectory(Path.Combine(project, "Assets"));
    foreach (var file in new[] { "Game.cs", "Game.csproj", "Harbor.cs", "Assets/manifest.json" })
        File.WriteAllText(Path.Combine(project, file), File.ReadAllText(Path.Combine(Repo.Root, "templates", "game", file)).Replace("__TITLE__", "Ducks"));
    File.WriteAllText(Path.Combine(project, "ASSETS.md"), "Every duck is made in code.");
    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);

    void Export(string name)
    {
        var result = Command.Run("dotnet", [Repo.Cli, "export", "web", "--player", "--no-aot", "--project", project, "--out", Path.Combine(site, name)],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (result.Output, result.Error));
        Check.That(!File.Exists(Path.Combine(site, name, "player.html")) && File.Exists(Path.Combine(site, name, "CREDITS.txt")), name);
    }

    Export("plain");
    Directory.CreateDirectory(Path.Combine(project, "Web", "art"));
    File.WriteAllText(Path.Combine(project, "Web", "art", "note.txt"), "Mine");
    // The smallest page that works, with a start button and without the buttons for sound and the whole screen.
    File.WriteAllText(Path.Combine(project, "Web", "index.html"), """
        <!doctype html>
        <html lang="en">
        <head><meta charset="utf-8"><title>My ducks</title><link rel="stylesheet" href="./style.css"></head>
        <body class="loading">
          <main><canvas tabindex="0"></canvas></main>
          <div id="notice"><span id="loaded"></span></div>
          <button id="start">Start</button>
          <button hidden id="again">Once more</button>
          <script type="module" src="./main.js"></script>
        </body>
        </html>
        """);
    Export("own");

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;

    // The settings of a review link do nothing here.
    var plain = await Open(browser, server.Url + "plain/?tick=45&replay=1");
    await Ready(plain);
    Check.That(await plain.TitleAsync() == "Ducks", await plain.TitleAsync());
    foreach (var control in new[] { "header", "footer", "#seek", "#play", "#step", "#restart", "#flat", "#keys", "#mode" })
        Check.That(await plain.Locator(control).CountAsync() == 0, $"{control} is on the page for players");
    Check.That((int)(await State(plain))["goal"]!["rescued"]! == 0, "The address moved the game");
    Check.That(await plain.Locator("#full").IsVisibleAsync() && !await plain.Locator("#again").IsVisibleAsync());
    await Rescue(plain, "Play again");

    var own = await Open(browser, server.Url + "own/");
    await own.WaitForSelectorAsync("body.waiting, #notice.error");
    Check.That(await own.TitleAsync() == "Ducks" && await own.Locator("#start").IsVisibleAsync());
    Check.That(await own.EvaluateAsync<string>("fetch('./art/note.txt').then(r => r.text())") == "Mine");
    await own.Locator("#start").ClickAsync();
    await Ready(own);
    Check.That(!await own.EvaluateAsync<bool>("document.body.classList.contains('waiting')"));
    // The click that starts the game also lets it sound, so that its first second is heard.
    await own.WaitForFunctionAsync("window.mantisAudio?.() != null");
    await Rescue(own, "Once more");
    Console.WriteLine("Passed both pages for players: no engine controls, the same address, sound from the first click, and a new game after the last duck.");
});

static async Task<IPage> Open(IBrowser browser, string url)
{
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 480, Height = 270 } });
    page.SetDefaultTimeout(90000);
    await page.GotoAsync(url);
    return page;
}

static async Task Ready(IPage page)
{
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
}

static async Task<JsonNode> State(IPage page) => JsonNode.Parse(await page.EvaluateAsync<string>("""
    async () => {
        const runtime = getDotnetRuntime(0)
        const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
        return Mantis.Web.Program.Snapshot()
    }
    """))!["state"]!;

// Play to the end with the keyboard, press the engine's own keys on the way, and start over with the page's button.
static async Task Rescue(IPage page, string again)
{
    var errors = Browser.Errors(page);
    var address = page.Url;
    async Task Until(string what, Func<JsonNode, bool> met)
    {
        for (var tries = 0; !met(await State(page)); tries++)
        {
            Check.That(tries < 300, $"Waited for {what}: {(await State(page)).ToJsonString()}");
            await page.WaitForTimeoutAsync(100);
        }
    }
    async Task Move(string key, int x, int y)
    {
        await page.Keyboard.PressAsync(key);
        await Until($"{x},{y}", s => (int)s["player"]!["x"]! == x && (int)s["player"]!["y"]! == y);
    }
    async Task Save(int count)
    {
        await page.Keyboard.PressAsync("Space");
        await Until($"{count} saved", s => (int)s["goal"]!["rescued"]! == count);
    }
    await Move("ArrowLeft", 2, 2);
    await Save(1);
    // Pause and restart belong to the engine's page. The boat goes on from where it is.
    await page.Keyboard.PressAsync("KeyP");
    await page.Keyboard.PressAsync("KeyR");
    await page.Keyboard.PressAsync("Backspace");
    foreach (var (key, x, y) in new[] { ("ArrowRight", 3, 2), ("ArrowUp", 3, 1), ("ArrowUp", 3, 0) }) await Move(key, x, y);
    await Save(2);
    // The second duck now leaves its cell free.
    foreach (var (key, x, y) in new[] { ("ArrowRight", 4, 0), ("ArrowRight", 5, 0), ("ArrowDown", 5, 1), ("ArrowRight", 6, 1), ("ArrowDown", 6, 2) })
        await Move(key, x, y);
    await Save(3);
    var button = page.Locator("#again");
    await button.WaitForAsync();
    Check.That(await button.InnerTextAsync() == again && await page.EvaluateAsync<bool>("document.body.classList.contains('completed')"));
    Check.That(page.Url == address, page.Url);
    await button.ClickAsync();
    await Until("a new game", s => (int)s["goal"]!["rescued"]! == 0);
    await button.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
    await Move("ArrowLeft", 2, 2);
    Check.That(errors.Count == 0, string.Join('\n', errors));
}
