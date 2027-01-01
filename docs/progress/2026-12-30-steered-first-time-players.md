**2026-12-30: Players who can steer, and ropes on the Arkham.** No roadmap issue yet. It continues [the first-time players](2026-12-29-first-time-players.md). Two of them tried a scratch copy of [Madness](../../samples/Madness) that returned its goal. Both got lost in the first boat, because they pushed to where they wanted to go, and a boat goes where its bow points. That finding was wrong: the player was at fault and not the game.

The [player](../../src/Mantis.Headless/FirstTimer.cs) now notices when it is carried somewhere else than it pushes for eight seconds and gets no closer. It then holds ahead, steers its course to the goal, finds out which way the tiller works, and backs off when it runs aground. A test has a bay with two lamps, once with each kind of tiller.

In Madness one of two players now rows through the first gap, saves the man in the water and gets lost at "Along the ice, but not too near". The other one still gets lost before the gap. Neither knows that the oars have to come in at a narrow place, so this says nothing about the game yet.

The same playtest reported vertices without a position on the ship. A rope that makes a full ring ends where it begins, so [`Shape.Tube`](../../samples/Madness/Ice/Shape.cs) had no direction for it. The lashings of the sails and the coils at the rail were never drawn.

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FirstTimerTests|PlaytestTests"
```

One look at Madness takes a player about 250 ms on the machine that tested it, because the picture on the processor goes through every triangle. In the usual 40 seconds a player gets less than a minute of that game. The runs above had 20 minutes.

Next: return the goal from the showcase games, and give players of large games more time.
