// Export one project for the browser with asset packs and with embedded assets. The packed page fetches core.mpak
// before the game starts and town.mpak only when the game loads that group, and both pages report the same assets.
// Usage: dotnet run tests/packs-web-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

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
                }
            }
            private Scene DrawHarbor(bool is3D, float aspect, float yaw, float blend) =>
        """));
    string assets = Path.Combine(project, "Assets");
    Directory.CreateDirectory(Path.Combine(assets, "town"));
    File.WriteAllText(Path.Combine(assets, "town", "hut.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\nf 1 2 3\nf 1 2 4\n");
    var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, "manifest.json")))!.AsObject();
    manifest["meshes"] = new JsonObject { ["hut"] = "town/hut.obj" };
    File.WriteAllText(Path.Combine(assets, "manifest.json"), manifest.ToJsonString());
    File.WriteAllText(Path.Combine(assets, "packs.json"), """{ "groups": { "town": ["town/"] } }""");

    var packed = JsonNode.Parse(Invoke("export", "web", "--project", project, "--out", Path.Combine(project, "packed"), "--no-aot"))!;
    Check.Equal("packs", (string?)packed["assets"]);
    Check.That(File.Exists(Path.Combine(project, "packed", "assets", "core.mpak")) && File.Exists(Path.Combine(project, "packed", "assets", "town.mpak")), packed);
    var embedded = JsonNode.Parse(Invoke("export", "web", "--project", project, "--out", Path.Combine(project, "embedded"), "--no-aot", "--assets", "embedded"))!;
    Check.Equal("embedded", (string?)embedded["assets"]);
    Check.That(!Directory.Exists(Path.Combine(project, "embedded", "assets")), "an embedded export wrote packs");
    // The packed game assembly must not carry the assets, and the embedded one must.
    long Size(string site) => Directory.GetFiles(Path.Combine(project, site, "_framework"), "Game*.wasm").Sum(f => new FileInfo(f).Length);
    Check.That(Size("embedded") > Size("packed"), (Size("embedded"), Size("packed")));

    await using var server = await StaticSite.Start(project);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    foreach (var (site, expected) in new[] { ("packed", "mantis-packs packs 6 1 1"), ("embedded", "mantis-packs embedded 6 1 1") })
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
        await page.CloseAsync();
    }
    Console.WriteLine("The packed page fetched core.mpak at start and town.mpak on LoadGroup; the embedded page matched it.");
});
