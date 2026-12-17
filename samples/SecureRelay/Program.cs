using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Mantis.Game;
using Mantis.Transport;

using var root = Certificates.Root("Relay Test CA");
using var foreign = Certificates.Root("Other CA");
using var host = Certificates.Issue(root, "localhost", server: true);
using var west = Certificates.Issue(root, "west");
using var east = Certificates.Issue(root, "east");
using var observer = Certificates.Issue(root, "observer");
using var unknown = Certificates.Issue(foreign, "west");
var codec = new CounterCodec();
var policy = new TransportPolicy(Guid.Parse("f1bd4461-d631-48e1-bb0e-298c388b5272"),
    MaxSessions: 8, AdmissionsPerSecond: 64, HandshakeMs: 10000, FrameMs: 30000);
var rejected = new List<string>();

TlsAuthority<int> Start(TransportPolicy settings) => new(new(IPAddress.Loopback, 0), settings, host, root,
    [new(west, 0), new(east, 1)], 0, 2,
    static (score, _, inputs) => score + (int)inputs[0].MoveX + (int)inputs[1].MoveX, codec, window: 2);

Task<TlsPlayer<int>> Open(TlsAuthority<int> room, X509Certificate2 id, TransportPolicy settings,
    string hostname = "localhost") => TlsPlayer<int>.ConnectAsync(room.EndPoint, hostname, settings, id, root, codec);

async Task Reject(string name, Func<Task> attempt)
{
    try { await attempt(); }
    catch (Exception e) when (e is AuthenticationException or IOException or SocketException or InvalidDataException)
    {
        rejected.Add(name);
        return;
    }
    throw new InvalidOperationException($"Expected rejection of {name}.");
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static async Task Wait(Func<bool> done)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    while (!done()) await Task.Delay(10, timeout.Token);
}

static void Unchanged(TlsAuthority<int> room)
{
    Check(room.State == 0 && room.Tick == 0 && room.Stats.Inputs.Accepted == 0 && room.Stats.Inputs.Queued == 0,
        $"Unexpected input or state change before valid play: {room.Stats}");
}

// Start an authorized connection first so a blanket refusal cannot pass the negative cases.
await using var game = Start(policy);
using var player = await Open(game, west, policy);
Check(player.Initial.Peer.Slot == 0 && player.Initial.Tick == 0, "Wrong initial assignment.");
await Reject("anonymous", () => Probe.Run(game.EndPoint, root, null, policy, "anonymous"));
await Reject("foreign-ca", () => Open(game, unknown, policy));
await Reject("not-granted", () => Open(game, observer, policy));
await Reject("occupied-slot", () => Open(game, west, policy));
await Reject("server-name", () => Open(game, east, policy, "wrong.invalid"));
await Reject("alpn", () => Probe.Run(game.EndPoint, root, east, policy, "alpn"));
await Reject("version", () => Probe.Run(game.EndPoint, root, east, policy, "version"));
await Reject("build", () => Open(game, east, policy with { BuildId = Guid.NewGuid() }));
await Reject("snapshot-budget", () => Open(game, east, policy with { MaxStateBytes = 1 }));
await Wait(() => game.Stats.Connected == 1);
await Probe.Run(game.EndPoint, root, east, policy, "bad-input");
await Wait(() => game.Stats.Connected == 1);
var other = player.Initial.Peer with { Slot = 1 };
var forgery = await player.ExchangeAsync(new NetworkCommand(other, 1, new(MoveX: 1)));
Check(forgery.Receipt == CommandReceipt.WrongPeer, "Slot claim overrode verified certificate.");
var future = await player.ExchangeAsync(new NetworkCommand(player.Initial.Peer, 3, new(MoveX: 1)));
Check(future.Receipt == CommandReceipt.TooEarly, "Out-of-window input entered the queue.");
var denied = game.Stats;
Check(denied.ProtocolRejected >= 3 && denied.Unauthorized == 1 && denied.BusySlot == 1 &&
    denied.Inputs.Invalid == 1 && denied.Inputs.WrongPeer == 1, $"Unexpected rejection counters: {denied}");
Unchanged(game);
game.Step();
Check(game.State == 0, "Rejected input changed the next tick.");

// Fill both bounded queues. Only commands from the two granted certificates may score.
using var second = await Open(game, east, policy);
foreach (var actor in new[] { player, second })
{
    for (int tick = 2; tick <= 3; tick++)
    {
        var command = new NetworkCommand(actor.Initial.Peer, tick, new(MoveX: 1));
        Check((await actor.ExchangeAsync(command)).Receipt == CommandReceipt.Accepted, "Valid command refused.");
        Check((await actor.ExchangeAsync(command)).Receipt == CommandReceipt.Duplicate, "Duplicate accepted.");
    }
}
Check(game.Stats.Inputs.Queued == 4 && game.Stats.Inputs.Capacity == 4, "Unexpected queue size.");
game.Step();
game.Step();
var result = await player.ExchangeAsync();
Check(result.Snapshot.Tick == 3 && result.Snapshot.State == 4 && game.Stats.Inputs.Queued == 0,
    "Authorized clients and authority disagree.");

// Isolate limits from other probes. Session capacity includes handshakes that have not finished.
await using var tight = Start(policy with { MaxSessions = 1, RequestsPerSecond = 1 });
using (var first = await Open(tight, west, policy))
{
    await Reject("session-limit", () => Open(tight, east, policy));
    Check(tight.Stats.Full > 0, "No full-session rejection.");
}
await Wait(() => tight.Stats.Connected == 0);
await Probe.Run(tight.EndPoint, root, east, policy, "flood");
await Wait(() => tight.Stats.RequestLimited > 0);
Unchanged(tight);

await using var deadlines = Start(policy with { HandshakeMs = 500, AdmissionsPerSecond = 1 });
using var silent = new TcpClient(AddressFamily.InterNetwork);
await silent.ConnectAsync(deadlines.EndPoint);
using var extra = new TcpClient(AddressFamily.InterNetwork);
await extra.ConnectAsync(deadlines.EndPoint);
await Wait(() => deadlines.Stats.TimedOut > 0 && deadlines.Stats.AdmissionLimited > 0);
Unchanged(deadlines);

await using var idle = Start(policy with { FrameMs = 500 });
using var inactive = await Open(idle, west, policy);
await Wait(() => idle.Stats.TimedOut > 0 && idle.Stats.Connected == 0);
Unchanged(idle);

await using var expiring = Start(policy with { MaxSessionSeconds = 1 });
using var shortLived = await Open(expiring, west, policy);
await Wait(() => expiring.Stats.TimedOut > 0 && expiring.Stats.Connected == 0);
Unchanged(expiring);

Console.WriteLine(JsonSerializer.Serialize(new
{
    rejected, denied, final = game.Stats, score = result.Snapshot.State, tick = result.Snapshot.Tick,
    sessionLimit = tight.Stats.Full, rateLimit = tight.Stats.RequestLimited,
    admissionLimit = deadlines.Stats.AdmissionLimited, handshakeTimeout = deadlines.Stats.TimedOut,
    frameTimeout = idle.Stats.TimedOut, lifetimeLimit = expiring.Stats.TimedOut
}));

internal sealed class CounterCodec : IStateCodec<int>
{
    public int Write(int state, Span<byte> target)
    {
        BinaryPrimitives.WriteInt32LittleEndian(target, state);
        return sizeof(int);
    }

    public bool TryRead(ReadOnlySpan<byte> payload, out int state)
    {
        state = 0;
        return payload.Length == sizeof(int) && BinaryPrimitives.TryReadInt32LittleEndian(payload, out state);
    }
}
