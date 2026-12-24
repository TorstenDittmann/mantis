using System.Runtime.CompilerServices;

namespace Mantis.Core;

/// <summary>
/// A fixed-step world. Tick zero is the initial state. Each call to Step advances one
/// tick (1/60 second) without consulting a clock, so each host can choose its own pacing.
/// </summary>
public abstract class Simulation<TInput, TState, TEvent>
    where TInput : struct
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

    /// <summary>
    /// Save this simulation's tick number and ordered events. Capture the world's own
    /// state separately. Event fields containing references must be immutable.
    /// </summary>
    public TimelineCheckpoint CaptureTimeline() => new(this);

    public sealed class TimelineCheckpoint
    {
        private readonly Simulation<TInput, TState, TEvent> _source;
        private readonly TEvent[] _events;
        public int Tick { get; }

        internal TimelineCheckpoint(Simulation<TInput, TState, TEvent> source)
        {
            _source = source;
            Tick = source.Tick;
            _events = source.Events.ToArray();
        }

        /// <summary>Restore the original simulation's timeline without running game callbacks.</summary>
        public void Restore()
        {
            _source.Tick = Tick;
            _events.CopyTo(_source._events, 0);
            _source._count = _events.Length;
        }

        /// <summary>Give another instance of the same world this tick number and these events.</summary>
        public void RestoreTo(Simulation<TInput, TState, TEvent> target)
        {
            ArgumentNullException.ThrowIfNull(target);
            if (_events.Length > target._events.Length)
                throw new InvalidOperationException("The target simulation has a smaller event capacity.");
            target.Tick = Tick;
            _events.CopyTo(target._events, 0);
            target._count = _events.Length;
        }
    }

    public void Reset()
    {
        Tick = 0;
        _count = 0;
        BeforeReset();
        OnReset();
    }

    /// <summary>Advance with one input (default means idle). Returns false if already complete.</summary>
    // Once a game has run for a while, .NET inlines OnTick into its caller, and a crash report then
    // has no line that names the game. Leaving this small caller unoptimized prevents that.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    public bool Step(TInput input = default)
    {
        if (!BeginTick()) return false;
        OnTick(input);
        return true;
    }

    /// <summary>Begin an alternative typed step. Only apply its input if the tick advanced.</summary>
    protected bool BeginTick()
    {
        _count = 0;
        if (IsComplete)
            return false;

        Tick = checked(Tick + 1);
        return true;
    }

    protected void Emit(TEvent item)
    {
        if (_count == _events.Length)
            throw new InvalidOperationException($"Tick {Tick} exceeded the event capacity of {_events.Length}.");

        _events[_count++] = item;
    }

    /// <summary>Lets a base class restore what it keeps itself before the game's own reset.</summary>
    protected virtual void BeforeReset() { }
    protected abstract void OnReset();
    protected abstract void OnTick(TInput input);
}
