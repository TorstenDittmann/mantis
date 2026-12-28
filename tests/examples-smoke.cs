// Check the authored games using their real C# projects, with no graphics device. The check of each sample is a file of
// its own in tests/Examples. A new sample adds a file there and changes nothing here.
// Usage: dotnet run tests/examples-smoke.cs [-- Sample ...]
// CI showcases: Verify all showcase replays
#:project Support/Mantis.TestSupport.csproj
#:project Examples/Mantis.Examples.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using Mantis.Examples;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var unknown = args.Except(Example.All.Select(e => e.Name)).ToArray();
    Check.That(unknown.Length == 0, $"tests/Examples has no file for {string.Join(", ", unknown)}");
    Example[] examples = [.. Example.All.Where(e => args.Length == 0 || args.Contains(e.Name))];
    Check.That(examples.Length > 0);
    using var scratch = new RenderProbe.Scratch("mantis-examples-");
    // Each sample is a program of its own that mostly keeps one core busy. The slowest ones do not wait for a batch.
    var failures = new ConcurrentBag<string>();
    Parallel.ForEach(Partitioner.Create(examples, EnumerablePartitionerOptions.NoBuffering),
        new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 1, 4) }, example =>
    {
        try { example.Run(scratch.Path); }
        catch (Exception e) when (e is CheckFailed or TimeoutException) { failures.Add($"{example.Name}: {e.Message}"); }
    });
    Check.That(failures.IsEmpty, string.Join("\n", failures.Order()));
    Console.WriteLine($"Verified {string.Join(", ", examples.Select(e => e.Name))}.");
    return Task.CompletedTask;
});
