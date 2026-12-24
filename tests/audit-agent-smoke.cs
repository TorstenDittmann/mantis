// Compare CPU geometry reports through the project CLI and MCP without a display or GPU.
// Usage: dotnet run tests/audit-agent-smoke.cs
// CI headless: Audit replay frames and diagnose broken assets without a GPU
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis audit ");
    var work = scratch.Path;
    var game = Path.Combine(work, "Triangle Study");
    var assets = Directory.CreateDirectory(Path.Combine(game, "Assets")).FullName;
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(game, "Game.csproj"));
    File.WriteAllText(Path.Combine(game, "Game.cs"), GameSource + "\n");
    var manifest = Path.Combine(assets, "manifest.json");
    File.WriteAllText(manifest, "{}");
    string[] removed = [.. Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.ToUpperInvariant() is
        "DISPLAY" or "WAYLAND_DISPLAY" or "MANTIS_ROOT" or "MANTISROOT" or "VK_DRIVER_FILES" or "VK_ICD_FILENAMES")];
    var environment = new Dictionary<string, string>
    {
        ["MANTIS_ROOT"] = Repo.Root, ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
    };

    string Cli(string command, int code, string? input, params object[] args)
    {
        var result = Command.Run("dotnet", [Repo.Cli, command, "--project", game, .. args], work, environment, input, unset: removed);
        Check.That(result.Code == code, (command, string.Join(' ', args), result.Code, result.Output, result.Error));
        if (code != 2)
            return result.Output;
        Check.That(result.Output.Trim().Length == 0 && result.Error.Trim().Length > 0, result);
        return result.Error;
    }
    JsonNode Audit(params object[] args) => JsonNode.Parse(Cli("audit", 0, null, ["--no-build", .. args]))!;
    JsonNode AuditCode(int code, params object[] args) => JsonNode.Parse(Cli("audit", code, null, ["--no-build", .. args]))!;
    string Refused(params object[] args) => Cli("audit", 2, null, ["--no-build", .. args]);

    JsonNode? McpCall(string name, bool error, JsonObject? arguments)
    {
        var call = new JsonObject { ["noBuild"] = true };
        foreach (var (key, value) in arguments ?? [])
            call[key] = value?.DeepClone();
        JsonObject[] requests =
        [
            new() { ["id"] = 1, ["method"] = "initialize", ["params"] = new JsonObject
            {
                ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "audit-smoke", ["version"] = "1" },
            } },
            new() { ["method"] = "notifications/initialized", ["params"] = new JsonObject() },
            new() { ["id"] = 2, ["method"] = "tools/list" },
            new() { ["id"] = 3, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = name, ["arguments"] = call } },
        ];
        var text = string.Concat(requests.Select(p =>
        {
            var packet = new JsonObject { ["jsonrpc"] = "2.0" };
            foreach (var (key, value) in p)
                packet[key] = value?.DeepClone();
            return packet.ToJsonString() + "\n";
        }));
        var replies = Cli("mcp", 0, text).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToArray();
        Check.That(replies.Select(p => (int)p["id"]!).SequenceEqual([1, 2, 3]) && replies.All(p => p["result"] is not null), replies.Length);
        var tool = replies[1]["result"]!["tools"]!.AsArray().Single(t => (string?)t!["name"] == "audit")!;
        var spec = tool["inputSchema"]!;
        var properties = spec["properties"]!.AsObject().Select(p => p.Key).ToHashSet();
        Check.That(new[] { "view", "tick", "seed", "width", "height", "runId", "noBuild" }.All(properties.Contains), spec);
        Check.That(!Truthy(spec["required"]) && !Truthy(spec["additionalProperties"]), spec);
        var result = replies[2]["result"]!;
        Check.That((bool)result["isError"]! == error, result);
        var content = (string)result["content"]![0]!["text"]!;
        if (error)
            return content;
        Check.That(JsonNode.DeepEquals(result["structuredContent"], JsonNode.Parse(content)), result);
        return result["structuredContent"];
    }
    JsonNode Mcp(JsonObject? arguments = null, string name = "audit") => McpCall(name, false, arguments)!;
    string McpError(JsonObject arguments) => (string)McpCall("audit", true, arguments)!;

    var first = JsonNode.Parse(Cli("audit", 0, null))!;
    Check.That(JsonNode.DeepEquals(Mcp(), first), "MCP and CLI reports differ");
    Check.That((string?)first["scenario"] == "Triangle Study" && Truthy(first["build"]) && first["runId"] is null, first);
    Check.That((int)first["tick"]! == 0 && (int)first["seed"]! == 0 && (string?)first["view"] == "3d"
        && (int)first["width"]! == 1280 && (int)first["height"]! == 720, first);
    var report = first["audit"]!;
    Check.That((int)report["width"]! == 1280 && (int)report["height"]! == 720, report);
    Check.That(new[] { "batchCount", "inspectedDraws", "triangles", "fullyVisibleTriangles" }.All(k => (int)report[k]! == 1), report);
    Check.That((long)report["bytes"]! == 3 * 48 + 3 * 4 + 80 && (double)report["projectedPixels"]! == 1280 * 720 / 8.0, report);
    Check.That(new[] { "issues", "subpixelTriangles", "truncated", "incomplete" }.All(k => !Truthy(report[k])), report);
    Check.That(!Directory.Exists(Path.Combine(game, "obj", "mantis", "desktop")), "the audit built the desktop host");

    JsonNode Issues(int tick, int code, string[] expected)
    {
        var result = AuditCode(code, "--tick", tick);
        var other = McpCall("audit", code == 1, new() { ["tick"] = tick })!;
        Check.That(JsonNode.DeepEquals(result, code == 1 ? JsonNode.Parse((string)other!) : other), (tick, result));
        var report = result["audit"]!;
        var found = report["issues"]!.AsArray().Select(i => $"{i!["code"]} {i["severity"]} {i["draw"]} {i["index"]}").Order().ToArray();
        Check.That(found.SequenceEqual(expected.Order()), (tick, string.Join("; ", found)));
        Check.That(report["issues"]!.AsArray().All(i => ((string)i!["message"]!).Trim().Length > 0 && ((string)i["fix"]!).Trim().Length > 0), report);
        var errors = expected.Count(e => e.Split(' ')[1] == "error");
        Check.That((int)report["errors"]! == errors && (int)report["warnings"]! == expected.Length - errors, report);
        return report;
    }

    const string Warning = "degenerateTriangle warning 0 0";
    Check.That(!(bool)Issues(1, 0, [Warning])["incomplete"]!, "tick 1 incomplete");
    Issues(2, 1, [Warning, "invalidTexture error 0 0", "invalidNormal error 0 0", "invalidIndex error 0 5"]);
    Check.That((bool)Issues(4, 1, ["scanLimit warning 0 "])["incomplete"]!, "tick 4 complete");
    var dense = Issues(5, 0, []);
    Check.That((int)dense["triangles"]! == 104 && (int)dense["subpixelTriangles"]! == 104, dense);
    Check.That(dense["candidates"]!.AsArray().Select(r => (int)r!["draw"]!).SequenceEqual([1, 0]), dense["candidates"]);
    Check.That(dense["candidates"]!.AsArray().All(r => Truthy(r!["fix"])), dense["candidates"]);
    Check.Equal(3L * 48 + 3 * 4 + 104 * 80, (long)dense["bytes"]!);
    Check.That(!Truthy(Mcp(new() { ["tick"] = 5, ["width"] = 2048, ["height"] = 2048 })["audit"]!["candidates"]), "candidates at 2048");

    // The seed selects two copies. Only the recorded east input adds the third.
    JsonObject Options() => new() { ["view"] = "2d", ["tick"] = 2, ["width"] = 640, ["height"] = 360 };
    object[] flags = ["--view", "2d", "--tick", 2, "--width", 640, "--height", 360];
    var seededArguments = Options();
    seededArguments["seed"] = 17;
    var seeded = Mcp(seededArguments);
    Check.That(JsonNode.DeepEquals(seeded, Audit([.. flags, "--seed", 17])) && (int)seeded["audit"]!["triangles"]! == 2, seeded);
    File.WriteAllText(Path.Combine(game, "east.json"), """[{"tick":2,"input":"east"}]""");
    foreach (var segmented in new[] { false, true })
    {
        var run = Mcp(new()
        {
            ["seed"] = 17, ["replay"] = "east.json", ["verify"] = true, ["until"] = 5, ["expectComplete"] = true, ["segmented"] = segmented,
        }, "run");
        var rid = (string)run["runId"]!;
        Check.That((bool)run["verified"]! && JsonNode.DeepEquals(run["build"], first["build"]), run);
        var trace = Path.Combine(game, "artifacts", "agent", "runs", rid + (segmented ? ".segments" : ".json"));
        var arguments = Options();
        arguments["runId"] = rid;
        var recorded = Mcp(arguments);
        Check.That(JsonNode.DeepEquals(recorded, Audit([.. flags, "--from", trace])), recorded);
        Check.That((string?)recorded["runId"] == rid && (int)recorded["seed"]! == 17 && JsonNode.DeepEquals(recorded["build"], first["build"]), recorded);
        Check.That(Options().All(o => JsonNode.DeepEquals(recorded[o.Key], o.Value)), recorded);
        Check.Equal(3, (int)recorded["audit"]!["draws"]![0]!["instances"]!);
        Check.Equal(3 * 640 * 360 / 8.0, (double)recorded["audit"]!["projectedPixels"]!);
        if (!segmented)
        {
            Check.That(McpError(new() { ["runId"] = rid, ["seed"] = 17 }).Contains("seed"), "seed with a run");
            Check.That(McpError(new() { ["runId"] = rid, ["tick"] = 6 }).Contains("tick 5"), "tick past the run");
            // A corrupt later tick must fail even when auditing an earlier frame.
            var data = JsonNode.Parse(File.ReadAllBytes(trace))!;
            data["frames"]![3]!["state"]!["mesh"]!["copies"] = 99;
            var bad = Path.Combine(work, "tampered.json");
            File.WriteAllText(bad, data.ToJsonString());
            Check.That(Refused([.. flags, "--from", bad]).Contains("tick 3"), "a tampered trace passed");
        }
    }

    foreach (var (flag, value) in new[] { ("--tick", "-1"), ("--view", "vr"), ("--width", "319"), ("--height", "4097") })
        Check.That(Refused(flag, value).Contains(flag), flag);
    Check.That(Refused("--tick", 6).Contains("tick 5"), "tick 6");
    Check.That(Refused("--tick", 3).Contains("Draw changed"), "Draw contract");
    Check.That(McpError(new() { ["tick"] = 3 }).Contains("Draw changed"), "Draw contract over MCP");
    Check.That(McpError(new() { ["runId"] = "../east.json" }).Contains("identifier"), "path as run ID");
    File.WriteAllText(manifest, """{"atlas":"missing.png"}""");
    Check.That(Cli("audit", 2, null).Contains("missing.png"), "missing atlas");
    Check.That(McpError([]).Contains("missing.png"), "missing atlas over MCP");
    Console.WriteLine("Verified headless CLI/MCP geometry reports, diagnostic severity, seeded frames and both trace formats.");
    return Task.CompletedTask;
});

static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonArray array => array.Count > 0,
    JsonObject obj => obj.Count > 0,
    JsonValue value when value.TryGetValue(out bool b) => b,
    JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
    JsonValue value when value.TryGetValue(out double d) => d != 0,
    _ => true,
};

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
        private int _copies;
        public override string Title => "Triangle Study";
        public override Replay<GameInput> Replay { get; } = new([new(5, GameInput.Use)]);
        public override bool IsComplete => Tick >= 5;
        public override JsonObject State => new() { ["mesh"] = new JsonObject { ["copies"] = _copies } };
        protected override void OnReset() => _copies = Seed == 17 ? 2 : 1;
        protected override void OnTick(GameInput input) { if (input == GameInput.East) _copies++; }

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var scene = new Scene();
            Vertex V(float x, float y) => new(new(x, y, .5f), Vector3.UnitZ, Vector4.One, default);
            Vertex[] vertices = [V(-.5f, -.5f), V(.5f, -.5f), V(-.5f, .5f)];
            var single = new Instance(Matrix4x4.Identity, Vector4.One);
            var triangle = new Mesh(vertices, [0, 1, 2]);
            if (is3D && Tick == 1)
                scene.Add(new Mesh(vertices, [0, 0, 0]), [single]);
            else if (is3D && Tick == 2)
            {
                scene.Lighting = new Lighting();
                vertices[0] = vertices[0] with { Normal = new(float.NaN, 0, 0) };
                scene.Add(new Mesh(vertices, [0, 0, 0, 0, 1, 7])
                {
                    Material = new(Vector4.One, 0, .5f),
                    Maps = new SurfaceMaps(BaseColor: new TextureMap(null!)),
                    Uv1 = new Vector2[3]
                }, [single]);
            }
            else if (is3D && Tick == 3)
                _copies++; // Deliberate violation of the read-only Draw contract.
            else if (is3D && Tick == 4)
                scene.Add(new Mesh(vertices, new uint[30_000]), Enumerable.Repeat(single, 2048).ToArray());
            else if (is3D && Tick == 5)
            {
                var small = single with { Model = Matrix4x4.CreateScale(1f/512) };
                scene.Add(triangle, Enumerable.Repeat(small, 40).ToArray());
                scene.Add(triangle, Enumerable.Repeat(small, 64).ToArray());
            }
            else
                scene.Add(triangle, Enumerable.Repeat(single, _copies).ToArray());
            return scene;
        }
    }
    """;
}
