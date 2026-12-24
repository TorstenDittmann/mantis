// PHYS-01 and PHYS-02. Run every rigid-body stress scene three times on this runtime and print one JSON
// line per scene: contact quality, the reproducibility digest and the CPU cost per tick.
// Usage: dotnet run -c Release --project benchmarks/Mantis.PhysicsBench [-- --check]
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.TestSupport;

bool check = args is ["--check"];
if (args.Length > 0 && !check)
{
    Console.Error.WriteLine("Usage: Mantis.PhysicsBench [--check]");
    return 2;
}
int failures = 0;
foreach (var name in RigidStress.Names)
{
    RigidStressReport? first = null;
    var times = new List<double>();
    bool reproducible = true;
    // The first pass warms the JIT. The last pass is timed.
    for (int pass = 0; pass < 3; pass++)
    {
        var run = RigidStress.Create(name);
        times.Clear();
        long start = Stopwatch.GetTimestamp();
        while (!run.IsComplete)
        {
            long before = Stopwatch.GetTimestamp();
            run.Step();
            times.Add(Stopwatch.GetElapsedTime(before).TotalMilliseconds);
        }
        var report = run.Report();
        first ??= report;
        reproducible &= report == first;
    }
    times.Sort();
    var r = first!.Value;
    bool ok = reproducible && r.Tunneled == 0;
    if (!ok) failures++;
    Console.WriteLine(new JsonObject
    {
        ["scene"] = name, ["runtime"] = RuntimeInformation.FrameworkDescription,
        ["os"] = RuntimeInformation.OSDescription, ["architecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
        ["bodies"] = r.Bodies, ["ticks"] = r.Ticks, ["maxPenetration"] = r.MaxPenetration, ["tunneled"] = r.Tunneled,
        ["settledTick"] = r.SettledTick, ["sleepingAtEnd"] = r.SleepingAtEnd, ["maxDrift"] = r.MaxDrift,
        ["maxPoints"] = r.MaxPoints, ["maxJointDrift"] = r.MaxJointDrift, ["maxJointAngle"] = r.MaxJointAngle,
        ["breaks"] = r.Breaks, ["recovered"] = r.Recovered, ["digest"] = r.Digest.ToString("x16"), ["reproducible"] = reproducible,
        ["meanMs"] = Math.Round(times.Average(), 4), ["p95Ms"] = Math.Round(times[(int)(times.Count * .95)], 4),
        ["maxMs"] = Math.Round(times[^1], 4)
    }.ToJsonString(new JsonSerializerOptions { WriteIndented = false }));
}
return check && failures > 0 ? 1 : 0;
