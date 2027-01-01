using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;

namespace Mantis.Cli;

internal sealed class ProjectTrace
{
    private readonly TraceArchive? _archive;
    private ProjectTrace(JsonObject data) => Data = data;
    private ProjectTrace(TraceArchive archive)
    {
        _archive = archive;
        Data = archive.Summary;
    }
    public JsonObject Data { get; }
    public string Scenario => Data["scenario"]!.GetValue<string>();
    public string Build => Data["build"]!.GetValue<string>();
    public int Tick => Data["tick"]!.GetValue<int>();
    public int Seed => Data["seed"]!.GetValue<int>();
    public string RunId => Data["runId"]!.GetValue<string>();
    public JsonObject Frame(int tick) => _archive?.Frame(tick) ?? Data["frames"]![tick]!.AsObject();
    public static ProjectTrace Read(string path)
    {
        if (Directory.Exists(path)) return new(new TraceArchive(path));
        string text = File.ReadAllText(path);
        // The command line once had this game built in, with a format of its own.
        using (var json = JsonDocument.Parse(text))
            if (json.RootElement.ValueKind == JsonValueKind.Object && !json.RootElement.TryGetProperty("format", out _)
                && json.RootElement.TryGetProperty("scenario", out var scenario) && scenario.ValueEquals("locked-gate"))
                throw new InvalidDataException($"'{path}' records the Locked Gate that Mantis 0.4 and earlier had built in. " +
                    "Read it with that version, or record samples/LockedGate again.");
        return new(TraceData.Parse(text));
    }

    public int Inspect(string id, int tick, TextWriter output)
    {
        if (tick > Tick) throw new ArgumentException($"Trace ends at tick {Tick}.");
        var frame = Frame(tick);
        if (!frame["state"]!.AsObject().TryGetPropertyValue(id, out var fields))
            throw new ArgumentException($"No object '{id}' at tick {tick}.");
        object? lastChange = null, lastRejection = null;
        for (int i = tick; i >= 0 && (lastChange == null || lastRejection == null); i--)
        {
            if (_archive != null && (i == tick || (i + 1) % TraceArchive.SegmentTicks == 0)
                && !_archive.MayContain(i, id, lastChange == null, lastRejection == null))
            {
                i -= i % TraceArchive.SegmentTicks;
                continue;
            }
            var current = Frame(i);
            if (lastChange == null && i > 0 && !JsonNode.DeepEquals(current["state"]![id], Frame(i - 1)["state"]![id]))
                lastChange ??= new { tick = i, previous = Frame(i - 1)["state"]![id] };
            if (lastRejection != null) continue;
            foreach (var item in current["events"]!.AsArray().Reverse())
                if (item!["objectId"]!.GetValue<string>() == id && item["reason"] != null)
                    lastRejection ??= new { tick = i, @event = item };
        }

        output.WriteLine(JsonSerializer.Serialize(new
        {
            RunId, Scenario, Build, Seed, objectId = id, tick, fields, lastChange, lastRejection,
            input = frame["input"], events = frame["events"]
        }, Command.Json));
        return 0;
    }

    public static JsonObject? Difference(ProjectTrace left, ProjectTrace right)
    {
        if (left.Scenario != right.Scenario)
            throw new ArgumentException("Choose two runs of the same project.");
        int end = Math.Min(left.Tick, right.Tick);
        for (int tick = 0; tick <= end; tick++)
        {
            var a = left.Frame(tick);
            var b = right.Frame(tick);
            if (!JsonNode.DeepEquals(a["input"], b["input"]))
                return Diff(tick, "player", "input", a["input"], b["input"]);
            var before = a["state"]!.AsObject();
            var after = b["state"]!.AsObject();
            if (!JsonNode.DeepEquals(before, after))
            {
                foreach (string id in Keys(before, after))
                {
                    if (before.ContainsKey(id) == after.ContainsKey(id) && JsonNode.DeepEquals(before[id], after[id])) continue;
                    if (before[id] is not JsonObject x || after[id] is not JsonObject y)
                        return Diff(tick, id, "object", before[id], after[id]);
                    foreach (string key in Keys(x, y))
                        if (x.ContainsKey(key) != y.ContainsKey(key) || !JsonNode.DeepEquals(x[key], y[key]))
                            return Diff(tick, id, key, x[key], y[key]);
                }
            }
            if (!JsonNode.DeepEquals(a["completed"], b["completed"]))
                return Diff(tick, "world", "completed", a["completed"], b["completed"]);
            var l = a["events"]!.AsArray();
            var r = b["events"]!.AsArray();
            for (int i = 0; i < Math.Max(l.Count, r.Count); i++)
            {
                var x = i < l.Count ? l[i] : null;
                var y = i < r.Count ? r[i] : null;
                if (!JsonNode.DeepEquals(x, y))
                    return Diff(tick, (x ?? y)!["objectId"]!.GetValue<string>(), $"events[{i}]", x, y);
            }
        }
        return left.Tick == right.Tick ? null : Diff(end + 1, "world", "lastTick", left.Tick, right.Tick);

        static IEnumerable<string> Keys(JsonObject a, JsonObject b) => a.Select(p => p.Key).Union(b.Select(p => p.Key));
        static JsonObject Diff(int tick, string id, string field, JsonNode? expected, JsonNode? actual) => new()
        {
            ["tick"] = tick, ["objectId"] = id, ["field"] = field,
            ["expected"] = expected?.DeepClone(), ["actual"] = actual?.DeepClone()
        };
    }
}
