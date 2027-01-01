using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

[assembly: InternalsVisibleTo("Mantis.Tests")]

namespace Mantis.Benchmarks;

public static class TileBenchmark
{
    private const double Target = 6000;
    private const double MaxDropPercent = 5;

    public static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        int actors = 100;
        bool full = false;
        string? baseline = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--full")
                full = true;
            else if (args[i] == "--actors" && i + 1 < args.Length && args[i + 1] is "100" or "1000")
                actors = int.Parse(args[++i]);
            else if (args[i] == "--baseline" && baseline == null && i + 1 < args.Length
                && !string.IsNullOrWhiteSpace(args[i + 1]) && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                baseline = args[++i];
            else
            {
                error.WriteLine("Usage: Mantis.Benchmarks [--actors 100|1000] [--full] [--baseline FILE]");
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

        double trialSeconds = full ? 60 : 0.1, warmupSeconds = full ? 10 : 0.1;
        int trialCount = full ? 5 : 3;
        var build = Assembly.GetExecutingAssembly();
        using var process = Process.GetCurrentProcess();
        var runner = Runner(process);
        // This subset of the report must match exactly. Builds are expected to differ.
        var report = JsonSerializer.SerializeToNode(new
        {
            workload = "tile-collisions",
            actors,
            TileWorld.Seed,
            TileWorld.StaticObjects,
            TileWorld.Size,
            TileWorld.ChunkSize,
            full,
            trialSeconds,
            warmupSeconds,
            trialCount,
            RuntimeInformation.FrameworkDescription,
            processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            configuration = build.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
            runner,
            correctness
        }, json)!.AsObject();
        double previousRate = 0;
        if (baseline != null)
        {
            try
            {
                using var file = File.OpenRead(baseline);
                using var doc = JsonDocument.Parse(file, new JsonDocumentOptions { AllowDuplicateProperties = false });
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    return Reject("invalid-baseline", "Expected a benchmark JSON object.");
                if (runner.CpuModel == null)
                    return Reject("incompatible", "Unable to identify this runner's CPU model.");
                foreach (var (name, value) in report)
                {
                    if (!root.TryGetProperty(name, out var prior) ||
                        !JsonElement.DeepEquals(prior, JsonSerializer.SerializeToElement(value)))
                        return Reject("incompatible", $"Missing or different field '{name}'.");
                }
                if (!root.TryGetProperty("trials", out var priorTrials) || priorTrials.ValueKind != JsonValueKind.Array ||
                    priorTrials.GetArrayLength() != trialCount)
                    return Reject("invalid-baseline", $"Expected {trialCount} measured trials.");
                // A pathological denominator can overflow the percentage even at normal clock speeds.
                if (!root.TryGetProperty("median", out var previous) || previous.ValueKind != JsonValueKind.Object ||
                    !previous.TryGetProperty("ticksPerSecond", out var rate) || rate.ValueKind != JsonValueKind.Number ||
                    !rate.TryGetDouble(out previousRate) || !double.IsFinite(previousRate) || previousRate <= 0 ||
                    !double.IsFinite(100 * Stopwatch.Frequency / previousRate))
                    return Reject("invalid-baseline", "Expected a positive finite median.ticksPerSecond.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or JsonException)
            {
                return Reject("invalid-baseline", "Cannot read the baseline as benchmark JSON.");
            }
        }

        var histogram = new int[100_001];
        var warmup = Measure(warmupSeconds);
        var trials = Enumerable.Range(0, trialCount).Select(_ => Measure(trialSeconds)).ToArray();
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
        var version = build.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        report["version"] = version;
        report["sourceRevision"] = BuildRevision.Parse(version);
        report["buildId"] = build.ManifestModule.ModuleVersionId;
        report["coreBuildId"] = typeof(Mantis.Core.Simulation<,,>).Module.ModuleVersionId;
        report["warmup"] = JsonSerializer.SerializeToNode(warmup, json);
        report["trials"] = JsonSerializer.SerializeToNode(trials, json);
        report["median"] = JsonSerializer.SerializeToNode(median, json);
        report["meetsThroughputTarget"] = actors == 100 ? median.ticksPerSecond >= Target : (bool?)null;
        PeakMemory.Record(report);
        var comparison = baseline == null ? null : Compare(actors, previousRate, median.ticksPerSecond);
        if (comparison != null)
            report["comparison"] = JsonSerializer.SerializeToNode(comparison, json);
        output.WriteLine(report.ToJsonString(json));
        return comparison?.Status == "failed" ? 1 : 0;

        int Reject(string status, string reason)
        {
            output.WriteLine(JsonSerializer.Serialize(new { comparison = new { status, reason } }, json));
            error.WriteLine($"Baseline rejected. {reason}");
            return 2;
        }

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

    internal sealed record Comparison(string Status, double BaselineTicksPerSecond, double ThroughputDropPercent,
        bool SlowerThanLimit, bool MissedTarget);

    internal static Comparison Compare(int actors, double baseline, double current)
    {
        bool slower = current < baseline * (1 - MaxDropPercent / 100);
        bool missed = actors == 100 && current < Target;
        return new Comparison(slower || missed ? "failed" : "passed", baseline,
            (baseline - current) / baseline * 100, slower, missed);
    }

    private sealed record Machine(string Os, string OsArchitecture, string? CpuModel, int ProcessorCount,
        string? Affinity, bool ServerGc);

    private static Machine Runner(Process process)
    {
        string? model = null, affinity = null;
        try
        {
            // Only report hardware descriptors. Never include host names, serial numbers or user paths.
            if (OperatingSystem.IsLinux())
            {
                static string? Field(string path, string key) =>
                    File.ReadLines(path).Select(line => line.Split(':', 2, StringSplitOptions.TrimEntries))
                        .FirstOrDefault(pair => pair.Length == 2 && pair[0] == key)?[1];
                model = Field("/proc/cpuinfo", "model name");
                if (model == null && Field("/proc/cpuinfo", "CPU implementer") is string maker &&
                    Field("/proc/cpuinfo", "CPU part") is string part)
                    model = $"ARM {maker} {part}";
                affinity = Field("/proc/self/status", "Cpus_allowed_list");
            }
            else if (OperatingSystem.IsWindows())
            {
                model = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString", null) as string;
                affinity = process.ProcessorAffinity.ToString("X");
            }
            else if (OperatingSystem.IsMacOS())
            {
                byte[] buffer = new byte[256];
                nuint length = (nuint)buffer.Length;
                if (SysctlByName("machdep.cpu.brand_string", buffer, ref length, 0, 0) == 0)
                    model = Encoding.UTF8.GetString(buffer, 0, (int)length).TrimEnd('\0');
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception
            or DllNotFoundException or EntryPointNotFoundException or System.Security.SecurityException)
        {
            // Timing is still useful if this runner doesn't expose comparable hardware details.
            model = null;
        }
        return new Machine(RuntimeInformation.OSDescription, RuntimeInformation.OSArchitecture.ToString(),
            string.IsNullOrWhiteSpace(model) ? null : model.Trim(), Environment.ProcessorCount, affinity, GCSettings.IsServerGC);
    }

    [DllImport("libc", EntryPoint = "sysctlbyname")]
    private static extern int SysctlByName(string name, [Out] byte[] value, ref nuint length, nint set, nuint size);

    private sealed record Trial(double ElapsedSeconds, int Ticks, double TicksPerSecond,
        long ThreadAllocatedBytes, double BytesPerTick, double P95Microseconds, double P99Microseconds,
        double GcPauseMilliseconds);
}
