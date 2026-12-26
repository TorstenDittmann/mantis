// Export a game with its own TouchButtons for players and use it on an emulated phone: its buttons and no others, a
// new set when the game changes them, the stick under the left thumb, and looking around with the rest.
// Usage: dotnet run tests/touch-buttons-smoke.cs [-- PICTURES]
// CI web: Play a web export with the game's own touch buttons
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Microsoft.Playwright;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-touch-buttons-");
    var project = Path.Combine(scratch.Path, "Fans");
    Directory.CreateDirectory(Path.Combine(project, "Assets"));
    foreach (var file in new[] { "Game.csproj", "Assets/manifest.json" })
        File.Copy(Path.Combine(Repo.Root, "templates", "game", file), Path.Combine(project, file));
    File.WriteAllText(Path.Combine(project, "Game.cs"), """
        using System.Numerics;
        using System.Text.Json.Nodes;
        using Mantis.Core;
        using Mantis.Game;
        using Mantis.Rendering;

        namespace MantisProject;

        // Jump swaps the buttons, as entering a vehicle would.
        public sealed class ProjectGame : CommandGame
        {
            private static readonly IReadOnlyList<TouchButton> OnFoot = [new("Jump", "Fan"), new("Aim", "Look")];
            private static readonly IReadOnlyList<TouchButton> Driving = [new("Use", "Leave")];
            private bool _driving;
            private int _paused, _ran;
            private double _x, _y, _look;

            public override string Title => "Fans";
            public override bool EscapePauses => true;
            public override bool IsComplete => false;
            public override IReadOnlyList<TouchButton> TouchButtons => _driving ? Driving : OnFoot;
            public override Replay<PlayerCommand> CommandReplay { get; } = new([]);
            public override JsonObject State => new() { ["driving"] = _driving, ["paused"] = _paused, ["ran"] = _ran, ["x"] = _x, ["y"] = _y, ["look"] = _look };

            protected override void OnReset() => (_driving, _paused, _ran, _x, _y, _look) = (false, 0, 0, 0, 0, 0);

            protected override void OnCommand(PlayerCommand command)
            {
                if ((command.Pressed & PlayerButtons.Jump) != 0) _driving = true;
                if ((command.Pressed & PlayerButtons.Use) != 0) _driving = false;
                if ((command.Pressed & PlayerButtons.Pause) != 0) _paused++;
                if ((command.Held & PlayerButtons.Sprint) != 0) _ran++;
                (_x, _y) = (command.MoveX, command.MoveY);
                _look += command.LookX;
            }

            public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
        }
        """);
    var site = Path.Combine(scratch.Path, "site");
    var export = Command.Run("dotnet", [Repo.Cli, "export", "web", "--player", "--no-aot", "--project", project, "--out", site],
        environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }, timeout: TimeSpan.FromSeconds(300));
    Check.That(export.Code == 0, (export.Output, export.Error));

    await using var server = await StaticSite.Start(site);
    var (playwright, browser) = await Browser.Launch();
    using var _ = playwright;
    await using var __ = browser;
    var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 390, Height = 844 }, HasTouch = true, IsMobile = true });
    page.SetDefaultTimeout(60000);
    var errors = Browser.Errors(page);
    await page.GotoAsync(server.Url);
    await page.WaitForSelectorAsync("body[data-ready], #notice.error");
    Check.That(await page.Locator("#notice.error").CountAsync() == 0, await page.Locator("#notice").InnerTextAsync());

    async Task Picture(string name)
    {
        if (args.Length == 0) return;
        Directory.CreateDirectory(args[0]);
        await page.ScreenshotAsync(new() { Path = Path.Combine(args[0], name + ".png") });
    }
    async Task Shown(params string[] labels)
    {
        await page.WaitForFunctionAsync("n => document.querySelectorAll('[data-buttons] button').length === n", labels.Length);
        var texts = await page.Locator(".touch button:visible, button.touch:visible").AllInnerTextsAsync();
        // The last one is the pause button, which has a picture.
        Check.That(texts.SequenceEqual([.. labels, ""]), string.Join(", ", texts));
    }
    async Task Until(string what, Func<JsonNode, bool> met)
    {
        JsonNode state = null!;
        for (var tries = 0; tries < 150; tries++)
        {
            state = JsonNode.Parse(await page.EvaluateAsync<string>("""
                async () => {
                    const runtime = getDotnetRuntime(0)
                    const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                    return Mantis.Web.Program.Snapshot()
                }
                """))!["state"]!;
            if (met(state)) return;
            await page.WaitForTimeoutAsync(100);
        }
        Check.That(false, $"Waited for {what}: {state.ToJsonString()}");
    }

    await Shown("Fan", "Look");
    foreach (var arrow in await page.Locator("[data-input]").AllAsync()) Check.That(!await arrow.IsVisibleAsync(), "An arrow shows beside the stick");
    await Picture("on-foot");
    // Where the stick rests, up to its right edge.
    var rest = (await page.Locator("[data-stick]").BoundingBoxAsync())!;
    var boxes = new List<LocatorBoundingBoxResult>();
    foreach (var button in await page.Locator("[data-buttons] button").AllAsync()) boxes.Add((await button.BoundingBoxAsync())!);
    Check.That(boxes.All(b => b.X > rest.X + rest.Width && b.X + b.Width <= 390 && b.Y + b.Height <= 844), "A button leaves the screen or covers the stick");

    // Several fingers at once need the protocol of the browser.
    var touch = await page.Context.NewCDPSessionAsync(page);
    Task Fingers(string type, params (int Id, double X, double Y)[] at) => touch.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
    {
        ["type"] = type, ["touchPoints"] = at.Select(p => new Dictionary<string, object> { ["id"] = p.Id, ["x"] = p.X, ["y"] = p.Y }).ToArray()
    });
    await Fingers("touchStart", (1, 90, 600));
    await Fingers("touchMove", (1, 90, 568));
    await Until("a slow walk", s => (double)s["y"]! is > .4 and < .8 && (double)s["x"]! == 0 && (int)s["ran"]! == 0);
    await Fingers("touchMove", (1, 190, 600));
    await Until("a run to the right", s => (double)s["x"]! == 1 && (int)s["ran"]! > 0);
    await Picture("stick");
    // The other thumb looks around while the first one still moves.
    await Fingers("touchStart", (1, 190, 600), (2, 300, 300));
    await Fingers("touchMove", (1, 190, 600), (2, 340, 300));
    await Until("a look to the right", s => (double)s["look"]! > .05 && (double)s["x"]! == 1);
    await Fingers("touchEnd");
    await Until("standing still", s => (double)s["x"]! == 0 && (double)s["y"]! == 0);

    // The button goes away under the finger that pressed it. Its release must still arrive.
    foreach (var (label, driving, next) in new[] { ("Fan", true, new[] { "Leave" }), ("Leave", false, ["Fan", "Look"]), ("Fan", true, ["Leave"]) })
    {
        await page.GetByText(label, new() { Exact = true }).TapAsync();
        await Until(label, s => (bool)s["driving"]! == driving);
        await Shown(next);
    }
    await Picture("driving");
    await page.GetByLabel("Pause").TapAsync();
    await Until("a pause", s => (int)s["paused"]! == 1);
    Check.That(errors.Count == 0, string.Join('\n', errors));
    Console.WriteLine("Passed the game's own touch buttons, a changed set, the stick with a run, looking around beside it and the pause button.");
});
