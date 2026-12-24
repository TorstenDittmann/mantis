using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Headless;
using MantisProject;

namespace Mantis.Tests;

/// <summary>Runs samples/LockedGate in this process with the runner of a project's headless host.</summary>
internal static class LockedGate
{
    public static (int Code, string Output, string Error) Run(int delay, params string[] options)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        ProjectGame Create() => new(delay);
        int code;
        try { code = GameRunner.Run(["run", .. options], Create(), Create, output, error); }
        catch (Exception e) when (e is ArgumentException or InvalidDataException or JsonException)
        {
            // The host prints the message and returns 2.
            error.Write(e.Message);
            code = 2;
        }
        return (code, output.ToString(), error.ToString());
    }

    public static JsonNode Trace(int delay = ProjectGame.OpeningTicks, params string[] options) =>
        JsonNode.Parse(Run(delay, ["--trace", .. options]).Output)!;

    /// <summary>Records a run where the MCP tools look for it and returns its ID.</summary>
    public static string Record(string workspace, int delay = ProjectGame.OpeningTicks)
    {
        var trace = Trace(delay);
        string id = trace["runId"]!.GetValue<string>();
        string runs = Path.Combine(workspace, "artifacts", "agent", "runs");
        Directory.CreateDirectory(runs);
        File.WriteAllText(Path.Combine(runs, id + ".json"), trace.ToJsonString());
        return id;
    }
}
