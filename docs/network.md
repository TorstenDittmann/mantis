# Authoritative multiplayer ticks

[`NetworkAuthority<TState>` and `NetworkPrediction<TState>`](../src/Mantis.Game/NetworkSession.cs) run the same deterministic game rules on a headless authority and a predicting client. They accept [player commands](../src/Mantis.Game/PlayerCommand.cs) and leave transport, authentication and world serialization to the project. Ordinary games, headless replays and static reviews need no server.

## Run a shared rule

This example moves a marker by the combined input of two players. The first client predicts its own motion. The server also sees the other player's move, so its first snapshot corrects the prediction.

```csharp
using Mantis.Game;

static int Move(int marker, int tick, ReadOnlySpan<PlayerCommand> players) =>
    marker + (int)players[0].MoveX + (int)players[1].MoveX;

var server = new NetworkAuthority<int>(initial: 0, slots: 2, step: Move, window: 24);
var a = server.Join(0);
var b = server.Join(1);
var client = new NetworkPrediction<int>(server.Snapshot(a), Move);

if (!client.TryPredict(new PlayerCommand(MoveX: 1), out var command))
    throw new InvalidOperationException("Prediction unavailable.");

var predicted = client.State; // 1
server.Submit(a, command);
server.Submit(b, new NetworkCommand(b, 1, new PlayerCommand(MoveX: -1)));
server.Step();
client.Reconcile(server.Snapshot(a));
var confirmed = client.State; // 0
```

Use an immutable value type for `TState`. Struct copies still share nested arrays and objects. Keep mutable presentation, audio, storage and networking outside the rule because reconciliation can execute a tick several times. Include the simulation's random generator state in the snapshot if it affects future rules. Access each instance on a single simulation thread.

## Drive the authority and client

1. The authority assigns an authenticated connection a free slot with `Join`. Send that client's initial snapshot over a trusted channel. Tick zero is the initial state. Each connection gets a new identifier, including on rejoin.
2. At 60 Hz, predict a few ticks ahead of the server to allow for transit time. The client predicts neutral remote input. Send each new command with its target tick. For redundancy, `CopyPending` fills a caller-provided span with the most recent outstanding commands, oldest first. Sending the last three commands tolerates some dropped packets.
3. On the server, look up the sender from the authenticated connection, independently of the packet. Call `Submit(sender, command)`. The first valid input for each slot and tick wins. Receipts distinguish duplicates, late or early input, invalid values and stale or mismatched peers. Call `Step()` once per fixed tick, even when input is missing.
4. The authority gives the rule one command per slot in stable slot order. Missing and disconnected players receive neutral input. `MissingMask` sets bit `i` for each connected slot that missed its deadline. Copy `LastInputs` before the next step for deterministic replay of the accepted history.
5. Return full snapshots periodically. `Reconcile` ignores old, duplicate or mismatched snapshots. A newer snapshot finalizes every tick through its timestamp, including any lost commands. Prediction resumes from the corrected state by replaying pending local commands. When the server has advanced beyond the client's history, the client moves directly to that snapshot.
6. Call `Leave` on disconnect or timeout. Pending commands for that slot are cleared. After authenticating a returning player, join the reserved slot again and create a fresh prediction from a full snapshot. The project owns player identity and what remains in the world while disconnected.

## Limits and transport contract

- Each room supports 1–64 slots and a window of 1–256 ticks per slot, default 32. The server accepts only ticks in `(Tick, Tick + Window]`. A full prediction window makes `TryPredict` return false until the next snapshot. Invalid input also returns false. No command is silently evicted. Rotate sessions before exhausting 32-bit positive ticks.
- [`NetworkCommand`](../src/Mantis.Game/NetworkCommand.cs) version 1 uses exactly 72 bytes per command. `Write` fills an exact-size span. `TryRead` rejects malformed data. Receive with room for at least one extra byte to detect oversized datagrams. The header contains `MNC`, version 1, slot and absolute-look flag, followed by three little-endian 16-bit button masks, a little-endian 32-bit tick, a 16-byte UUID in network order and five little-endian doubles for movement, look and lean. Movement and lean use `[-1, 1]`, look uses `[-2π, 2π]` radians and only the twelve defined button bits are accepted.
- Before connecting, agree on the command protocol, game build, world content, tick rate and snapshot schema. Bound packet lengths and queues, validate state ranges before constructing snapshots and impose game-specific limits on movement, firing, aiming and interactions. The engine trusts the authority's accepted state.
- A connection identifier prevents accidental reuse across joins. It does not authenticate a sender. Before exposing a service, use authenticated encrypted transport with replay protection, connection limits, per-peer rate limits, timeouts and authorization for joining a slot. A browser needs a browser-compatible transport. The library opens no sockets.

## Verify locally

Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~NetworkSessionTests`. The [tests](../tests/Mantis.Tests/NetworkSessionTests.cs) use two winches pulling a shared sled. A deterministic 120-tick run delays and drops commands and snapshots, resends recent inputs, disconnects one client and rejoins it. Both clients must converge to the same state as a replay of accepted inputs. A separate UDP test binds ephemeral ports to IPv4 loopback only, sends both clients' commands and returns a game-specific snapshot. These are local correctness checks. Deployment security, wide-area performance and browser transport require separate testing.
