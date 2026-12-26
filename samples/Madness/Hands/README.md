# Hands: the body and its toys

`Hands/Gym.cs` has one short beat for each of these. `MAD_STAGE=gym:rope` starts at one, and `play.cs -- gym` plays them all.
The one who plays by himself can use everything here, so `play.cs` keeps working when a chapter adds it.

## On foot, by itself

`Walk` needs no call for any of this. The ground and the room decide.

| The player | How |
|---|---|
| slides down | `Stuff.Ice`, `Polished` or `Slime` steeper than about 10 degrees, `Snow` from about 40. Left and right steer, pulling back brakes |
| slides under something | crouch while running. 0.8 seconds, eyes at 0.8 m |
| crouches, crawls | crouch, below 1.05 m and 0.65 m of room. The body goes as low as the way asks for |
| squeezes through a crack | from 0.45 m on. `level.Toys.Crack(low, high)` around the crack and half a metre before and behind it |
| wades | `level.Toys.Pool(low, high)`, the surface is the top of the box |
| sinks into snow | `level.Toys.Snow = at => metres` |
| looks back while running | lean left or right |
| falls | hurts from about 8 m/s on. `hero.Tie = new(anchor, length)` is a rope around the waist that catches the fall |

`hero.Stumble(seconds, strength)` trips the player.

## Things to play with

All of `level.Toys`, from `Place.Lay` or from a beat:

```csharp
toys.Put("tin", Sort.Tin, at);                                         // pick up, carry, throw. Sort: Tin, Stone, Bone, Ice, Snowball, Bottle, Block, Crate, Can, Bird, or your own
toys.Mark("lamp", at, .4f, (w, thing) => ...);                         // something to hit. yield return w.Done("lamp")
toys.Slab("door", from, to, half, weight: 2);                          // push it from one place to another. w.Done("door")
toys.Rope("rope", anchor, length, take, goal: landing);                // slide down, climb up, swing, kick off a wall, let go. It is Done when the hands have it
toys.Line("line", a, b, c);                                            // follow it with one hand through a storm: hold use
toys.Wall("ice", foot, top, facing, wide, over, rot: (u, v) => 0..1);  // two axes. Ice above .5 breaks out. w.Done("ice") at the top
```

What a thrown thing knocks over is heard there and not at the player: `level.Racket` says where, how far it carries and when, and the cues are `clatter` and `smash`. As long as the fire button is held, `Arc` shows the way of the throw and where it lands, and `Toys.Aim` turns it a little toward a `Mark` or a foe that is nearly there.
`thing.Lands` is called where it first hits. `thing.Shows`, `slab.Shows` draw the real thing instead of the grey one.

## Work for two hands

`w.Be(new Drill(at))` and then `yield return w.Walking();`. `Flaws` counts what went wrong and `Then` runs at the end.

| | |
|---|---|
| `Drill(at, seconds)` | it kicks and runs hot |
| `Chip(at, facing, wide, tall)` | free something from ice without cutting into it |
| `Steady(at, seconds)` | hold a lamp still, `at` may move |
| `Stack(at, facing, blocks, columns)` | build a wall of snow |
| `Hoist(at, pulls, weight)` | hand over hand on a rope |
| `Bandage(at)` | wind it round, with bare hands |
| `Tune(at, station)` | search the dial, `null` when nobody answers |
| `Examine(at, draw, mark, found)` | turn a thing around and find its mark |

A `Handle` with `Fine = true` needs bare fingers. The mitts come off by themselves, and bare hands freeze.

## Arms

`world.Hero.Trunk` is the rest of him: coat, legs and boots when he looks down, and a shadow with all of him. It shows in every role that says `Stands => true`.
It walks with `Feel.Stride`, which also makes the sound of the steps.

`world.Needs.Eyes(blend)` says what cold, wounds and lost breath do to the sight, and `Art/sky/film.glsl` draws it. `world.Needs.Beats` is true in the tick of a heartbeat.
`new Mitts(left, dye, old: true)` is the bare hand of Dyer as an old man: spots, veins, and two fingers that the frost made shorter. `MAD_STAGE=show:old` shows it.
`Motors` shakes the gamepad: add the name of a cue to its table, with how strong, how long and from how far.

`world.Hero.Limbs` are the two arms. A role says every tick where a hand should be, and springs bring it there. Say nothing, and the arms swing, hold the
torch and shield the face from the wind. Call `world.Hero.Limbs.Draw(scene, world, sight)` in the `Draw` of your role.

| Call | What it does |
| --- | --- |
| `Reach(left, at, fingers, back, pose, quick)` | A hand in the space of the eyes: the middle of its palm, where the fingers and the back of the hand point, and what the fingers do. `quick` is 1 for a calm man and 3 for a blow. |
| `Hold(world, left, at, fingers, back, pose)` | The same for a place in the world. The hand stays there while the head moves. |
| `Grip(left, at, thumb, back)` and `GripWorld(world, ...)` | Close a hand around something long. `at` lies on its axis, and `thumb` is the way along it to the thumb. |
| `Hand(world, left, sight)` | The matrix of a palm, to draw what it holds. |
| `Beam(world, sight)` | Where the torch shines from and to. |

Poses: `loose open flat fist torch pinch cup palm shaft pistol stock fore stick bottle wrap point book pencil`. See each one with `MAD_STAGE=show:mitt-book`
or `show:bare-book`. A weapon needs none of this: the arms follow `world.Arms.Hold` by themselves.

`Art/hands/skins.cs` grows leather, cloth, wool and skin, and `Art/hands/sculpt.cs` makes the arm and the torch. Nothing is scanned or bought.

### Arms of somebody else

`new Mitts(left, dye)` is one arm without springs, for a pilot at the wheel or a friend. Keep one for each arm in the picture.

```csharp
_right.Draw(scene, bar, elbow, "bar", "push", blend, frost: .3f);
```

The matrix is a point on the axis of what is held: X along it, +Y to the back of the hand, +Z to the wrist. Poses made for it are `bar` (15 mm), `knob` (20 mm) and `push`. `MAD_STAGE=show:wheel` shows three of them.

### What the hands hold in a role of your own

A role that is not `Walk` shows arms when its `Draw` calls `world.Hero.Limbs.Draw(scene, world, sight)` and its `Tick` says each tick where the hands are, with `Reach`, `Grip`, `Hold` or `GripWorld`. `Camp/LastLoad.cs` holds a bar that leans, `Camp/StormRope.cs` goes hand over hand, and `Boatman` works the steering oar and the hook of a whaleboat.

`Musher` drives the dogs (bar, whip, knife), `Porter` carries, swings and throws a load, `Boatman` steers and hooks. Each is one object with `Tick` and `Draw`, so another role can take it as it is.

`Lantern.Draw(scene, ring, power)` hangs a paraffin lamp from a point. `Lantern.Mantle(ring)` is where its light comes from.
