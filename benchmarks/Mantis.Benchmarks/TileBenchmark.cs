using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
namespace Mantis.Benchmarks;

public static class TileBenchmark
{
    public static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        int actors = 100;
        bool full = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--full")
                full = true;
            else if (args[i] == "--actors" && i + 1 < args.Length && args[i + 1] is "100" or "1000")
                actors = int.Parse(args[++i]);
            else
            {
                error.WriteLine("Usage: Mantis.Benchmarks [--actors 100|1000] [--full]");
                return 2;
            }
        }

        var world = new TileWorld(actors);
        var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

        // One minute checked separately against reference values from an unchunked grid.
        uint eventHash = 2166136261;
        for (int i = 0; i < 60 * TileWorld.TicksPerSecond; i++)
        {
            world.Step();
            if (world.Events.Length != 1)
                throw new InvalidOperationException($"Expected one collision count at tick {world.Tick}.");
            eventHash = unchecked((eventHash ^ (uint)world.Events[0]) * 16777619);
        }
        var expected = actors == 100
            ? (new TileState(84_084, 1295894716), 2634315999u)
            : (new TileState(813_723, 1952219642), 1533810486u);
        bool passed = world.Tick == 3600 && (world.State, eventHash) == expected;
        var correctness = new { passed, world.Tick, world.State, eventHash };
        if (!passed)
        {
            output.WriteLine(JsonSerializer.Serialize(new { correctness }, json));
            return 1;
        }

        double trialSeconds = full ? 60 : 0.1;
        var histogram = new int[100_001];
        var warmup = Measure(full ? 10 : 0.1);
        var trials = Enumerable.Range(0, full ? 5 : 3).Select(_ => Measure(trialSeconds)).ToArray();
        double Median(Func<Trial, double> metric) => trials.Select(metric).Order().ElementAt(trials.Length / 2);
        var median = new
        {
            elapsedSeconds = Median(t => t.ElapsedSeconds),
            ticksPerSecond = Median(t => t.TicksPerSecond),
            bytesPerTick = Median(t => t.BytesPerTick),
            p95Microseconds = Median(t => t.P95Microseconds),
            p99Microseconds = Median(t => t.P99Microseconds),
            gcPauseMilliseconds = Median(t => t.GcPauseMilliseconds)
        };
        var build = Assembly.GetExecutingAssembly();
        output.WriteLine(JsonSerializer.Serialize(new
        {
            workload = "tile-collisions",
            actors,
            TileWorld.Seed,
            TileWorld.StaticObjects,
            TileWorld.Size,
            TileWorld.ChunkSize,
            full,
            trialSeconds,
            RuntimeInformation.FrameworkDescription,
            processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            configuration = build.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
            version = build.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            correctness,
            warmup,
            trials,
            median,
            meetsThroughputTarget = actors == 100 ? median.ticksPerSecond >= 6000 : (bool?)null,
            peakWorkingSetBytes = Process.GetCurrentProcess().PeakWorkingSet64
        }, json));
        return 0;

        Trial Measure(double seconds)
        {
            world.Reset();
            // 10 ns bins, capped at 1 ms. One timestamp per step includes loop bookkeeping.
            Array.Clear(histogram);
            long duration = (long)(seconds * Stopwatch.Frequency);
            double binsPerCount = 100_000_000.0 / Stopwatch.Frequency;
            var pause = GC.GetTotalPauseDuration();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp(), previous = start;
            do
            {
                world.Step();
                long now = Stopwatch.GetTimestamp();
                int bin = (int)Math.Min((now - previous) * binsPerCount, histogram.Length - 1);
                histogram[bin]++;
                previous = now;
            } while (previous - start < duration);
            allocated = GC.GetAllocatedBytesForCurrentThread() - allocated;
            pause = GC.GetTotalPauseDuration() - pause;
            double elapsed = (previous - start) / (double)Stopwatch.Frequency;
            return new Trial(elapsed, world.Tick, world.Tick / elapsed, allocated, (double)allocated / world.Tick,
                Percentile(0.95), Percentile(0.99), pause.TotalMilliseconds);

            double Percentile(double fraction)
            {
                double remaining = fraction * world.Tick;
                for (int bin = 0; bin < histogram.Length; bin++)
                    if ((remaining -= histogram[bin]) <= 0)
                        return bin / 100.0;
                throw new InvalidOperationException("Tick count differs from histogram.");
            }
        }
    }

    private sealed record Trial(double ElapsedSeconds, int Ticks, double TicksPerSecond,
        long ThreadAllocatedBytes, double BytesPerTick, double P95Microseconds, double P99Microseconds,
        double GcPauseMilliseconds);
}
