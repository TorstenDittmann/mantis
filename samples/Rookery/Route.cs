using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace Rookery;

/// <summary>
/// The profiling route, one camera per frame: a walk down a street, a look round the square, a flight
/// over the roofs and a high view of the whole town. Each shot is its own section of the report.
/// </summary>
public static class Route
{
    public sealed record Shot(string Name, int Start, int Length, string What);

    public static readonly Shot[] Shots =
    [
        new("street", 0, 600, "Walk at eye height down a street of terraces toward the square"),
        new("square", 600, 300, "Turn on the spot in the market square, from the stalls to the church"),
        new("rooftops", 900, 300, "Fly 24 m up over the roofs, looking ahead and down"),
        new("overview", 1200, 300, "Hold a high view across the whole town from outside its corner"),
    ];

    public static int Length => Shots[^1].Start + Shots[^1].Length;

    public static Shot ShotAt(float frame) => Shots.Last(s => frame >= s.Start);

    /// <summary>The camera at a moment of the route. A fraction lies between two frames, for displays faster than 60 Hz.</summary>
    public static CameraPose Camera(float frame, float half)
    {
        frame = Math.Clamp(frame, 0, Length - 1);
        var shot = ShotAt(frame);
        float t = Ease(Math.Min(1, (frame - shot.Start) / (shot.Length - 1)));
        float fov = 65 * PI / 180;
        switch (shot.Name)
        {
            case "street":
            {
                // The street two lines west of the square, from the north edge of town to the square's latitude.
                float x = -2 * Town.Pitch + .8f * Sin(frame * .013f), z = half - 12 - (half + 2) * t;
                return new(new(x, 1.7f, z), new(x * .98f, 1.5f, z - 25), fov);
            }
            case "square":
            {
                float yaw = float.Lerp(.25f * PI, 1.2f * PI, t);
                var eye = new Vector3(-20, 1.7f, 20);
                return new(eye, eye + new Vector3(Sin(yaw), .08f, -Cos(yaw)) * 10, fov);
            }
            case "rooftops":
            {
                var eye = Vector3.Lerp(new(-half + 20, 24, half - 40), new(.2f * half, 24, -.25f * half), t);
                return new(eye, eye + new Vector3(.75f, -.35f, -.55f) * 30, fov);
            }
            default:
            {
                var eye = Vector3.Lerp(new(-1.15f * half, .5f * half, 1.05f * half), new(-.95f * half, .55f * half, 1.2f * half), t);
                return new(eye, new(0, 0, -.1f * half), 60 * PI / 180);
            }
        }
    }

    static float Ease(float t) => t * t * (3 - 2 * t);
}
