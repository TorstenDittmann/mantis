// Watch a generated game through `mantis live` while its source changes, then host a build written with --out.
// Usage: dotnet run tests/live-smoke.cs -- [--out NEW_DIRECTORY]
//
// The open page must swap in code and assets at the tick it shows without loading again, name the edited file and
// keep running through a syntax error and a game that cannot start. A project file edit must reload it at the same
// tick. --out must write an update that a hosted page swaps in, list only the files that differ after a full build,
// and cut a pack above the size limit into parts that load. --out here keeps a picture of the page.
// CI motion: Swap edits into a live page at its tick and host a build in parts with an update
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

const string Tick = "Number(document.querySelector('#seek').value)";
var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["DOTNET_NOLOGO"] = "1" };

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "live-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-live-");
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    // Separate copies, so the two halves can build at the same time.
    string watched = New(scratch.Path, "Watched"), hosted = New(scratch.Path, "Hosted");
    await Task.WhenAll(Watch(browser, watched, output), Host(browser, hosted, Path.Combine(scratch.Path, "site")));
    Console.WriteLine("Passed swaps and a reload at the running tick, error report and recovery, hosted updates, changed files and split packs.");
});

string New(string folder, string name)
{
    var path = Path.Combine(folder, name);
    var created = Command.Run("dotnet", [Repo.Cli, "new", path], environment: environment, timeout: TimeSpan.FromSeconds(60));
    Check.That(created.Code == 0, created.Output + created.Error);
    return path;
}

static void Edit(string project, string from, string to)
{
    var file = Path.Combine(project, "Game.cs");
    var source = File.ReadAllText(file);
    Check.That(source.Contains(from), $"Game.cs has no '{from}'");
    File.WriteAllText(file, source.Replace(from, to));
}

static async Task<IPage> Open(IBrowser browser, string url, List<string> errors)
{
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 600 } });
    page.SetDefaultTimeout(120_000);
    page.PageError += (_, error) => errors.Add(error);
    await page.GotoAsync(url);
    return page;
}

static async Task Same(IPage page, int tick)
{
    Check.Equal(tick, await page.EvaluateAsync<int>(Tick));
    Check.Equal("Play", await page.GetAttributeAsync("#play", "title"));
    Check.That(await page.EvaluateAsync<bool>("window.kept"), "the page loaded again");
}

static Task Running(IPage page, int revision) => page.WaitForFunctionAsync(
    $"document.body.dataset.ready && document.querySelector('#live summary').textContent.startsWith('Build {revision},')");

async Task Watch(IBrowser browser, string project, string? output)
{
    int port;
    using (var probe = new TcpListener(IPAddress.Loopback, 0))
    {
        probe.Start();
        port = ((IPEndPoint)probe.LocalEndpoint).Port;
    }
    var start = new ProcessStartInfo("dotnet", [Repo.Cli, "live", "--project", project, "--port", port.ToString()])
    {
        RedirectStandardOutput = true, RedirectStandardError = true
    };
    foreach (var (key, value) in environment) start.Environment[key] = value;
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    using var live = Process.Start(start)!;
    var events = new BlockingCollection<JsonNode>();
    live.OutputDataReceived += (_, line) => { if (line.Data != null) events.Add(JsonNode.Parse(line.Data)!); };
    live.BeginOutputReadLine();
    live.BeginErrorReadLine();
    Task<JsonNode> Next(string name) => Task.Run(() =>
    {
        Check.That(events.TryTake(out var line, TimeSpan.FromSeconds(120)), $"no '{name}' event");
        Check.That((string?)line!["event"] == name, line);
        return line!;
    });
    try
    {
        var url = (string)(await Next("serving"))["url"]!;
        var errors = new List<string>();
        // Open the page before the first build. It waits and then starts by itself.
        var page = await Open(browser, url, errors);
        await Next("built");
        await Running(page, 1);
        await page.WaitForFunctionAsync($"{Tick} > 30");

        // Agents can use the project between builds.
        var run = Command.Run("dotnet", [Repo.Cli, "run", "--project", project, "--until", "5", "--json"], environment: environment);
        Check.That(run.Code == 0, run.Error);

        await page.ClickAsync("#play");
        await page.EvaluateAsync("() => { window.kept = true; }");
        var before = await page.EvaluateAsync<int>(Tick);
        Edit(project, "RescueRange = 1", "RescueRange = 2");
        Check.Json("""["Game.cs"]""", (await Next("swapped"))["changed"]);
        await Running(page, 2);
        // The paused page shows the new game at the very tick it had, still paused, without loading again.
        await Same(page, before);
        Check.That((await page.InnerTextAsync("#live")).Contains("Game.cs"));
        File.WriteAllText(Path.Combine(project, "Assets", "manifest.json"), """{ "materials": { "gate": "#ff8040" } }""");
        Edit(project, "RescueRange = 2", "RescueRange = 1 + (int)Assets.Load(typeof(ProjectGame).Assembly).Material(\"gate\").X");
        Edit(project, "const int RescueRange", "static readonly int RescueRange");
        Check.Json("""["Assets/manifest.json","Game.cs"]""", (await Next("swapped"))["changed"]);
        await Running(page, 3);
        await Same(page, before);
        // A page opened now starts with the newest code and assets.
        var late = await Open(browser, url, errors);
        await Running(late, 3);
        await late.CloseAsync();

        // A changed project file needs a new page, which returns to the tick.
        var file = Path.Combine(project, "Game.csproj");
        File.WriteAllText(file, File.ReadAllText(file).Replace("</Project>", "<!-- Edited --></Project>"));
        await Next("built");
        await Running(page, 4);
        Check.That(await page.EvaluateAsync<bool>("window.kept === undefined"), "the page did not load again");
        await page.EvaluateAsync("() => { window.kept = true; }");
        await Same(page, before);
        if (output != null) await page.ScreenshotAsync(new() { Path = Path.Combine(output, "live.png") });
        await page.ClickAsync("#play");

        Edit(project, "RescueRange = 1 +", "RescueRange = oops +");
        var failed = (string)(await Next("failed"))["error"]!;
        Check.That(failed.Contains("Game.cs(") && failed.Contains("oops") && !failed.Contains(project), failed);
        await page.WaitForSelectorAsync("#live[data-status=failed] pre");
        Check.That((await page.InnerTextAsync("#live pre")).Contains("oops"));
        var running = await page.EvaluateAsync<int>("window.mantisRenderer.frames");
        await page.WaitForFunctionAsync($"window.mantisRenderer.frames > {running + 5}");

        // Undoing the edit needs no build and clears the message.
        Edit(project, "RescueRange = oops +", "RescueRange = 1 +");
        await page.WaitForSelectorAsync("#live[data-status=ready]");
        // A game that compiles but cannot start never replaces the running one.
        Edit(project, "\"gate\"", "\"door\"");
        await Next("swapped");
        Check.That(((string)(await Next("failed"))["error"]!).Contains("door"));
        await page.WaitForSelectorAsync("#live[data-status=failed]");
        await page.WaitForFunctionAsync($"window.mantisRenderer.frames > {await page.EvaluateAsync<int>("window.mantisRenderer.frames") + 5}");
        Edit(project, "\"door\"", "\"gate\"");
        Check.Equal(6, (int)(await Next("swapped"))["revision"]!);
        await Running(page, 6);
        Check.That(await page.EvaluateAsync<bool>("window.kept"), "the page loaded again after a code edit");
        Check.That(errors.Count == 0, string.Join('\n', errors));

        using var client = new HttpClient();
        Check.Equal(HttpStatusCode.NotFound, (await client.GetAsync(url + "%2e%2e/%2e%2e/%2e%2e/%2e%2e/Game.cs")).StatusCode);
        client.DefaultRequestHeaders.Host = "example.com";
        Check.That((await client.GetAsync(url)).StatusCode != HttpStatusCode.OK);
    }
    finally
    {
        live.Kill(entireProcessTree: true);
        live.WaitForExit();
    }
}

async Task Host(IBrowser browser, string project, string site)
{
    var update = site + "-update.json";
    JsonNode Build(string note)
    {
        var result = Command.Run("dotnet", [Repo.Cli, "live", "--project", project, "--out", site, "--update", update, "--note", note],
            environment: environment);
        Check.That(result.Code == 0, result.Error);
        return JsonNode.Parse(result.Output)!;
    }
    // Random bytes, so no pack or transfer shrinks them.
    var padding = new byte[30_000_000];
    new Random(1).NextBytes(padding);
    File.WriteAllBytes(Path.Combine(project, "Assets", "padding.bin"), padding);
    var first = await Task.Run(() => Build("First </script> build"));
    var files = first["changed"]!.AsArray().Select(f => (string)f!).ToArray();
    Check.That(files.Contains("assets/core.mpak.0.bin") && files.Contains("assets/core.mpak.1.bin") && !files.Contains("assets/core.mpak"));
    Check.That(files.All(f => !f.StartsWith('_') && new FileInfo(Path.Combine(site, f)).Length <= 24 * 1024 * 1024));

    await using var server = await StaticSite.Start(site);
    var errors = new List<string>();
    // Stand in for the store of a Claude artifact. `send` delivers a document to the open page.
    var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 960, Height = 600 } });
    await context.AddInitScriptAsync("""
        window.claude = { use: async name => name !== 'db' ? null : { doc: path => ({ onSnapshot(next) {
            const read = data => ({ exists: !!data, data: () => data, metadata: { fromCache: false } });
            window.send = text => { localStorage.setItem(path, text); next(read(JSON.parse(text))); };
            setTimeout(() => next(read(JSON.parse(localStorage.getItem(path)))), 20);
            return () => {};
        } }) } };
        """);
    var page = await context.NewPageAsync();
    page.SetDefaultTimeout(120_000);
    page.PageError += (_, error) => errors.Add(error);
    await page.GotoAsync(server.Url);
    await Running(page, 1);
    Check.That((await page.InnerTextAsync("#live")).Contains("First </script> build"));

    // A code edit leaves the hosted files alone and swaps into the open page.
    Edit(project, "RescueRange = 1", "RescueRange = 2");
    var small = await Task.Run(() => Build("Longer reach"));
    Check.Equal(update, (string?)small["update"]);
    Check.Equal(0, small["changed"]!.AsArray().Count);
    Check.That(new FileInfo(update).Length < 100_000);
    await page.EvaluateAsync("text => { window.kept = true; send(text); }", File.ReadAllText(update));
    await Running(page, 2);
    Check.That(await page.EvaluateAsync<bool>("window.kept") && (await page.InnerTextAsync("#live")).Contains("Longer reach"));
    // A page opened later finds the update in the store.
    await page.ReloadAsync();
    await Running(page, 2);

    // Another file needs a full build with the code edit in it.
    File.WriteAllText(Path.Combine(project, "Game.csproj"), File.ReadAllText(Path.Combine(project, "Game.csproj")) + "<!-- Edited -->");
    var second = await Task.Run(() => Build("New page"));
    Check.Equal(null, (string?)second["update"]);
    var changed = second["changed"]!.AsArray().Select(f => (string)f!).ToArray();
    Check.That(changed.Length == 3 && changed.Contains("index.html") && changed.Contains("framework/dotnet.js")
        && changed.Any(f => f.StartsWith("framework/Game.")), second);
    Check.Equal(1, second["removed"]!.AsArray().Count);
    // Static hosts replace the page. The update in the store belongs to the page before it.
    await page.ReloadAsync();
    await Running(page, 3);
    Check.That((await page.InnerTextAsync("#live")).Contains("New page"));
    Check.That(errors.Count == 0, string.Join('\n', errors));

    var foreign = Path.Combine(project, "Assets");
    Check.Equal(2, Command.Run("dotnet", [Repo.Cli, "live", "--project", project, "--out", foreign], environment: environment).Code);
    Check.That(File.Exists(Path.Combine(foreign, "manifest.json")));
}
