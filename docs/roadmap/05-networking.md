# Multiplayer

[Roadmap](../roadmap.md) · [Network API and limits](../network.md) · [Loopback demo](../../samples/Relay)

**Goal.** Two clients converge on a headless authority through lag, packet loss and rejoining. Keep single-player projects and browser reviews independent of a running server.

## Issues

[`NET-01`](https://github.com/TorstenDittmann/mantis/issues/225) · [`NET-02`](https://github.com/TorstenDittmann/mantis/issues/226) · [`NET-03`](https://github.com/TorstenDittmann/mantis/issues/227) · [`NET-04`](https://github.com/TorstenDittmann/mantis/issues/228) · [`NET-05`](https://github.com/TorstenDittmann/mantis/issues/229) · [`NET-06`](https://github.com/TorstenDittmann/mantis/issues/230) · [`NET-07`](https://github.com/TorstenDittmann/mantis/issues/231)

## Limits and next experiment

[Relay](../../samples/Relay) uses a private test protocol on loopback. The test assigns endpoints locally. Its connection IDs distinguish sessions and carry no proof of identity. Keep it on loopback. The optional [mutual TLS transport](../transport.md) uses independent short-lived identities and a versioned handshake. [SecureRelay](../../tests/secure-relay-smoke.cs) exercises it on loopback. The [private bridge deployment](../../samples/PrivateRelay) qualifies known, managed clients on a single Docker host. It verifies rejection, recovery and certificate replacement between separate network namespaces. Internet service, distributed hosts, browser networking and performance across a WAN remain unqualified.
