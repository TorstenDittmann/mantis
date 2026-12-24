using System.Text.Json.Nodes;
using Mantis.TestSupport;

namespace Mantis.Examples;

/// <summary>
/// The check of one sample. Its class has the name of the sample's folder and a file of its own beside this one, and
/// tests/examples-smoke.cs finds it by itself, so branches that add samples never edit the same lines.
/// </summary>
public abstract class Example
{
    private static readonly string[] Unset = ["DISPLAY", "WAYLAND_DISPLAY"];

    /// <summary>A folder for files of this run. It holds the replay of the sample as name.json in lower case.</summary>
    protected string Scratch { get; private set; } = "";

    public string Name => GetType().Name;

    /// <summary>Whether tick 60 must also pass the geometry audit without a warning.</summary>
    public virtual bool Audited => true;

    /// <summary>Whether the audit of this sample stops at its limit. It must still find no error before that.</summary>
    public virtual bool AuditStopsAtLimit => false;

    /// <summary>Replay the sample and check what happened in it.</summary>
    protected abstract void Verify();

    public static IEnumerable<Example> All => typeof(Example).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Example)))
        .OrderBy(t => t.Name, StringComparer.Ordinal).Select(t => (Example)Activator.CreateInstance(t)!);

    public void Run(string scratch)
    {
        Scratch = scratch;
        Verify();
        if (!Audited) return;
        var frame = Tool("audit", "--no-build", "--tick", 60);
        Check.That(frame.Code == 0 || AuditStopsAtLimit, (Name, frame.Error));
        var result = JsonNode.Parse(frame.Output)!;
        // A split screen has a report for each player's view.
        foreach (var report in new[] { result["audit"]! }.Concat(result["panes"]?.AsArray().Select(p => p!) ?? []))
            Check.That(AuditStopsAtLimit ? (int)report["errors"]! == 0 && report["issues"]!.AsArray().All(i => (string?)i!["code"] == "scanLimit")
                : !Truthy(report["warnings"]) && !Truthy(report["incomplete"]), (Name, report["issues"]));
    }

    /// <summary>Run a command of the CLI on the sample, without a display.</summary>
    protected (int Code, string Output, string Error) Tool(string command, params object[] args) => Tool(command, args, null);

    protected (int Code, string Output, string Error) Tool(string command, object[] args, Dictionary<string, string>? environment) =>
        Command.Run("dotnet", [Repo.Cli, command, "--project", Path.Combine(Repo.Root, "samples", Name), .. args],
            Repo.Root, environment, timeout: TimeSpan.FromSeconds(180), unset: Unset);

    protected JsonNode Run(int expected, params object[] args)
    {
        var result = Tool("run", args);
        Check.That(result.Code == expected, (Name, result.Output, result.Error));
        return JsonNode.Parse(result.Output)!;
    }

    /// <summary>Replay the sample, check its verified end tick and return the saved frames.</summary>
    protected (JsonNode End, JsonArray Frames) Replay(int tick, params object[] expect)
    {
        var trace = Path.Combine(Scratch, Name.ToLowerInvariant() + ".json");
        var end = Run(0, ["--verify", "--expect-complete", .. expect, "--save", trace]);
        Check.That((bool)end["verified"]! && (bool)end["succeeded"]! && (int)end["tick"]! == tick, (Name, end["tick"]));
        return (end, JsonNode.Parse(File.ReadAllText(trace))!["frames"]!.AsArray());
    }

    protected static JsonNode State(JsonArray frames, int tick) => frames[tick]!["state"]!;

    protected static bool Same(JsonNode? a, JsonNode? b) => JsonNode.DeepEquals(a, b);

    protected static IEnumerable<JsonNode> Events(JsonArray frames) => frames.SelectMany(f => f!["events"]!.AsArray().Select(e => e!));

    protected static string Timeline(JsonArray frames, string field = "kind") => string.Join(" ",
        frames.SelectMany(f => f!["events"]!.AsArray().Select(e => $"{f["tick"]}:{e![field]}")));

    /// <summary>The film loops: the last frame matches the first and differs halfway through.</summary>
    protected static void Loops(string name, JsonArray frames, int middle) =>
        Check.That(Same(State(frames, 0), State(frames, frames.Count - 1)) && !Same(State(frames, 0), State(frames, middle)), name);

    protected static bool Truthy(JsonNode? node) => node switch
    {
        null => false,
        JsonArray array => array.Count > 0,
        JsonObject obj => obj.Count > 0,
        JsonValue value when value.TryGetValue(out bool b) => b,
        JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
        JsonValue value when value.TryGetValue(out double d) => d != 0,
        _ => true,
    };
}
