# Authenticated multiplayer transport

[`Mantis.Transport`](../src/Mantis.Transport) is an optional .NET 11 library for native clients and headless authorities. It uses TCP with mutual TLS 1.3 through `SslStream`. Reference its project from the host that needs it. The game library, single-player hosts and static browser player have no dependency on it. For players in browsers, the same library has an [encrypted WebSocket transport](online.md) with tickets instead of client certificates. This page covers the mutual TLS transport.

## Run the local integration test

Run `dotnet run tests/secure-relay-smoke.cs` with the .NET 11 SDK on a host that supports TLS 1.3. [SecureRelay](../samples/SecureRelay) creates short-lived test certificates in memory and binds ephemeral ports on IPv4 loopback. It leaves system trust, local keys and public interfaces untouched.

The test connects authorized clients and exercises a missing certificate, an unrelated issuer, a trusted but unregistered certificate, an occupied slot, a wrong server name, incompatible protocols and build IDs, a forged slot, non-finite motion, an oversized frame and an out-of-window tick. The authority checks zero accepted or queued input before stepping, then verifies that the first tick left the score unchanged. Two assigned players fill the input window and score four points. Duplicate commands score nothing. Separate listeners exercise admission, connection, request and timeout limits. This verifies local protocol behavior. It does not establish public deployment readiness or wide-area performance.

## Check the private deployment

[PrivateRelay](../samples/PrivateRelay) exercises the same library between separate authority and player containers on an internal Docker bridge. The [test](../tests/private-relay-smoke.cs) provisions short-lived identities through each process’s own standard input. It replaces the server certificate and client grant together, rejects the retired leaf and verifies that a replacement player can score. It also checks the input window, per-slot rate limit, disconnect cleanup and recovery with a fresh connection ID. Run this test on Linux with Docker.

The supported test configuration is a single-host private bridge with known participants and explicit grants. Capacity across physical hosts, Internet latency, public admission and account enrollment remain unqualified. Treat the fixture as a reproducible verification environment. Its local control pipe drives individual ticks for assertions.

## Host integration

Choose an immutable value type for game state and implement [`IStateCodec<T>`](../src/Mantis.Transport/TransportPolicy.cs) for your game's snapshot format. The same codec can serve several connections concurrently. Return the number of bytes written, validate lengths and values on read, and avoid serializing private game state into a public snapshot. The server sends the full encoded state to each participant. Pass a `view` to the constructor to [hide what a player may not know](online.md#hide-what-a-player-may-not-know). `TlsPlayer` does not check whether the server has one.

```csharp
// The host loads its identity and private CA, then maps known client certificates to slots.
var policy = new TransportPolicy(buildId, MaxSessions: 8, MaxStateBytes: 4096);
await using var server = new TlsAuthority<World>(
    bind, policy, serverIdentity, privateRoot,
    [new ClientGrant(alicePublicCertificate, 0), new ClientGrant(bobPublicCertificate, 1)],
    initial, slots: 2, step: Simulate, codec: codec, window: 12);
```

The listener starts immediately on the explicit `IPEndPoint`. Use `server.EndPoint` for the assigned port. Drive `server.Step()` from the host's scheduler at 60 ticks per second. A client can queue an input, but cannot advance the clock or submit a new state. Never block a tick on a network round trip. Monitor `server.Completion` for listener faults and dispose asynchronously on shutdown. Keep certificates alive until the listener has stopped.

```csharp
using var client = await TlsPlayer<World>.ConnectAsync(
    endpoint, expectedServerDnsName, policy, aliceIdentity, privateRoot, codec, token);
var prediction = new NetworkPrediction<World>(client.Initial, Simulate);
if (prediction.TryPredict(localInput, out var command))
{
    var reply = await client.ExchangeAsync(command, token);
    prediction.Reconcile(reply.Snapshot);
}
```

An accepted receipt means the command entered the authority's queue. The returned snapshot can still precede its tick. Poll the authoritative state with `await client.ExchangeAsync(cancellation: token)` when no command is due, including when the prediction window fills. The client allows one outstanding exchange and returns one snapshot per reply. Keep the request loop independent of rendering. Size the input lead and command frequency for the measured round-trip time. This simple exchange model limits throughput on high-latency links. Reconnect with a fresh prediction after a timeout, cancellation or connection error. Disconnect discards commands still queued for that slot.

## Trust and compatibility

- Use a private certificate authority dedicated to this deployment. Issue separate short-lived server and client identities with the appropriate extended key usage. Server identities need a subject alternative name matching the client's expected DNS name. Provision private keys out of band, keep the CA signing key off the game server, and protect each player's key separately.
- Each side checks the certificate chain against the configured root. The client checks the server name. The authority also checks the SHA-256 fingerprint of the complete client leaf against its grant list. Only one active session may hold a slot. Slot assignment comes exclusively from this list. A reconnect receives a new connection ID.
- The private-CA policy disables issuer downloads and online revocation checks. Rotate short-lived credentials and restart with updated grants to revoke access and close existing connections. This implementation assumes a managed population of known clients. It does not include enrollment, an account service or automated revocation.
- Both ends require TLS 1.3 with ALPN `mantis/1`. Renegotiation and session resumption are disabled. The application hello binds the wire version, [command version](network.md), tick rate (60 per second) and an explicit nonempty build GUID. Change that GUID when simulation rules, content or snapshot encoding become incompatible. This identifier checks compatibility, never provenance.

## Limits and operations

| Policy field | Default | Accepted range | Enforcement |
| --- | ---: | ---: | --- |
| `MaxSessions` | 16 | 1–128 | Concurrent sockets, including pending handshakes |
| `AdmissionsPerSecond` | 16 | 1–256 | Global token bucket before starting TLS |
| `RequestsPerSecond` | 120 | 1–1,024 | Per-slot token bucket, including polls and surviving reconnect |
| `MaxStateBytes` | 16,384 | 1–65,536 | Payload bytes per snapshot, checked before reading the body |
| `HandshakeMs` | 5,000 | 100–60,000 | Connection setup and first snapshot |
| `FrameMs` | 10,000 | 100–60,000 | Idle wait, header, payload and reply together |
| `MaxSessionSeconds` | 3,600 | 1–86,400 | Absolute lifetime after TLS, capped at the earliest identity or root certificate expiry |

A bucket starts full and holds one second of tokens. The authority closes excess connections and rate-limited streams. A request is a four-byte little-endian length followed by either zero bytes for a poll or exactly 72 command bytes. An invalid length closes the session before allocating a payload. Each session reuses one request buffer and one reply buffer. A slow reader can hold one outstanding response until its deadline. The simulation retains at most `slots × window` commands. The [network limits](network.md) cap those parameters at 64 and 256.

Check `server.Stats` for session saturation, admission throttling, handshake failures, unknown grants, busy slots, protocol failures, request limits, timeouts and disconnects. Its `Inputs` counters separate malformed, stale, late, early and duplicate commands. Monitor socket and process resource use separately. Before public use, review the threat model, add external network admission controls and traffic monitoring, test certificate rotation and recovery, and measure latency, capacity and failure behavior on the target hosts.
