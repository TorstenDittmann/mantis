// Record one simulated hour with no graphics. Inspect a moving and a quiet object.
// Usage: dotnet run tests/trace-soak.cs
// CI headless: Verify one simulated hour and inspect late ticks
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    using var scratch = new RenderProbe.Scratch("Mantis endurance ");
    var work = scratch.Path;
    JsonNode Invoke(params object[] args)
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. args], Repo.Root, timeout: TimeSpan.FromSeconds(180), unset: ["DISPLAY", "WAYLAND_DISPLAY"]);
        Check.That(result.Code == 0, (string.Join(' ', args), result.Code, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    var project = Directory.CreateDirectory(Path.Combine(work, "endurance")).FullName;
    var archive = Path.Combine(work, "run");
    var template = Path.Combine(Repo.Root, "templates", "game");
    File.Copy(Path.Combine(template, "Game.csproj"), Path.Combine(project, "Game.csproj"));
    CopyDirectory(Path.Combine(template, "Assets"), Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "trace-soak-fixture.cs"), Path.Combine(project, "Game.cs"));
    Check.Equal(216000, (int)Invoke("check", "--project", project)["replayTicks"]!);
    var clock = Stopwatch.StartNew();
    var run = Invoke("run", "--project", project, "--no-build", "--verify", "--expect-complete", "--segments", archive);
    var elapsed = clock.Elapsed.TotalSeconds;
    Check.That((bool)run["verified"]! && (int)run["tick"]! == 216000 && (int)run["state"]!["agent"]!["pulses"]! == 900, run["state"]);
    Check.Equal(361, Directory.GetFiles(archive, "0*.json").Length);
    clock.Restart();
    var data = Invoke("inspect", archive, "agent", "--tick", 215999);
    Check.That((int)data["fields"]!["pulses"]! == 899 && (int)data["lastChange"]!["tick"]! == 215999, data);
    Check.Equal(.0123, (double)data["input"]!["lookX"]!);
    var marker = Invoke("inspect", archive, "marker", "--tick", 215999);
    Check.That(JsonNode.DeepEquals(marker["lastChange"], JsonNode.Parse("""{"tick": 240, "previous": {"active": false}}""")), marker);
    var summary = new JsonObject
    {
        ["ticks"] = (int)run["tick"]!, ["recordAndVerifySeconds"] = Math.Round(elapsed, 3),
        ["inspectBothSeconds"] = Math.Round(clock.Elapsed.TotalSeconds, 3),
        ["bytes"] = Directory.EnumerateFiles(archive).Sum(f => new FileInfo(f).Length),
    };
    Console.WriteLine(summary.ToJsonString());
    return Task.CompletedTask;
});

static void CopyDirectory(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.EnumerateFiles(source))
        File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    foreach (var folder in Directory.EnumerateDirectories(source))
        CopyDirectory(folder, Path.Combine(target, Path.GetFileName(folder)));
}
