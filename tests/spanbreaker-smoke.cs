// Race Spanbreaker's recorded run on the CPU and in the web export, and compare every tick. Draw frames all along the
// course without a GPU, starting in the middle of the race too. Then break things on purpose: ride into traffic, roll
// off the broken span, pause, restart and change the level. Check that loading prepares every shader of the race.
// Usage: dotnet run tests/spanbreaker-smoke.cs [-- --headless] [--out DIR]
// --headless leaves out the shader check and the browser.
#:project Support/Mantis.TestSupport.csproj
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Numerics;
using System.Runtime.Loader;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-spanbreaker-");
    var project = Path.Combine(Repo.Root, "samples", "Spanbreaker");
    var trace = Path.Combine(scratch.Path, "race.json");
    var site = Path.Combine(scratch.Path, "site");
    void Cli(params object[] options)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. options, "--project", project], timeout: TimeSpan.FromSeconds(900));
        Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
    }
    Cli("run", "--verify", "--expect-complete", "--save", trace);
    JsonNode[] states = [.. JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray().Select(f => f!["state"]!)];
    int last = states.Length - 1;
    Check.Equal("Escape", (string?)states[last]["phase"]);
    // The recorded rider once followed a row of cars for two minutes instead of going around it.
    Check.That(last < 60 * 200, last);
    var type = new AssemblyLoadContext("Spanbreaker").LoadFromAssemblyPath(Path.Combine(project, "obj/mantis/headless/bin/Release/net11.0/Game.dll"))
        .GetType("MantisProject.ProjectGame", true)!;
    CommandGame Start()
    {
        var game = (CommandGame)Activator.CreateInstance(type)!;
        game.Reset();
        return game;
    }
    var run = Start().CommandReplay.Inputs.ToArray().Select(i => i.Input).ToArray();

    // Four riders start drawing at different places, so that no frame depends on an earlier one.
    int[] drawn = new int[4];
    Parallel.For(0, 4, part =>
    {
        var game = Start();
        int from = last * part / 4, until = last * (part + 1) / 4;
        while (game.Tick < until)
        {
            Check.That(game.StepCommand(run[game.Tick]), game.Tick);
            if (game.Tick <= from || game.Tick % 9 != 0) continue;
            var scene = game.Draw(true, 16f / 9, 0, .5f);
            Check.That(RenderGraph.ForScene(scene) != null && scene.Batches.Count > 40, (game.Tick, scene.Batches.Count));
            drawn[part]++;
        }
    });
    Console.WriteLine($"Raced {last} ticks and prepared {drawn.Sum()} frames.");

    static PlayerCommand Hold(double steer, double drive, PlayerButtons held = 0, PlayerButtons pressed = 0) => new(steer, drive, Held: held | pressed, Pressed: pressed);
    static void Ride(CommandGame game, int ticks, PlayerCommand command, HashSet<string>? heard = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            Check.That(game.StepCommand(command with { Pressed = i == 0 ? command.Pressed : 0 }), game.Tick);
            foreach (var item in game.Events) heard?.Add(item.Kind);
        }
    }
    static double Number(CommandGame game, string name) => (double)JsonNode.Parse(game.State.ToJsonString())![name]!;
    static string Phase(CommandGame game) => (string)game.State["phase"]!;

    // Full throttle and closed eyes.
    var blind = Start();
    HashSet<string> heard = [];
    Ride(blind, 30, Hold(0, 0));
    Ride(blind, 1, Hold(1, 0));
    Ride(blind, 1, Hold(0, 0));
    Check.Equal(2, (int)blind.State["level"]!);
    Ride(blind, 1, Hold(0, 0, pressed: PlayerButtons.Jump));
    Check.Equal("Grid", Phase(blind));
    Ride(blind, 219, Hold(0, 1));
    Check.Equal("Grid", Phase(blind));
    var onGrid = blind.Draw(true, 16f / 9, 0, 1).ViewProjection;
    Ride(blind, 1, Hold(0, 1));
    Check.Equal("Race", Phase(blind));
    var start = blind.Draw(true, 16f / 9, 0, 1);
    Check.That(onGrid == start.ViewProjection, "the view jumps when the lights change");
    var rain = start.Batches.Single(b => b.Id == "rain");
    Check.That(rain.Instances.Length is > 0 and < 5600 && rain.Instances.Any(i => i.Color.W > .1f), "only visible rain should reach the race camera");
    Console.WriteLine($"Started without a camera cut and submitted {rain.Instances.Length} rain instances.");
    // Cycle through far and helmet view. Both grips must fit below the road and a
    // look back must restore the complete rider. Keep the same ten ticks of throttle.
    Ride(blind, 2, Hold(0, 1, pressed: PlayerButtons.Vault));
    Ride(blind, 2, Hold(0, 1, pressed: PlayerButtons.Vault));
    var inside = blind.Draw(true, 16f / 9, 0, 1);
    Check.That(inside.Batches.Any(b => b.Id == "rider") && !inside.Batches.Any(b => b.Id == "helmet"), "the helmet hid the gloves");
    var projection = inside.Batches.First(b => b.Id == "rider").Instances[0].Model * inside.ViewProjection;
    foreach (int side in new[] { -1, 1 })
    {
        // Grip position in bike space from BridgeWakes/Stunt.cs.
        var point = Vector4.Transform(new Vector4(1.102f, .634f, .331f * side, 1), projection);
        Check.That(point.W > 0 && side * point.X / point.W is > .1f and < .95f && point.Y / point.W is > -.95f and < -.25f, (side, point));
    }
    Ride(blind, 2, Hold(0, 1, held: PlayerButtons.Crouch));
    Check.That(blind.Draw(true, 16f / 9, 0, 1).Batches.Any(b => b.Id == "helmet"), "look back lost the rider");
    Ride(blind, 2, Hold(0, 1));
    Ride(blind, 2, Hold(0, 1, pressed: PlayerButtons.Vault));
    Ride(blind, 1100, Hold(0, 1), heard);
    Ride(blind, 400, Hold(1, 1), heard);
    Check.That((int)blind.State["crashes"]! > 0 && heard.IsSupersetOf(["scrape", "crash", "respawn"]), blind.State.ToJsonString());
    Check.That(Number(blind, "s") > 700, "no crash ends the race");
    Ride(blind, 1, Hold(0, 0, pressed: PlayerButtons.Pause));
    double held = Number(blind, "time");
    Ride(blind, 60, Hold(0, 1));
    Check.Equal(held, Number(blind, "time"));
    Ride(blind, 1, Hold(0, 0, pressed: PlayerButtons.Pause));
    Ride(blind, 60, Hold(0, 1));
    Check.That(Number(blind, "time") > held, "the race goes on after a pause");
    Ride(blind, 1, Hold(0, 0, pressed: PlayerButtons.Reload));
    Check.That(Phase(blind) == "Grid" && (int)blind.State["crashes"]! == 0, "a restart lines everyone up again");

    // Brake before the gap on the second lap and on the last, then ride on.
    foreach (int lap in new[] { 2, 3 })
    {
        var slow = Start();
        int edge = Array.FindIndex(states, s => (int)s["lap"]! == lap && (double)s["x"]! > -160);
        while (slow.Tick < edge) slow.StepCommand(run[slow.Tick]);
        heard.Clear();
        while (!heard.Contains("fall"))
        {
            Check.That(Number(slow, "time") < 400 && Phase(slow) == "Race", (lap, slow.State.ToJsonString()));
            double speed = Number(slow, "speed");
            Ride(slow, 1, Hold(0, speed > 13 ? -1 : 1), heard);
        }
        Ride(slow, 100, Hold(0, 0), heard);
        Check.That(heard.Contains("respawn") && !heard.Contains("finish") && Number(slow, "y") >= 0, (lap, slow.State.ToJsonString()));
        if (lap < 3) continue;
        for (int i = 0; i < 1200 && Phase(slow) == "Race"; i++) Ride(slow, 1, Hold(0, 1), heard);
        Check.That(heard.Contains("finish"), slow.State.ToJsonString());
    }
    Console.WriteLine("Crashed, scraped, fell on two laps, paused, restarted and finished.");
    if (args.Contains("--headless")) return;

    // Hosts prepare the race's looks while loading. No later moment may need a shader they did not see.
    int[] late = new int[2];
    Parallel.For(0, late.Length, part =>
    {
        var game = (Mantis.Game.Game)Start();
        using var host = new NativeHost(160, 90, true, "Spanbreaker", "auto");
        game.Output = new(160, 90);
        int known = 0;
        foreach (var scene in game.Looks(true, 16f / 9)) known = host.Prepare(scene);
        Check.That(known is > 30 and < 100, known);
        while (game.Tick < last * (part + 1) / late.Length)
        {
            ((CommandGame)game).StepCommand(run[game.Tick]);
            if (game.Tick < last * part / late.Length || game.Tick % 25 != 0) continue;
            int needed = host.Prepare(game.Draw(true, 16f / 9, 0, .5f));
            Check.That(needed == known, $"Tick {game.Tick} needs {needed - known} shaders that Looks leaves out.");
        }
        late[part] = known;
    });
    Console.WriteLine($"Prepared {late[0]} shaders while loading and needed no other in the whole race.");

    Cli("export", "web", "--no-aot", "--out", site);
    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
    page.SetDefaultTimeout(600000);
    var errors = Browser.Errors(page);
    int look = Array.FindIndex(states, s => (int)s["lap"]! == 3 && (double)s["x"]! > -60);
    await Browser.OpenReplay(page, server.Url, args, look, "leap.png");
    var web = JsonNode.Parse(await page.EvaluateAsync<string>("""
        async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            game.Seek(0)
            const states = []
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                if (i % 5 === 0 || i === last) states.push([i, JSON.parse(game.Snapshot()).state])
            }
            return JSON.stringify(states)
        }
        """, last))!.AsArray();
    foreach (var item in web)
    {
        int tick = (int)item![0]!;
        Check.That(JsonNode.DeepEquals(item[1], states[tick]), (tick, item[1]!.ToJsonString(), states[tick].ToJsonString()));
    }
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine($"Matched the race in Chromium WebAssembly up to tick {last}.");
});
