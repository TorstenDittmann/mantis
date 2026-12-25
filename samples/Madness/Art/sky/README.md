# Light, snow and weather: how to use them

Sky owns this folder and `Sky/`. Write to its thread if something here does not do what your place needs.

## Light

`World.Air` is all you set. `Heaven` turns it into the sun, the sky, fog, exposure and grade.

- `SunHeight` and `SunWay` place the sun in degrees, `SunWay` clockwise from north (-Z). At 8 to 14 degrees shadows are five times as long as a man is tall, so turn `SunWay` until light rakes across your place or comes from behind it. A cliff in the wrong place puts a whole beach in its shade.
- `Cloud` hides the sun from .3 on and closes the sky at .9. `Snow` does too.
- `Deep` is 1 where nothing of the sky arrives. Only lamps light it, and the torch sends some light back from what it hits.
- Flat snow in the sun is exposed to about three quarters of white, whatever the weather. Judge your materials against it: black rock has an albedo of .05 to .12, old wood .15 to .3, dirty canvas .3 to .45, and nothing but fresh snow is above .85.
- In the deep `Lamps.Few` keeps the eight lamps that matter most to what the eye sees (four at the lowest setting) and fades the others out. Lamps with shadows always stay.
- Lamps go into `sight.Lights`. A candle has about 1 to 3, a storm lantern 6 to 15, a torch 60 at its rim and 500 in its middle.

## The colour script

`Sky/Palette.cs` holds a row for each chapter: exposure, warmth, tint, contrast, colour, corners and frost.

| Chapters | Look |
| --- | --- |
| 1, 2 | thin and golden, then white noon. Shadows are blue, never black |
| 3 | warm lamp on white stone, cold daylight from the hole |
| 4, 5, 6 | grey takes the colour away. A copper sky in 5 is the last warmth outside |
| 7, 8 | cold grey steel overhead, low red sun, long blue-grey alleys |
| 9, 10 | nothing but the torch, then a brown dusk |
| 11 | colours too rich for a man's eye |
| 12, 13 | white bodies in green-grey mist, then torch, slime and hard contrast |
| 14 | violet, and the last red |

## Snow

- **Land:** `Level.Land` draws it by itself from what its `Stuff` is. For your own terrain drawing use `Snow.Ground` with the vertex color from `Snow.Shade`: snow in R, how hard it is in G, ice in B.
- **Things out of snow:** a mesh with `Shading = Snow.Block`. The instance color says how hard, how dirty and how bloody it is, each from 0 to 1.
- **Snow on your own things:** put the line `//+ ../sky/snow.lib.glsl` at the top of your surface function, name the copy `x.generated.glsl` in your recipe, and call `snow(s, i, snowLies(i.normal) * amount, hard)` at its end. `Art/recipes.cs` puts the file in. The material needs `Scatter = new(.10f, .13f, .17f), ScatterDepth = .012f`.
- **Tracks:** everybody who walks leaves prints by itself, and each kind its own: boots, paws, feet with five points. Bodies, blasts and blood follow from the cues `land`, `hurt`, `dies`, `blast` and `impact`.
- **Close to the eye** the snow is a real surface, 15 centimetres deep on `Stuff.Snow` and 9 on `Stuff.Packed`, see `Sky/Cover.cs`. Feet and the foot of a thing stand in it, so let your things reach the land below. It leaves out rooms with a `Shelter` above .5.
- **A roof of cloud:** `Air.Lid` hangs dark slate over the whole sky. It ends far out toward the sun, so give it a sun of three to five degrees, and copper light comes in flat under it. Leave `Cloud` at 0. Chapter 5 has it.
- **High up:** `Air.Thin` is 0 at the sea and 1 at seven thousand metres: a sky nearly black overhead, and a whiter sun. Chapter 7 climbs into it.
- **Sun on the sea:** `Glitter` lays a path of sparks toward the sun wherever a chapter has the `Sea`.
- **Night in a storm:** `Air.Dark`, see `Gale.Nightfall`. The eye does not brighten it again, so lamps are what one sees by.
- **Haze lies low.** It pales what is far away along the ground and leaves the sky blue. Its march takes even steps, so a long way needs many: steps of hundreds of metres show as a grid of dots in still pictures.
- **Prints go again:** wind and snow fill what somebody walks in the game, in minutes on a calm day and in ten seconds in a storm. A `Press` that you add yourself stays, like an old one frozen hard.
- **Drifts** pile up by themselves against every solid that stands on the land, in all chapters below zero degrees. They are soft, up to half a metre deep, and grow when somebody builds a wall.
- **Globals** that every surface function may read: `sunward`, `sunshine`, `skylight`, `windborne`, `breeze`. The top of `snow.lib.glsl` says what is in them. Ten more values are free. Both textures are taken.

## Weather as rules

`Sky/Gale.cs` answers these questions for a tick, for the player and for foes alike. The picture shows the same numbers.

| Call | Answer |
| --- | --- |
| `Gale.Gust(world, at)` | the gust now, from .2 in a lull to 1.8. It travels with the wind, so it arrives upwind first |
| `Gale.Sight(world, at)` | metres at which a dark figure is lost in the air |
| `Gale.Shows(world, from, to)` | whether one can make somebody out: no wall between, and the air lets it through |
| `Gale.Lee(world, at)` | how well walls and drifts keep the wind off, from 0 to 1 |
| `Gale.Fill(air)` | how much of a footprint the weather fills in a second |
| `world.Trail.Next(from, after)` | the next step of the hero for a foe that follows the tracks, or null when the snow has covered them |
| `Gale.Wind(world, at)` | what a body feels there, in metres a second |

`Snow` at .3 only softens the distance, .5 hides what is 100 metres away, .7 leaves about 30 metres, .9 about 10, and 1 about 6. `Drift` is snow that streams along the ground: .3 to the ankle, 1 to the hip.

## Mist and breath

`Air.Mist` above .02 in the deep fills the floors that one can reach from the hero: .15 to the ankle, .45 to the hip, 1 over the head. Everybody who walks parts it, a wide `Girth` pushes it ahead, and it closes in a few seconds. Breath shows below four degrees, by itself, for `Person`, `Dog`, `Penguin`, `Seal` and the hero. An Old One and a shoggoth have none.

## Weather that goes on by itself

`Sky/Hours.cs` holds the hour of every chapter and what its weather does while it is played. A chapter names its first air, the table changes it from beat to beat, and
`World.Blow` still works for a moment of its own. A save that begins in the middle finds the right sky.

A gust with an edge is a squall: `Gale.Strike(world, at, after, stays)` sends a wall of snow over the land that is here after some seconds. The wind holds its breath
before it, so one can see it come. The rules and the picture read the same squall through `Gale.Gust`.

Light under water is `Shallows.Draw(scene, sight, surface, ticks)`: threads on whatever lies below, shafts and the surface from beneath. It works on the finished picture and
needs nothing from what it falls on. `carved: 1` draws the threads like cut lines.

## Smoke on the sea

Chapter 1 begins before the weather, under a closed roof of slate (`Air.Lid` with `Air.Cloud` at 1). `Air.Mist` is how thick the smoke of the sea is and `Air.Low`
how low it lies: at 0 it hides everything, at 1 it is a few metres deep and whatever is tall stands out of it. So the ice barrier appears when `Low` rises.
`Sky/Smoke.cs` adds banks that drift through it and a lamp on each boat. `Hours.cs` has the times, and the chapter calls `Hours.Crown` where the way they have
rowed decides.
