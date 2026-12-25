using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// A wall that something without bones can climb, thought of as a floor that bends upwards. What climbs it goes straight on in its own flat world, and
/// this turns the flat world up along the wall behind the fold.
/// </summary>
internal sealed class Slope
{
    /// <summary>The foot of the wall, the way into it over the floor, the way up along it, across it, and out of it.</summary>
    public required Vector3 Foot { get; init; }
    public required Vector3 In { get; init; }
    public required Vector3 Up { get; init; }
    public required Vector3 Across { get; init; }
    public required Vector3 Out { get; init; }
    /// <summary>How far up it can be climbed, in metres.</summary>
    public required float High { get; init; }
    /// <summary>By how much the floor bends, in radians.</summary>
    public float Bends { get; private init; }

    private static bool Ray(World world, Vector3 from, Vector3 way, float far, out Vector3 at) { bool met = world.Level.Rigid.CastRay(from, from + Scale(way, far), out var hit, new RigidFilter { Dynamic = false }); at = met ? hit.Point : default; return met; }

    /// <summary>The nearest wall around a place that is even enough to climb, or null.</summary>
    public static Slope? Near(World world, Vector3 feet, float far)
    {
        Slope? best = null; float near = far; feet = world.Level.Floor(feet, .6f, 2);
        for (int i = 0; i < 12; i++)
        {
            var (s, c) = SinCos(i * Math.Tau / 12); var way = new Vector3(s, 0, -c); if (!Ray(world, feet + new Vector3(0, .5f, 0), way, near, out var low)) continue;
            // Straight at the wall, not aslant.
            var side = new Vector3(-way.Z, 0, way.X); if (!Ray(world, feet + new Vector3(0, .5f, 0) + Scale(side, .4f), way, far + 1, out var right) || !Ray(world, feet + new Vector3(0, .5f, 0) - Scale(side, .4f), way, far + 1, out var left)) continue;
            var along = right - left; along.Y = 0; float wide = Length(along); if (wide is < .5f or > 1.6f) continue; along = Scale(along, 1 / wide); var into = new Vector3(along.Z, 0, -along.X); if (Dot(into, way) < 0) into = -into;
            var start = low - Scale(into, .9f); if (!Ray(world, start with { Y = feet.Y + 1.3f }, into, 2.6f, out var middle) || !Ray(world, start with { Y = feet.Y + 2.3f }, into, 3, out var high)) continue;
            var up = high - low; float long_ = Length(up); up = Scale(up, 1 / long_); if (up.Y < .75f) continue; var off = middle - (low + Scale(up, Dot(middle - low, up))); if (Length(off) > .28f) continue;
            float reach = Ray(world, start with { Y = feet.Y + 3 }, into, 3.4f, out var top) && Length(top - (low + Scale(up, Dot(top - low, up)))) < .32f ? 2.9f : 2.2f;
            // A roof over it would press it off.
            if (Ray(world, low - Scale(into, .7f), Vector3.UnitY, reach + .5f, out _)) continue; float lean = Dot(up, into); var foot = low + Scale(up, (feet.Y - low.Y) / up.Y); var across = Cross(into, Vector3.UnitY);
            near = Length((low - feet) with { Y = 0 }); best = new() { Foot = foot, In = into, Up = up, Across = across, Out = Scale(into, -up.Y) + new Vector3(0, lean, 0), High = reach, Bends = (float)Math.Round(Math.Atan2(up.Y, lean), 5) };
        }
        return best;
    }
    private static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    /// <summary>The place on the wall, so far up and so far across.</summary>
    public Vector3 At(float up, float across) => Foot + Scale(Up, up) + Scale(Across, across);
    /// <summary>The same place in the flat world.</summary>
    public Vector3 Flat(float up, float across) => Foot + Scale(In, up) + Scale(Across, across);
    /// <summary>How far the stone stands out from the even wall there, or null where there is none.</summary>
    public float? Stone(World world, float up, float across) { var at = At(up, across) + Scale(Out, .7f); return Ray(world, at, -Out, 1.4f, out var hit) ? .7f - Length(hit - at) : null; }

    /// <summary>Where a piece of the flat world goes, for the picture. Close to the foot it is only half turned.</summary>
    public Matrix4x4 Fold(Vector3 at) { float t = Math.Clamp((Vector3.Dot(at - Foot, In) + .28f) / .56f, 0, 1); return Turn(Foot, t * t * (3 - 2 * t)); }
    /// <summary>Turned about a point by a share of the bend.</summary>
    public Matrix4x4 Turn(Vector3 about, float share) => Matrix4x4.CreateTranslation(-about) * Matrix4x4.CreateFromAxisAngle(Across, Bends * share) * Matrix4x4.CreateTranslation(about);
}
