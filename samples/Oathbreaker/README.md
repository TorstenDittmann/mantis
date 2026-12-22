# Oathbreaker

A third-person sword fighting game in a vampire's castle, in the making. Read the [shared design](DESIGN.md) for the story, the look, the level and who builds what.

The knight's armour is forged from text: `Art/knight/armory.cs` writes [Sculta](../../docs/sculta.md) plates, compiles them, and measures edges, hollows and shadow for the shader that wears the steel.

```sh
dotnet run samples/Oathbreaker/Art/recipes.cs
mantis prepare --project samples/Oathbreaker
mantis play --project samples/Oathbreaker
```
