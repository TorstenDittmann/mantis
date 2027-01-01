using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.TestSupport;
using Mantis.Transport;
using Xunit;
using static Mantis.Tests.WebRoomTests;

namespace Mantis.Tests;

// The listener and client must both get scheduled within each one-second handshake window.
[Collection(nameof(NetworkSoakTests))]
public sealed class WebRoomRetryTests
{
    [Fact]
    public async Task GivesUpWhenNobodyAnswers()
    {
        // Close each connection before the handshake. A closed port can spend seconds in OS retries.
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var delays = new List<int>();
        using var player = new RoomClient<int>(Invitation.Parse($"ws://127.0.0.1:{port}/#{Invitation.NewTicket()}"),
            new(Guid.NewGuid(), HandshakeMs: 1000), new Codec(), (state, _, _) => state, null, 3,
            (ms, _) => { delays.Add(ms); return Task.CompletedTask; });
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (!player.Completion.IsCompleted)
        {
            if (listener.Pending()) listener.AcceptTcpClient().Dispose();
            player.Step(default);
            await Task.Delay(5, timeout.Token);
        }
        await player.Completion;
        Assert.Equal([250, 500, 1000, 2000, 4000, 4000, 4000], delays);
        Assert.Equal(RoomStatus.Lost, player.Status);
        Assert.NotNull(player.Problem);
    }

    private sealed class Codec : IStateCodec<int>
    {
        public int Write(int state, Span<byte> target) => throw new NotSupportedException();
        public bool TryRead(ReadOnlySpan<byte> payload, out int state) => throw new NotSupportedException();
    }
}

/// <summary>These judge how well players keep pace, so no other test may take their processor time.</summary>
[Collection(nameof(NetworkSoakTests))]
public sealed class WebRoomPaceTests
{
    [Fact]
    public async Task PlayersOnSlowAndLossyLinesEndWithTheStateOfTheAuthority()
    {
        const int end = 480;
        await using var table = new Table(end);
        await using var good = new SlowLink(table.Room.EndPoint, 15, 5);
        await using var bad = new SlowLink(table.Room.EndPoint, 60, 30, loss: .02, seed: 7);
        using var west = table.Join(0, good.Port);
        using var east = table.Join(1, bad.Port);
        int west1 = 0, ahead = 0;
        bool cut = false;
        int late = await Play(() => west.Confirmed.End == end && west.ConfirmedTick >= end && east.ConfirmedTick >= end, at =>
        {
            west.Step(new(MoveX: at / 40 % 2 == 0 ? 1 : -1, Pressed: at % 97 == 0 ? PlayerButtons.Jump : 0));
            east.Step(new(MoveX: at / 25 % 3 - 1));
            if (west.Tick > west.ConfirmedTick) ahead++;
            west1 = Math.Max(west1, west.Tick - west.ConfirmedTick);
            if (!cut && east.ConfirmedTick > 240) { cut = true; bad.Cut(); }
        }, "both players reach the end");

        var final = table.Room.State;
        Assert.Equal(final, west.Confirmed);
        Assert.Equal(final, west.State);
        Assert.Equal(final, east.Confirmed);
        Assert.Equal(final, east.State);
        var replay = new Sled(End: end);
        for (int i = 0; i < table.Accepted.Count; i++) replay = Pull(replay, i + 1, table.Accepted[i]);
        Assert.Equal(final, replay);

        var stats = table.Room.Stats;
        Assert.True(bad.Lost > 0);
        Assert.Equal(1, west.Joins);
        Assert.Equal(2, east.Joins);
        // The short line plays nearly every tick. The rest covers the first round trip and the broken line.
        Assert.True(stats.Inputs.Accepted > 700, stats.ToString());
        // While the computer holds up the room or the players, the others go on, so that time adds to their distance.
        late += table.Late;
        Assert.True(ahead > 300 && west1 < 30 + late, $"{ahead} {west1}, held up for {late} ticks");
        Assert.Equal(0, stats.Inputs.Invalid + stats.Inputs.WrongPeer + stats.ProtocolRejected + stats.RequestLimited);
    }

    [Fact]
    public async Task CommandsSettleAFewTicksAheadOfTheirDeadline()
    {
        await using var table = new Table();
        await using var line = new SlowLink(table.Room.EndPoint, 40);
        using var player = table.Join(0, line.Port);
        await Play(() => table.Room.Tick > 200, _ => player.Step(new(MoveX: 1)), "warm up");
        long missing = table.Room.Stats.Inputs.Missing, late = -table.Late;
        late += await Play(() => table.Room.Tick > 400, _ => player.Step(new(MoveX: 1)), "steady play") + table.Late;
        // Neither late nor far ahead: 80 ms of round trip is 5 ticks, plus the lead and the time between snapshots.
        Assert.InRange(table.Room.Stats.Inputs.Missing - missing, 0, 10 + late);
        Assert.InRange(player.Stats.Pending, 5, 25 + late);
    }

    [Fact]
    public async Task EveryPressCountsFromTheFirstTickOnALossyLine()
    {
        await using var table = new Table();
        await using var line = new SlowLink(table.Room.EndPoint, 60, 15, loss: .05, seed: 3);
        using var player = table.Join(0, line.Port);
        // Without input, so that the first command of the player already carries a press.
        await Until(() => player.Status == RoomStatus.Playing, "join");
        int step = 0, sent = 0, last = int.MaxValue;
        await Play(() => player.ConfirmedTick >= last, _ =>
        {
            bool press = sent < 12 && step++ % 45 == 0;
            player.Step(new(Pressed: press ? PlayerButtons.Jump : 0));
            if (press && ++sent == 12) last = player.Tick + 30;
        }, "twelve presses");
        await table.DisposeAsync();
        Assert.True(line.Lost > 0);
        Assert.Equal(12, table.Accepted.Count(inputs => (inputs[0].Pressed & PlayerButtons.Jump) != 0));
    }

    [Fact]
    public async Task ButtonsAndMouseMovementCountOnceAcrossPaceChanges()
    {
        await using var table = new Table();
        await using var line = new SlowLink(table.Room.EndPoint, 30);
        using var player = table.Join(0, line.Port);
        await Until(() => { player.Step(default); return player.HasState; }, "join");
        // The pace moves most right after joining. Look around once it has settled.
        await Play(() => player.Tick > 90, _ => player.Step(default), "settle");
        int sent = 0, last = int.MaxValue;
        double look = 0;
        await Play(() => player.ConfirmedTick >= last, _ =>
        {
            bool move = sent < 60;
            player.Step(new(LookX: move ? .01 : 0));
            if (!move) return;
            look += .01;
            if (++sent == 60) last = player.Tick + 2;
        }, "look around");
        await table.DisposeAsync();
        // Nothing counts twice, also while the pace still changes.
        Assert.InRange(table.Accepted.Sum(inputs => inputs[0].LookX), look / 3, look + 1e-9);
    }
}

// Real sockets on loopback, without TLS. tests/online-smoke.cs covers TLS and browsers.
public sealed class WebRoomTests
{
    /// <summary>A sled with a direction the state remembers, so that clients can guess each other's next input.</summary>
    internal readonly record struct Sled(int Position = 0, uint History = 0, int West = 0, int East = 0, int End = 0);

    internal sealed class SledCodec : IStateCodec<Sled>
    {
        public int Write(Sled state, Span<byte> target)
        {
            BinaryPrimitives.WriteInt32LittleEndian(target, state.Position);
            BinaryPrimitives.WriteUInt32LittleEndian(target[4..], state.History);
            BinaryPrimitives.WriteInt32LittleEndian(target[8..], state.West);
            BinaryPrimitives.WriteInt32LittleEndian(target[12..], state.East);
            BinaryPrimitives.WriteInt32LittleEndian(target[16..], state.End);
            return 20;
        }

        public bool TryRead(ReadOnlySpan<byte> payload, out Sled state)
        {
            state = default;
            if (payload.Length != 20) return false;
            state = new(BinaryPrimitives.ReadInt32LittleEndian(payload), BinaryPrimitives.ReadUInt32LittleEndian(payload[4..]),
                BinaryPrimitives.ReadInt32LittleEndian(payload[8..]), BinaryPrimitives.ReadInt32LittleEndian(payload[12..]),
                BinaryPrimitives.ReadInt32LittleEndian(payload[16..]));
            return true;
        }
    }

    internal static readonly TransportPolicy Policy = new(Guid.Parse("6f0a1c52-3a7e-4c1f-9c54-3f8f0b7a2d11"),
        AdmissionsPerSecond: 64, MaxStateBytes: 64, HandshakeMs: 5000, FrameMs: 3000);

    internal static Sled Pull(Sled sled, int tick, ReadOnlySpan<PlayerCommand> inputs)
    {
        if (tick > sled.End) return sled;
        int west = (int)inputs[0].MoveX, east = (int)inputs[1].MoveX;
        int jolt = inputs[0].Pressed != 0 || inputs[1].Pressed != 0 ? 1000 : 0;
        return sled with
        {
            Position = sled.Position + west + east + jolt, West = west, East = east,
            History = unchecked(sled.History * 16777619u ^ (uint)(west * 3 + east + jolt + 5))
        };
    }

    private static PlayerCommand Same(in Sled sled, int tick, int slot) => new(MoveX: slot == 0 ? sled.West : sled.East);

    internal sealed class Table : IAsyncDisposable
    {
        public readonly string[] Tickets = [Invitation.NewTicket(), Invitation.NewTicket()];
        public readonly List<PlayerCommand[]> Accepted = [];
        public readonly WebAuthority<Sled> Room;
        /// <summary>Ticks that came late because the computer held up the room.</summary>
        public int Late => _hold.Late;
        private readonly Holdup _hold = new();
        private readonly CancellationTokenSource _stop = new();
        private readonly Task _run;

        public Table(int end = int.MaxValue, TransportPolicy? policy = null, bool run = true)
        {
            Room = new(new(IPAddress.Loopback, 0), policy ?? Policy, null, ["https://play.example"],
                [new(Tickets[0], 0), new(Tickets[1], 1)], new Sled(End: end), 2, Pull, new SledCodec())
            {
                Stepped = (int tick, in Sled state, ReadOnlySpan<PlayerCommand> inputs) =>
                {
                    _hold.Turn();
                    Accepted.Add(inputs.ToArray());
                }
            };
            _run = run ? Room.RunAsync(_stop.Token) : Task.CompletedTask;
        }

        public Invitation Invite(int slot, int? port = null, string? ticket = null) =>
            Invitation.Parse($"ws://127.0.0.1:{port ?? Room.EndPoint.Port}/#{ticket ?? Tickets[slot]}");

        public RoomClient<Sled> Join(int slot, int? port = null, TransportPolicy? policy = null, string? ticket = null) =>
            new(Invite(slot, port, ticket), policy ?? Policy, new SledCodec(), Pull, Same);

        public async ValueTask DisposeAsync()
        {
            await _stop.CancelAsync();
            await _run;
            await Room.DisposeAsync();
        }
    }

    internal static async Task Until(Func<bool> done, string what, int seconds = 20)
    {
        for (var clock = Stopwatch.StartNew(); !done(); await Task.Delay(5))
            Assert.True(clock.Elapsed.TotalSeconds < seconds, $"Timed out: {what}");
    }

    /// <summary>Counts the ticks that passed beyond two between one turn of a loop and the next.</summary>
    internal sealed class Holdup
    {
        private long _last;
        public int Late { get; private set; }

        public void Turn()
        {
            long now = Stopwatch.GetTimestamp();
            if (_last != 0) Late += Math.Max(0, (int)(Stopwatch.GetElapsedTime(_last, now).TotalSeconds * 60) - 2);
            _last = now;
        }
    }

    /// <summary>
    /// Tick the clients in real time. Like the hosts, drop time after a stall of more than a quarter second.
    /// Returns the ticks for which the computer held up this loop.
    /// </summary>
    internal static async Task<int> Play(Func<bool> done, Action<int> tick, string what, int seconds = 30)
    {
        var hold = new Holdup();
        var clock = Stopwatch.StartNew();
        for (int at = 0, dropped = 0; !done(); await Task.Delay(4))
        {
            hold.Turn();
            Assert.True(clock.Elapsed.TotalSeconds < seconds, $"Timed out: {what}");
            int due = (int)(clock.Elapsed.TotalSeconds * 60);
            dropped = Math.Max(dropped, due - at - 15);
            for (; at < due - dropped; at++) tick(at);
        }
        return hold.Late;
    }

    [Fact]
    public async Task UnknownTicketsAndOtherBuildsAreRefusedForGood()
    {
        // Nobody may time out here. These two never step, and a client that ran out of time waits for a step before it asks again.
        var patient = Policy with { HandshakeMs = 60000 };
        await using var table = new Table(run: false, policy: patient);
        using var stranger = table.Join(0, ticket: Invitation.NewTicket(), policy: patient);
        using var old = table.Join(0, policy: patient with { BuildId = Guid.NewGuid() });
        await Until(() => stranger.Status == RoomStatus.Refused && old.Status == RoomStatus.Refused, "refusals");
        Assert.Contains("invitation", stranger.Problem);
        Assert.Contains("version", old.Problem);
        Assert.True(stranger.Completion.IsCompletedSuccessfully);
        Assert.False(stranger.Step(new(MoveX: 1)));
        Assert.False(stranger.HasState);
        var stats = table.Room.Stats;
        Assert.Equal((1, 1, 0, 0), (stats.Unauthorized, stats.ProtocolRejected, stats.Connected, stats.Inputs.Accepted));
        // The room still works for its players.
        using var player = table.Join(0, policy: patient);
        await Until(() => player.Step(default), "a player joins");
    }

    [Fact]
    public async Task ASlotServesOneConnectionAndFreesUpWhenItLeaves()
    {
        // Nobody may time out here. The slot then frees up only because the first player leaves, however busy the machine is.
        var patient = Policy with { HandshakeMs = 60000, FrameMs = 60000 };
        await using var table = new Table(policy: patient);
        using var first = table.Join(0, policy: patient);
        await Until(() => first.Step(default), "first");
        using var second = table.Join(0, policy: patient);
        await Until(() => { first.Step(default); second.Step(default); return table.Room.Stats.BusySlot > 1; }, "busy");
        Assert.Equal(RoomStatus.Connecting, second.Status);
        Assert.Contains("already in use", second.Problem);
        first.Dispose();
        Assert.Equal(RoomStatus.Left, first.Status);
        await Until(() => second.Step(default), "second takes the slot");
        Assert.Equal(0, second.Slot);
    }

    [Fact]
    public async Task AnIdlePlayerTimesOutAndReturnsOnlyOnceItTicks()
    {
        // Only the room's deadline for a message may end a connection here, however busy the machine is.
        await using var table = new Table(policy: Policy with { HandshakeMs = 60000, FrameMs = 400 });
        using var player = table.Join(0, policy: Policy with { HandshakeMs = 60000, FrameMs = 60000 });
        await Until(() => player.Step(default), "join");
        // The deadline can already pass during the join, and the player then joins twice.
        await Until(() => table.Room.Stats is { Connected: 0, Disconnected: > 0 } stats && stats.TimedOut == stats.Disconnected, "time out");
        await Task.Delay(700);
        Assert.Equal(0, table.Room.Stats.Connected);
        Assert.Equal(1, player.Joins);
        await Until(() => { player.Step(default); return player.Joins == 2; }, "return");
    }

    // The deadline can pass while a state is on its way. The send then breaks first, and it still was the deadline.
    [Fact]
    public async Task ATimeoutDuringASendIsCountedAsOne()
    {
        // The room steps as fast as it can, so that a state is nearly always on its way.
        for (int i = 0; i < 40; i++)
        {
            await using var table = new Table(policy: Policy with { HandshakeMs = 60000, FrameMs = 100 }, run: false);
            using var player = table.Join(0, policy: Policy with { HandshakeMs = 60000, FrameMs = 60000 });
            await Until(() => { table.Room.Step(); return player.Step(default); }, "join");
            await Task.Run(() => { while (table.Room.Stats.Disconnected == 0) table.Room.Step(); });
            await Until(() => table.Room.Stats is var stats && stats.TimedOut == stats.Disconnected, "time out");
        }
    }

    private static async Task<(ClientWebSocket Socket, byte[] Hello)> Raw(Table table, int slot, string? origin = null)
    {
        var socket = new ClientWebSocket();
        socket.Options.AddSubProtocol("mantis.1");
        if (origin != null) socket.Options.SetRequestHeader("Origin", origin);
        try { await socket.ConnectAsync(table.Invite(slot).Address, default); }
        catch { socket.Dispose(); throw; }
        var hello = new byte[54];
        "MWS1"u8.CopyTo(hello);
        (hello[4], hello[5]) = (NetworkCommand.Version, 60);
        Policy.BuildId.TryWriteBytes(hello.AsSpan(6), bigEndian: true, out _);
        System.Buffers.Text.Base64Url.DecodeFromChars(table.Tickets[slot], hello.AsSpan(22));
        return (socket, hello);
    }

    private static async Task<int> CloseCode(ClientWebSocket socket)
    {
        using var limit = new CancellationTokenSource(10000);
        var buffer = new byte[256];
        while ((await socket.ReceiveAsync(buffer, limit.Token)).MessageType != WebSocketMessageType.Close) { }
        return (int)socket.CloseStatus!;
    }

    [Theory]
    [InlineData("text", 4000)]
    [InlineData("short-hello", 4000)]
    [InlineData("version", 4001)]
    [InlineData("uneven", 4000)]
    [InlineData("oversized", 4000)]
    [InlineData("empty", 4000)]
    [InlineData("flood", 4029)]
    public async Task HostileMessagesCloseTheConnectionWithoutInput(string kind, int code)
    {
        // On a busy machine a message can come seconds late. The room would then end the connection for its deadline.
        await using var table = new Table(run: false,
            policy: Policy with { RequestsPerSecond = 5, HandshakeMs = 60000, FrameMs = 60000 });
        var (socket, hello) = await Raw(table, 0, "https://play.example");
        using var _ = socket;
        Task Send(byte[] bytes, WebSocketMessageType type = WebSocketMessageType.Binary) => socket.SendAsync(bytes, type, true, default);
        if (kind == "version") hello[4]++;
        if (kind == "text") await Send("hello"u8.ToArray(), WebSocketMessageType.Text);
        else if (kind == "short-hello") await Send(hello[..53]);
        else await Send(hello);
        if (kind == "uneven") await Send(new byte[73]);
        if (kind == "oversized") await Send(new byte[72 * 17]);
        if (kind == "empty") await Send([]);
        if (kind == "flood") for (int i = 0; i < 6; i++) await Send(new byte[72]);
        Assert.Equal(code, await CloseCode(socket));
        await Until(() => table.Room.Stats.Connected == 0, "slot freed");
        Assert.Equal((0, 0), (table.Room.Stats.Inputs.Accepted, table.Room.Stats.Inputs.Queued));
    }

    [Fact]
    public async Task ForgedSlotsAndBadNumbersNeverReachTheQueue()
    {
        await using var table = new Table(run: false);
        var (socket, hello) = await Raw(table, 0);
        using var _ = socket;
        await socket.SendAsync(hello, WebSocketMessageType.Binary, true, default);
        var welcome = new byte[256];
        await socket.ReceiveAsync(welcome, default);
        var peer = new NetworkPeer(welcome[0], new Guid(welcome.AsSpan(8, 16), bigEndian: true));
        var batch = new byte[3 * NetworkCommand.Size];
        new NetworkCommand(peer with { Slot = 1 }, 1, new(MoveX: 1)).Write(batch.AsSpan(0, 72));
        new NetworkCommand(peer, 1, new(MoveX: 1)).Write(batch.AsSpan(72, 72));
        BinaryPrimitives.WriteDoubleLittleEndian(batch.AsSpan(72 + 32), double.NaN);
        new NetworkCommand(peer, 65, new(MoveX: 1)).Write(batch.AsSpan(144, 72));
        await socket.SendAsync(batch, WebSocketMessageType.Binary, true, default);
        await Until(() => table.Room.Stats.Inputs.Rejected == 3, "rejections");
        var inputs = table.Room.Stats.Inputs;
        Assert.Equal((1, 1, 1, 0, 0), (inputs.WrongPeer, inputs.Invalid, inputs.TooEarly, inputs.Accepted, inputs.Queued));
    }

    [Fact]
    public async Task OtherSitesAndMalformedRequestsGetNoSocket()
    {
        // On a busy machine a request can come seconds late. The room would then end the connection for its deadline.
        await using var table = new Table(run: false, policy: Policy with { HandshakeMs = 60000 });
        await Assert.ThrowsAsync<WebSocketException>(() => Raw(table, 0, "https://evil.example"));
        Assert.Equal(1, table.Room.Stats.Unauthorized);

        const string good = "GET / HTTP/1.1\r\nHost: x\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Version: 13\r\n" +
            "Sec-WebSocket-Protocol: mantis.1\r\nSec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==\r\n\r\n";
        var accepted = await Request(table, good);
        Assert.StartsWith("HTTP/1.1 101 ", accepted);
        // The example of RFC 6455, section 1.3.
        Assert.Contains("Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=\r\n", accepted);
        foreach (var (from, to) in new[]
        {
            ("GET /", "POST /"), ("HTTP/1.1", "HTTP/1.0"), ("Host: x\r\n", ""), ("Host: x", "Host: x\r\nHost: y"), ("Host: x", "Host : x"),
            ("Host: x", "Host: x\r\n folded"), ("Version: 13", "Version: 8"), ("mantis.1", "chat"), ("dGhlIHNhbXBsZSBub25jZQ==", "short"),
            ("Upgrade: websocket\r\n", ""), ("==\r\n\r\n", "==\r\n\r\nearly")
        })
            Assert.StartsWith("HTTP/1.1 400 ", await Request(table, good.Replace(from, to)));
        Assert.StartsWith("HTTP/1.1 431 ", await Request(table, "GET / HTTP/1.1\r\nHost: " + new string('x', 8192)));
        Assert.Equal(0, table.Room.Stats.Connected);
    }

    // A visitor who has read the refusal must find it in the statistics, however fast he looks.
    [Fact]
    public async Task RefusalsAreCountedBeforeTheyAreAnswered()
    {
        // On a busy machine a request can come seconds late. The room would then end the connection for its deadline.
        await using var table = new Table(run: false, policy: Policy with { HandshakeMs = 60000 });
        for (int i = 1; i <= 60; i++)
        {
            Assert.StartsWith("HTTP/1.1 400 ", await Request(table, "GET / HTTP/1.0\r\n\r\n"));
            Assert.Equal(i, table.Room.Stats.ProtocolRejected);
        }
    }

    private static async Task<string> Request(Table table, string text)
    {
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(table.Room.EndPoint);
        var stream = tcp.GetStream();
        await stream.WriteAsync(Encoding.ASCII.GetBytes(text));
        var buffer = new byte[1024];
        using var limit = new CancellationTokenSource(60000);
        return Encoding.ASCII.GetString(buffer, 0, await stream.ReadAsync(buffer, limit.Token));
    }

    [Fact]
    public void InvitationsKeepTheTicketOutOfLogs()
    {
        string ticket = Invitation.NewTicket();
        var invitation = Invitation.Parse($"wss://play.example/room#{ticket}");
        Assert.Equal("wss://play.example/room", invitation.ToString());
        Assert.Equal($"wss://play.example/room#{ticket}", invitation.Link);
        Assert.NotEqual(ticket, Invitation.NewTicket());
        foreach (string bad in new[]
        {
            "", "wss://play.example/room", "wss://play.example/#short", $"ws://play.example/#{ticket}",
            $"https://play.example/#{ticket}", $"wss://me@play.example/#{ticket}", $"wss://play.example/#{ticket}A"
        })
            Assert.Throws<FormatException>(() => Invitation.Parse(bad));
    }

    [Fact]
    public void TheAuthorityNeedsACertificateAwayFromLoopback()
    {
        WebAuthority<Sled> Open(IPAddress address, params string[] origins) => new(new(address, 0), Policy, null, origins,
            [new(Invitation.NewTicket(), 0)], default, 2, Pull, new SledCodec());
        Assert.Throws<ArgumentException>(() => Open(IPAddress.Any));
        Assert.Throws<ArgumentException>(() => Open(IPAddress.Loopback, "https://play.example/"));
        Assert.Throws<ArgumentException>(() => Open(IPAddress.Loopback, "*"));
    }

    [Fact]
    public void AGuessReplacesNeutralInputForOtherPlayers()
    {
        var server = new NetworkAuthority<Sled>(new Sled(End: 100), 2, Pull);
        var west = server.Join(0);
        var east = server.Join(1);
        server.Submit(east, new(east, 1, new(MoveX: 1)));
        server.Step();
        var plain = new NetworkPrediction<Sled>(server.Snapshot(west), Pull);
        var guess = new NetworkPrediction<Sled>(server.Snapshot(west), Pull, Same);
        for (int i = 0; i < 4; i++)
        {
            Assert.True(plain.TryPredict(default, out _));
            Assert.True(guess.TryPredict(default, out _));
        }
        Assert.Equal((1, 5), (plain.State.Position, guess.State.Position));
        for (int tick = 2; tick <= 3; tick++) server.Submit(east, new(east, tick, new(MoveX: 1)));
        server.Step();
        server.Step();
        Assert.True(guess.Reconcile(server.Snapshot(west)));
        Assert.Equal(5, guess.State.Position);
    }

    private sealed class SledGame(int end) : OnlineGame<Sled>
    {
        public int Changes;
        public override string Title => "Sled";
        public override int Slots => 2;
        public override TransportPolicy Policy => WebRoomTests.Policy;
        public override IStateCodec<Sled> Codec { get; } = new SledCodec();
        public override Sled Start(int seed) => new(Position: seed, 0, 0, 0, end);
        public override Sled Rule(Sled state, int tick, ReadOnlySpan<PlayerCommand> inputs)
        {
            var next = Pull(state, tick, inputs);
            return tick == end ? next with { End = 0 } : next;
        }
        public override bool Finished(in Sled state) => state.End == 0;
        protected override PlayerCommand Companion(in Sled state, int tick, int slot) => new(MoveX: 1);
        protected override void OnConfirmed(in Sled before, in Sled after) { if (before != after) Changes++; }
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(1, new(MoveX: 1)), new(3, new(MoveX: -1))]);
        public override JsonObject State => new() { ["sled"] = new JsonObject { ["position"] = World.Position } };
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    [Fact]
    public void AnOnlineGameReplaysOfflineWithItsCompanions()
    {
        var game = new SledGame(5);
        var session = new GameSession(game, seed: 40);
        while (session.Step()) { }
        Assert.Equal((5, 45, true, 5), (game.Tick, game.World.Position, game.IsComplete, game.Changes));
        Assert.Equal(game.World, game.Confirmed);
        Assert.Null(game.Room);
        session.Seek(2);
        Assert.Equal(43, game.World.Position);
        Assert.Throws<FormatException>(() => game.Join("somewhere"));
        Assert.False(game.Online);
    }

    [Fact]
    public async Task AnOnlineGameEndsOnTheStateOfTheAuthorityAndFreesItsSlot()
    {
        var host = new SledGame(120);
        string ticket = Invitation.NewTicket();
        await using var room = new WebAuthority<Sled>(new(IPAddress.Loopback, 0), Policy, null, [], [new(ticket, 1)],
            host.Start(7), 2, host.Rule, host.Codec);
        var game = new SledGame(120);
        game.Join($"ws://127.0.0.1:{room.EndPoint.Port}/#{ticket}");
        var session = new GameSession(game);
        using var stop = new CancellationTokenSource();
        var run = room.RunAsync(stop.Token);
        await Play(() => game.IsComplete, _ => session.StepCommand(new(MoveX: 1)), "the end");
        Assert.Equal(host.Hash(room.State), game.Room!.Value.Hash);
        Assert.Equal((1, RoomStatus.Left), (game.Slot, game.Room.Value.Status));
        session.Seek(0);
        Assert.True(game.IsComplete);
        await Until(() => room.Stats.Connected == 0, "slot freed");
        stop.Cancel();
        await run;
    }
}
