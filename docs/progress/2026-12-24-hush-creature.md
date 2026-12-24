**SHOW-04 · Hush: you are what lives in the house**

Follow-up to [issue #314](https://github.com/TorstenDittmann/mantis/issues/314) and [the first version](2026-12-24-show-04-hush.md). Torsten liked the look and not the game, and chose to play the creature. [Hush](../../samples/Hush/README.md) keeps the house and changes everything that happens in it: eight men come in three visits with lanterns that burn, and the player crawls over walls and ceilings and takes them from the dark.

- `Shell.cs` is one surface of floors, walls, ceilings and stairs that a body with claws holds on to.
- `Men/` has the men: what they see, hear, fear, say and do. `Men/Cast.cs` gives them bodies that turn into ragdolls (PHYS-02).
- 188 recorded lines and cries come from an open speech model that got each voice as a description in words. `Art/voices` records, cuts and levels them.
- After a defeat the same visit begins again, and whoever was taken stays taken.

`dotnet run tests/hush-smoke.cs` on Linux x64 with Lavapipe, and SwiftShader in Chromium:

```text
All rules hold.
Mean brightness: 79.4 by the candles, 47.1 after they went out of 255. Red to blue: 1.44 at night, 1.62 in the morning, both in the hall
Tick 7040: desktop and browser differ by 1.21/255 on average
Tick 11182: desktop and browser differ by 0.65/255 on average
```

The browser replays the night to the last bit. The comparison first failed on the 12th digit of an angle, because `Math.Atan2` differs between .NET on a desktop and in WebAssembly. `Exact.cs` has its own now.

48 automatic players all reached the morning, half of them within 6 minutes and with 5 defeats. They see through no walls, but they never get lost, so a person takes longer.

## Still open

- No frame times on a real graphics card yet. A picture has 2 to 9 million triangles.
- The voices were checked with a speech recognizer and not by an ear.
- Torsten Dittmann's approval of the game.
