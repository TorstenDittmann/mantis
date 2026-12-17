using System.Text.Json;
using Mantis.Core;

namespace Mantis.LockedGate;

/// <summary>Validate every recorded tick before seeking to a stored run in a visual host.</summary>
public static class GateTrace
{
    private static readonly Dictionary<string, GateInput> Inputs = Enum.GetValues<GateInput>()
        .ToDictionary(Name, value => value);

    private static string Name<T>(T value) where T : struct, Enum =>
        JsonNamingPolicy.KebabCaseLower.ConvertName(value.ToString());

    // Check every frame before showing the requested tick. A seek or a slow
    // display can skip rendering frames, including those containing events.
    public static GateSession Verify(string json, int delay, out int lastTick)
    {
        using var data = JsonDocument.Parse(json);
        var root = data.RootElement;
        var frames = root.GetProperty("frames");
        lastTick = root.GetProperty("tick").GetInt32();
        if (root.GetProperty("scenario").GetString() != "locked-gate" ||
            root.GetProperty("ticksPerSecond").GetInt32() != GateGame.TicksPerSecond ||
            lastTick is < 0 or > 36_000 || frames.GetArrayLength() != lastTick + 1)
            throw new InvalidDataException("The trace is incompatible with this game.");

        var commands = new List<ScheduledInput<GateInput>>();
        var session = new GateSession(delay == 0 ? root.GetProperty("delay").GetInt32() : delay);
        var game = session.Game;
        int tick = 0;
        foreach (var frame in frames.EnumerateArray())
        {
            if (frame.GetProperty("tick").GetInt32() != tick ||
                !Inputs.TryGetValue(frame.GetProperty("input").GetString()!, out var input) ||
                (tick == 0 && input != GateInput.None))
                throw new InvalidDataException($"Invalid input or missing frame at tick {tick}.");

            if (input != GateInput.None)
                commands.Add(new(tick, input));

            if (tick > 0 && !game.Step(input))
                throw new InvalidDataException($"Trace continued after completion at tick {game.Tick}.");
            if (!Matches(game.State, frame.GetProperty("state")))
                throw new InvalidDataException($"State mismatch at tick {tick}. Check the game build and replay.");
            if (!Matches(game.Events, frame.GetProperty("events")))
                throw new InvalidDataException($"Event mismatch at tick {tick}. Check the game build and replay.");
            tick++;
        }
        session.SetReplay(commands.ToArray());
        return session;
    }

    private static bool Matches(GateState state, JsonElement expected)
    {
        var opensAt = expected.GetProperty("opensAt");
        return expected.GetProperty("x").GetInt32() == state.X &&
            expected.GetProperty("y").GetInt32() == state.Y &&
            expected.GetProperty("key").ValueEquals(Name(state.Key)) &&
            expected.GetProperty("gate").ValueEquals(Name(state.Gate)) &&
            (opensAt.ValueKind == JsonValueKind.Null ? null : (int?)opensAt.GetInt32()) == state.OpensAt &&
            expected.GetProperty("completed").GetBoolean() == state.Completed;
    }

    private static bool Matches(ReadOnlySpan<GateEvent> events, JsonElement expected)
    {
        if (events.Length != expected.GetArrayLength())
            return false;

        for (int i = 0; i < events.Length; i++)
        {
            var item = expected[i];
            if (!item.GetProperty("kind").ValueEquals(events[i].Kind) ||
                !item.GetProperty("objectId").ValueEquals(events[i].ObjectId) ||
                item.GetProperty("reason").GetString() != events[i].Reason)
                return false;
        }
        return true;
    }
}
