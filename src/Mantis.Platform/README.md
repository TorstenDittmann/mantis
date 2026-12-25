# Mantis.Platform

The platform layer: windows, monitors, keyboard, text, mouse, clipboard, gamepads and audio output. It is plain C# over operating system libraries, loaded with `LibraryImport` on first use. It ships no native binaries and has no NuGet dependencies. The [native host](../Mantis.Native/NativeHost.cs) uses it for the window that WebGPU presents to and for player input. [NativeAudio](../Mantis.Native/NativeAudio.cs) mixes into its audio device.

Phones work the other way round: the app owns the screen and reports to [Phone](Mobile/Phone.cs), and the game polls the same window and events. See the [phone guide](../../docs/phones.md).

Use one thread for windows and events. On macOS that must be the main thread.

```csharp
using var window = Window.Open("Mantis", 1280, 720);
window.RelativeMouse = true;
Gamepads.Init();
while (true)
{
    while (EventQueue.Poll(out var e))
        if (e.Kind is EventKind.CloseRequested or EventKind.Quit) return;
    var (width, height) = window.PixelSize;
    // draw to window.Surface()
}
```

## Backends

| Area | Windows | macOS | Linux |
| --- | --- | --- | --- |
| Window | Win32, per-monitor DPI aware (v2) | Cocoa `NSWindow` hosting a `CAMetalLayer`, through the Objective-C runtime | X11 through `libX11.so.6`, or native Wayland through `libwayland-client.so.0` and xdg-shell |
| Surface | `HINSTANCE` + `HWND` | `CAMetalLayer` | `Display*` + `Window`, or `wl_display*` + `wl_surface*` |
| Monitors | `EnumDisplayMonitors`, `EnumDisplaySettingsW` | `NSScreen`, `CGDisplayCopyAllDisplayModes` | RandR 1.3 (`libXrandr.so.2`); `wl_output` |
| Fullscreen | Popup window over the monitor, `ChangeDisplaySettingsExW` for other modes | Borderless window over the screen without a Space, `CGDisplaySetDisplayMode` for other modes | `_NET_WM_STATE_FULLSCREEN` (or covering the monitor without a window manager), RandR for other modes; `xdg_toplevel.set_fullscreen` |
| Icon | `WM_SETICON` | Dock icon | `_NET_WM_ICON`; `xdg-toplevel-icon-v1` where offered |
| Keys | Set 1 scancodes from `WM_KEYDOWN` | `kVK_*` virtual key codes | evdev key codes (X keycode − 8, Wayland key + 0), keysym fallback on X11 |
| Text | `WM_CHAR`, including IME commits | `NSTextInputContext`: dead keys and IME composition | `Xutf8LookupString` through an X input method; xkbcommon with the locale's compose table on Wayland |
| Relative mouse | Raw input, clipped hidden cursor | `CGAssociateMouseAndMouseCursorPosition` and event deltas | Pointer grab, blank cursor, warp to center; pointer-constraints lock and relative-pointer on Wayland |
| Pointer | `ClipCursor`, `SetCursorPos`, system cursors | Cursor rectangle, `CGWarpMouseCursorPosition`, confinement by warping back | Grab with `confine_to`, `XWarpPointer`, cursor font; cursor-shape-v1 or the XCURSOR theme on Wayland |
| Clipboard | `CF_UNICODETEXT` | `NSPasteboard` | `CLIPBOARD` selection with `UTF8_STRING`; `wl_data_device` |
| Gamepads | XInput (`xinput1_4`, then `xinput9_1_0`) and HID pads through `hid.dll` | GameController framework, extended gamepad profile | evdev `/dev/input/event*` |
| Rumble | `XInputSetState`; HID output reports for PlayStation pads over USB | Core Haptics engines from `GCController.haptics` | `FF_RUMBLE` effects through `EVIOCSFF` |
| Display sleep | `SetThreadExecutionState` | `IOPMAssertionCreateWithName` | `org.freedesktop.ScreenSaver` on the session bus through `libdbus-1.so.3`, and `XScreenSaverSuspend` where X runs its own timer |
| Audio | WASAPI shared mode, event driven, auto conversion | AudioQueue, three buffers | PulseAudio simple API (also PipeWire), then ALSA `default` |

Window sizes are window units, as in SDL: pixels on X11 and Windows, points on macOS and logical pixels on Wayland. `PixelSize` is the drawable size and `DisplayScale` the ratio to 96 DPI (`Xft.dpi` on X11, the window DPI on Windows, `backingScaleFactor` on macOS). On macOS and Wayland the drawable has one pixel per unit, whatever the backing scale, and the compositor scales it up on high-density displays. A 1280 × 720 window therefore renders 1280 × 720 pixels on every platform.

`Key` values and names match SDL scancodes, and `PadButton` and `PadAxis` match SDL's gamepad enums, so input names, bindings and recordings made with the SDL host keep working. Stick values span −32768 to 32767 with up and left negative. Triggers span 0 to 32767. `Event.LayoutKey` is the letter or digit printed on the key in the current layout.

While a window is open, SIGINT and SIGTERM become `EventKind.Quit`, as with SDL.

## Window controls

```csharp
var monitor = Monitors.List().First(m => m.Name.Contains("DELL"));   // the primary monitor comes first
using var window = Window.Open("Mantis", 1280, 720, new WindowOptions { Monitor = monitor.Id, Mode = WindowMode.BorderlessFullscreen });
window.SetMode(WindowMode.ExclusiveFullscreen, monitor, monitor.ClosestMode(1920, 1080, 144));
window.SetMode(WindowMode.Windowed);                                  // back to 1280 × 720 and the desktop mode
window.SetIcon(64, 64, rgba);                                         // straight RGBA, rows top to bottom
window.Cursor = CursorShape.Hand;
window.CursorConfined = true;                                         // inside the client area while focused
window.WarpCursor(640, 360);
Clipboard.SetText("seed 1234");
```

- `Monitors.List()` reports each monitor's `Id`, name, desktop bounds in window units, scale, current mode and supported `DisplayMode`s. `Window.Monitor` is the one that holds most of the window.
- `WindowMode.BorderlessFullscreen` covers a monitor at the desktop resolution. `WindowMode.ExclusiveFullscreen` does the same and, given a `DisplayMode`, switches the monitor to it. The desktop mode returns when the window leaves the mode, loses focus or closes. Each switch is immediate and works at runtime.
- `KeepDisplayOn` keeps the screen from dimming, sleeping or locking while the window has the focus and is not minimized. Desktops do not count gamepad input as activity. `NativeHost` turns it on. Set `host.Window.KeepDisplayOn = false` for a tool or while a game is paused.
- `CursorVisible`, `CursorConfined` and `Cursor` apply outside relative mouse mode, which always hides and locks the pointer. `CursorPosition` reads the pointer over the client area.
- `Clipboard` reads and writes text. Linux needs an open window, because X11 and Wayland serve the clipboard through one.
- `Gamepads.Rumble(id, strong, weak, duration)` drives the low-frequency and high-frequency motors. `Gamepads.CanRumble` says whether a pad has motors Mantis can drive. Games return a `Rumble` from `Game.RumbleFor(GameEvent)`, and the desktop and browser hosts play it on the player's pad.
- `EventKind.TextEditing` carries an input method's composition in progress, with the caret offset in `X`. Committed text still arrives as `TextInput`.

## Environment

- `MANTIS_AUDIO_DRIVER`: `dummy` consumes audio in real time without a device, `none` disables audio, or name one of `wasapi`, `coreaudio`, `pulseaudio` and `alsa`.
- `MANTIS_VIDEO_DRIVER`: `x11` or `wayland` on Linux. By default Mantis uses X11 when `DISPLAY` is set, which keeps title bars on GNOME through XWayland, and native Wayland otherwise.

## Tests

`EventQueue.Push` injects events into the real event stream and `Gamepads.AttachVirtual` adds a software pad, whose `Rumble` property shows the last motor levels. [window-smoke](../../tests/window-smoke.cs) runs [window-probe](../../tests/window-probe.cs) under Xvfb and a headless Weston on Linux, and on the desktop on Windows and macOS. It checks monitors, every window mode, the icon, pointer shapes, confinement, warping, mouse motion, display sleep, the clipboard, rumble and, with a Vulkan driver, WebGPU presentation, size tracking and the frame-rate cap. Physical devices follow the [hardware check list](../../docs/playability.md#check-window-and-controller-features). `Window.Resize` waits until the window system applies a size. [playability-smoke](../../tests/playability-smoke.cs) and [command-native-smoke](../../tests/command-native-smoke.cs) use them under Xvfb. [native-smoke](../../tests/native-smoke.cs) and [profile-smoke](../../tests/profile-smoke.cs) type with `xdotool`.

## Known limits

- **Linux:** On Wayland, clients cannot place windows, change display modes or move the pointer outside relative mode, so `MoveToMonitor` does nothing, exclusive fullscreen accepts only the current mode and `WarpCursor` returns false. Window titles and borders need xdg-decoration, which GNOME does not offer, so the native Wayland window there has no title bar. IME composition on Wayland (text-input-v3) is not implemented; dead keys work. X11 dead keys and IMEs go through the X input method. evdev pads need read access, and write access for rumble, to their nodes, which desktop sessions grant the seated user. Drivers disagree on the upper face buttons. Mantis follows xpad and SDL (BTN_X is west) and swaps them for Sony and Nintendo pads (vendors 054c and 057e). Pads without the standard gamepad codes, such as some generic DirectInput-style pads, may map differently than with SDL's controller database. Pads must report `BTN_SOUTH` and a left stick to count.
- **Windows:** PlayStation 4 and 5 controllers, the Switch Pro Controller and generic DirectInput pads are read as HID reports, decoded with each device's own descriptor and mapped by position. Rumble on them works for PlayStation pads over USB; Bluetooth PlayStation rumble and Switch Pro rumble need vendor protocols that are not implemented. A Switch Pro Controller sends standard reports over Bluetooth only, since USB needs a vendor handshake. IME composition text is not reported as `TextEditing`, but committed text arrives. Resizing by dragging a border blocks the loop until release, as in any Win32 modal size loop.
- **macOS:** Only Command-Q is handled as a shortcut, as a quit event. The green button still puts a window in a fullscreen Space of its own, which `Window.Mode` reports as windowed. `SetMode` leaves that Space first, which waits for its animation. Pads need an extended gamepad profile, and rumble needs a pad with Core Haptics support on macOS 11 or later. Confinement warps the pointer back when it leaves, since macOS has no confinement.
- **Audio:** Stopping all voices clears them at once, but up to three blocks (about 64 ms at 24 kHz) already handed to the device still play. When a device goes away, `AudioDevice` opens the new default one, and tries again after pauses of .25 to 4 s while there is none. A game that starts without any device stays silent on Linux and macOS until its next start.
