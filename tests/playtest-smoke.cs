// Play a game with known faults through `mantis playtest` and its MCP tool, and the same game without them.
// Usage: dotnet run tests/playtest-smoke.cs -- [--out NEW_DIRECTORY]
//
// The seed picks the faults, so one build shows both sides. The faulty run must name the restarting loop, the crate
// that faces inward, the rug that lies exactly in the floor, the wall that holds the player, the flickering lamp and the
// black pictures, each with its tick.
// The healthy run must be silent. MCP must return the sheet as an image. The exported page must load as a player loads
// it, and a page whose loading step throws must be reported although captures skip that step. --out keeps both sheets.
// CI input: Find known faults with a playtest, in pictures, sound and the exported page, and none in a healthy game
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var output = RenderProbe.OutDirectory(args, "playtest-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-playtest-");
    var game = GameProject.Create(Path.Combine(scratch.Path, "Fairground"));
    string source = Path.Combine(game.Folder, "Game.cs");
    File.WriteAllText(source, Fixture);

    var good = Play(game, 0, "good", "--web");
    Check.That(good["faults"]!.AsArray().Count == 0, good["faults"]);
    Check.That((bool)good["completed"]! && (int)good["ticks"]! == 900, good);
    Check.That(good["skipped"]!.AsArray().Count == 0, good["skipped"]);
    var browser = good["measurements"]!["browser"]!;
    Check.That((double)browser["loadingMs"]! > 0 && (int)browser["played"]!["pictures"]! > 0, browser);
    Check.That(File.Exists((string)good["browserPicture"]!), good);
    var sheet = Rgb.Load((string)good["sheet"]!);
    Check.That(sheet.Width > 1200 && sheet.Height > 500, (sheet.Width, sheet.Height));
    var pictures = good["measurements"]!["pictures"]!;
    if ((bool)pictures["software"]!) Check.That(((string)pictures["frameMs"]!["renderer"]!).StartsWith("software renderer"), pictures);

    // Those who see the game for the first time all reach the end.
    var first = good["measurements"]!["firstTime"]!;
    Check.That((int)first["finished"]! == 3 && File.Exists((string)first["runs"]![0]!["file"]!), first);

    // Nobody else plays this game, so a cheating player only tries it when asked, and finds no button that does anything.
    Check.That(good["measurements"]!["cheater"] == null, good["measurements"]!["cheater"]);

    var bad = Play(game, 1, "bad", "--no-build", "--cheater", "on");
    Check.That((int)bad["measurements"]!["cheater"]!["tricks"]! > 100, bad["measurements"]!["cheater"]);
    var restarts = Fault(bad, "soundRestarts", "fault");
    Check.That((string?)restarts["evidence"]!["sound"] == "organ" && (int)restarts["evidence"]!["starts"]! > 800, restarts);
    var inward = Fault(bad, "facesInward", "fault");
    Check.That((string?)inward["evidence"]!["object"] == "crate", inward);
    var stuck = Fault(bad, "playerStuck", "fault");
    Check.That((int)stuck["tick"]! is > 180 and < 260 && (int)stuck["until"]! is > 520 and < 620, stuck);
    var flicker = Fault(bad, "flicker", "fault");
    Check.That((string?)flicker["evidence"]!["surface"] == "lamp", flicker);
    var black = Fault(bad, "blackPicture", "warning");
    Check.That(black["evidence"]!["ticks"]!.AsArray().All(t => (int)t! is >= 650 and < 800), black);
    var rug = Fault(bad, "overlappingFaces", "fault");
    Check.That((string?)rug["evidence"]!["second"] == "\"rug\"" && (double)rug["evidence"]!["move"]! == .01, rug);
    Check.That((int)bad["found"]!["faults"]! == 5, bad["found"]);
    Check.That(bad["skipped"]!.AsArray().Count == 1, bad["skipped"]);

    using (var mcp = Mcp.Start(game.Folder, environment: new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root }))
    {
        mcp.Initialize("playtest-smoke");
        var result = mcp.Call("playtest", new JsonObject { ["seed"] = 1, ["pictures"] = 4, ["until"] = 300, ["noBuild"] = true });
        Check.That(!(bool)result["isError"]!, result["content"]![0]);
        Check.That(result["structuredContent"]!["faults"]!.AsArray().Any(f => (string?)f!["code"] == "soundRestarts"), result["structuredContent"]);
        var image = result["content"]![1]!;
        Check.That((string?)image["mimeType"] == "image/png", image["mimeType"]);
        Check.That(Rgb.FromPng(Convert.FromBase64String((string)image["data"]!)).Width > 600);
        Check.That(mcp.Close() == 0);
    }

    // Captures and ?tick= links skip the preparation of Looks, so only a page that loads like a player's shows this.
    File.WriteAllText(source, Fixture.Replace("const bool BrokenLooks = false", "const bool BrokenLooks = true"));
    var broken = Play(game, 0, "broken", "--web", "--pictures", "2", "--until", "60");
    Check.That(((string)Fault(broken, "pageCrash", "fault")["message"]!).Contains("while it loads"), broken["faults"]);
    Fault(broken, "loadingCrash", "fault");

    if (output != null)
        foreach (string name in (string[])["good", "bad"]) File.Copy(Path.Combine(scratch.Path, name, "sheet.png"), Path.Combine(output, name + ".png"));
    Console.WriteLine("Passed a playtest with six known faults, a healthy game, the MCP picture and a page that fails while it loads.");
    return Task.CompletedTask;

    JsonNode Play(GameProject project, int seed, string name, params string[] options)
    {
        var (code, stdout, stderr) = project.Run("playtest", ["--seed", $"{seed}", "--out", Path.Combine(scratch.Path, name), .. options]);
        Check.That(code is 0 or 1, stderr);
        var report = JsonNode.Parse(stdout)!;
        Check.That(code == ((int)report["found"]!["faults"]! > 0 ? 1 : 0), (code, report["found"]!.ToJsonString()));
        Check.That(File.Exists(Path.Combine(scratch.Path, name, "report.json")), name);
        return report;
    }
});

static JsonNode Fault(JsonNode report, string code, string severity)
{
    var found = report["faults"]!.AsArray().FirstOrDefault(f => (string?)f!["code"] == code);
    Check.That(found != null && (string?)found["severity"] == severity, (code, report["faults"]!.ToJsonString()));
    return found!;
}

partial class Program
{
    private const string Fixture = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Linq;
        using System.Numerics;
        using System.Text.Json.Nodes;
        using Mantis.Core;
        using Mantis.Game;
        using Mantis.Rendering;

        namespace MantisProject;

        public sealed class ProjectGame : CommandGame
        {
            private const bool BrokenLooks = false;
            private static readonly Mesh Outward = Box(false), Inward = Box(true), Floor = Slab();
            private static readonly SoundClip Organ = Tone();
            private float _x, _lastX;
            private bool Bad => Seed == 1;

            public override string Title => "Fairground";
            public override bool IsComplete => Tick >= 900;
            public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 900).Select(t => new ScheduledInput<PlayerCommand>(t, new() { MoveX = 1 }))]);
            public override PlayerGoal? CurrentGoal => new("Walk past the crate", new(9, 0, 0));
            public override JsonObject State => new() { ["player"] = new JsonObject { ["x"] = _x, ["z"] = 0 } };

            protected override void OnReset() => _x = _lastX = 0;

            protected override void OnCommand(PlayerCommand command)
            {
                _lastX = _x;
                if (!Bad || Tick is < 200 or > 600) _x += .01f * (float)command.MoveX;
                if (Tick % 120 == 0) Emit(new("step", "player"));
            }

            public override void Loops(AudioLoops loops) => loops.Add("organ", new(Bad ? Tone() : Organ, Vector3.Zero, Volume: .4f));

            public override IEnumerable<Scene> Looks(bool is3D, float aspect)
            {
                if (BrokenLooks) throw new InvalidOperationException("The lamp has no wick.");
                yield return Draw(is3D, aspect, 0, 1);
            }

            public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
            {
                float x = _lastX + (_x - _lastX) * blend;
                Vector3 eye = new(0, 4, 9), sun = Vector3.Normalize(new(.4f, 1, .6f));
                var scene = new Scene
                {
                    ViewProjection = Matrix4x4.CreateLookAt(eye, new(0, 1, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.9f, aspect, .1f, 60),
                    ClearColor = new(.2f, .35f, .5f, 1),
                    Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 24, 1024), new(eye, 0), new(sun, 1), default, default)
                };
                // The bad game loses its lights for a while.
                if (Bad && Tick is >= 650 and < 800) { scene.ClearColor = new(0, 0, 0, 1); return scene; }
                Put("floor", Floor, new(0, 0, 0), 1, new(.35f, .5f, .3f, 1));
                Put("player", Outward, new(x - 4, .5f, 2), .5f, new(.9f, .6f, .2f, 1));
                Put("crate", Bad ? Inward : Outward, new(2.5f, 1, 0), 1, new(.6f, .4f, .25f, 1));
                float light = Bad && Tick % 2 == 0 ? .15f : .8f;
                // Its top lies exactly in the floor.
                Put("rug", Outward, new(0, Bad ? -1 : -.95f, 3), 1, new(.6f, .1f, .1f, 1));
                Put("lamp", Outward, new(-2.5f, 1, -1), .8f, new(light, light, light, 1));
                return scene;

                void Put(string id, Mesh mesh, Vector3 at, float size, Vector4 color) =>
                    scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), color)]) { Id = id });
            }

            private static SoundClip Tone() => new([.. Enumerable.Range(0, 96_000).Select(i => .3f * MathF.Sin(i * MathF.Tau / 200))]);

            private static Mesh Slab() => new([new(new(-9, 0, 5), Vector3.UnitY, Vector4.One, default), new(new(9, 0, 5), Vector3.UnitY, Vector4.One, default),
                new(new(9, 0, -9), Vector3.UnitY, Vector4.One, default), new(new(-9, 0, -9), Vector3.UnitY, Vector4.One, default)], [0, 1, 2, 0, 2, 3]);

            private static Mesh Box(bool inward)
            {
                var vertices = new List<Vertex>();
                var indices = new List<uint>();
                foreach (var n in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
                {
                    var u = Vector3.Cross(n, MathF.Abs(n.Y) > .5f ? Vector3.UnitX : Vector3.UnitY);
                    var v = Vector3.Cross(n, u);
                    uint first = (uint)vertices.Count;
                    foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) vertices.Add(new(n + a * u + b * v, n, Vector4.One, Vector2.Zero));
                    foreach (int i in inward ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) indices.Add(first + (uint)i);
                }
                return new([.. vertices], [.. indices]) { Material = new(Vector4.One, 0, .8f), Maps = new SurfaceMaps(), Uv1 = new Vector2[vertices.Count] };
            }
        }
        """;
}
