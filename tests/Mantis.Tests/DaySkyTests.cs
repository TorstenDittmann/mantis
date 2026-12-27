using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class DaySkyTests
{
    private const float Degree = MathF.PI / 180;
    private static float Elevation(Vector3 d) => MathF.Asin(d.Y) / Degree;
    private static float Luminance(Vector3 c) => Vector3.Dot(c, new(.2126f, .7152f, .0722f));

    [Theory]
    [InlineData(45, 172, 68.44)]
    [InlineData(45, 355, 21.56)]
    [InlineData(45, 80, 45)]
    [InlineData(-30, 355, 83.44)]
    [InlineData(80, 355, -13.44)]
    public void NoonSunStandsAtTheHeightOfTheSeason(float latitude, float day, float expected)
    {
        var frame = new DaySky(new() { Latitude = latitude, DayOfYear = day - .5f }).At(12);
        Assert.Equal(expected, Elevation(frame.SunDirection), .25f);
    }

    [Fact]
    public void EquinoxSunRisesInTheEastAndSetsInTheWest()
    {
        var sky = new DaySky(new() { DayOfYear = 80 });
        Assert.True(Vector3.Distance(Vector3.UnitX, sky.At(6).SunDirection) < .01f);
        Assert.True(Vector3.Distance(-Vector3.UnitX, sky.At(18).SunDirection) < .01f);
        // Seen from the north the noon sun is in the south, at +Z. A quarter turn of the compass moves it.
        Assert.True(sky.At(12).SunDirection.Z > .7f);
        Assert.True(new DaySky(new() { DayOfYear = 80, North = MathF.PI / 2 }).At(12).SunDirection.X > .7f);
    }

    [Fact]
    public void MoonFollowsItsPhase()
    {
        var full = new DaySky(new() { DayOfYear = 80, MoonAge = 14.27f }).At(12);
        Assert.InRange(full.MoonPhase, .999f, 1);
        Assert.True(Vector3.Dot(full.SunDirection, full.MoonDirection) < -.99f);
        var dark = new DaySky(new() { DayOfYear = 80, MoonAge = 0 }).At(0);
        Assert.InRange(dark.MoonPhase, 0, .001f);
        Assert.True(Vector3.Dot(dark.SunDirection, dark.MoonDirection) > .99f);
        // A waxing half moon stands in the south at sunset, and a month brings the same phase back.
        var sky = new DaySky(new() { DayOfYear = 80, MoonAge = 6.63f });
        Assert.Equal(.5f, sky.At(18).MoonPhase, .02f);
        Assert.True(sky.At(18).MoonDirection.Z > .3f);
        Assert.Equal(sky.At(18).MoonPhase, sky.At(18 + 24 * 29.530588).MoonPhase, .001f);
    }

    [Fact]
    public void LightFollowsTheAir()
    {
        var sky = new DaySky();
        var noon = sky.At(12);
        Assert.False(noon.Moonlit);
        Assert.InRange(Luminance(noon.SunLight), .9f, 1.2f);
        // A clear noon sky gives level ground 5 to 20 percent of the sun's light, and it is blue overhead.
        Assert.InRange(Luminance(noon.SkyLight) / Luminance(noon.SunLight), .05f, .2f);
        var zenith = noon.Radiance(Vector3.UnitY);
        Assert.True(zenith.Z > 1.5f * zenith.Y && zenith.Y > 1.3f * zenith.X);

        var dusk = sky.At(19.4);
        Assert.InRange(Elevation(dusk.SunDirection), 1, 5);
        Assert.True(dusk.SunLight.X > 2 * dusk.SunLight.Y && dusk.SunLight.Y > 3 * dusk.SunLight.Z);
        var glow = dusk.Radiance(dusk.SunDirection);
        Assert.True(glow.X > 1.5f * glow.Z);
        Assert.True(Luminance(glow) > 2 * Luminance(dusk.Radiance(new(-dusk.SunDirection.X, .1f, -dusk.SunDirection.Z))));

        var night = sky.At(24);
        Assert.True(night.Moonlit);
        Assert.Equal(night.MoonDirection, night.LightDirection);
        Assert.InRange(Luminance(night.SunLight) / Luminance(noon.SunLight), .005f, .02f);
        Assert.True(night.Exposure > noon.Exposure + 4);
        // Night stays darker than noon after exposure.
        Assert.True(Luminance(night.SunLight) * MathF.Pow(2, night.Exposure) < .8f * Luminance(noon.SunLight) * MathF.Pow(2, noon.Exposure));
    }

    [Fact]
    public void LightChangesSmoothlyThroughTheDay()
    {
        var sky = new DaySky(new() { Step = 1 });
        var last = sky.At(0);
        // Half a minute per step crosses many table steps, sunrise, moonset and the change between sun and moon.
        for (int i = 1; i <= 24 * 120; i++)
        {
            var next = sky.At(i / 120.0);
            float scale = MathF.Pow(2, next.Exposure);
            Assert.True(MathF.Abs(next.Exposure - last.Exposure) < .16f, $"exposure at {next.Hours}");
            // The disc clears the horizon within minutes, while exposure is still open for the night.
            Near(next.SunLight * scale, last.SunLight * scale, .7f, "sunlight");
            Near(next.SkyLight * scale, last.SkyLight * scale, .06f, "skylight");
            Near(next.Radiance(Vector3.UnitY) * scale, last.Radiance(Vector3.UnitY) * scale, .06f, "zenith");
            if (next.LightDirection != last.LightDirection && next.Moonlit != last.Moonlit)
                Assert.True(Luminance(next.SunLight + last.SunLight) * scale < .06f, $"the light jumps at {next.Hours}");
            last = next;

            void Near(Vector3 a, Vector3 b, float limit, string what) =>
                Assert.True(Vector3.Abs(a - b) is var d && MathF.Max(d.X, MathF.Max(d.Y, d.Z)) < limit * MathF.Max(1, Luminance(a)), $"{what} jumps at {next.Hours}: {b} to {a}");
        }
    }

    [Fact]
    public void SeekGivesTheSameSkyAsPlaying()
    {
        var weather = new SkyWeather(.4f, .2f);
        var played = new DaySky();
        for (double h = 3; h < 5; h += .01) played.At(h, new((float)(h - 3) / 5, 0));
        played.At(23);
        foreach (double hour in new[] { 4.6, 12, 19.2, 23.7 })
        {
            var a = played.At(hour, weather);
            var b = new DaySky().At(hour, weather);
            Assert.Equal((b.SunLight, b.SkyLight, b.Exposure, b.LightDirection), (a.SunLight, a.SkyLight, a.Exposure, a.LightDirection));
            Assert.Equal((b.Environment.Rotation, b.Environment.Intensity), (a.Environment.Rotation, a.Environment.Intensity));
            Assert.Equal(b.Environment.Map.Pixels, a.Environment.Map.Pixels);
            var (x, y) = (a.Dome(), b.Dome());
            Assert.Equal(y.Instances, x.Instances);
            Assert.Equal(y.Data, x.Data);
            Assert.Equal(y.Mesh.Shading!.Values.ToArray(), x.Mesh.Shading!.Values.ToArray());
            foreach (var name in new[] { "skyHigh", "skyLow" })
                Assert.Equal(((TextureMap)y.Mesh.Shading.Texture(name)!).Image.Pixels, ((TextureMap)x.Mesh.Shading.Texture(name)!).Image.Pixels);
        }
    }

    [Fact]
    public void TheMoonCanRunAheadWithoutTheSeason()
    {
        var sky = new DaySky(new() { DayOfYear = 80, MoonAge = 14.27f });
        var now = sky.At(12);
        var later = sky.At(12, default, 14.765);
        Assert.Equal(now.SunDirection, later.SunDirection);
        Assert.InRange(later.MoonPhase, 0, .001f);
        Assert.Equal(later.MoonDirection, sky.At(12, default, 14.765 + 29.530588 * 3).MoonDirection, (a, b) => Vector3.Distance(a, b) < 1e-3f);
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.At(12, default, double.NaN));
    }

    [Fact]
    public void TheDomeCarriesTheMilkyWayAndTheHalo()
    {
        var plain = new DaySky().At(0);
        Assert.Equal(0, plain.Dome().Data![0].W);
        Assert.Equal(0, plain.Dome().Mesh.Shading!.Factors.BaseColor.W);
        var frame = new DaySky(new() { MilkyWay = 2 }).At(0);
        frame.Halo = 1;
        Assert.Equal(2, frame.Dome().Data![0].W);
        Assert.True(frame.Dome().Mesh.Shading!.Factors.BaseColor.W > 0);
    }

    [Fact]
    public void AFrameCanShowFewerStars()
    {
        Vector4[] Values(float stars) { var frame = new DaySky().At(0); frame.Stars = stars; return frame.Dome().Mesh.Shading!.Values.ToArray(); }
        Vector4[] all = Values(1), half = Values(.5f);
        var changed = Enumerable.Range(0, all.Length).Where(i => all[i] != half[i]).ToArray();
        int discs = Assert.Single(changed);
        Assert.Equal(all[discs] with { Y = all[discs].Y * .5f }, half[discs]);
    }

    [Fact]
    public void TablesHoldUntilTheSunMovesOneStep()
    {
        var sky = new DaySky();
        var a = sky.At(12);
        var b = sky.At(12.001);
        Assert.Same(a.Environment.Map, b.Environment.Map);
        Assert.Same(a.Dome().Mesh.Shading!.Texture("skyHigh"), b.Dome().Mesh.Shading!.Texture("skyHigh"));
        Assert.NotEqual(a.SunDirection, b.SunDirection);
        Assert.NotSame(a.Environment.Map, sky.At(13).Environment.Map);
    }

    [Theory]
    [InlineData(12, 0, 0)]
    [InlineData(5, 0, 0)]
    [InlineData(24, 0, 0)]
    [InlineData(12, 1, 0)]
    [InlineData(9, .5f, .6f)]
    public void EnvironmentMatchesTheSky(double hours, float clouds, float haze)
    {
        var frame = new DaySky().At(hours, new(clouds, haze));
        var map = frame.Environment.Map;
        // Row six holds irradiance over pi and row zero mirror reflections. The +Y face is column two.
        Vector3 Texel(int face, int row, int x, int y)
        {
            int at = ((row * (map.Size + 2) + y + 1) * map.Width + face * (map.Size + 2) + x + 1) * 4;
            return new Vector3((float)map.Pixels[at], (float)map.Pixels[at + 1], (float)map.Pixels[at + 2]) * frame.Environment.Intensity;
        }
        int half = map.Size / 2;
        Close(frame.SkyLight, Texel(2, 6, half, half), .06f);
        Close(frame.Radiance(Vector3.UnitY), Texel(2, 0, half, half), .06f);
        // Straight at the sun's azimuth, which the rotation puts at +X.
        float up = 1f / map.Size;
        var toward = Vector3.Normalize(new Vector3(frame.SunDirection.X, 0, frame.SunDirection.Z)) + new Vector3(0, up, 0);
        Close(frame.Radiance(toward), Texel(0, 0, half, half - 1), .15f);

        static void Close(Vector3 expected, Vector3 actual, float tolerance) =>
            Assert.True(Vector3.Distance(expected, actual) < tolerance * expected.Length(), $"{expected} against {actual}");
    }

    [Theory]
    [InlineData(65.3f, 0)]
    [InlineData(21.1f, .17f)]
    [InlineData(3.5f, 0)]
    [InlineData(.5f, .05f)]
    [InlineData(-3.5f, 0)]
    [InlineData(-8.5f, .4f)]
    public void BlendedTablesMatchTheAirBetweenThem(float elevation, float haze)
    {
        var air = new AirModel(haze, new(.22f, .2f, .17f));
        foreach (var _ in air.Build()) { }
        var parts = new SkyTables(new(.22f, .2f, .17f), 8).Around(elevation, haze);
        float level = SkyTables.Level(parts), sine = MathF.Sin(elevation * Degree);
        foreach (int y in new[] { 4, 16, 32, 47 })
            foreach (int x in new[] { 0, 8, 31 })
            {
                float t = y / 47f;
                var (exact, mist) = air.Look(MathF.Sin(t * t * MathF.PI / 2), MathF.PI * x / 31, sine);
                Vector3 blended = default;
                foreach (var (node, share) in parts) blended += level * share * (node.Air[y * 32 + x] + node.Mist[y * 32 + x]);
                exact += mist;
                Assert.True(Vector3.Distance(exact, blended) < (elevation < -6 ? .25f : .1f) * exact.Length() + .02f * level, $"{exact} against {blended} at {x}, {y}");
            }
    }

    [Fact]
    public void WeatherCoversTheSky()
    {
        var sky = new DaySky();
        var clear = sky.At(12);
        var gray = sky.At(12, new(1));
        Assert.True(Luminance(gray.SunLight) < .03f * Luminance(clear.SunLight));
        float before = Luminance(clear.SunLight * clear.LightDirection.Y + clear.SkyLight);
        Assert.InRange(Luminance(gray.SunLight * gray.LightDirection.Y + gray.SkyLight) / before, .3f, .45f);
        var zenith = gray.Radiance(Vector3.UnitY);
        Assert.InRange(zenith.Z / zenith.X, .8f, 1.3f);
        Assert.Equal(3, Luminance(zenith) / Luminance(gray.Radiance(new(1, .0001f, 0))), .1f);
        // Haze dims the sun and brightens the sky around it.
        var haze = sky.At(12, new(0, .5f));
        Assert.True(Luminance(haze.SunLight) < .97f * Luminance(clear.SunLight));
        Assert.True(Luminance(haze.Radiance(haze.SunDirection)) > 3 * Luminance(clear.Radiance(clear.SunDirection)));

        Assert.Equal(default, SkyWeather.From(new(0, 0, 0, default, 12, 1)));
        Assert.Equal(1, SkyWeather.From(new(1, 0, 0, default, 12, 1)).Clouds);
        Assert.Equal(.7f, SkyWeather.From(new(0, 0, 0, default, 12, .3f)).Clouds, .001f);

        // A storm is darker than a gray day, and the picture keeps some of its gloom.
        var storm = sky.At(12, new(1) { Storm = 1 });
        Assert.InRange(Luminance(storm.SkyLight) / Luminance(gray.SkyLight), .3f, .5f);
        Assert.True(Luminance(storm.SkyLight) * MathF.Pow(2, storm.Exposure) < .8f * Luminance(gray.SkyLight) * MathF.Pow(2, gray.Exposure));
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.At(12, new(1) { Storm = 2 }));
    }

    private static Scene Lit() => new() { Lighting = new Lighting(Matrix4x4.Identity, new(1, 2, 3, 4), new(0, 1, 0, .5f), default, default) };

    [Fact]
    public void ApplyLightsTheScene()
    {
        var frame = new DaySky().At(9, new(.5f));
        var scene = Lit();
        scene.Atmosphere = new Atmosphere { Density = .01f };
        frame.Apply(scene, 1);
        Assert.Equal(new Vector4(frame.LightDirection, .5f), scene.Lighting!.Value.SunExposure);
        Assert.Equal(new Vector4(1, 2, 3, 4), scene.Lighting.Value.EyeTime);
        Assert.Equal(frame.SunLight, scene.SunLight);
        Assert.Equal(frame.Exposure + 1, scene.HdrExposure);
        Assert.Equal(frame.Ambient, scene.Atmosphere.Ambient);
        Assert.Equal(Surface.Sky, Assert.Single(scene.Batches).Mesh.Surface);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Atmosphere));
        var fog = new AtmosphereBuffer();
        fog.Update(scene);
        Assert.Equal([scene.SunLight.X, scene.SunLight.Y, scene.SunLight.Z, 0], fog.Data[AtmosphereBuffer.SunOffset..(AtmosphereBuffer.SunOffset + 4)]);

        // A cloud layer casts its own shadows, so the sun keeps its light.
        scene = Lit();
        scene.Atmosphere = new Atmosphere { Clouds = new CloudLayer { Coverage = 0 } };
        frame.Apply(scene);
        Assert.Equal(frame.ClearLight, scene.SunLight);
        Assert.Equal(.5f, scene.Atmosphere.Clouds!.Coverage);
        Assert.Throws<ArgumentException>(() => frame.Apply(new Scene()));
    }

    [Fact]
    public void StarTurnPlacesStarsOfOnesOwn()
    {
        var sky = new DaySky(new DaySkySettings { Latitude = 36 });
        Vector3 Seen(double hour, Vector3 star) => Vector3.Transform(star, Quaternion.Conjugate(sky.At(hour, default).StarTurn));
        // The pole stands still, as high as the latitude. Half a day later a star of the equator is as far below the horizon as it was above.
        Assert.Equal(MathF.Sin(36 * MathF.PI / 180), Seen(3, Vector3.UnitZ).Y, 4);
        Assert.True(Vector3.Distance(Seen(3, Vector3.UnitZ), Seen(15, Vector3.UnitZ)) < 1e-4f);
        Assert.Equal(-Seen(3, Vector3.UnitX).Y, Seen(15, Vector3.UnitX).Y, 1);
    }

    [Fact]
    public void GainMovesLightFromTheExposureToTheSky()
    {
        var frame = new DaySky().At(19);
        Scene plain = Lit(), strong = Lit();
        plain.Atmosphere = strong.Atmosphere = new Atmosphere { Density = .01f };
        frame.Apply(plain, 1);
        frame.Gain = 8;
        frame.Apply(strong, 1);
        // The sky lights the land by 8 times as much, and the picture is exposed for three stops less.
        Assert.Equal(plain.HdrExposure!.Value - 3, strong.HdrExposure!.Value, 4);
        Assert.Equal(plain.SunLight * 8, strong.SunLight);
        Assert.Equal(plain.Environment!.Value.Intensity * 8, strong.Environment!.Value.Intensity, 4);
        Assert.Equal(plain.Atmosphere!.Ambient * 8, strong.Atmosphere!.Ambient);
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Gain = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => frame.Gain = float.NaN);
    }

    [Fact]
    public void BakedLightFollowsTheTimeOfDay()
    {
        var sky = new DaySky();
        var noon = sky.At(12);
        Assert.True(Vector3.Distance(Vector3.One, noon.BakedTint(noon)) < 1e-5f);
        var dusk = sky.At(19).BakedTint(noon);
        Assert.InRange(Luminance(dusk), .1f, .5f);
        Assert.True(Luminance(sky.At(24).BakedTint(noon)) < .03f);
        // Without reflected sunlight only the sky counts.
        Assert.True(Vector3.Distance(sky.At(19).SkyLight / noon.SkyLight, sky.At(19).BakedTint(noon, 0)) < 1e-5f);
        // The sun of a dusk bounce is redder than the sky.
        var red = sky.At(19).BakedTint(noon, 1);
        Assert.True(red.X / red.Z > dusk.X / dusk.Z);
    }

    [Fact]
    public void RejectsInvalidInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DaySky(new() { Latitude = 91 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DaySky(new() { Step = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DaySky(new() { Ground = new(2, 0, 0) }));
        var sky = new DaySky();
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.At(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.At(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => sky.At(1, new(1.1f)));
        var scene = Lit();
        scene.SunLight = new(-1, 0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void OldSurfacesAskForPreparation()
    {
        const string old = "@fragment fn main() {}";
        var shader = new SurfaceShader("old", [], [], old, "void surface(inout Surface s, SurfaceInput i) {}");
        var scene = Lit();
        scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = shader.CreateMaterial(new(Vector4.One, 0, 1)) }, Matrix4x4.Identity, Vector4.One);
        RenderGraph.ForScene(scene);
        scene.SunLight = new(.5f);
        Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
    }

    // Every new amount of haze needs tables of its own. A front of 20 seconds used to build them in four frames of play.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(.25f, .8f)]
    public void ARainFrontWaitsForNoTables(float from, float to)
    {
        var sky = new DaySky();
        const double Tick = 1 / 3600.0 / 60;
        double hours = 15;
        for (int i = 0; i < 600; i++, hours += Tick * 20) sky.At(hours, new(from, from));
        int start = sky.Waited;
        for (int i = 0; i <= 1200; i++, hours += Tick * 20) sky.At(hours, new(from, from + (to - from) * i / 1200));
        Assert.Equal(start, sky.Waited);
    }

    // A year in 40 seconds: the clock stands still for about seven frames and then jumps a day, which moves the moon by up
    // to ten degrees, while autumn's mist comes and goes. Ridgeway used to build a table within a frame 232 times.
    [Fact]
    public void AClockThatJumpsByDaysWaitsForNoTables()
    {
        var sky = new DaySky(new() { Latitude = 47, DayOfYear = 0 });
        int start = 0;
        for (int tick = 0; tick < 2400; tick++)
        {
            double year = .03 + tick / 2400.0;
            float mist = .55f * WeatherShelter.SmoothStep(.5f, .64f, (float)year) * (1 - WeatherShelter.SmoothStep(.72f, .8f, (float)year));
            sky.At(Math.Floor(80 + year * 365.2422) * 24 + 10.2, new(.1f, mist));
            if (tick == 0) start = sky.Waited;
        }
        Assert.Equal(start, sky.Waited);
    }
}
