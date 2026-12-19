# Mantis.Platform

The desktop platform layer: windows, keyboard, text, mouse, gamepads and audio output. It is plain C# over operating system libraries, loaded with `LibraryImport` on first use. It ships no native binaries and has no NuGet dependencies. The [native host](../Mantis.Native/NativeHost.cs) uses it for the window that WebGPU presents to and for player input. [NativeAudio](../Mantis.Native/NativeAudio.cs) mixes into its audio device.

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
| Window | Win32, per-monitor DPI aware (v2) | Cocoa `NSWindow` hosting a `CAMetalLayer`, through the Objective-C runtime | X11 through `libX11.so.6`. Wayland desktops run it through XWayland. |
| Surface | `HINSTANCE` + `HWND` | `CAMetalLayer` | `Display*` + `Window` |
| Keys | Set 1 scancodes from `WM_KEYDOWN` | `kVK_*` virtual key codes | evdev key codes (X keycode − 8), keysym fallback |
| Text | `WM_CHAR`, including IME commits | Each key event's `characters` | `Xutf8LookupString` through an X input method, `XLookupString` without one |
| Relative mouse | Raw input, clipped hidden cursor | `CGAssociateMouseAndMouseCursorPosition` and event deltas | Pointer grab, blank cursor, warp to center |
| Gamepads | XInput (`xinput1_4`, then `xinput9_1_0`) | GameController framework, extended gamepad profile | evdev `/dev/input/event*` |
| Audio | WASAPI shared mode, event driven, auto conversion | AudioQueue, three buffers | PulseAudio simple API (also PipeWire), then ALSA `default` |

Window sizes are window units, as in SDL: pixels on X11 and Windows, points on macOS. `PixelSize` is the drawable size and `DisplayScale` the ratio to 96 DPI (`Xft.dpi` on X11, the window DPI on Windows, `backingScaleFactor` on macOS). On macOS the drawable has one pixel per point, whatever the backing scale, and Core Animation scales it up on Retina displays. A 1280 × 720 window therefore renders 1280 × 720 pixels on every platform.

`Key` values and names match SDL scancodes, and `PadButton` and `PadAxis` match SDL's gamepad enums, so input names, bindings and recordings made with the SDL host keep working. Stick values span −32768 to 32767 with up and left negative. Triggers span 0 to 32767. `Event.LayoutKey` is the letter or digit printed on the key in the current layout.

While a window is open, SIGINT and SIGTERM become `EventKind.Quit`, as with SDL.

## Environment

- `MANTIS_AUDIO_DRIVER`: `dummy` consumes audio in real time without a device, `none` disables audio, or name one of `wasapi`, `coreaudio`, `pulseaudio` and `alsa`.
- `MANTIS_VIDEO_DRIVER`: only `x11` on Linux for now.

## Tests

`EventQueue.Push` injects events into the real event stream and `Gamepads.AttachVirtual` adds a software pad. `Window.Resize` waits until the window system applies a size. [playability-smoke](../../tests/playability-smoke.cs) and [command-native-smoke](../../tests/command-native-smoke.cs) use them under Xvfb. [native-smoke](../../tests/native-smoke.cs) and [profile-smoke](../../tests/profile-smoke.cs) type with `xdotool`.

## Known limits

- **Linux:** No native Wayland backend yet. evdev pads need read access to their nodes, which desktop sessions grant the seated user. Drivers disagree on the upper face buttons. Mantis follows xpad and SDL (BTN_X is west) and swaps them for Sony pads (vendor 054c). Pads without the standard gamepad codes, such as some generic DirectInput-style pads, may map differently than with SDL's controller database. Pads must report `BTN_SOUTH` and a left stick to count.
- **Windows:** XInput sees Xbox-compatible pads only. PlayStation and Switch pads need a translation layer such as Steam Input. Resizing by dragging a border blocks the loop until release, as in any Win32 modal size loop.
- **macOS:** Text comes from each key event, without dead keys or IME composition. Only Command-Q is handled as a shortcut, as a quit event. Pads need an extended gamepad profile.
- **Audio:** Stopping all voices clears them at once, but up to three blocks (about 64 ms at 24 kHz) already handed to the device still play. A removed WASAPI device ends playback until the next `AudioDevice.Open`.
