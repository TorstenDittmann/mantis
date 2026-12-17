using System.Text.Json.Nodes;
using Mantis.Benchmarks;
using Xunit;

namespace Mantis.Tests;

public class BenchmarkTests
{
    [Theory]
    [InlineData(100, 10_000, 9500, false, false)]
    [InlineData(100, 10_000, 9499, true, false)]
    [InlineData(100, 6000, 6000, false, false)]
    [InlineData(100, 6000, 5999, false, true)]
    [InlineData(100, 10_000, 5000, true, true)]
    [InlineData(1000, 6000, 5999, false, false)]
    [InlineData(1000, 6000, 5500, true, false)]
    public void ComparisonUsesStrictDropLimitAndActorSpecificTarget(
        int actors, double baseline, double current, bool slower, bool missed)
    {
        var result = TileBenchmark.Compare(actors, baseline, current);
        Assert.Equal(slower, result.SlowerThanLimit);
        Assert.Equal(missed, result.MissedTarget);
        Assert.Equal((baseline - current) * 100 / baseline, result.ThroughputDropPercent, 9);
        Assert.Equal(slower || missed ? "failed" : "passed", result.Status);
    }

    [Fact]
    public void QuickReportCanCompareAnotherBuildWithoutDependingOnMachineSpeed()
    {
        var baseline = Run(0, "--actors", "1000");
        Assert.Null(baseline["comparison"]);
        Assert.Null(baseline["meetsThroughputTarget"]);
        Assert.Equal(3, baseline["trials"]!.AsArray().Count);
        Assert.Equal(0.1, baseline["trialSeconds"]!.GetValue<double>());
        Assert.Equal(3600, baseline["correctness"]!["tick"]!.GetValue<int>());
        Assert.Equal(813_723L, baseline["correctness"]!["state"]!["collisions"]!.GetValue<long>());
        Assert.True(Guid.TryParse(baseline["buildId"]!.GetValue<string>(), out _));
        baseline["buildId"] = Guid.NewGuid();

        // Put the reference rates well outside the range of a real run in either direction.
        baseline["median"]!["ticksPerSecond"] = .01;
        var faster = WithBaseline(0, baseline.ToJsonString(), "1000");
        Assert.Equal("passed", faster["comparison"]!["status"]!.GetValue<string>());
        Assert.True(JsonNode.DeepEquals(baseline["correctness"], faster["correctness"]));

        baseline["median"]!["ticksPerSecond"] = 1e13;
        var slower = WithBaseline(1, baseline.ToJsonString(), "1000");
        Assert.Equal("failed", slower["comparison"]!["status"]!.GetValue<string>());
        Assert.True(slower["comparison"]!["slowerThanLimit"]!.GetValue<bool>());
        Assert.False(slower["comparison"]!["missedTarget"]!.GetValue<bool>());
        Assert.Equal(3, slower["trials"]!.AsArray().Count);
    }

    [Fact]
    public void IncompatibleOrMalformedBaselinesAreRejectedBeforeTiming()
    {
        var baseline = Run(0);
        Assert.Equal(84_084L, baseline["correctness"]!["state"]!["collisions"]!.GetValue<long>());
        Assert.False(string.IsNullOrWhiteSpace(baseline["runner"]!["cpuModel"]!.GetValue<string>()));
        foreach (var field in new[] { "configuration", "frameworkDescription", "seed" })
        {
            var other = baseline.DeepClone();
            other[field] = "different";
            Reject(other);
        }
        var machine = baseline.DeepClone();
        machine["runner"]!["cpuModel"] = "another model";
        Reject(machine);
        var differentCount = baseline.DeepClone();
        differentCount["actors"] = 1000;
        Reject(differentCount);
        var full = baseline.DeepClone();
        full["full"] = true;
        Reject(full);
        var changedGame = baseline.DeepClone();
        changedGame["correctness"]!["eventHash"] = 0;
        Reject(changedGame);

        var incomplete = baseline.DeepClone();
        incomplete["trials"]!.AsArray().RemoveAt(0);
        Reject(incomplete, "invalid-baseline");
        baseline["median"]!["ticksPerSecond"] = 0;
        Reject(baseline, "invalid-baseline");
        var malformed = WithBaseline(2, "{");
        Assert.Equal("invalid-baseline", malformed["comparison"]!["status"]!.GetValue<string>());

        static void Reject(JsonNode input, string status = "incompatible")
        {
            var result = WithBaseline(2, input.ToJsonString());
            Assert.Equal(status, result["comparison"]!["status"]!.GetValue<string>());
            Assert.Null(result["trials"]);
        }
    }

    private static JsonNode WithBaseline(int expected, string contents, string actors = "100")
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, contents);
            return Run(expected, "--actors", actors, "--baseline", path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static JsonNode Run(int expected, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        int status = TileBenchmark.Execute(args, output, error);
        Assert.Equal(expected, status);
        if (status != 2)
            Assert.Empty(error.ToString());
        return JsonNode.Parse(output.ToString())!;
    }
}
