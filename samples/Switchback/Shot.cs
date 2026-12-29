using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Track;

namespace MantisProject;

/// <summary>A camera with its own way up, for a car that drives upside down.</summary>
internal readonly record struct Shot(Vector3 Eye, Vector3 Target, Vector3 Up, float Field)
{
    private const float Distance = 6.1f, Height = 1.9f, Reach = 7;

    public static Shot Behind(Vector3 car, Vector3 ahead, Vector3 up, float extra) =>
        new(car - ahead * (Distance + extra) + up * Height, car + ahead * Reach + up * .9f, up, .95f);

    /// <summary>One tick behind the car. It turns a little later than the car, and falls back while the car speeds up.</summary>
    public static Shot Follow(Shot from, Vector3 car, Vector3 ahead, Vector3 up, float speed, bool boosting, bool lost)
    {
        var look = Unit(from.Target - from.Eye);
        var lean = Unit(from.Up + (up - from.Up) * .11f);
        var way = Unit(look + (Unit(ahead - lean * .12f) - look) * .13f);
        float field = from.Field + (.9f + .005f * MathF.Min(52, speed) + (boosting ? .10f : 0) - from.Field) * .06f;
        // Watch a fall from where it began.
        if (lost) return new(from.Eye + (car + new Vector3(0, 4, 0) - way * 9 - from.Eye) * .03f, from.Target + (car - from.Target) * .12f, lean, field);
        var back = Unit(way - lean * Dot(way, lean));
        var ideal = car - back * (Distance + .02f * speed) + lean * Height;
        return new(ideal, car + back * Reach + lean * .9f, lean, field);
    }

    public static Shot Lerp(Shot a, Shot b, float t) => new(Vector3.Lerp(a.Eye, b.Eye, t), Vector3.Lerp(a.Target, b.Target, t),
        Unit(Vector3.Lerp(a.Up, b.Up, t)), float.Lerp(a.Field, b.Field, t));

    /// <summary>The same view as an engine camera, which measures its roll from the world's up.</summary>
    public CameraPose Pose
    {
        get
        {
            var ahead = Vector3.Normalize(Target - Eye);
            var right = Vector3.Cross(ahead, Vector3.UnitY);
            right = right.LengthSquared() > 1e-6f ? Vector3.Normalize(right) : Vector3.UnitX;
            var above = Vector3.Cross(right, ahead);
            return new(Eye, Target, Field, MathF.Atan2(Vector3.Dot(Up, right), Vector3.Dot(Up, above)));
        }
    }
}
