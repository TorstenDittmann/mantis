**Rendering · Walls and snow skip weather lookups that no pixel uses**

No Man's Village measured that rain and snow add about 1 ms to a frame, nearly all of it in the opaque stage. The lit shader looked up more than it used:

- Snow without rain also read the [rain map](../weather.md) for the rain. Now only wetness, puddles and ripples ask for it.
- Walls read the snow's shelter, its tracks and four noise values, although they hold no snow. Now a surface that is too steep, or takes none, skips them.
- A pixel that is neither wet nor snowy, such as a dry wall in snow, skips the ground pattern too.

All 160 pictures of the three tests below are the same bit for bit before and after, on the desktop and in the browser.

Whole frames on the software driver at 960 × 540, middle of five runs that alternate the versions, 60 frames each:

| | Before | Now |
| --- | ---: | ---: |
| Wall, clear | 23.8 ms | 23.8 ms |
| Wall, snow | 33.3 ms | 28.6 ms |
| Ground, clear | 15.0 ms | 16.8 ms |
| Ground, snow | 28.1 ms | 21.4 ms |
| Wall, rain | 34.1 ms | 37.3 ms |
| Ground, rain | 28.0 ms | 25.9 ms |

Clear weather runs the same code before and after, so differences of 2 to 3 ms are noise. Snow gains and rain does not.

```sh
dotnet run tests/rain-map-smoke.cs
dotnet run tests/snow-tracks-smoke.cs
dotnet run tests/weather-smoke.cs
```

Open:

- Not measured on a graphics card.
- Rain still reads three noise values for every wet wall. One would nearly do, but it changes the picture slightly.
