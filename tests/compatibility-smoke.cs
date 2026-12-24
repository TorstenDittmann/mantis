// DEV-10. Read original recordings and rebuild historical games with the current SDK.
// Usage: dotnet run tests/compatibility-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var fixtures = Path.Combine(Repo.Tests, "fixtures", "compatibility");
string[] unset = ["DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT", "MANTISROOT"];
string[] formats = ["Unsupported trace format", "mantis.game/99", "mantis.game/1", "mantis.game/2", "mantis.game/3"];

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("Mantis compatibility ");
    var game = CheckProjects(scratch.Path);
    CheckDiagnostics(scratch.Path);
    CheckMcp(game);
    Console.WriteLine("DEV-10 passed. Historical games, traces, archive, unsupported versions and MCP negotiation verified.");
    return Task.CompletedTask;
});

(int Code, string Output, string Error) Raw(object[] args, string? input = null) =>
    Command.Run("dotnet", [Repo.Cli, .. args], input: input, timeout: TimeSpan.FromSeconds(180), unset: unset);

JsonNode Invoke(params object[] args)
{
    var result = Raw(args);
    Check.That(result.Code == 0, (string.Join(' ', args), result.Output, result.Error));
    return JsonNode.Parse(result.Output)!;
}

void Refused(object[] args, params string[] words)
{
    var result = Raw(args);
    Check.That(result.Code == 2, (string.Join(' ', args), result.Output, result.Error));
    Check.That(result.Output.Length == 0 && words.All(result.Error.Contains), result.Error);
}

string Fixture(string name) => Path.Combine(fixtures, name);

string Reproduce(string work, string name, params object[] options)
{
    var old = Fixture(name + ".trace.json");
    var fresh = Path.Combine(work, name + ".json");
    var run = Invoke(["run", .. options, "--replay", Fixture(name + ".inputs.json"), "--verify", "--json", "--save", fresh]);
    Check.That((bool)run["verified"]! && !string.IsNullOrEmpty((string?)run["runId"]), run);
    Check.Json("""{"equal": true, "difference": null}""", Invoke("compare", old, fresh));
    // Compare only checks behavior. Also pin the recording dialect and replay parameters.
    var prior = JsonNode.Parse(File.ReadAllBytes(old))!;
    foreach (var key in new[] { "format", "seed", "scenario", "ticksPerSecond", "tick", "succeeded" })
        Check.That(JsonNode.DeepEquals(run[key], prior[key]), (key, run.ToJsonString()));
    Check.That((string?)run["runId"] != (string?)prior["runId"]);
    return fresh;
}

string CheckProjects(string work)
{
    var gate = Fixture("gate.trace.json");
    // The first recordings came from a puzzle inside the command line. That puzzle is now samples/LockedGate, and the file
    // says which version still reads it.
    foreach (object[] args in new object[][] { ["step", "--from", gate, "--tick", 5], ["inspect", gate, "gate", "--tick", 5], ["compare", gate, gate] })
        Refused(args, "Mantis 0.4", "samples/LockedGate");
    Refused(["run", "locked-gate", "--replay", Fixture("gate.inputs.json")], "No game to run", "--project");

    // Build copies without any historical obj/, SDK, local props or host executables.
    string rescue = Path.Combine(work, "Rescue"), endurance = Path.Combine(work, "Endurance");
    foreach (var (project, version) in new[] { (rescue, 1), (endurance, 2) })
    {
        CopyTree(Fixture(Path.GetFileName(project)), project);
        var check = Invoke("check", "--project", project);
        Check.That((string?)check["scenario"] == Path.GetFileName(project) && (string?)check["format"] == $"mantis.game/{version}", check);
    }

    Reproduce(work, "rescue", "--project", rescue, "--no-build", "--seed", 17, "--expect-complete");
    var full = Invoke("run", "--project", rescue, "--no-build", "--verify", "--expect-complete");
    Check.That((bool)full["verified"]! && (bool)full["succeeded"]! && (int)full["tick"]! == 210, full);
    var fresh = Reproduce(work, "commands", "--project", endurance, "--no-build", "--seed", -7);
    var archive = Fixture("segments");
    Check.That((bool)Invoke("compare", archive, fresh)["equal"]!);
    var frame = Invoke("inspect", archive, "agent", "--tick", 1);
    var input = frame["input"]!;
    Check.Json("""["fire", "interact"]""", input["pressed"]);
    Check.Json("""["interact"]""", input["released"]);
    Check.That((double)input["lookX"]! == .00012 && (int)frame["fields"]!["pulses"]! == 1, frame);
    Check.Json("{}", Invoke("step", "--from", archive, "--tick", 1)["input"]);
    return rescue;
}

void CheckDiagnostics(string work)
{
    // Reject future headers even if the writer has replaced today's frame structure.
    var future = Path.Combine(work, "future.json");
    File.WriteAllText(future, """{"format":"mantis.game/99"}""");
    Refused(["inspect", future, "agent", "--tick", 0], formats);
    var unsupported = Path.Combine(work, "unsupported");
    Directory.CreateDirectory(unsupported);
    var manifest = Path.Combine(unsupported, "manifest.json");
    File.WriteAllText(manifest, """{"layout":"mantis.segments/5"}""");
    Refused(["step", "--from", unsupported, "--tick", 0], "Unsupported archive layout", "mantis.segments/5", "mantis.segments/1");
    var data = JsonNode.Parse(File.ReadAllBytes(Fixture(Path.Combine("segments", "manifest.json"))))!;
    data["summary"]!["format"] = "mantis.game/99";
    File.WriteAllText(manifest, data.ToJsonString());
    Refused(["step", "--from", unsupported, "--tick", 0], formats);
    data = JsonNode.Parse(File.ReadAllBytes(Fixture("rescue.trace.json")))!;
    data["ticksPerSecond"] = 120;
    File.WriteAllText(future, data.ToJsonString());
    Refused(["compare", Fixture("rescue.trace.json"), future], "Unsupported trace tick rate", "120", "60");
}

void CheckMcp(string project)
{
    // Import a prior run into a disposable workspace without rebuilding the game.
    var old = Fixture("rescue.trace.json");
    var rid = (string)JsonNode.Parse(File.ReadAllBytes(old))!["runId"]!;
    var runs = Path.Combine(project, "artifacts", "agent", "runs");
    Directory.CreateDirectory(runs);
    File.Copy(old, Path.Combine(runs, rid + ".json"));
    const string Current = "2025-11-25";
    foreach (var version in new[] { "2024-11-05", "2025-03-26", "2025-06-18", Current, "2099-01-01" })
    {
        var requests = new List<JsonObject>
        {
            new() { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "initialize", ["params"] = new JsonObject
            {
                ["protocolVersion"] = version, ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "compatibility-test", ["version"] = "1" },
            } },
        };
        if (version != "2099-01-01")
        {
            requests.Add(new() { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized" });
            requests.Add(new()
            {
                ["jsonrpc"] = "2.0", ["id"] = 2, ["method"] = "tools/call", ["params"] = new JsonObject
                {
                    ["name"] = "inspect", ["arguments"] = new JsonObject { ["runId"] = rid, ["objectId"] = "duck-1", ["tick"] = 3 },
                },
            });
        }
        var result = Raw(["mcp", "--project", project], string.Concat(requests.Select(r => r.ToJsonString() + "\n")));
        Check.That(result.Code == 0, (version, result.Output, result.Error));
        var replies = result.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToList();
        var negotiated = (string?)replies[0]["result"]!["protocolVersion"];
        if (version == "2099-01-01")
        {
            Check.That(negotiated == Current && replies.Count == 1, result.Output);
            continue;
        }
        Check.That(negotiated == version && replies.Select(r => (int)r["id"]!).SequenceEqual([1, 2]), result.Output);
        var reply = replies[1]["result"]!;
        var info = JsonNode.Parse((string)reply["content"]![0]!["text"]!)!;
        Check.That(!(bool)reply["isError"]! && (string?)info["runId"] == rid && (bool)info["fields"]!["rescued"]!, reply);
        if (version is "2024-11-05" or "2025-03-26")
            Check.That(reply["structuredContent"] is null && !reply.AsObject().ContainsKey("structuredContent"), reply);
        else
            Check.That(JsonNode.DeepEquals(reply["structuredContent"], info), reply);
    }
}

// Copy a fixture without bin, obj or artifacts.
static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var entry in Directory.EnumerateFileSystemEntries(source))
    {
        var name = Path.GetFileName(entry);
        if (name is "bin" or "obj" or "artifacts")
            continue;
        if (Directory.Exists(entry))
            CopyTree(entry, Path.Combine(target, name));
        else
            File.Copy(entry, Path.Combine(target, name));
    }
}
