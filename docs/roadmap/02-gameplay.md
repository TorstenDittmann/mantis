# Playable games and input

[Roadmap](../roadmap.md) · [HUDs](../ui.md) · [Fonts](../fonts.md) · [Sound](../audio.md) · [Profiles](../saves.md)

**Goal.** The same game supports a complete session through native and browser hosts, with accessible controls and recoverable local progress.

## Issues

[`PLAY-01`](https://github.com/TorstenDittmann/mantis/issues/193) · [`PLAY-02`](https://github.com/TorstenDittmann/mantis/issues/194) · [`PLAY-03`](https://github.com/TorstenDittmann/mantis/issues/195) · [`PLAY-04`](https://github.com/TorstenDittmann/mantis/issues/196) · [`PLAY-05`](https://github.com/TorstenDittmann/mantis/issues/197) · [`PLAY-06`](https://github.com/TorstenDittmann/mantis/issues/198) · [`PLAY-07`](https://github.com/TorstenDittmann/mantis/issues/199) · [`PLAY-08`](https://github.com/TorstenDittmann/mantis/issues/200) · [`PLAY-09`](https://github.com/TorstenDittmann/mantis/issues/201) · [`PLAY-10`](https://github.com/TorstenDittmann/mantis/issues/202) · [`PLAY-11`](https://github.com/TorstenDittmann/mantis/issues/203) · [`PLAY-12`](https://github.com/TorstenDittmann/mantis/issues/204) · [`PLAY-13`](https://github.com/TorstenDittmann/mantis/issues/205) · [`PLAY-14`](https://github.com/TorstenDittmann/mantis/issues/206)

## What to preserve

Map devices to logical commands at the host boundary. The simulation consumes recorded commands. Keep edge events single-use across catch-up ticks. Use [the desktop input adapter](../../src/Mantis.Native/Inputs.cs) and [browser input adapter](../../src/Mantis.Web/wwwroot/commands.js) to reproduce a binding conflict.
