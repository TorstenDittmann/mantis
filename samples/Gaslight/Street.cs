using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The lamps and camera route of a night market street, shared with the cross-host light test.
/// Everything here depends only on the tick, which may be fractional, so the test can rebuild any frame of the sample.
/// </summary>
public static class Street
{
    public const int Length = 1200;
    /// <summary>The street runs from z = 4 down to z = -122. Lamps hang between x = -4.2 and 4.2.</summary>
    public const float Near = 4, Far = -122;
    public const int Garlands = 20, GarlandLamps = 17;
    public const float FarPlane = 200, Exposure = .65f;
    /// <summary>A low moon behind the walking camera. It grazes the street, so the lamps dominate.</summary>
    public static readonly Vector3 Moon = Vector3.Normalize(new(.25f, .09f, 1));

    private static readonly Vector3[] Palette =
    [
        new(3.2f, 1.7f, .55f), new(3.4f, .9f, .4f), new(.6f, 1.3f, 3.2f),
        new(2.6f, .6f, 2.4f), new(.9f, 2.8f, 1.2f), new(3.3f, 2.6f, 1.6f)
    ];

    /// <summary>Lamps in a fixed order. The four swinging gate lanterns request shadows and come first.</summary>
    public static LocalLight[] Lights(float tick, LocalLight[]? reuse = null)
    {
        var lights = reuse ?? new LocalLight[Count];
        int n = 0;
        for (int gate = 0; gate < 4; gate++)
        {
            float swing = .7f * Sin(tick * .045f + gate * 1.7f);
            lights[n] = LocalLight.Point(new(swing, 3.1f, -15 - 30 * gate), new(9, 6.5f, 3.6f), 6.5f, shadows: true);
            n++;
        }
        // Stall lanterns low on both sides, every 80 cm.
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 151; i++)
        {
            lights[n] = LocalLight.Point(new(4.2f * side, 1.1f, 2 - .8f * i), Color(n), 1.8f);
            n++;
        }
        // A higher inner string on both sides, every meter.
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 121; i++)
        {
            lights[n] = LocalLight.Point(new(2.4f * side, 1.5f, 1 - i), Color(n) * .8f, 1.9f);
            n++;
        }
        // Garlands sag across the street every six meters. One in ten is dark, and the gap travels.
        for (int g = 0; g < Garlands; g++)
        {
            bool dark = ((int)tick / 30 + g) % 10 == 0;
            for (int i = 0; i < GarlandLamps; i++)
            {
                float x = -4 + .5f * i, sag = .6f * (1 - x * x / 16);
                var color = dark ? Vector3.Zero : Color(n) * .9f;
                lights[n] = LocalLight.Point(new(x, 2.6f - sag, -3 - 6 * g), color, 2.6f);
                n++;
            }
        }
        return lights;
    }

    public const int Count = 4 + 2 * 151 + 2 * 121 + Garlands * GarlandLamps;

    /// <summary>Each lamp's palette entry, also used to tint its bulb.</summary>
    public static int Hue(int index) => (index * 7 + index / 5) % Palette.Length;
    public static Vector3 Tone(int hue) => Palette[hue];

    private static Vector3 Color(int index) => Palette[Hue(index)] * 1.3f;

    /// <summary>
    /// Walk down the street at eye height, rise on a crane over the far end, then swing up to a high view
    /// of the whole street. Each move eases in and out.
    /// </summary>
    public static CameraPose Camera(float tick)
    {
        tick = Math.Clamp(tick, 0, Length);
        float fov = 62 * PI / 180;
        if (tick <= 600)
        {
            float t = Ease(tick / 600f), z = 6 - 76 * t;
            return new(new(.35f * Sin(tick * .02f), 1.7f, z), new(0, 1.2f, z - 20), fov);
        }
        var walkEnd = new CameraPose(new(.35f * Sin(12), 1.7f, -70), new(0, 1.2f, -90), fov);
        var crane = new CameraPose(new(0, 15, -96), new(0, 0, -40), fov);
        if (tick <= 900) return CameraPose.Lerp(walkEnd, crane, Ease((tick - 600) / 300f));
        var overview = new CameraPose(new(5, 44, 26), new(0, 0, -58), 52 * PI / 180);
        return CameraPose.Lerp(crane, overview, Ease((tick - 900) / 300f));
    }

    private static float Ease(float t) => t * t * (3 - 2 * t);
}
