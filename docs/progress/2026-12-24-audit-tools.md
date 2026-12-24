**Engine audit, saves, hosts and tools, December 24, 2026.**

The part of the engine audit about saves, file readers, the runners and the command line.

- A game starts when both copies of its save are damaged. It starts over, `GameProfile.Damaged` says so, and the damaged files stay beside the new ones. Nothing could play such a game before.
- `GameProfile.SaveInBackground` saves during play without a pause for the disk. Browser profiles over 64 KB are packed, so they fit the browser's 5 MB.
- The game goes on when a mesh or texture that loads during play fails. It keeps its standby and tries again later. It ended with an error.
- A fault in a game's code prints its type, tick and stack from `run`, `check` and captures. It printed only the message.
- Damaged fonts, PNG, WAV and Ogg files give an error about the file, and no longer take memory for a size that they only claim.
- An edit with `prepare` took 1.72 s with 193 MB of prepared files and takes 0.85 s now. Each file is hashed once per run, and unchanged files get a link in place of a copy.
- An export or an edited note no longer makes the next `run` build the game again.
- The address of a game page follows the tick without passing the limit of Safari, which then throws.
- Agents get an answer to `ping` while a tool runs. `--help` works after every command, and `new --option` no longer makes a folder with that name.
- `Finishes.Find` keeps the maps of each anisotropy apart.

```sh
dotnet run tests/profile-smoke.cs
dotnet run tests/detail-streaming-smoke.cs
dotnet run tests/web-smoke.cs
dotnet run tests/project-web-smoke.cs
dotnet run tests/agent-cancel-smoke.cs
dotnet test tests/Mantis.Tests -c Release
```

All pass on Linux with Lavapipe and Chromium, the second only for the desktop here. Not checked by hand: the address limit in Safari.

Next: the cleanup of old and repeated code, and the findings that waited for other pull requests.
