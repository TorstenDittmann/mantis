**Haze colors and per-light scatter and highlight**

From porting feedback on No Man's Village. A scene can now set the two haze colors that were fixed in `lit.frag`, and each local light has its own share in the fog and its own highlight. All defaults draw what they drew before.

- `Scene.HazeAway` is the haze away from the sun and `Scene.HazeGlow` the glow around it. Setting the first to the color in `Lighting.Haze` and the second to zero gives that one color everywhere. See [materials](../materials.md#set-the-haze-colors).
- `LocalLight.Scatter` multiplies `Atmosphere.LocalLights` for one light. `LocalLight.Specular` multiplies its highlight and leaves its diffuse light alone. See [local lights](../local-lights.md#choose-intensity-range-and-cone).
- The materials guide says how to [dim the sun or moon](../materials.md#dim-the-sun-or-moon): keep `SunExposure.W` at 1 and use `Scene.SunLight`.

A surface prepared by an older SDK still draws with the defaults. With other haze colors or a `Specular` other than 1 it stops with an error that asks for `mantis prepare`. The embedded programs and the five samples with surface shaders were prepared again.

Verification: `dotnet run tests/pbr-smoke.cs` (two new haze lights), `dotnet run tests/local-lights-smoke.cs` (highlights at 0 and 600 percent) and `dotnet run tests/atmosphere-smoke.cs` (scatter at 0 and 50 percent against the shared scale) pass on Lavapipe and in Chromium with SwiftShader. No hardware GPU was tested.
