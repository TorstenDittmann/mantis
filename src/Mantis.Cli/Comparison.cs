using Mantis.LockedGate;

namespace Mantis.Cli;

internal sealed record Difference(int Tick, string ObjectId, string Field, object? Expected, object? Actual);

internal static class Comparison
{
    // Compare observed behavior, not metadata. A changed delay is first visible
    // when the game actually schedules an opening.
    public static Difference? FirstDifference(Frame[] expected, Frame[] actual)
    {
        int length = Math.Min(expected.Length, actual.Length);
        for (int i = 0; i < length; i++)
        {
            var a = expected[i];
            var b = actual[i];
            if (a.Input != b.Input)
                return new(i, "player", "input", a.Input, b.Input);
            if (a.State != b.State)
                return StateDifference(i, a.State, b.State);

            for (int j = 0; j < Math.Max(a.Events.Length, b.Events.Length); j++)
            {
                GateEvent? left = j < a.Events.Length ? a.Events[j] : null;
                GateEvent? right = j < b.Events.Length ? b.Events[j] : null;
                if (left != right)
                    return new(i, left?.ObjectId ?? right!.Value.ObjectId, $"events[{j}]", left, right);
            }
        }

        return expected.Length == actual.Length ? null
            : new(length, "world", "lastTick", expected.Length - 1, actual.Length - 1);
    }

    private static Difference StateDifference(int tick, GateState a, GateState b)
    {
        if (a.X != b.X) return new(tick, "player", "x", a.X, b.X);
        if (a.Y != b.Y) return new(tick, "player", "y", a.Y, b.Y);
        if (a.Key != b.Key) return new(tick, "key", "status", a.Key, b.Key);
        if (a.Gate != b.Gate) return new(tick, "gate", "phase", a.Gate, b.Gate);
        if (a.OpensAt != b.OpensAt) return new(tick, "gate", "opensAt", a.OpensAt, b.OpensAt);
        return new(tick, "exit", "completed", a.Completed, b.Completed);
    }
}
