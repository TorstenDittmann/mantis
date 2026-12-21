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

## Verify a change

The sweep chooses earliest time of impact with stable input order breaking ties. Keep collider order deterministic across replays. The solver limits a move to eight iterations in narrow gaps and stops at the last resolved position. Exact parallel face contact allows sliding. A character uses `0.0001` world units for support and stair comparisons. Use local coordinates around the simulated area to keep float precision within this scale.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~PhysicsTests|FullyQualifiedName~TraversalTests|FullyQualifiedName~ClimbingTests'
dotnet run tests/physics-web-smoke.cs
```

The [C# tests](../tests/Mantis.Tests/TraversalTests.cs) include 1,800 units/s relative impacts, elevator reversals, insufficient headroom and uphill and downhill walking. The [climbing tests](../tests/Mantis.Tests/ClimbingTests.cs) repeat successful, blocked, cancelled and interrupted mantles on a rising and sliding block twice and require identical traces. The [WebAssembly probe](../tests/physics-web-smoke.cs) repeats three analytic cases along six signed axes at ten offsets. It checks positions and velocities to an absolute tolerance of 0.00001 on the CPU and compares every browser snapshot against that recording. See the [browser setup](testing.md#visual-checks-without-hardware-acceleration).
