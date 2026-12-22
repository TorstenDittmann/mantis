**Moving arrays swap buffers, and submitting can have its own thread**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115), after [the shading change](2026-12-22-cheaper-shading.md). The ideas come from the port of No Man's Village to Mantis.

- A changed vertex or instance array keeps its last contents for motion vectors by swapping two buffers. Before, it copied one into the other every frame.
- The desktop hosts leave out wgpu's own check of indirect draws, a compute pass and a copy before every render pass. `MANTIS_CHECK_INDIRECT=1` brings it back. See [visibility](../visibility.md).
- `MANTIS_SUBMIT_THREAD=1` finishes, submits and presents window frames on their own thread on Windows and Linux. It is off by default. Anything that needs the frame on the queue waits for it first: the next window image, a readback, another submission, idling and closing. See [render profiling](../render-profiling.md).

`window-smoke` runs its X11 probe with the submit thread as well. The time it saves was only measured in No Man's Village, 1.9 ms per frame on the game thread on an RTX 5050 laptop with Windows.
