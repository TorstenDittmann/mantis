using System.Text.Json;
using Mantis.LockedGate;

namespace Mantis.Cli;

internal static class Inspector
{
    public static int Inspect(RunResult trace, string id, int tick, TextWriter output)
    {
        if (tick > trace.Tick)
            throw new ArgumentException($"Trace ends at tick {trace.Tick}.");
        var frames = trace.Frames!;
        var frame = frames[tick];
        var state = frame.State;
        object fields = id switch
        {
            "player" => new { state.X, state.Y, hasKey = state.Key == KeyStatus.Held },
            "gate" => new { phase = state.Gate, state.OpensAt, passable = state.Gate == GatePhase.Open },
            "key" => new { status = state.Key, visible = state.Key == KeyStatus.OnFloor },
            "exit" => new { state.Completed },
            "wall" => new { solid = true },
            _ => throw new ArgumentException("Expected player, gate, key, exit or wall.")
        };

        TimedEvent? lastChange = null, lastRejection = null;
        for (int i = tick; i >= 0 && (lastChange is null || lastRejection is null); --i)
        {
            var events = frames[i].Events;
            for (int j = events.Length - 1; j >= 0; --j)
            {
                var item = events[j];
                if (item.Reason is not null && (item.ObjectId == id || id == "player"))
                    lastRejection ??= new(i, item);
                if (item.Reason is null && (item.ObjectId == id || id == "player" && item.ObjectId == "key"))
                    lastChange ??= new(i, item);
            }
        }

        output.WriteLine(JsonSerializer.Serialize(new
        {
            trace.RunId,
            trace.Scenario,
            trace.Build,
            objectId = id,
            tick,
            fields,
            lastChange,
            lastRejection,
            frame.Input,
            frame.Events
        }, Command.Json));
        return 0;
    }
}
