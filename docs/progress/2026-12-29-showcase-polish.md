**Showcase cameras, hands and materials**

No roadmap ID. The scope follows the games, scenes and films in [the gallery](../../website/src/lib/site.ts). The changes live in the samples. Website exports and promotional recordings are separate builds.

| Work | What to look for |
| --- | --- |
| Deepglow | The miner carries the pick diagonally. The left fist anchors the handle just above the butt. The right hand lifts the head, slides down to meet the other hand and returns up the shaft on recovery. Check the point against the reticle, then face a nearby wall to check the light and the first-person depth range. |
| Hush and Oathbreaker | Turn quickly beside a doorway or back against a column. Check the creature's fingertips as they leave the wall, the lantern handle in the left hand and the knight under an arch. |
| Night Parade and At the Mountains of Madness | Watch the order the fingers release the sword or close on a tool. In Madness, the wrist and beam follow the same interpolated camera roll. Check cloth stitching, frost and armour at a distance. |
| Spanbreaker, The Bridge Wakes and Kerfuffle | Check the hands against the handlebars and steering wheel. Cycle Spanbreaker into helmet view, look back and return, then try a jump and a crash. |
| Switchback and Slipface | Follow a turn at speed. Check the camera around the vehicle, the landscape, gauges and course information on a narrow display. |
| Holdfast, The Expedition and The Storm | Follow a reach to stone, rope, railing and tools. Look for wrist contact, glove orientation and a clear view of the next hold. |
| Emberdeep, Halves and Gloop | Check the torch on landing, the blade and score on a multi-cut, and the character in the narrowest pipes. |
| First Light, Clerestory, Ornithopter and Pelagic | Watch the focus and framing through a full camera move. Check the knight, stained glass, dial, wing motion and reef. The updated crest model is paired with its Sculta source. |
| Onsen, Kerbside, Lamplighter and Touchdown | Check the end of the bathing loop, turn signals and reflections, fountain and lantern light, and manual framing through landing dust. |
| Glasshouse, Footlight and Kopje | Check the hanging vines against glass, subtitle fades under the performer, and the outline of the hills against the sky. |

**Focused checks**

Build each sample in Release separately. Follow the sample READMEs for generated art before rendering. For the camera checks run the following from the repository root.

```sh
dotnet run -c Release --file samples/Hush/Art/rules.cs -- camera
dotnet run -c Release --file samples/Deepglow/Art/rules.cs
dotnet run -c Release --file samples/Madness/Art/camera.cs
dotnet run -c Release --file samples/Madness/Art/grip.cs
dotnet run -c Release --file samples/Oathbreaker/Art/fight/view.cs -- 1 ilie matei toma thralls strigoi radu --portrait
```

The Deepglow check samples the whole swing at half-tick intervals in portrait and landscape. It measures hand positions relative to the pick, wrist alignment with the sleeves and the projection of the actual steel tip at impact. The helmet projection and look-back checks are in [the Spanbreaker smoke test](../../tests/spanbreaker-smoke.cs).

**Second visual pass**

- In Deepglow, watch the lift at tick 290 and a swing from the floor of the mine. The pick disappears when fully stowed. Both cuffs follow the wrists, with canvas folds and stitched leather edges. A bundle of dynamite has a red paper wrapper, pale end caps and a lit fuse. Patterns and pulses vary across the luminous mushroom caps.
- In The Expedition, the thumbs point up the halyard and the elbows follow the grip down the rope. Both wrists stayed within 26 degrees of the forearm across 16 sampled poses. In Holdfast, check the moving timber as the camera reaches the landing near tick 518.
- On a narrow screen, check Hush dialogue over a lit doorway and both fighters during a locked Oathbreaker duel. The camera probe now uses the same field of view as gameplay.
- Follow the kerbs through a turn in Switchback. The top of the road faces up and the markings have texture coordinates. Check the speed and boost needles from inside the helmet in Spanbreaker, the drivers through the Kerfuffle countdown and tool use under the captions in The Storm.
- In Halves the same length of blade follows the cut. In Emberdeep the flame clears the hood and signs fade as the camera leaves. In Kerbside look for the new handles, trim, wheel vents and their reflections as the taxi passes.
- In Madness, approach the ice in `MAD_STAGE=cave:ice` or practise in `MAD_STAGE=gym:chip`. The character walks to the wall and bends to reach the lower corners. The pick and fist share a grip axis. The ice stays visible up to contact and the character rises only after the final strike. The axe used to brake on ice, boat hook and sled driver's tools use the same camera roll as the hands. For Night Parade use `NIGHT_STAGE=drill:guard,right,thrust,lamp@10`.
- The Storm has individual finger arcs around its case handle and tools, with folded slicker cuffs. Spanbreaker's helmet view keeps the animated sleeves and excludes the collar. In Footlight, the brows, stubble and wool have separate highlights. In Onsen the face gets a little reflected sky light when the sun moves behind it.

**Verification**

All 27 sample projects built in Release. The Deepglow replay verified through tick 12271 with all three hearts placed. The Hush checks cover a reversal, clearance from the hunter and the heading seam. The Madness check compares the actual wrist projection against its camera-space position through a rolling turn. In one locked duel with Ilie, the Oathbreaker camera probe reported no off-screen, crowded or behind-stone frames.

Spanbreaker, Kerfuffle, Switchback, Slipface, The Storm and Kopje completed their replays. The driving and first-person checks sampled 56 moments at three aspect ratios. Holdfast, Halves, Gloop, Emberdeep, The Expedition, Footlight and Glasshouse passed replay verification. A separate CPU check covered 24 moments in the other nine scenes and films at portrait, square, 4:3 and 16:9. It checked finite mesh coordinates and camera matrices and unchanged gameplay state across draws.

The Release suite had 2971 passes, 12 failures and one optional skip. The vertex-cache timing check passed on its own after build contention eased. All 13 build-stamp tests passed using a temporary directory inside the checkout, away from an empty Git metadata directory above the default temporary files. The optional image test passed with `MANTIS_TEST_PILLOW=1`.

The second pass sampled all 27 entries with software Vulkan. The review included 26 games or scenes in their environments, including the ice wall in chapter three of Madness. Night Parade used its first-person rig, shaders and camera on the sword drill stage, without the rest of the world. The six Oathbreaker fights above reported 0.0% of ticks outside the portrait margins. The narrow combat overlay was checked separately. The four-aspect scene checks now cover 26 moments. Footlight passed 13 lip closures, five open vowels, six blinks and twelve seeks. Single frames can still show fine hair aliasing.

The Madness grip check requires the prepared art. It measures the rendered axe point against the nominal face of each block six ticks after release, including the last strike as the player leaves the task. It also checks the struck layer is still drawn on that frame. The worst distance was 5.72 mm over 17 practice swings and 6.86 mm over 17 swings in chapter three. The check uses the centre of the face before surface roughness. A separate check compared each tool in hand space at three camera rolls and three points between ticks. The greatest drift was 0.024 mm across the boat hook, sled driver's knife and braking axe.

The Deepglow guide image and gallery thumbnail are fresh game captures. Browser playback and physical GPU performance remain untested. No web players or videos were published.
