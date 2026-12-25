**Shipping · Games export for the Xbox app on PC, 2026-12-24**

`mantis export desktop --target xbox-pc` writes the Windows x64 build with `MicrosoftGame.config`, four logos and a splash screen made from `MantisIcon`, and a script that packs it with Microsoft's `makepkg`. The [shipping guide](../shipping.md#xbox-app-on-pc) has the steps and the identity settings. This is for PCs. A console game needs ID@Xbox, a signed agreement and a drawing backend for the console's own Direct3D 12, which wgpu-native does not have.

```sh
dotnet run tests/xbox-package-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~AssetPackTests
```

The configuration matches the schema of the October 2026 GDK. The Windows CI job packs a new game with the GDK's `makepkg`.

**NativeAOT.** Consoles do not allow a JIT, so a desktop build was tried with `PublishAot`. One line in `InputActions.ToJson` stopped it and is fixed. On Linux with a software renderer, the starter game drew tick 100 with the same bytes as the normal export, and its executable was 17 MB instead of 48 MB. No other game, no Windows build and no real graphics card was tried. There is no export option for it.

Open:

- Install a package on a Windows PC and play it from the Xbox app.
- Send a package with a real identity to a Partner Center sandbox.
- Try NativeAOT with larger samples.
