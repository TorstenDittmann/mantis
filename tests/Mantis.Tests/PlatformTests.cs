using System.Diagnostics;
using System.Globalization;
using Mantis.Graphics;
using Mantis.Platform;
using Xunit;
using Monitor = Mantis.Platform.Monitor;

namespace Mantis.Tests;

public class PlatformTests
{
    private static Monitor Screen(params DisplayMode[] modes) =>
        new("DP-1", "Test", 0, 0, 2560, 1440, 1, true, modes[0], Monitors.Sorted(modes));

    [Fact]
    public void ModesSortLargestFirstAndTheClosestPrefersSizeThenRate()
    {
        var monitor = Screen(new(2560, 1440, 144), new(1920, 1080, 60), new(1920, 1080, 144), new(1280, 720, 60), new(1920, 1080, 60));
        Assert.Equal([new(2560, 1440, 144), new(1920, 1080, 144), new(1920, 1080, 60), new(1280, 720, 60)], monitor.Modes);
        Assert.Equal(new DisplayMode(1920, 1080, 60), monitor.ClosestMode(1920, 1080, 59.94));
        Assert.Equal(new DisplayMode(1920, 1080, 144), monitor.ClosestMode(1920, 1080));
        Assert.Equal(new DisplayMode(1280, 720, 60), monitor.ClosestMode(1366, 768));
        var culture = CultureInfo.CurrentCulture;
        try
        {
            // The same text on a system that writes 59,94.
            CultureInfo.CurrentCulture = new("") { NumberFormat = { NumberDecimalSeparator = "," } };
            Assert.Equal("1920x1080@59.94Hz", new DisplayMode(1920, 1080, 59.94).ToString());
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }

    [Fact]
    public void RumbleReachesAVirtualPadClampsAndStopsAfterItsDuration()
    {
        var pad = Gamepads.AttachVirtual("Rumble test");
        try
        {
            Assert.False(Gamepads.Rumble(pad.Id, 1, 1, TimeSpan.FromSeconds(1))); // Not initialized.
            Gamepads.Init();
            Assert.True(Gamepads.CanRumble(pad.Id));
            Assert.True(Gamepads.Rumble(pad.Id, 2, -1, TimeSpan.FromMilliseconds(30)));
            Assert.Equal((1f, 0f), pad.Rumble);
            Assert.True(Gamepads.Rumble(pad.Id, .25f, .75f, TimeSpan.FromSeconds(10)));
            Assert.Equal(.25, pad.Rumble.Strong, 3);
            Assert.Equal(.75, pad.Rumble.Weak, 3);
            Assert.True(Gamepads.Rumble(pad.Id, 1, 1, TimeSpan.FromMilliseconds(20)));
            Thread.Sleep(60);
            EventQueue.Pump();
            Assert.Equal((0f, 0f), pad.Rumble);
            Assert.True(Gamepads.Rumble(pad.Id, 1, 1, TimeSpan.Zero));
            Assert.Equal((0f, 0f), pad.Rumble);
            Assert.False(Gamepads.Rumble(uint.MaxValue, 1, 1, TimeSpan.FromSeconds(1)));
        }
        finally
        {
            pad.Detach();
            Gamepads.Quit();
            EventQueue.Clear();
        }
    }

    [Fact]
    public void FrameLimiterSpacesFramesWithoutDriftAndRestartsAfterALateFrame()
    {
        var limiter = new FrameLimiter();
        Assert.Equal(TimeSpan.Zero, limiter.Delay(1000));
        limiter.MaxFrameRate = 100;
        long tick = Stopwatch.Frequency / 100, start = 10 * Stopwatch.Frequency;
        Assert.Equal(TimeSpan.Zero, limiter.Delay(start));
        // A frame that took a quarter of its budget waits for the rest.
        Assert.Equal(7.5, limiter.Delay(start + tick / 4).TotalMilliseconds, 3);
        // The schedule stays on whole intervals from the first frame.
        Assert.Equal(1, limiter.Delay(start + tick * 2 - tick / 10).TotalMilliseconds, 3);
        // More than a whole interval late: no wait and a new schedule.
        Assert.Equal(TimeSpan.Zero, limiter.Delay(start + tick * 10));
        Assert.Equal(5, limiter.Delay(start + tick * 10 + tick / 2).TotalMilliseconds, 3);
        Assert.Throws<ArgumentOutOfRangeException>(() => limiter.MaxFrameRate = -1);
    }

    [Fact]
    public void WindowOptionsRejectADisplayModeOutsideExclusiveFullscreen()
    {
        var options = new WindowOptions { DisplayMode = new DisplayMode(1280, 720, 60) };
        Assert.Throws<ArgumentException>(() => Window.Open("Rejected", 320, 200, options));
    }
}
