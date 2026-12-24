// Host rounds of boules for players in browsers and on the desktop.
// Usage: dotnet run --project samples/Boules/Server -- --page https://play.example/boules/ --address wss://play.example:4443/ \
//            --certificate fullchain.pem --key privkey.pem [--bind 0.0.0.0:4443] [--players 2] [--seed 0] [--rounds 1] [--record DIR]
//        dotnet run --project samples/Boules/Server -- --replay FILE
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Game;
using Mantis.Transport;
using MantisProject;

var json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
try
{
    var options = new Dictionary<string, string>();
    string[] known = ["page", "address", "certificate", "key", "bind", "players", "seed", "rounds", "record", "replay"];
    for (int i = 0; i < args.Length; i += 2)
        if (!args[i].StartsWith("--") || !known.Contains(args[i][2..]) || i + 1 == args.Length || !options.TryAdd(args[i][2..], args[i + 1]))
            throw new ArgumentException($"Unexpected argument '{args[i]}'. Options: {string.Join(", ", known.Select(k => "--" + k))}.");
    int Number(string name, int fallback) => options.TryGetValue(name, out var text) ? int.Parse(text) : fallback;

    if (options.TryGetValue("replay", out var recording))
    {
        var record = JsonSerializer.Deserialize<Record>(File.ReadAllText(recording), json)!;
        string hash = Hash(Replay(record));
        Console.WriteLine($"{(hash == record.Hash ? "Matches" : "Differs from")} the recording after {record.Ticks} ticks: {hash}");
        return hash == record.Hash ? 0 : 1;
    }

    var bind = IPEndPoint.Parse(options.GetValueOrDefault("bind", "127.0.0.1:0"));
    int players = Number("players", 2), seed = Number("seed", 0), rounds = Number("rounds", 1);
    if (players is < 1 or > Round.MaxPlayers) throw new ArgumentException($"Expected 1 to {Round.MaxPlayers} players.");
    var page = new Uri(options.GetValueOrDefault("page", "http://127.0.0.1:8000/"));
    using var identity = options.TryGetValue("certificate", out var certificate) ? Load(certificate, options.GetValueOrDefault("key")) : null;
    // Each ticket opens one seat for as long as this program runs.
    var tickets = Enumerable.Range(0, players).Select(slot => new TicketGrant(Invitation.NewTicket(), slot)).ToArray();

    using var stop = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
    for (int n = 0; n < rounds && !stop.IsCancellationRequested; n++, seed++)
    {
        var inputs = new List<Input>();
        await using var room = new WebAuthority<Round>(bind, Rules.Terms, identity, [page.GetLeftPart(UriPartial.Authority)], tickets,
            Rules.Start(seed, players), players, Rules.Step, new RoundCodec())
        {
            Stepped = (int tick, in Round round, ReadOnlySpan<PlayerCommand> commands) =>
            {
                if (round.Ended != 0 && round.Ended < tick) return;
                for (int slot = 0; slot < commands.Length; slot++)
                    if (commands[slot] != default) inputs.Add(new(tick, slot, commands[slot]));
            }
        };
        if (n == 0)
        {
            bind = room.EndPoint; // Later rounds use the same port.
            var address = new Uri(options.GetValueOrDefault("address", $"{(identity == null ? "ws" : "wss")}://{(identity == null ? "127.0.0.1" : "localhost")}:{bind.Port}/"));
            foreach (var (ticket, slot) in tickets)
            {
                string link = new Invitation(address, ticket).Link;
                Console.WriteLine($"Player {slot + 1}");
                Console.WriteLine($"  Browser  {page}#join={Uri.EscapeDataString(link)}");
                Console.WriteLine($"  Desktop  {link}");
            }
        }
        Console.WriteLine($"Round {n + 1} waits for its first player.");
        while (room.Stats.Connected == 0 && !stop.IsCancellationRequested) await Task.WhenAny(Task.Delay(50), room.Completion);

        using var over = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        var running = room.RunAsync(over.Token);
        while (room.State.Ended == 0 && !running.IsCompleted) await Task.WhenAny(Task.Delay(100), running, room.Completion);
        // Players leave by themselves once they have the final state.
        for (int i = 0; i < 50 && room.Stats.Connected > 0 && !running.IsCompleted; i++) await Task.Delay(100);
        over.Cancel();
        await running;
        var end = room.State;
        if (end.Ended == 0) break;

        var (winner, points) = Rules.Score(end);
        var record = new Record(seed, players, end.Ended, Hash(end), [.. inputs]);
        if (options.TryGetValue("record", out var folder))
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, $"round-{n + 1}.json"), JsonSerializer.Serialize(record, json));
        }
        Console.WriteLine($"Round {n + 1} ended at tick {end.Ended}. {(winner < 0 ? "Nobody threw" : $"Player {winner + 1} won with {points}")}. State {record.Hash}");
        Console.WriteLine($"Round {n + 1} network: {JsonSerializer.Serialize(room.Stats)}");
    }
    return 0;
}
catch (Exception e) when (e is ArgumentException or FormatException or IOException or JsonException or CryptographicException or UriFormatException or System.Net.Sockets.SocketException)
{
    Console.Error.WriteLine($"boules-server: {e.Message}");
    return 2;
}

static X509Certificate2 Load(string certificate, string? key)
{
    using var pem = X509Certificate2.CreateFromPemFile(certificate, key);
    // TLS on Windows cannot use a key that exists in memory only.
    return X509CertificateLoader.LoadPkcs12(pem.Export(X509ContentType.Pkcs12), null);
}

static string Hash(Round round)
{
    var bytes = new byte[RoundCodec.Size];
    return Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(0, new RoundCodec().Write(round, bytes))));
}

static Round Replay(Record record)
{
    var round = Rules.Start(record.Seed, record.Players);
    var commands = new PlayerCommand[record.Players];
    int next = 0;
    for (int tick = 1; tick <= record.Ticks; tick++)
    {
        Array.Clear(commands);
        for (; next < record.Inputs.Length && record.Inputs[next].Tick == tick; next++) commands[record.Inputs[next].Slot] = record.Inputs[next].Command;
        round = Rules.Step(round, tick, commands);
    }
    return round;
}

/// <summary>What a player did on one tick. Ticks without any input are left out.</summary>
internal sealed record Input(int Tick, int Slot, PlayerCommand Command);
/// <summary>Everything that decides a round, in the order the authority applied it.</summary>
internal sealed record Record(int Seed, int Players, int Ticks, string Hash, Input[] Inputs);
