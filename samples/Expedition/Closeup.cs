using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// A camera as a place on a ring around her head. Moving on the ring never passes through her, and every camera of the
/// game can be written as one, so the scene can start from the player's camera and hand it back from wherever it is.
/// </summary>
internal readonly record struct Ring(float Angle, float Radius, float Height, Vector3 Aim, float FieldOfView)
{
    public static float Mod(float a, float b) => a - b * Floor(a / b);
    public static float Wrap(float a) => a - Tau * Floor((a + PI) / Tau);

    public static Ring From(CameraPose pose, Vector3 head)
    {
        var d = pose.Eye - head;
        // Aim at the point of the view line that is as far away as she is.
        var aim = pose.Eye + Vector3.Normalize(pose.Target - pose.Eye) * d.Length();
        return new(Atan2(d.X, d.Z), new Vector2(d.X, d.Z).Length(), d.Y, aim - head, pose.FieldOfView);
    }

    public CameraPose At(Vector3 head) => new(head + new Vector3(Sin(Angle) * Radius, Height, Cos(Angle) * Radius), head + Aim, FieldOfView);

    public static Ring Lerp(Ring a, Ring b, float t) => new(a.Angle + Wrap(b.Angle - a.Angle) * t, float.Lerp(a.Radius, b.Radius, t), float.Lerp(a.Height, b.Height, t),
        Vector3.Lerp(a.Aim, b.Aim, t), a.FieldOfView * Pow(b.FieldOfView / a.FieldOfView, t));
}

/// <summary>
/// The sunrise on the summit: one shot without a cut that leaves the player's camera, comes round to her face, and returns
/// over the sea of clouds. The player may end it in any tick.
/// </summary>
internal static class Closeup
{
    public const int Length = 720;
    /// <summary>Ticks to hand the camera and her pose back when the player takes over.</summary>
    public const int Return = 54;
    /// <summary>She looks into the sun, which stands at +X and a little behind the cliff.</summary>
    public const float Facing = PI / 2 + .22f;

    public static readonly Timeline Scene = new(Length, new TimelineCue[]
    {
        new(1, "face", "breath"), new(130, "face", "dazzled"), new(286, "face", "wonder"), new(404, "face", "smile"), new(640, "face", "rest"),
        new(60, "gaze", "far"), new(236, "gaze", "low"), new(282, "gaze", "sun"), new(372, "gaze", "clouds"), new(470, "gaze", "camera"), new(548, "gaze", "far"),
    }.OrderBy(cue => cue.Tick));

    // Angles are around her, from the way she faces, positive to her left.
    private static Ring Shot(float angle, float radius, float height, Vector3 aim, float lens) => new(angle, radius, height, aim, lens);

    private static readonly TimelineCurve<Ring> Move = new((a, b, t) => Ring.Lerp(a, b, t) with { Angle = float.Lerp(a.Angle, b.Angle, t) },
        new TimelineKey<Ring>(0, Shot(-2.3f, 3.3f, .35f, new(0, -.25f, 0), .85f)),
        new TimelineKey<Ring>(150, Shot(-1.25f, 2.7f, .02f, new(0, -.18f, 0), .62f)),
        new TimelineKey<Ring>(300, Shot(-.60f, 1.12f, -.01f, new(0, -.045f, 0), .36f)),
        new TimelineKey<Ring>(500, Shot(-.43f, .98f, .015f, new(0, -.035f, 0), .33f)),
        new TimelineKey<Ring>(Length, Shot(-2.5f, 3.3f, .40f, new(0, -.10f, 0), .85f)));

    /// <summary>How much of the camera the scene holds.</summary>
    private static readonly TimelineCurve<float> Hold = TimelineCurve.Of(new TimelineKey<float>(0, 0), new TimelineKey<float>(130, 1), new TimelineKey<float>(Length - 150, 1), new TimelineKey<float>(Length, 0));

    /// <summary>How far the background goes out of focus.</summary>
    public static readonly TimelineCurve<float> Focus = TimelineCurve.Of(new TimelineKey<float>(140, 0), new TimelineKey<float>(290, 1), new TimelineKey<float>(530, 1), new TimelineKey<float>(640, 0));

    public static Ring At(double tick, float heading, Ring live)
    {
        var shot = Move.At(tick);
        // The heading grows to her right, and angles around her grow to her left.
        float facing = PI - heading;
        var (sin, cos) = SinCos(facing);
        shot = shot with { Angle = facing + shot.Angle, Aim = new(shot.Aim.X * cos + shot.Aim.Z * sin, shot.Aim.Y, shot.Aim.Z * cos - shot.Aim.X * sin) };
        return Ring.Lerp(live, shot, Hold.At(tick));
    }
}
