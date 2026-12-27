# One file for each place

A new place, or anything else that is met at one spot of the open island, plugs into the game here and nowhere else.

1. Open the file of your place, or write one like the others and put its name into the list in `All.cs`.
2. Fill in what yours has, all of it is optional: `Solids`, `Open` (no trees), `Bare` (no grass), `Dig` (the shape of the land), `Tick`, `Forget`, `Handles`, `Asks`, `Choices`, `Hands`, `Warm`, `Mouth` (where a voice comes from), `Thought` (on the map), `Lid`, `Draw`, `Parts` (made while one is still far away) and `Stage` (`NIGHT_STAGE=id:word`).
3. Give it a `Reach` in metres, so that it costs nothing while one is elsewhere.

`Isle.cs` (`Shape`, `Whole`), `World.cs`, `Homestead.cs`, `Forest.cs`, `Woods.cs`, `Plans.cs`, `Voices.cs` and `Riddle.cs` ask this list. Do not add lines for a new place there.
