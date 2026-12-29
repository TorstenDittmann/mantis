**Hands, tools and sleeves**

Follow-up to [the showcase review](2026-12-29-showcase-polish.md) and [#1690](https://github.com/TorstenDittmann/mantis/pull/1690). No roadmap ID.

In [#1692](https://github.com/TorstenDittmann/mantis/pull/1692), the captain keeps the medicine below view once it leaves the bridge. The dose counter shows how much is left. The right hand supports the torch from underneath, thumb forward on the switch. The beam follows the lens as the wrist catches up with a turn. The extinguisher’s upper lever moves with the palm while the fingertips stay hooked under the fixed handle. When bracing, the captain bends at the knees, leans forward and reaches over the steel ring. The sleeve bends at the elbow. A safety line serves the wider stretch of deck beyond arm’s reach.

| Game | Where to look |
| --- | --- |
| The Storm | Check the open deck at tick 680, the first wave at 895, the extinguisher lift from 1920 to 1950, the turn from 2500 to 2580, the hatch post at 3601 and the mast at 4130. Turn the camera while holding on. |
| Deepglow | The lower hand draws the butt in first. The upper glove slides along the shaft on the downswing. Watch both elbows absorb the hit and the upper hand return during recovery. |
| The Expedition | Watch the weight shift with each pull on the rope. Check both palms as the climber presses down to clear the lip at tick 4192. |
| Holdfast | Check the arm swing at a run, then the alternate hand plants as the climber moves along a ledge around tick 1744. |
| The Bridge Wakes and Spanbreaker | Check the gloves against the grips on landing at tick 3951 of the film. In helmet view, steer at low speed and open the throttle. |
| Kerfuffle | Turn to full steering lock in both directions. The elbows bend independently as one side of the wheel moves away from the driver. |

The [Storm smoke test](../../tests/storm-smoke.cs) checks the clear deck view after pickup, then samples five poses at 16:9 and 9:16. It checks the wrist, sleeve, thumb against the switch and spotlight at the lens. It also checks each tick from 4008 through 4014 to catch the safety line appearing as the captain comes to a stop at the mast. The [Deepglow check](../../samples/Deepglow/Art/rules.cs) follows both hands and elbows through a complete swing.

```sh
dotnet run -c Release --file tests/storm-smoke.cs -- --headless
dotnet run -c Release --file samples/Deepglow/Art/rules.cs
```
