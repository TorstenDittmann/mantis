using System.Text.Json.Nodes;
using Mantis.Benchmarks;
using Mantis.Native;
using Xunit;

namespace Mantis.Tests;

public class PeakMemoryTests
{
    [Fact]
    public void DesktopReportsTheLoadedModulesIndependently()
    {
        var modules = NativeHost.RendererModules();
        Assert.Equal(typeof(NativeHost).Module.ModuleVersionId, modules["native"]!.GetValue<Guid>());
        Assert.Equal(typeof(Graphics.GpuHost).Module.ModuleVersionId, modules["graphics"]!.GetValue<Guid>());
        Assert.Equal(typeof(Gpu.Api).Module.ModuleVersionId, modules["gpu"]!.GetValue<Guid>());
    }

    [Fact]
    public void PositivePeakIsInBytesAndSkipsFallback()
    {
        var report = new JsonObject();
        PeakMemory.Record(report, () => 6_000_000_000, () => throw new Exception("Unexpected fallback"));
        Assert.Equal(6_000_000_000, (long)report["peakWorkingSetBytes"]!);
        Assert.True(report.ContainsKey("peakWorkingSetReason"));
        Assert.Null(report["peakWorkingSetReason"]);
    }

    [Fact]
    public void MacFallbackCanSupplyBytesAfterZeroOrUnsupportedSampler()
    {
        var report = new JsonObject();
        PeakMemory.Record(report, () => 0, () => 2048);
        Assert.Equal(2048, (long)report["peakWorkingSetBytes"]!);
        PeakMemory.Record(report, () => throw new PlatformNotSupportedException(), () => 4096);
        Assert.Equal(4096, (long)report["peakWorkingSetBytes"]!);
        Assert.Null(report["peakWorkingSetReason"]);
    }

    [Fact]
    public void UnavailablePeakIsExplicitlyNullWithReason()
    {
        Check(() => 0, null);
        Check(() => -1, () => 0);
        Check(() => throw new UnauthorizedAccessException(), () => throw new EntryPointNotFoundException());

        static void Check(Func<long> sample, Func<long>? fallback)
        {
            var report = new JsonObject();
            PeakMemory.Record(report, sample, fallback);
            Assert.True(report.ContainsKey("peakWorkingSetBytes"));
            Assert.Null(report["peakWorkingSetBytes"]);
            Assert.False(string.IsNullOrWhiteSpace((string?)report["peakWorkingSetReason"]));
        }
    }

    [Fact]
    public void TileReportIncludesSourceAndPeakMetadata()
    {
        using var output = new StringWriter();
        Assert.Equal(0, TileBenchmark.Execute([], output, TextWriter.Null));
        var report = JsonNode.Parse(output.ToString())!.AsObject();
        Assert.True(report.ContainsKey("sourceRevision"));
        if (report["version"] is { } version && version.ToString().Contains('+'))
        {
            var suffix = version.ToString().Split(['+', '.'])[^1];
            if (suffix.Length is 40 or 64 && suffix.All(char.IsAsciiHexDigit))
                Assert.Equal(suffix, (string?)report["sourceRevision"]);
        }
        Assert.True(report.ContainsKey("peakWorkingSetBytes"));
        Assert.True(report.ContainsKey("peakWorkingSetReason"));
        if (report["peakWorkingSetBytes"] is { } peak)
        {
            Assert.True((long)peak > 0);
            Assert.Null(report["peakWorkingSetReason"]);
        }
        else Assert.False(string.IsNullOrWhiteSpace((string?)report["peakWorkingSetReason"]));
    }
}
