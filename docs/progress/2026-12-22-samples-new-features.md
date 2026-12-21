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
| [Crossing](../../samples/Crossing) | The courier is the skinned human built for the Courtyard, driven by an animation state machine. He vaults the sandbags with full-body IK, one hand planted on the top bag. |
| [Crossing](../../samples/Crossing), [First Light](../../samples/FirstLight) | Generated soundscapes through an audio environment |

Tried and left out: baking Lamplighter darkened it, because its lanterns fade and cannot be baked. Impact effects in Starfall and Breakwater need `Scene.Lighting`, which changes how their unlit art is drawn.

| Check | Result |
| --- | --- |
| `dotnet test -c Release` | 1,259 passed, 1 skipped |
| `dotnet run tests/examples-smoke.cs` | Passed |
| `threshold-smoke`, `clerestory-smoke`, `undercroft-smoke` with web exports, `cloister-smoke` | Passed |
| `Mantis.ThresholdBench -- --check` | Zero bytes allocated over 960 frames |
| `picket-smoke` | Passed up to the watched surface edit, which needs `naga` and was left to CI |

All captures used software Vulkan on Linux. No GPU frame times were measured. The soundscapes were checked for level and clipping in an offline mix, not by ear on a device. Baked files add 8 MB to the repository and the courier 17 MB. Next: rebuild the website's prebuilt scene players, and take over the final boot texture when the Courtyard lands.
