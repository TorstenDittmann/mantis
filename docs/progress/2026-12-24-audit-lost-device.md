**Engine audit, a lost graphics device, December 24, 2026.**

- A browser game goes on after its graphics device is lost. It used to stop with an error until the player reloaded the page. The page now keeps its last picture, opens another device and builds a new renderer on it, which takes over the settings and the sharper texture levels. The simulation holds meanwhile and continues at the same tick. After three losses within a minute the page gives up and says so.
- `mantisRenderer.loseDevice()` loses the device for a test, and `mantisRenderer.restores` counts the new ones.
- `GpuHost.ContinueFrom` hands a renderer's settings to its successor.

```sh
dotnet run tests/packs-web-smoke.cs
dotnet run tests/web-smoke.cs
dotnet run tests/project-web-smoke.cs
```

The first test loses the device twice on a page of Threshold. Both times the next picture is identical to the one before, byte for byte, with no file downloaded again. The third loss shows the message. By hand, a running Outpost drew again on its canvas after about 7 seconds with software rendering, nearly all of it for shaders, and held as many textures as before.

Not solved: desktop games still end when the device is lost. wgpu-native 29.0.1.1 aborts the process in `wgpuQueueSubmit` and `wgpuDevicePoll` when the device is gone, so .NET never sees the error. That needs a change in wgpu-native first.
