# Make a good game

A game that builds and passes its replay can still be dull and look unfinished. This guide is the way from an idea to a game that is worth playing, for a coding agent or a person. It covers the order of work, what to check in each round and where Mantis already has the parts.

## Work in this order

1. **Say the game in one sentence:** who you are, what you do again and again, and what makes that hard. "A lighthouse keeper rows out at night to bring boats home before the lamp burns out." If the sentence has no verb that the player does with their hands, change it.
2. **Build one minute, not one tenth of every part.** One place, one goal, one danger, from start to end, with final light, sound and movement. A second level made from a dull first one is dull too.
3. **Make the main action feel good with nothing around it.** Walking, rowing, throwing or driving in an empty room must already be pleasant. Do this before enemies, scores and menus.
4. **Look, listen and fix** in [rounds](#improve-it-in-rounds) until the minute is good.
5. **Then add more:** the next place, a new use of what the player already knows, a menu, saves.

Look up every system before you write it. `mantis docs search climb a ledge` or the MCP tool `docs` find the guide, and the [examples](#where-to-start) are whole games in one file that you can copy.

## Make it fun

- **A goal in sight.** Within ten seconds a player knows where to go, because they see it: a light, a tower, a person who waves. Do not explain it in a paragraph.
- **Choices, not chores.** The fast way is risky, the safe way costs time or light. If one answer is always right, it is not a choice.
- **Teach by place.** Let the player meet a new thing where failing costs nothing, then use it under pressure, then mix it with another one.
- **Lose for a clear reason.** Show danger before it hits: a sound, a pose, a shadow. After a failure play again within two seconds, near where it happened.
- **Rise and rest.** Follow a tense part with a quiet one with something beautiful to look at.
- **An end.** The player wins, sees what they did and can play again.

Play it yourself after each change with [steps](agent-play.md) such as "walk to the door and open it", and save the way as the game's replay.

Read numbers out of a replay instead of guessing: how long the way takes, how often the reference replay is hit, how close a jump is. `run` with `verify` and `inspect` show them.

## Make every action answer

An action has an answer in the same tick that the player can see, hear and feel. A blow is a wind-up, a stop of a few ticks, a shake, sparks, a heavy sound and something that flies off. The [impact example](../examples/impact.cs) has all of them, and [game feel](game-feel.md) has the parts.

- Speed up within 6 to 10 ticks and stop a little faster. Give a jump some ticks of forgiveness after an edge and before landing. The character controllers in [physics](physics.md) and [2D games](2d.md) do both.
- Fall faster than you rise, and let a short press jump lower.
- Smooth the camera, keep it out of walls and look a little ahead in the direction of travel. Use the [camera rigs](cameras.md).
- Nothing starts or stops at once. Use easing and springs for doors, lamps, menus and numbers.
- A strong shake or a flash loses its force when it happens all the time. Keep it for the big moments and give players a way to turn it down.

## Make it look finished

You do not need asset files for this. Shapes, textures, motion and sound can all be made in code. When the game has models, scans or recordings, the same rules apply.

- **Light first.** Decide on one main light with a direction and a color, and a second one that contrasts with it, such as warm lamps in blue night. Leave parts dark. The [night example](../examples/night.cs) builds it up in numbered steps. Use [day and night](day-night.md) outdoors and [local lights](local-lights.md) indoors.
- **Air.** A little [fog](atmosphere.md) separates near from far, carries light and hides where the world ends.
- **No flat colors.** Real surfaces vary: brick by brick in tone, worn at the edges, dirty near the ground, wet in the low places. The [materials example](../examples/materials.cs) makes stone, wood and metal with normal and roughness maps in code. See [materials](materials.md) and [surface shaders](surface-shaders.md).
- **No bare boxes.** Round the edges so that they catch light. Build shapes from [outlines, sweeps and lathes](shapes.md). Give things a size that a person fits to: a door is 2 meters, a step 18 centimeters.
- **Three sizes of detail.** Large forms that you know by their outline, middle parts such as beams and windows, and small ones such as bolts, leaves and cracks. A place that lacks one of the three looks empty or noisy.
- **Things that belong there.** Ask who lives here and what happened. Tracks, a chair that fell over and a lamp that is still on tell more than text.
- **Everything moves a little.** [Wind](wind.md) in the grass, dust in the light, flames, [water](water.md), cloth, a flickering lamp.
- **People move like people.** Weight shifts, arms swing against the legs, feet stay where they stand, the head looks where the character goes. The [figure example](../examples/figure.cs) does it without an animation file. See [animation](animation.md) for imported clips.
- **Few colors.** Three or four that fit together, and one bright color only for what matters to the player.
- **End with the picture as a whole:** [exposure](hdr.md), bloom, ambient occlusion and [color grading](post-effects.md). They help a good scene. They do not rescue a flat one.

## Make it sound real

Half of the atmosphere is sound. Start with the [sound example](../examples/sound.cs), which computes all of its sounds, and [audio](audio.md).

- Each place has a bed that never stops: wind, water, a hum, insects. Change it from room to room.
- Mix a sound from layers: a short click, a body, and a tail of noise. Vary pitch and volume a little every time, so that ten steps do not sound like one.
- Footsteps follow the ground and the pace. Big things sound low and slow.
- Put sounds in the world, with walls that muffle them and rooms that echo.
- Music leaves room. Silence before a fright or a victory is stronger than another layer.

## Keep text small

Show it instead. A player reads a few words on a sign, one line of [dialogue](dialogue.md) or a button prompt that goes away after its first use. No walls of text, no list of controls over the game and no debug numbers. The [menu example](../examples/menu.cs) keeps controls and settings in the pause menu, where they belong.

## Improve it in rounds

A first version is a draft. Do at least three rounds before you show it.

1. **Run [`mantis playtest`](playtest.md).** It finds faults such as flicker, buzzing sounds and a player who is stuck, and draws a sheet of the whole run.
2. **Take pictures** of the start, the busiest moment, the darkest place and the end, with `capture` or `sequence`. Open the images and look at them. `sequence` can also [write the sound](audio.md#record-the-sound) of the same ticks to a file.
3. **Name the three worst things,** as if somebody else had made it. Be exact: "the floor is one flat gray", "the guard slides when he turns", "nothing says that the door is open". "Could be more polished" is not a finding.
4. **Fix the three,** the worst first.
5. **Take the same pictures again** and compare. Keep only what became better.

Ask these questions in each round:

- Would a stranger know what to do from the first picture, without text?
- Is there a clear thing to look at in every picture?
- Does anything look like a bare box, a flat color or a floating object?
- Does each action have something to see and something to hear?
- Is there a stretch of ten seconds in which nothing happens and nothing is beautiful?
- Does it hold its frame rate? See [profiling](render-profiling.md) and the [geometry audit](geometry-audit.md).

Then let a person play and watch without helping. Where they stop, the game is unclear. Where they smile, make more of it.

## Where to start

Start from a [template](projects.md) with `mantis new MyGame --template third-person`, which gives you a camera, controls and a pause menu, and take the parts that you need from the examples. Each example is a whole game in one file with a replay. Print one with `mantis docs example-walk`, or copy it over the `Game.cs` of a new project.

| Example | Shows |
| --- | --- |
| [arena](../examples/arena.cs) | Shots, health, waves, items, a locked door and a new try. Explained in [recipes](recipes.md) |
| [walk](../examples/walk.cs) | A character that walks, jumps and climbs, with a camera |
| [figure](../examples/figure.cs) | A person who moves naturally without an animation file |
| [enemy](../examples/enemy.cs) | A guard who patrols, sees, hunts and gives up |
| [impact](../examples/impact.cs) | A blow with weight |
| [physics](../examples/physics.cs) | Crates, a door and an area that notices who enters |
| [materials](../examples/materials.cs) | Stone, wood and metal made in code |
| [night](../examples/night.cs) | Lamps, fog and wet ground |
| [sea](../examples/sea.cs) | A boat on waves |
| [sound](../examples/sound.cs) | Wind, fire, steps and music made in code |
| [menu](../examples/menu.cs) | Title, pause, settings and saved progress |
| [platformer](../examples/platformer.cs) | A 2D level with lamps, spikes and coins |
