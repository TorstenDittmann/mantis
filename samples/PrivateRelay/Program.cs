using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text.Json;
using Mantis.Transport;

// The deployment test provisions each container over its own local stdin.
// Simulation controls never share the TLS socket or a public port.
if (args is ["issue"])
{
    Identity.Issue();
    return;
}
if (args is not (["authority"] or ["player"]) || !Console.IsInputRedirected ||
    Environment.GetEnvironmentVariable("MANTIS_PRIVATE_TEST") != "1" ||
    Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true")
    throw new InvalidOperationException("Use the isolated PrivateRelay deployment test.");

using var id = Identity.Read();
var codec = new CounterCodec();
var policy = new TransportPolicy(Guid.Parse("35f6c00a-989a-4eaa-ac0e-81f0eaf8585b"),
    MaxSessions: 4, AdmissionsPerSecond: 8, RequestsPerSecond: 8, MaxStateBytes: 4,
    HandshakeMs: 10000, FrameMs: 60000, MaxSessionSeconds: 300);
const int port = 4242;
if (args[0] == "player")
{
    var address = (await Dns.GetHostAddressesAsync("relay", AddressFamily.InterNetwork)).Single();
    if (IPAddress.IsLoopback(address) || id.Grant != null)
        throw new InvalidOperationException("Expected a network peer and a player identity.");
    await Player.Run(id, policy, codec, new(address, port));
    return;
}

var bind = (await Dns.GetHostAddressesAsync(Dns.GetHostName(), AddressFamily.InterNetwork))
    .Single(a => !IPAddress.IsLoopback(a));
await using var game = new TlsAuthority<int>(new(bind, port), policy, id.Leaf, id.Root,
    [new(id.Grant ?? throw new InvalidOperationException("Missing player grant."), 0)],
    0, 1, static (score, _, inputs) => score + (int)inputs[0].MoveX, codec, window: 2);
Console.WriteLine(JsonSerializer.Serialize(new
{
    status = "ready", address = bind.ToString(), certificate = id.Leaf.GetCertHashString(HashAlgorithmName.SHA256),
    grant = id.Grant.GetCertHashString(HashAlgorithmName.SHA256), runtime = Environment.Version.ToString()
}));
while (await Console.In.ReadLineAsync() is string command)
{
    switch (command)
    {
        case "quit": return;
        case "step": game.Step(); break;
        case "stats": break;
        default: throw new InvalidDataException("Unexpected local control.");
    }
    if (game.Completion.IsCompleted)
    {
        await game.Completion;
        throw new InvalidOperationException("Authority stopped listening.");
    }
    Console.WriteLine(JsonSerializer.Serialize(new { tick = game.Tick, score = game.State, stats = game.Stats }));
}
