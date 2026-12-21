using System.Text.Json.Nodes;

namespace Mantis.TestSupport;

/// <summary>A report that cannot be measured or compared: invalid samples, a mismatched baseline or noisy timings.</summary>
public class BudgetError(string message) : Exception(message);

/// <summary>Valid timings too noisy to compare. The run is inconclusive, not failed: repeat it on a quieter machine.</summary>
public sealed class UnstableTimings(string message) : BudgetError(message);

/// <summary>Timing summaries and budget comparisons for benchmarks/iteration.cs.</summary>
public static class Iteration
{
    public const string Schema = "mantis.iteration/1";
    public const string BudgetSchema = "mantis.iteration-budgets/1";
    public static readonly string[] Metrics = ["create", "coldBuild", "noChange", "edit", "assetChange", "assetCached", "inspectLate"];

    private static void Require(bool ok, string message)
    {
        if (!ok)
            throw new BudgetError(message);
    }

    private static double Median(IReadOnlyList<double> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <summary>Raw samples in milliseconds with their median, nearest-rank p95 and median absolute deviation.</summary>
    public static JsonObject Summary(JsonNode? samples)
    {
        var values = new List<double>();
        foreach (var x in samples as JsonArray ?? [])
        {
            Require(x is JsonValue v && Number(v) is not null, "Expected finite positive samples in milliseconds");
            values.Add(Number((JsonValue)x!)!.Value);
        }
        return Summary(values);
    }

    private static double? Number(JsonValue value) =>
        value.TryGetValue<double>(out var d) ? d
        : value.TryGetValue<int>(out var i) ? i
        : value.TryGetValue<long>(out var l) ? l
        : value.TryGetValue<System.Text.Json.JsonElement>(out var e) && e.ValueKind == System.Text.Json.JsonValueKind.Number ? e.GetDouble()
        : null;

    public static JsonObject Summary(IReadOnlyList<double> values)
    {
        Require(values.Count > 0 && values.All(d => double.IsFinite(d) && d > 0), "Expected finite positive samples in milliseconds");
        var center = Median(values);
        return new JsonObject
        {
            ["samplesMs"] = new JsonArray([.. values.Select(v => (JsonNode)v)]),
            ["medianMs"] = Math.Round(center, 3),
            ["p95Ms"] = values.Order().ElementAt((int)Math.Ceiling(.95 * values.Count) - 1),
            ["madMs"] = Math.Round(Median([.. values.Select(x => Math.Abs(x - center))]), 3),
        };
    }

    /// <summary>Compare raw samples with a reference report and return the regressions. Never trust old derived statistics.</summary>
    public static JsonArray Compare(JsonNode reference, JsonNode candidate)
    {
        foreach (var key in new[] { "schema", "environment", "fixture", "trials", "warmups" })
            Require(JsonNode.DeepEquals(candidate[key], reference[key]), $"Incompatible {key}");
        var count = candidate["trials"] is JsonValue t && t.TryGetValue<int>(out var n) ? n : 0;
        var label = candidate["environment"]?["label"];
        Require((string?)candidate["schema"] == Schema && label is JsonValue l && l.TryGetValue<string>(out var s) && s.Length > 0 && count >= 5,
            "Budget checks require a named runner and at least five trials");
        var failures = new JsonArray();
        foreach (var name in Metrics)
        {
            var old = Summary(reference["metrics"]![name]!["samplesMs"]);
            var fresh = Summary(candidate["metrics"]![name]!["samplesMs"]);
            foreach (var result in new[] { old, fresh })
            {
                Require(result["samplesMs"]!.AsArray().Count == count, $"Incorrect trial count for {name}");
                if ((double)result["madMs"]! > (double)result["medianMs"]! * .15)
                    throw new UnstableTimings($"Unstable {name} timings. Repeat on a quiet runner.");
            }
            // CLI startup and short file operations have a larger fixed component of scheduling noise.
            var limit = Math.Round((double)old["medianMs"]! * 1.20 + 25, 3);
            if ((double)fresh["medianMs"]! > limit)
                failures.Add(new JsonObject { ["metric"] = name, ["allowedMs"] = limit, ["observedMs"] = fresh["medianMs"]!.DeepClone() });
        }
        return failures;
    }

    /// <summary>
    /// Check each median against the agreed ceiling for the report's runner class and return the metrics over budget.
    /// Ceilings are absolute, so they catch large regressions even where two runs cannot be compared closely.
    /// </summary>
    public static JsonArray Ceilings(JsonNode budgets, JsonNode report)
    {
        Require((string?)budgets["schema"] == BudgetSchema && (string?)report["schema"] == Schema, "Incompatible budget or report schema");
        var label = report["environment"]?["label"] is JsonValue l && l.TryGetValue<string>(out var s) && s.Length > 0 ? s : null;
        Require(label is not null, "Budget checks require a named runner");
        var ceilings = budgets["runners"]?[label!]?["medianMs"] as JsonObject;
        Require(ceilings is not null, $"No agreed budgets for runner {label}");
        var failures = new JsonArray();
        foreach (var name in Metrics)
        {
            Require(ceilings![name] is JsonValue c && c.TryGetValue<double>(out var limit) && limit > 0, $"Missing budget for {name}");
            var fresh = Summary(report["metrics"]?[name]?["samplesMs"]);
            if ((double)fresh["medianMs"]! > (double)ceilings[name]!)
                failures.Add(new JsonObject
                {
                    ["metric"] = name, ["rule"] = "ceiling", ["allowedMs"] = ceilings[name]!.DeepClone(), ["observedMs"] = fresh["medianMs"]!.DeepClone(),
                });
        }
        return failures;
    }
}
