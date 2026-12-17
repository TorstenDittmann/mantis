using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Relay;

try
{
    switch (args)
    {
        case ["authority", var path]: Authority(path); break;
        case ["replay", var path]: Replay(path); break;
        case ["client", var port, var slot]: Client(int.Parse(port), int.Parse(slot), null); break;
        case ["client", var port, "1", var delayed]: Client(int.Parse(port), 1, delayed); break;
        default: throw new ArgumentException("Expected authority LOG, replay LOG or client PORT SLOT [DELAYED_PACKET].");
    }
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"Relay: {error.Message}");
    return 1;
}

static void Report(object value)
{
    Console.WriteLine(JsonSerializer.Serialize(value));
    Console.Out.Flush();
}

static void Authority(string path)
{
    using var history = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write));
    history.WriteLine("""{"format":"relay/1"}""");
    var room = new NetworkAuthority<Sled>(default, Wire.Slots, Sled.Step, Wire.Window);
    var links = new TcpClient?[Wire.Slots];
    var peers = new NetworkPeer[Wire.Slots];
    using var listener = new TcpListener(IPAddress.Loopback, 0);
    listener.Start(backlog: 2);
    Report(new { port = ((IPEndPoint)listener.LocalEndpoint).Port, pid = Environment.ProcessId });

    void Join()
    {
        using var limit = new CancellationTokenSource(Wire.TimeoutMs);
        var socket = listener.AcceptTcpClientAsync(limit.Token).AsTask().GetAwaiter().GetResult();
        var stream = Wire.Configure(socket);
        int slot = stream.ReadByte();
        if ((uint)slot >= links.Length || links[slot] != null)
        {
            socket.Dispose();
            throw new InvalidDataException($"Invalid or occupied slot {slot}.");
        }
        links[slot] = socket;
        peers[slot] = room.Join(slot);
        Wire.Send(stream, room.Snapshot(peers[slot]));
    }

    int idleTicks = 0;
    CommandReceipt? stale = null;
    try
    {
        Join();
        Join();
        while (room.Tick < Sled.Finish)
        {
            if (room.Tick == Sled.Rejoin)
            {
                var retired = peers[1];
                Join();
                // The old command still targets the next valid tick. Only its connection is stale.
                var old = Wire.ReadCommand(links[1]!.GetStream()) ?? throw new EndOfStreamException();
                if (old.Peer != retired || old.Tick != room.Tick + 1)
                    throw new InvalidDataException("Expected the retired connection's delayed packet.");
                stale = room.Submit(peers[1], old);
                if (stale != CommandReceipt.WrongPeer) throw new InvalidDataException("Stale packet was accepted.");
            }
            for (int slot = 0; slot < links.Length; slot++)
            {
                if (links[slot] is not { } socket) continue;
                if (Wire.ReadCommand(socket.GetStream()) is not { } command)
                {
                    if (slot != 1 || room.Tick != Sled.Disconnect || !room.Leave(peers[slot]))
                        throw new EndOfStreamException($"Unexpected disconnect at tick {room.Tick} for slot {slot}.");
                    socket.Dispose();
                    links[slot] = null;
                    continue;
                }
                var receipt = room.Submit(peers[slot], command);
                if (receipt != CommandReceipt.Accepted || command.Tick != room.Tick + 1)
                    throw new InvalidDataException($"Unexpected command at tick {room.Tick + 1}, slot {slot}, {receipt}.");
            }
            room.Step();
            if (room.MissingMask != 0) throw new InvalidDataException($"Missing live input at tick {room.Tick}.");
            if (links[1] == null) idleTicks++;
            history.WriteLine(new JsonObject
            {
                ["tick"] = room.Tick, ["west"] = room.LastInputs[0].ToJson(), ["east"] = room.LastInputs[1].ToJson()
            }.ToJsonString());
            for (int i = 0; i < links.Length; i++)
                if (links[i] is { } link) Wire.Send(link.GetStream(), room.Snapshot(peers[i]));
        }
        history.Flush();
        Report(new { tick = room.Tick, hash = room.State.Hash(room.Tick), idleTicks, stale = stale.ToString() });
    }
    finally
    {
        foreach (var link in links) link?.Dispose();
    }
}

static void Client(int port, int slot, string? delayed)
{
    if (slot is < 0 or >= Wire.Slots) throw new ArgumentException("Expected slot 0 or 1.");
    using var socket = new TcpClient(AddressFamily.InterNetwork);
    socket.Connect(IPAddress.Loopback, port);
    var stream = Wire.Configure(socket);
    stream.WriteByte((byte)slot);
    var initial = Wire.Receive(stream, slot);
    var player = new NetworkPrediction<Sled>(initial, Sled.Step);
    if (initial.Tick != (delayed == null ? 0 : Sled.Rejoin))
        throw new InvalidDataException("Unexpected join tick.");
    if (delayed != null)
    {
        var packet = Convert.FromBase64String(delayed);
        if (packet.Length != NetworkCommand.Size) throw new InvalidDataException("Invalid delayed packet.");
        stream.Write(packet);
    }

    Span<NetworkCommand> pending = stackalloc NetworkCommand[Wire.Window];
    Span<byte> bytes = stackalloc byte[NetworkCommand.Size];
    bool retire = slot == 1 && delayed == null;
    int corrections = 0;
    while (player.ConfirmedTick < (retire ? Sled.Disconnect : Sled.Finish))
    {
        int target = Math.Min(Sled.Finish, player.ConfirmedTick + 4);
        while (player.Tick < target)
            if (!player.TryPredict(Sled.Drive(slot, player.Tick + 1), out _))
                throw new InvalidOperationException("Prediction window full.");
        int count = player.CopyPending(pending);
        if (count == 0) throw new InvalidOperationException("No pending commands.");
        pending[0].Write(bytes);
        stream.Write(bytes);
        var before = player.State;
        var frame = Wire.Receive(stream, slot);
        if (frame.Tick != player.ConfirmedTick + 1 || !player.Reconcile(frame))
            throw new InvalidDataException($"Unexpected snapshot at tick {frame.Tick}.");
        if (player.State != before) corrections++;
    }
    string? inFlight = null;
    if (retire)
    {
        // Hand the test harness a packet to delay across the process restart.
        new NetworkCommand(player.Peer, Sled.Rejoin + 1, new(MoveY: 1, Pressed: PlayerButtons.Use)).Write(bytes);
        inFlight = Convert.ToBase64String(bytes);
    }
    Report(new { slot, pid = Environment.ProcessId, joined = initial.Tick, tick = player.ConfirmedTick, corrections,
        connection = player.Peer.Connection, hash = retire ? null : player.State.Hash(player.Tick), inFlight });
}

static void Replay(string path)
{
    using var file = File.OpenRead(path);
    if (file.Length > 1024 * Sled.Finish) throw new InvalidDataException("Oversized history.");
    using var history = new StreamReader(file);
    if (JsonNode.Parse(history.ReadLine() ?? throw new EndOfStreamException())?["format"]?.GetValue<string>() != "relay/1")
        throw new InvalidDataException("Expected relay/1 history.");
    var state = new Sled();
    var commands = new PlayerCommand[Wire.Slots];
    for (int tick = 1; tick <= Sled.Finish; tick++)
    {
        var row = JsonNode.Parse(history.ReadLine() ?? throw new EndOfStreamException(),
            documentOptions: new() { AllowDuplicateProperties = false })!.AsObject();
        if (row["tick"]!.GetValue<int>() != tick) throw new InvalidDataException($"Expected tick {tick}.");
        commands[0] = PlayerCommand.Parse(row["west"]);
        commands[1] = PlayerCommand.Parse(row["east"]);
        state = Sled.Step(state, tick, commands);
    }
    if (history.ReadLine() != null) throw new InvalidDataException("Extra history after final tick.");
    Report(new { tick = Sled.Finish, hash = state.Hash(Sled.Finish) });
}
