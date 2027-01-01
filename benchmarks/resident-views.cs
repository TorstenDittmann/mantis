#!/usr/bin/env dotnet
// dotnet run -c Release benchmarks/resident-views.cs -- [direct|gpu]
#:project ../src/Mantis.Native/Mantis.Native.csproj
#:include ../tests/Support/ResidentDistrict.cs
#:property PublishAot=false
using System.Diagnostics;
using System.Globalization;
using Mantis.Native;
using Mantis.Rendering;
using Mantis.TestSupport;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
using var host = new NativeHost(384, 256, true, "District", "standard") { ProfileFrames = true };
host.GpuDrivenViews = args switch
{
    [] or ["direct"] => false,
    ["gpu"] => true,
    _ => throw new ArgumentException("Expected direct or gpu.")
};
Console.WriteLine($"{host.Driver}, GPU views: {host.GpuDrivenViews}");
Console.WriteLine("buildings,views,cull_ms,submission_ms,gpu_ms,draws,view_draws,resident_bytes,view_scratch_bytes,target_bytes,median_ms,p95_ms,p99_ms");
foreach (int side in new[] { 8, 16, 32, 64, 128 })
foreach (int views in new[] { 0, 1, 4 })
{
    var district = new ResidentDistrict(side);
    var first = district.Frame(0, views);
    long start = Stopwatch.GetTimestamp();
    do host.Draw(first);
    while (host.GpuTimingStatus == "calibrating" && Stopwatch.GetElapsedTime(start).TotalSeconds < 5);
    host.ResetHistory();
    const int n = 101;
    double[] wall = new double[n], cull = new double[n], submission = new double[n], gpu = new double[n];
    int[] draws = new int[n], viewDraws = new int[n];
    long scratch = 0, viewScratch = 0;
    for (int i = -20; i < n; i++)
    {
        var scene = district.Frame(Math.Max(0, i), views);
        long before = Stopwatch.GetTimestamp();
        host.Draw(scene);
        if (i < 0) continue;
        wall[i] = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
        cull[i] = host.ViewCullingMs;
        submission[i] = host.LastTimings.SubmissionMs;
        gpu[i] = host.GpuBetweenPassesMs + host.TimedStages.Sum(stage => host.GpuStageMs(stage) ?? 0) ?? double.NaN;
        draws[i] = host.DrawCalls;
        viewDraws[i] = host.PassStats(FrameStage.Views).DrawCalls;
        scratch = Math.Max(scratch, host.ResidentScratchBytes);
        viewScratch = Math.Max(viewScratch, host.ViewScratchBytes);
    }
    foreach (Array samples in new Array[] { wall, cull, submission, gpu, draws, viewDraws }) Array.Sort(samples);
    if ((viewScratch > 0) != (host.GpuDrivenViews && views > 0)) throw new Exception("Unexpected compaction path.");
    Console.WriteLine($"{side * side},{views},{cull[50]:F4},{submission[50]:F4},{gpu[50]:F4},{draws[50]},{viewDraws[50]},{scratch},{viewScratch},{host.TargetBytes},{wall[50]:F4},{wall[95]:F4},{wall[99]:F4}");
}
