namespace Mantis.Core;

/// <summary>
/// A one-shot or repeating countdown for gameplay. Keep it in a field and advance it in the tick.
/// Copy the value for a checkpoint, replace it to restart, or assign <c>default</c> to cancel.
/// </summary>
public record struct TickTimer
{
    /// <param name="delay">Whole ticks until the first expiration, at least one.</param>
    /// <param name="period">Ticks between later expirations, or zero for a one-shot.</param>
    public TickTimer(int delay, int period = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(period);
        Remaining = delay;
        Period = period;
    }

    /// <summary>Whole ticks until the next expiration, or zero while inactive.</summary>
    public int Remaining { get; private set; }
    public int Period { get; }
    public readonly bool Active => Remaining > 0;

    /// <summary>
    /// Return how many times the timer expired in this step. Pass <see cref="GameClock.Ticks"/> to follow
    /// hit stops and changes of speed. A long step keeps the remainder of the last period.
    /// </summary>
    public int Advance(int ticks = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ticks);
        if (!Active) return 0;
        if (ticks < Remaining)
        {
            Remaining -= ticks;
            return 0;
        }
        int past = ticks - Remaining;
        if (Period == 0)
        {
            Remaining = 0;
            return 1;
        }
        Remaining = Period - past % Period;
        return 1 + past / Period;
    }
}
