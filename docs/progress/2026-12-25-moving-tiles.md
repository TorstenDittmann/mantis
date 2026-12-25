**Rendering · Temporal anti-aliasing leaves out its tile step while the camera moves**

The [motion tiles](../temporal-antialiasing.md#how-it-is-drawn) save a still picture many searches, but a moving picture hardly searches. There the step cost 0.2 ms on an RTX 5050 laptop at 1080p. No Man's Village sent a patch that leaves it out whenever the camera's matrix changes, and measured 0.92 ms for anti-aliasing instead of 1.13.

This version leaves it out when the camera moves points 10 units away by a quarter pixel or more, the motion from which on no pixel searches. A camera that only breathes keeps the tiles.

Whole frames on the software driver at 1280 × 720 in HDR, middle of three runs with 40 frames each:

| | Before | On any change of the camera | Now |
| --- | ---: | ---: | ---: |
| Nothing moves | 126 ms | 116 ms | 124 ms |
| The camera sways by 0.0004 units | 122 ms | 187 ms | 117 ms |
| The camera walks forward | 107 ms | 94 ms | 89 ms |
| The camera walks sideways | 111 ms | 92 ms | 93 ms |

Nothing differs between the three in the first row, so differences of 10 ms are noise. The pictures are the same bit for bit before and after, also in 8-bit color and at 75% scale.

```sh
dotnet test tests/Mantis.Tests --filter "FullyQualifiedName~TemporalTests"
dotnet run tests/temporal-smoke.cs
```

Not measured: this version on a graphics card.
