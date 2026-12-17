using System.Text.Json;

namespace Mantis.Cli;

/// <summary>Read an interval (fromTick, tick] without re-running the game.</summary>
internal static class Step
{
    public static int Execute(string[] args, TextWriter output, bool project = false)
    {
        const string usage = "Expected step --from TRACE --tick N [--by M].";
        var options = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length || args[i] is not ("--from" or "--tick" or "--by")
                || !options.TryAdd(args[i], args[i + 1]))
                throw new ArgumentException(usage);
        }

        if (!options.TryGetValue("--from", out var path) || !int.TryParse(options.GetValueOrDefault("--tick"), out int fromTick))
            throw new ArgumentException(usage);
        if (!int.TryParse(options.GetValueOrDefault("--by", "1"), out int by) || by <= 0)
            throw new ArgumentException("--by must be a positive integer.");

        int Destination(int last)
        {
            if (fromTick < 0 || fromTick > last)
                throw new ArgumentException($"--tick must be between 0 and {last}.");
            return fromTick + Math.Min(by, last - fromTick);
        }

        if (project)
        {
            var run = ProjectTrace.Read(path);
            int tick = Destination(run.Tick);
            var frame = run.Frame(tick);
            var events = Enumerable.Range(fromTick + 1, tick - fromTick)
                .SelectMany(t => run.Frame(t)["events"]!.AsArray().Select(item => new { tick = t, @event = item }));
            output.WriteLine(JsonSerializer.Serialize(new
            {
                run.RunId,
                run.Scenario,
                run.Build,
                run.Seed,
                fromTick,
                tick,
                input = frame["input"],
                state = frame["state"],
                completed = frame["completed"],
                events
            }, Command.Json));
        }
        else
        {
            var run = Command.ReadRun(path);
            int tick = Destination(run.Tick);
            var frames = run.Frames!;
            var state = frames[tick].State;
            var events = Enumerable.Range(fromTick + 1, tick - fromTick)
                .SelectMany(t => frames[t].Events.Select(item => new TimedEvent(t, item)));
            output.WriteLine(JsonSerializer.Serialize(new
            {
                run.RunId,
                run.Scenario,
                run.Build,
                fromTick,
                tick,
                state,
                state.Completed,
                events
            }, Command.Json));
        }
        return 0;
    }
}
