using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Where a car is, how far it has rolled and which lamps are lit: 1 brake, 2 left, 4 right, 8 lights.</summary>
internal readonly record struct Car(float X, float Z, float Way, float Rolled, int Lamps);

/// <summary>Someone who walks along X.</summary>
internal readonly record struct Walker(float X, float Z, float Way, float Walked)
{
    /// <summary>The guest walks on the road, the others on the pavement.</summary>
    public float Y => Z is > Street.Across and < Street.Kerb ? 0 : Street.Step;
}

/// <summary>
/// Everything that moves, as a function of the tick, so that a seek, a live frame between two ticks and a replay agree.
/// The street runs along X. The forecourt starts at z = 1.5 and the hotel stands behind the camera.
/// </summary>
internal static class Street
{
    public const int Length = 1680, Stops = 330, Leaves = 870;
    public const float Kerb = 1.5f, Step = .1f, Hotel = 9.5f, Across = -7.4f, Shops = -10.6f;
    private const float Seconds = Length / 60f, Pace = 8;

    private static float Smooth(float from, float to, float t) => (t = Math.Clamp((t - from) / (to - from), 0, 1)) * t * t * (t * (t * 6 - 15) + 10);

    // ---- Camera

    /// <summary>
    /// How far the camera looks down. First at the street, then until the taxi and the guest beside it have left the picture
    /// down to their wheels and shoes, and back up to an empty street.
    /// </summary>
    public static float Pitch(double tick)
    {
        float t = (float)(tick / 60 % Seconds);
        return .05f + .278f * Smooth(6.2f, 8.8f, t) - .278f * Smooth(20.4f, 23.4f, t);
    }

    /// <summary>The camera of the film, turned to the right and up by the viewer.</summary>
    public static CameraPose Camera(double tick, Vector2 turn = default)
    {
        float t = (float)(tick / 60 % Seconds), a = Tau * t / Seconds, down = Pitch(tick);
        Vector3 eye = new(.35f * Sin(a), .9f, 5.5f + .12f * Cos(a));
        float side = turn.X - .05f * Sin(a), up = Math.Clamp(turn.Y - down, -1.3f, .8f);
        return new(eye, eye + new Vector3(Sin(side) * Cos(up), Sin(up), -Cos(side) * Cos(up)), .748f - 1.367f * down);
    }

    /// <summary>Whether a box shows in a wide picture.</summary>
    public static bool Seen(CameraPose camera, Vector3 min, Vector3 max) => Geometry.Visible(min, max, camera.ViewProjection(16f / 9, .1f, 200));

    // ---- Traffic

    /// <summary>The taxi first, then those that pass by.</summary>
    public static Car[] Cars(double tick)
    {
        float t = (float)(tick / 60 % Seconds);
        // It brakes for four seconds, waits and pulls away.
        const float stop = Stops / 60f, leave = Leaves / 60f, brake = 2, pull = 1.7f, next = 23;
        float at, s = t > next ? t - Seconds : t;
        if (s < stop) at = stop - s < Pace / brake ? .5f * brake * (stop - s) * (stop - s) : Pace * Pace / (2 * brake) + Pace * (stop - s - Pace / brake);
        else if (s < leave) at = 0;
        else at = s - leave < Pace / pull ? -.5f * pull * (s - leave) * (s - leave) : -(Pace * Pace / (2 * pull) + Pace * (s - leave - Pace / pull));
        bool slows = s < stop && stop - s < Pace / brake, waits = s >= stop && s < leave - .4f;
        int lamps = 8 | (slows || waits ? 1 : 0) | (s < stop + 6.5f && stop - s < 6 ? 2 : 0) | (s > leave - 2.4f && s < leave + 2.5f ? 4 : 0);
        return
        [
            // It drives to -X, with its left side to the kerb.
            new(at - .35f, -1.35f, -1, -at, lamps), By(19.4f, 7.6f, -1.75f, -1), By(3.1f, 8.4f, -5.3f, 1), By(11.6f, 7.4f, -5.2f, 1), By(17.2f, 8.8f, -5.3f, 1),
        ];

        // A car that passes the middle at a time. It starts over far down the street.
        Car By(float middle, float pace, float z, float way)
        {
            float since = t - middle;
            since -= Seconds * Round(since / Seconds);
            return new(way * pace * since, z, way, pace * since, 8);
        }
    }

    /// <summary>The guest first, who walks between the taxi and the puddle, then two on the other side.</summary>
    public static Walker[] People(double tick)
    {
        float t = (float)(tick / 60 % Seconds);
        return [By(11.6f, 1.12f, 0, 1), By(4.5f, 1.2f, -9.1f, 1), By(21.5f, 1.05f, -8.7f, -1)];

        Walker By(float middle, float pace, float z, float way)
        {
            float since = t - middle;
            since -= Seconds * Round(since / Seconds);
            return new(way * pace * since, z, way, pace * (since + Seconds));
        }
    }
}
