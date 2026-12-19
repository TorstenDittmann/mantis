# Your Mantis game

Move with WASD or the arrow keys and press Space next to a duckling to rescue it.
Use V to switch between 2D and 3D. The scripted route rescues all three in 210 ticks.

Use the .NET 11 SDK and the Mantis tool. The installed tool restores its engine
under obj/mantis. Set MANTIS_ROOT to an absolute checkout path to develop against
engine source. Mantis.local.props is a local hint for your IDE.
With the Mantis CLI on your path, run these from this directory.

```sh
mantis check
mantis run --verify --expect-complete --save before.json
mantis inspect before.json duck-1 --tick 45
mantis play
mantis export web --out artifacts/web
```

Try changing RescueRange in Game.cs to 2. Save a second run to after.json.
Use `mantis compare before.json after.json` to find the first difference,
then `mantis review before.json after.json --out artifacts/review`.
The simulation lives in Game.cs and the renderer in Harbor.cs. Assets are
embedded from Assets/manifest.json. Launch `mantis mcp --project .` for a local agent.
