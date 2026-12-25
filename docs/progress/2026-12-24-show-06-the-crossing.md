**SHOW-06, The Storm is now a way over a container ship in first person, December 24, 2026.**

[The Storm](../../samples/Storm/README.md) for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316) is made anew after reviews by a person: bigger, in first person, on a rough ocean and with one thing to do. It replaces the fishing boat and the pier of [December 23](2026-12-23-show-06-the-storm.md). The captain of a container ship of 208 m carries 200 doses of medicine from the bridge to a helicopter at the bow, while a hurricane goes over the ship.

- After a fourth review the captain has one goal instead of a round of chores. A marker and a line at the top lead to it. Six places lie on the way, and each has its own light, weather and danger: waves on the long walk, sliding containers, burning oil, a flooded hold without light, open hatches, and a last wave at the bow.
- The fire makes sense on a wet ship: oil drips from holed tanks, a wave beats the flames down into steam, and they come back until foam covers the oil. The sea is lower in that part, and it no longer stands over the rail without coming in.
- The side plates of the ship, the tanker and the helicopter faced inwards. From outside one looked through them, so the ship had no body. The test now looks at the ship from the sea.
- The simulation holds the long waves, two single waves, the ship, its lashings, loose and floating containers, fires, the water in the hold, the captain, the tanker and the waterspouts. The picture draws the same waves.
- Water that hits the ship is computed. [splash.cpp](../../samples/Storm/Art/splash.cpp) is a FLIP solver with up to four million particles for two impacts, a wave at the side and a bow that falls into a crest. The game plays back 24,576 pieces of each one. A wave that stands over the rail pours over it, and a crest buries the bow.
- The ship parts the sea after a fifth review. Before, the waves ran through her hull as if she were not there. [Swash.cs](../../samples/Storm/Swash.cs) simulates the water around her on a grid: she throws it aside at the bow, waves pile up on the side that they hit and are lower on the other, and foam and a wake stay behind her.
- After a sixth review nobody sees through the front of the ship any more. Dry parts of the water on the hatches hung in the air before the raised deck and showed the sea in place of the deck, the step up to it faced the wrong way, and the tip of the bow was open. The test now looks for open places in the plates from the way to the bow. It does not see the water, which only the shader places.
- Water on deck lies on the ship. Its foam used to stay where the sea was, so it raced aft at the speed of the ship. Now only the front of a wave is fast. The rest sloshes to the lower side, falls over the edges of the hatches and drains.
- On a Mac the game stood still twice for about half a second, because spray and waterspouts were not prepared while loading. The test now checks that everything on the way was.
- Lightning, lamps, a torch and a burning tanker light the night. Sound waits for its distance at 343 m/s.
- `mantis playtest` found that the captain's eyes went through a pipe over the stairs out of the hold. The pipes now climb before the stairs. The test looks at every place where the captain can stand and asks for 20 cm of free space around the eyes. That also moved a beam over the stairs to port, and the captain now walks around the legs of the mast and of the landings in the hold.
- The first thunder no longer stops the game for up to 59 ms. The game decodes short recordings while it loads, and recordings of three seconds or more decode in small pieces while they play.
- Each place is a checkpoint. Waves that catch the captain without a hold break doses, and the doses that are left are the score.
- 101 sounds and an orchestra score are mixed from 225 CC0 recordings. Scripts build all models from CC0 scans. [ASSETS.md](../../samples/Storm/ASSETS.md) lists them.
- `mantis export web --player` builds the page for players, with the start screen in [Web/](../../samples/Storm/Web). It is [live](https://cool-tree-72cd.yeet.page).

No engine file changed.

```sh
dotnet run -c Release tests/storm-smoke.cs
```

It passes on Linux x64 with software Vulkan and in Chromium. The demo has the case in the basket at tick 5,293 with all 200 doses, and reaches the same state in every run. The browser reaches the same state as the desktop at 354 moments. Four pictures from both renderers differ by less than 1.3 of 255 on average. The test also skips the opening, reaches the helicopter with a player's keys, lets go before every wave, breaks all doses and comes back at the last place, and walks to every point that can be reached to look for traps. It checks that the bow throws water more than 3 m up on both sides, and that a wave stands higher on the side it hits.

A player who dawdles and misses some waves brings 140 doses in three and a half minutes. One who misses most of them brings 20 in more than five.

On a Mac with an M3 Pro, 1512 by 949 pixels took 13.2 ms on average before these last changes, and 99 of 100 frames took less than 25.1 ms, with the render scale between a half and one. The water in the air is the heaviest part: up to six impacts at the side and two at the bow, with a third of the pieces beyond 120 m.

Not tested: controllers and a visible window on Windows. The issue stays open for a review by a person.
