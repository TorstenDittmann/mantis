using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Graphics;
using Xunit;

namespace Mantis.Tests;

public sealed class FrameTraceTests
{
    private static long Ticks(double ms) => (long)(ms * Stopwatch.Frequency / 1000);

    // A trace on a clock the test moves. Each frame lists its phases in order.
    private sealed class Run
    {
        public readonly FrameTrace Trace = new(Ticks(1000));
        private long _now = Ticks(1000);

        public void Frame(double compileMs = 0, FrameTrace.Result result = FrameTrace.Result.Presented, params (FramePhase Phase, double Ms)[] phases)
        {
            foreach (var (phase, ms) in phases)
            {
                Trace.Enter(phase, _now);
                _now += Ticks(ms);
            }
            Trace.End(new() { Result = result, CompileMs = compileMs, Compiled = compileMs > 0 ? 1 : 0, Scale = 1 }, _now);
        }

        public void Typical(int count)
        {
            for (int i = 0; i < count; i++)
                Frame(phases: [(FramePhase.Simulation, 1), (FramePhase.Record, 2), (FramePhase.Acquire, 5), (FramePhase.Finish, .33)]);
        }

        public JsonObject Json(bool frames = true) => Object(json =>
        {
            Trace.WriteSummary(json);
            Trace.WriteSlowest(json, frames);
            Trace.WriteRecent(json);
        });
    }

    private static JsonObject Object(Action<Utf8JsonWriter> write)
    {
        var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }
        return JsonNode.Parse(Encoding.UTF8.GetString(buffer.ToArray()))!.AsObject();
    }

    [Fact]
    public void RecentFramesKeepStageAndPhaseNamesAndGroupTheFogSlots()
    {
        var run = new Run();
        var phases = Enum.GetValues<FramePhase>();
        run.Frame(phases: [.. phases.Select(p => (p, 1d))]);
        var ticks = Enumerable.Repeat(1000UL, Mantis.Gpu.Api.GPUTimingSlotCount).ToArray();
        run.Trace.Gpu(0, ticks, 1000);
        var frame = run.Json()["recentFrames"]![0]!;
        foreach (var phase in phases)
        {
            string key = JsonNamingPolicy.CamelCase.ConvertName(phase.ToString());
            Assert.Equal(1d, frame["phaseMs"]![key]!.GetValue<double>(), 3);
        }
        var stages = frame["gpuStageMs"]!.AsObject();
        Assert.Equal(ticks.Length - 2, stages.Count);
        for (int i = 0; i < ticks.Length; i++)
        {
            if (i is FrameTrace.FogMarch or FrameTrace.FogResolve) continue;
            string key = JsonNamingPolicy.CamelCase.ConvertName(((Mantis.Rendering.FrameStage)i).ToString());
            Assert.Equal(i == (int)Mantis.Rendering.FrameStage.Atmosphere ? 3d : 1d, stages[key]!.GetValue<double>());
        }
        Assert.Equal(1d, frame["fogGpuMs"]!["march"]!.GetValue<double>());
        Assert.Equal(1d, frame["fogGpuMs"]!["resolve"]!.GetValue<double>());
    }

    [Fact]
    public void AStallKeepsItsCauseAndNeighborsAfterThousandsOfLaterFrames()
    {
        var run = new Run();
        run.Typical(100);
        run.Frame(phases: [(FramePhase.Simulation, 1400), (FramePhase.Record, 2), (FramePhase.Acquire, .1)]);
        run.Typical(5000);
        var json = run.Json();
        var worst = json["slowest"]![0]!;
        Assert.Equal(100, (int)worst["frame"]!);
        Assert.Equal(1402.1, (double)worst["ms"]!, 1);
        Assert.Equal("cpu", (string)worst["cause"]!);
        Assert.Equal("simulation", (string)worst["part"]!);
        Assert.Equal(2 * FrameTrace.Around + 1, worst["frames"]!.AsArray().Count);
        Assert.Equal(92, (int)worst["frames"]![0]!["frame"]!);
        Assert.Equal(1400, (double)worst["frames"]![8]!["phaseMs"]!["simulation"]!, 1);
        Assert.Equal(8.33, (double)json["frameMs"]!["median"]!, 0.1);
        Assert.Equal(1402.1, (double)json["frameMs"]!["worst"]!, 1);
        Assert.Equal(60, json["recentFrames"]!.AsArray().Count);
        Assert.True(json["slowest"]!.AsArray().Count <= FrameTrace.Moments);
    }

    [Theory]
    [InlineData(FramePhase.Acquire, 0, "synchronization", "acquire")]
    [InlineData(FramePhase.QueueWait, 0, "synchronization", "queueWait")]
    [InlineData(FramePhase.Scene, 0, "cpu", "scene")]
    [InlineData(FramePhase.Record, 35, "cold", "pipelineCompile")]
    [InlineData(FramePhase.Pace, 0, "pacing", "pace")]
    [InlineData(FramePhase.Host, 0, "outside", "host")]
    public void ASlowPhaseNamesTheKindOfDelay(FramePhase phase, double compileMs, string cause, string part)
    {
        var run = new Run();
        run.Typical(50);
        run.Frame(compileMs, phases: [(phase, 50)]);
        run.Typical(50);
        var worst = run.Json()["slowest"]![0]!;
        Assert.Equal((50, cause, part), ((int)worst["frame"]!, (string)worst["cause"]!, (string)worst["part"]!));
    }

    [Fact]
    public void FogDetailKeepsOtherAtmospherePassesAndCountsEachPassOnce()
    {
        var run = new Run();
        run.Typical(2);
        var ticks = new ulong[Mantis.Gpu.Api.GPUTimingSlotCount];
        Assert.DoesNotContain((Mantis.Rendering.FrameStage)FrameTrace.FogResolve, Enum.GetValues<Mantis.Rendering.FrameStage>());
        ticks[(int)Mantis.Rendering.FrameStage.Atmosphere] = 1000;
        ticks[FrameTrace.FogMarch] = 5000;
        ticks[FrameTrace.FogResolve] = 2000;
        run.Trace.Gpu(1, ticks, 1000);
        var frame = run.Json()["recentFrames"]![1]!;
        Assert.Equal(8, (double)frame["gpuMs"]!);
        Assert.Equal(8, (double)frame["gpuStageMs"]!["atmosphere"]!);
        Assert.Equal(5, (double)frame["fogGpuMs"]!["march"]!);
        Assert.Equal(2, (double)frame["fogGpuMs"]!["resolve"]!);
    }

    [Fact]
    public void AWaitBehindABusyGpuIsTheGpusAndTimesReachTheirOwnFrame()
    {
        var run = new Run();
        var ticks = new ulong[16];
        void Gpu(long frame, double ms)
        {
            ticks[1] = (ulong)(ms * 1000);
            run.Trace.Gpu(frame, ticks, 1000);
        }
        for (int i = 0; i < 40; i++)
        {
            run.Typical(1);
            // Results trail by two frames.
            if (i >= 2) Gpu(i - 2, i - 2 == 30 ? 60 : 4);
            if (i == 31) run.Frame(phases: [(FramePhase.Acquire, 60)]);
        }
        var worst = run.Json()["slowest"]![0]!;
        Assert.Equal(("gpu", "acquire"), ((string)worst["cause"]!, (string)worst["part"]!));
        var busy = worst["frames"]!.AsArray().Single(f => (int)f!["frame"]! == 30)!;
        Assert.Equal(60, (double)busy["gpuMs"]!, .01);
    }

    [Fact]
    public void TheFirstFrameAndTimeWithoutAWindowAreNotSlowFrames()
    {
        var run = new Run();
        run.Frame(phases: [(FramePhase.Host, 3000)]);
        run.Typical(20);
        run.Frame(result: FrameTrace.Result.Missed, phases: [(FramePhase.Acquire, 1000)]);
        run.Frame(result: FrameTrace.Result.Skipped, phases: [(FramePhase.Pace, 100)]);
        run.Frame(phases: [(FramePhase.Pace, 100), (FramePhase.Record, 2)]);
        run.Typical(20);
        var json = run.Json(frames: false);
        Assert.Equal((41 + 1, 1, 1), ((int)json["presented"]!, (int)json["missed"]!, (int)json["skipped"]!));
        Assert.Equal(40, (int)json["frameMs"]!["count"]!);
        Assert.InRange((double)json["frameMs"]!["worst"]!, 8, 9);
        Assert.InRange((double)json["presentIntervalMs"]!["worst"]!, 8, 9);
        Assert.All(json["slowest"]!.AsArray(), moment => Assert.Equal("none", (string)moment!["cause"]!));
        Assert.Null(json["slowest"]![0]!["frames"]);
    }

    [Fact]
    public void PosesCountFramesThatShowSomethingNew()
    {
        var run = new Run();
        foreach (var (camera, world) in new (ulong, ulong)[] { (1, 1), (2, 1), (2, 1), (2, 2), (3, 3) })
        {
            run.Trace.Pose(camera, world);
            run.Trace.Stepped(1, 1);
            run.Typical(1);
        }
        var poses = run.Json()["poses"]!;
        Assert.Equal((5, 4, 1, 2, 2), ((int)poses["frames"]!, (int)poses["unique"]!, (int)poses["repeated"]!,
            (int)poses["cameraChanges"]!, (int)poses["worldChanges"]!));
        Assert.Equal(5, (int)run.Json()["ticks"]!);
    }

    [Fact]
    public void PercentilesStayWithinOnePercent()
    {
        var histogram = new FrameTrace.Histogram();
        for (int i = 1; i <= 1000; i++) histogram.Add(i * .1);
        Assert.InRange(histogram.At(.5), 49.4, 50.6);
        Assert.InRange(histogram.At(.95), 94, 96);
        Assert.InRange(histogram.At(.99), 98, 100);
        histogram.Add(5000);
        Assert.Equal(5000, histogram.At(1), 60.0);
    }

    [Theory]
    [InlineData(3, 2, 1, 1, 1, 1)]
    [InlineData(0, 1, 0, 0, 1, 0)]
    [InlineData(1, 0, 0, 1, 0, 0)]
    public void CollectionsAreNamedOnceAndNeverNegative(int gen0, int gen1, int gen2, int young, int middle, int old) =>
        Assert.Equal((young, middle, old), FrameTrace.Collections(gen0, gen1, gen2));

    [Fact]
    public void RecordingAFrameAllocatesNothing()
    {
        var run = new Run();
        run.Typical(600);
        var trace = run.Trace;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            trace.Enter(FramePhase.Record);
            trace.Stepped(i, 1);
            trace.End(new() { Result = FrameTrace.Result.Presented });
        }
        // Copying a slow moment reuses its arrays, and at most eight moments exist.
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 64 * 1024);
    }
}
