**Hide what online players can't see**

An authority sent every player the whole state, so a changed client could show enemies behind walls or the cards in other hands. A game can now say what each player may know, and nothing else leaves the authority.

- `NetworkView<T>` returns the state as one slot may know it. [`NetworkAuthority<T>`](../../src/Mantis.Game/NetworkSession.cs) applies it to every snapshot, so `WebAuthority<T>` and `TlsAuthority<T>` only pass it on. `ViewFor(slot)` returns the same for a server or a test.
- `OnlineGame<T>.View` names the function in the game. Alone, the player and the companions see no more than they would online.
- A game with a view asks for one when it joins. An authority without one refuses it with close code 4002 instead of leaking. The hello of games without a view is unchanged.

See [the guide](../online.md#hide-what-a-player-may-not-know).

`dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~NetworkViewTests` covers two rooms that differ only in hidden values and must send a player the same bytes, also after the player returns. It also covers prediction from a view, the refusal, offline play and the final hash.

No sample uses a view yet. Boules has nothing to hide. The cost of a view with many line-of-sight tests in a full room is not measured. `TlsPlayer` does not ask for a view.
