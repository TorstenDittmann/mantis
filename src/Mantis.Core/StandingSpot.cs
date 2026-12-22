using System.Numerics;

namespace Mantis.Core;

public static partial class Physics3D
{
    /// <summary>
    /// Find the nearest place where a character of the given size can stand, such as beside a fallen body. The
    /// box must fit, rest on ground from <paramref name="up"/> above the point to <paramref name="down"/> below
    /// it, and be reachable from the point in a straight line, so a place behind a wall does not count.
    /// Platform bounds are read as they are. Terrain has to be flat enough to walk on. Returns the position of the feet.
    /// </summary>
    public static bool FindStanding(Vector3 near, Vector3 halfSize, float radius, float up, float down,
        ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, out Vector3 feet,
        Terrain? terrain = null)
    {
        if (!Finite(near)) throw new ArgumentException("Expected a finite point.", nameof(near));
        if (!Finite(halfSize) || !(halfSize.X > 0 && halfSize.Y > 0 && halfSize.Z > 0)) throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (!(radius >= 0 && float.IsFinite(radius))) throw new ArgumentOutOfRangeException(nameof(radius));
        if (!(up >= 0 && float.IsFinite(up))) throw new ArgumentOutOfRangeException(nameof(up));
        if (!(down >= 0 && float.IsFinite(down))) throw new ArgumentOutOfRangeException(nameof(down));
        // Rings of sixteen directions, in constants so that every runtime tries the same places.
        ReadOnlySpan<Vector2> directions =
        [
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(.7071068f, .7071068f), new(-.7071068f, -.7071068f), new(.7071068f, -.7071068f), new(-.7071068f, .7071068f),
            new(.9238795f, .3826834f), new(-.9238795f, -.3826834f), new(.9238795f, -.3826834f), new(-.9238795f, .3826834f),
            new(.3826834f, .9238795f), new(-.3826834f, -.9238795f), new(.3826834f, -.9238795f), new(-.3826834f, .9238795f)
        ];
        float spacing = .5f * MathF.Min(halfSize.X, halfSize.Z);
        int rings = (int)MathF.Min(64, radius / spacing);
        for (int ring = 0; ring <= rings; ring++)
            for (int i = 0; i < (ring == 0 ? 1 : directions.Length); i++)
            {
                var at = directions[i] * (ring * spacing);
                if (Stands(near, near.X + at.X, near.Z + at.Y, halfSize, up, down, solids, platforms, ramps, terrain, out feet)) return true;
            }
        feet = default;
        return false;
    }

    private static bool Stands(Vector3 near, float x, float z, Vector3 half, float up, float down, ReadOnlySpan<PhysicsBox> solids,
        ReadOnlySpan<MovingBox> platforms, ReadOnlySpan<WalkRamp> ramps, Terrain? terrain, out Vector3 feet)
    {
        feet = new(x, near.Y, z);
        if (!FindGround(feet, up, down, solids, platforms, ramps, out var ground, terrain)) return false;
        // The box rests on the highest surface under it, such as the next stair.
        float height = ground.Height, high = near.Y + up;
        foreach (ref readonly var solid in solids) Raise(solid, ref height);
        foreach (ref readonly var platform in platforms) Raise(platform.Bounds, ref height);
        // Much lower ground under the middle means that the body would perch on an edge.
        if (height - ground.Height > .4f * half.Y) return false;
        feet.Y = height;
        if (terrain is not null && terrain.FindSurface(x, z, out float surface, out var normal))
        {
            // Ground above the feet buries the spot, and the feet slide off a steep one.
            if (surface > height || surface == height && normal.X * normal.X + normal.Z * normal.Z > (double)terrain.MaxSlope * terrain.MaxSlope * normal.Y * normal.Y)
                return false;
        }
        Vector3 min = new(x - half.X, height, z - half.Z), max = new(x + half.X, height + 2 * half.Y, z + half.Z);
        if (!CharacterMotor.Free(min, max, solids, platforms, 0)) return false;
        return Open(near, feet with { Y = height + .2f * half.Y }, solids, platforms, terrain) ||
            Open(near, feet with { Y = height + half.Y }, solids, platforms, terrain);

        void Raise(in PhysicsBox box, ref float height)
        {
            float top = box.Max.Y;
            if (top > height && top <= high && box.Min.X < x + half.X && box.Max.X > x - half.X &&
                box.Min.Z < z + half.Z && box.Max.Z > z - half.Z) height = top;
        }
    }

    private static bool Open(Vector3 from, Vector3 to, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<MovingBox> platforms, Terrain? terrain)
    {
        foreach (ref readonly var solid in solids)
            if (Sweep(from, to - from, solid.Min, solid.Max, out _)) return false;
        foreach (ref readonly var platform in platforms)
            if (Sweep(from, to - from, platform.Bounds.Min, platform.Bounds.Max, out _)) return false;
        // The middle of a body can lie a little below the ground. That hides nothing from it.
        if (terrain is null || !terrain.FindSurface(from.X, from.Z, out float surface, out _)) return true;
        var start = new Vector3(from.X, MathF.Max(from.Y, surface + .02f), from.Z);
        return !terrain.Cast(start, to - start, out _, out _);
    }
}
