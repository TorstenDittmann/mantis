**Existing samples use the recent engine features**

Related work: LIT-03 baked light, VFX-03 impacts, AI behavior and navigation, joints, and audio acoustics. The scenes built before these features now use the ones that suit them. No engine code changed.

| Sample | Change |
| --- | --- |
| [Threshold](../../samples/Threshold), [Clerestory](../../samples/Clerestory), [Cloister](../../samples/Cloister), [Meridian](../../samples/Meridian) | Baked bounced light. Meridian swaps a noon and a sunset bake |
| [Undercroft](../../samples/Undercroft) | Two bakes that follow the panel. Impact effects for every chip and for the breach |
| [Picket](../../samples/Picket) | Impact effects on target hits |
| [Gaslight](../../samples/Gaslight) | 56 visitors with behavior trees, a navigation mesh and a crowd |
| [Watchpost](../../samples/Watchpost) | The guard plans around walls. The replay ends at tick 820 instead of 816 |
| [Breakwater](../../samples/Breakwater) | Guards decide with a behavior tree and report why. The replay is unchanged |
| [Outpost](../../samples/Outpost) | Two lanterns on ropes, and a hangar room with the shutter as its portal |
| [Crossing](../../samples/Crossing), [First Light](../../samples/FirstLight) | Generated soundscapes through an audio environment |

Tried and left out: baking Lamplighter darkened it, because its lanterns fade and cannot be baked. Impact effects in Starfall and Breakwater need `Scene.Lighting`, which changes how their unlit art is drawn.

Verification is listed below.
