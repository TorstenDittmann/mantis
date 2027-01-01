using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The film as a function of the tick: where the camera is and which lamps are lit. The room runs from x = -6 to 6 and from
/// z = -5 to 8. The post that covers the headlamps stands between the car and the camera.
/// </summary>
internal static class Garage
{
    public const int Length = 1680, LampsOn = 110, HeadlampsOn = 250, HeadlampsOff = 1480;
    public const float Left = -6, Right = 6, Back = -5, Front = 8, Height = 3.5f;
    /// <summary>A square steel post.</summary>
    public static readonly Vector2 Post = new(.75f, 4.35f);
    public const float PostWidth = .2f;

    private const float Seconds = Length / 60f;

    // Second, eye, target and the vertical angle of view in radians.
    private static readonly (float At, Vector3 Eye, Vector3 Target, float View)[] Shots =
    [
        (0, new(3.9f, 1.25f, 6.6f), new(.2f, .62f, .5f), .62f),
        (4, new(3.5f, 1.1f, 6.7f), new(.15f, .6f, .7f), .6f),
        (8, new(1.75f, .92f, 6.8f), new(.05f, .6f, 1), .56f),
        (11, new(-.5f, .85f, 6.6f), new(0, .6f, 1), .55f),
        (14.5f, new(-3.6f, .95f, 4.3f), new(-.1f, .6f, .3f), .62f),
        (18, new(-4, 1, .4f), new(-.2f, .62f, .1f), .64f),
        (20.5f, new(-2.25f, 1.12f, 1.9f), new(-.55f, .74f, 1.15f), .5f),
        (22.5f, new(-1.42f, 1.02f, 1.95f), new(-.58f, .7f, 1.25f), .44f),
        (25.5f, new(1.4f, 1.9f, 5.6f), new(0, .6f, .8f), .62f),
        (28, new(3.9f, 1.25f, 6.6f), new(.2f, .62f, .5f), .62f)
    ];

    public static CameraPose Camera(double tick, Vector2 turn = default)
    {
        float t = (float)(tick / 60 % Seconds);
        int i = 1;
        while (i < Shots.Length - 1 && t > Shots[i].At) i++;
        var (a, b) = (Shots[i - 1], Shots[i]);
        // The film is a loop, so the first shot also follows the last.
        var (before, after) = (Shots[i > 1 ? i - 2 : Shots.Length - 2], Shots[i < Shots.Length - 1 ? i + 1 : 1]);
        float gapBefore = i > 1 ? a.At - before.At : Seconds - before.At, gapAfter = i < Shots.Length - 1 ? after.At - b.At : after.At;
        float wide = b.At - a.At, s = (t - a.At) / wide;
        Vector3 Curve(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            Vector3 into = (p2 - p0) / (gapBefore + wide) * wide, outOf = (p3 - p1) / (wide + gapAfter) * wide;
            float s2 = s * s, s3 = s2 * s;
            return (2 * s3 - 3 * s2 + 1) * p1 + (s3 - 2 * s2 + s) * into + (3 * s2 - 2 * s3) * p2 + (s3 - s2) * outOf;
        }
        Vector3 eye = Curve(before.Eye, a.Eye, b.Eye, after.Eye), target = Curve(before.Target, a.Target, b.Target, after.Target);
        float view = Curve(new(before.View), new(a.View), new(b.View), new(after.View)).X;
        if (turn != default)
        {
            var ray = target - eye;
            float far = ray.Length(), yaw = Atan2(ray.X, ray.Z) - turn.X, pitch = Math.Clamp(Asin(ray.Y / far) + turn.Y, -1.3f, 1.3f);
            target = eye + far * new Vector3(Sin(yaw) * Cos(pitch), Sin(pitch), Cos(yaw) * Cos(pitch));
        }
        return new(eye, target, view);
    }

    /// <summary>The lamps under the ceiling: a stutter, and then full light.</summary>
    public static float Lamps(double tick)
    {
        float t = (float)((tick % Length - LampsOn) / 60);
        // The end of the film fades into its start.
        if (t < 0) return 0;
        float end = Math.Clamp((Seconds - .6f - LampsOn / 60f - t) / .8f, 0, 1);
        float stutter = t < .09f ? .5f : t < .22f ? .06f : t < .3f ? .8f : t < .5f ? .12f : Math.Clamp(.75f + (t - .5f) * .6f, 0, 1);
        return stutter * end;
    }

    /// <summary>Filaments take a moment to glow and to cool.</summary>
    public static float Headlamps(double tick)
    {
        float t = (float)(tick % Length);
        if (t < HeadlampsOn) return 0;
        return t < HeadlampsOff ? 1 - Exp(-(t - HeadlampsOn) / 9) : Exp(-(t - HeadlampsOff) / 7);
    }

    /// <summary>The middle of a headlamp. Side is 1 or -1.</summary>
    public static Vector3 Headlamp(int side) => Coupe.Lamp with { X = side * Coupe.Lamp.X };

    /// <summary>Whether the post stands between the camera and the middle of a headlamp.</summary>
    public static bool Covered(CameraPose camera, int side)
    {
        Vector3 eye = camera.Eye, lamp = Headlamp(side);
        float from = Post.Y + PostWidth / 2, to = Post.Y - PostWidth / 2;
        if (eye.Z <= from) return false;
        float At(float z) => float.Lerp(eye.X, lamp.X, (eye.Z - z) / (eye.Z - lamp.Z)) - Post.X;
        return Abs(At(from)) < PostWidth / 2 || Abs(At(to)) < PostWidth / 2 || At(from) * At(to) < 0;
    }
}
