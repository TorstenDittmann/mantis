# Kopje

![Boulders piled up in the sand, seen from a few meters away](../../docs/kopje.jpg)

A hill of fifteen stones that are all the same [photo scan](../../docs/scans.md). The camera comes in from 34 meters away until the grain of one stone fills the picture, rests there and goes back. The stones have 1.47 million triangles together. Each part of each stone draws only as many as its size on the screen needs, and the finer levels and sharper textures load on the way.

The close-up shows who made the scan. The line comes from the [credits](../../docs/scans.md#credits) in [`Art/prepare.json`](Art/prepare.json).

From the repository root:

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Kopje --verify --expect-complete
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Kopje
```

| Tick | What to see |
| --- | --- |
| 0 | The whole hill, drawn with coarse levels |
| 240 | The stones in front of it |
| 420 to 540 | The close-up, with the credit |
| 900 | Back at the start |

After a change to `Art/`, run `mantis prepare --project samples/Kopje`. See [CREDITS.md](CREDITS.md) for the source.
