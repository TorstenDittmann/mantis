**The occlusion blur reads one image, and full shade skips contact shadows**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115), after [the resident culling change](2026-12-22-resident-culling.md). Both ideas come from the port of No Man's Village to Mantis.

- The traced occlusion image stores the depth beside the occlusion, in 24 bits, so the blur reads one image instead of two. Its distances and weights are the same as before.
- A lit pixel that the sun map already shades completely no longer marches for contact shadows, which could not darken it further.

The nine samples with prepared surfaces are prepared again. Only their surfaces and records changed.

**Measured** on Lavapipe with four CPU cores, Courtyard at 320 × 240, Standard, 40 frames, two runs each in turn: the occlusion stage went from 7.28 and 6.05 ms to 5.86 and 5.45 ms. The opaque stage stayed within the spread of the runs. No Man's Village measured the occlusion at 0.73 ms before and 0.26 ms after on an RTX 5050 laptop, with an older engine, so repeat it on real hardware.
