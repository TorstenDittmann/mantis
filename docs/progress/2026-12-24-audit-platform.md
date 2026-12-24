**Engine audit, windows, input and sound, December 24, 2026.**

The part of the engine audit about the platform layer and the hosts' use of it.

- Sound moves to the new default device when the old one goes away. It stayed off until the next start. Until there is a device, the mixer goes on in silence.
- On X11 a fast mouse no longer turns the view too far. Every move that waited behind the pointer's way back to the middle counted its whole distance again. A confined, visible pointer is no longer pulled to the middle.
- A key held while the player remaps the controls works when it is pressed again.
- X and Y of Nintendo pads are no longer swapped on Linux.
- On Windows a held mouse button is still seen when it is released outside the window after another one was released.
- The screen stays on while a game has the focus, also with only a gamepad, and in the browser while the game is not paused.
- `MaxFrameRate` above 64 works on Windows, where a sleep ended only every 15.6 ms.
- The search for new pads runs beside the game. It asked Windows for every HID device once a second between two frames.

```sh
dotnet run tests/window-smoke.cs
dotnet run tests/project-web-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~AudioDeviceTests|FullyQualifiedName~PlatformTests|FullyQualifiedName~ActionMapTests'
```

All pass on Linux, the first only on X11 here and on Wayland, Windows and macOS in CI. The window probe counted 100 pixels instead of 40 with the old mouse code, and a session bus showed the request to keep the screen on. Not tested by hand: unplugging a real device, real Nintendo pads and the display sleep of Windows and macOS. They are in the [hardware list](../playability.md#check-window-and-controller-features).

Next: damaged saves, crash output and the tools' part of the audit.
