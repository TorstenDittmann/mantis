// WORLD-07. Check fast swept contacts analytically, then replay every tick in WebAssembly.
// Usage: dotnet run tests/physics-web-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-contacts-");
    var project = Path.Combine(scratch.Path, "FastContacts");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "physics-web-fixture.cs"), Path.Combine(project, "Game.cs"));
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(300));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);
    var recording = Path.Combine(site, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]! && (int)run["tick"]! == 60, run);
    var data = File.ReadAllBytes(recording);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    Check.That(frames.Select(f => (int)f!["tick"]!).SequenceEqual(Enumerable.Range(0, 61)));
    foreach (var frame in frames.Skip(1))
        CheckContacts(frame!);
    Console.WriteLine("Passed 180 high-speed contacts on the CPU.");

    var trace = Path.Combine(site, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    Cli("export", "web", "--out", Path.Combine(site, "play"));
    await using var server = await StaticSite.Start(site);
    await Replay($"{server.Url}play/?tick=0&trace=../{Path.GetFileName(trace)}", frames);
    Console.WriteLine("Matched ticks 0 through 60 exactly in Chromium WebAssembly.");
});

static void CheckContacts(JsonNode frame)
{
    var tick = (int)frame["tick"]!;
    var origin = (Math.Floor((tick - 1) / 6.0) - 5) / 4;
    var axis = (tick - 1) / 2 % 3;
    var sign = tick % 2 == 1 ? 1 : -1;

    double[] Vector(double along, double tangent = 0)
    {
        var v = new double[3];
        v[axis] = sign * along;
        v[(axis + 1) % 3] = tangent;
        return v;
    }

    void Case(string name, double[] normal, double speed, params (string Field, double[] Expected)[] results)
    {
        var actual = frame["state"]![name]!;
        var text = (tick, name, actual.ToJsonString());
        var got = actual["normal"]!.AsArray().Select(n => (double)n!).ToArray();
        Check.That((bool)actual["hit"]! && got.SequenceEqual(normal), text);
        Check.That((bool)actual["blocked"]! == (axis != 1) && (bool)actual["grounded"]! == (normal[1] > 0), text);
        Check.That((double)actual["impact"]! == speed, text);
        foreach (var (field, expected) in results)
        {
            var values = actual[field]!.AsArray().Select(n => (double)n!).ToArray();
            Check.That(values.Length == expected.Length && values.Zip(expected).All(p => Math.Abs(p.First - p.Second) <= 1e-5),
                (tick, name, field, string.Join(',', expected), actual.ToJsonString()));
        }
    }

    // The equal masses stop at contact. In the 1:3 elastic case both separate
    // at 240 m/s, moving another two metres each during the remaining half-tick.
    Case("crossing", Vector(-1), 960, ("a", Vector(origin - .125)), ("b", Vector(origin + .125)), ("va", Vector(0)), ("vb", Vector(0)));
    Case("bounce", Vector(-1), 480, ("a", Vector(origin - 2.125)), ("b", Vector(origin + 2.125)), ("va", Vector(-240)), ("vb", Vector(240)));
    Case("push", Vector(1), 480, ("a", Vector(origin + 4, 1)), ("va", Vector(480, 60)));
}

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
    // The player verifies the pinned recording on load. Exercise the compiled
    // physics loop again directly, independent of animation-frame scheduling.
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
