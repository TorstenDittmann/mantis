# Multiplayer

[Roadmap](../roadmap.md) · [Network API and limits](../network.md) · [Loopback demo](../../samples/Relay)

**Goal.** Two clients converge on a headless authority through lag, packet loss and rejoining. Keep single-player projects and browser reviews independent of a running server.

## Checklist

- [x] `NET-01` Round-trip a versioned command packet. Reject invalid lengths, fields, stale connections, duplicate commands and ticks outside the window. [Packet and authority tests](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-02` Bound prediction history, reconcile each snapshot and reapply only unconfirmed local inputs. [Prediction tests](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-03` Simulate two clients with jitter, loss, redundant input and reconnect. Compare the final state with a replay of accepted commands. [Convergence test](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-04` Exchange commands and authority snapshots over loopback datagrams using independent endpoint bindings. [Loopback test](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-05` Run an original headless authority and two clients as separate processes. Restart one client, reject old packets and compare the final authoritative replay and client hashes. [Relay](../../samples/Relay) and [process test](../../tests/relay-smoke.cs)
- [x] `NET-06` Establish protocol compatibility, transport security, authentication, rate and queue limits for a deployed transport. Demonstrate invalid packets and unauthenticated clients cannot change authoritative state. [Private deployment](../../samples/PrivateRelay), [network and certificate lifecycle test](../../tests/private-relay-smoke.cs) and [loopback limits](../../tests/secure-relay-smoke.cs)
- [x] `NET-07` Run a long loss, reconnect and overload test with bounded memory and actionable diagnostics. Verify offline exports work when the server is unavailable. [50-minute stress test](../../tests/Mantis.Tests/NetworkSoakTests.cs) and [offline browser takeover](../../tests/project-web-smoke.cs)

## Limits and next experiment

[Relay](../../samples/Relay) uses a private test protocol on loopback. The test assigns endpoints locally. Its connection IDs distinguish sessions and carry no proof of identity. Keep it on loopback. The optional [mutual TLS transport](../transport.md) uses independent short-lived identities and a versioned handshake. [SecureRelay](../../tests/secure-relay-smoke.cs) exercises it on loopback. The [private bridge deployment](../../samples/PrivateRelay) qualifies known, managed clients on a single Docker host. It verifies rejection, recovery and certificate replacement between separate network namespaces. Internet service, distributed hosts, browser networking and performance across a WAN remain unqualified.
