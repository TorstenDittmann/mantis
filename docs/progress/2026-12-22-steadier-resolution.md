**Dynamic resolution notices late frames and keeps its targets**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115). Both ideas come from the port of No Man's Village to Mantis. [Dynamic resolution](../dynamic-resolution.md) describes the result.

- A measurement uses the average of its frames, without the two slowest, when that is above their median. With display sync, late frames took two refreshes and the median hid them until they were half of all frames.
- An adapting host keeps the last sets of render targets, up to 256 MB, so returning to a scale does not make them again. `GpuHost.TargetBytes` includes them.
