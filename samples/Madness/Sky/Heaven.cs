using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Light, air and the finish of the picture. A plain first version that follows <see cref="World.Air"/>. Sky makes it the Antarctic.</summary>
internal sealed class Heaven
{
    // Seventy degrees south in December: the sun goes round and never sets.
    private static readonly DaySky Sky = new(new DaySkySettings { Latitude = -66, DayOfYear = 356, Ground = new(.72f, .76f, .82f), MaxExposure = 1.4f });
    private static readonly EnvironmentMap Night = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.004f, .0045f, .005f), 128)]);

    /// <summary>Before anything is drawn: the sun, the sky, the fog.</summary>
    public void Light(Scene scene, World world, in Sight sight)
    {
        // The hour of the morning at which the sun stands about as high as it should.
        var air = world.Air; var sky = Sky.At(3 + Math.Clamp(air.SunHeight, 0, 46) / 5.2, new SkyWeather(Clouds: air.Cloud));
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Forward * 14, sky.LightDirection, 60), new(sight.Eye, sight.Seconds), new(0, 1, 0, 1), default, default); scene.SunShadows = new SunShadows { Distance = 120 };
        scene.Atmosphere = new Atmosphere { Density = .0002f + .05f * air.Mist * air.Mist + .03f * air.Snow * air.Snow, Distance = 300 };
        if (air.Deep < .5f) { sky.Apply(scene); return; }
        // Nothing of the sky arrives in the deep. Only lamps do.
        scene.SunLight = default; scene.Environment = new EnvironmentLighting(Night); scene.HdrExposure = 1; scene.ClearColor = new(.001f, .001f, .0015f, 1); scene.Atmosphere = scene.Atmosphere with { Ambient = new(.0004f), SunIntensity = 0 };
    }

    /// <summary>After everything is drawn: lamps, snow in the air, lens and colour.</summary>
    public void Finish(Scene scene, World world, in Sight sight)
    {
        if (world.Hero.Lit) { var right = Vector3.Normalize(Vector3.Cross(sight.Forward, Vector3.UnitY)); sight.Lights.Add(LocalLight.Spot(sight.Eye + right * .22f - Vector3.UnitY * .18f, new Vector3(1, .86f, .66f) * 60, 45, sight.Forward, .16f, .52f, shadows: true)); }
        scene.LocalLights = [.. sight.Lights]; scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.AmbientOcclusion = new AmbientOcclusion(.8f, 1.2f) { HalfResolution = true };
    }
}
