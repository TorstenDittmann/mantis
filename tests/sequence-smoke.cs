// Save a project replay via MCP, sample it, and check the requested native frames.
// Usage: dotnet run tests/sequence-smoke.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

var project = Path.Combine(Repo.Root, "samples", "Crossing");

return await Check.Run(() =>
{
    using var server = Mcp.Start(project);
    server.Initialize("mantis-sequence-smoke");
    var run = server.Tool("run", new() { ["until"] = 800, ["verify"] = true });
    var result = server.Tool("sequence", new()
    {
        ["runId"] = (string)run["runId"]!, ["tick"] = 779, ["until"] = 790, ["stride"] = 3, ["width"] = 480, ["height"] = 270,
    });
    var folder = (string)result["path"]!;
    Check.Equal(Paths.Real(Path.Combine(project, "artifacts", "agent", "sequences")), Paths.Real(Path.GetDirectoryName(folder)!));
    Check.That(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "sequence.json"))), result), result);
    Check.That((int)result["start"]! == 779 && (int)result["last"]! == 788 && (int)result["frames"]! == 4, result);
    Check.That((string?)result["runId"] == (string?)run["runId"] && (int)result["ticksPerSecond"]! == 60, result);
    var frames = Directory.GetFiles(folder, "*.png").Select(Path.GetFileName).Order(StringComparer.Ordinal);
    Check.That(frames.SequenceEqual(Enumerable.Range(0, 4).Select(i => $"{i:000000}.png")), string.Join(',', frames));
    Rgb before = Rgb.Load(Path.Combine(folder, "000000.png")), flash = Rgb.Load(Path.Combine(folder, "000001.png"));
    Check.That(before.Width == 480 && before.Height == 270 && flash.Width == 480 && flash.Height == 270);
    var (r, g, b) = before.ChannelMeanDifference(flash);
    Check.That(Math.Max(r, Math.Max(g, b)) > 10, (r, g, b));
    Check.Equal(0, server.Close());
    Console.WriteLine("Verified MCP frame sequence and the breach flash.");
    return Task.CompletedTask;
});
