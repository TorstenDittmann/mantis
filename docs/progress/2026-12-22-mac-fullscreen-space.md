**Changing window modes from a macOS fullscreen Space no longer crashes**

- `Window.SetMode` ended the process with `NSWindowStyleMaskFullScreen cleared on a window outside of a full screen transition` when the window was in a fullscreen Space, as after a click on the green button. No Man's Village hit the same exception once. Part of [PLAY-10](../maintainers.md#playable-games-and-input).
- [CocoaDisplay.cs](../../src/Mantis.Platform/MacOS/CocoaDisplay.cs) now leaves the Space and waits for the animation before it changes the style mask. It gives up after five seconds, and `SetMode` returns false with the window as it was.
- While Mantis's own fullscreen is on, `NSWindowCollectionBehaviorFullScreenNone` keeps the window out of a Space. The green button still works on windowed games.

Verification: `dotnet run tests/window-smoke.cs` enters a Space with `toggleFullScreen:` and switches to each mode, both after and during the animation. A [run on hosted macOS machines](https://github.com/TorstenDittmann/mantis/actions/runs/51149436926) passed with the change on macOS 15 and `macos-latest`, and failed with the exception above without it. That run came from a temporary workflow.

How the No Man's Village window got into a Space is not known. A window opened while another process was in fullscreen stayed a normal window in the same run. A physical Mac was not used.
