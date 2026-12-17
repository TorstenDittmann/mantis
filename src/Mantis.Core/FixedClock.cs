namespace Mantis.Core;

/// <summary>Convert elapsed host time to whole simulation steps without rounding a tick to milliseconds.</summary>
public sealed class FixedClock(int ticksPerSecond)
{
    private long _remainder;
    private readonly int _rate = ticksPerSecond > 0 ? ticksPerSecond : throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));

    public int Advance(TimeSpan elapsed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsed.Ticks);
        long scaled = checked(_remainder + elapsed.Ticks * _rate);
        _remainder = scaled % TimeSpan.TicksPerSecond;
        return checked((int)(scaled / TimeSpan.TicksPerSecond));
    }

    /// <summary>
    /// How far host time has moved past the last whole step, from 0 up to but excluding 1.
    /// Pass it to <c>Game.Draw</c> so a display faster than the tick rate can show motion
    /// between ticks. It never changes the simulation.
    /// </summary>
    public float Blend => (float)((double)_remainder / TimeSpan.TicksPerSecond);
}
