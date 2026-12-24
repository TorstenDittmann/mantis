using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class NetworkSessionTests
{
    // Two winches pull one sled. Simultaneous pulls interact and the sled loses momentum at the end stops.
    private readonly record struct Sled(int Position, int West, int East);

    private static Sled Pull(Sled state, int tick, ReadOnlySpan<PlayerCommand> inputs)
    {
        static int Force(PlayerCommand command) => (int)(command.MoveY * 2)
            + ((command.Pressed & PlayerButtons.Use) != 0 ? 5 : 0);
        int west = Force(inputs[0]), east = Force(inputs[1]);
        return new(Math.Clamp(state.Position + east - west, -12, 12), state.West + west, state.East + east);
    }

    [Fact]
    public void PacketFormatRoundTripsAndRejectsInvalidBytes()
    {
        var peer = new NetworkPeer(7, Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"));
        var command = new NetworkCommand(peer, 0x1234, new(.25, -.7, Math.PI, -.01, .5,
            PlayerButtons.Aim | PlayerButtons.Inventory, PlayerButtons.Use, PlayerButtons.Vault, true));
        byte[] packet = new byte[NetworkCommand.Size];
        command.Write(packet);
        Assert.Equal(72, packet.Length);
        Assert.Equal("4D4E430107011008000200013412000000112233445566778899AABBCCDDEEFF",
            Convert.ToHexString(packet.AsSpan(0, 32)));
        Assert.True(NetworkCommand.TryRead(packet, out var decoded));
        Assert.Equal(command, decoded);
        Assert.False(NetworkCommand.TryRead(packet.AsSpan(0, 71), out _));
        Assert.False(NetworkCommand.TryRead([.. packet, 0], out _));
        Assert.Throws<ArgumentException>(() => command.Write(new byte[71]));
        foreach (int offset in new[] { 0, 3, 4, 5, 7, 9, 11, 15 })
        {
            command.Write(packet);
            packet[offset] = 255;
            Assert.False(NetworkCommand.TryRead(packet, out _));
        }
        command.Write(packet);
        packet.AsSpan(16, 16).Clear();
        Assert.False(NetworkCommand.TryRead(packet, out _));
        foreach (int offset in new[] { 32, 40, 48, 56, 64 })
        {
            command.Write(packet);
            BinaryPrimitives.WriteDoubleLittleEndian(packet.AsSpan(offset), double.NaN);
            Assert.False(NetworkCommand.TryRead(packet, out _));
            BinaryPrimitives.WriteDoubleLittleEndian(packet.AsSpan(offset), 7);
            Assert.False(NetworkCommand.TryRead(packet, out _));
        }
    }

    [Fact]
    public void AnAuthorityCanCarryLatePressesToTheNextCommandOnce()
    {
        const PlayerButtons use = PlayerButtons.Use, jump = PlayerButtons.Jump;
        foreach (bool carry in new[] { false, true })
        {
            var room = new NetworkAuthority<Sled>(default, 2, Pull, 8, carryLate: carry);
            var peer = room.Join(0);
            PlayerCommand Next() { room.Step(); return room.LastInputs[0]; }
            for (int i = 0; i < 3; i++) Next();
            var tap = new NetworkCommand(peer, 2, new(MoveY: 1, LookX: .25, Held: use, Pressed: use));
            Assert.Equal(CommandReceipt.Late, room.Submit(peer, tap));
            Assert.Equal(CommandReceipt.Late, room.Submit(peer, tap));
            Assert.Equal(CommandReceipt.Late, room.Submit(peer, new(peer, 1, new(Pressed: jump))));
            Assert.Equal(CommandReceipt.Late, room.Submit(peer, new(peer, 3, new(LookX: .25, Released: use))));
            // A tick without a command stays neutral. The next command takes the press along, but no old movement.
            Assert.Equal(default, Next());
            room.Submit(peer, new(peer, 5, new(MoveY: -1, LookX: .5)));
            Assert.Equal(carry ? new(MoveY: -1, LookX: 1, Pressed: use, Released: use) : new PlayerCommand(MoveY: -1, LookX: .5), Next());
            room.Submit(peer, new(peer, 6, default));
            Assert.Equal(default, Next());
            // An applied tick that arrives again is no late press, and a press does not outlive its connection.
            Assert.Equal(CommandReceipt.Late, room.Submit(peer, new(peer, 6, new(Pressed: jump))));
            room.Submit(peer, new(peer, 7, default));
            Assert.Equal(default, Next());
            Next();
            room.Submit(peer, new(peer, 8, new(Pressed: jump)));
            room.Leave(peer);
            peer = room.Join(0);
            room.Submit(peer, new(peer, 9, default));
            Assert.Equal(default, Next());
        }
    }

    [Fact]
    public void AuthorityEnforcesSenderFirstAcceptanceDeadlinesAndNewConnections()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkAuthority<Sled>(default, 65, Pull));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkAuthority<Sled>(default, 2, Pull, 257));
        var server = new NetworkAuthority<Sled>(default, 2, Pull, 2);
        var left = server.Join(0);
        var right = server.Join(1);
        Assert.Throws<InvalidOperationException>(() => server.Join(0));
        var shot = new NetworkCommand(left, 1, new(Pressed: PlayerButtons.Use));
        Assert.Equal(CommandReceipt.WrongPeer, server.Submit(right, shot));
        Assert.Equal(CommandReceipt.WrongPeer, server.Submit(default, default));
        Assert.Equal(CommandReceipt.Invalid, server.Submit(left, new(left, 1, new(MoveX: double.NaN))));
        Assert.Equal(CommandReceipt.Invalid, server.Submit(left, new(left, 1, new(Held: (PlayerButtons)4096))));
        Assert.Equal(CommandReceipt.TooEarly, server.Submit(left, shot with { Tick = int.MaxValue }));
        Assert.Equal(CommandReceipt.Accepted, server.Submit(left, shot with { Tick = 2 }));
        Assert.Equal(CommandReceipt.Accepted, server.Submit(left, shot));
        Assert.Equal(CommandReceipt.Duplicate, server.Submit(left, shot with { Input = default }));
        server.Step();
        Assert.Equal(new Sled(-5, 5, 0), server.State);
        Assert.Equal(2UL, server.MissingMask);
        Assert.Equal(CommandReceipt.Late, server.Submit(left, shot));
        Assert.True(server.Leave(left));
        Assert.Throws<InvalidOperationException>(() => server.Snapshot(left));
        var replacement = server.Join(0);
        Assert.False(server.Leave(left));
        Assert.Equal(CommandReceipt.WrongPeer, server.Submit(replacement, shot with { Tick = 2 }));
        server.Step();
        Assert.Equal(3UL, server.MissingMask);
        Assert.Equal(new Sled(-5, 5, 0), server.State);
        Assert.True(server.Leave(replacement));
        server.Step();
        Assert.Equal(2UL, server.MissingMask);
        Assert.Equal(default, server.LastInputs[0]); // A ring wrap cannot repeat the first shot.
    }

    [Fact]
    public void PredictionStopsAtCapacityAndReappliesOnlyUnconfirmedCommands()
    {
        var server = new NetworkAuthority<Sled>(default, 2, Pull, 2);
        var left = server.Join(0);
        var right = server.Join(1);
        var initial = server.Snapshot(left);
        var client = new NetworkPrediction<Sled>(initial, Pull);
        Assert.False(client.TryPredict(new(LookY: double.PositiveInfinity), out _));
        Assert.True(client.TryPredict(new(MoveY: 1), out _));
        Assert.True(client.TryPredict(new(Pressed: PlayerButtons.Use), out var second));
        Assert.False(client.TryPredict(default, out _));
        Assert.Equal(new Sled(-7, 7, 0), client.State);
        Assert.Equal(CommandReceipt.Accepted, server.Submit(right, new(right, 1, new(MoveY: .5))));
        server.Step(); // The predicted left command was lost. Right moved instead.
        Assert.False(client.Reconcile(server.Snapshot(right)));
        Assert.False(client.Reconcile(server.Snapshot(left) with { Window = 3 }));
        Assert.True(client.Reconcile(server.Snapshot(left)));
        Assert.Equal(new Sled(-4, 5, 1), client.State);
        Assert.Equal(1, client.PendingCount);
        Assert.False(client.Reconcile(initial));
        Assert.False(client.Reconcile(server.Snapshot(left)));
        Assert.True(client.TryPredict(new(MoveY: -1), out var third));
        Span<NetworkCommand> pending = stackalloc NetworkCommand[2];
        Assert.Equal(2, client.CopyPending(pending));
        Assert.Equal(second, pending[0]);
        Assert.Equal(third, pending[1]);
        Assert.Equal(1, client.CopyPending(pending[..1]));
        Assert.Equal(third, pending[0]);
        for (int i = 0; i < 5; ++i) server.Step();
        Assert.True(client.Reconcile(server.Snapshot(left)));
        Assert.Equal(server.Tick, client.Tick);
        Assert.Equal(server.State, client.State);
        Assert.Equal(0, client.PendingCount);
    }

    [Fact]
    public void TwoClientsConvergeThroughJitterLossRedundancyAndRejoin()
    {
        const int ticks = 120;
        var server = new NetworkAuthority<Sled>(default, 2, Pull, window: 16);
        var players = new NetworkPrediction<Sled>?[2];
        var packets = new List<(int Due, NetworkCommand Command)>();
        var snapshots = new List<(int Due, NetworkSnapshot<Sled> Frame)>();
        var history = new List<PlayerCommand[]>();
        var resend = new NetworkCommand[3];
        int missing = 0, corrections = 0, stale = 0, resent = 0, late = 0;
        void Connect(int slot) => players[slot] = new(server.Snapshot(server.Join(slot)), Pull);
        Connect(0);
        Connect(1);
        for (int clock = 1; clock <= ticks; clock++)
        {
            if (clock == 35)
            {
                var old = players[1]!.Peer;
                snapshots.Add((51, server.Snapshot(old)));
                Assert.True(server.Leave(old));
                players[1] = null;
            }
            if (clock == 50) Connect(1);
            foreach (var (due, frame) in snapshots.Where(m => m.Due == clock).Reverse())
            {
                var client = players[frame.Peer.Slot];
                if (client is null) continue;
                var before = client.State;
                if (!client.Reconcile(frame)) stale++;
                else if (before != client.State) corrections++;
            }
            foreach (var client in players)
            {
                if (client is null) continue;
                while (client.Tick < Math.Min(clock + 4, ticks))
                {
                    int next = client.Tick + 1, side = client.Peer.Slot;
                    var input = new PlayerCommand(MoveY: (next + side) % 3 * .5,
                        Pressed: next % (5 + side) == 0 ? PlayerButtons.Use : 0);
                    Assert.True(client.TryPredict(input, out var packet));
                    // Drop every fifth original, then retry recent history. West loses tick 22
                    // completely. Tick 28 arrives after its deadline, including all retries.
                    int count = client.CopyPending(resend);
                    for (int i = 0; i < count; i++)
                    {
                        var p = resend[i];
                        if ((p == packet && p.Tick % 5 == 0) || (side == 0 && p.Tick == 22)) continue;
                        int delay = side == 0 && p.Tick == 28 ? 9 : (p.Tick + side + i) % 3;
                        packets.Add((clock + delay, p));
                    }
                }
            }
            foreach (var (_, packet) in packets.Where(p => p.Due == clock).Reverse())
            {
                var receipt = server.Submit(packet.Peer, packet);
                if (receipt == CommandReceipt.Duplicate) resent++;
                if (receipt == CommandReceipt.Late) late++;
                Assert.True(receipt is CommandReceipt.Accepted or CommandReceipt.Duplicate or
                    CommandReceipt.Late or CommandReceipt.WrongPeer);
            }
            server.Step();
            history.Add(server.LastInputs.ToArray());
            if (server.MissingMask != 0) missing++;
            foreach (var client in players)
                if (client != null && clock % 7 != 0)
                    snapshots.Add((clock + (clock % 3 == 0 ? 4 : 1), server.Snapshot(client.Peer)));
        }

        Assert.True(resent > 0 && stale > 0 && late > 0 && corrections > 0 && missing >= 2);
        Assert.Equal(default, history[21][0]);
        Assert.Equal(default, history[27][0]);
        Assert.Equal(PlayerButtons.Use, history[9][0].Pressed); // Lost original delivered by redundancy.
        Assert.All(history.GetRange(34, 15), row => Assert.Equal(default, row[1]));
        var replay = new Sled();
        for (int i = 0; i < history.Count; i++) replay = Pull(replay, i + 1, history[i]);
        Assert.Equal(replay, server.State);
        foreach (var client in players)
        {
            Assert.True(client!.Reconcile(server.Snapshot(client.Peer)));
            Assert.Equal(replay, client.State);
            Assert.Equal(0, client.PendingCount);
            Assert.Equal(ticks, client.Tick);
        }
    }

    [Fact]
    public void LoopbackDatagramsUseIndependentEndpointBindings()
    {
        static Socket Open()
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            socket.ReceiveTimeout = 5000;
            return socket;
        }

        using var authority = Open();
        using var west = Open();
        using var east = Open();
        var server = new NetworkAuthority<Sled>(default, 2, Pull);
        var initial = new[] { server.Snapshot(server.Join(0)), server.Snapshot(server.Join(1)) };
        var clients = initial.Select(frame => new NetworkPrediction<Sled>(frame, Pull)).ToArray();
        Socket[] sockets = [west, east];
        var peers = sockets.Select((s, i) => (Address: s.LocalEndPoint!, clients[i].Peer))
            .ToDictionary(x => x.Address, x => x.Peer);
        byte[] buffer = new byte[NetworkCommand.Size + 1];
        for (int i = 0; i < 2; i++)
        {
            Assert.True(clients[i].TryPredict(new(MoveY: i == 0 ? 1 : .5), out var command));
            command.Write(buffer.AsSpan(0, NetworkCommand.Size));
            sockets[i].SendTo(buffer.AsSpan(0, NetworkCommand.Size), authority.LocalEndPoint!);
        }
        for (int i = 0; i < 2; i++)
        {
            EndPoint address = new IPEndPoint(IPAddress.Loopback, 0);
            int bytes = authority.ReceiveFrom(buffer, ref address);
            Assert.True(NetworkCommand.TryRead(buffer.AsSpan(0, bytes), out var command));
            Assert.Equal(CommandReceipt.Accepted, server.Submit(peers[address], command));
        }
        server.Step();
        Assert.Equal(new Sled(-1, 2, 1), server.State);
        for (int i = 0; i < clients.Length; i++)
        {
            // The game owns its state codec. The handshake established the slot and window.
            var client = clients[i];
            var snapshot = server.Snapshot(client.Peer);
            "SLD1"u8.CopyTo(buffer);
            snapshot.Peer.Connection.TryWriteBytes(buffer.AsSpan(4, 16), bigEndian: true, out _);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(20), snapshot.Tick);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(24), snapshot.State.Position);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(28), snapshot.State.West);
            BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(32), snapshot.State.East);
            authority.SendTo(buffer.AsSpan(0, 36), sockets[i].LocalEndPoint!);
            Array.Clear(buffer);
            EndPoint from = new IPEndPoint(IPAddress.Loopback, 0);
            Assert.Equal(36, sockets[i].ReceiveFrom(buffer, ref from));
            Assert.Equal(authority.LocalEndPoint, from);
            Assert.True(buffer.AsSpan(0, 4).SequenceEqual("SLD1"u8));
            Assert.Equal(client.Peer.Connection, new Guid(buffer.AsSpan(4, 16), bigEndian: true));
            int Number(int offset) => BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(offset));
            var reply = initial[i] with { Tick = Number(20), State = new Sled(Number(24), Number(28), Number(32)) };
            Assert.NotEqual(server.State, client.State);
            Assert.True(client.Reconcile(reply));
            Assert.Equal(server.State, client.State);
        }
    }
}
