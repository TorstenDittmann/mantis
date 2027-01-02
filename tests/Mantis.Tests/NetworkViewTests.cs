using System.Buffers.Binary;
using System.Net;
using System.Net.WebSockets;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Mantis.Transport;
using Xunit;

namespace Mantis.Tests;

/// <summary>Two players draw cards that only they may see. What is secret must never leave the authority.</summary>
public sealed class NetworkViewTests
{
    /// <summary>A hand is the last card drawn. Random decides the next one, so it is as secret as the hands.</summary>
    private readonly record struct Cards(int West, int East, uint Random, int Drawn, int End, bool Over = false);

    private sealed class CardCodec : IStateCodec<Cards>
    {
        public const int Size = 21;

        public int Write(Cards state, Span<byte> target)
        {
            BinaryPrimitives.WriteInt32LittleEndian(target, state.West);
            BinaryPrimitives.WriteInt32LittleEndian(target[4..], state.East);
            BinaryPrimitives.WriteUInt32LittleEndian(target[8..], state.Random);
            BinaryPrimitives.WriteInt32LittleEndian(target[12..], state.Drawn);
            BinaryPrimitives.WriteInt32LittleEndian(target[16..], state.End);
            target[20] = state.Over ? (byte)1 : (byte)0;
            return Size;
        }

        public bool TryRead(ReadOnlySpan<byte> payload, out Cards state)
        {
            state = default;
            if (payload.Length != Size) return false;
            state = new(BinaryPrimitives.ReadInt32LittleEndian(payload), BinaryPrimitives.ReadInt32LittleEndian(payload[4..]),
                BinaryPrimitives.ReadUInt32LittleEndian(payload[8..]), BinaryPrimitives.ReadInt32LittleEndian(payload[12..]),
                BinaryPrimitives.ReadInt32LittleEndian(payload[16..]), payload[20] != 0);
            return true;
        }
    }

    private static readonly TransportPolicy Policy = new(Guid.Parse("0d3c5d0e-5a0b-4f0e-8f0c-6b1f6f1d2c33"),
        AdmissionsPerSecond: 64, MaxStateBytes: 64, HandshakeMs: 60000, FrameMs: 60000);

    private static Cards Deal(int end = int.MaxValue) => new(West: 1111, East: 2222, Random: 77, Drawn: 0, end);

    private static Cards Turn(Cards state, int tick, ReadOnlySpan<PlayerCommand> inputs)
    {
        if (state.Over) return state;
        for (int slot = 0; slot < 2; slot++)
        {
            if (inputs[slot].Pressed == 0) continue;
            uint random = unchecked(state.Random * 1664525u + 1013904223u);
            int card = (int)(random >> 8) + 1;
            state = slot == 0 ? state with { West = card } : state with { East = card };
            state = state with { Random = random, Drawn = state.Drawn + 1 };
        }
        return tick >= state.End ? state with { Over = true } : state;
    }

    // Zero is no card, so a client knows that one is hidden.
    private static Cards Hide(in Cards state, int tick, int slot) => slot == 0
        ? state with { East = 0, Random = 0 }
        : state with { West = 0, Random = 0 };

    private static readonly PlayerCommand Press = new(Pressed: PlayerButtons.Jump);

    private static WebAuthority<Cards> Open(string[] tickets, Cards initial, NetworkView<Cards>? view) =>
        new(new(IPAddress.Loopback, 0), Policy, null, [], tickets.Select((ticket, slot) => new TicketGrant(ticket, slot)),
            initial, 2, Turn, new CardCodec(), view: view);

    private static Invitation Invite(WebAuthority<Cards> room, string ticket) =>
        Invitation.Parse($"ws://127.0.0.1:{room.EndPoint.Port}/#{ticket}");

    [Fact]
    public void EachPlayerGetsTheirOwnViewAndPredictsFromIt()
    {
        var server = new NetworkAuthority<Cards>(Deal(), 2, Turn, view: Hide);
        var west = server.Join(0);
        var east = server.Join(1);
        Assert.Equal(Deal() with { East = 0, Random = 0 }, server.Snapshot(west).State);
        Assert.Equal(Deal() with { West = 0, Random = 0 }, server.Snapshot(east).State);
        Assert.Equal(Deal(), server.State);

        var client = new NetworkPrediction<Cards>(server.Snapshot(west), Turn);
        Assert.True(client.TryPredict(Press, out var command));
        // The client shows the draw at once and cannot foretell the card.
        Assert.Equal(1, client.State.Drawn);
        server.Submit(west, command);
        server.Submit(east, new(east, 1, Press));
        server.Step();
        Assert.NotEqual(server.State.West, client.State.West);
        Assert.True(client.Reconcile(server.Snapshot(west)));
        Assert.Equal(server.State with { East = 0, Random = 0 }, client.State);
        Assert.Equal(2, client.State.Drawn);
        Assert.Throws<ArgumentOutOfRangeException>(() => server.ViewFor(2));
    }

    [Fact]
    public async Task NoByteThatReachesAPlayerDependsOnWhatIsHidden()
    {
        // Two rooms that differ only in what the west player may not know must look the same on the wire.
        var first = await Listen(Deal());
        var second = await Listen(Deal() with { East = 987654321, Random = 123456789 });
        Assert.Equal(6, first.Count);
        Assert.Equal(first, second);

        static async Task<List<string>> Listen(Cards initial)
        {
            string[] tickets = [Invitation.NewTicket(), Invitation.NewTicket()];
            await using var room = Open(tickets, initial, Hide);
            var heard = new List<string>();
            // The second connection returns to the slot. Its welcome must hide as much as the first.
            for (int join = 0; join < 2; join++)
            {
                using var socket = new ClientWebSocket();
                socket.Options.AddSubProtocol("mantis.1");
                await socket.ConnectAsync(Invite(room, tickets[0]).Address, default);
                Assert.True(Invitation.TryDecode(tickets[0], out var ticket));
                await socket.SendAsync(WebFrames.WriteHello(Policy.BuildId, ticket, view: true), WebSocketMessageType.Binary, true, default);
                var buffer = new byte[256];
                for (int i = 0; i < 3; i++)
                {
                    if (i > 0) for (int tick = 0; tick < 3; tick++) room.Step();
                    using var limit = new CancellationTokenSource(20000);
                    int size = await WebFrames.ReceiveAsync(socket, buffer, limit.Token);
                    Assert.Equal(WebFrames.Header + CardCodec.Size, size);
                    // The identifier of a connection is random.
                    buffer.AsSpan(8, 16).Clear();
                    heard.Add(Convert.ToHexString(buffer.AsSpan(0, size)));
                }
                socket.Abort();
                await WebRoomTests.Until(() => room.Stats.Connected == 0, "slot freed");
            }
            return heard;
        }
    }

    [Fact]
    public async Task AGameWithSecretsRefusesARoomThatWouldSendThem()
    {
        string[] tickets = [Invitation.NewTicket(), Invitation.NewTicket()];
        await using var open = Open(tickets, Deal(), view: null);
        using var careful = new RoomClient<Cards>(Invite(open, tickets[0]), Policy, new CardCodec(), Turn, needsView: true);
        await WebRoomTests.Until(() => careful.Status == RoomStatus.Refused, "refusal");
        Assert.Contains("View", careful.Problem);
        Assert.False(careful.HasState);
        Assert.Equal((1, 0), (open.Stats.ProtocolRejected, open.Stats.Connected));

        // Another build stays another build, whatever it asks for.
        await using var hiding = Open(tickets, Deal(), Hide);
        using var old = new RoomClient<Cards>(Invite(hiding, tickets[0]), Policy with { BuildId = Guid.NewGuid() }, new CardCodec(),
            Turn, needsView: true);
        await WebRoomTests.Until(() => old.Status == RoomStatus.Refused, "other build");
        Assert.Contains("version", old.Problem);

        // A client that does not ask is still told no more than it may know.
        using var plain = new RoomClient<Cards>(Invite(hiding, tickets[1]), Policy, new CardCodec(), Turn);
        await WebRoomTests.Until(() => plain.Step(default), "join");
        Assert.Equal(hiding.ViewFor(1), plain.Confirmed);
        Assert.Equal((0, 2222), (plain.Confirmed.West, plain.Confirmed.East));
    }

    private sealed class CardGame(int end, bool reveal = false) : OnlineGame<Cards>
    {
        public readonly List<Cards> SeenByCompanion = [];
        public override string Title => "Cards";
        public override int Slots => 2;
        public override TransportPolicy Policy => NetworkViewTests.Policy;
        public override IStateCodec<Cards> Codec { get; } = new CardCodec();
        public override Cards Start(int seed) => Deal(end);
        public override Cards Rule(Cards state, int tick, ReadOnlySpan<PlayerCommand> inputs) => Turn(state, tick, inputs);
        public override bool Finished(in Cards state) => state.Over;
        public override NetworkView<Cards>? View =>
            (in state, tick, slot) => reveal && state.Over ? state : Hide(state, tick, slot);
        protected override PlayerCommand Companion(in Cards state, int tick, int slot)
        {
            SeenByCompanion.Add(state);
            return tick == 2 ? Press : default;
        }
        public override Replay<PlayerCommand> CommandReplay { get; } = new([new(1, Press)]);
        public override JsonObject State => [];
        public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => new();
    }

    [Fact]
    public void AloneAPlayerAndTheCompanionsSeeNoMoreThanOnline()
    {
        var game = new CardGame(5, reveal: true);
        var session = new GameSession(game);
        Assert.Equal(Deal(5) with { East = 0, Random = 0 }, game.World);
        for (int i = 0; i < 4; i++) Assert.True(session.Step());
        Assert.Equal((0, 0u, 2), (game.World.East, game.World.Random, game.World.Drawn));
        Assert.Equal(game.World, game.Confirmed);
        Assert.All(game.SeenByCompanion, seen => Assert.Equal((0, 0u), (seen.West, seen.Random)));

        // The rule ran on everything, so the cards are those that an authority deals.
        var expected = Deal(5);
        for (int tick = 1; tick <= 5; tick++)
            expected = Turn(expected, tick, [tick == 1 ? Press : default, tick == 2 ? Press : default]);
        Assert.Equal(expected.West, game.World.West);
        Assert.Equal(expected.East, game.SeenByCompanion[^1].East);
        session.Step();
        Assert.True(game.IsComplete);
        Assert.Equal(expected, game.World);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnOnlineGameEndsOnItsViewOfTheFinalState(bool reveal)
    {
        var host = new CardGame(60, reveal);
        string[] tickets = [Invitation.NewTicket(), Invitation.NewTicket()];
        await using var room = Open(tickets, host.Start(0), host.View);
        var games = tickets.Select(ticket =>
        {
            var game = new CardGame(60, reveal);
            game.Join(Invite(room, ticket).Link);
            return (Game: game, Session: new GameSession(game));
        }).ToArray();
        await WebRoomTests.Play(() => games.All(x => x.Game.IsComplete), at =>
        {
            foreach (var (_, session) in games) session.StepCommand(at % 10 == 0 ? Press : default);
            // The room waits until both are there.
            if (games.All(x => x.Game.Room!.Value.Joins > 0) || room.Tick > 0) room.Step();
        }, "the end");
        for (int slot = 0; slot < 2; slot++)
        {
            Assert.Equal(room.ViewFor(slot), games[slot].Game.Confirmed);
            Assert.Equal(host.Hash(room.ViewFor(slot)), games[slot].Game.Room!.Value.Hash);
            Assert.Equal(reveal, host.Hash(room.State) == games[slot].Game.Room!.Value.Hash);
        }
    }
}
