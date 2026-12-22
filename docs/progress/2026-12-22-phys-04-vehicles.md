**PHYS-04 · Wheeled vehicles on uneven terrain**

Issue: [#304](https://github.com/TorstenDittmann/mantis/issues/304). Guide: [Drive a vehicle](../physics.md#drive-a-vehicle). Sample: [Overland](../../samples/Overland).

Games can now drive cars and trucks in the rigid-body world. A wheel is a body on a new wheel joint with a spring, stops, a motor, a brake and steering. `Vehicle` builds the whole thing from a design in accelerations and frequencies. It gets traction only through contacts, so it slips on ice, pushes crates, climbs over stones and loses a wheel when the joint breaks. All state lives in the world and in its saves, which are now version 5. Version 4 still loads.

Findings that shaped it:

- Contacts used to turn with the body between the sub-steps. A round wheel at 25 units/s then sank and slipped. Contacts of a mounted round wheel now ignore its spin.
- Fixed brake shares locked the rear wheels and spun the truck around. The brakes now follow the load on each wheel.
- A fast body was swept against the end pose of the bodies around it, so a truck collided with its own load and lost 3 units/s. A vehicle and what moves with it are now swept by their relative motion. Applying that to all bodies changed the older stress scenes and let the `hills` scene overlap by 0.15 instead of 0.08, so it stays limited to vehicles. The digests of the nine older scenes are unchanged.

Measured on Linux x64:

| Check | Result |
| --- | --- |
| Braking from 25 units/s at 10 units/s² | 31.55 units, 31.18 by the formula |
| Top speed 25 | 24.97, without slip |
| `trail` stress scene, 17 bodies on rough terrain | 0.13 ms per tick, p95 0.51 ms, nothing tunneled |
| Overland, 2,311 ticks | Six of six crates delivered, suspension from -0.16 to 0.21, up to 11 units/s |
| The same controls drawn at 30, 59.94, 75 and 144 frames per second | Every tick has the same state |
| The same controls in Chromium WebAssembly | Every tick has the same state |

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~Vehicle|FullyQualifiedName~Rigid'
dotnet run tests/overland-smoke.cs
dotnet run tests/rigid-stress-web-smoke.cs
```

The whole Release suite passes. All ten stress scenes gave the same digests and saves in Chromium, but only with a copy of the check that ignores a lost WebGPU device. The container's Chromium loses it during the long loop, on main too, so CI has to pass the strict check. Overland was looked at through Vulkan on Lavapipe and in Chromium with SwiftShader.

Not covered: a real GPU, Safari and Firefox, a gamepad, engine sound, and drawn tires that are flatter than the ball in the physics. A very light body under a wheel is pressed into the ground, up to 0.36 units for a 10 kg crate under a 1.5 t truck.

Next: a trailer on a ball joint, and tire marks and dust from `Slip` and `Traction`.
