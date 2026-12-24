# Debug drawing

Debug drawing puts lines, boxes, spheres, arrows and labels at places in the world, over the finished picture. Use it to see what a game computes: where its colliders are, which route an agent follows, why a guard does not see the player. Ready-made views show the engine's own objects in any game without code for them. A [debug capture](render-debug.md) answers questions about light and materials instead.

![A collapsing roof with its contacts and joints, a guard's sight cone, and a ragdoll's bodies](debug-drawing.jpg)

It is off unless a host is asked for it. A replay, its digest and an ordinary capture are the same with and without it.

## Switch the views on

```sh
mantis capture --project samples/Keystone --tick 300 --draw all --out views.png
mantis sequence --project samples/Watchpost --tick 100 --until 400 --stride 20 --draw sight,routes,sounds --out frames
mantis play --project samples/Tumble --draw colliders,contacts,joints
```

`--draw` takes `all` or names from this table, separated by commas. The MCP tools `capture` and `sequence` take the same text as `"draw"`. A web export and the [live page](live.md) take it in the address, as in `index.html?draw=colliders,routes`.

| View | Shows |
| --- | --- |
| `colliders` | The shapes of a `RigidWorld`: blue when static, purple when moved by the game, green when awake, olive when asleep and orange when it is a trigger. Also `PhysicsBox`, `MovingBox`, `PhysicsBody`, `WalkRamp` and `CharacterMotor`, which is yellow. In a [2D game](2d.md) it shows each `World2D` with the outline of its tiles, and each `CharacterMotor2D`. |
| `contacts` | Where rigid bodies touch, in 3D and 2D, with an arrow along the normal. |
| `joints` | Every joint of a `RigidWorld`, with both anchors, their bodies and the axis of hinges, wheels and sliders. Broken ones are red. |
| `navmesh` | The walkable surfaces of each `NavMesh`, as last built. |
| `routes` | Each `NavPath`, orange when it stops short of its goal, and the agents of each `NavCrowd` with size and speed. |
| `sight` | The cone of every `Perception.Look` in the tick. Green sees its target. A red line ends where a wall blocks it. |
| `sounds` | The listener, loops and events with a position, and each `Noise` with its radius. Lines join the ears of `Perception.Listen` to what they heard. |
| `lights` | Point lights and spotlights with their range. |
| `shapes` | Only what the game draws itself. Every other choice shows that too. |

Parts behind the world are faint. The receipt gains a `draw` object that counts what each view found in its last frame, so an empty picture explains itself:

```json
"draw":{"found":{"colliders":23,"contacts":9,"joints":13},"shapes":578,"dropped":0}
```

`--draw` and `--pass` exclude each other, because a pass keeps every pixel to its own channel. Terrain colliders and the sun are not drawn.

## Draw your own shapes

`Game.DebugDraw` is null until a host switches drawing on, so write `?.`. C# then skips the arguments as well, and the call costs a null check.

```csharp
protected override void OnTick(GameInput input)
{
    if (Hit(out var point, out var normal))
        DebugDraw?.Arrow(point, point + normal, new(1, .3f, .2f, 1), ticks: 30);
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    DebugDraw?.Text(_guard + Vector3.UnitY * 2, $"{_mood}\n{_health:0} HP");
    // ...
}
```

- A shape from a tick shows until the next one, or for `ticks` ticks. A shape from `Draw` shows for that frame.
- `Line`, `Point`, `Arrow`, `Box`, `OrientedBox`, `Circle`, `Sphere`, `Capsule`, `Cone`, `Path`, `Axes` and `Text` take an optional color with straight alpha. `LineWidth` is in pixels, and so are the sizes of points and labels.
- `depth` is `DebugDepth.Faint` for lines, `Test` to leave out hidden parts or `None` to show everything. Labels use `None`.
- A frame holds up to 262,144 lines, dots and letters. `Dropped` counts the rest, along with shapes at positions that are not finite.

Do not read `DebugDraw` to decide anything in a tick. A game that did would replay differently with drawing on.

## Choose what the views show

The views look through the fields of the game, its base classes and its own types, including private fields, arrays, lists, sets and dictionary values. They read fields only and never call a property or method of the game. Objects that a game computes on demand stay hidden, and spare entries of a pool show until the game clears them. Override `DrawDebug` to add or replace them:

```csharp
protected override void DrawDebug(DebugDraw draw)
{
    base.DrawDebug(draw);                       // Leave this out to choose everything yourself.
    foreach (var wall in Walls(_room)) draw.Collider(wall);
    draw.Way(_plan);
}
```

`World`, `Collider`, `Surfaces`, `Way`, `Crowd`, `Heard`, `Source` and `Lights` each draw only when their view is on. `draw.Shows(DebugLayers.Routes)` tells whether to compute something for it.

## How it works

`Game.DrawFrame` wraps `Draw` and hands the finished shapes to the renderer in `Scene.DebugDraw`. The renderer keeps a copy of the opaque depth and draws the shapes in one instanced call after every other pass, at the output's resolution. Post effects, dynamic resolution and temporal history never see them. Without shapes there is no copy, no pass and no shader.

A seek with drawing on runs the ticks from the start instead of a [checkpoint](checkpoints.md), because a checkpoint cannot bring back what earlier ticks drew. A program that draws scenes without a `GameSession` calls `BeginTick`, `EndTick`, `BeginFrame` and `EndFrame` itself.

```sh
dotnet run tests/debug-draw-smoke.cs
```

The test compares desktop and browser pictures and the captures of a new project with and without the views. It needs [software Vulkan or a GPU](../src/Mantis.Native/README.md#runtime) and Chromium.
