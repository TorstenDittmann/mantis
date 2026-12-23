**SHOW-04 · The Workshop, a room whose light and echo follow the wall**

[Issue #314](https://github.com/TorstenDittmann/mantis/issues/314). [The Workshop](../../samples/Workshop/README.md) is a small instrument maker's room in first person. The player swings the lamp, moves tools with their hands, knocks boards out of the north wall with a hammer and sets them back. One recorded visit of 2,870 ticks does all of it and ends with the room as it was.

It joins live light (LIT-03, LIT-04), rigid bodies with a rope, hinges and hands (PHYS-02), and room acoustics (AUDIO-01). Nothing is baked. The models and photographed surfaces are CC0 files from Poly Haven.

Walls, wood, metal and soil are surface functions of the sample. They read 2K scans with height, walk into the relief and add wear by place. All 36 models keep nearly their full detail. The assets take 44 MB, a web export 58 MB.

One engine fix came with it. `mantis audit` treated the shape data of HUD batches as transforms and reported them as broken. It now checks only that they are finite.

`dotnet run tests/workshop-smoke.cs` on Linux x64 with Lavapipe and SwiftShader in Chromium:

```text
Bounced light in the room: 14.2 closed, 26.8 open, 13.3 closed again of 255
Tick 110: desktop and browser differ by 1.78/255 on average
Tick 415: desktop and browser differ by 1.49/255 on average
Tick 1590: desktop and browser differ by 2.02/255 on average
Tick 1800: desktop and browser differ by 2.74/255 on average
```

`--headless` also checks that every swing of the lamp is smaller than the last, that the echo never jumps between two ticks, and that the echo, the birds and all bodies return to where they were before the first blow. `mantis audit --tick 60` reports no errors or warnings.

## Shader limit found

The lit shader widened the shadow bias of a spot light with its cone, but stopped at a half angle of 45 degrees, so a lamp with a wider cone got shadow acne. The sample uses a point light inside a modelled shade instead. PR 530 has since removed the limit; the lamp keeps the point light, because the shade then casts its own shadow.

## Still open

Before #314 can close: frame times on a real Mac or Windows machine with the [route check](../../tools/routes/workshop.json), and Torsten Dittmann's approval of the look.
