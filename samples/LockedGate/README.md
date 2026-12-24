# The Locked Gate

[![The seed keeper and the moonwell](../../docs/locked-gate.png)](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/locked-gate/index.html?view=3d)

[Play in 3D](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/locked-gate/index.html?view=3d) · [Play in 2D](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/locked-gate/index.html?view=2d)

Find the gold key, return to the gate and wait for it to open. Move with WASD or the arrow keys, press Space to use the key and press V to switch views. The [replay walkthrough](../../docs/replay.md) changes the gate timing and shows how to pinpoint the first difference.

The [simulation](Game.cs) owns the [map](GateMap.cs), player position and gate schedule. [GateView](GateView.cs) feeds the same state to the pixel-art camera and the floating garden. [Diorama](Diorama.cs) groups the stationary geometry by mesh once. The player, key, lock and particles have their own transforms. The 2D view keeps its hand-drawn sprites.

## Change the garden

The eleven [Sculta sources](Art) and their [compiled meshes](Assets) are original Mantis art under the [MIT license](../../LICENSE). A tile spans one metre. The path surface is at height zero. Place the origin of a freestanding prop at its base so it can sit on any terrace. For the key, keep the origin at the center of its spin.

From the engine checkout, [install the optional modeler](../../docs/sculta.md#edit-a-sample-model), edit a source and run the following commands.

```sh
dotnet run tools/sample_models.cs -- --project LockedGate --write
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll capture --project samples/LockedGate --view 3d --tick 0 --out garden.png
dotnet run tests/native-smoke.cs
```

The [native test](../../tests/native-smoke.cs) checks pickup, the opening gate, repeated capture and keyboard play. It uses the [Linux software rendering setup](../../docs/testing.md#visual-checks-without-hardware-acceleration).
