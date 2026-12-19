**Auto-quality windows drop 4× MSAA when frames stay over budget**

At 2560 × 1440 on an Apple M3 Pro, the auto preset's 4× MSAA was the largest cost in Glasshouse (34–39 ms with it, 14 ms without) and Threshold (30 ms against 16 ms). The preset turned it on for every hardware GPU regardless of resolution or scene cost.

- [AdaptiveSamples.cs](../../src/Mantis.Graphics/AdaptiveSamples.cs) times the interval between presented frames in a window. After 60 settling frames it takes the median of the next 90. Above 1000/55 ms it lowers the sample cap to the next supported count. WebGPU offers 4× or none, so the step turns multisampling off. The lit pipelines and targets are rebuilt at the start of the next frame, and the host prints one line to standard error. Pauses over 250 ms restart the measurement.
- Only the auto preset in a window adapts. Offscreen captures, sequences and benchmarks, explicit presets, and runs with `MANTIS_MSAA` set keep a fixed sample count, so their images and receipts are unchanged.

Verified on macOS arm64 (Metal) with `mantis play` for 45 seconds each: Glasshouse logged a 20.8 ms median and finished at `samples: 1`, while Foundry stayed at `samples: 4`. `dotnet build -c Release` passes.

Next: the step never goes back up. A scene that is only briefly heavy stays without MSAA for the rest of the session.
