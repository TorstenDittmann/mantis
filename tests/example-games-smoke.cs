// Put each file of examples/ into a new project, as its reader does. It must build, draw both views on the CPU and play
// its replay to the end twice with the same result. A playtest then listens to it, because a plain run never makes a sound.
// Usage: dotnet run tests/example-games-smoke.cs [-- walk ...]
// CI showcases: Play the one-file examples that ship with the tool
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var folder = Path.Combine(Repo.Root, "examples");
    string[] names = args.Length > 0 ? args : [.. Directory.GetFiles(folder, "*.cs").Select(f => Path.GetFileNameWithoutExtension(f)!).Order()];
    using var scratch = new RenderProbe.Scratch("mantis-example-games-");
    var failures = new ConcurrentBag<string>();
    Parallel.ForEach(Partitioner.Create(names, EnumerablePartitionerOptions.NoBuffering),
        new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 1, 4) }, name =>
    {
        try
        {
            var project = Path.Combine(scratch.Path, name);
            Cli.Json("new", project);
            foreach (var source in Directory.GetFiles(project, "*.cs")) File.Delete(source);
            // The text that the tool prints is the text that has to build.
            File.WriteAllText(Path.Combine(project, "Game.cs"), Cli.Output("docs", "example-" + name));
            var run = Cli.Json("run", "--project", project, "--verify", "--expect-complete", "--json");
            Check.That((bool)run["verified"]! && (bool)run["completed"]!, run);
            var check = Cli.Json("check", "--project", project);
            Check.That((string?)check["format"] == "mantis.game/2" && check["objects"]!.AsArray().Count > 0, check);
            var (code, output, error) = Cli.Run(new Dictionary<string, string> { ["VK_DRIVER_FILES"] = "none", ["VK_ICD_FILENAMES"] = "none" },
                "playtest", "--project", project, "--no-build", "--budget", "10");
            Check.That(code is 0 or 1, output + error);
            var faults = System.Text.Json.Nodes.JsonNode.Parse(output)!["faults"]!.AsArray().Where(f => (string?)f!["severity"] == "fault").ToArray();
            Check.That(faults.Length == 0, string.Join("\n", faults.Select(f => f!.ToJsonString())));
        }
        catch (Exception e) when (e is CheckFailed or TimeoutException) { failures.Add($"{name}: {e.Message}"); }
    });
    Check.That(failures.IsEmpty, string.Join("\n", failures.Order()));
    Console.WriteLine($"Played {string.Join(", ", names)}.");
    return Task.CompletedTask;
});
