// Export one project for the browser with separate asset files, with asset packs and with embedded assets. The
// separate files and the packs of the town group arrive only when the game loads that group, and all three pages
// report the same assets. A damaged file is fetched again, and a second visit takes every file from the cache.
// Then draw one tick of Threshold with streamed textures and with embedded ones, which must match exactly. The page
// also loses its graphics device: it draws the same picture on a new one, and says so when no device lasts.
// Usage: dotnet run tests/packs-web-smoke.cs
// CI web: Load separate asset files and packs in the browser and match the embedded export
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-packs-web-");
    string project = Path.Combine(scratch.Path, "Lantern");
    string Invoke(params object[] arguments)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. arguments], scratch.Path, timeout: TimeSpan.FromMinutes(15), unset: ["MANTIS_ROOT"]);
        Check.That(result.Code == 0, (string.Join(' ', arguments), result.Code, result.Output, result.Error));
        return result.Output;
    }
    Invoke("new", project);
    string game = Path.Combine(project, "Game.cs");
    string source = File.ReadAllText(game);
    const string draw = "public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>";
    Check.That(source.Contains(draw), "the template's Draw changed");
    // The game starts the town group from Draw and logs once it is ready. It never blocks the page's thread.
    File.WriteAllText(game, source.Replace(draw, """
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) { Probe.Poll(); return DrawHarbor(is3D, aspect, yaw, blend); }
            private static class Probe
            {
                private static readonly Assets Core = Assets.Load(typeof(ProjectGame).Assembly);
                private static AssetLoad? _town;
                private static bool _reported;
                internal static void Poll()
                {
                    _town ??= Core.LoadGroup("town");
                    if (_reported || !_town.Task.IsCompleted) return;
                    _reported = true;
                    Console.WriteLine(_town.IsCompleted
                        ? $"mantis-packs {Core.Source} {_town.Assets.Mesh("hut").Vertices.Length} {_town.Progress} {Core.Groups.Count}"
                        : $"mantis-packs failed {_town.Task.Exception?.GetBaseException().Message}");
                    Core.FetchAhead("coast");
                }
            }
            private Scene DrawHarbor(bool is3D, float aspect, float yaw, float blend) =>
        """));
    string assets = Path.Combine(project, "Assets");
    Directory.CreateDirectory(Path.Combine(assets, "town"));
    File.WriteAllText(Path.Combine(assets, "town", "hut.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\nf 1 2 3\nf 1 2 4\n");
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!.AsObject();
    // An assembly grows in steps of 512 bytes, so the size check below needs an asset larger than that.
    Directory.CreateDirectory(Path.Combine(assets, "coast"));
    File.WriteAllText(Path.Combine(assets, "coast", "pier.obj"), "v 0 0 0\nv 2 0 0\nv 0 1 0\nf 1 2 3\n# " + new string('-', 4096) + "\n");
    manifest["meshes"] = new JsonObject { ["hut"] = "town/hut.obj", ["pier"] = "coast/pier.obj" };
    File.WriteAllText(Path.Combine(assets, "manifest.json"), manifest.ToJsonString());
    File.WriteAllText(Path.Combine(assets, "packs.json"), """{ "groups": { "town": ["town/"], "coast": ["coast/"] } }""");

    Directory.CreateDirectory(Path.Combine(assets, "fonts"));
    File.WriteAllText(Path.Combine(assets, "fonts", "OFL.txt"), "The font's license");

    var separate = JsonNode.Parse(Invoke("export", "web", "--project", project, "--out", Path.Combine(project, "separate"), "--no-aot"))!;
    Check.Equal("files", (string?)separate["assets"]);
    var packed = JsonNode.Parse(Invoke("export", "web", "--project", project, "--out", Path.Combine(project, "packed"), "--no-aot", "--assets", "packs"))!;
    Check.Equal("packs", (string?)packed["assets"]);
    Check.That(File.Exists(Path.Combine(project, "packed", "assets", "core.mpak")) && File.Exists(Path.Combine(project, "packed", "assets", "town.mpak")), packed);
    var embedded = JsonNode.Parse(Invoke("export", "web", "--project", project, "--out", Path.Combine(project, "embedded"), "--no-aot", "--assets", "embedded"))!;
    Check.Equal("embedded", (string?)embedded["assets"]);
    foreach (string site in new[] { "separate", "packed", "embedded" })
        Check.Equal("The font's license", File.ReadAllText(Path.Combine(project, site, "licenses", "Assets", "fonts", "OFL.txt")));
    Check.That(!Directory.Exists(Path.Combine(project, "embedded", "assets")), "an embedded export wrote packs");
    // The packed game assembly must not carry the assets, and the embedded one must.
    long Size(string site) => Directory.GetFiles(Path.Combine(project, site, "_framework"), "Game*.wasm").Sum(f => new FileInfo(f).Length);
    Check.That(Size("embedded") >= Size("packed") + 4096, (Size("embedded"), Size("packed")));

    await using var server = await StaticSite.Start(project);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    foreach (var (site, expected) in new[] { ("separate", "mantis-packs files 6 1 2"), ("packed", "mantis-packs packs 6 1 2"), ("embedded", "mantis-packs embedded 6 1 2") })
    {
        var page = await browser.NewPageAsync();
        page.SetDefaultTimeout(90000);
        var errors = Browser.Errors(page);
        var requests = new List<string>();
        var lines = new List<string>();
        page.Request += (_, request) => { lock (requests) requests.Add(new Uri(request.Url).AbsolutePath); };
        page.Console += (_, message) => { if (message.Text.StartsWith("mantis-packs", StringComparison.Ordinal)) lock (lines) lines.Add(message.Text); };
        await page.GotoAsync(server.Url + site + "/index.html");
        await page.WaitForFunctionAsync("document.body.dataset.ready === 'true'");
        for (int i = 0; i < 300 && lines.Count == 0; i++) await Task.Delay(100);
        Check.Equal(expected, lines.FirstOrDefault());
        // Software WebGPU in some headless containers loses its device mid-run, on main as well. Packs don't draw.
        var unexpected = errors.Where(e => !e.Contains("evice lost", StringComparison.Ordinal)).ToArray();
        if (unexpected.Length < errors.Count) Console.WriteLine($"{site}: ignored {errors.Count - unexpected.Length} WebGPU device-loss messages.");
        Check.That(unexpected.Length == 0, site + ": " + string.Join(" | ", unexpected));
        string[] fetched;
        lock (requests) fetched = requests.Where(r => r.EndsWith(".mpak", StringComparison.Ordinal)).ToArray();
        Check.Equal(site == "packed" ? $"/{site}/assets/core.mpak,/{site}/assets/town.mpak" : "",
            string.Join(',', fetched));
        if (site == "separate")
        {
            // The hut and the pier are the last files, because only LoadGroup and FetchAhead ask for them.
            await page.WaitForFunctionAsync("window.mantisAssets.ahead === 1");
            string index = Directory.GetFiles(Path.Combine(project, site, "assets"), "*.json").Single();
            var files = JsonNode.Parse(File.ReadAllText(index))!["files"]!.AsArray();
            string hut = (string)files.Single(f => (string?)f!["path"] == "town/hut.obj")!["file"]!;
            string pier = (string)files.Single(f => (string?)f!["path"] == "coast/pier.obj")!["file"]!;
            lock (requests) fetched = requests.Where(r => r.EndsWith(".bin", StringComparison.Ordinal)).ToArray();
            Check.Equal(files.Count, fetched.Length);
            Check.Equal($"/{site}/assets/{hut}", fetched[^2]);
            Check.Equal($"/{site}/assets/{pier}", fetched[^1]);
            // A second visit asks the server for no asset.
            await page.ReloadAsync();
            await page.WaitForFunctionAsync("document.body.dataset.ready === 'true' && window.mantisAssets.ahead === 1 && window.mantisAssets.files === " + (files.Count - 1));
            Check.Equal(files.Count, await page.EvaluateAsync<int>(
                "performance.getEntriesByType('resource').filter(e => e.name.endsWith('.bin') && e.transferSize === 0).length"));
            // The first answer for the hut is damaged. The page asks again.
            int asked = 0;
            await page.RouteAsync("**/" + hut, route => asked++ == 0 ? route.FulfillAsync(new() { BodyBytes = [1, 2, 3] }) : route.ContinueAsync());
            await page.ReloadAsync();
            await page.WaitForFunctionAsync("document.body.dataset.ready === 'true' && window.mantisAssets.ahead === 1 && window.mantisAssets.files === " + (files.Count - 1));
            Check.Equal(2, asked);
        }
        await page.CloseAsync();
    }

    string threshold = Path.Combine(Repo.Root, "samples", "Threshold");
    var frames = new List<byte[]>();
    foreach (string kind in (string[])["files", "embedded"])
    {
        Invoke("export", "web", "--project", threshold, "--out", Path.Combine(project, "threshold-" + kind), "--no-aot", "--assets", kind);
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
        page.SetDefaultTimeout(180000);
        await page.GotoAsync(Browser.Capture($"{server.Url}threshold-{kind}/index.html?tick=60"));
        await page.WaitForFunctionAsync("document.body.dataset.ready === 'true'");
        frames.Add(await Browser.FramePng(page));
        if (kind == "files")
            Check.That(await page.EvaluateAsync<bool>("(({ expected, applied, missed }) => expected > 0 && applied === expected && missed === 0)(window.mantisAssets.textures)"),
                await page.EvaluateAsync<string>("JSON.stringify(window.mantisAssets)"));
        if (kind == "files") await LoseDevice(page, frames[0]);
        await page.CloseAsync();
    }
    Check.That(frames[0].AsSpan().SequenceEqual(frames[1]), "Threshold with streamed textures differs from the embedded build");
    Console.WriteLine("Separate files and packs loaded the town on LoadGroup and matched the embedded page. Streamed textures drew the embedded picture, also on a new graphics device.");
});

static async Task LoseDevice(IPage page, byte[] expected)
{
    // The new renderer has the sharper texture levels without another download.
    int files = await page.EvaluateAsync<int>("window.mantisAssets.files");
    for (int times = 1; times <= 2; times++)
    {
        var again = await Browser.FrameAfter(page, () => page.EvaluateAsync("window.mantisRenderer.loseDevice()"));
        Check.Equal(times, await page.EvaluateAsync<int>("window.mantisRenderer.restores"));
        Check.That(again.AsSpan().SequenceEqual(expected), $"the picture differs on device {times + 1}");
    }
    Check.Equal(files, await page.EvaluateAsync<int>("window.mantisAssets.files"));
    Check.Equal(0, await page.Locator("#notice.error").CountAsync());
    // A page that loses three devices within a minute gives up and says what to do. A slow computer may take longer than
    // that for the pictures above, so lose more of them here, without a picture in between.
    for (int times = 3; times <= 5 && await page.Locator("#notice.error").CountAsync() == 0; times++)
    {
        await page.EvaluateAsync("window.mantisRenderer.loseDevice()");
        await page.WaitForFunctionAsync("n => window.mantisRenderer.restores >= n || document.querySelector('#notice.error') !== null", times);
    }
    await page.WaitForSelectorAsync("#notice.error");
    Check.That((await page.Locator("#notice").InnerTextAsync()).Contains("Reload the page"), await page.Locator("#notice").InnerTextAsync());
}
