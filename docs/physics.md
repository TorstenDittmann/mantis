# Moving contacts and character traversal

Mantis uses world units per second, Y up and a default simulation rate of 60 ticks per second. Use `System.Numerics` and `Mantis.Core`. A `PhysicsBox` is axis-aligned and stores its center and half extents. A `MovingBox` adds a velocity. Give every actor the same start-of-tick geometry, then advance platforms once after resolving the actors.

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

## Terrain

`Traverse`, `Move`, `FindGround`, `FindStanding` and root motion's `Follow` take an optional [`Terrain`](terrain.md#walk-and-climb). It supports the feet like a ramp and follows the ground uphill and downhill.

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

`HandContacts` lie on the held face, `HandSpacing` apart and centered in front of the shoulders. During a mantle they release once the shoulders rise beyond arm's length. A two-bone arm from each shoulder at `ShoulderHeight` with a total length of `ArmLength` therefore reaches every reported grip. The [climbing tests](../tests/Mantis.Tests/ClimbingTests.cs) solve that arm with `TwoBonePose` on every tick and require each grip to lie on a collider surface. To pose a whole character, pass the grips to [full-body IK](animation.md#ladders-and-two-handed-objects).

`Physics3D.FindGround` returns the highest walkable surface near a point across boxes, platforms and ramps, with its normal and velocity. [Foot placement](animation.md#foot-placement) uses it. `Physics3D.FindStanding` returns the nearest place where a character's box fits, has ground under it and can be reached in a straight line. It finds the spot beside a table for someone lying under it, and never one behind a wall.

## Moving boxes

- `Physics3D.MoveWithPlatforms` sweeps a box against fixed scenery and moving obstacles in relative coordinates. A prescribed platform keeps its velocity after an impact. Friction and restitution act relative to the struck surface.
- `Physics3D.MovePair(ref a, massA, ref b, massB, restitution: .5f)` advances **both** boxes for one full tick. It solves one isolated frictionless collision and apportions normal impulse and overlap correction by mass. Avoid calling it once per neighbor because that advances a body several times. A dense interacting stack needs a separate multi-body solver.
- `PhysicsBody.Step` remains the independent debris solver with rotation, damping and a conservative enclosing box against static scenery.

## Rigid bodies

`RigidWorld` simulates spheres, capsules, cylinders, convex hulls and compound bodies made of several shapes. Fixed scenery can also be a triangle mesh. Each `Step` advances one fixed tick. Bodies are static, kinematic or dynamic. Mass, center of mass and inertia follow from the shapes and their densities. [Tumbledown](../samples/Tumbledown) is a playable example: eight demolition puzzles built from loose stones, ropes and hinges.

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
- Speculative contacts cover each body's motion up to half its thinnest shape. A body that moves farther is swept from its start pose to its end pose against everything except other fast bodies and stopped at the first touch. A body that already touches a surface sweeps a small sphere at its centroid, so a spinning plank cannot pass through a thin wall. Two fast bodies crossing each other within one tick are not swept against each other. A vehicle and what moves with it are swept by their relative motion.
- Touching dynamic bodies form islands. An island sleeps after every member has stayed below `SleepVelocity` for `SleepSeconds`. An impulse, a new velocity, a teleport, a moving kinematic body or an awake body in contact wakes the whole island.
- The solver uses scalar arithmetic in a fixed order and avoids trigonometry. The same inputs give bit-identical results in .NET on Linux, Windows and macOS and in WebAssembly. Values that your own ticks keep need [the same care](projects.md#keep-ticks-the-same-on-every-machine). `Digest()` hashes every pose and velocity for replay checks. `Stats` reports pairs, contact points and the deepest overlap found at the start of the tick.

### Choose a shape

| Shape | Use it for |
| --- | --- |
| `RigidShape.Sphere(radius)` | Balls. The cheapest shape. |
| `RigidShape.Capsule(halfLength, radius)` | Limbs, pipes, logs and beams. A cylinder along Y with round ends beyond `halfLength`. It rolls smoothly. |
| `RigidShape.Cylinder(halfHeight, radius)` | Drums, coins and pillars. A hull with 24 sides and flat ends, so it stands. A capsule rolls more evenly. |
| `RigidShape.Box(halfExtents)`, `RigidShape.Convex(hull)` | Anything without dents. Combine several for the rest. |
| `RigidShape.Triangles(mesh)` | Levels, caves and other fixed scenery, on static bodies only. |

```csharp
var ramp = new TriangleMesh([new(-2, 0, 0), new(-2, 1, 4), new(2, 1, 4), new(2, 0, 0)], [0, 1, 2, 0, 2, 3]);
world.Add(RigidMotion.Static, [RigidShape.Triangles(ramp)], new(0, 0, 5));
```

Every shape takes a position and a rotation in its body, and a density. A `TriangleMesh` is solid on the side from which its triangles run counter-clockwise, and open from behind. Corners at the same place are joined, so bodies slide across the seams between triangles as if the surface were one piece. A mesh has no inside, so a body that starts below the surface is not pushed out. Build closed walls with some thickness, and share one mesh between bodies.

### Ask the world

For several contacts within a tick, `ProjectileStep.Sweep(world, shape, position, velocity)` reflects the velocity after each impact and spends only the remaining time. Supply `respond` to choose an outgoing velocity from the hit material or return zero to stop. A fixed orientation, `maxImpacts` and a repeated zero-progress guard bound the sweep. The result carries the final position, velocity, remaining seconds and impact count.

```csharp
bool clear = !world.TestRay(eye, target, new() { Except = player });
bool blocked = world.TestShape(RigidShape.Sphere(.2f), start, end);
if (world.CastRay(eye, eye + look * 50, out var hit)) Spark(hit.Point, hit.Normal, hit.Body);
bool fits = !world.Overlaps(RigidShape.Capsule(.5f, .3f), standing);
var near = new List<int>();
world.Overlap(RigidShape.Sphere(4), blast, near, filter: new() { Static = false });
```

- `TestRay` and `TestShape` give the same yes or no as `CastRay` and `CastShape`. Use them for line of sight or clearance. They can stop at any hit and skip sorting candidates. To see a target whose own body would block the ray, exclude it with the filter or use `CastRay` and check the body it found.
- `CastRay` finds the first surface between two points. `CastRayAll` finds the first surface of every body on the way.
- `CastShape` and `CastShapeAll` move a sphere, capsule, cylinder or hull in a straight line, without turning it, and report where it first touches something. `Fraction` says how far it gets. A shape that already touches a surface can slide along it or leave it. One that starts deep inside reports fraction zero.
- `Overlap` lists the bodies that a shape reaches into, and `Overlaps` says whether there is one. Touching is not overlapping: shapes count once they are `RigidWorld.LinearSlop` (0.005) deep.
- A `RigidFilter` picks what a query sees: `Static`, `Kinematic`, `Dynamic` and `Triggers`, the `Layers`, and one body to leave out with `Except`. Triggers are left out unless you ask for them. Write `new() { … }`, because `default(RigidFilter)` sees nothing.

[Gauntlet](../samples/Gauntlet) builds plates, lasers and blades from these queries, triggers and joints.

Hits come nearest first, and bodies at the same distance come in the order of their ids. Lists of overlaps are in the order of the ids. The search structure never affects the answer, so every machine gives the same results in the same order. Queries see the current poses, change nothing and do not wake anything. `hit.Shape` is the index of the shape in its body.

Moving a few bodies updates only their branches of the search tree on the next query. When many bodies move together, the engine updates the tree in one pass. Shape casts test boxes along the path before checking individual shapes or triangles. This saves the most work on long diagonal casts. The [CPU benchmark](../benchmarks/visibility-physics.cs) measures both kinds of movement and casts through boxes and triangle meshes.

In a world of 4,000 boxes, a ray through the whole scene takes about 5 µs on a shared cloud vCPU, a capsule cast 26 µs and a sphere overlap less than 1 µs.

### Watch an area

```csharp
int plate = world.AddTrigger([RigidShape.Box(new(1, .1f, 1))], new(0, .1f, 0));
world.Step();
foreach (var e in world.TriggerEvents)
    if (e.Trigger == plate && e.Entered) OpenGate(e.Body);
```

A trigger touches nothing. After each `Step`, `TriggerEvents` lists who entered and who left in that tick, ordered by trigger and then by body. `IsInside` and `Inside` tell who is in there now. Dynamic and kinematic bodies count, asleep or awake. Static bodies and other triggers do not.

- A fast body that crosses a thin trigger within one tick enters and leaves in the same tick, so a bullet cannot skip a laser beam.
- A body that is removed or disabled leaves on the next tick.
- Triggers are static or kinematic. A kinematic one moves with its velocity.
- Who is inside is part of the save and the digest. A replay and a restored world therefore report the same events.

### Sort bodies into layers

Every body is on one of 32 layers, and all layers meet at first. `SetLayersMeet(a, b, false)` lets the bodies of two layers pass through each other, also when `a` and `b` are the same. Triggers follow the same rule. Give the layer to `Add` or `AddTrigger`, or change it with `SetLayer`. Both changes wake whoever they affect. A query is on no layer. It sees the layers in its filter: `new() { Layers = RigidFilter.Only(2, 5) }`.

### Push and float

`ApplyForce(id, force, point)` and `ApplyTorque(id, torque)` push a body for one tick, like a motor or wind. They act over all sub-steps, wake a sleeping body and are cleared after `Step`, so a save never holds them. [`Buoyancy`](water.md#float-things) uses them to float bodies on [water](water.md).

### Stand on terrain

```csharp
int ground = world.AddTerrain(terrain, friction: .8f);
```

[Terrain](terrain.md) is a static body. Spheres, hulls, compounds and [ragdolls](animation.md#ragdolls) rest, slide and roll on its triangles, and fast ones are swept against it. Joints can hang from it, `Ignore` and `SetEnabled` work on it, and `CastStatic` finds it. It cannot move.

- **Digging.** A body wakes when the ground under it is edited. It then falls into the pit, or rises if the ground was raised, because the ground is solid all the way down. Edits elsewhere leave it asleep.
- **Streaming.** Bodies also stand on tiles that are not loaded, since the height function and the edits define them. Loading and unloading never changes a simulation. A body on an unloaded tile calls the height function on each tick until it sleeps. The ground therefore continues past the loaded tiles, so put a drop at the edge of a small level into the height function.
- **Saves.** A world save does not contain the ground. Restore the edits with `Terrain.RestoreEdits` too, before or after the world.

[Loose ground](loose-ground.md) puts sand, snow or mud on a terrain. Bodies sink into it, push it aside and leave ruts.

### Dig under rigid bodies

```csharp
int cave = world.AddGround(ground, friction: .8f);
```

[Sculpted ground](caves.md) is a static body too, with floors, walls and ceilings. Everything above holds for it, including loaded and unloaded chunks. A body wakes when the ground around it is dug or filled. Something that gets buried moves toward the nearest air. Restore its edits with `SculptedGround.RestoreEdits`.

### Walk on anything

`CharacterCapsule` is a character for a `RigidWorld`. It walks on and against whatever the world holds: turned walls, scanned meshes, hulls, terrain and moving bodies.

[![A climber rides a turning clock wheel high in a broken stone tower](holdfast.jpg)](../samples/Holdfast)

[Holdfast](../samples/Holdfast) uses all of it in a climb through a tower that falls apart.

```csharp
var hero = new CharacterCapsule(world, feet: new(0, 0, 0), new() { Radius = .3f, Height = 1.8f });

// Every tick, before the step.
TraversalStep step = hero.Move(new(wish, Jump: jump, Grab: grab));
world.Step();
facing += hero.Turned;
```

`Move` takes the same `TraversalInput` as [`CharacterMotor.Move`](#climb-hang-and-mantle) and returns the same `TraversalStep`. The wish is a velocity over the ground, so a character with a wish of zero stays in its place on a turning ship.

- **Slopes and steps.** `MaxSlope` is the steepest ground that carries the character, and steeper ground acts like a wall. `Climb.StepHeight` is the highest step.
- **Ride.** The character follows the point it stands on, however the body moves, turns or tumbles. `Turned` is how far that turned it in the last tick. It keeps the motion when it jumps off. When the body tips too far or drops away, the character slides or falls.
- **Weight.** Its mass follows from its size and `Density`. A dynamic body feels the weight where the feet are, so a plank tips.
- **Push.** Walking against a dynamic body pushes it with at most `Push` times the character's weight, 0.8 unless you set it. Bodies below `KickShare` of its mass are kicked aside. A heavy body that hits the character throws it back.
- **Squeezed.** Between a press and the floor there is no way out. `Squeezed` then says how deep the character is caught, and the game decides what that does.
- **Launch.** `Launch(velocity)` throws the character off the ground or a ledge, for a blast or for letting go of a rope.
- **Ledges.** Holding `Grab` against a wall takes hold of an edge within reach, on a turned or moving body too. The character hangs, moves sideways, pulls itself up or lets go.
- **Find it.** The world does not contain the character. If rays, triggers or other characters should find it, add a kinematic capsule on a layer that does not meet dynamic bodies, and set `Body` to its id. `Filter` picks what the character collides with.
- **Save.** Store `hero.Save()` next to `world.Save()`. `Digest()` hashes its state for replay checks. The same inputs give the same bits in .NET and in WebAssembly.

A `Move` takes about 2 µs on flat ground and 8 to 12 µs on a scanned hill with 12,800 triangles under 100 tilted boxes, measured in .NET on a shared cloud vCPU. Know the limits:

- A surface must be thicker than the character moves in one tick if it moves itself. A character that moves is swept, but a wall that moves farther than about a radius per tick can end up behind it.
- It takes hold of ledges only. To climb a whole wall, [swim](water.md) or use [links](navigation.md#jump-climb-and-drop), use `CharacterMotor` with boxes.
- Triangles are open from behind, as for bodies.
- In a pit of loose triangles that is steep on all sides, the character stands instead of sliding forever.

[`NavMesh`](navigation.md#walk-on-any-geometry) finds routes for it through the same world.

### Joints

Joints connect two bodies, at least one of them dynamic. Anchors and axes are given in world space at the current pose. Attach to the level through a static body.

```csharp
int frame = world.Add(RigidMotion.Static, [RigidShape.Box(new(.1f, 1.2f, .1f))], new(-.6f, 1.2f, 0));
int door = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, 1.1f, .04f), density: 4)], new(0, 1.15f, 0));
int hinge = world.AddHinge(frame, door, new(-.5f, 1.15f, 0), Vector3.UnitY, lower: -2, upper: .1f,
    friction: .2f, breakForce: 400);

int beam = world.Add(RigidMotion.Static, [RigidShape.Box(new(2, .1f, .1f))], new(0, 6, 0));
int lamp = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(1, 4, 0));
int rope = world.AddRope(beam, lamp, new(1, 5.9f, 0), new(1, 4.2f, 0), breakForce: 20);
int scale = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.2f))], new(-1, 5, 0));
int spring = world.AddSpring(beam, scale, new(-1, 5.9f, 0), new(-1, 5.2f, 0), hertz: 2, dampingRatio: .3f, maxLength: 1.5f);

world.Step();
var state = world.Joint(hinge); // Angle, Force, Torque, Drift, Broken...
if (state.BrokenTick == world.Tick) world.RepairJoint(hinge);
```

- **Hinge.** Holds a point and an axis. The angle starts at zero and counts full turns. `lower` and `upper` stop it without a bounce, and `friction` is a torque that resists turning. Hinged bodies do not collide with each other while the hinge holds, unless `collide` is true.
- **Ball.** `AddBall` holds a point, like a shoulder. The axis runs along body B. It swings up to `swing` radians from the middle of `cone` and twists between `lowerTwist` and `upperTwist`, which stay within half a turn. `Angle` reports the swing and `Twist` the twist.
- **Drive.** `DriveJoint` pulls a hinge or ball joint toward a pose like a muscle, as a damped spring that never exceeds `maxTorque`. The rotation is body B's orientation in body A's frame. Zero hertz only resists motion, and zero torque lets the joint hang.
- **Spring.** Pulls toward `restLength` with a frequency and a damping ratio, so the response does not depend on mass. A hanging load sags by `g / (2π · hertz)²`. `minLength` and `maxLength` are hard stops.
- **Rope.** Limits the distance between two anchors and is slack below it. A rope that bends is a chain of small bodies connected by ropes.
- **Slider.** `AddSlider` lets body B slide along an axis without turning, like a lift, a drawer or a piston. `Length` is the position, and `lower` and `upper` are the ends.
- **Run at a speed.** `RunJoint` turns a hinge or moves a slider at a steady speed with up to the given torque or force. `DriveSlider` pulls a slider toward a position.
- **Weld.** `AddWeld` fixes two bodies to each other. Put the anchor where they meet, since `breakForce` and `breakTorque` are measured there. A load that arrives at once swings to about 1.6 times its weight before it settles.
- **Motor.** `AddMotor` pulls body B toward a pose in body A's frame with a limited force and torque, like a hand carrying a crate. Set the pose with `MoveMotor`. Obstacles and heavy loads hold it up.
- **Load and breakage.** `Force` and `Torque` are the mean reaction over the latest tick in mass · units/s² and mass · units²/s². A joint breaks at the end of a tick in which they exceed `breakForce` or `breakTorque`. `BreakJoint` cuts one directly. A joint keeps its id when it breaks.
- **Repair.** `RepairJoint` reconnects the original anchors. Bodies that moved apart return at up to `MaxJointCorrection` (4 units/s). `Reseating` is true until the error falls below 0.01, and the joint cannot break during that time.
- **Sleep.** Joined bodies sleep and wake as one island. Moving or teleporting a static or kinematic anchor wakes what hangs from it.

Joints use the sub-steps of the contact solver at `JointHertz`. A chain of light bodies holding one 50 times heavier stretches by less than 5 %. More `Substeps` stiffen it.

### Drive a vehicle

```csharp
var truck = new Vehicle(world, new VehicleDesign
{
    Chassis = [RigidShape.Box(new(.8f, .2f, 1.8f), density: 500), RigidShape.Box(new(.7f, .3f, .8f), new(0, .5f, -.2f), density: 60)],
    Wheels =
    [
        new(new(.85f, -.2f, 1.2f), Radius: .42f, Steered: true), new(new(-.85f, -.2f, 1.2f), .42f, Steered: true),
        new(new(.85f, -.2f, -1.2f), .42f, Handbrake: true), new(new(-.85f, -.2f, -1.2f), .42f, Handbrake: true)
    ],
    TopSpeed = 16
}, position: new(0, 1, 0));

truck.Drive(new(Throttle: .8f, Steer: -.3f)); // Every tick, before the step.
world.Step();
var wheel = truck.Wheel(0); // Travel, Load, Traction, Slip, Spin, Ground...
```

A `Vehicle` faces +Z and is made of ordinary bodies: a chassis and one ball per wheel, each on a wheel joint. It therefore pushes crates, climbs over stones and curbs, presses down whatever it drives on, and hits walls with its real shape. The tuning is in accelerations and frequencies, so it does not depend on the mass.

- **Traction.** Wheels move the vehicle only through contact friction. `Traction` is the force that a wheel gets from the ground. It never exceeds `Load` times the friction, which is the root of `Grip` times the friction of the ground. `Slip` is the speed at which the tire slides.
- **Engine and brakes.** The engine pulls with `Acceleration` up to a third of `TopSpeed` and has constant power beyond that. The throttle brakes first while the vehicle rolls the other way. Brakes follow the load on each wheel, so the rear ones do not lock when the nose dips. The handbrake locks its wheels.
- **Suspension.** `SuspensionHertz` and `SuspensionDamping` tune the springs, and each spring carries its share of the weight. `Bump` and `Droop` are the stops. `Travel` is zero while the vehicle stands level.
- **Steering.** Every steered wheel turns by its own angle, so none is dragged through the turn. `Cornering` limits the angle at speed.
- **Damage.** A wheel comes off when its load exceeds `BreakForce`, or with `world.BreakJoint(truck.WheelJoint(0))`. The vehicle drives on with the rest. `RepairJoint` mounts it again.
- **Soft ground.** Give wheels a `Width` on [loose ground](loose-ground.md). They stand on the mean of the ground across the tread, sink in by their load and dig themselves in when they spin.
- **Replay.** All state is in the world. Call `Drive` once per tick, never once per frame, and draw between ticks. The same controls then give the same drive at every frame rate. A world save covers the vehicle. Before a restore into a new world, build the same vehicle first.

`Place` puts a vehicle back on its wheels. For a trailer axle or another layout, use `AddWheel` and `DriveWheel` of the world directly.

A round wheel is a ball in the physics. It has no flat sides, so a stone beside a tire touches it a little earlier than the drawn tire. Fast wheels are swept with their center only, so a wheel can sink into a curb for a few ticks before it is lifted. Something very light that gets under a wheel is pressed into the ground. Keep loose objects heavier than about a fiftieth of the vehicle.

[Overland](../samples/Overland) is a playable example.

### Change bodies while the world runs

- `SetMotion(id, motion)` turns a static body into a dynamic one where it stands, or back. Whatever rests on it wakes.
- `Remove(id)` takes a body and its joints out of the world, and `RemoveJoint(id)` takes out one joint. The id is invalid until a later body with the same number of shapes, or a later joint, uses it again. Check with `Contains(id)`.
- `Sleep(id)` puts a dynamic body to rest at once.
- `Contact(i)` for `i` below `ContactCount` returns the pairs that touched in the latest tick. `Impulse` is the momentum they exchanged, so a resting body reports its weight. `Speed` is the approach speed before the contact, which tells an impact from a rest. `Friction` is the momentum that friction gave the second body.

[Breakable structures](structures.md) and [solids that can be cut](cutting.md) build on these. [Soft bodies](soft-bodies.md) collide with them.

### Take bodies out of the world

`SetEnabled(id, false)` removes a body from collisions and frees its joints without changing any id. What rested on it wakes. Put it back with `true`, usually after `SetPose` and `SetVelocity`. `Ignore(a, b)` turns off contacts between two bodies for good, such as limbs that overlap by design. `CastStatic(from, to, out hit)` finds the first static surface between two points, like [`CastRay`](#ask-the-world) with a filter. [Ragdolls](animation.md#ragdolls) are built from these.

### Save and rewind

`Save()` returns the poses, velocities, motion types, removed and disabled bodies, ignored pairs, sleep, gravity, tick, contact impulses, layers, who is inside which trigger and every joint with its definition, drive, load and breakage. `Restore(bytes)` continues bit for bit. Shapes and terrain are not in the save, so a new process first adds the same bodies in the same order with the same world settings. Joints come from the save, so do not add them first. A restore in the running world removes bodies and joints added since the save. Damaged data or a different world throws `InvalidDataException` and changes nothing. The bytes are the same on every runtime. Saves from earlier versions still load, and bodies keep the layers that they were added with.

### Stress scenes

The tests hold [twelve repeatable scenes](../tests/Support/RigidStress.cs). `RigidStress.Create(name)` builds one and measures it every tick. `Report()` returns the deepest penetration, the number of bodies that passed through a solid, the tick from which every body stayed asleep, the drift of resting bodies, the largest joint error and the digest. `RigidStress.Resume` continues a scene from a save. `Answers` is a hash of the trigger events and query results of the last tick.

| Scene | Content | Penetration (max) | Tunneled | Settled at tick | .NET x64 mean / p95 ms | Chromium WebAssembly AOT mean / p95 ms |
| --- | --- | --- | --- | --- | --- | --- |
| `stack` | 16 unit boxes in a column | 0.0094 | 0 | 49 | 0.059 / 0.55 | 0.037 / 0.2 |
| `pyramid` | 78 boxes, 12 wide | 0.0028 | 0 | 38 | 0.11 / 1.25 | 0.26 / 2.3 |
| `hulls` | 64 random hulls, boxes and spheres dropped into a bin | 0.105 | 0 | 658 | 0.29 / 1.28 | 0.43 / 1.6 |
| `compound` | 40 brackets, dumbbells, stools and crosses | 0.041 | 0 | 256 | 0.11 / 0.77 | 0.19 / 1.2 |
| `bullets` | 15 spheres, cubes and tumbling planks at 100–1,800 units/s against a 2.5 cm wall | 0.28 | 0 | — | 0.016 / 0.06 | 0.04 / 0.1 |
| `impact` | A heavy ball at 60 units/s through a 16-box tower | 0.083 | 0 | 858 | 0.021 / 0.11 | 0.038 / 0.2 |
| `load` | A crate on a spring hook and a weight on a chain: swing, overload, repair | 0.0046 | 0 | 1667 | 0.017 / 0.03 | 0.029 / 0.1 |
| `door` | Two doors slammed and struck by heavy balls at 30 units/s, one torn off and repaired | 0.035 | 0 | 951 | 0.006 / 0.02 | 0.014 / 0.1 |
| `hills` | 60 boxes, balls, rocks and brackets thrown onto rough terrain, with a pit dug under them later | 0.083 | 0 | 914 | 0.85 / 2.4 | 1.8 / 4.0 |
| `trail` | A truck in a slalom over rough terrain and through a pile of crates, then braking, reversing and parking | 0.23 | 0 | 1331 | 0.13 / 0.51 | 0.36 / 1.0 |
| `water` | 30 crates, balls, planks and boats dropped into a rough [sea](water.md) in front of a beach | 0.118 | 0 | — | 0.48 / 0.57 | 0.84 / 1.2 |
| `traps` | 48 capsules, drums, hulls and hammers in a bowl of triangles with a blade, a piston, a crane, beams and plates, with five queries each tick | 0.151 | 0 | 1404 | 0.66 / 1.7 | 1.4 / 3.0 |

Penetration is in world units, measured before each solve. The pile scenes reach it briefly when tumbling bodies land on an edge. The bullet scene reaches it when a plank spinning at over 180 rad/s strikes the wall. The trap room reaches it when a layer that passed through itself becomes solid. The truck reaches it when a wheel rolls over a crate that weighs a seventieth of it. The column and the pyramid never overlap by more than 0.01 units. The column drifts less than 0.01 units and the pyramid less than 0.003. Times are per tick on a shared cloud Linux x64 vCPU and in headless Chromium on the same machine, which rounds `performance.now()` to 0.1 ms. The pyramid's p95 reflects the first second, before it sleeps. The desktop player uses the same .NET runtime as the headless host.

| Scene | Joint drift (max, units) | Hinge misalignment or overshoot (max, rad) | Error at the end | Broken under load | Recovered |
| --- | --- | --- | --- | --- | --- |
| `load` | 0.047 | — | 0.0022 | 1 | 2, one of them cut by the scene |
| `door` | 0.030 | 0.0072 | 0.0001 | 1 | 1 |

The drift peaks belong to the joints beside a repair and to the hinge that survives the ball. A joint that is reseating is not counted.

## Verify a change

The sweep chooses earliest time of impact with stable input order breaking ties. Keep collider order deterministic across replays. The solver limits a move to eight iterations in narrow gaps and stops at the last resolved position. Exact parallel face contact allows sliding. A character uses `0.0001` world units for support and stair comparisons. Use local coordinates around the simulated area to keep float precision within this scale.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~PhysicsTests|FullyQualifiedName~TraversalTests|FullyQualifiedName~ClimbingTests|FullyQualifiedName~CharacterCapsuleTests|FullyQualifiedName~Rigid'
dotnet run tests/physics-web-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
dotnet run tests/rigid-stress-web-smoke.cs
```

The [stress tests](../tests/Mantis.Tests/RigidStressTests.cs) bound penetration, settling and drift in every scene and compare each final digest with one recorded on Linux x64, so the Windows and macOS runs in CI prove identical results. The [joint tests](../tests/Mantis.Tests/RigidJointTests.cs) check limits, spring frequency, breakage and repair, and restore saves into newly built worlds. The [benchmark](../benchmarks/Mantis.PhysicsBench/Program.cs) prints the metrics and CPU cost for the current runtime as JSON lines and fails if a scene tunnels or a repeat differs. The [terrain tests](../tests/Mantis.Tests/RigidTerrainTests.cs) cover seams, slopes, ledges, rough ground, fast impacts, digging, streaming and saves. The [ball joint tests](../tests/Mantis.Tests/RigidBallTests.cs) cover cones, twist, drives, disabled bodies, rays and saves. The [query tests](../tests/Mantis.Tests/RigidQueryTests.cs) compare rays, casts and overlaps with a march along the ray, with separating directions and with a search over every body on random worlds. The [shape tests](../tests/Mantis.Tests/RigidShapeTests.cs) cover capsules, cylinders and meshes, their seams and fast impacts. The [trigger tests](../tests/Mantis.Tests/RigidTriggerTests.cs) cover events, layers and saves, and the [slider, weld and motor tests](../tests/Mantis.Tests/RigidHeldTests.cs) compare loads and speeds with the formulas. The [search tests](../tests/Mantis.Tests/RigidSearchTests.cs) keep the order of the pairs the same for rows, fields and towers of bodies, whatever finds them. The [capsule tests](../tests/Mantis.Tests/CharacterCapsuleTests.cs) walk on stairs, slopes, random triangle soups, mesh seams and tumbling slabs, and continue saves bit for bit. The [vehicle tests](../tests/Mantis.Tests/VehicleTests.cs) compare acceleration, braking distance and turning radius with the formulas, and cover springs, curbs, crates, rough ground, lost wheels and saves. The [Overland check](../tests/overland-smoke.cs) repeats a drive at four frame rates and in Chromium. The [WebAssembly check](../tests/rigid-stress-web-smoke.cs) records all 13,020 ticks on the CPU, replays them in Chromium, compares every tick's digest, trigger events and query results and each scene's save and prints the browser cost per scene. A change to the solver that alters results must update the recorded digests.

The [C# tests](../tests/Mantis.Tests/TraversalTests.cs) include 1,800 units/s relative impacts, elevator reversals, insufficient headroom and uphill and downhill walking. The [climbing tests](../tests/Mantis.Tests/ClimbingTests.cs) repeat successful, blocked, cancelled and interrupted mantles on a rising and sliding block twice and require identical traces. The [WebAssembly probe](../tests/physics-web-smoke.cs) repeats three analytic cases along six signed axes at ten offsets. It checks positions and velocities to an absolute tolerance of 0.00001 on the CPU and compares every browser snapshot against that recording. It does the same for capsule characters on a rough mesh, a lift and a collapsing pile. See the [browser setup](testing.md#visual-checks-without-hardware-acceleration).
