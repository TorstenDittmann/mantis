// Bake a project's light and an impostor through the CLI and MCP without a display or GPU, edit a wall and rebake.
// Usage: dotnet run tests/bake-agent-smoke.cs
// CI headless: Bake light through the CLI and MCP, edit a wall and compare the rebake byte for byte
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis bake ");
    var work = scratch.Path;
    var game = Path.Combine(work, "Lit Room");
    Directory.CreateDirectory(Path.Combine(game, "Assets"));
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(game, "Game.csproj"));
    File.WriteAllText(Path.Combine(game, "Assets", "manifest.json"), "{}");
    var source = Path.Combine(game, "Game.cs");
    void Paint(string color) => File.WriteAllText(source, GameSource.Replace("WALL", color));
    Paint("new(.9f, .1f, .1f)");
    var file = Path.Combine(game, "Assets", "Baked", "room.mlight");
    string[] removed = [.. Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.ToUpperInvariant() is
        "DISPLAY" or "WAYLAND_DISPLAY" or "MANTIS_ROOT" or "MANTISROOT" or "VK_DRIVER_FILES" or "VK_ICD_FILENAMES")];
    var environment = new Dictionary<string, string>
    {
        ["MANTIS_ROOT"] = Repo.Root, ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
    };

    // Run elsewhere, so an output path that depends on the current directory would fail.
    string Cli(int code, string? input, string command, params object[] args)
    {
        var result = Command.Run("dotnet", [Repo.Cli, command, "--project", game, .. args], work, environment, input, unset: removed);
        Check.That(result.Code == code, (command, string.Join(' ', args), result.Code, result.Output, result.Error));
        return code == 2 ? result.Error : result.Output;
    }
    JsonNode Bake(int code, params object[] args) => JsonNode.Parse(Cli(code, null, "bake", args))!["bakes"]![0]!;
    (bool Error, string Text) Mcp(JsonObject arguments)
    {
        var call = new JsonObject
        {
            ["jsonrpc"] = "2.0", ["id"] = 2, ["method"] = "tools/call",
            ["params"] = new JsonObject { ["name"] = "bake", ["arguments"] = arguments },
        };
        const string init = """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"bake-smoke","version":"1"}}}""";
        var reply = JsonNode.Parse(Cli(0, $"{init}\n{call.ToJsonString()}\n", "mcp").Split('\n', StringSplitOptions.RemoveEmptyEntries)[1])!["result"]!;
        return ((bool)reply["isError"]!, (string)reply["content"]![0]!["text"]!);
    }
    string State()
    {
        var check = JsonNode.Parse(Cli(0, null, "check"))!;
        string light = (string)check["bakedLight"]![0]!["status"]!;
        // The wall is both lit and drawn as an impostor, so an edit reaches both.
        Check.Equal(light, (string)check["impostors"]![0]!["status"]!);
        return light;
    }
    JsonNode Impostor(int code, params object[] args) => JsonNode.Parse(Cli(code, null, "bake", args))!["impostors"]![0]!;

    // The game draws and passes check before its first bake.
    Check.Equal("missing", State());
    Check.Equal("missing", (string)Bake(1, "--check", "--no-build")["status"]!);
    Check.That(!File.Exists(file), "--check wrote a file");

    var first = Bake(0);
    Check.That((string)first["status"]! == "baked" && (int)first["blocksTraced"]! == (int)first["blocks"]! && (int)first["blocks"]! > 0, first);
    Check.That((int)first["lightmapInstances"]! == 7 && (int)first["probes"]! > 0, first);
    var red = File.ReadAllBytes(file);
    Check.Equal((long)first["fileBytes"]!, red.LongLength);
    Check.Equal("current", (string)Bake(0, "--no-build")["status"]!);
    var card = Path.Combine(game, "Assets", "Baked", "wall.impostor");
    var drawn = File.ReadAllBytes(card);
    Check.Equal("current", (string)Impostor(0, "--no-build")["status"]!);
    // The next build embeds the file, and the game's own copy is what check compares.
    Check.Equal("current", State());

    // Repaint a wall. The rebake reuses the rest and matches a bake from nothing, byte for byte.
    Paint("new(.1f, .1f, .9f)");
    Check.Equal("stale", State());
    Check.Equal("stale", (string)Bake(1, "--check")["status"]!);
    var (failed, text) = Mcp(new() { ["check"] = true });
    Check.That(failed && text.Contains("stale"), text);
    (failed, text) = Mcp(new() { ["id"] = "room" });
    var repaint = JsonNode.Parse(text)!["bakes"]![0]!;
    Check.That(!failed && (int)repaint["blocksTraced"]! is > 0 and var traced && traced < (int)repaint["blocks"]!, text);
    var blue = File.ReadAllBytes(file);
    Check.That(!blue.AsSpan().SequenceEqual(red), "the repaint changed nothing");
    var full = Bake(0, "--force", "--no-build");
    Check.Equal((int)full["blocks"]!, (int)full["blocksTraced"]!);
    Check.That(File.ReadAllBytes(file).AsSpan().SequenceEqual(blue), "the incremental bake differs from a full one");
    Check.That(!File.ReadAllBytes(card).AsSpan().SequenceEqual(drawn), "the impostor kept its old color");
    Paint("new(.9f, .1f, .1f)");
    Bake(0);
    Check.That(File.ReadAllBytes(card).AsSpan().SequenceEqual(drawn), "undoing the edit gave a different impostor");
    Check.That(File.ReadAllBytes(file).AsSpan().SequenceEqual(red), "undoing the edit gave different light");

    // A cut-off file is replaced instead of blocking the bake that would repair it.
    File.WriteAllBytes(file, red[..(red.Length / 2)]);
    Check.Equal("missing", (string)Bake(1, "--check", "--no-build")["status"]!);
    Bake(0, "--no-build");
    Check.That(File.ReadAllBytes(file).AsSpan().SequenceEqual(red), "a damaged file was not repaired");
    Check.That(Directory.GetFiles(Path.GetDirectoryName(file)!).Length == 2, "temporary files were left behind");

    foreach (var (arguments, expected) in new[]
    {
        (new object[] { "--id", "attic" }, "Expected room"), (["--check", "--force"], "either"), (["--id"], "--id"), (["--samples", "9"], "--samples"),
    })
        Check.That(Cli(2, null, "bake", ["--no-build", .. arguments]).Contains(expected), string.Join(' ', arguments));
    Console.WriteLine($"Verified bake through CLI and MCP. The repaint traced {repaint["blocksTraced"]} of {repaint["blocks"]} blocks.");
    return Task.CompletedTask;
});

partial class Program
{
    const string GameSource = """
    using System.Numerics;
    using System.Text.Json.Nodes;
    using Mantis.Core;
    using Mantis.Game;
    using Mantis.Rendering;

    namespace MantisProject;

    public sealed class ProjectGame : Game
    {
        private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
        private static readonly Batch[] Room = Build();
        public override string Title => "Lit Room";
        public override Replay<GameInput> Replay { get; } = new([new(1, GameInput.Use)]);
        public override bool IsComplete => Tick >= 1;
        public override JsonObject State => new() { ["room"] = new JsonObject { ["tick"] = Tick } };
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }

        private static Batch Box(Vector3 color, params (Vector3 Low, Vector3 High)[] boxes) =>
            new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(color, 1), 0, .9f) },
                [.. boxes.Select(b => new Instance(Matrix4x4.CreateScale(b.High - b.Low) * Matrix4x4.CreateTranslation((b.High + b.Low) / 2), Vector4.One))]);

        // A long floor in front of a room, so some of it never sees the painted wall.
        private static Batch[] Build() =>
        [
            Box(new(.7f), (new(-1, -.4f, -9), new(4, 0, 3)), (new(-.4f, 0, -.4f), new(0, 3, 3)), (new(3, 0, -.4f), new(3.4f, 3, 3)),
                (new(-.4f, 3, -.4f), new(3.4f, 3.4f, 3.4f)), (new(-1, 0, -9), new(4, 2, -8.6f)), (new(-1, 0, -5), new(4, 2, -4.6f))),
            Box(WALL, (new(-.4f, 0, 3), new(3.4f, 3, 3.4f)))
        ];

        public override IEnumerable<LightBake> LightBakes()
        {
            yield return new LightBake("room")
            {
                Sun = Vector3.Normalize(new(.3f, 1, -.8f)), Samples = 32, TexelsPerMeter = 2,
                ProbeVolume = new(new(.3f, .3f, .3f), new(2.7f, 2.7f, 2.7f))
            }.Add(Room);
        }

        public override IEnumerable<ImpostorBake> ImpostorBakes() =>
            [new("wall", [Room[1].Mesh], new() { Columns = 4, Rows = 1, Size = 32, Samples = 1 })];

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.Identity, BakedLight = Files.BakedLight("room"),
                Lighting = new(Matrix4x4.Identity, new(0, 1, 0, 0), new(0, 1, 0, 1), default, default)
            };
            scene.Batches.AddRange(scene.BakedLight?.Apply(Room) ?? Room);
            return scene;
        }
    }
    """;
}
