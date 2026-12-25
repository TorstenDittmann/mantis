using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The rules of the weather: gusts that travel over the land, how far one can see in blown snow, and where the lee is. Everybody may ask, men and
/// foes alike, and the picture shows the same numbers. Everything follows from <see cref="World.Air"/>, the place and the tick.
/// </summary>
internal static class Gale
{
    /// <summary>From about .2 in a lull to about 1.8 in a gust, times the mean wind. Gusts come with the wind, so whoever looks into it sees them coming.</summary>
    public static float Gust(in Air air, double seconds, Vector3 at)
    {
        float speed = Speed(air); if (air.Gusts <= 0) return 1;
        float along = speed > .01f ? (at.X * air.Wind.X + at.Z * air.Wind.Y) / speed : 0; double t = seconds - along / (4 + speed);
        float wave = .72f * Noise(t * .14, 0) + .28f * Noise(t * .55, 7); return 1 + air.Gusts * Math.Clamp((wave - .5f) * 2.6f, -.8f, .8f);
    }
    /// <summary>
    /// The storm of the last night, dark blue grey, where lamps are the only warmth. how: about .4 while it comes up and people still work, .8 on the
    /// rope, 1 at its worst. Use it as <c>world.Blow(Gale.Nightfall(world.Air, .8f), 20)</c>.
    /// </summary>
    public static Air Nightfall(in Air air, float how) => air with { SunHeight = air.SunHeight + (2 - air.SunHeight) * how, Wind = Vector2.Normalize(new(26, 14)) * (12 + 18 * how), Gusts = .6f + .4f * how, Drift = .7f + .3f * how, Snow = .9f * MathF.Sqrt(how) * how + .05f, Cloud = .8f + .2f * how, Dark = how };
    public static float Gust(World world, Vector3 at) => Gust(world, world.Tick / 60.0, at);
    /// <summary>The same with the squall that runs over the land, if there is one.</summary>
    public static float Gust(World world, double seconds, Vector3 at)
    {
        float calm = Gust(world.Air, seconds, at); if (world.Squall is not { } q) return calm;
        float behind = q.Front(seconds) - q.Along(at); return behind > 0 ? calm + (Squall.Force - calm) * q.Strong * Smooth(behind / 5) * (1 - Smooth((behind - q.Deep) / 26)) : calm + (MathF.Min(calm, .35f) - calm) * q.Strong * Smooth((behind + 60) / 25);
        static float Smooth(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }
    /// <summary>How deep inside a squall a place is, from 0 to 1.</summary>
    public static float Within(World world, double seconds, Vector3 at)
    {
        if (world.Squall is not { } q) return 0; float behind = q.Front(seconds) - q.Along(at); return q.Strong * Ease(behind / 7) * (1 - Ease((behind - q.Deep) / 26));
        static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
    }
    /// <summary>
    /// Send a white wall of snow over the land with the wind. The wind holds its breath before it, so one sees it come. It reaches a place after some seconds
    /// and stays for some more. A new one takes the place of the last.
    /// </summary>
    /// <param name="after">Seconds until it is here. Two or three are enough to do something about it.</param>
    /// <param name="stays">Seconds it blows with full force.</param>
    /// <param name="toward">Where it goes, when that is not simply down the wind. One that comes from the side of the view is seen best.</param>
    public static void Strike(World world, Vector3 at, float after, float stays, float strong = 1, Vector3? toward = null)
    {
        var way = toward is { } t ? new(t.X, t.Z) : world.Air.Wind; float speed = MathF.Sqrt(way.X * way.X + way.Y * way.Y); way = speed > .01f ? new(way.X / speed, way.Y / speed) : new(1, 0);
        world.Squall = new(way, at.X * way.X + at.Z * way.Y, world.Tick + (int)(after * 60), stays * Squall.Speed, strong);
    }
    public static float Speed(in Air air) => MathF.Sqrt(air.Wind.X * air.Wind.X + air.Wind.Y * air.Wind.Y);

    /// <summary>How thick the air is with snow and mist, as the share of light that is lost on a metre.</summary>
    public static float Thick(in Air air, float gust)
    {
        // A little snow hardly hides anything, and a full storm hides everything but one's own hands.
        float snow = air.Snow * air.Snow, drift = air.Drift * air.Drift; gust = Math.Clamp(gust, .2f, 1.8f);
        return (1 - air.Deep) * (1 - .66f * air.Lit) * (.0001f * (1 - .95f * air.Clean) + .36f * snow * snow * (.15f + .80f * gust * gust) + .012f * drift * drift * gust) + .10f * air.Mist * air.Mist;
    }
    /// <summary>How much of a footprint in the open the wind and new snow fill in a second: minutes on a calm day, half a minute in strong drift, ten seconds in a storm.</summary>
    public static float Fill(in Air air) => (1 - air.Deep) * (.002f + .030f * air.Drift * air.Drift + .080f * air.Snow * air.Snow);
    /// <summary>Metres at which a dark figure disappears in the air. A torch or a flare carries about twice as far.</summary>
    public static float Sight(World world, Vector3 at) => Math.Clamp(2.6f / Thick(world.Air, Gust(world, at)), 2, 20000);
    /// <summary>Whether one can make out a figure from here: nothing solid lies between, and the air lets it through.</summary>
    public static bool Shows(World world, Vector3 from, Vector3 to, float carries = 1)
    {
        float far = Length(to - from); return far < Sight(world, Lerp(from, to, .5f)) * carries && world.Level.Sees(from, to);
    }

    /// <summary>How well walls, sledges and drifts keep the wind off a point, from 0 in the open to 1 close behind something tall.</summary>
    public static float Lee(World world, Vector3 at)
    {
        float room = world.Level.Room(at)?.Shelter ?? 0, speed = Speed(world.Air); if (room >= 1 || speed < .5f) return room;
        var up = new Vector3(-world.Air.Wind.X / speed, 0, -world.Air.Wind.Y / speed); var side = new Vector3(-up.Z, 0, up.X); float kept = 0;
        // Low and high, straight into the wind and a little to both sides. What stands far away keeps off less.
        for (int i = 0; i < 6; i++)
        {
            var from = at + new Vector3(0, i < 3 ? .5f : 1.5f, 0); var way = up + Scale(side, (i % 3 - 1) * .35f);
            if (world.Level.Rigid.CastRay(from, from + Scale(way, 7), out var hit, Still)) kept += 1 - .7f * hit.Fraction;
        }
        return MathF.Max(room, Math.Clamp(kept / 5, 0, 1));
    }
    private static readonly Mantis.Core.RigidFilter Still = new() { Dynamic = false };

    /// <summary>The wind that somebody feels at a point, in metres per second.</summary>
    public static Vector3 Wind(World world, Vector3 at) { float k = Gust(world, at) * (1 - Lee(world, at)); return new(world.Air.Wind.X * k, 0, world.Air.Wind.Y * k); }

    private static float Noise(double x, int seed)
    {
        double floor = Math.Floor(x); long i = (long)floor; float f = (float)(x - floor); f = f * f * (3 - 2 * f); float a = Hash(i, seed), b = Hash(i + 1, seed); return a + (b - a) * f;
        static float Hash(long i, int seed) { uint h = (uint)(i * 374761393 + seed * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    }
}

/// <summary>A gust with an edge: a wall of blown snow that runs over the land. See <see cref="Gale.Strike"/>.</summary>
/// <param name="Way">Where it goes, on X and Z.</param>
/// <param name="Aim">How far along that way the place lies that it hits at <paramref name="Tick"/>.</param>
/// <param name="Deep">Metres from its front to where it gets weaker.</param>
internal readonly record struct Squall(Vector2 Way, float Aim, int Tick, float Deep, float Strong)
{
    /// <summary>Metres a second, slower than the wind in it, so that one can see it come.</summary>
    public const float Speed = 17, Force = 1.8f;
    public float Along(Vector3 at) => at.X * Way.X + at.Z * Way.Y;
    /// <summary>Where its front is, along its way.</summary>
    public float Front(double seconds) => Aim + (float)(seconds - Tick / 60.0) * Speed;
}
