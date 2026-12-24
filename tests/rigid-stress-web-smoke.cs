// PHYS-01, PHYS-02 and PHYS-06. Run every rigid-body stress scene on the CPU, then replay all of them in WebAssembly.
// The browser must match every tick's digest and query answers and every scene's save bytes exactly. Prints the WebAssembly cost per tick.
// Usage: dotnet run tests/rigid-stress-web-smoke.cs
// CI physics: Replay every rigid-body stress scene in WebAssembly
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-rigid-");
    var project = Path.Combine(scratch.Path, "RigidStress");
    Directory.CreateDirectory(project);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "rigid-stress-fixture.cs"), Path.Combine(project, "Game.cs"));
    File.Copy(Path.Combine(Repo.Tests, "Support", "RigidStress.cs"), Path.Combine(project, "RigidStress.cs"));
    JsonNode Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project],
            environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var site = Path.Combine(scratch.Path, "site");
    Directory.CreateDirectory(site);
    var recording = Path.Combine(site, "run.json");
    var run = Cli("run", "--verify", "--expect-complete", "--save", recording);
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]!, run);
    var data = File.ReadAllBytes(recording);
    var frames = JsonNode.Parse(data)!["frames"]!.AsArray();
    var scenes = frames[^1]!["state"]!["done"]!.AsObject();
    Check.Equal(12, scenes.Count);
    Check.Equal(12, frames[^1]!["state"]!["saves"]!.AsObject().Count);
    foreach (var (name, scene) in scenes)
    {
        Check.That((int)scene!["tunneled"]! == 0, scene.ToJsonString());
        Console.WriteLine($"CPU {name} {scene.ToJsonString()}");
    }

    var trace = Path.Combine(site, Convert.ToHexStringLower(SHA256.HashData(data)) + ".json");
    File.Move(recording, trace);
    var export = Cli("export", "web", "--out", Path.Combine(site, "play"));
    await using var server = await StaticSite.Start(site);
    await Replay($"{server.Url}play/?tick=0&trace=../{Path.GetFileName(trace)}", frames, (bool?)export["aot"] == true);
});

static async Task Replay(string url, JsonArray frames, bool aot)
{
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());
    Check.That((await page.Locator("#check").InnerTextAsync()).Contains("Matches trace"));
    // Step the compiled loop directly, one tick at a time, and time each scene.
    var result = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const key = run => run.digest + ' ' + run.answers
            const digests = [key(JSON.parse(game.Snapshot()).state.run)]
            const cost = {}
            let scene = JSON.parse(game.Snapshot()).state.run.scene, ticks = []
            for (let i = 1; i <= last; i++) {
                const start = performance.now()
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                const elapsed = performance.now() - start
                const state = JSON.parse(game.Snapshot()).state.run
                digests.push(key(state))
                ticks.push(elapsed)
                if (state.scene !== scene || i === last) {
                    cost[scene] = ticks
                    scene = state.scene
                    ticks = []
                }
            }
            return JSON.stringify({ digests, cost, saves: JSON.parse(game.Snapshot()).state.saves })
        }
        """, frames.Count - 1))!;
    Check.That(errors.Count == 0, string.Join('\n', errors));
    var digests = result["digests"]!.AsArray();
    Check.Equal(frames.Count, digests.Count);
    for (int i = 0; i < frames.Count; i++)
        Check.That((string?)digests[i] == $"{frames[i]!["state"]!["run"]!["digest"]} {frames[i]!["state"]!["run"]!["answers"]}", (i, (string?)digests[i], frames[i]!["state"]!.ToJsonString()));
    Console.WriteLine($"Matched {frames.Count} tick digests and query answers exactly in Chromium WebAssembly ({(aot ? "AOT" : "interpreter")}).");
    Check.That(JsonNode.DeepEquals(result["saves"], frames[^1]!["state"]!["saves"]), result["saves"]!.ToJsonString());
    Console.WriteLine("Matched the save of every scene byte for byte.");
    foreach (var (scene, ticks) in result["cost"]!.AsObject())
    {
        var t = ticks!.AsArray().Select(n => (double)n!).Order().ToArray();
        Console.WriteLine($"WebAssembly {scene}: mean {t.Average():F3} ms, p95 {t[(int)(t.Length * .95)]:F3} ms, max {t[^1]:F3} ms per tick");
    }
}

static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
