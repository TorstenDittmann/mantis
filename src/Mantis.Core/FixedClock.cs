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
}
