**Browser staging writes**

[#116](https://github.com/TorstenDittmann/mantis/issues/116) follows up on PROD-02 and SCALE-03. Each staging chunk tracks the end of its last copy. On submission the browser writes through that byte, including alignment gaps and padded texture rows. Cancellation skips the write. Native uploads still use mapped GPU memory.

The [geometry probe](../../tests/geometry-probe.mjs) compares queue writes with the copy commands for each buffer. The old bridge wrote 4,194,304 bytes for a 2,654,544-byte range. Run `dotnet run tests/geometry-smoke.cs` for rollover, texture and mesh uploads, small updates, unchanged frames and pixel checks. SDL passed and the browser passed seven pixel checks.

On Gaslight at 960 × 540 Standard, callbacks spaced at 1/60 s kept ticks 10–69 identical after ten warmup frames. Local run outside the [candidate record](../roadmap/06-release.md#candidate-record), Chrome for Testing on Apple Metal, interpreted WebAssembly, `?quality=standard&profile=1`. Count `GPUQueue.writeBuffer` bytes on COPY_SRC buffers only.

| 60 submissions | Uploaded bytes plus light data | Staging writes |
| --- | ---: | ---: |
| Before | 7,656,448 | 251,658,240 |
| After | 7,656,448 | 7,667,712 |

The difference after the change is 192 bytes of alignment on 58 frames and 64 on two. Captures at ticks 0, 420 and 660 had identical hashes, with no validation errors. These are API byte counts. CPU time, including zeroing the browser allocation, and hardware traffic still need separate measurement.
