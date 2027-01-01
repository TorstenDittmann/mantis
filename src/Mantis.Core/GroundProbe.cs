using System.Numerics;

namespace Mantis.Core;

/// <summary>A walkable surface under a point. Velocity is that of the platform carrying it.</summary>
public readonly record struct GroundHit(float Height, Vector3 Normal, Vector3 Velocity = default);

public static partial class Physics3D
{
    /// <summary>
    /// Find the highest walkable surface at a point's XZ position, from <paramref name="up"/> above the point to
    /// <paramref name="down"/> below it. Boxes count by their top faces, and terrain counts at any slope. Platform bounds are read as they are,
    /// so pass the positions of the moment you ask about.
    /// </summary>
    public static bool FindGround(Vector3 point, float up, float down, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, out GroundHit hit, Terrain? terrain = null)
    {
        if (!Finite(point)) throw new ArgumentException("Expected a finite point.", nameof(point));
        if (!(up >= 0 && float.IsFinite(up))) throw new ArgumentOutOfRangeException(nameof(up));
        if (!(down >= 0 && float.IsFinite(down))) throw new ArgumentOutOfRangeException(nameof(down));
        float low = point.Y - down, high = point.Y + up;
        var best = new GroundHit(float.NegativeInfinity, Vector3.UnitY);
        foreach (ref readonly var box in solids)
            if (Top(box, point, low, high) && box.Max.Y > best.Height) best = new(box.Max.Y, Vector3.UnitY);
        foreach (ref readonly var platform in platforms)
            if (Top(platform.Bounds, point, low, high) && platform.Bounds.Max.Y > best.Height)
                best = new(platform.Bounds.Max.Y, Vector3.UnitY, platform.Velocity);
        foreach (ref readonly var ramp in ramps)
        {
            float height = ramp.Contains(point) ? ramp.Height(point) : float.NegativeInfinity;
            if (height >= low && height <= high && height > best.Height) best = new(height, ramp.Normal);
        }
        if (terrain is not null && terrain.FindSurface(point.X, point.Z, out float surface, out var normal) &&
            surface >= low && surface <= high && surface > best.Height) best = new(surface, normal);
        // A finite point minus a finite distance can still overflow to negative infinity.
        bool found = best.Height > float.NegativeInfinity;
        hit = found ? best : default;
        return found;
    }

    private static bool Top(in PhysicsBox box, Vector3 p, float low, float high)
    {
        var min = box.Min;
        var max = box.Max;
        return p.X >= min.X && p.X <= max.X && p.Z >= min.Z && p.Z <= max.Z && max.Y >= low && max.Y <= high;
    }
}
