**SHOW-04 · The Workshop, a room whose light and echo follow the wall**

[Issue #314](https://github.com/TorstenDittmann/mantis/issues/314). [The Workshop](../../samples/Workshop/README.md) is a small instrument maker's room in first person. The player swings the lamp, moves tools with their hands, knocks boards out of the north wall with a hammer and sets them back. One recorded visit of 2,870 ticks does all of it and ends with the room as it was.

It joins live light (LIT-03, LIT-04), rigid bodies with a rope, hinges and hands (PHYS-02), and room acoustics (AUDIO-01). Nothing is baked. The models and photographed surfaces are CC0 files from Poly Haven.

One engine fix came with it. `mantis audit` treated the shape data of HUD batches as transforms and reported them as broken. It now checks only that they are finite.

`dotnet run tests/workshop-smoke.cs` on Linux x64 with Lavapipe and SwiftShader in Chromium:

```text
Bounced light in the room: 17.9 closed, 35.3 open, 17.1 closed again of 255
Tick 110: desktop and browser differ by 0.67/255 on average
Tick 415: desktop and browser differ by 0.69/255 on average
Tick 1590: desktop and browser differ by 0.97/255 on average
Tick 1800: desktop and browser differ by 1.52/255 on average
```

`--headless` also checks that every swing of the lamp is smaller than the last, that the echo never jumps between two ticks, and that the echo, the birds and all bodies return to where they were before the first blow. `mantis audit --tick 60` reports no errors or warnings.

## Shader limit found

The lit shader widens the shadow bias of a spot light with its cone, but stops at a half angle of 45 degrees (`footprint *= min(1., tan(outer))` in `lit.frag` and `lit.wgpu.frag`). A lamp with a wider cone gets shadow acne. The sample uses a point light inside a modelled shade instead, which costs six shadow views where a spot costs one.

## Still open

Before #314 can close: frame times on a real Mac or Windows machine with the [route check](../../tools/routes/workshop.json), and Torsten Dittmann's approval of the look.
