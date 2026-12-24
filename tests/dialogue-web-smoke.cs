// STORY-01. Talk to an innkeeper on the CPU, then in WebAssembly, while the language on screen keeps changing. Choices,
// variables, words in both languages and the places of the text must match in every tick.
// Usage: dotnet run tests/dialogue-web-smoke.cs
// CI motion: Repeat a talk in WebAssembly while the language on screen changes
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-dialogue-");
    var project = Path.Combine(scratch.Path, "Dialogue");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Tests, "fixtures", "dialogue"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "fixtures", "fonts", "NotoSans-Regular.ttf"), Path.Combine(project, "Assets", "body.ttf"));
    File.Copy(Path.Combine(Repo.Tests, "dialogue-fixture.cs"), Path.Combine(project, "Game.cs"));
    var warnings = "";
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        warnings = result.Error;
        return JsonNode.Parse(result.Output)!;
    }
    const string Missing = "Texts in 'ru': 5 missing, shown in the fallback language: ask.leave, ask.night, ask.week, inn.again, inn.bye.";
    var texts = Cli("check")["texts"]!;
    Check.That((int)texts["missing"]!["ru"]! == 5 && (int)texts["missing"]!["en"]! == 0 && warnings.Contains(Missing), (texts.ToJsonString(), warnings));

    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);
    var recording = Path.Combine(site, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]! && (int)run["tick"]! == 600, run);
    var data = File.ReadAllBytes(recording);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    Check.That(frames.Select(f => (int)f!["tick"]!).SequenceEqual(Enumerable.Range(0, 601)));
    Check.That(((string)frames[^1]!["state"]!["events"]!["log"]!).Contains("key:room-1"), "The visitor never took a room.");
    Console.WriteLine($"CPU {frames[^1]!["state"]!.ToJsonString()}");

    var trace = Path.Combine(site, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    Cli("export", "web", "--out", Path.Combine(site, "play"));
    Check.That(warnings.Contains(Missing), ("The export did not report the missing translations.", warnings));
    await using var server = await StaticSite.Start(site);
    await Replay($"{server.Url}play/?tick=0&trace=../{Path.GetFileName(trace)}", frames);
    Console.WriteLine("Matched ticks 0 through 600 exactly in Chromium WebAssembly.");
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
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    Check.That((await page.Locator("#check").InnerTextAsync()).Contains("Matches trace"));
    // The player verifies the pinned recording on load. Step the compiled loop again directly.
    var actual = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const frames = [JSON.parse(game.Snapshot())]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                frames.push(JSON.parse(game.Snapshot()))
            }
            return JSON.stringify(frames)
        }
        """, frames.Count - 1))!.AsArray();
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Check.Equal(frames.Count, actual.Count);
    foreach (var (expected, got) in frames.Zip(actual))
        Check.That(JsonNode.DeepEquals(expected, got), (expected!["tick"], expected.ToJsonString(), got!.ToJsonString()));
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
