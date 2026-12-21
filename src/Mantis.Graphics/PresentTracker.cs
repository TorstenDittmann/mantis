using System.Diagnostics;

namespace Mantis.Graphics;

/// <summary>
/// Follows whether a window had an image to present. A minimized, covered or busy window yields none. After the
/// first frame without one, the host stops drawing the world and only asks the surface again, at most every
/// <see cref="FirstRetryMs"/> at first and backing off to <see cref="MaxRetryMs"/>. The first frame that presents
/// again ends the loss. Its interval spans the loss, so it is not a sample for dynamic resolution or multisampling.
/// Timestamps are <see cref="Stopwatch.GetTimestamp"/> values.
/// </summary>
internal sealed class PresentTracker
{
    /// <summary>The first wait between probes of a lost surface. Each probe that still finds no image doubles it.</summary>
    public const double FirstRetryMs = 16;
    /// <summary>
    /// The longest wait between probes, which bounds how long a restored window waits for its first frame. It stays
    /// under eight 60 Hz ticks, so a game loop that catches up at most eight ticks per frame drops none while hidden.
    /// </summary>
    public const double MaxRetryMs = 100;

    private long _lastMiss;
    private double _retryMs;

    /// <summary>True from a frame without an image until a frame presents again.</summary>
    public bool Lost { get; private set; }
    /// <summary>Frames shown in the window.</summary>
    public long Presented { get; private set; }
    /// <summary>Frames, drawn or probed, that found no image.</summary>
    public long Missed { get; private set; }
    /// <summary>Frames whose world was neither encoded nor submitted because the surface had no image.</summary>
    public long Skipped { get; private set; }
    /// <summary>Times the window got an image back after a loss.</summary>
    public long Restores { get; private set; }
    /// <summary>Milliseconds from the last probe without an image to the frame that presented again, for the last restore.</summary>
    public double? LastRestoreMs { get; private set; }
    /// <summary>The longest of those.</summary>
    public double MaxRestoreMs { get; private set; }

    /// <summary>
    /// A frame reached the window at <paramref name="now"/>. Returns false when it ends a loss, so the interval since
    /// the previous presented frame includes time without frames.
    /// </summary>
    public bool Present(long now)
    {
        Presented++;
        if (!Lost) return true;
        Lost = false;
        Restores++;
        double restore = Stopwatch.GetElapsedTime(_lastMiss, now).TotalMilliseconds;
        LastRestoreMs = restore;
        MaxRestoreMs = Math.Max(MaxRestoreMs, restore);
        _retryMs = 0;
        return false;
    }

    /// <summary>A frame or a probe at <paramref name="now"/> found no image. <paramref name="skipped"/> when the world was not drawn.</summary>
    public void Miss(long now, bool skipped)
    {
        Missed++;
        if (skipped) Skipped++;
        _retryMs = Lost ? Math.Min(_retryMs * 2, MaxRetryMs) : FirstRetryMs;
        Lost = true;
        _lastMiss = now;
    }

    /// <summary>How long to wait at <paramref name="now"/> before asking a lost surface again. Zero while not lost.</summary>
    public TimeSpan RetryDelay(long now)
    {
        if (!Lost) return TimeSpan.Zero;
        double left = _retryMs - Stopwatch.GetElapsedTime(_lastMiss, now).TotalMilliseconds;
        return left > 0 ? TimeSpan.FromMilliseconds(left) : TimeSpan.Zero;
    }
}
