// Check debug shapes on desktop and browser, then a capture of a new project with its views switched on.
//
// The fixture part draws lines behind and on a card with each depth mode and checks their pixels against the same frame
// without shapes. It then draws every kind of shape in a lit perspective scene, compares Lavapipe with Chromium
// WebGPU and checks that frames without shapes stay the same before and after. The project part finds the
// colliders, contacts and route of a game without code for them, and checks that replays, traces and ordinary captures
// do not notice. Needs Lavapipe and Chromium.
// Usage: dotnet run tests/debug-draw-smoke.cs -- [--out NEW_DIRECTORY]
// CI scenes: Compare debug drawing on desktop and browser and capture a project's colliders, contacts and routes
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 256, Height = 128;
string[] requests = ["flat", "flat+draw", "flat", "room", "room+draw", "room"];

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "debug-draw-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-debug-draw-");
    await Fixture(scratch.Path, output);
    Project(scratch.Path, output);
});

static int Apart((int R, int G, int B) a, (int R, int G, int B) b) =>
    Math.Max(Math.Max(Math.Abs(a.R - b.R), Math.Abs(a.G - b.G)), Math.Abs(a.B - b.B));

Rgb[] Images(JsonNode[] results, string folder, bool web, string? output)
{
    var host = web ? "web" : "desktop";
    Check.Equal(requests.Length, results.Length);
    var shots = results.Select((data, i) =>
    {
        Check.Equal(requests[i], (string)data["request"]!);
        return RenderProbe.Frame(data, web, Path.Combine(folder, $"{i}.png"), output, $"{host}-{i}-{requests[i]}");
    }).ToArray();
    Check.That(shots.All(s => s.Width == Width && s.Height == Height), host);
    Check.That(shots[0].SameAs(shots[2]) && shots[3].SameAs(shots[5]), $"{host}: a frame without shapes changed after one with shapes");
    Check.That(!shots[0].SameAs(shots[1]) && !shots[3].SameAs(shots[4]), $"{host}: no shapes");
    Flat(shots[0], shots[1], host);
    return shots;
}

// Lines are two pixels wide and centered between two rows. The card covers x from -2 to 2 at 16 pixels per unit.
static void Flat(Rgb plain, Rgb drawn, string host)
{
    (int, int, int) Over((int R, int G, int B) under, double alpha) => ((int)Math.Round(under.R + (255 - under.R) * alpha),
        (int)Math.Round(under.G * (1 - alpha)), (int)Math.Round(under.B * (1 - alpha)));
    foreach (var (y, behind) in new[] { (3, 0.0), (2, .22), (1, 1.0), (0, 1.0) })
        for (int px = 40; px < 216; px++)
        {
            // Rasterized edges of the card may fall on either side.
            if (Math.Abs(px - 96) <= 1 || Math.Abs(px - 160) <= 1) continue;
            bool card = px is > 96 and < 160;
            foreach (int py in new[] { (4 - y) * 16 - 1, (4 - y) * 16 })
            {
                var want = Over(plain.Pixel(px, py), card ? behind : 1);
                Check.That(Apart(want, drawn.Pixel(px, py)) <= 2, (host, y, px, py, want, drawn.Pixel(px, py)));
            }
            Check.That(Apart(plain.Pixel(px, (4 - y) * 16 - 3), drawn.Pixel(px, (4 - y) * 16 - 3)) == 0, (host, "beside", y, px));
        }
    // "HI" at three pixels per dot. H has two bars of seven dots and three between them, I has two of five and five between.
    int yellow = 0, plate = 0;
    for (int py = 80; py < 112; py++)
        for (int px = 96; px < 160; px++)
        {
            var (r, g, b) = drawn.Pixel(px, py);
            if (r > 250 && g > 250 && b < 5) yellow++;
            else if (Apart(plain.Pixel(px, py), (r, g, b)) > 20) plate++;
        }
    Check.That(yellow == 9 * (17 + 15) && plate > yellow, (host, yellow, plate));
}

async Task Fixture(string root, string? output)
{
    string native = Path.Combine(root, "native"), browser = Path.Combine(root, "browser");
    RenderProbe.Build(native, "debug-draw", web: false);
    RenderProbe.Build(browser, "debug-draw", web: true);
    var results = RenderProbe.Lines(RenderProbe.Native(native, TimeSpan.FromSeconds(180), requests));
    Check.That((int)results[4]["samples"]! > 1, "the room checks the depth of a multisampled frame");
    var desktop = Images(results, native, false, output);
    var page = (await RenderProbe.WebGpu(browser, "debug-draw", [("all", new { requests })]))["all"]!.AsArray();
    var web = Images([.. page.Select(r => r!)], browser, true, output);
    foreach (int i in new[] { 1, 4 })
    {
        int differ = 0, shapes = 0, worst = 0;
        for (int py = 0; py < Height; py++)
            for (int px = 0; px < Width; px++)
            {
                if (Apart(desktop[i].Pixel(px, py), desktop[i - 1].Pixel(px, py)) == 0) continue;
                shapes++;
                int apart = Apart(desktop[i].Pixel(px, py), web[i].Pixel(px, py));
                worst = Math.Max(worst, apart);
                if (apart > 8) differ++;
            }
        Console.WriteLine($"{requests[i]}: {shapes} pixels of shapes, {differ} differ by more than 8/255 between desktop and browser, worst {worst}");
        // Where a line crosses the edge of a multisampled surface, two rasterizers may pick another nearest sample.
        Check.That(shapes > 2000 && differ <= shapes / 50, (requests[i], shapes, differ));
    }
}

static void Project(string work, string? output)
{
    var project = Path.Combine(work, "Views");
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["MSBUILDDISABLENODEREUSE"] = "1" };
    (int Code, string Output, string Error) Command(string command, params object[] rest)
    {
        string[] target = command == "new" ? [] : ["--project", project];
        return Cli.Run(TimeSpan.FromSeconds(600), environment, [command, .. rest.Select(a => a.ToString()!), .. target]);
    }
    JsonNode Json(string command, params object[] rest)
    {
        var (code, stdout, stderr) = Command(command, rest);
        Check.That(code == 0, (command, string.Join(" ", rest), stderr, stdout[..Math.Min(stdout.Length, 2000)]));
        return JsonNode.Parse(stdout)!;
    }

    Json("new", project);
    File.Delete(Path.Combine(project, "Harbor.cs"));
    File.WriteAllText(Path.Combine(project, "Game.cs"), Game);
    var trace = Path.Combine(work, "trace.json");
    Json("run", "--verify", "--expect-complete", "--save", trace);
    object[] size = ["--width", 480, "--height", 270, "--from", trace, "--tick", 60];
    JsonNode Capture(string name, params object[] rest)
    {
        var path = Path.Combine(output ?? work, name + ".png");
        return Json("capture", ["--no-build", .. size, "--out", path, .. rest]);
    }
    var plain = Json("capture", [.. size, "--out", Path.Combine(output ?? work, "plain.png")]);
    Check.That(plain["draw"] is null, plain.ToJsonString());
    var all = Capture("all", "--draw", "all");
    var found = all["draw"]!["found"]!;
    Check.That((int)found["colliders"]! == 4 && (int)found["contacts"]! > 0 && (int)found["navmesh"]! > 0
        && (int)found["routes"]! == 1 && (int)found["sight"]! == 1 && (int)found["lights"]! == 0, found.ToJsonString());
    Check.That((int)all["draw"]!["shapes"]! > 50 && (int)all["draw"]!["dropped"]! == 0, all["draw"]!.ToJsonString());
    Check.Json(plain["state"]!.ToJsonString(), all["state"]);
    var one = Capture("routes", "--draw", "routes");
    Check.Json("""{"routes": 1}""", one["draw"]!["found"]);
    Rgb Image(JsonNode receipt) => Rgb.FromPng(File.ReadAllBytes((string)receipt["path"]!));
    Check.That(!Image(plain).SameAs(Image(one)) && !Image(one).SameAs(Image(all)), "views changed no pixel");
    Check.That(Image(plain).SameAs(Image(Capture("again"))), "an ordinary capture changed");
    // A sequence shows the same picture of the tick, and says what its last frame found.
    var frames = Path.Combine(output ?? work, "frames");
    var sequence = Json("sequence", "--no-build", "--width", 480, "--height", 270, "--from", trace, "--tick", 40, "--until", 60,
        "--stride", 20, "--draw", "all", "--out", frames);
    Check.Json(all["draw"]!.ToJsonString(), sequence["draw"]);
    Check.That(Image(all).SameAs(Rgb.FromPng(File.ReadAllBytes(Path.Combine(frames, "000001.png")))), "the sequence drew another picture");
    foreach (var (options, message) in new[] { ("walls", "Unknown debug view 'walls'"), ("all --pass normals", "Use --draw or --pass") })
    {
        var (code, _, error) = Command("capture", ["--no-build", "--out", Path.Combine(work, "bad.png"), "--draw", .. options.Split(' ')]);
        Check.That(code == 2 && error.Contains(message), (code, error));
    }
    Console.WriteLine($"Captured a project's views: {found.ToJsonString()}");
}

partial class Program
{
    // Nothing here draws a debug shape. The views come from the fields.
    const string Game = """
        using System.Numerics;
        using System.Text.Json.Nodes;
        using Mantis.Core;
        using Mantis.Game;
        using Mantis.Rendering;

        namespace MantisProject;

        public sealed class ProjectGame : Game
        {
            private static readonly PhysicsBox[] Solids = [PhysicsBox.FromBounds(new(-5, -1, -5), new(5, 0, 5)), new(new(1, .5f, 0), new(.5f, .5f, 2))];
            private readonly NavMesh _mesh = new(new NavBody(new(.3f, .9f, .3f)), Solids);
            private RigidWorld _world = null!;
            private NavPath? _path;
            private Sighting _sight;

            public override string Title => "Views";
            public override bool IsComplete => Tick == 90;
            public override Replay<GameInput> Replay { get; } = new([new(90, GameInput.Use)]);
            public override JsonObject State => new() { ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString(), ["seen"] = _sight.Seen } };

            protected override void OnReset()
            {
                _world = new();
                _world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
                _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(-1.5f, 1, 1));
                _path = _mesh.FindPath(new(-4, 0, 0), new(4, 0, 0));
            }

            protected override void OnTick(GameInput input)
            {
                _world.Step();
                _sight = Perception.Look(new(-4, 1.6f, -3), Vector3.UnitX, new(6, .5f), new(4, 1, -3), Solids);
            }

            public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
            {
                var scene = new Scene
                {
                    ClearColor = new(.1f, .12f, .16f, 1),
                    ViewProjection = Matrix4x4.CreateLookAt(new(-3, 8, 8), Vector3.Zero, Vector3.UnitY)
                        * Matrix4x4.CreatePerspectiveFieldOfView(1, aspect, .1f, 100)
                };
                foreach (var solid in Solids)
                    scene.Batches.Add(new(Block, [new(Matrix4x4.CreateScale(solid.HalfSize * 2) * Matrix4x4.CreateTranslation(solid.Center), Vector4.One)]));
                return scene;
            }

            private static readonly Mesh Block = Cube();

            private static Mesh Cube()
            {
                var vertices = new List<Vertex>();
                var indices = new List<uint>();
                foreach (var normal in new[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ })
                {
                    var u = MathF.Abs(normal.Y) > .5f ? Vector3.UnitZ : Vector3.UnitY;
                    var v = Vector3.Cross(normal, u);
                    uint first = (uint)vertices.Count;
                    foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                        vertices.Add(new((normal + u * a + v * b) * .5f, normal, new(.5f, .52f, .56f, 1), default));
                    indices.AddRange([first, first + 1, first + 2, first, first + 2, first + 3]);
                }
                return new Mesh([.. vertices], [.. indices]);
            }
        }
        """;
}
