// Exercise budget failures deterministically without wall-clock limits on shared CI.
// Usage: dotnet run tests/iteration-budget.cs
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

JsonObject Baseline()
{
    var metrics = new JsonObject();
    foreach (var name in Iteration.Metrics)
        metrics[name] = Iteration.Summary([100, 101, 99, 100, 110]);
    return new JsonObject
    {
        ["schema"] = Iteration.Schema, ["environment"] = new JsonObject { ["label"] = "worker", ["sdk"] = "11.0.101" },
        ["trials"] = 5, ["warmups"] = 1, ["fixture"] = "demo", ["metrics"] = metrics,
    };
}
void Fails(JsonNode baseline, JsonNode candidate, object detail, bool unstable = false)
{
    try
    {
        Iteration.Compare(baseline, candidate);
    }
    catch (BudgetError e)
    {
        Check.Equal(unstable, e is UnstableTimings);
        return;
    }
    throw new CheckFailed($"Expected a budget error for {detail}");
}
JsonObject Budgets(double limit)
{
    var medians = new JsonObject();
    foreach (var name in Iteration.Metrics)
        medians[name] = limit;
    return new JsonObject
    {
        ["schema"] = Iteration.BudgetSchema, ["runners"] = new JsonObject { ["worker"] = new JsonObject { ["medianMs"] = medians } },
    };
}

return await Check.Run(() =>
{
    // A regression is decided from samples, not cached statistics.
    var baseline = Baseline();
    var candidate = Baseline();
    Check.Equal(0, Iteration.Compare(baseline, candidate).Count);
    candidate["metrics"]!["edit"]!["samplesMs"] = new JsonArray(146, 146, 146, 146, 146);
    Check.Json("""[{"metric": "edit", "allowedMs": 145, "observedMs": 146}]""", Iteration.Compare(baseline, candidate));

    // Stale or incompatible runs fail closed.
    foreach (var field in new[] { "schema", "fixture", "environment", "trials", "warmups" })
    {
        candidate = Baseline();
        candidate[field] = "mismatch";
        Fails(baseline, candidate, field);
    }

    // Invalid, noisy and incomplete samples.
    foreach (var samples in new[] { new double[] { 0, 0, 0, 0, 0 }, [double.NaN, double.NaN, double.NaN, double.NaN, double.NaN],
        [10, 10, 10, 10], [1, 2, 3, 95, 100] })
    {
        candidate = Baseline();
        candidate["metrics"]!["inspectLate"]!["samplesMs"] = new JsonArray([.. samples.Select(s => (JsonNode)JsonValue.Create(s))]);
        Fails(baseline, candidate, string.Join(',', samples), unstable: samples.Length == 5 && samples.All(double.IsFinite) && samples[0] > 0);
    }

    // Shared runner timings are informational.
    candidate = Baseline();
    baseline["environment"]!["label"] = null;
    candidate["environment"]!["label"] = null;
    Fails(baseline, candidate, "an unnamed runner");

    // Agreed ceilings are absolute and apply to the named runner class only.
    candidate = Baseline();
    Check.Equal(0, Iteration.Ceilings(Budgets(100), candidate).Count);
    Check.Json("""[{"metric": "create", "rule": "ceiling", "allowedMs": 99, "observedMs": 100}]""",
        new JsonArray([.. Iteration.Ceilings(Budgets(99), candidate).Take(1).Select(f => f!.DeepClone())]));
    Check.Equal(Iteration.Metrics.Length, Iteration.Ceilings(Budgets(99), candidate).Count);
    foreach (var broken in new Action<JsonObject>[]
    {
        b => b["schema"] = "mantis.iteration-budgets/0",
        b => b["runners"] = new JsonObject { ["laptop"] = b["runners"]!["worker"]!.DeepClone() },
        b => b["runners"]!["worker"]!["medianMs"]!.AsObject().Remove("inspectLate"),
        b => b["runners"]!["worker"]!["medianMs"]!["edit"] = -1,
    })
    {
        var budgets = Budgets(100);
        broken(budgets);
        try
        {
            Iteration.Ceilings(budgets, candidate);
            throw new CheckFailed($"Expected a budget error for {budgets.ToJsonString()}");
        }
        catch (BudgetError e) when (e is not UnstableTimings)
        {
        }
    }

    // The committed budgets name every metric.
    var committed = JsonNode.Parse(File.ReadAllBytes(Path.Combine(Repo.Root, "benchmarks", "iteration-budgets.json")))!;
    foreach (var (label, _) in committed["runners"]!.AsObject())
    {
        candidate["environment"]!["label"] = label;
        Iteration.Ceilings(committed, candidate);
    }
    Console.WriteLine("Iteration budget checks passed.");
    return Task.CompletedTask;
});
