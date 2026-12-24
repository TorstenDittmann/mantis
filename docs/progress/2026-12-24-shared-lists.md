**New samples, checks and features no longer edit shared lists, December 24, 2026.**

In the last six days, 19 merges conflicted in `examples-smoke.cs` and up to 9 in each of the maintainer guide, `docs/README.md`, `README.md`, `high-end-3d.md` and `visuals.yml`, because every branch added lines at the same places. Each entry now has a file of its own:

- **Samples** are checked by one class each in [tests/Examples](../../tests/Examples). The audit runs for each of them, and the smooth motion check finds samples that need `mantis prepare` by their `.gitignore`.
- **CI checks** name their job at the top of their own file, and [ci.cs](../../tests/ci.cs) runs them. A failed check no longer hides the ones after it in that job.
- **Areas of the engine** have one file each in [docs/areas](../areas), in place of two tables in the maintainer guide.
- **Samples in the 3D plan** moved to their READMEs.

The two readmes stay lists that people edit. An empty line between entries keeps changes of neighbours apart, but two new entries at the same place still conflict.

[Select tests](../maintainers.md#select-tests-by-change) and [add a sample](../maintainers.md#add-a-sample) describe what a branch does now.

```sh
dotnet run tests/ci.cs -- --list
dotnet run tests/examples-smoke.cs
dotnet run tools/roadmap.cs -- --check
```

The software-rendering and linux jobs run the same 192 commands with the same arguments as `main` did.
