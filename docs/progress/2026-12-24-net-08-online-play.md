# NET-08: play one game together from several browsers

**2026-12-24, [NET-08](https://github.com/TorstenDittmann/mantis/issues/538).** Players in browsers and on the desktop can now share one authority.

- `WebAuthority<T>` serves WebSockets over TLS 1.3 with the existing prediction, input window, admission and rate limits. An invitation holds the address and a random ticket for one slot. The authority checks the page's origin, the build ID and the ticket before a player can send input.
- `OnlineGame<T>` makes one class of a game that plays alone, with companions and replays, and online. `mantis play --join` and `index.html#join=` take an invitation. The client keeps its input just ahead of the deadline and returns to its slot after a broken connection.
- [Boules](../../samples/Boules) is a small game for up to four players with a server that records every accepted input.
- `TlsAuthority` shares its accept loop with the new authority. The geometry audit no longer reports styled HUD panels as invalid matrices.

The [guide](../online.md) lists the parts and their limits.

## Checks

- `dotnet run tests/online-smoke.cs`: two Chromium pages and a desktop window played a round over TLS, each through its own relay with 45 to 75 ms one way and 2 to 4% loss. One page was cut off and returned to its slot. A made-up ticket and a page on another site stayed out. All three ended with the authority's hash, and the recorded inputs replayed to it. The same export then played alone without a server, with the desktop's final hash.
- `dotnet test tests/Mantis.Tests -c Release`: all passed, with 21 new tests for the transport.
- `dotnet run tests/secure-relay-smoke.cs` and `dotnet run tests/relay-smoke.cs` passed after the accept loop moved.

## Open

- Everything ran on one machine. Play over the Internet, many rooms on one server, and browsers other than Chromium are untested.
- A WebSocket delays everything behind a lost packet. Datagrams would avoid that and need another transport.
- Pictures of Boules come from software rendering. Its speed on a GPU is unmeasured.
