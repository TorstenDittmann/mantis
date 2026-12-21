# The Bridge Wakes · Implosion

[CAM-02](../high-end-3d.md#characters-physics-and-gameplay-systems) remains open. The directed film has a new final stunt and can start while detailed textures are still in flight. The shared build is [live on Yeet](https://cool-bird-8ce9.yeet.page/). [Jump review](https://cool-bird-8ce9.yeet.page/?jump=1) starts at tick 3294.

## Release and catch

* [Implosion.cs](../../samples/BridgeWakes/Implosion.cs) places the cell in the tail socket and solves for its velocity using the bike’s slow-motion clock. It separates at 3492 and the two claws meet the casing at 3606. The eight inductors fold out during flight.
* The camera climbs across the tips, pulls back for the inward sweep and drops inside the rails for touchdown. The shader refracts the projected surroundings. Rain, sparks and spall move in world space. The neck and thorax follow the field with different delays. The compression cue starts at 3621, the wave at 3708 and the fork compresses on contact at 3932.
* [SoundDesign.cs](../../samples/BridgeWakes/Art/SoundDesign.cs) can reprint just the two synthesized cues with `--gravity`. A short dip in the loops leaves room for the impact. The complete stereo mix peaked at 0.8913 in the offline 48 kHz run.

## Browser startup

Use [the streaming export](../../website/README.md#the-bridge-wakes) with `--bridge --stream`. The native project still embeds the full-resolution textures. The smaller web assembly has complete, sampleable mip chains. After the premiere signals readiness, [the loader](../../website/bridge-stream.js) requests finer levels in batches of three, verifying each file and handing one upload per animation frame to the renderer. Each host keeps its own overrides. A failed optional request keeps the original texture. The non-aligned image uses the shared CPU fallback.

* The packer checked all 47 BC and ASTC prefixes against the originals. The two-stage release and the one-command rebuild produced identical player directories.
* The three required compressed files total 19,312,730 bytes, down from 101,640,519. JavaScript, the poster and fonts are separate. The detail payload for the tested BC path totals 40,958,471 bytes. The ASTC path needs 39,684,238 bytes including the shared fallback. Both variants are hosted, with one applicable chain requested for each of 24 materials.
* In one fresh Chrome 159 session on the Apple M3 Pro, public click to tick 30 with audible mixer output took 31.6 s, previously 79.7 s. The last mandatory pack arrived at 12.4 s on the player’s clock. First motion preceded all 24 refinements. All subsequently loaded. Network and compilation times vary.
* Local fault injection withheld all upgrades through motion and separately dropped the first detail file during the jump review. Playback continued with 23 refinements, including pause, resume, ending, breakdown and replay. A full public run completed the four studies and replay with zero video requests.

## Validation

The Release build, all 994 unit tests, prepared-asset check, project validation, 4,500-tick verification, [30 and 120 Hz replay checks](../../tests/bridge-wakes.cs), Svelte checks and production site build passed. [The Metal history check](../../tests/bridge-history.cs) reported at most 1.2/255 peak luma change on the five held crops. [The Chrome suite](../../tests/bridge-browser.cs) matched 102 CPU snapshots, including the ejection, catch, collapse, recoil and touchdown. The test deliberately blocked one entry module to verify the failure message. ASTC hardware and mobile network behavior were not tested. Timing on this cut is a startup measurement. The 60 FPS target remains adaptive.
