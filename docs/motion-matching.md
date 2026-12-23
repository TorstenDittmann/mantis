# Motion matching

Motion matching picks the next moment of animation by searching through recorded or generated takes. Ten times a second it looks for the frame that continues the current stride and best follows where the character should go. You supply takes of starting, stopping and turning, and need no states or transitions between them.

The last 25 seconds of [Drillyard](../samples/Drillyard) show it next to a [blend space](animation.md#state-machines) and a state machine with trimmed start, stop and turn clips. All three follow the same orders.

## Build the database

Each clip needs its travel on one bone. [`RootMotion.Extract`](animation.md#root-motion) takes it out. Build the database once per rig and share it between characters.

```csharp
MotionClip[] takes = [.. rig.Clips.Select(c => RootMotion.Extract(rig, c, "root"))];
var moving = new SkinnedModel([.. rig.Parts], [.. rig.Bones], takes);
var motions = new MotionDatabase(moving, new MotionFeatures("hips", "foot.L", "foot.R"),
    new("stand", Loop: true), new("walk", Loop: true), new("run", Loop: true),
    new("take_starts"), new("take_stops"), new("take_turns"));
```

The takes decide the quality:

- Record each kind of stop and turn at several moments of the stride, with either foot in front. A search cannot find a stride that is not there.
- Let the character start and brake in the takes about as fast as the game asks for. Tune the half-lives of `MotionSteering` to the takes.
- Include one loop for standing and one for each steady speed. A take can hold many moves in a row, and its order does not matter.
- Keep planted feet still. Sliding in a take shows in the game.

## Play it

`MotionSteering` turns a wish, such as a stick direction, into a smooth body and predicts its path. `MotionMatcher` finds the motion for that path and reports how far the character travels.

```csharp
private readonly MotionMatcher _matcher = new(motions, "stand");
private readonly MotionTarget[] _path = new MotionTarget[motions.Features.Horizons.Length];
private MotionSteering _body = new();

protected override void OnTick(GameInput input)
{
    _body.Wish(stick * speed, stick == default ? _body.WishedYaw : MotionSteering.Heading(stick));
    _body.Update(1 / 60f);
    _body.Predict(motions.Features.Horizons, _position, _yaw, _path);
    _matcher.Update(1 / 60f, _path);

    RootStep step = _matcher.RootDelta;
    var (move, turn) = _body.Correct(_position, _yaw, step, 1 / 60f);
    _position += step.Velocity(_yaw, 1) + move;
    _yaw += step.Turn + turn;
    _matcher.Evaluate(_bones);                            // Then blend, add IK and draw as with an animator.
}
```

- **Who moves the character.** The clip does, so planted feet stay in place. `Correct` pulls it toward the steering by at most 15% of the ground it covers. Every correction slides the feet by the same distance. Pass a lower `fraction` for steadier feet, or a higher one for a tighter path.
- **Walls.** Pass the step to [`CharacterMotor.Follow`](animation.md#root-motion) instead of adding it. Then set `_body.Position` to where the motor stopped, so the steering does not walk on through the wall.
- **Changes.** When the matcher goes to another frame, the difference between the two poses fades out with `FadeHalfLife`. The pose and its speed do not jump.
- **Searches.** `Interval` sets the time between searches. A sudden change of the wish and the end of a clip search at once. `Reluctance` is how much cheaper another frame must be before the matcher goes there.
- **Other actions.** Lay reloads or waves over `_bones` with [`Bone.Lerp`](animation.md#pose-a-rig-yourself), or fade to an `Animator` for a jump. The matcher does not play the clips' [shapes](faces.md).
- **Uneven ground.** [Foot placement](animation.md#foot-placement) works on the evaluated pose. It also locks the last bit of sliding.
- **Seeking.** Save `Capture()` and a copy of the `MotionSteering`. `Restore` continues inside a fade with the same pose.

## Tune the search

A search compares the position and speed of each foot, the speed of the hips, and the position and facing on the path at each of the `Horizons`. Every group is scaled by its spread over the takes, so the weights in `MotionFeatures` compare directly.

| If the character | Try |
| --- | --- |
| Follows the path too loosely | More `PathPosition` or `PathFacing` |
| Changes feet or stumbles | More `FootPosition` or `FootVelocity`, or takes at more moments of the stride |
| Starts turning too late | A shorter first horizon |
| Changes clips too often | More `Reluctance` |

`Clip`, `ClipTime`, `Cost`, `Compared` and `Changes` show what the matcher does. A high `Cost` after a wish means that no take fits it. Put them into the game's state to read them in a trace.

## What it costs

Drillyard measures the three approaches on the same 25 seconds of stops, turns back and changes of direction. A foot counts as planted within 1.5 cm of the ground.

| | Blend space | Trimmed clips | Motion matching |
| --- | ---: | ---: | ---: |
| Planted feet slid | 7.50 m | 6.16 m | 2.97 m |
| Ticks with a foot sliding above 0.5 m/s | 246 | 197 | 55 |
| Fastest slide | 6.5 m/s | 3.8 m/s | 1.3 m/s |
| Largest change of a joint's speed in one tick | 6.9° | 8.9° | 13.6° |
| Deepest ankle below its height when planted | 5.3 cm | 1.5 cm | 4.7 cm |
| Furthest from the steering | 0 m | 1.44 m | 0.26 m |
| Memory of clips and features | 0.1 MiB | 1.1 MiB | 7.9 MiB |

The largest joint change of motion matching comes from turning back at a run 1.2 seconds after starting. The trimmed clips wait for a foot to lift before they start, which is why they fall behind.

The database holds 303 seconds of takes in 9,142 frames. A search compares about 4% of them, because bounds around runs of frames rule out the rest without changing the result. It took a median of 63 µs on a shared cloud CPU, with a change of clip included. Print the numbers for your machine with `dotnet run tests/drillyard-smoke.cs`.

Use a blend space for characters that are far away or many. Use motion matching where the player watches the feet.
