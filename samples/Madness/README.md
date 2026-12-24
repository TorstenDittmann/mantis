# At the Mountains of Madness

A first-person horror and action game that plays the whole of H. P. Lovecraft's story in fourteen chapters. It is being built. All chapters can be played from start to end as grey boxes, and the pieces that replace them are described in [DESIGN.md](DESIGN.md).

| Keyboard and mouse | Gamepad | Action |
| --- | --- | --- |
| W A S D, mouse | Left and right stick | Walk and look |
| Left button, right button | RT, LT | Fire or strike, aim |
| R | X | Load |
| V | D-pad up | Next weapon |
| F | Y | Use, help, take |
| Shift | L3 | Run |
| C or Ctrl | B | Crouch and crawl |
| Space | A | Jump, climb |
| X | D-pad down | Torch |

From the repository root, play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run samples/Madness/Art/recipes.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll prepare --project samples/Madness
dotnet run samples/Madness/Art/recipes.cs -- packs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Madness
```

The page for players has its own curtain in [Web](Web). After the same preparation, `dotnet run samples/Madness/Web/release.cs -- artifacts/madness` builds it. It needs the `wasm-tools` workload.

`dotnet run samples/Madness/Art/play.cs` plays all chapters without a picture, by their goals, and reports how long each beat takes and where the player gets stuck.
