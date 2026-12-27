// Check that the prepared assets of every sample in Git match their sources and the current preparation. A stale sample
// still runs here but fails in `mantis export`, which CI only does for the samples that a change touches.
// Usage: dotnet run tests/prepared-assets-smoke.cs -- [--update]
//   --update  prepare the stale ones again, each for the target it was made for
// CI headless: Check that the prepared assets of every sample are current
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    // Oathbreaker and Hush keep their prepared assets out of Git, but they may be here from a local run.
    string[] samples = [.. Directory.GetDirectories(Path.Combine(Repo.Root, "samples"))
        .Where(folder => File.Exists(Path.Combine(folder, "Art", "prepare.json")) && File.Exists(Path.Combine(folder, "Assets", "manifest.json")) &&
            Command.Run("git", ["check-ignore", "-q", Path.Combine(folder, "Assets", "manifest.json")]).Code != 0)
        .Select(folder => Path.GetFileName(folder)!).Order(StringComparer.Ordinal)];
    Check.That(samples.Length > 0);
    if (args.Contains("--update"))
        foreach (var name in samples)
        {
            var target = (string)JsonNode.Parse(File.ReadAllText(Path.Combine(Repo.Root, "samples", name, "Assets", "Prepared", "metadata.json")))!["target"]!;
            string[] prepare = ["prepare", "--project", Path.Combine("samples", name), "--target", target];
            if (Cli.Run(null, [.. prepare, "--check"]).ExitCode == 0) continue;
            Console.WriteLine($"Preparing {name} for {target}");
            var result = Cli.Run(null, prepare);
            Check.That(result.ExitCode == 0, $"{name}: {result.Error}");
        }
    var stale = new ConcurrentBag<string>();
    Parallel.ForEach(samples, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount - 1, 1, 4) }, name =>
    {
        // A sample that only needs one kind of host may keep the files of that target alone, as Bridge Wakes does for the web.
        var result = Current("universal");
        if (result.ExitCode != 0 && Current("web").ExitCode != 0 && Current("desktop").ExitCode != 0) stale.Add($"{name}: {(result.Error.Length > 0 ? result.Error.Trim() : "stale")}\n  Run mantis prepare --project samples/{name}");

        (int ExitCode, string Output, string Error) Current(string target) =>
            Cli.Run(null, "prepare", "--project", Path.Combine("samples", name), "--target", target, "--check");
    });
    Check.That(stale.IsEmpty, string.Join("\n", stale.Order()));
    Console.WriteLine($"Current: {string.Join(", ", samples)}");
    return Task.CompletedTask;
});
