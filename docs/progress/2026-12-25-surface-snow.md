**Rendering · A surface function decides how much snow lies on it**

Snow cover lay on every upward face, so in Night Parade it also turned faces and the player's own hands white.

- `s.snow` is new in [surface functions](../weather.md#keep-water-and-snow-off-a-surface), next to `s.puddles`. It is 1 at the start and scales the snow cover with its tracks. Skin sets 0.
- A surface that takes no snow also skips the noise and height lookups for it.

Projects need `mantis prepare` to use the field.

`rain-map-smoke` compares ground that takes no snow, half of it and all of it with plain ground, with a track across all three.

```sh
dotnet run tests/rain-map-smoke.cs
```
