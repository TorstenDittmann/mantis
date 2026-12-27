// GEO-01. Build every kind of shape and roll a ball down a swept gutter, then repeat it in WebAssembly. Meshes, tangents,
// detail levels, collider parts and each tick of the physics must have the same bits.
// Usage: dotnet run tests/solids-smoke.cs
// CI physics: Build every shape in WebAssembly and roll a ball down a swept gutter
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-solids-");
    var project = Path.Combine(scratch.Path, "Solids");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "solids-fixture.cs"), Path.Combine(project, "Game.cs"));
    // Solid letters need a font.
    File.Copy(Path.Combine(Repo.Tests, "fixtures", "fonts", "NotoSans-Regular.ttf"), Path.Combine(project, "Assets", "letters.ttf"));
    File.WriteAllText(Path.Combine(project, "Assets", "manifest.json"), """{ "fonts": { "letters": "letters.ttf" } }""");
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root },
            timeout: options[0] is "export" ? null : TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);
    var recording = Path.Combine(site, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]! && (int)run["tick"]! == 180, run);
    var data = File.ReadAllBytes(recording);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    Check.That(frames.Select(f => (int)f!["tick"]!).SequenceEqual(Enumerable.Range(0, 181)));
    var digests = frames.Select(f => (string)f!["state"]!["shape"]!["digest"]!).Where(d => d != "").ToArray();
    Check.That(digests.Length == (int)frames[0]!["state"]!["shape"]!["count"]! && digests.Distinct().Count() == digests.Length, digests.Length);
    Check.That((double)frames[^1]!["state"]!["ball"]!["along"]! > 4, "The ball did not roll.");
    Console.WriteLine($"Built {digests.Length} shapes on the CPU.");

    var trace = Path.Combine(site, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    Cli("export", "web", "--out", Path.Combine(site, "play"));
    await using var server = await StaticSite.Start(site);
    await Replay(Browser.Capture($"{server.Url}play/?tick=0&trace=../{Path.GetFileName(trace)}"), frames);
    Console.WriteLine("Matched every shape and every tick of the ball exactly in Chromium WebAssembly.");
});

static async Task Replay(string url, JsonArray frames)
{
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    page.SetDefaultTimeout(90000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    // The player verifies the pinned recording on load. Compare every tick here first, because this names the difference.
    var actual = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const frames = [JSON.parse(game.Snapshot())]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                frames.push(JSON.parse(game.Snapshot()))
                // Building shapes takes a while. Let the page draw and answer its GPU in between.
                await new Promise(resolve => setTimeout(resolve))
            }
            return JSON.stringify(frames)
        }
        """, frames.Count - 1))!.AsArray();
    Check.Equal(frames.Count, actual.Count);
    foreach (var (expected, got) in frames.Zip(actual))
        Check.That(JsonNode.DeepEquals(expected, got), (expected!["tick"], expected.ToJsonString(), got!.ToJsonString()));
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    Check.That((await page.Locator("#check").InnerTextAsync()).Contains("Matches trace"));
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
