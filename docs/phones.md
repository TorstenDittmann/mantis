# Phones and tablets

[Ship desktop builds](shipping.md) · [Command games](commands.md) · [Asset preparation](preparation.md) · [Supported systems](supported-systems.md#phones-and-tablets)

A game with a `Game.csproj` also builds as an app for Android, iPhone and iPad. It is the same code as on a computer, drawn with Vulkan or Metal. You change nothing to get a first build, and touch controls are there from the start.

```sh
mantis export android --out artifacts/android
mantis export ios --out artifacts/ios
```

No game has run on a real phone yet. CI plays one in an Android emulator and an iPhone simulator.

## What you need

| | Android | iOS |
| --- | --- | --- |
| Computer | Windows, macOS or Linux | A Mac with the Xcode version that the workload asks for |
| .NET workload | `dotnet workload install android` | `dotnet workload install ios` |
| Other tools | The Android SDK with platform 37 and a JDK 21, for example from Android Studio. Set `ANDROID_HOME` and `JAVA_HOME` if the build does not find them | Xcode |
| To install on your phone | A cable and USB debugging | An Apple developer account and a provisioning profile |
| To publish | A Google Play account and your own signing key | A paid Apple developer account |

Without a Mac, a macOS runner of GitHub Actions can build the iOS app. The [workflow of this repository](../.github/workflows/phones.yml) shows how.

## What you get

| | Result |
| --- | --- |
| Android | `<game>-<version>.apk` to install and `<game>-<version>.aab` for Google Play |
| iOS | `<Game>.app`, and `<game>-<version>.ipa` when you sign it |

The JSON result names the file to install as `entry` and the file for a store as `package`. Under `signed` it says `release`, `debug` or `none`.

```sh
adb install artifacts/android/lantern-run-1.2.3.apk
```

`--target` chooses other processors. Android takes `android-arm64` (the default), `android-x64` for an emulator on a PC, or both with a comma. iOS takes `ios-arm64` (the default), `iossimulator-arm64` or `iossimulator-x64`. An app for the simulator needs no account:

```sh
mantis export ios --out artifacts/simulator --target iossimulator-arm64
xcrun simctl install booted "artifacts/simulator/Lantern Run.app"
```

## Name, icon and orientation

The app takes `Product`, `Version`, `MantisBundleId` and `MantisIcon` from [the same places as on a computer](shipping.md#name-version-and-icon). Two more settings are for phones:

```xml
<PropertyGroup>
  <MantisOrientation>landscape</MantisOrientation>
  <MantisBuildNumber>42</MantisBuildNumber>
</PropertyGroup>
```

- `MantisOrientation` is `landscape` (the default), `portrait` or `any`.
- `MantisBuildNumber` orders the builds in a store. Every upload needs a higher one. Without it, version 1.2.3 becomes 1002003 on Android and 1.2.3 on iOS.
- Android does not take hyphens in an ID, so `com.my-studio.game` becomes `com.my_studio.game` there. Each part starts with a letter.
- iOS needs a `MantisIcon` of 1024 pixels, and the App Store refuses one with transparency.

You cannot change the ID of an app after you publish it. Set `MantisBundleId` first.

## Sign it

Keys and passwords come from the environment, so they stay out of the project and the command line.

| Android | |
| --- | --- |
| `MANTIS_ANDROID_KEYSTORE` | The keystore file |
| `MANTIS_ANDROID_KEY_ALIAS` | The key in it |
| `MANTIS_ANDROID_STORE_PASSWORD` | The password of the keystore |
| `MANTIS_ANDROID_KEY_PASSWORD` | The password of the key, when it is another one |

`keytool -genkeypair -v -keystore game.keystore -alias game -keyalg RSA -keysize 4096 -validity 10000` makes a key. Keep it: Android installs an update only with the key of the first version. Without a key of your own the app has the debug key of this computer, which installs on your phone but not in the store.

| iOS | |
| --- | --- |
| `MANTIS_IOS_IDENTITY` | The certificate in the keychain, such as `Apple Distribution: Studio (TEAMID)` |
| `MANTIS_IOS_PROFILE` | The name of the installed provisioning profile |

Without them the app has no signature. That is enough for a simulator, but no phone installs it.

## Controls on the screen

A [command game](commands.md) shows a stick under the left thumb and four buttons under the right one. The rest of the screen looks around. The harder the thumb pushes, the faster the player goes, and past the ring they run. Choose the buttons for your game, the most used one first:

```csharp
private static readonly IReadOnlyList<TouchButton> OnFoot = [new(PlayerButtons.Jump), new(PlayerButtons.Interact)];
private static readonly IReadOnlyList<TouchButton> Driving = [new(PlayerButtons.Use, "Leave"), new(PlayerButtons.Jump, "Brake")];

public override IReadOnlyList<TouchButton> TouchButtons => _car == null ? OnFoot : Driving;
```

Return the same list until the buttons change, as here.

A web export shows the same stick, buttons and pause button on a touch screen with [`--player`](player-page.md). Without it, the page has the buttons of the game and four arrows for testing. A page of your own shows them where you put [their elements](player-page.md#your-own-page).

- A game with its own menu, which overrides `EscapePauses`, gets a pause button. The back gesture of Android does the same.
- Override `CanPause` to return whether play runs now. The game then pauses when the player leaves the app, and they come back to its menu. The [templates](projects.md) do this.
- A simple game gets four arrows and its action. A film turns with one finger, zooms with two and starts over with a double tap.
- A [game for several players](split-screen.md) needs controllers. The screen plays for the first one.
- Text input opens the keyboard of the phone.
- The buttons go away while someone plays with a controller or a keyboard, and come back with the next touch. Rumble shakes the phone when nobody holds a controller.
- `Phone.Safe` in `Mantis.Platform` tells how much of the screen a notch covers. The controls keep clear of it.

## Leaving the app

When the player leaves, the game stands still, gives the screen and the sound back and goes on at the same tick later. The system may end an app in the background without a word, so [save](saves.md) at points that matter and not only on quitting.

## Assets and speed

The app holds all of `Assets/`. Phones read ASTC textures and not the BC format of computers. Without preparation for them, the game unpacks every texture when it starts, which takes four times the memory. Prepare for them before the export:

```sh
mantis prepare --target phone
```

A `phone` section under `targets` in `Art/prepare.json` can choose smaller models and a `maxSize` for textures, as for [the web](preparation.md). `Art/finishes.json` takes one too. By default finishes have 1024 pixels on a phone.

The picture has at most 1080 pixels on its short side, and the system scales it to the screen. The [`auto` quality](dynamic-resolution.md) lowers it further when a phone cannot keep up.

Google Play takes apps of up to 200 MB in this form.

## Limits

- A [game with its own loop](game-loop.md) does not export to a phone.
- Native libraries of your own, in `Native/`, are not part of the app yet.
- The app has no purchases, achievements, advertising or notifications. Those need the libraries of the stores.
- Online play has not been tried on a phone.

## Verification

An iPhone's graphics card allows less than a computer's, for example 15 values from a vertex function to a surface instead of 16. `MANTIS_GPU_LIMITS=iphone` gives a game those limits on a computer, so an effect that an iPhone could not draw already fails there:

```sh
MANTIS_GPU_LIMITS=iphone mantis capture --project MyGame --out phone.png
```

[phone-smoke](../tests/phone-smoke.cs) plays with touches on a computer, leaves and comes back to another surface. [android-smoke](../tests/android-smoke.cs) exports a new game, installs it in an emulator, starts it, walks with the stick, goes to the home screen and comes back. [ios-smoke](../tests/ios-smoke.cs) does the same in a simulator, without touches because Apple's tools cannot send any, and also builds the app for a phone. Both check that the recorded run of the game ends in the same state as on the computer that built it.
