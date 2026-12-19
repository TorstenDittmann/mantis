using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Mantis.Native;

namespace Mantis.WorldBench;

internal static class Program
{
    private const string Schema = "mantis.world-budgets/1";
    private const int KiB = 1024, MiB = 1024 * KiB;

    private readonly record struct Budget(double Value, double Maximum)
    {
        public bool Passed => Value <= Maximum;
    }

    private static int Main(string[] args)
    {
        try
        {
            bool strict = args is [.., "--strict"];
            if (strict) args = args[..^1];
            if (args is not ([] or ["--smoke"] or ["--long"]))
                throw new ArgumentException("Usage: Mantis.WorldBench [--smoke | --long] [--strict]");
            using var host = new NativeHost(480, 270, true, "Mantis world budget", "review") { ProfileFrames = true };
            string driver = host.Driver.ToLowerInvariant();
            if (!driver.Contains("vulkan") || !(driver.Contains("llvmpipe") || driver.Contains("lavapipe")))
                throw new InvalidOperationException($"Select Mesa Lavapipe with VK_DRIVER_FILES. Got {host.Driver}.");
            return Measure(host, args is ["--long"], strict);
        }
        catch (Exception exception)
        {
            Write(new { schema = Schema, passed = false, error = exception.Message });
            return 2;
        }
    }

    private static int Measure(NativeHost host, bool extended, bool strict)
    {
        // Use a fresh world after shader, pipeline and JIT warmup. The initial 25-chunk
        // publication and mesh uploads of that fresh world count toward all route budgets.
        var warmup = Floodwall.Run(host, reach: 1).Frames;
        if (host.ShadowSize != 1024 || host.LitSamples != 1)
            throw new InvalidOperationException("Unexpected review quality settings.");
        long before = GC.GetTotalAllocatedBytes(precise: true);
        var (frames, route) = Floodwall.Run(host, reach: extended ? 96 : 8);
        long managedAllocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - before;
        using var process = Process.GetCurrentProcess();
        long peakWorkingSetBytes = process.PeakWorkingSet64;
        if (peakWorkingSetBytes <= 0) throw new InvalidOperationException("Process peak working set is unavailable.");

        var loads = frames.Where(f => f.Phase == "stream").Select(f => f.LoadMs).Order().ToArray();
        var times = frames.Select(f => f.FrameMs).Order().ToArray();
        var edits = frames.Where(f => f.Phase is "open" or "repair").ToArray();
        var budgets = new Dictionary<string, Budget>
        {
            ["peakWorkingSetBytes"] = new(peakWorkingSetBytes, 512 * MiB),
            ["peakCachedChunks"] = new(frames.Max(f => f.CachedChunks), Floodwall.Capacity),
            ["peakGeometryBuffers"] = new(frames.Max(f => f.GeometryBuffers), Floodwall.Capacity * 3),
            ["peakGeometryBytes"] = new(frames.Max(f => f.GeometryBytes), MiB),
            ["peakStagingBytes"] = new(frames.Max(f => f.StagingBytes), MiB),
            ["totalUploadBytes"] = new(frames.Sum(f => (long)f.UploadBytes), (extended ? 128 : 12) * MiB),
            ["peakFrameUploadBytes"] = new(frames.Max(f => f.UploadBytes), MiB),
            ["peakEditUploadBytes"] = new(edits.Max(f => f.UploadBytes), 64 * KiB),
            ["peakSteadyUploadBytes"] = new(frames.Where(f => f.Phase == "steady").Max(f => f.UploadBytes), 0)
        };
        // Shared CI can enforce the byte and residency limits even when the scheduler is busy.
        var timingBudgets = new Dictionary<string, Budget>
        {
            ["p95LoadMs"] = new(Percentile(loads, 95), 10),
            ["worstLoadMs"] = new(loads[^1], 100),
            ["p95FrameMs"] = new(Percentile(times, 95), 100),
            ["worstFrameMs"] = new(times[^1], 500)
        };
        bool resourcesPassed = budgets.Values.All(b => b.Passed);
        bool timingPassed = timingBudgets.Values.All(b => b.Passed);
        bool passed = resourcesPassed && (!strict || timingPassed);
        Write(new
        {
            schema = Schema, passed, mode = extended ? "long" : "smoke", strict, resourcesPassed, timingPassed,
            environment = new
            {
                host.Driver, os = RuntimeInformation.OSDescription, runtime = RuntimeInformation.FrameworkDescription,
                processors = Environment.ProcessorCount, llvmpipeThreads = Environment.GetEnvironmentVariable("LP_NUM_THREADS")
            },
            render = new
            {
                host.Quality, host.Width, host.Height, host.ShadowSize, host.LitSamples,
                fixedTextureBytes = (host.Width * host.Height * 2 + host.ShadowSize * host.ShadowSize + 1) * 4
            },
            warmup = new { frames = warmup.Count, firstFrameMs = warmup[0].FrameMs },
            route,
            measured = new
            {
                frames = frames.Count, managedAllocatedBytes, peakDrawCalls = frames.Max(f => f.DrawCalls),
                editUploadBytes = edits.Sum(f => (long)f.UploadBytes),
                medianLoadMs = Percentile(loads, 50), medianFrameMs = Percentile(times, 50),
                worstWaitMs = frames.Max(f => f.WaitMs), worstFrame = frames.MaxBy(f => f.FrameMs)
            },
            budgets, timingBudgets
        });
        return passed ? 0 : 1;
    }

    private static double Percentile(double[] ordered, int rank) =>
        ordered[(ordered.Length * rank + 99) / 100 - 1];

    private static void Write(object report) =>
        Console.WriteLine(JsonSerializer.Serialize(report, JsonSerializerOptions.Web));
}
