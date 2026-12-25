**GFX-09 · [Kerbside](../../samples/Kerbside), December 24, 2026.**

- A 28-second film at a wet kerb. The taxi and a guest leave the picture and stay in the puddle and in the polished granite.
- Two `LiveReflection.Floor` mirrors draw the reflections, one for the stone and one for the road.
- Space switches the live reflection off and on, for comparison.
- The sample draws houses, cars and people of The Metropolis with code and assets from that folder. It has no sound. Its own parts are the ground, the stone, the canopy, the traffic and the camera.

```sh
dotnet run tests/examples-smoke.cs -- Kerbside
dotnet run tests/live-reflections-smoke.cs
```

Frame times on real graphics hardware are not measured yet.
