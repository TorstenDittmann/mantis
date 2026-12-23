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

A test player that presses the buttons of a gamepad finishes both ways on Linux x64: through the cellars in seven and a half minutes with three deaths, over the walls in 13:44 with six. The last command plays the game again and fails at every moment that needs a shader which `Game.Looks` did not prepare.

[The release page](../../samples/Oathbreaker/Web/release.cs) puts the game into the whole window behind a curtain of its own.

Not tested: frame rates on a real GPU, a physical gamepad, Windows, phones, and how the mix sounds on speakers.
