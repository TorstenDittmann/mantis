// PHYS-01, PHYS-02 and PHYS-09. Run every rigid-body stress scene three times on this runtime and print one JSON
// line per scene: contact quality, the reproducibility digest and the CPU cost per tick. Then do the same for piles of soft bodies.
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
foreach (int count in new[] { 1, 8, 16, 32, 64 })
{
    var design = SoftDesign.Ball(.5f, .22f);
    var times = new List<double>();
    ulong? digest = null;
    bool reproducible = true;
    float least = 1, most = 1;
    int settled = -1;
    for (int pass = 0; pass < 2; pass++)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
        var soft = new SoftWorld(world);
        for (int i = 0; i < count; i++)
            soft.Add(design, new(i % 4 * 1.05f - 1.5f + i / 16 * .1f, .6f + i / 16 * 1.1f, i / 4 % 4 * 1.05f - 1.5f), System.Numerics.Quaternion.CreateFromYawPitchRoll(i, .5f * i, 0));
        times.Clear();
        settled = -1;
        for (int tick = 0; tick < 2400 && settled < 0; tick++)
        {
            long start = Stopwatch.GetTimestamp();
            soft.Step();
            world.Step();
            // The time of the pile while it moves.
            if (tick < 300) times.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            for (int i = 0; i < count; i++)
            {
                float share = soft[i].Volume / design.Volume;
                (least, most) = (MathF.Min(least, share), MathF.Max(most, share));
            }
            if (soft.Stats.Awake == 0) settled = tick;
        }
        digest ??= soft.Digest();
        reproducible &= digest == soft.Digest();
    }
    times.Sort();
    if (!reproducible || least < .95f || most > 1.01f) failures++;
    Console.WriteLine(new JsonObject
    {
        ["scene"] = "soft-pile", ["bodies"] = count, ["points"] = design.Points.Length, ["tetrahedra"] = design.Tetrahedra.Length / 4,
        ["leastVolume"] = least, ["mostVolume"] = most, ["settledTick"] = settled, ["digest"] = digest!.Value.ToString("x16"), ["reproducible"] = reproducible,
        ["meanMs"] = Math.Round(times.Average(), 4), ["p95Ms"] = Math.Round(times[(int)(times.Count * .95)], 4), ["maxMs"] = Math.Round(times[^1], 4)
    }.ToJsonString());
}
return check && failures > 0 ? 1 : 0;
