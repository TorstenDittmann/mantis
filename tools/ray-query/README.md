# Ray query library

`wgpu-native.patch` changes [wgpu-native](https://github.com/gfx-rs/wgpu-native) v29.0.1.1 for the prototype in
[docs/ray-tracing.md](../../docs/ray-tracing.md). It exports functions that build acceleration structures, accepts them
in bind groups, and lets a device enable the ray query feature.

```sh
git clone --branch v29.0.1.1 --recurse-submodules https://github.com/gfx-rs/wgpu-native.git
cd wgpu-native
git apply ../mantis/tools/ray-query/wgpu-native.patch
cargo build --release
```

The workflow `ray-query.yml` keeps builds for Windows and macOS as artifacts of its runs.

`measure.cs` compares the frame times of the traced and the rasterized path:

```sh
dotnet build src/Mantis.Cli -c Release
dotnet run tools/ray-query/measure.cs -- LIBRARY OUT
```
