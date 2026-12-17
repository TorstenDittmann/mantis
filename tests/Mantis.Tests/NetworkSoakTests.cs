using Mantis.Game;
using Xunit;
using Xunit.Abstractions;

namespace Mantis.Tests;

// Isolate the allocation probe from concurrent tests and their process-wide collections.
[CollectionDefinition(nameof(NetworkSoakTests), DisableParallelization = true)]
public sealed class NetworkAllocationCollection { }

[Collection(nameof(NetworkSoakTests))]
public sealed class NetworkSoakTests(ITestOutputHelper output)
{
    private const int Window = 12, Ticks = 50 * 60 * 60, RejoinEvery = 10_000, Gap = 12;
    private readonly record struct Track(int Distance, uint History);
    private readonly record struct Result(NetworkAuthorityStats Room, NetworkPredictionStats West,
        int Rejoins, int Dropped, int Retried, long SteadyBytes, long RejoinBytes);

    private static Track Step(Track state, int tick, ReadOnlySpan<PlayerCommand> inputs)
    {
        static int Force(PlayerCommand input) => (int)input.MoveX + (input.Pressed == PlayerButtons.Use ? 3 : 0);
        int west = Force(inputs[0]), east = Force(inputs[1]);
        return new(state.Distance + east - west,
            unchecked(state.History * 16777619u ^ (uint)(tick * 97 + west * 8 + east)));
    }

    [Fact]
    public async Task FiftyMinutesOfLossOverloadAndRejoinsKeepMemoryAndQueuesBounded()
    {
        // Keep startup and measurement on one dedicated thread. Exercise a leave and rejoin
        // before reading steady-state allocations, including the stale-peer rejection path.
        var result = await Task.Factory.StartNew(static () =>
        {
            // Include the complete workload so the runtime can promote frequently called methods.
            var warmup = Run(Ticks);
            if (warmup.Rejoins != 17) throw new InvalidOperationException("Warmup missed a rejoin.");
            return Run(Ticks);
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        var server = result.Room;
        var client = result.West;
        output.WriteLine(result.ToString());

        Assert.Equal(17, result.Rejoins);
        Assert.True(result.Dropped > result.Retried && result.Retried > 0);
        Assert.Equal(2 * Window, server.Capacity);
        Assert.Equal(server.Capacity, server.PeakQueued);
        Assert.Equal(0, server.Queued);
        Assert.InRange(server.DiscardedOnLeave, result.Rejoins, result.Rejoins * Window);
        Assert.Equal(2L * Ticks - result.Rejoins * Gap, server.Accepted - server.DiscardedOnLeave + server.Missing);
        Assert.True(server.Missing > 0 && server.Duplicate > 0);
        const int bursts = Ticks / 16 * 16;
        Assert.Equal(bursts, server.Invalid);
        Assert.Equal(bursts, server.Late);
        Assert.Equal(bursts, server.TooEarly);
        Assert.Equal(bursts + result.Rejoins, server.WrongPeer);
        Assert.Equal(4L * bursts + server.Duplicate + result.Rejoins, server.Rejected);
        Assert.Equal(Window, client.Capacity);
        Assert.Equal(Window, client.PeakPending);
        Assert.Equal(0, client.Pending);
        Assert.True(client.Blocked > 0 && client.ReplayedTicks > 0);
        Assert.True(client.IgnoredSnapshots > 0 && client.AppliedSnapshots > 0);
        Assert.Equal(1, client.Invalid);
        Assert.Equal(0, result.SteadyBytes);
        Assert.InRange(result.RejoinBytes, 1, result.Rejoins * 4096L);
    }

    private static Result Run(int ticks)
    {
        var room = new NetworkAuthority<Track>(default, 2, Step, Window);
        NetworkPrediction<Track> Join(int slot) => new(room.Snapshot(room.Join(slot)), Step);
        var west = Join(0);
        NetworkPrediction<Track>? east = Join(1);
        var retired = east.Peer;
        var replay = new Track();
        int rejoins = 0, dropped = 0, retried = 0;
        long joinBytes = 0;
        var bad = new NetworkPeer(-1, Guid.Empty);
        long start = GC.GetAllocatedBytesForCurrentThread();
        west.TryPredict(new(MoveX: double.NaN), out _);

        for (int tick = 1; tick <= ticks; tick++)
        {
            int phase = tick % RejoinEvery;
            if (phase == 1 && tick > 1)
            {
                retired = east!.Peer;
                if (!room.Leave(retired)) throw new InvalidOperationException("Lost live peer.");
                east = null;
            }
            if (phase == Gap + 1 && tick > RejoinEvery)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                east = Join(1);
                joinBytes += GC.GetAllocatedBytesForCurrentThread() - before;
                rejoins++;
                if (room.Submit(east.Peer, new(retired, tick, default)) != CommandReceipt.WrongPeer)
                    throw new InvalidOperationException("Retired connection accepted.");
            }

            // Fill both windows at startup. Normally run four ticks ahead. Every 5 seconds
            // a 36-tick snapshot blackout must stop prediction without losing buffered commands.
            int target = Math.Min(ticks, tick + (tick == 1 ? Window - 1 : 3));
            Send(west, room, target, ref dropped, ref retried);
            if (east != null) Send(east, room, target, ref dropped, ref retried);
            if (tick % 16 == 0)
            {
                for (int n = 0; n < 16; n++)
                {
                    room.SubmitPacket(west.Peer, "short"u8);
                    room.Submit(west.Peer, new(west.Peer, tick - 1, default));
                    room.Submit(west.Peer, new(west.Peer, tick + Window, default));
                    room.Submit(bad, new(west.Peer, tick, default));
                }
            }
            room.Step();
            replay = Step(replay, tick, room.LastInputs);
            if (tick % 300 is >= 100 and < 136) continue;
            if (tick % 3 != 0 && tick != ticks) continue;
            Correct(room, west);
            if (east != null) Correct(room, east);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        if (room.State != replay || west.State != replay || east?.State != replay ||
            west.ConfirmedTick != ticks || east.ConfirmedTick != ticks || east.PendingCount != 0)
            throw new InvalidOperationException("Clients did not converge on the accepted-input replay.");
        return new(room.Stats, west.Stats, rejoins, dropped, retried, allocated - joinBytes, joinBytes);
    }

    private static void Send(NetworkPrediction<Track> client, NetworkAuthority<Track> room, int target,
        ref int dropped, ref int retried)
    {
        Span<byte> bytes = stackalloc byte[NetworkCommand.Size];
        while (client.Tick < target)
        {
            int next = client.Tick + 1;
            var input = new PlayerCommand(MoveX: (next + client.Peer.Slot) % 3 - 1,
                Pressed: next % 7 == 0 ? PlayerButtons.Use : 0);
            if (!client.TryPredict(input, out var command)) break;
            if (next % 17 == 0 || next % 31 == 0)
            {
                dropped++;
                continue;
            }
            command.Write(bytes);
            if (room.SubmitPacket(client.Peer, bytes) != CommandReceipt.Accepted)
                throw new InvalidOperationException($"Rejected current peer input for tick {next}.");
            room.SubmitPacket(client.Peer, bytes); // Redundant copy, never applied twice.
        }
        // Recover one class of lost packets just before the deadline. Multiples of 31 stay lost.
        Span<NetworkCommand> pending = stackalloc NetworkCommand[Window];
        int count = client.CopyPending(pending);
        for (int i = 0; i < count; i++)
        {
            ref readonly var input = ref pending[i];
            if (input.Tick != room.Tick + 1 || input.Tick % 17 != 0 || input.Tick % 31 == 0) continue;
            if (room.Submit(client.Peer, input) == CommandReceipt.Accepted) retried++;
        }
    }

    private static void Correct(NetworkAuthority<Track> room, NetworkPrediction<Track> client)
    {
        var snapshot = room.Snapshot(client.Peer);
        if (!client.Reconcile(snapshot) || client.Reconcile(snapshot))
            throw new InvalidOperationException($"Wrong snapshot disposition at tick {room.Tick}.");
    }
}
