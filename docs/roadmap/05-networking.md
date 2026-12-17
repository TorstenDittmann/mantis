# Multiplayer

[Roadmap](../roadmap.md) · [Network API and limits](../network.md)

**Goal.** Two clients converge on a headless authority through lag, packet loss and rejoining. Keep single-player projects and browser reviews independent of a running server.

## Checklist

- [x] `NET-01` Round-trip a versioned command packet. Reject invalid lengths, fields, stale connections, duplicate commands and ticks outside the window. [Packet and authority tests](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-02` Bound prediction history, reconcile each snapshot and reapply only unconfirmed local inputs. [Prediction tests](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-03` Simulate two clients with jitter, loss, redundant input and reconnect. Compare the final state with a replay of accepted commands. [Convergence test](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [x] `NET-04` Exchange commands and authority snapshots over loopback datagrams using independent endpoint bindings. [Loopback test](../../tests/Mantis.Tests/NetworkSessionTests.cs)
- [ ] `NET-05` Run an original headless authority and two clients as separate processes. Restart one client, reject old packets and compare the final authoritative replay and client hashes.
- [ ] `NET-06` Establish protocol compatibility, transport security, authentication, rate and queue limits for a deployed transport. Demonstrate invalid packets and unauthenticated clients cannot change authoritative state.
- [ ] `NET-07` Run a long loss, reconnect and overload test with bounded memory and actionable diagnostics. Verify offline exports work when the server is unavailable.

## Limits and next experiment

The current loopback test runs within one process. Connection IDs distinguish sessions. Authentication belongs to a trusted transport. Keep local tests on loopback. For the next experiment, use the existing two-player sled rules, serialize full snapshots with explicit versions, start an ephemeral authority on a loopback port and clean up children on timeout. No external game server is needed.
