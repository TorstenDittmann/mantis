namespace Mantis.Core;

/// <summary>
/// A fixed-step world. Tick zero is the initial state. Each call to Step advances one
/// 60 Hz tick without consulting a clock, so each host can choose its own pacing.
/// </summary>
public abstract class Simulation<TInput, TState, TEvent>
    where TInput : struct
    where TState : struct
    where TEvent : struct
{
    public const int TicksPerSecond = 60;
    private readonly TEvent[] _events;
    private int _count;

    protected Simulation(int eventCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(eventCapacity);
        _events = new TEvent[eventCapacity];
    }

    public int Tick { get; private set; }
    public abstract TState State { get; }
    public abstract bool IsComplete { get; }

    /// <summary>Ordered events from the last step. Copy before the next Step or Reset to retain them.</summary>
    public ReadOnlySpan<TEvent> Events => _events.AsSpan(0, _count);

    public void Reset()
    {
        Tick = 0;
        _count = 0;
        OnReset();
    }

    /// <summary>Advance with one input (default means idle). Returns false if already complete.</summary>
    public bool Step(TInput input = default)
    {
        _count = 0;
        if (IsComplete)
            return false;

        Tick = checked(Tick + 1);
        OnTick(input);
        return true;
    }

    protected void Emit(TEvent item)
    {
        if (_count == _events.Length)
            throw new InvalidOperationException($"Tick {Tick} exceeded the event capacity of {_events.Length}.");

        _events[_count++] = item;
    }

    protected abstract void OnReset();
    protected abstract void OnTick(TInput input);
}
