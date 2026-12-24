// Run the Tumble course on the CPU. Check that the figure falls down the stairs, falls again while it gets up, always
// recovers to a place where its collider fits, and that the shown pose never jumps. With --web, replay the course in
// WebAssembly too and compare every tick's rigid-body digest. The web run needs the wasm-tools workload and a browser.
// Usage: dotnet run tests/tumble-smoke.cs [-- --web]
// CI headless: Fall down stairs, interrupt the recovery and check who touches the world
#:project Support/Mantis.TestSupport.csproj
#:project ../samples/Tumble/Game.csproj
#:property PublishAot=false
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using MantisProject;

return await Check.Run(async () =>
{
    var game = new ProjectGame();
    var session = new GameSession(game);
    session.ConfigureCheckpoints(maxCount: 0);
    var digests = new List<string> { Digest(session.Snapshot()) };
    var modes = new List<(RagdollMode Mode, int From, int Falls)> { (RagdollMode.Animated, 0, 0) };
    float step = 0, penetration = 0, drift = 0;
    int limp = 0;
    while (session.Step())
    {
        var state = session.Snapshot();
        digests.Add(Digest(state));
        var figure = state["state"]!["figure"]!;
        step = MathF.Max(step, (float)(double)figure["largestStep"]!);
        bool down = game.Ragdoll.Mode == RagdollMode.Limp;
        // Exactly one of the two touches the world: the collider or the bodies.
        Check.Equal(!down, (bool)state["state"]!["collider"]!["enabled"]!);
        foreach (int body in game.Ragdoll.Bodies) Check.Equal(down, game.World[body].Enabled);
        if (game.Ragdoll.Mode != modes[^1].Mode) modes.Add((game.Ragdoll.Mode, (int)game.Tick, (int)figure["falls"]!));
        if (!down)
        {
            var at = game.Motor.Feet + new Vector3(0, game.Motor.HalfSize.Y, 0);
            foreach (var s in Course.Solids)
            {
                var gap = Vector3.Abs(at - s.Center) - s.HalfSize - game.Motor.HalfSize;
                Check.That(MathF.Max(gap.X, MathF.Max(gap.Y, gap.Z)) > -.001f, $"tick {game.Tick}: the collider at {game.Motor.Feet} overlaps {s}");
            }
            continue;
        }
        limp++;
        penetration = MathF.Max(penetration, game.World.Stats.MaxPenetration);
        for (int j = 0; j < game.World.JointCount; j++) drift = MathF.Max(drift, game.World.Joint(j).Drift);
        foreach (int body in game.Ragdoll.Bodies)
            foreach (var s in Course.Solids)
            {
                var inside = Vector3.Abs(game.World[body].CenterOfMass - s.Center) - s.HalfSize;
                Check.That(MathF.Max(inside.X, MathF.Max(inside.Y, inside.Z)) > 0, $"tick {game.Tick}: body {body} is inside {s}");
            }
    }
    foreach (var (mode, from, falls) in modes) Console.WriteLine($"tick {from,5}: {mode} after {falls} falls");
    Console.WriteLine($"{limp} limp ticks. Largest joint movement {step:0.000} m per tick, penetration {penetration:0.000} m, joint gap {drift:0.000} m.");

    // Three falls and three recoveries.
    Check.Equal(3, modes.Count(m => m.Mode == RagdollMode.Limp));
    Check.Equal(3, modes.Count(m => m.Mode == RagdollMode.Rising));
    Check.That(step < .3f, step);
    Check.That(penetration < .12f, penetration);
    Check.That(drift < .12f, drift);
    // The last throw lands while the clip of the second recovery still plays.
    int second = modes.FindLastIndex(m => m.Mode == RagdollMode.Rising && m.Falls == 2), third = modes.FindIndex(m => m.Mode == RagdollMode.Limp && m.Falls == 3);
    Check.That(modes[third].From - modes[second].From is > 20 and < 138, (modes[second], modes[third]));
    // Down the stairs, back up, and home at the end of the landing.
    Check.That(modes.Any(m => m.Mode == RagdollMode.Rising && m.Falls == 1), "no first recovery");
    Check.That(game.Motor.Grounded && game.Motor.Feet.Z > Course.End - .1f && game.Motor.Feet.Y > 1, game.Motor.Feet);
    Check.Equal("move", (string?)session.Snapshot()["state"]!["figure"]!["clip"]);

    if (args.Contains("--web")) await Web(digests);
});

static string Digest(JsonObject frame) => (string)frame["state"]!["world"]!["digest"]!;

static async Task Web(List<string> digests)
{
    using var scratch = new RenderProbe.Scratch("mantis-tumble-");
    var result = Command.Run("dotnet", [Repo.Cli, "export", "web", "--out", Path.Combine(scratch.Path, "play"), "--project", Path.Combine(Repo.Root, "samples", "Tumble")],
        environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(900));
    Check.That(result.Code == 0, (result.Output, result.Error));
    await using var server = await StaticSite.Start(scratch.Path);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync();
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    await page.GotoAsync($"{server.Url}play/?tick=0");
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    var found = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const read = () => JSON.parse(game.Snapshot()).state.world.digest
            const digests = [read()]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                digests.push(read())
            }
            return JSON.stringify(digests)
        }
        """, digests.Count - 1))!.AsArray();
    Check.That(errors.Count == 0, string.Join('\n', errors));
    int differs = Enumerable.Range(0, digests.Count).FirstOrDefault(i => (string?)found[i] != digests[i], -1);
    Check.That(differs < 0, $"The browser differs from tick {differs}.");
    Console.WriteLine($"Matched {digests.Count} tick digests in Chromium WebAssembly.");
}
