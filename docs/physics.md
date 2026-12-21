# Moving contacts and character traversal

Mantis uses world units per second, Y up and a default 60 Hz simulation tick. Use `System.Numerics` and `Mantis.Core`. A `PhysicsBox` is axis-aligned and stores its center and half extents. A `MovingBox` adds a velocity. Give every actor the same start-of-tick geometry, then advance platforms once after resolving the actors.

## Carry a character on a moving platform

```csharp
var rider = new CharacterMotor(Vector3.Zero, new(.25f, .75f, .25f));
var deck = new PhysicsBox(new(0, -.25f, 0), new(2, .25f, 2));
rider.Traverse(Vector2.Zero, [], [new MovingBox(deck, Vector3.Zero)]);

for (int tick = 1; tick <= 120; tick++)
{
    var speed = new Vector3(3.75f, tick <= 60 ? 1.5f : -1.5f, 0);
    var hit = rider.Traverse(Vector2.Zero, [], [new MovingBox(deck, speed)]);
    deck = deck with { Center = deck.Center + speed * Physics3D.TickSeconds };
}
```

Place the character's feet at the top of the deck. The first stationary step establishes support. A target velocity of zero then follows the supporting surface. Horizontal controls are relative to that support. Jumping uses the previous tick's grounded state and inherits platform motion. Pass positions and velocities in simulation state so rewinds can reconstruct them. For a static box world, the original `CharacterMotor.Step` remains available.

## Stairs and ramps

```csharp
PhysicsBox[] solids = [
    PhysicsBox.FromBounds(new(-10, -1, -5), new(10, 0, 5)),
    PhysicsBox.FromBounds(new(1, 0, -2), new(3, .25f, 2))
];
WalkRamp[] ramps = [new(new(2, -2), new(6, 2), .25f, new(.5f, 0))];
var walker = new CharacterMotor(Vector3.Zero, new(.25f, .75f, .25f));
for (int tick = 0; tick < 105; tick++)
    walker.Traverse(new(3, 0), solids, ramps: ramps, stepHeight: .25f);
```

A blocked, grounded walker can try an upward, horizontal and downward sweep over a static riser. The path must improve horizontal progress, clear the ceiling and end on a higher surface within the step height. A moving solid crossing the step volume disables this shortcut. A zero step height disables it entirely.

A ramp is a one-way walking plane over an XZ rectangle. Its height is `baseHeight + dot((x,z) - min, gradient)`. The example rises one unit per two units of horizontal travel along X. The maximum gradient magnitude is one (45°). The contact point is the center of the feet. Undersides and vertical sides are open. Model walls and ceilings with separate boxes. Ramps apply to character traversal only.

## Climb, hang and mantle

`CharacterMotor.Move` adds holds to walking. It takes a `TraversalInput` with a world-space XZ velocity and `Jump`, `Grab` and `Drop` buttons, and returns the contact, the `TraversalMode`, a `TraversalEvent` and the hand contacts.

```csharp
var climber = new CharacterMotor(Vector3.Zero, new(.25f, .75f, .25f));
var step = climber.Move(new TraversalInput(new(3, 0), Grab: true), solids, platforms);
if (step.Event == TraversalEvent.Blocked) ShowNoRoom();
if (step.Hands.Holding) PoseArms(step.Hands.Left, step.Hands.Right);
```

- **Grab.** While walking or falling, holding `Grab` and pushing into an axis-aligned face attaches to it. A clear top edge no higher than `MantleHeight` starts a mantle directly. A higher edge that the hands reach starts a hang. A taller face starts a climb. The hands reach `ShoulderHeight + sqrt(ArmLength² − d²)` above the feet, where `d` is the body's half depth toward the wall. Both hands must fit on the face, and nothing may cover the edge.
- **Climb and hang.** While attached, the input component toward the wall climbs up or starts a mantle. The component away from it climbs down, and the component along the wall moves sideways. A climb stops with the hands on the edge (`ReachedLedge`) and steps off onto a floor (`Released`). Sideways movement stops where a hand would leave the face. A held platform carries the character in every axis.
- **Mantle.** The body rises in front of the face, then moves forward until it stands fully on the top. A mantle starts only if that path and the standing space are free of every box now. Otherwise the call reports `Blocked` and keeps the current state. A box that later enters the path reports `Interrupted`. The character then keeps hanging if the hands still reach, otherwise it falls. `Drop` during the rise reports `Cancelled` and returns to the hang.
- **Lose the hold.** `Drop` lets go with the hold's velocity (`Released`). A push off the face, a press from above or a missing held collider reports `Interrupted` and falls.

Pass solids and platforms in the same order every tick, because a hold refers to its collider by index. `ClimbSettings` sets body proportions and speeds. `Traverse` and `Step` end any hold. Ramps still apply while walking but cannot be climbed.

`HandContacts` lie on the held face, `HandSpacing` apart and centered in front of the shoulders. During a mantle they release once the shoulders rise beyond arm's length. A two-bone arm from each shoulder at `ShoulderHeight` with a total length of `ArmLength` therefore reaches every reported grip. The [climbing tests](../tests/Mantis.Tests/ClimbingTests.cs) solve that arm with `TwoBonePose` on every tick and require each grip to lie on a collider surface.

## Moving boxes

- `Physics3D.MoveWithPlatforms` sweeps a box against fixed scenery and moving obstacles in relative coordinates. A prescribed platform keeps its velocity after an impact. Friction and restitution act relative to the struck surface.
- `Physics3D.MovePair(ref a, massA, ref b, massB, restitution: .5f)` advances **both** boxes for one full tick. It solves one isolated frictionless collision and apportions normal impulse and overlap correction by mass. Avoid calling it once per neighbor because that advances a body several times. A dense interacting stack needs a separate multi-body solver.
- `PhysicsBody.Step` remains the independent debris solver with rotation, damping and a conservative enclosing box against static scenery.

## Rigid bodies

`RigidWorld` simulates spheres, convex hulls and compound bodies made of several shapes. Each `Step` advances one fixed tick. Bodies are static, kinematic or dynamic. Mass, center of mass and inertia follow from the shapes and their densities. [Keystone](../samples/Keystone) is a playable example: a viaduct of about 150 loose stones that stands until you shoot it.

```csharp
var world = new RigidWorld();
world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
var rock = ConvexHull.FromPoints([new(-.3f, 0, -.2f), new(.3f, 0, -.2f), new(0, 0, .3f), new(0, .4f, 0)]);
int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, 4, 0));
int stool = world.Add(RigidMotion.Dynamic,
    [RigidShape.Box(new(.5f, .05f, .5f), new(0, .5f, 0)), RigidShape.Convex(rock, new(0, .2f, 0))], new(2, 3, 0));
world.ApplyImpulse(crate, new(2, 0, 0), world[crate].CenterOfMass + Vector3.UnitY * .5f);
for (int tick = 0; tick < 120; tick++) world.Step();
var pose = world[crate]; // Position, Orientation, Velocity, Sleeping...
```

- `ConvexHull.FromPoints` merges coplanar triangles into polygon faces and keeps at most 64 vertices. Share one hull between bodies.
- Contacts come from a separating-axis test with face clipping (up to four points per shape pair). Each tick runs four sub-steps of a soft contact solver with warm starting and relaxation, so tall stacks stand without jitter.
- Speculative contacts cover each body's motion up to half its thinnest shape. A body that moves farther is swept from its start pose to its end pose against everything except other fast bodies and stopped at the first touch. A body that already touches a surface sweeps a small sphere at its centroid, so a spinning plank cannot pass through a thin wall. Two fast bodies crossing each other within one tick are not swept against each other.
- Touching dynamic bodies form islands. An island sleeps after every member has stayed below `SleepVelocity` for `SleepSeconds`. An impulse, a new velocity, a teleport, a moving kinematic body or an awake body in contact wakes the whole island.
- The solver uses scalar arithmetic in a fixed order and avoids trigonometry. The same inputs give bit-identical results in .NET on Linux, Windows and macOS and in WebAssembly. `Digest()` hashes every pose and velocity for replay checks. `Stats` reports pairs, contact points and the deepest overlap found at the start of the tick.

### Stress scenes

`RigidStress.Create(name)` builds one of six repeatable scenes and measures it every tick. `Report()` returns the deepest penetration, the number of bodies that passed through a solid, the tick from which every body stayed asleep, the drift of resting bodies and the digest.

| Scene | Content | Penetration (max) | Tunneled | Settled at tick | .NET x64 mean / p95 ms | Chromium WebAssembly AOT mean / p95 ms |
| --- | --- | --- | --- | --- | --- | --- |
| `stack` | 16 unit boxes in a column | 0.0094 | 0 | 49 | 0.059 / 0.55 | 0.037 / 0.2 |
| `pyramid` | 78 boxes, 12 wide | 0.0028 | 0 | 38 | 0.11 / 1.25 | 0.26 / 2.3 |
| `hulls` | 64 random hulls, boxes and spheres dropped into a bin | 0.105 | 0 | 658 | 0.29 / 1.28 | 0.43 / 1.6 |
| `compound` | 40 brackets, dumbbells, stools and crosses | 0.041 | 0 | 256 | 0.11 / 0.77 | 0.19 / 1.2 |
| `bullets` | 15 spheres, cubes and tumbling planks at 100–1,800 units/s against a 2.5 cm wall | 0.28 | 0 | — | 0.016 / 0.06 | 0.04 / 0.1 |
| `impact` | A heavy ball at 60 units/s through a 16-box tower | 0.083 | 0 | 858 | 0.021 / 0.11 | 0.038 / 0.2 |

Penetration is in world units, measured before each solve. The pile scenes reach it briefly when tumbling bodies land on an edge. The bullet scene reaches it when a plank spinning at over 180 rad/s strikes the wall. The column and the pyramid never overlap by more than 0.01 units. The column drifts less than 0.01 units and the pyramid less than 0.003. Times are per tick on a shared cloud Linux x64 vCPU and in headless Chromium on the same machine, which rounds `performance.now()` to 0.1 ms. The pyramid's p95 reflects the first second, before it sleeps. The desktop player uses the same .NET runtime as the headless host.

## Verify a change

The sweep chooses earliest time of impact with stable input order breaking ties. Keep collider order deterministic across replays. The solver limits a move to eight iterations in narrow gaps and stops at the last resolved position. Exact parallel face contact allows sliding. A character uses `0.0001` world units for support and stair comparisons. Use local coordinates around the simulated area to keep float precision within this scale.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~PhysicsTests|FullyQualifiedName~TraversalTests|FullyQualifiedName~ClimbingTests|FullyQualifiedName~Rigid'
dotnet run tests/physics-web-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
dotnet run tests/rigid-stress-web-smoke.cs
```

The [stress tests](../tests/Mantis.Tests/RigidStressTests.cs) bound penetration, settling and drift in every scene and compare each final digest with one recorded on Linux x64, so the Windows and macOS runs in CI prove identical results. The [benchmark](../benchmarks/Mantis.PhysicsBench/Program.cs) prints the metrics and CPU cost for the current runtime as JSON lines and fails if a scene tunnels or a repeat differs. The [WebAssembly check](../tests/rigid-stress-web-smoke.cs) records all 4,320 ticks on the CPU, replays them in Chromium, compares every tick's digest and prints the browser cost per scene. A change to the solver that alters results must update the recorded digests.

The [C# tests](../tests/Mantis.Tests/TraversalTests.cs) include 1,800 units/s relative impacts, elevator reversals, insufficient headroom and uphill and downhill walking. The [climbing tests](../tests/Mantis.Tests/ClimbingTests.cs) repeat successful, blocked, cancelled and interrupted mantles on a rising and sliding block twice and require identical traces. The [WebAssembly probe](../tests/physics-web-smoke.cs) repeats three analytic cases along six signed axes at ten offsets. It checks positions and velocities to an absolute tolerance of 0.00001 on the CPU and compares every browser snapshot against that recording. See the [browser setup](testing.md#visual-checks-without-hardware-acceleration).
