**A shard of its own for the fog and weather checks, 2026-12-22**

Follows [PR 396](https://github.com/TorstenDittmann/mantis/pull/396), part of [#118](https://github.com/TorstenDittmann/mantis/issues/118).

On the head of PR 396 the `lighting` shard reached its limit of 20 minutes during the rain map check. No check in it had failed. The pipeline cache check took 8.5 minutes on that runner, the doorway fog 4 and the room of dust 2.5.

- The fog, dust, weather, rain map, day and night and water checks now run in a `weather` shard.
- `tests/atmosphere-smoke.cs` repeats draws for timing only for the four frames whose times it prints.

Verification: `dotnet run tests/atmosphere-smoke.cs -- --repeats 3` passes with the same errors as before, and the pull request runs both shards.

Remaining: the pipeline cache check still takes 4 to 8 minutes of the `lighting` shard.

Next action: none for the fog.
