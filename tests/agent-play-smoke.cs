// A new project is connected to an agent, which plays it over MCP, saves its way as the replay of the game and plays it again after a change of speed.
// Usage: dotnet run tests/agent-play-smoke.cs
// CI headless: Play a new project with steps over MCP and keep the way as its replay
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-agent-play-");
    var project = new GameProject(Path.Combine(scratch.Path, "Walk"));
    project.Json("new", project.Folder, "--template", "third-person");

    // The settings of both agents start the same command, without a path of this computer.
    var server = JsonNode.Parse(File.ReadAllText(Path.Combine(project.Folder, ".mcp.json")))!["mcpServers"]!["mantis"]!;
    Check.Equal("mantis", (string?)server["command"]);
    string[] arguments = [.. server["args"]!.AsArray().Select(a => (string)a!)];
    Check.Equal("mcp --project .", string.Join(' ', arguments));
    string codex = File.ReadAllText(Path.Combine(project.Folder, ".codex", "config.toml"));
    Check.That(codex.Contains("command = \"mantis\"") && codex.Contains("args = [\"mcp\", \"--project\", \".\"]"), codex);

    using var mcp = Mcp.Start(".", workingDirectory: project.Folder);
    mcp.Initialize("play");
    var way = mcp.Tool("play", new JsonObject
    {
        ["picture"] = false,
        ["steps"] = JsonNode.Parse("""[{"press":["jump"]},{"walkTo":[3,2],"hold":["sprint"]},{"walkTo":[-3,4]}]""")
    });
    Check.That(way["steps"]!.AsArray().Skip(1).All(s => (string?)s!["ended"] == "arrived"), way);

    // Go on from there, jump, and quit over the pause menu, where up from the first line is the last one.
    way = mcp.Tool("play", new JsonObject
    {
        ["picture"] = false, ["runId"] = (string)way["runId"]!, ["saveAs"] = "Assets/replay.json",
        ["steps"] = JsonNode.Parse("""[{"move":[0,1],"press":["jump"],"ticks":60},{"press":["pause"]},{"ticks":1},{"move":[0,1],"ticks":1},{"press":["jump"]}]""")
    });
    Check.That((bool)way["completed"]! && (bool)way["saved"]!, way);

    string game = Path.Combine(project.Folder, "Game.cs"), code = File.ReadAllText(game);
    int from = code.IndexOf("public override Replay<PlayerCommand> CommandReplay", StringComparison.Ordinal), to = code.IndexOf('\n', from);
    code = code[..from] + "public override Replay<PlayerCommand> CommandReplay => RecordedPlay.Commands(this);" + code[to..];
    File.WriteAllText(game, code);
    var run = mcp.Tool("run", new JsonObject { ["verify"] = true, ["expectComplete"] = true });
    Check.Equal((int)way["tick"]!, (int)run["tick"]!);

    Check.That(code.Contains("RunSpeed = 6"), "The template has another speed now");
    File.WriteAllText(game, code.Replace("RunSpeed = 6", "RunSpeed = 7"));
    way = mcp.Tool("play", new JsonObject { ["picture"] = false, ["stepsFrom"] = "Assets/replay.json", ["saveAs"] = "Assets/replay.json" });
    Check.That((bool)way["completed"]! && (int)way["tick"]! < (int)run["tick"]!, way);
    mcp.Tool("run", new JsonObject { ["verify"] = true, ["expectComplete"] = true });

    var wrong = mcp.Call("play", new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["walkTo"] = "cellar" }) });
    Check.That((bool)wrong["isError"]! && ((string)wrong["content"]![0]!["text"]!).Contains("hero"), wrong);
    Check.Equal(0, mcp.Close());
    Console.WriteLine($"Walked, jumped and quit in {way["tick"]} ticks.");
    return Task.CompletedTask;
});
