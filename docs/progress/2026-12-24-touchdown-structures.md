**Touchdown: every structure fails in its own way, a wider view and a film mix**

Follows [the first version](2026-12-23-touchdown.md). Torsten's review said that all buildings fell apart alike, that the camera was too close to see the tornado, and that the sound was poor.

- Buildings are grouped into framed sections in `Bracing.cs`. `Frames.cs` weighs the wind load on each section against its strength and what still braces it. Roofs hinge, stud walls fold, brick falls in slabs, tin curls and tears, the tank bursts and the elevator topples whole.
- The storms are smaller and farther away, so all five shots show the funnel from the cloud to the ground.
- 55 sounds and the score are built from CC0 recordings by `Art/sounds.cs`. `Sound.cs` mixes them with fader lines over the film's seconds. No engine code changed.

What it showed:

- When every break makes a sound, the mix is flat and loud. Letting one break in front at a time and pulling everything down for a third of a second before a hit gave the hits their size.
- The film measures about -15 LUFS with a true peak near -1 dBFS.

Next: Torsten reviews the film. Then add it to the README, `visuals.yml`, the examples smoke test and the maintainers' map.
