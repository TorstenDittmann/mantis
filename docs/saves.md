# Save a profile

## Opt in from a game project

Add [`IProfileGame`](../src/Mantis.Game/SaveProfile.cs) to your `ProjectGame` class. Give each game a permanent, unique ID and expose the same `GameProfile` instance throughout its lifetime. The generated desktop and browser hosts load it before the first reset in standalone live play.

```csharp
public GameProfile Profile { get; } = new("studio-tidepool", version: 1);
private int _level;

protected override void OnReset()
{
    _level = Profile.Current?.Data["level"]?.GetValue<int>() ?? 1;
}

private void FinishLevel()
{
    _level++;
    Profile.Save(new JsonObject { ["level"] = _level });
}
```

Call `Save` at explicit game boundaries. It returns true after a successful write, false when storage is disabled, and propagates storage failures. Handle errors before showing a saved indicator. `Profile.Current?.Recovered` identifies a profile loaded from backup. When neither copy can be read, as after a power cut during the first save, the game starts without a profile and `Profile.Damaged` is true, so tell the player. A replay checkpoint is a separate cache for seeking.

Headless commands, captures, benchmarks, films, tick links and trace playback leave profiles disabled. Switching from live play to replay detaches the profile before reset. Taking control of a replay stays detached until a fresh standalone launch, so experiments cannot overwrite progress. Keep replay schedules independent of local data.

- The desktop host uses `Mantis/Profiles/mantis-<id>.sav` under the current user's local application data directory.
- The web host uses two base64 values in localStorage under `mantis.profile.<id>` and `mantis.profile.<id>.bak`. Games served under different paths on the same origin share storage. The host writes the verified previous copy before replacing the primary. A browser gives a site about five million characters for everything it stores. Profiles from 64 KB are compressed, so that both copies of a megabyte of JSON usually fit. Use one writer at a time. Storage permission and quota errors can prevent a write.

Run [the host test](../tests/profile-smoke.cs) with `dotnet run tests/profile-smoke.cs` after building in Release. Use `--web` for Chromium or `--desktop` for the Linux desktop host under Xvfb. It exercises an original [one-button game](../tests/profile-fixture.cs), restarts, damages the primary, recovers the backup and checks replay isolation.

## Autosave during play

`Save` returns when the disk has the data, which takes one to three milliseconds for a small profile and up to fifty for a megabyte. Use `SaveInBackground` in the middle of play:

```csharp
Profile.SaveInBackground(new JsonObject { ["level"] = _level, ["checkpoint"] = _checkpoint });
if (Profile.SaveError is { } error) _hud.Show("Could not save: " + error.Message);
```

It copies the data, returns at once and writes on another thread. A newer call replaces one that still waits. `Save`, `Close` and the end of the process wait for the last one. A browser page has no other thread, so there it writes before it returns.

## Custom hosts and migrations

[`SaveStore`](../src/Mantis.Game/SaveStore.cs) stores named JSON objects on disk or in memory. Pass the same migration dictionary to the `GameProfile` constructor when using generated hosts.

Choose a writable, trusted directory per game and a positive schema version. This example upgrades version 1 profiles by adding a setting.

```csharp
using Mantis.Game;
using System.Text.Json.Nodes;

var migrations = new Dictionary<int, Func<JsonObject, JsonObject>>
{
    [1] = profile =>
    {
        profile["music"] = true;
        return profile;
    }
};
var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "MyGame", "Profiles");
var saves = new SaveStore(version: 2, migrations: migrations, directory: root);
var loaded = saves.Load("player-1");
var profile = loaded?.Data ?? new JsonObject { ["level"] = 1, ["music"] = true };

if (loaded?.Recovered == true)
    Console.WriteLine("Restored the previous save.");

profile["level"] = profile["level"]!.GetValue<int>() + 1;
saves.Save("player-1", profile);
```

`Load` returns null for a missing slot. It applies each migration from the stored version through the current one in order. `StoredVersion` records the original version. Validate the resulting fields in your game before using or saving them. Only an explicit `Save` persists the new schema. Both loading and replacing an existing profile can run migrations, so keep them deterministic and free of side effects.

## Custom browser storage

Omit `directory` to use memory. Read both byte arrays from host storage before play, then import the slot once. After each save, export the new pair and persist it together in one IndexedDB transaction. The bridge copies arrays in both directions. The host owns the JavaScript bindings, per-game storage keys, transaction completion, retries and quota errors.

```csharp
var memory = new SaveStore(version: 2, migrations: migrations);
if (storedImage is SaveImage image)
    memory.Import("player-1", image);
var profile = memory.Load("player-1")?.Data ?? new JsonObject { ["level"] = 1, ["music"] = true };
memory.Save("player-1", profile);
SaveImage updated = memory.Export("player-1")!;
// Persist updated.Current and updated.Previous before reporting success.
```

Memory alone lasts only for the current process or page. A host that uses localStorage can persist both arrays as base64 strings in one record if its quota allows. `Import` and `Export` apply only to memory stores.

## Integrity and recovery

- Slot names accept 1–64 lowercase ASCII letters, digits, underscores and dashes. Each copy is limited to 4 MiB including its envelope and a maximum JSON depth of 64. Keep large assets separate.
- A SHA-256 digest covers the `mantis.save/1` envelope, including the slot name, schema version and payload. It detects accidental damage. Anyone who can edit the data can also recompute the digest.
- A file save flushes a temporary file in the same directory, then atomically replaces the primary and keeps the previous intact copy in `.bak`. Recovery skips a damaged or missing primary. The next save preserves the good backup. A crash can leave an unused temporary file. Durability on power loss depends on the filesystem.
- If neither copy is readable as a save, `Load` and `Save` throw `InvalidDataException`, which prevents accidental replacement. `Load(slot, out bool damaged)` starts empty instead and moves the files aside, to the same names with `.damaged` at the end. `GameProfile` uses it. In a browser the damaged values stay until the next save. An unknown format, a newer schema or a missing migration raises `NotSupportedException`. A failed migration propagates its exception. Preserve these slots for repair or a compatible build.
- An exclusive per-slot `.lock` file serializes filesystem writers. Its presence after close is normal. Handle `IOException` on contention or storage failure and keep any unsaved changes in memory. Coordinate read-modify-write operations in the host when multiple windows can edit a profile.

Run the [focused tests](../tests/Mantis.Tests/SaveTests.cs) with `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~SaveTests`.
