**The impostor check takes less than half as long, 2026-12-22**

Follows [PR 405](https://github.com/TorstenDittmann/mantis/pull/405), part of [LAND-02](https://github.com/TorstenDittmann/mantis/issues/282).

On the head of PR 405 the `geometry` shard reached its limit of 20 minutes. No check in it had failed, but the new impostor check took 9 of them. The test's browser build interprets C#, and each of its three modes opened a page that baked the tree again, for about 100 seconds each.

- `tests/impostor-smoke.cs` now draws all modes on one page and in one process per host, so each bakes once.
- `Impostor.Bake` reads each mesh's vertices and indices once instead of for every triangle, which could expand a [compressed copy](../mesh-memory.md) again and again.

Verification: `dotnet run tests/impostor-smoke.cs` passes with the same numbers as before, in 2:21 instead of 5:56 minutes on four cores.

Remaining: the `post` shard also reached 20 minutes on some runners, during the After the Rain check.
