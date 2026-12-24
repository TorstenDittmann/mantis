**Engine audit, physics and simulation, December 24, 2026.**

An audit of the whole engine listed what to fix first. This is the part about the simulation. No recorded digest changed.

- Piles and large levels cost less. Pairs of bodies had a hash that gave neighbors the same few numbers, the search for pairs compared everything at the same X, and a fast body looked at every part of the level.
- The search now splits the world into bands across X. It still hands the pairs to the solver in the order of the plain sweep, so results stay the same bit for bit.
- Triggers ask the search tree which bodies pass them.
- `SetPose` wakes what rested on the body. It used to float in the air until something else woke it.
- Worlds on several threads can share a `TriangleMesh`.
- Sight angles and the spin of a `PhysicsBody` have the same bits on the desktop and in the browser. `PortableMath` offers the same for blends and matrices in a game's own ticks.
- Ripples that follow a player look up only the ground and rivers that come into their grid.

One tick on one core of a cloud machine, Linux x64:

| World | Before | After |
| --- | --- | --- |
| 800 stacks of 5 sleeping crates in a field | 11.8 ms | 1.1 ms |
| The same stacks in a row along Z | 37.9 ms | 1.7 ms |
| 2,000 falling balls above 5,000 fixed boxes | 23.7 ms | 3.3 ms |
| 200 awake balls in a bin | .49 ms | .57 ms |

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~RigidSearch|FullyQualifiedName~PortableMath|FullyQualifiedName~WaterTests'
dotnet run tests/rigid-stress-web-smoke.cs
```

The recordings of Breakwater, Haymaker, Keystone, Outpost, Overland, Storm, Tidewater, Tinderbox, Tumble, Tumbledown and Watchpost match those from main frame for frame. Oathbreaker needs prepared assets and was not compared.

Next: agents that plan again only when their own route changes, and saves for crowds and traffic.
