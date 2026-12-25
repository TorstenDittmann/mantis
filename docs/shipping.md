# Ship desktop builds

[Projects](projects.md#ship-a-build) · [Asset packs](assets.md#ship-assets-in-packs) · [Agent guide](agents.md)

One machine can build every desktop release. A Linux CI runner is enough. `--target` names the runtimes and `--archive` adds one archive per target.

```sh
mantis export desktop --out artifacts/release --target all --archive
mantis export desktop --out artifacts/mac --target osx
```

The .NET SDK downloads the runtime pack for each target, and the build downloads the matching wgpu-native release once into the NuGet cache. Both need network access on the first export.

## Name, version and icon

Set these in `Game.csproj`, or in the project file of a [game-owned host](#game-owned-hosts). All are optional.

```xml
<PropertyGroup>
  <Product>Lantern Run</Product>
  <Version>1.2.3</Version>
  <MantisBundleId>com.studio.lanternrun</MantisBundleId>
  <MantisIcon>Ship/icon.png</MantisIcon>
  <MantisSignHook>Ship/sign.sh</MantisSignHook>
</PropertyGroup>
```

`Product` names the executable, the `.app` bundle and the archives. It defaults to the project folder's name. `Version` defaults to 1.0.0. macOS shows its numeric part, so `1.2.3-beta` becomes `1.2.3` in `Info.plist`. Set `MantisBundleId` to your own reverse-DNS identifier before you sign. It defaults to `com.example.<name>`. `MantisIcon` is a square PNG of 128, 256, 512 or 1024 pixels, or an `.icns` file. 1024 pixels looks best. It becomes the app icon on macOS.

## Layout

| Target | Folder | Archive |
| --- | --- | --- |
| `win-x64`, `win-arm64` | `Lantern Run.exe`, `runtimes/<rid>/native/wgpu_native.dll`, native libraries, `assets/`, `licenses/` | `.zip` with a `Lantern Run/` folder |
| [`xbox-pc`](#xbox-app-on-pc) | `game/` with the `win-x64` files, `MicrosoftGame.config` and `logos/`, and `package.cmd` beside it | `.zip` with a `Lantern Run/` folder |
| `linux-x64`, `linux-arm64` | `Lantern Run`, `runtimes/<rid>/native/libwgpu_native.so`, native libraries, `assets/`, `licenses/` | `.tar.gz` with a `Lantern Run/` folder |
| `osx-arm64`, `osx-x64` | `Lantern Run.app` with a single-file executable in `Contents/MacOS` | `.zip` with the app |
| `osx` | `Lantern Run.app` with one universal executable, `Contents/MacOS/arm64/` and `Contents/MacOS/x64/` | `.zip` with the app |

The `assets/` folder holds [asset packs](assets.md#ship-assets-in-packs) when the export uses them. In a macOS app the packs, the icon and the notices are in `Contents/Resources`. Each macOS target folder also holds `entitlements.plist` for signing. It stays out of the archive.

The universal app's executable has an arm64 and an x86-64 slice. Each starts the .NET runtime in its own architecture's folder, so a Mac runs it natively either way. A universal app is about twice the size of one architecture.

Archives store Unix permissions, so executables run after unpacking. Folders exported on Windows lose the execute bit for macOS and Linux targets. Use the archives when you build on Windows.

## Licenses

Every export, also for the web, copies the license texts of your files into `licenses/`, so the font you ship keeps its license beside the game. It takes each text file in `Assets/` whose name contains `OFL`, `LICENSE`, `COPYING` or `NOTICE` as a word, such as `ui-OFL.txt`, and those in `Art/` that are in the same folder as a font. They keep their path, as in `licenses/Assets/ui-OFL.txt`. Mantis cannot tell when a text is missing.

## Native libraries

Put libraries the game calls through `DllImport` or `LibraryImport`, such as a store SDK, in `Native/<rid>/` beside `Game.csproj` or a game-owned host's project file:

```
Native/win-x64/steam_api64.dll
Native/linux-x64/libsteam_api.so
Native/osx-arm64/libsteam_api.dylib
Native/osx-x64/libsteam_api.dylib
```

They are copied beside the executable of each matching target, including both folders of the universal app, and beside the development host for `mantis play`. A target without a folder ships without the library. Check each vendor's license before redistributing.

## Direct3D 12 on Windows

Mantis opens Vulkan first on Windows and Direct3D 12 where Vulkan is missing, or when `MANTIS_GPU_BACKEND` is `d3d12`. On Direct3D 12, Windows brings only an old shader compiler, which can take minutes for a large game. If your game prefers Direct3D 12, or should also start fast on the few PCs without Vulkan, add Microsoft's current one to its project file:

```xml
<MantisDirectXCompiler>true</MantisDirectXCompiler>
```

Windows builds then hold `dxcompiler.dll` and its license, about 22 MB more on disk and 10 MB in the archive. Other targets do not change.

## Xbox app on PC

The `xbox-pc` target prepares the Windows x64 build for the Xbox app on PC and the Microsoft Store. It does not run on an Xbox console. `all` leaves it out.

```sh
mantis export desktop --out artifacts/xbox --target xbox-pc
```

`MantisIcon` has to be a PNG of 512 or 1024 pixels, because the export makes the four logos and a black splash screen from it. `Version` can have three numbers of at most 65535. The Store reserves a fourth. The export runs on any system, but Microsoft's packaging tool needs Windows:

1. Install the public [Microsoft Game Development Kit](https://github.com/microsoft/GDK) (GDK) on Windows.
2. Run `package.cmd` in the `xbox-pc` folder. It writes an `.msixvc` package and its `.ekb` file to `package/`, together with the validator's report.
3. To try it, turn on Developer Mode in Windows and run `wdapp install package\NAME.msixvc`. The game then appears in the Start menu.

A package needs the identity of your product to be published. Microsoft lets you [publish a PC game yourself](https://learn.microsoft.com/windows/apps/publish/whats-new-game-publishing) with a Microsoft Store developer account, without ID@Xbox. Create the game in Partner Center and copy the values from its identity page:

```xml
<MantisXboxName>12345Studio.LanternRun</MantisXboxName>
<MantisXboxPublisher>CN=01234567-89AB-CDEF-0123-456789ABCDEF</MantisXboxPublisher>
<MantisXboxPublisherName>Studio</MantisXboxPublisherName>
<MantisXboxStoreId>9NXXXXXXXXXX</MantisXboxStoreId>
```

Without them the package uses `MantisBundleId` and an example publisher, and the export reports `placeholderIdentity: true`. Such a package is only for your own PC. The Store ID is optional.

The game uses no Xbox services, so it has no achievements or Xbox sign-in. Those need ID@Xbox. The package asks Windows for the Visual C++ runtime, which wgpu-native needs. Leave SDKs of other stores out of `Native/win-x64/` for this export.

## Sign and notarise

Exports are unsigned on Windows and ad-hoc signed on macOS. Ad-hoc signed apps run on the machine that unpacks them, but macOS Gatekeeper blocks a downloaded app that lacks a Developer ID signature and notarisation. Sign each target after the export, or set `MantisSignHook` to a script that the export runs once per target before it writes the archive. The script runs in the project folder and receives:

| Variable | Value |
| --- | --- |
| `MANTIS_EXPORT_TARGET` | The runtime, such as `win-x64` or `osx` |
| `MANTIS_EXPORT_DIR` | The target's folder |
| `MANTIS_EXPORT_ENTRY` | The executable, or the `.app` on macOS |
| `MANTIS_EXPORT_NAME`, `MANTIS_EXPORT_VERSION`, `MANTIS_EXPORT_BUNDLE_ID` | From the project file |

A non-zero exit fails the export. Only use hooks in projects you trust, as with any build.

### Windows

Sign the executable with Authenticode. With `signtool` on Windows:

```sh
signtool sign /fd sha256 /tr http://timestamp.digicert.com /td sha256 /f cert.pfx /p "$PFX_PASSWORD" "Lantern Run.exe"
```

On Linux, [osslsigncode](https://github.com/mtrojnar/osslsigncode) signs the same file with the same certificate, and cloud signing services such as Azure Trusted Signing provide their own command. Sign `wgpu_native.dll` and your native libraries too if your certificate policy requires every binary to be signed.

### macOS

On a Mac with a Developer ID Application certificate, sign every binary inside the app, then the app, with the hardened runtime and the exported entitlements. .NET needs them to run its JIT.

```sh
app="Lantern Run.app"
find "$app/Contents/MacOS" -type f ! -path "*/MacOS/Lantern Run" -exec \
  codesign --force --timestamp --options runtime --entitlements entitlements.plist --sign "Developer ID Application: Studio (TEAMID)" {} \;
codesign --force --timestamp --options runtime --entitlements entitlements.plist --sign "Developer ID Application: Studio (TEAMID)" "$app"
ditto -c -k --keepParent "$app" notarize.zip
xcrun notarytool submit notarize.zip --apple-id "$APPLE_ID" --team-id TEAMID --password "$APP_PASSWORD" --wait
xcrun stapler staple "$app"
```

Re-create the archive after stapling. On Linux CI, [rcodesign](https://github.com/indygreg/apple-platform-rs/tree/main/apple-codesign) can sign with the same certificate, the hardened runtime flag and `entitlements.plist`, and submit to the notary service and staple. Follow its documentation for the certificate and App Store Connect key setup.

## Crashes on a player's computer

An exported game writes a [crash report](crash-reports.md) to the player's local application data and can show a message on its next start. Set `Version` so reports name the release.

## Game-owned hosts

A game that [owns its main loop](game-loop.md) on `LoopHost` is an ordinary executable project, such as [Picket](../samples/Picket). Export it with the same command, pointing `--project` at its folder:

```sh
mantis export desktop --project samples/Picket --out artifacts/picket --target win-x64,osx,linux-x64 --archive
```

The folder must hold one `.csproj` with `<OutputType>Exe</OutputType>` that references `Mantis.Native` and imports `Mantis.Gpu.targets`. The export publishes that project for each target in place of the generated desktop host. Its `Product`, `Version`, `MantisBundleId`, `MantisIcon` and `MantisSignHook` work as above, `Native/<rid>/` sits beside the project file, and the layout matches the table. In the universal macOS app the per-architecture folders hold the game's own assembly, such as `Contents/MacOS/arm64/Picket.dll`.

The executable is the game's own program, so its own command-line arguments work unchanged. Asset packs go to `assets/` or `Contents/Resources/assets` as for any export, and `LoopHost` mounts them when it starts. Embed `Assets/` only when `MantisAssetPacks` is not set, as the [game-loop guide](game-loop.md#ship-it) shows. Prepare its assets with `mantis prepare --project DIR` first: the export refuses stale prepared assets, as it does for a `Game` project. Web exports still need a `Game.csproj`.

## Verification

[tests/cross-export-smoke.cs](../tests/cross-export-smoke.cs) exports all targets from Linux and checks each archive: the CPU of every executable and wgpu-native library, executable permissions, native libraries per target, pack contents and hashes, `Info.plist` and icon, and that both slices of the universal executable carry a valid ad-hoc signature and point at their own architecture's folder. It does the same for a copy of [Picket](../samples/Picket), a game-owned host, with its own icon, version, bundle identifier, signing hook, native libraries and asset groups. With a Vulkan driver it runs the Linux exports, checks that the game read its assets from the packs, and runs the exported Picket with its own arguments headless and in a lockstep window, requiring the same command hash and state as the sample built in the checkout, as [picket-smoke](../tests/picket-smoke.cs) does. The macOS and Windows exports have not been run on those systems by this test.

[tests/xbox-package-smoke.cs](../tests/xbox-package-smoke.cs) exports `xbox-pc`, checks `MicrosoftGame.config` against the schema in the GDK and, on Windows, runs `package.cmd` with the GDK's own `makepkg`. The package has not been installed or sent to the Store.
