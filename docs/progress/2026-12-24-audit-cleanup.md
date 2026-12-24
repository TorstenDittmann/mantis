**Engine audit, cleanup, December 24, 2026.**

The part of the engine audit about code to tidy up. No game changes its result or its picture.

- The 673 lines of rigid-body stress scenes moved from `Mantis.Core` to [tests/Support](../../tests/Support/RigidStress.cs), so games no longer ship them.
- `Fnv` in `Mantis.Core` replaces ten copies of the same hash loop. Every recorded digest and save still matches.
- `LitSampleCount` replaces three copies of the sample count switch, and `InputControls.WithoutDeadZone` serves both ways to read a stick.
- Comments no longer describe SDL or WebGL as if the engine still used them. Shader sources keep theirs until the WebGL form of surface functions goes.
- CI compiles the engine's shaders and compares them with the committed ones.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/rigid-stress-web-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
sh src/Mantis.Graphics/Shaders/compile.sh
```

All pass on Linux and Chromium.

Next: the findings that waited for other pull requests, then the first prototype in the command line.
