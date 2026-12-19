using System.Text.Json.Nodes;

namespace Mantis.TestSupport;

/// <summary>
/// A game project in a scratch folder, driven by the built mantis CLI against this checkout's engine.
/// Every command but <c>new</c> gets <c>--project</c>.
/// </summary>
public sealed class GameProject(string folder)
{
    private static readonly Dictionary<string, string> Environment = new()
    {
        ["MANTIS_ROOT"] = Repo.Root, ["MSBUILDDISABLENODEREUSE"] = "1",
    };

    public string Folder { get; } = folder;

    /// <summary>Run a command and return its exit code and both output streams.</summary>
    public (int Code, string Output, string Error) Run(string command, params object[] rest)
    {
        string[] target = command == "new" ? [] : ["--project", Folder];
        return Cli.Run(TimeSpan.FromSeconds(600), Environment, [command, .. rest.Select(a => a.ToString()!), .. target]);
    }

    /// <summary>Run a command that must succeed and parse its JSON report.</summary>
    public JsonNode Json(string command, params object[] rest)
    {
        var (code, stdout, stderr) = Run(command, rest);
        Check.That(code == 0, (command, string.Join(" ", rest), stderr, stdout[..Math.Min(stdout.Length, 2000)]));
        return JsonNode.Parse(stdout)!;
    }

    /// <summary>Create the project with <c>mantis new</c> and remove the template's sample scene.</summary>
    public static GameProject Create(string folder)
    {
        var project = new GameProject(folder);
        project.Json("new", folder);
        File.Delete(Path.Combine(folder, "Harbor.cs"));
        return project;
    }
}
