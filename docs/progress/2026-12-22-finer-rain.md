**Finer rain that reaches farther, and rings apart from drops**

A report from a game port found the built-in rain too coarse to replace its own, darker than lit walls at night, and tied to the puddle rings. This extends the weather in the [weather guide](../weather.md).

- Rain falls on six layers from 1.5 to 48 units instead of four up to 12. Cells and streaks are smaller, so there are several times as many.
- A streak is at least about a pixel wide and fades by as much as it is widened. The far layers blend into a veil at any resolution, fade out before surfaces and dim in fog.
- Streaks only add light, so they no longer show dark against a lamp-lit wall. Each drop takes the light, shadow and lamps of its own place instead of a point near the eye.
- `Weather.DropColor` tints or brightens streaks and flakes. `Weather.Streaks`, `Flakes` and `Ripples` set the drawn drops, the drawn flakes and the puddle rings on their own. By default they follow `Rain` and `Snow`.
- The two new vectors come after the shelters in `WeatherBuffer`, so earlier offsets stay. Games with prepared surface shaders need a fresh `prepare`.

Check it with `dotnet run tests/weather-smoke.cs` and `WeatherTests`. Both pass with lavapipe on the desktop and SwiftShader in Chromium, and at most 105 of 38,400 pixels per frame differ between the two. No hardware GPU was timed.

Next: precipitation that follows the real geometry instead of shelter boxes is separate work. Snowflakes keep their look and their four layers.
