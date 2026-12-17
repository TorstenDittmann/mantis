using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class ReplayTests
{
    private sealed class Counter(int capacity = 1) : Simulation<int, int, int>(capacity)
    {
        private int _sum;
        public override int State => _sum;
        public override bool IsComplete => _sum >= 10;
        protected override void OnReset() => _sum = 0;
        protected override void OnTick(int input)
        {
            _sum += input;
            if (input != 0)
                Emit(_sum);
        }
    }

    [Fact]
    public void ReplayOwnsItsInputsAndRewindsThroughIdleTicks()
    {
        ScheduledInput<int>[] entries = [new(1, 3), new(3, 7), new(4, 9)];
        var replay = new Replay<int>(entries);
        entries[0] = new(1, 100);
        var counter = new Counter();
        var seen = new List<(int Tick, int Input, int State)>();
        replay.Play(counter, replay.LastTick, (world, input) => seen.Add((world.Tick, input, world.State)));

        Assert.Equal([(0, 0, 0), (1, 3, 3), (2, 0, 3), (3, 7, 10)], seen);
        Assert.Equal(10, counter.Events[0]);

        replay.Play(counter, 2);
        Assert.Equal(2, counter.Tick);
        Assert.Equal(3, counter.State);
        Assert.True(counter.Events.IsEmpty);
        replay.Play(counter, 0);
        Assert.Equal(0, counter.State);
    }

    [Fact]
    public void EmptyReplayCanRunForAnExplicitDuration()
    {
        var counter = new Counter();
        var replay = new Replay<int>([]);
        Assert.Equal(0, replay.LastTick);
        replay.Play(counter, 30);
        Assert.Equal(30, counter.Tick);
        Assert.Throws<ArgumentOutOfRangeException>(() => replay.Play(counter, -1));
    }

    [Fact]
    public void BufferOverflowCannotSilentlyDropAnEvent()
    {
        var counter = new Counter(0);
        Assert.Throws<InvalidOperationException>(() => counter.Step(1));
    }
}
