**ENV-02 · Day-night sky.** [Issue #284](https://github.com/TorstenDittmann/mantis/issues/284). `DaySky` computes the sky, sun, moon, stars, light, reflections and exposure from the hour and the weather. The air follows Hillaire's 2020 model on the CPU. See the [guide](../day-night.md).

`Scene.SunLight` colors the direct light of surfaces, fog, clouds and rain. `Scene.BakedLightTint` lets [baked light](../baked-light.md) follow the day, and `LightBake.SunLight` bakes with the sun's color. All three default to white, which leaves existing scenes as they were. `lit.frag` changed, so Bridge Wakes, First Light, Picket, Ridgeway, Verdigris and the built-in effects were prepared again. Projects with surface functions need one `mantis prepare` before they use these.

`dotnet run tests/daynight-smoke.cs` renders a yard at dawn, noon, dusk and night on llvmpipe and SwiftShader. Sky colors are within 2/255 of the CPU model. Shadows point away from the sun or moon, the discs stand in place, and a seek back repeats every pixel. Under temporal anti-aliasing, stars dim while the camera turns and leave no trails.

A sky update costs up to 3 ms on the desktop and 10 ms in an interpreted browser build. A jump to another hour costs 55 and 315 ms. Blending tables of fixed sun heights made this about ten times cheaper than computing each sky anew.

Not done: haze between the eye and distant hills from the same air model, the sky from high altitude, reflections of the moving cloud layer, and physical hardware.
