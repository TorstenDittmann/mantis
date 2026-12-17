namespace Mantis.Core;

public readonly record struct ScheduledInput<TInput>(int Tick, TInput Input) where TInput : struct;

/// <summary>A sparse input timeline. Each entry applies once, at the specified tick.</summary>
public sealed class Replay<TInput> where TInput : struct
{
    private readonly ScheduledInput<TInput>[] _inputs;

    public Replay(ReadOnlySpan<ScheduledInput<TInput>> inputs)
    {
        int previous = 0;
        foreach (var entry in inputs)
        {
            if (entry.Tick <= previous)
                throw new ArgumentException($"Tick {entry.Tick} must be greater than {previous}.", nameof(inputs));

            previous = entry.Tick;
        }

        _inputs = inputs.ToArray();
    }

    public ReadOnlySpan<ScheduledInput<TInput>> Inputs => _inputs;
    public int LastTick => _inputs.Length == 0 ? 0 : _inputs[^1].Tick;

    /// <summary>
    /// Rewind, then simulate through the inclusive target tick or completion.
    /// The observer sees the initial state and every tick, including idle ticks.
    /// </summary>
    public void Play<TState, TEvent>(Simulation<TInput, TState, TEvent> world, int until,
        Action<Simulation<TInput, TState, TEvent>, TInput>? observe = null,
        Predicate<TEvent>? stopOn = null)
        where TState : struct
        where TEvent : struct
    {
        ArgumentOutOfRangeException.ThrowIfNegative(until);
        world.Reset();
        observe?.Invoke(world, default);
        int next = 0;
        while (world.Tick < until && !world.IsComplete)
        {
            TInput input = next < _inputs.Length && _inputs[next].Tick == world.Tick + 1
                ? _inputs[next++].Input
                : default;
            world.Step(input);
            observe?.Invoke(world, input);
            if (stopOn is not null)
                foreach (var item in world.Events)
                    if (stopOn(item))
                        return;
        }
    }
}
