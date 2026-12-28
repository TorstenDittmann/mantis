# Known problems and reports

## Known problems

- Web exports must be served over HTTP. An embedded page may deny pointer lock, audio or gamepad access. Try a top-level browser tab and interact to enable audio.
- Use fresh export directories and versioned deployment paths, so that old and new files do not mix.
- Performance on shared machines varies. [Supported systems](supported-systems.md) says what has been seen working on real devices and what has not been tried.

## Report a problem

Use the [Mantis issue tracker](https://github.com/TorstenDittmann/mantis/issues/new/choose). Include enough information to recreate the problem from a blank game. Save your work before reproducing a failure. The tool never sends a report automatically.

1. Include `mantis --version` and a reviewed copy of `mantis doctor --project Tidepool --json`. If the tool cannot start, give the package name and `dotnet --version` instead. Include browser or graphics hardware details for rendering issues.
2. Give the smallest source change, command or MCP arguments, seed, expected behavior, actual result, exit code and how often it happens.
3. For simulation issues, preserve both runs. Use `mantis compare before.json after.json` to find the first differing tick. Inspect the same object in both runs. Include the smallest failing input sequence you can safely share.
4. Remove credentials, identifying paths and private game or player data from pasted output. Traces, exports, images, save files and source can include sensitive details. Review attachments first. Reproduce with a synthetic project whenever possible.

## Worked example

This intentional change to the third-person base demonstrates the level of detail needed to investigate a regression.

- **Environment** — The output of `mantis --version`, on Linux x64 with .NET SDK 11.0.101. CPU-only. No graphics device involved.
- **Steps** — Create Tidepool with `--template third-person`. Run with verification enabled. Save before.json. Change WalkSpeed from 3 to 6 in Game.cs. Rerun with the same input and save after.json.
- **Expected** — At tick 42 the character has walked as far as before.
- **Observed** — Both runs complete at tick 229. Compare exits 1. The first difference is `z` of `hero` at tick 42, expected 11.657, actual 11.653. Reverting the speed restores the original positions.

```sh
mantis compare before.json after.json
mantis inspect before.json hero --tick 42
mantis inspect after.json hero --tick 42
```

The comparison identifies the gameplay edit. A nonzero comparison exit is expected when the simulation changes.
