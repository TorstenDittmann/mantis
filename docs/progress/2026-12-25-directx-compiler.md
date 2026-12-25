**Shipping · A Windows game can bring Microsoft's shader compiler**

`<MantisDirectXCompiler>true</MantisDirectXCompiler>` in a game's project file adds `dxcompiler.dll` and its license to its Windows builds. See [Direct3D 12 on Windows](../shipping.md#direct3d-12-on-windows).

wgpu-native uses that library on Direct3D 12 when it finds it, and otherwise the old compiler of Windows. No Man's Village stopped a start after 53 pipelines and 75 seconds without it. With it, 185 pipelines took about 40 seconds. It is off by default, because Mantis opens Vulkan first on Windows and the file is 22 MB.

The package is Microsoft.Direct3D.DXC 1.9.2609.5, pinned by its hash. `dxcompiler.dll` has the LLVM license. It checks its output by itself since version 1.8.2505, so `dxil.dll` stays out.

```sh
dotnet run tests/cross-export-smoke.cs
```

Open:

- Only the content of the export is checked. No exported game was started on Windows with it here.
- wgpu-native cannot keep compiled Direct3D 12 programs between starts. Its pipeline cache works on Vulkan only.
