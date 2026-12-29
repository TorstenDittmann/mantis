**Hands, tools and sleeves**

Follow-up to [the showcase review](2026-12-29-showcase-polish.md) and [#1690](https://github.com/TorstenDittmann/mantis/pull/1690). No roadmap ID.

The Storm’s gloves close over the bar with the thumbs on the near side. The sleeve starts at the heel of the hand and turns back to the elbow. The torch has a separate overhand pose. The light leaves the lens, and the extinguisher lever closes under the palm. Pickup times travel with the checkpoint. The captain bends at the knees to brace. A grip on a post shares depth with the steel ring. On the wide deck the captain can also pull on a safety line when the rail is beyond reach.

| Game | Where to look |
| --- | --- |
| The Storm | Check the first wave at tick 895, carrying and spraying foam at 1920 and 1950, the torch at 2500, the hatch post at 3601 and the mast at 4130. Turn the camera while holding on. |
| Deepglow | Look down the shaft during windup and impact. The lower glove rolls to expose the knuckles and the upper thumb lies across the finger pads. |
| The Expedition and Holdfast | Watch a hand come off the rope and close again, then check both elbows as the climber in Holdfast pulls up over a ledge. |
| The Bridge Wakes and Spanbreaker | The shared rider has padded leather gloves around the bars. Check the rider in the film and in helmet view at speed. |
| Kerfuffle | The drivers lean from the hips as they turn the wheel. Their wrists turn with the rim and the shoulders follow the body. |

The [Storm smoke test](../../tests/storm-smoke.cs) checks the wrist offset from the bar, the direction of the sleeve, the projection of both grips and the spotlight at the torch lens. It samples five replay moments at 16:9 and 9:16. The [Deepglow check](../../samples/Deepglow/Art/rules.cs) follows both hands through a complete swing.

```sh
dotnet run -c Release --file tests/storm-smoke.cs -- --headless
dotnet run -c Release --file samples/Deepglow/Art/rules.cs
```
