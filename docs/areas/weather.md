# Rain, snow, wet surfaces and lightning

**Checks:** [Weather guide](../weather.md), `WeatherTests`, `dotnet run tests/weather-smoke.cs` and `tests/atmosphere-smoke.cs`. For shelter from the scene, [RainMap](../../src/Mantis.Rendering/RainMap.cs), `RainMapTests` and `dotnet run tests/rain-map-smoke.cs`. `RainMap.Cover` and `mapCover` in both shaders must stay the same. Rebuild `fog.frag` and `lit.frag` with `compile.sh`, then run a fresh Verdigris `prepare`.
