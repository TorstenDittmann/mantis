# HDR screens and edge smoothing

**Guides:** [HDR screens](../hdr.md#show-highlights-on-an-hdr-screen) and [edge smoothing](../edge-smoothing.md).

**Checks:** `dotnet run tests/hdr-output-smoke.cs`. After a change to the window or surface code, also run `dotnet run tests/hdr-output-window.cs` on a real HDR screen on macOS and Windows. After a change to `post.frag`, run `mantis prepare` for First Light and, with `--target web`, Bridge Wakes, whose screen functions contain it.
