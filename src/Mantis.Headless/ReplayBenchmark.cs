using System.Diagnostics;
using System.Text.Json;
using Mantis.Game;

namespace Mantis.Headless;

/// <summary>Times only the project's 60 Hz logic. Check the final state outside the measured loop.</summary>
internal static class ReplayBenchmark
{
    public static int Run(Game.Game game, TextWriter output)
    {
        var session = new GameSession(game);
        if (session.LastTick is <= 0 or > TraceData.MaxTick)
            throw new ArgumentException("Supply a non-empty reference replay of at most 36000 ticks.");
        int length = session.Seek(session.LastTick);
        if (length == 0) throw new ArgumentException("Cannot benchmark a game that starts complete.");
        var expected = session.Snapshot();
        for (int i = 0; i < 10; i++) session.Seek(length);

        const int trials = 51;
        double[] times = new double[trials];
        long bytes = 0;
        for (int i = 0; i < trials; i++)
        {
            session.Seek(0);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int t = 0; t < length; t++) session.Step();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (!System.Text.Json.Nodes.JsonNode.DeepEquals(expected, session.Snapshot()))
                throw new InvalidDataException($"Replay changed on trial {i + 1}.");
        }
        Array.Sort(times);
        double median = times[trials / 2];
        output.WriteLine(JsonSerializer.Serialize(new
        {
            scenario = game.Title, build = game.Build, seed = game.Seed, trials, ticks = length,
            medianMs = median, p95Ms = times[(int)Math.Ceiling(trials * .95) - 1], worstMs = times[^1],
            ticksPerSecond = length * 1000d / Math.Max(median, .0001),
            allocatedBytesPerTick = (double)bytes / (trials * length), verified = true
        }));
        return 0;
    }
}
