**Recording draws costs less CPU time**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115). The changes come from the port of No Man's Village to Mantis, where they were found with a profiler on Windows. They were written against an older engine and adapted here.

- Passes walk the draw list by reference. A `Batch` is large, and every pass copied each one.
- Texture bind groups live on the device until a texture or sampler they name is released. Before, every command buffer made its own.
- A render pass skips vertex and index buffers that are already bound.
- The sun shadow cache keeps one object per static caster and compares references. An entry goes with the scene that last listed it, so it cannot keep an unloaded level in memory.
- Only casters within a lamp's reach get a key for the local shadow cache.

**Measured** on Lavapipe with four CPU cores, The Courtyard at 320 × 240, Standard, 40 frames, two runs each in turn. CPU ms per frame:

| | Before | After |
| --- | ---: | ---: |
| Submission | 5.69, 6.01 | 5.19, 4.77 |
| Color pass | 0.88, 0.89 | 0.19, 0.18 |
| Depth pass | 0.55, 0.57 | 0.24, 0.23 |
| Shadow pass | 0.38, 0.42 | 0.31, 0.25 |

Pictures do not change. A software renderer shares the CPU with the recording, so repeat this on real hardware before quoting a frame rate.
