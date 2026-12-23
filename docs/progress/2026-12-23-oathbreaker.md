**Oathbreaker, a sword fighting game in a vampire's castle, December 23, 2026.**

[Oathbreaker](../../samples/Oathbreaker/README.md) is a complete third-person game: a title, a pass in the snow, a besieged ward, a way over the walls and one through the cellars, a chapel, a great hall whose pillars and vault come down, a lord who fights in three parts, two endings and credits. It has no roadmap item. Torsten asked for it directly, with the wish that every model and movement is made in the repository.

Everything in it is written as text and code. [Sculta](../sculta.md) forges the armour, weapons and furnishings, small C# tools bake them, weave the cloth and compose the score, and the castle is laid stone by stone when the game starts. The [shared design](../../samples/Oathbreaker/DESIGN.md) says how the pieces fit.

It leans on skinned meshes with three levels of detail, cloth over moving bodies with a surface function of its own, a level that breaks under the player and stays broken, fog and moonlight in every room, music that follows the fight, and checkpoints saved in the player's profile.

```sh
dotnet run --file samples/Oathbreaker/Art/recipes.cs
dotnet run --project src/Mantis.Cli -- prepare --project samples/Oathbreaker
dotnet run --project src/Mantis.Cli -- run --project samples/Oathbreaker --verify
dotnet run -c Release --file samples/Oathbreaker/Art/story/walk.cs -- down-brisk
dotnet run -c Release --file samples/Oathbreaker/Art/story/walk.cs -- up-brisk
dotnet run -c Release --file samples/Oathbreaker/Art/story/looks.cs -- down-brisk 30
```

A test player that presses the buttons of a gamepad finishes both ways on Linux x64, without the cutscenes: through the cellars in about five minutes, over the walls in five to seven, with no death or one. The visual checks play both ways and also start a second game at every place that the first one saved. The last command plays the game again and fails at every moment that needs a shader which `Game.Looks` did not prepare. All 128 are ready before the title appears.

The game also asked for six changes in the engine. `Assets.ReleaseRig` [lets go of a rig](../mesh-memory.md) once its meshes exist. Buffers and images go straight to the GPU's staging memory instead of waiting in a second copy, which took the game in the browser from 2,027 MB of WebAssembly memory to 1,181 MB. [Exported models and environments](../assets.md) are stored in an order that packs a third smaller. A [preparation recipe](../preparation.md) says which sounds stream, so a spoken line starts within a millisecond instead of holding a frame for up to 15. And [rigid bodies](../physics.md) compare the edges of two stones four pairs at a time and stop a sweep as soon as the way is clear. A pile of 210 falling stones takes 2.0 ms a tick instead of 3.1, its worst hundredth 4.8 ms instead of 9.5, and every stone ends in exactly the same place. A search for a [way](../navigation.md) keeps its working memory and what it knows of corners, so a fight among falling pillars no longer waits for the garbage collector: one tick in a hundred there takes 17 ms instead of 51, and the worst 28 instead of 102, on a shared cloud machine.

[The release page](../../samples/Oathbreaker/Web/release.cs) puts the game into the whole window behind a curtain of its own.

In headless Chromium with a software renderer the page loads, takes its keys from the title into the opening film and captures the mouse.

Not tested: frame rates on a real GPU, a physical gamepad, Windows, phones, and how the mix sounds on speakers.
