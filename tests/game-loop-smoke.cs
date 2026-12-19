// Replay every Starfall outcome via stdio MCP. Restart a cold pilot using only memory.
// Usage: dotnet run tests/game-loop-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var game = Path.Combine(Repo.Root, "samples", "Starfall");

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("mantis-flight-");
    var local = Path.Combine(scratch.Path, "local");
    var profiles = Path.Combine(local, "Mantis", "Profiles");
    Directory.CreateDirectory(profiles);
    // A real version-one record in an isolated directory catches accidental host attachment.
    var body = Encoding.UTF8.GetBytes("""{"format":"mantis.save/1","slot":"starfall","version":1,"data":{"score":81234}}""");
    byte[] sentinel = [.. SHA256.HashData(body), .. body];
    var slot = Path.Combine(profiles, "mantis-starfall.sav");
    File.WriteAllBytes(slot, sentinel);
    var environment = new Dictionary<string, string> { ["XDG_DATA_HOME"] = local };
    string[] unset = ["DISPLAY", "WAYLAND_DISPLAY"];
    void Untouched()
    {
        Check.That(Directory.GetFileSystemEntries(profiles).SequenceEqual([slot]));
        Check.That(File.ReadAllBytes(slot).AsSpan().SequenceEqual(sentinel));
    }

    var artifacts = Path.Combine(game, "artifacts");
    Directory.CreateDirectory(artifacts);
    var folder = Directory.CreateTempSubdirectory().FullName;
    var recordings = Path.Combine(artifacts, Path.GetFileName(folder));
    Directory.Delete(folder);
    Directory.CreateDirectory(recordings);
    try
    {
        using var server = Mcp.Start(game, unset: unset, environment: environment);
        Agent(server, recordings);
        Check.Equal(0, server.Close());
    }
    finally
    {
        Directory.Delete(recordings, recursive: true);
    }
    Untouched();

    // Use the same profile hooks as the browser host, backed by a dictionary.
    File.Copy(Path.Combine(Repo.Tests, "game-loop-profile.cs"), Path.Combine(scratch.Path, "Program.cs"));
    var probe = Path.Combine(scratch.Path, "Probe.csproj");
    File.WriteAllText(probe, $"""
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework>{Repo.TargetFramework}</TargetFramework><OutputType>Exe</OutputType>
            <Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings>
          </PropertyGroup>
          <ItemGroup><ProjectReference Include="{SecurityElement.Escape(Path.Combine(game, "Game.csproj"))}" /></ItemGroup>
        </Project>
        """);
    var run = Command.Run("dotnet", ["run", "-c", "Release", "--project", probe], environment: environment, unset: unset,
        timeout: TimeSpan.FromSeconds(240));
    Console.Write(run.Output);
    Check.That(run.Code == 0, run.Output + run.Error);
    Untouched();
    return Task.CompletedTask;
});

void Agent(Mcp server, string folder)
{
    JsonNode Run(JsonObject options)
    {
        options["noBuild"] = true;
        options["verify"] = true;
        var result = server.Tool("run", options);
        var profile = result["state"]!["profile"]!;
        Check.That((bool)result["verified"]! && !(bool)profile["enabled"]!, result);
        Check.That(!(bool)profile["saved"]!, result);
        return result;
    }
    string Recording(string name, JsonArray controls)
    {
        var path = Path.Combine(folder, name);
        File.WriteAllText(path, controls.ToJsonString());
        return Path.GetRelativePath(game, path).Replace('\\', '/');
    }
    JsonArray Frames(JsonNode result) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(game, "artifacts", "agent", "runs", (string)result["runId"]! + ".json")))!["frames"]!.AsArray();
    bool Same(JsonNode? a, JsonNode? b) => JsonNode.DeepEquals(a, b);

    server.Initialize("starfall-agent");
    Check.That(server.Tool("check")["objects"]!.AsArray().Any(o => (string?)o == "profile"));
    var win = Run(new() { ["expectComplete"] = true, ["expect"] = "profile.wins=1" });
    Check.That((int)win["tick"]! == 1290 && (bool)win["succeeded"]!, win);
    var promoted = server.Tool("inspect", new() { ["runId"] = (string)win["runId"]!, ["objectId"] = "profile", ["tick"] = 1290 });
    Check.That((string?)promoted["fields"]!["rank"] == "ace" && (int)promoted["fields"]!["best"]! == 11150, promoted);
    var original = Frames(win);
    var kinds = original[^1]!["events"]!.AsArray().Select(e => (string)e!["kind"]!).ToArray();
    Check.That(kinds[^2..].SequenceEqual(["victory", "promoted"]), string.Join(',', kinds));

    var loss = Run(new() { ["replay"] = Recording("idle.json", []), ["until"] = 2000, ["stop"] = "defeat", ["expect"] = "player.hull=0" });
    Check.That((bool)loss["completed"]! && !(bool)loss["succeeded"]! && (int)loss["tick"]! == 1834, loss);
    Check.Equal("pilot", (string?)loss["state"]!["profile"]!["rank"]);

    // An interruption at flight tick 500 lasts 60 host ticks including both input edges.
    JsonNode Shifted(JsonNode frame, int extra = 0) =>
        new JsonObject { ["tick"] = (int)frame["tick"]! + extra, ["input"] = frame["input"]!.DeepClone() };
    bool Pressed(JsonNode? frame) => !(frame!["input"] is JsonValue v && v.TryGetValue<string>(out var s) && s == "none");

    var prefix = new JsonArray([.. original.Take(501).Where(Pressed).Select(f => Shifted(f!))]);
    prefix.Add(new JsonObject { ["tick"] = 501, ["input"] = "south" });
    var dock = Run(new() { ["replay"] = Recording("dock.json", prefix), ["until"] = 559, ["expect"] = "mission.docked=true" });
    Check.That(!(bool)dock["completed"]! && (int)dock["state"]!["mission"]!["flightTick"]! == 500, dock);
    var parked = server.Tool("step", new() { ["runId"] = (string)dock["runId"]!, ["tick"] = 500, ["by"] = 59 });
    var events = parked["events"]!.AsArray().Select(e => (string)e!["event"]!["kind"]!).ToArray();
    Check.That(events.SequenceEqual(["docked"]), parked);
    Check.That(Same(Frames(dock)[501]!["state"], dock["state"]));

    var controls = new JsonArray([.. prefix.Select(f => f!.DeepClone()), new JsonObject { ["tick"] = 560, ["input"] = "use" },
        .. original.Skip(501).Where(Pressed).Select(f => Shifted(f!, 60))]);
    var resumed = Run(new() { ["replay"] = Recording("resume.json", controls), ["until"] = 1350, ["expectComplete"] = true });
    Check.That((int)resumed["tick"]! == 1350 && Same(resumed["state"], win["state"]), resumed);
    var replay = Frames(resumed);
    Check.That((string?)replay[560]!["events"]![0]!["kind"] == "resumed" && Same(replay[560]!["state"], original[500]!["state"]));
    Check.Equal(original.Count - 501, replay.Count - 561);
    foreach (var (before, after) in original.Skip(501).Zip(replay.Skip(561)))
        Check.That(Same(before!["state"], after!["state"]) && Same(before["events"], after["events"]), before["tick"]);
    Console.WriteLine("Verified MCP victory, defeat, interruption, resume and promotion.");
}
