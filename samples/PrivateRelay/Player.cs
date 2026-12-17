using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;
using Mantis.Game;
using Mantis.Transport;

internal static class Player
{
    public static async Task Run(Identity id, TransportPolicy policy, IStateCodec<int> codec, IPEndPoint endpoint)
    {
        const string host = "relay";
        TlsPlayer<int>? session = null;

        Task<TlsPlayer<int>> Connect(TransportPolicy settings) =>
            TlsPlayer<int>.ConnectAsync(endpoint, host, settings, id.Leaf, id.Root, codec);

        void Close()
        {
            session?.Dispose();
            session = null;
        }

        async Task<object> Admit(string command)
        {
            try
            {
                if (command == "open")
                {
                    var player = await Connect(policy);
                    Close();
                    session = player;
                    var frame = player.Initial;
                    return new { status = "open", tick = frame.Tick, score = frame.State, connection = frame.Peer.Connection };
                }
                if (command == "build")
                {
                    using var unexpected = await Connect(policy with { BuildId = Guid.NewGuid() });
                }
                else
                    await Probe.Run(endpoint, id.Root, command == "anonymous" ? null : id.Leaf, policy, command, host);
            }
            catch (Exception e) when (e is AuthenticationException or IOException or SocketException or InvalidDataException)
            {
                return new { status = "denied" };
            }
            throw new InvalidOperationException($"Unexpected welcome for {command}.");
        }

        async Task<object> Poll(bool rate)
        {
            if (!rate && session == null) return new { status = "closed" };
            var player = session ?? throw new InvalidOperationException("Open a session before testing the rate limit.");
            try
            {
                // The isolated fixture grants eight requests per second.
                for (int i = 0; i < 24; i++)
                {
                    var frame = (await player.ExchangeAsync()).Snapshot;
                    if (!rate) return new { status = "snapshot", tick = frame.Tick, score = frame.State };
                }
            }
            catch (Exception e) when (e is IOException or SocketException)
            {
                Close();
                return new { status = "closed" };
            }
            throw new InvalidOperationException("The relay allowed all 24 polls.");
        }

        static void Reply(object value) => Console.WriteLine(JsonSerializer.Serialize(value));
        Reply(new { status = "ready" });
        try
        {
            while (await Console.In.ReadLineAsync() is { } line)
            {
                var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                switch (fields)
                {
                    case ["open" or "build" or "anonymous" or "version"]:
                        Reply(await Admit(fields[0]));
                        break;
                    case ["bad-input"]:
                        // The probe must read an Invalid receipt before the connection closes.
                        await Probe.Run(endpoint, id.Root, id.Leaf, policy, "bad-input", host);
                        Reply(new { status = "rejected" });
                        break;
                    case ["queue", var number] when int.TryParse(number, out int tick) && tick > 0:
                        var player = session ?? throw new InvalidOperationException("Open a session before queuing input.");
                        var result = await player.ExchangeAsync(new NetworkCommand(player.Initial.Peer, tick, new(MoveX: 1)));
                        var receipt = result.Receipt ?? throw new InvalidDataException("Missing command receipt.");
                        Reply(new { status = receipt.ToString(), tick = result.Snapshot.Tick, score = result.Snapshot.State });
                        break;
                    case ["poll" or "rate"]:
                        Reply(await Poll(fields[0] == "rate"));
                        break;
                    case ["close"]:
                        Close();
                        Reply(new { status = "closed" });
                        break;
                    case ["quit"]:
                        return;
                    default:
                        throw new InvalidDataException("Unknown player command or invalid arguments.");
                }
            }
        }
        finally { Close(); }
    }
}
