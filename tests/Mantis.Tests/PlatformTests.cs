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
    public void FrameLimiterHoldsAHighRate()
    {
        // Windows wakes a sleeping thread every 15.6 ms unless a program asks for more, which is 64 frames a second.
        var limiter = new FrameLimiter { MaxFrameRate = 120 };
        var frames = new List<double>();
        limiter.Wait();
        for (int i = 0; i < 41; i++)
        {
            long start = Stopwatch.GetTimestamp();
            limiter.Wait();
            frames.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
        // Coarse ticks give frames of about 15.6 ms and 1 ms in turn, and never one near 8.3 ms. A busy computer holds up
        // some frames and shortens the ones after them, so a few on time are enough.
        Assert.True(frames.Count(frame => frame is > 6 and < 11) >= 3, string.Join(' ', frames.Select(frame => frame.ToString("0.0"))));
    }

    [Fact]
    public void NewPadsAreFoundOffTheGameThread()
    {
        var backend = new SlowPads();
        Gamepads.Init(backend);
        try
        {
            // The pads that are there already come before the first frame.
            Assert.Single(Gamepads.Connected());
            Assert.Equal(Environment.CurrentManagedThreadId, backend.Scans[0]);
            backend.Gate.Reset();
            Assert.True(SpinWait.SpinUntil(() =>
            {
                EventQueue.Pump();
                return backend.Scans.Length == 2;
            }, TimeSpan.FromSeconds(30)));
            // The second scan is stuck, as on a slow driver, and the game goes on.
            for (int i = 0; i < 10; i++) EventQueue.Pump();
            Assert.Single(Gamepads.Connected());
            Assert.NotEqual(Environment.CurrentManagedThreadId, backend.Scans[1]);
            backend.Gate.Set();
            Assert.True(SpinWait.SpinUntil(() =>
            {
                EventQueue.Pump();
                return Gamepads.Connected().Length == 2;
            }, TimeSpan.FromSeconds(30)));
            // A scan that ends after the last frame closes what it found.
            backend.Gate.Reset();
            Assert.True(SpinWait.SpinUntil(() =>
            {
                EventQueue.Pump();
                return backend.Scans.Length == 3;
            }, TimeSpan.FromSeconds(30)));
        }
        finally { Gamepads.Quit(); }
        Assert.False(backend.Disposed);
        backend.Gate.Set();
        Assert.True(SpinWait.SpinUntil(() => backend.Disposed, TimeSpan.FromSeconds(30)));
        Assert.Equal(3, backend.Closed);
        EventQueue.Clear();
    }

    private sealed class SlowPads : PadBackend
    {
        public readonly ManualResetEventSlim Gate = new(true);
        public readonly System.Collections.Concurrent.ConcurrentQueue<int> Threads = new();
        public int Closed;
        public volatile bool Disposed;
        public int[] Scans => [.. Threads];

        public override IEnumerable<PadDevice> Scan()
        {
            Threads.Enqueue(Environment.CurrentManagedThreadId);
            Gate.Wait();
            return [new Pad(this)];
        }

        public override void Dispose() => Disposed = true;

        private sealed class Pad(SlowPads owner) : PadDevice
        {
            public override bool Read(ref PadState state) => true;
            public override void Close() => Interlocked.Increment(ref owner.Closed);
        }
    }

    [Fact]
    public void LinuxDriversOfSonyAndNintendoSendTheNorthButtonFirst()
    {
        const int First = 0x133, Second = 0x134;
        PadButton? Of(int code, ushort vendor) => Mantis.Platform.Linux.EvdevPad.ButtonOf(code, Mantis.Platform.Linux.EvdevPad.NorthFirst(vendor));
        foreach (ushort vendor in new ushort[] { 0x054c, 0x057e })
            Assert.Equal((PadButton.North, PadButton.West), (Of(First, vendor), Of(Second, vendor)));
        Assert.Equal((PadButton.West, PadButton.North), (Of(First, 0x045e), Of(Second, 0x045e)));
        Assert.Equal((PadButton.South, PadButton.East), (Of(0x130, 0x057e), Of(0x131, 0x057e)));
    }

    [Fact]
    public void WindowOptionsRejectADisplayModeOutsideExclusiveFullscreen()
    {
        var options = new WindowOptions { DisplayMode = new DisplayMode(1280, 720, 60) };
        Assert.Throws<ArgumentException>(() => Window.Open("Rejected", 320, 200, options));
    }
}
