using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class AgentTests : IDisposable
{
    private readonly DirectoryInfo _workspace = Directory.CreateTempSubdirectory("mantis-agent-");
    public void Dispose() => _workspace.Delete(recursive: true);

    private const string Init = """
        {"jsonrpc":"2.0","id":"client","method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"test","version":"0"}}}
        """;

    [Fact]
    public void HandshakeAndDiscoveryKeepStdoutFramedAndIgnoreNotifications()
    {
        var responses = Exchange(Init, """
            {"jsonrpc":"2.0","method":"notifications/initialized"}
            {"jsonrpc":"2.0","id":0,"method":"ping"}
            {"jsonrpc":"2.0","id":1,"method":"tools/list"}
            """);
        Assert.Equal(3, responses.Length);
        Assert.Equal("client", responses[0]["id"]!.GetValue<string>());
        Assert.Equal(Command.PackageVersion, (string?)responses[0]["result"]!["serverInfo"]!["version"]);
        Assert.Equal("2025-06-18", responses[0]["result"]!["protocolVersion"]!.GetValue<string>());
        Assert.Empty(responses[1]["result"]!.AsObject());
        var tools = responses[2]["result"]!["tools"]!.AsArray();
        Assert.Equal(["benchmark", "capture", "compare", "export_web", "inspect", "review", "run", "step"],
            tools.Select(tool => tool!["name"]!.GetValue<string>()).Order());
        Assert.All(tools, tool => Assert.False(tool!["inputSchema"]!["additionalProperties"]!.GetValue<bool>()));
    }

    [Fact]
    public void OnlyTheLauncherChoosesTheProjectAndItsSchemas()
    {
        const string list = """{"jsonrpc":"2.0","id":1,"method":"tools/list"}""";
        var tools = Exchange(true, Init, list)[1]["result"]!["tools"]!.AsArray();
        var schemas = tools.ToDictionary(t => t!["name"]!.GetValue<string>(),
            t => t!["inputSchema"]!["properties"]!);
        Assert.Equal("integer", schemas["run"]["seed"]!["type"]!.GetValue<string>());
        Assert.Null(schemas["run"]["delay"]);
        Assert.Equal("boolean", schemas["run"]["noBuild"]!["type"]!.GetValue<string>());
        Assert.Equal("boolean", schemas["run"]["segmented"]!["type"]!.GetValue<string>());
        Assert.Equal("string", schemas["run"]["expect"]!["type"]!.GetValue<string>());
        Assert.Empty(schemas["check"]!.AsObject());
        Assert.Empty(schemas["doctor"]!.AsObject());
        Call("doctor", new { project = "other" }, error: true, project: true);
        Assert.Equal(["bookmark", "height", "noBuild", "runId", "seed", "tick", "view", "width"],
            schemas["audit"]!.AsObject().Select(p => p.Key).Order());
        Assert.Equal(["bookmark", "height", "map", "noBuild", "runId", "seed", "tick", "view", "width", "x", "y", "yaw"],
            schemas["pick"]!.AsObject().Select(p => p.Key).Order());
        Assert.Equal(["check", "force", "id", "noBuild"], schemas["bake"]!.AsObject().Select(p => p.Key).Order());
        Assert.Equal("number", schemas["pick"]["yaw"]!["type"]!.GetValue<string>());
        Assert.Equal(["delete", "height", "name", "tick", "view", "width", "yaw"],
            schemas["bookmark"]!.AsObject().Select(p => p.Key).Order());
        Assert.NotNull(schemas["review"]["beforePickId"]);
        Call("pick", new { x = 1, y = 1, map = true }, error: true, project: true);
        Call("pick", new { yaw = "left" }, error: true, project: true);
        Call("review", new { before = "a", after = "b", beforePickId = "../x" }, error: true, project: true);
        Call("bookmark", new { tick = 3 }, error: true, project: true);
        Call("audit", new { view = "ortho" }, error: true, project: true);
        Call("audit", new { from = "/tmp/trace" }, error: true, project: true);
        Assert.Equal("integer", schemas["sequence"]["stride"]!["type"]!.GetValue<string>());
        Assert.Null(schemas["sequence"]["out"]);
        foreach (string name in new[] { "profile", "sequence", "capture" })
            Assert.Equal(["auto", "review", "standard", "cinematic"],
                schemas[name]["quality"]!["enum"]!.AsArray().Select(q => q!.GetValue<string>()));
        Assert.Equal(Mantis.Rendering.RenderDebug.Passes, schemas["capture"]["pass"]!["enum"]!.AsArray().Select(q => q!.GetValue<string>()));
        Assert.Equal(Mantis.Rendering.RenderDebug.Passes.Where(p => p != "motion"),
            schemas["sequence"]["pass"]!["enum"]!.AsArray().Select(q => q!.GetValue<string>()));
        foreach (string name in new[] { "capture", "sequence" })
            foreach (string view in Mantis.Rendering.DebugDraw.LayerNames)
                Assert.Contains(view, schemas[name]["draw"]!["description"]!.GetValue<string>());
        Assert.Null(schemas["profile"]["draw"]);
        Assert.Equal("integer", schemas["capture"]["x"]!["type"]!.GetValue<string>());
        Assert.Equal("integer", schemas["profile"]["frames"]!["type"]!.GetValue<string>());
        Call("profile", new { quality = "ultra" }, error: true, project: true);
        Call("sequence", new { tick = 0, until = 15, stride = 5 }, error: true, project: true);
        Assert.Equal(["target", "assets", "archive"], schemas["export_desktop"]!.AsObject().Select(f => f.Key));
        Assert.Equal(["embedded", "packs"], schemas["export_desktop"]["assets"]!["enum"]!.AsArray().Select(c => c!.GetValue<string>()));
        Assert.Null(schemas["inspect"]["objectId"]!["enum"]);
        Assert.All(schemas.Values, fields => Assert.Null(fields["project"]));
        Call("run", new { seed = 1 }, error: true);
        Call("run", new { segmented = true }, error: true);
        Call("run", new { project = "other" }, error: true);
        Call("run", new { stop = "--project" }, error: true);
        Call("run", new { delay = 30 }, error: true, project: true);
        Call("run", new { project = "other" }, error: true, project: true);
    }

    [Fact]
    public void StepReadsOnlyTheRequestedIntervalOfTheOriginalTrace()
    {
        string runId = Call("run", new { })["runId"]!.GetValue<string>();
        var advanced = Call("step", new { runId, tick = 150, by = 15 });
        Assert.Equal(150, advanced["fromTick"]!.GetValue<int>());
        Assert.Equal(165, advanced["tick"]!.GetValue<int>());
        Assert.Equal(3, advanced["state"]!["x"]!.GetValue<int>());
        Assert.False(advanced["completed"]!.GetValue<bool>());
        Assert.Equal(["move-blocked", "gate-opened", "moved"],
            advanced["events"]!.AsArray().Select(item => item!["event"]!["kind"]!.GetValue<string>()));
        var single = Call("step", new { runId, tick = 164 });
        Assert.Equal(165, single["tick"]!.GetValue<int>());
        Assert.Equal(2, single["events"]!.AsArray().Count);
        var end = Call("step", new { runId, tick = 224, by = int.MaxValue });
        Assert.Equal(225, end["tick"]!.GetValue<int>());
        Assert.True(end["completed"]!.GetValue<bool>());
        Assert.Empty(Call("step", new { runId, tick = 225 })["events"]!.AsArray());
        Call("step", new { runId, tick = 226 }, error: true);
        Call("step", new { runId, tick = 0, by = 0 }, error: true);
        Assert.Single(Directory.EnumerateFiles(_workspace.FullName, "*.json", SearchOption.AllDirectories));
    }

    [Fact]
    public void StepPreservesCustomGameStateAndSeedWithoutTheGameSource()
    {
        string trace = Path.Combine(_workspace.FullName, "custom.json");
        File.WriteAllText(trace, """
            {
              "format":"mantis.game/1", "scenario":"Bell", "build":"first", "ticksPerSecond":60,
              "runId":"00000000000000000000000000000001", "seed":73, "tick":1,
              "completed":true, "state":{"wind chime":{"pitch":4}}, "verified":false, "recentEvents":[],
              "frames":[
                {"tick":0, "input":"none", "state":{"wind chime":{"pitch":0}}, "completed":false, "events":[]},
                {"tick":1, "input":"use", "state":{"wind chime":{"pitch":4}}, "completed":true,
                  "events":[{"objectId":"wind chime","kind":"rang","reason":null}]}
              ]
            }
            """);
        using var output = new StringWriter();
        Assert.Equal(0, Step.Execute(["--from", trace, "--tick", "0"], output, project: true));
        var report = JsonNode.Parse(output.ToString())!;
        Assert.Equal(73, report["seed"]!.GetValue<int>());
        Assert.Equal("use", (string?)report["input"]);
        Assert.Equal(4, report["state"]!["wind chime"]!["pitch"]!.GetValue<int>());
        Assert.True(report["completed"]!.GetValue<bool>());
        Assert.Equal("rang", report["events"]![0]!["event"]!["kind"]!.GetValue<string>());
    }

    [Fact]
    public void MalformedRequestsDoNotStopTheServer()
    {
        var responses = Exchange("{", """
            []
            {"jsonrpc":"2.0","id":"\ud800","method":"ping"}
            {"jsonrpc":"2.0","id":1.5,"method":"ping"}
            {"jsonrpc":"2.0","id":0,"method":"tools/list"}
            """, Init, """
            {"jsonrpc":"2.0","id":2,"method":"bogus"}
            {"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"shell"}}
            {"jsonrpc":"2.0","id":4,"method":"ping"}
            """);
        Assert.Equal([-32700, -32600, -32700, -32600, -32002, null, -32601, -32602, null],
            responses.Select(result => result["error"]?["code"]?.GetValue<int>()));
        Assert.Equal(4, responses[^1]["id"]!.GetValue<int>());
    }

    [Fact]
    public async Task APingIsAnsweredWhileAToolRuns()
    {
        File.WriteAllText(Path.Combine(_workspace.FullName, "Game.csproj"), "<Project/>");
        _workspace.CreateSubdirectory("Art");
        File.WriteAllText(Path.Combine(_workspace.FullName, "Art", "prepare.json"), """{"materials":{"red":"#ff0000"}}""");
        var lines = new System.Collections.Concurrent.BlockingCollection<string>();
        var replies = new System.Collections.Concurrent.BlockingCollection<string>();
        using var input = new QueueReader(lines);
        using var output = new QueueWriter(replies);
        using var error = new StringWriter();
        var server = Task.Run(() => AgentServer.Serve(input, output, error, _workspace.FullName, project: true));
        string Next() => replies.TryTake(out var line, TimeSpan.FromSeconds(20)) ? line : throw new TimeoutException("No reply. " + error);
        using (ProjectLease.Acquire(_workspace.FullName, default))
        {
            lines.Add(Init.ReplaceLineEndings(" "));
            Next();
            // The tool waits for the lease that this test holds.
            lines.Add("""{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"prepare","arguments":{}}}""");
            lines.Add("""{"jsonrpc":"2.0","id":2,"method":"ping"}""");
            Assert.Equal(2, (int)JsonNode.Parse(Next())!["id"]!);
        }
        Assert.Equal(1, (int)JsonNode.Parse(Next())!["id"]!);
        lines.CompleteAdding();
        Assert.Equal(0, await server);
    }

    [Fact]
    public void UnmetExpectationReturnsAnInspectableTrace()
    {
        var failure = Call("run", new { delay = 30, expectComplete = true }, error: true);
        var report = JsonNode.Parse(failure["content"]![0]!["text"]!.GetValue<string>())!;
        string runId = report["runId"]!.GetValue<string>();
        Assert.Contains("expected completion", report["diagnostics"]!.GetValue<string>());
        var inspection = Call("inspect", new { runId, objectId = "gate", tick = 165 });
        Assert.Equal("opening", inspection["lastRejection"]!["event"]!["reason"]!.GetValue<string>());
    }

    [Fact]
    public void SavedRunsSurviveServerRestartAndSupportInspectionAndComparison()
    {
        var normal = Call("run", new { verify = true });
        Assert.Equal(225, normal["tick"]!.GetValue<int>());
        Assert.True(normal["verified"]!.GetValue<bool>());
        Assert.Null(normal["frames"]);
        string before = normal["runId"]!.GetValue<string>();
        string after = Call("run", new { delay = 30 })["runId"]!.GetValue<string>();
        Assert.NotEqual(before, after);
        var inspection = Call("inspect", new { runId = after, objectId = "gate", tick = 165 });
        Assert.Equal(165, inspection["tick"]!.GetValue<int>());
        var comparison = Call("compare", new { before, after });
        Assert.Equal(150, comparison["difference"]!["tick"]!.GetValue<int>());
        Assert.Equal("opensAt", comparison["difference"]!["field"]!.GetValue<string>());
        var review = Call("review", new { before, after, tick = 165, view = "3d" });
        Assert.Equal("index.html?tick=165&view=3d", review["url"]!.GetValue<string>());
        Assert.True(File.Exists(Path.Combine(review["directory"]!.GetValue<string>(), "index.html")));
    }

    [Fact]
    public void SupportsWorkspaceReplayAndStoppingOnAnEvent()
    {
        File.WriteAllText(Path.Combine(_workspace.FullName, "moves.json"),
            """[{"tick":5,"input":"south"},{"tick":7,"input":"north"}]""");
        var data = Call("run", new { replay = "moves.json", stop = "key-collected", until = 10 });
        Assert.Equal(5, data["tick"]!.GetValue<int>());
    }

    [Fact]
    public void InvalidArgumentsAndEscapingPathsAreToolErrors()
    {
        Call("run", new { save = "should-not-exist" }, error: true);
        Call("run", new { until = "10" }, error: true);
        Call("run", new { replay = "../outside.json" }, error: true);
        Call("run", new { replay = Path.Combine(_workspace.FullName, "moves.json") }, error: true);
        Call("review", new { before = "../file", after = "../file" }, error: true);
        Call("capture", new { tick = 3 }, error: true);
        Assert.False(File.Exists(Path.Combine(_workspace.FullName, "should-not-exist")));
    }

    [Fact]
    public void ArtifactDirectoryCannotPointThroughASymlink()
    {
        if (OperatingSystem.IsWindows()) return;
        var destination = _workspace.CreateSubdirectory("destination");
        Directory.CreateSymbolicLink(Path.Combine(_workspace.FullName, "artifacts"), destination.FullName);
        Call("run", new { }, error: true);
        Assert.Empty(destination.EnumerateFileSystemInfos());
    }

    private JsonNode Call(string name, object arguments, bool error = false, bool project = false)
    {
        var call = JsonSerializer.Serialize(new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "tools/call",
            @params = new { name, arguments }
        });
        var response = Exchange(project, Init, call)[1];
        Assert.Null(response["error"]);
        var result = response["result"]!;
        Assert.Equal(error, result["isError"]!.GetValue<bool>());
        if (error) return result;
        var content = result["structuredContent"]!;
        Assert.True(JsonNode.DeepEquals(content, JsonNode.Parse(result["content"]![0]!["text"]!.GetValue<string>())));
        return content;
    }

    private JsonNode[] Exchange(params string[] lines) => Exchange(false, lines);

    private JsonNode[] Exchange(bool project, params string[] lines)
    {
        using var input = new StringReader(string.Join('\n', lines));
        using var output = new StringWriter();
        using var error = new StringWriter();
        Assert.Equal(0, AgentServer.Serve(input, output, error, _workspace.FullName, project));
        Assert.Empty(error.ToString());
        return output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonNode.Parse(line)!).ToArray();
    }

    private sealed class QueueReader(System.Collections.Concurrent.BlockingCollection<string> lines) : TextReader
    {
        public override string? ReadLine() => lines.TryTake(out var line, Timeout.Infinite) ? line : null;
    }

    private sealed class QueueWriter(System.Collections.Concurrent.BlockingCollection<string> lines) : StringWriter
    {
        public override void WriteLine(string? value) => lines.Add(value ?? "");
    }
}
