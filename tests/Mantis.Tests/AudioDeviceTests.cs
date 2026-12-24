using Mantis.Platform;
using Xunit;

namespace Mantis.Tests;

/// <summary>What <see cref="AudioDevice"/> does when the device it plays on goes away.</summary>
public class AudioDeviceTests
{
    [Fact]
    public void SoundMovesToTheNextDeviceAndMixesOnInSilenceUntilThereIsOne()
    {
        var clock = new SteppedClock();
        var opened = new List<Output>();
        int tries = 0, blocks = 0, refuse = 0;
        using var device = new AudioDevice(8000, 2, _ => Interlocked.Increment(ref blocks), (mixer, lost) =>
        {
            tries++;
            if (Volatile.Read(ref refuse) > 0)
            {
                Interlocked.Decrement(ref refuse);
                return null;
            }
            var output = new Output(mixer, lost);
            opened.Add(output);
            return (output, "test " + opened.Count);
        }, clock);
        Assert.True(device.Start());
        opened[0].Play();
        Assert.Equal((1, "test 1", 0), (blocks, device.Driver, device.Reopened));

        // Another device is there at once.
        opened[0].Fail();
        Await(() => device.Reopened == 1);
        Assert.Equal(("test 2", 1, true), (device.Driver, blocks, opened[0].Disposed));
        opened[1].Play();
        Assert.Equal(2, blocks);

        // Nothing is there for three tries. The mixer goes on for .25 s and .5 s and 1 s, 64 ms a block.
        refuse = 3;
        clock.Advance(TimeSpan.FromSeconds(60));
        (tries, blocks) = (0, 0);
        opened[1].Fail();
        Await(() => device.Reopened == 2);
        Assert.Equal(("test 3", 4), (device.Driver, tries));
        Assert.InRange(blocks, 27, 31);
        Assert.Equal(2, device.Underruns); // One from each lost output.
    }

    [Fact]
    public void ADeviceThatKeepsFailingIsTriedLessAndLessOften()
    {
        var clock = new SteppedClock();
        var times = new List<double>();
        using var device = new AudioDevice(8000, 2, _ => { }, (mixer, lost) =>
        {
            times.Add(clock.Now.TotalSeconds);
            var output = new Output(mixer, lost);
            if (times.Count < 9) output.Fail();
            return (output, "test");
        }, clock);
        Assert.True(device.Start());
        Await(() => device.Reopened == 8);
        double[] pauses = [.. times.Zip(times.Skip(1), (a, b) => b - a)];
        double[] expected = [0, .25, .5, 1, 2, 4, 4, 4];
        Assert.All(pauses.Zip(expected), p => Assert.InRange(p.First, p.Second, p.Second + .07));
    }

    [Fact]
    public void DisposalEndsTheSearchForADevice()
    {
        Output? output = null;
        int blocks = 0;
        var device = new AudioDevice(8000, 2, _ => Interlocked.Increment(ref blocks),
            (mixer, lost) => output == null ? (output = new Output(mixer, lost), "test") : null);
        Assert.True(device.Start());
        output!.Fail();
        Await(() => Volatile.Read(ref blocks) > 1);
        device.Dispose();
        int after = blocks;
        Thread.Sleep(200);
        Assert.Equal(after, blocks);
        Assert.Equal(0, device.Reopened);
    }

    private static void Await(Func<bool> done) => Assert.True(SpinWait.SpinUntil(done, TimeSpan.FromSeconds(60)));

    private sealed class Output(AudioMixer mixer, Action lost) : AudioOutput(8000, 2, mixer)
    {
        public bool Disposed;
        public void Play() => Mix(new float[1024]);

        public void Fail()
        {
            Underrun();
            // From its own thread, like a real output.
            new Thread(() => lost()).Start();
        }

        public override void Dispose() => Disposed = true;
    }

    /// <summary>A clock that moves only when something sleeps on it.</summary>
    private sealed class SteppedClock : AudioClock
    {
        private long _ticks;
        public override TimeSpan Now => new(Interlocked.Read(ref _ticks));
        public override void Sleep(TimeSpan time) => Interlocked.Add(ref _ticks, time.Ticks);
        public void Advance(TimeSpan time) => Sleep(time);
    }
}
