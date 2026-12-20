**PLAY-10 / REL-06 groundwork · Window modes, monitors, pointer, clipboard, rumble, HID pads, macOS IME and native Wayland.** Two engine gaps from the migration list in [#146](https://github.com/TorstenDittmann/mantis/issues/146) ([#140](https://github.com/TorstenDittmann/mantis/issues/140) and [#141](https://github.com/TorstenDittmann/mantis/issues/141)) are now in [Mantis.Platform](../../src/Mantis.Platform/README.md):

- Windowed, borderless fullscreen and exclusive fullscreen, switchable at runtime on Win32, Cocoa, X11 and Wayland. Exclusive fullscreen can change the monitor's mode on Windows, macOS and X11 and restores it on focus loss and exit.
- `Monitors.List()` with modes and scale, opening on a chosen monitor, window and Dock icons, cursor shapes, visibility, confinement and warping, and text on the clipboard.
- `GpuHost.Vsync` and `GpuHost.MaxFrameRate`, also set by `MANTIS_VSYNC` and `MANTIS_MAX_FPS`.
- Gamepad rumble through XInput, HID output reports, evdev `FF_RUMBLE`, Core Haptics and the browser Gamepad API, with `Game.RumbleFor(GameEvent)` for games.
- HID pads on Windows: PlayStation 4 and 5, Switch Pro and generic DirectInput pads, mapped by position.
- macOS text input through `NSTextInputContext`, with dead keys and IME composition reported as `TextEditing`.
- A native Wayland backend with xdg-shell, xdg-decoration, pointer constraints, relative pointer, cursor-shape or XCURSOR themes, `wl_data_device`, xdg-toplevel-icon and xkbcommon compose. X11 stays the default where `DISPLAY` is set.

Verification: `dotnet run tests/window-smoke.cs` passes on Linux under Xvfb (X11, RandR, xclip round trips both ways) and under a headless Weston 13 (native Wayland, no seat), both presenting WebGPU frames through Lavapipe windowed and fullscreen with a 20 fps cap. The same probe runs on the Windows and macOS CI desktops. `PlatformTests` cover mode ordering, rumble timing and the frame limiter.

Untested: real monitors' mode switches, physical rumble motors, real PlayStation and Switch pads on Windows, the macOS IME candidate window and GNOME, KDE and Sway. The [hardware check list](../playability.md#check-window-and-controller-features) lists each one. No checkbox changes, since PLAY-10 and REL-06 need physical results. Next: run the check list on a Windows, macOS and Linux machine with a DualSense and a Switch Pro Controller.
