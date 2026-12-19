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
void Fails(JsonNode baseline, JsonNode candidate, object detail)
{
    try
    {
        Iteration.Compare(baseline, candidate);
    }
    catch (BudgetError)
    {
        return;
    }
    throw new CheckFailed($"Expected a budget error for {detail}");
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
        Fails(baseline, candidate, string.Join(',', samples));
    }

    // Shared runner timings are informational.
    candidate = Baseline();
    baseline["environment"]!["label"] = null;
    candidate["environment"]!["label"] = null;
    Fails(baseline, candidate, "an unnamed runner");
    Console.WriteLine("Iteration budget checks passed.");
    return Task.CompletedTask;
});
