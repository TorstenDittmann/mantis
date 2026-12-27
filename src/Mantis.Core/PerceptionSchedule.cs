namespace Mantis.Core;

/// <summary>
/// Distribute one ray per guard across fixed ticks. The longest-waiting guard comes first,
/// initially by ID. Keep the roster fixed while using a checkpoint.
/// </summary>
public sealed class SightBudget
{
    private readonly int[] _ids;
    private int _next;
    private int? _tick;
    private int _used;

    public SightBudget(IEnumerable<int> agents, int raysPerTick)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(raysPerTick);
        _ids = [.. agents.Distinct().Order()];
        RaysPerTick = raysPerTick;
    }

    public int RaysPerTick { get; }

    /// <summary>Fill the next part of this tick's allowance. Each agent gets at most one turn per tick.</summary>
    public int Take(int tick, Span<int> agents)
    {
        if (tick < _tick) throw new ArgumentOutOfRangeException(nameof(tick));
        if (_tick != tick) (_tick, _used) = (tick, 0);
        int count = Math.Min(agents.Length, Math.Min(RaysPerTick, _ids.Length) - _used);
        for (int i = 0; i < count; i++)
        {
            agents[i] = _ids[_next];
            if (++_next == _ids.Length) _next = 0;
        }
        _used += count;
        return count;
    }

    public readonly record struct Cursor(int Next, int? Tick, int Used);
    public Cursor Save() => new(_next, _tick, _used);
    public void Restore(Cursor state)
    {
        if ((uint)state.Next >= Math.Max(1, _ids.Length) || (uint)state.Used > Math.Min(_ids.Length, RaysPerTick))
            throw new ArgumentOutOfRangeException(nameof(state));
        (_next, _tick, _used) = (state.Next, state.Tick, state.Used);
    }
}

/// <summary>A hearing result fixed at emission, including the apparent source and route through doors.</summary>
public readonly record struct HearingEvent(int Listener, Noise Noise, Hearing Hearing);

public static partial class Perception
{
    /// <summary>
    /// Queue an audible observation from either Listen overload. Delay uses the traveled distance at 60 Hz.
    /// Supply a unique event ID for this delivery. Drain the queue on the receiving simulation tick.
    /// </summary>
    public static bool SendNoise(TickQueue<HearingEvent> queue, long id, int listener, Noise noise,
        Hearing hearing, float metersPerSecond = 343)
    {
        ArgumentNullException.ThrowIfNull(queue);
        if (!(metersPerSecond > 0) || !float.IsFinite(metersPerSecond))
            throw new ArgumentOutOfRangeException(nameof(metersPerSecond));
        if (!hearing.Heard) return false;
        if (!(hearing.Distance >= 0) || !float.IsFinite(hearing.Distance)) throw new ArgumentOutOfRangeException(nameof(hearing));
        long due = checked(noise.Tick + (long)Math.Ceiling(60d * hearing.Distance / metersPerSecond));
        queue.Schedule(new(id, due, new(listener, noise, hearing)));
        return true;
    }
}
