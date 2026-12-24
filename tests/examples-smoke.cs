// Check the authored games using their real C# projects, with no graphics device. The check of each sample is a file of
// its own in tests/Examples. A new sample adds a file there and changes nothing here.
// Usage: dotnet run tests/examples-smoke.cs [-- Sample ...]
// CI headless: Verify all showcase replays
#:project Support/Mantis.TestSupport.csproj
#:project Examples/Mantis.Examples.csproj
#:property PublishAot=false
using Mantis.Examples;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var unknown = args.Except(Example.All.Select(e => e.Name)).ToArray();
    Check.That(unknown.Length == 0, $"tests/Examples has no file for {string.Join(", ", unknown)}");
    Example[] examples = [.. Example.All.Where(e => args.Length == 0 || args.Contains(e.Name))];
    Check.That(examples.Length > 0);
    using var scratch = new RenderProbe.Scratch("mantis-examples-");
    var failures = new List<string>();
    foreach (var example in examples)
    {
        try { example.Run(scratch.Path); }
        catch (CheckFailed e) { failures.Add($"{example.Name}: {e.Message}"); }
    }
    Check.That(failures.Count == 0, string.Join("\n", failures));
    Console.WriteLine($"Verified {string.Join(", ", examples.Select(e => e.Name))}.");
    return Task.CompletedTask;
});
