# Supported systems

What a Mantis game needs, and what has been tried on real devices. "Seen working" names the exact machine in a [hardware record](#hardware-seen-working). Everything else follows from what .NET, wgpu-native and the browsers support, and has not been checked on a device.

Building a game needs a stable .NET 11 SDK. A runtime alone is not enough. Headless checks, replays and exports need neither a browser nor a graphics card.

## Desktop

| | Needs | Seen working on a device | Checked in CI only |
| --- | --- | --- | --- |
| Windows | A version that [.NET 11 supports](https://github.com/dotnet/core/blob/main/release-notes/11.0/supported-os.md), x64 or Arm64, with Vulkan or Direct3D 12 | Windows 11 Pro 26H2, x64, Vulkan | Windows runner, x64 |
| macOS | macOS 15, 26 or 27, Apple silicon or Intel, with Metal | macOS 27.2.1 and 27.3.1 on an M3 Pro | macOS runner |
| Linux | A distribution that .NET 11 supports, x64 or Arm64, with Vulkan and X11 or Wayland | none | Ubuntu, x64, on a software renderer |

An x64 processor needs [x86-64-v2](https://learn.microsoft.com/dotnet/core/compatibility/jit/11/minimum-hardware-requirements), which includes SSE4.2 and POPCNT. .NET 11 does not start without it.

Windows opens Vulkan first. Direct3D 12 has only run without a window, on an RTX 5050 laptop: it took 4 to 24% more GPU time there, started much slower and [drew small differences](progress/2026-12-24-direct3d-12-and-gpu-gaps.md). `MANTIS_GPU_BACKEND=d3d12` selects it.

Not seen on a device: Direct3D 12 in a window, Windows on Arm, Intel Macs, AMD graphics, Intel graphics through the desktop host, and any Linux machine.

## Phones and tablets

| | Needs | Seen working on a device | Checked in CI only |
| --- | --- | --- | --- |
| Android | Android 8 and Vulkan, on Arm64 | none | Emulator with Android 16, x64, on a software renderer |
| iOS and iPadOS | iOS 15, on Arm64 | none | iPhone simulator on an Apple silicon runner |

[mantis export](phones.md) builds the apps. No game has run on a real phone yet, so speed, heat, battery life and the size of the touch controls in a hand are unknown.

## Browser

A web export needs WebAssembly, WebGPU and a secure page. These browsers turn WebGPU on by themselves, by the [list of the WebGPU group](https://github.com/gpuweb/gpuweb/wiki/Implementation-Status) of October 2026:

| Browser | WebGPU by default | Mantis seen working on a device |
| --- | --- | --- |
| Chrome and Edge on Windows x64 and macOS | From 113 | Edge 159 on Windows, Chrome 159 on macOS |
| Chrome on Linux | From 144 on Intel Gen12 and newer, from 147 on NVIDIA with Wayland | no, CI runs Chromium with a software renderer |
| Chrome on Android 12 and newer | From 121 on ARM and Qualcomm graphics | no |
| Safari on macOS, iOS and iPadOS 26 | From 26 | no |
| Firefox on Windows | From 141 | no |
| Firefox on Apple silicon | From 147, or 145 on macOS 26 | no |

Chrome on Windows for Arm, and Firefox on Linux, Android and Intel Macs, do not turn it on by themselves.

## Controllers

| Controller | Windows | macOS | Linux |
| --- | --- | --- | --- |
| Xbox pads | XInput, with rumble | GameController framework, with rumble where the pad offers it | evdev, with rumble |
| DualShock 4 and DualSense | HID, rumble over USB only | GameController framework | evdev |
| Switch Pro Controller | HID over Bluetooth only, no rumble | GameController framework | evdev |

This table says what the [platform layer](../src/Mantis.Platform/README.md) is written for. **No physical controller has been tried.** Tests use virtual ones. The [controller checks](playability.md#check-window-and-controller-features) are still pending.

## Hardware seen working

| Machine | Graphics | Records |
| --- | --- | --- |
| Acer Nitro ANV15-52, Core i7-13620H, 16 GB | GeForce RTX 5050 Laptop, 8 GB, Vulkan | [2026-12-24](hardware/windows-webgpu-2026-12-24.md), [2026-12-20](hardware/windows-webgpu-2026-12-20.md) |
| MacBook Pro Mac15,6, M3 Pro, 18 GB | Apple M3 Pro, 14 cores, Metal | [2026-12-24, pictures only](hardware/windows-webgpu-2026-12-24.md#macbook-pictures-only), [2026-12-20](hardware/macos-metal-2026-12-20.md) |

Two machines do not set a minimum. The [quality tiers](high-end-3d.md) state proposed frame times. No budget for memory, startup or download size has been agreed, so no record passes or fails one.
