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
        // The torch shines from the hand that holds it. A tired battery makes it yellow and weak, and then it flickers.
        if (world.Hero.Lit)
        {
            var (at, way) = world.Hero.Limbs.Beam(world, sight); float full = Math.Clamp(world.Needs.Battery * 4, 0, 1), flicker = full < .5f && MathF.Sin(sight.Seconds * 31) + MathF.Sin(sight.Seconds * 47.3f) > .6f + 2 * full ? .35f : 1; way = Vector3.Normalize(Vector3.Lerp(way, sight.Forward, .75f));
            sight.Lights.Add(LocalLight.Spot(at, Vector3.Lerp(new(1, .58f, .26f), new(1, .86f, .66f), full) * (60 * (.22f + .78f * full) * flicker), 45, way, .16f, .52f, shadows: true));
            // Around the beam lies a weak ring from the rim of the mirror, and what the beam hits throws a little light back on the hands.
            var warm = new Vector3(1, .80f, .56f) * (full * .8f + .2f) * flicker; float far = 45; var eye = world.Hero.Eye; if (world.Level.Rigid.CastRay(eye, eye + sight.Forward * 45, out var hit)) far = 45 * hit.Fraction; sight.Lights.Add(LocalLight.Spot(at, warm * 2.6f, 16, way, .50f, 1.02f)); sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * .62f + new Vector3(0, .22f, 0), warm * (.035f + .42f / (1 + .35f * far * far)), 1.6f));
        }
        scene.LocalLights = [.. sight.Lights]; scene.Bloom = new Bloom(1.1f, .3f, .7f, .5f); scene.AmbientOcclusion = new AmbientOcclusion(.8f, 1.2f) { HalfResolution = true };
    }
}
