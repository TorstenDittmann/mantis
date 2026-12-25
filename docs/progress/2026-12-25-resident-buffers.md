**Rendering · Resident pages that arrive during play no longer replace a large buffer**

All [resident pages](../visibility.md#resident-scenes) shared one buffer for their visible instances. When it was full, a buffer a quarter larger took its place. In a first-person game it grew from 224 to 301 MB when many lamp shadows were drawn at once, and making it took 8.6 to 10.3 ms of that frame on an RTX 5050 laptop with Direct3D 12, as that project measured.

- Only a buffer that stays below 16 MB, or an eighth of all of them, is replaced by a larger one now. Pages that do not fit begin another list with at least 16 MB, which costs three more dispatches.
- With `GpuDrivenShadows` the first buffer has room for shadow lists up to `ShadowScratchLimit`, but at most as much as the camera's pages take.
- `GpuHost.ResidentAllocatedBytes` is new: the bytes of shared buffers that the last frame made.

The new check in `resident-smoke` starts with 240,000 instances and adds six pages while the camera moves. Megabytes of new buffers in each frame:

| | First frame | Largest later frame |
| --- | ---: | ---: |
| Before | 96 | 124 |
| After | 125 | 36 |

```sh
dotnet run tests/resident-smoke.cs
dotnet run tests/hierarchy-smoke.cs
```

Not measured: the time on hardware.
