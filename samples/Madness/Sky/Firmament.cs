using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The light of the sky for one state of the air, in linear radiance. White snow that lies flat in the light of <see cref="Sun"/> and the sky has its
/// albedo times the sum of both. Art/sky/dome.glsl paints the same sky, with clouds.
/// </summary>
internal readonly record struct Firmament(Vector3 Sun, Vector3 Zenith, Vector3 Horizon, Vector3 Glow, float Open, float Height)
{
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static Vector3 Exp3(Vector3 v) => new(Exp(v.X), Exp(v.Y), Exp(v.Z));

    /// <summary>The way to the sun.</summary>
    public static Vector3 ToSun(in Air air)
    {
        var (sw, cw) = SinCos(air.SunWay * PI / 180); var (sh, ch) = SinCos(Max(air.SunHeight, .6f) * PI / 180); return new(sw * ch, sh, -cw * ch);
    }

    /// <summary>The same way, moved to the nearest whole step of so many degrees.</summary>
    public static Vector3 Stepped(Vector3 way, float degrees)
    {
        float step = degrees * PI / 180, side = Round(Atan2(way.X, -way.Z) / step) * step, up = Round(Asin(Math.Clamp(way.Y, -1, 1)) / step) * step; var (sw, cw) = SinCos(side); var (sh, ch) = SinCos(up); return new(sw * ch, sh, -cw * ch);
    }

    public static Firmament At(in Air air)
    {
        float height = Max(air.SunHeight, .6f), up = Sin(height * PI / 180);
        // Light goes a longer way through the air when the sun is low, and loses its blue. The air here is thin and clean.
        float way = 1 / (up + .15f * Pow(height + 3.9f, -1.25f)); var sun = 3.3f * Exp3(new Vector3(-.050f, -.092f, -.190f) * Min(way, 16));
        // Clouds and snow in the air take the sun away long before they are thick.
        float open = (1 - Smooth(.30f, .92f, air.Cloud)) * (1 - Smooth(.25f, .8f, air.Snow)), day = Smooth(-2, 26, height), low = 1 - Smooth(3, 17, height);
        var zenith = Vector3.Lerp(new(.046f, .100f, .215f), new(.095f, .205f, .430f), day); var horizon = Vector3.Lerp(new(.46f, .415f, .36f), new(.50f, .635f, .78f), Smooth(2, 18, height));
        var glow = Vector3.Lerp(new(1.15f, .62f, .26f), new(1.0f, .80f, .55f), Smooth(3, 16, height)) * (.55f + .45f * low);
        // Under a closed cover everything is one grey, brightest overhead.
        // The very last light: red on whatever still stands high enough, and violet everywhere else.
        float last = 1 - Smooth(.8f, 2.8f, height); sun *= Vector3.Lerp(Vector3.One, new(1.25f, .60f, .62f), last); zenith = Vector3.Lerp(zenith, new(.030f, .040f, .100f), last); horizon = Vector3.Lerp(horizon, new(.34f, .215f, .235f), last); glow = Vector3.Lerp(glow, new(1.30f, .40f, .20f), last);
        // High up less air lies between the eye and the dark, and the sun has lost less of its light on the way.
        zenith = Vector3.Lerp(zenith, new(.010f, .024f, .080f), air.Thin); horizon = Vector3.Lerp(horizon, new(.24f, .33f, .50f), air.Thin); glow *= 1 - .45f * air.Thin; sun = Vector3.Lerp(sun, new(3.35f, 2.75f, 1.95f), air.Thin);
        // Under a roof that is open only at its far edge the light is slate from above and copper from the side.
        // When the sun stands a little higher in that gap, its light is yellow.
        float gold = Smooth(4.6f, 6, height); zenith = Vector3.Lerp(zenith, Vector3.Lerp(new(.034f, .041f, .054f), new(.036f, .045f, .052f), gold), air.Lid); horizon = Vector3.Lerp(horizon, Vector3.Lerp(new(.175f, .128f, .105f), new(.175f, .160f, .125f), gold), air.Lid); glow = Vector3.Lerp(glow, Vector3.Lerp(new(.80f, .29f, .075f), new(.90f, .52f, .18f), gold), air.Lid);
        float closed = 1 - open; var grey = new Vector3(.425f, .44f, .458f) * (.45f + .55f * day) * Vector3.Lerp(Vector3.One, new(.30f, .345f, .375f), air.Lid); // A closed roof of slate is darker than a cover of cloud.
        sun = Vector3.Lerp(sun, Vector3.Lerp(new(1.75f, .74f, .30f), new(2.10f, 1.32f, .56f), gold), air.Lid); return new(sun * open, Vector3.Lerp(zenith, grey * 1.12f, closed), Vector3.Lerp(horizon, grey * .92f, closed), glow * open, open, height);
    }

    /// <summary>The radiance of the sky without clouds and without the sun's disc, for the sun at an azimuth of zero (+X).</summary>
    public Vector3 Look(Vector3 d, Vector3 toSun)
    {
        float h = Max(d.Y, 0), near = Max(Vector3.Dot(d, toSun), 0); var c = Vector3.Lerp(Horizon, Zenith, 1 - Exp(-4.2f * h));
        c += Glow * (.34f * Pow(near, 7) * Exp(-4.2f * h) + .42f * Pow(near, 60) + 1.8f * Pow(near, 700)); return c;
    }

    /// <summary>What flat snow sends back, and so what lights everything from below.</summary>
    public Vector3 Ground { get { var sky = Vector3.Lerp(Horizon, Zenith, .55f); return .82f * (Sun * Sin(Height * PI / 180) + sky + Glow * .06f); } }

    /// <summary>What mirrors and shaded sides see, with the sun toward +X.</summary>
    public EnvironmentMap Bake()
    {
        const int Wide = 48, High = 24; var map = new Vector3[Wide * High]; var (s, c) = SinCos(Height * PI / 180); var sun = new Vector3(c, s, 0); var ground = Ground;
        for (int y = 0; y < High; y++) for (int x = 0; x < Wide; x++)
        {
            float turn = ((x + .5f) / Wide - .5f) * Tau, lift = (.5f - (y + .5f) / High) * PI; var d = new Vector3(Cos(turn) * Cos(lift), Sin(lift), Sin(turn) * Cos(lift));
            map[y * Wide + x] = Vector3.Lerp(ground, Look(d, sun), Smooth(-.06f, .03f, d.Y));
        }
        return EnvironmentMap.Bake(Wide, High, map, 16, 64);
    }
}
