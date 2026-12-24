# Network protocol and sessions

**Covers:** Packet validation, authority, client prediction and reconciliation.

**Read first:** [Online play](../online.md), [Deployment](../../samples/PrivateRelay), [TLS](../transport.md), [Commands](../../src/Mantis.Game/NetworkCommand.cs), [sessions](../../src/Mantis.Game/NetworkSession.cs).

**Checks:** `dotnet run tests/relay-smoke.cs`, [mutual TLS](../transport.md) with `dotnet run tests/secure-relay-smoke.cs`, [loss and overload test](../../tests/Mantis.Tests/NetworkSoakTests.cs) and `dotnet run tests/project-web-smoke.cs` for offline takeover.
