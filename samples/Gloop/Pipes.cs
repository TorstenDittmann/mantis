using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Plain arithmetic, which gives the same bits in the browser. System.Numerics may add in another order there.</summary>
internal static class Exact
{
    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static float LengthSquared(Vector3 v) => Dot(v, v);
    public static float Length(Vector3 v) => MathF.Sqrt(Dot(v, v));
    public static Vector3 Scale(Vector3 v, float by) => new(v.X * by, v.Y * by, v.Z * by);
}

/// <summary>
/// The whole way is one tube along a line in the plane Z = 0. Its radius changes, so the same line makes tanks, pipes and tight rings.
/// Only plain arithmetic is used, because the browser must build the same walls to the last bit.
/// </summary>
internal static class Pipes
{
    public readonly record struct Place(Vector3 At, Vector3 Along, float Radius, float Far);

    public const float Gap = .12f;
    public const int Sides = 24;

    // X, Y and radius of the middle line.
    private static readonly Vector3[] Line =
    [
        // The tank it wakes up in, and the first tight pipe.
        new(-1.95f, 0, .06f), new(-1.75f, 0, .8f), new(-1.2f, 0, 1.38f), new(-.4f, 0, 1.55f), new(2.4f, 0, 1.55f), new(3.3f, -.35f, 1.15f), new(4, -.95f, .55f), new(4.8f, -1.05f, .42f), new(5.9f, -1.05f, .3f), new(6.8f, -1.05f, .36f), new(7.8f, -1.02f, .5f),
        // The tank with the marbles. The way on is in its wall.
        new(8.7f, -.5f, 1.05f), new(9.8f, 0, 1.55f), new(12.8f, 0, 1.55f), new(13.9f, .1f, 1.1f), new(14.8f, .15f, .55f), new(15.8f, .15f, .4f),
        // Up a shaft with a ring in it.
        new(17.1f, .3f, .4f), new(17.9f, 1.1f, .4f), new(18, 2.2f, .4f), new(18, 3.2f, .31f), new(18, 4.2f, .4f), new(17.9f, 5.2f, .42f), new(17.1f, 6, .45f), new(16, 6.1f, .55f),
        // The tank with the press.
        new(15, 6.35f, 1.1f), new(14, 6.7f, 1.45f), new(9.4f, 6.7f, 1.45f), new(8.3f, 6.1f, 1), new(7.5f, 5.7f, .5f), new(6.4f, 5.7f, .4f), new(5.2f, 5.75f, .32f), new(4, 5.75f, .4f),
        new(2.9f, 5.95f, .42f), new(2.1f, 6.7f, .42f), new(1.9f, 7.8f, .42f), new(1.9f, 9.2f, .36f), new(2, 10.4f, .42f), new(2.7f, 11.2f, .46f), new(3.8f, 11.35f, .6f),
        // The tank with the wheel.
        new(4.9f, 11.7f, 1.25f), new(6.2f, 12, 1.6f), new(9.6f, 12, 1.6f), new(10.9f, 11.9f, 1.15f), new(11.9f, 11.75f, .62f),
        // The slide to the tap.
        new(13.2f, 11.6f, .56f), new(14.8f, 10.9f, .56f), new(16.4f, 10.7f, .56f), new(18, 10.1f, .56f), new(19.4f, 8.9f, .56f), new(20.8f, 8.4f, .56f), new(22.1f, 7.9f, .52f), new(22.7f, 6.9f, .42f), new(22.75f, 6.1f, .33f), new(22.75f, 5.5f, .3f)
    ];

    public static readonly Place[] Places = Walk();
    public static float End => Places[^1].Far;
    public static Vector3 Tap => Places[^1].At;
    public static readonly Vector3 Plate = new(22.75f, 3.4f, 0);

    /// <summary>Cosine and sine around the tube, from the direction to the left of the way toward the viewer.</summary>
    public static readonly Vector2[] Ring = Turn();

    private static Vector2[] Turn()
    {
        var ring = new Vector2[Sides + 1];
        var at = new Vector2(1, 0);
        for (int i = 0; i < Sides; i++)
        {
            ring[i] = at;
            // The cosine and sine of 15 degrees.
            at = new(at.X * .9659258f - at.Y * .25881905f, at.X * .25881905f + at.Y * .9659258f);
            float size = MathF.Sqrt(at.X * at.X + at.Y * at.Y);
            at = new(at.X / size, at.Y / size);
        }
        ring[Sides] = ring[0];
        return ring;
    }

    private static Vector3 Spline(float t)
    {
        int i = Math.Min((int)t, Line.Length - 2);
        float u = t - i;
        Vector3 b = Line[i], c = Line[i + 1], a = i > 0 ? Line[i - 1] : Scale(b, 2) - c, d = i + 2 < Line.Length ? Line[i + 2] : Scale(c, 2) - b;
        return Scale(Scale(b, 2) + Scale(c - a, u) + Scale(Scale(a, 2) - Scale(b, 5) + Scale(c, 4) - d, u * u) + Scale(Scale(b, 3) - a - Scale(c, 3) + d, u * u * u), .5f);
    }

    private static Place[] Walk()
    {
        var points = new List<Vector3> { Line[0] };
        float left = Gap;
        var last = Line[0];
        for (int i = 1; i <= (Line.Length - 1) * 64; i++)
        {
            var p = Spline(i / 64f);
            float step = MathF.Sqrt((p.X - last.X) * (p.X - last.X) + (p.Y - last.Y) * (p.Y - last.Y));
            if (step >= left)
            {
                points.Add(p);
                left = Gap;
            }
            else left -= step;
            last = p;
        }
        var places = new Place[points.Count];
        float far = 0;
        for (int i = 0; i < places.Length; i++)
        {
            Vector3 at = points[i] with { Z = 0 }, before = points[Math.Max(0, i - 1)] with { Z = 0 }, after = points[Math.Min(places.Length - 1, i + 1)] with { Z = 0 };
            if (i > 0) far += Exact.Length(at - before);
            places[i] = new(at, Scale(after - before, 1 / Exact.Length(after - before)), points[i].Z, far);
        }
        // Wide rings turn slower than the line, or they would cut through each other where a tank narrows.
        var turned = new Vector3[places.Length];
        for (int i = 0; i < places.Length; i++)
        {
            int reach = (int)(places[i].Radius * 9);
            for (int j = Math.Max(0, i - reach); j <= Math.Min(places.Length - 1, i + reach); j++) turned[i] += places[j].Along;
            turned[i] = Scale(turned[i], 1 / Exact.Length(turned[i]));
        }
        for (int i = 0; i < places.Length; i++) places[i] = places[i] with { Along = turned[i] };
        return places;
    }

    /// <summary>The nearest place on the way, near an older one, so that floors above do not count.</summary>
    public static int Nearest(Vector3 p, int from, int reach)
    {
        int best = from;
        float least = float.MaxValue;
        for (int i = Math.Max(0, from - reach); i <= Math.Min(Places.Length - 1, from + reach); i++)
            if (LengthSquared(Places[i].At - p) is var far && far < least) (least, best) = (far, i);
        return best;
    }

    public static Vector3 Wall(in Place place, int side, float more = 0)
    {
        var out1 = new Vector3(-place.Along.Y, place.Along.X, 0);
        return place.At + Scale(Scale(out1, Ring[side].X) + new Vector3(0, 0, Ring[side].Y), place.Radius + more);
    }

    /// <summary>The inside of the tube, closed at the start and open at the tap.</summary>
    public static TriangleMesh Collider()
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int i = 0; i < Places.Length; i++)
        {
            for (int s = 0; s < Sides; s++) vertices.Add(Wall(Places[i], s));
            if (i == 0) continue;
            int row = i * Sides;
            for (int s = 0; s < Sides; s++)
            {
                int a = row - Sides + s, b = row - Sides + (s + 1) % Sides, c = row + s, d = row + (s + 1) % Sides;
                indices.AddRange([a, c, b, b, c, d]);
            }
        }
        vertices.Add(Places[0].At);
        for (int s = 0; s < Sides; s++) indices.AddRange([vertices.Count - 1, s, (s + 1) % Sides]);
        return new(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(vertices), System.Runtime.InteropServices.CollectionsMarshal.AsSpan(indices));
    }
}
