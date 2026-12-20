using System.Numerics;

namespace Mantis.Rendering;

public sealed partial class VoxelGeometry : IOccluder
{
    /// <summary>
    /// True only if a rectangle of exposed opaque voxel faces covers every line of sight from
    /// a perspective eye to a world-space box. Query the exact grid used to render the walls.
    /// </summary>
    public bool Occludes(Scene scene, Vector3 eye, Vector3 min, Vector3 max)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(scene);
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(eye)) || !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(min)) ||
            !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(max)) || !Vector3.LessThanOrEqualAll(min, max))
            throw new ArgumentException("Expected a finite camera and ordered world bounds.");
        // Voxel faces all sample the atlas origin. Transparent walls cannot prove occlusion.
        if (_world.Count == 0 || scene.Texture.Pixels is not [_, _, _, 255, ..]) return false;
        var matrix = scene.ViewProjection;
        if (matrix.M14 == 0 && matrix.M24 == 0 && matrix.M34 == 0) return false;
        float size = _world.CellSize;
        var origin = Vector4.Transform(eye, matrix);
        // Parallel projections and mismatched eye positions have no usable perspective apex.
        if (!(origin.Z < 0 && MathF.Abs(origin.W) <= size * 1e-5f &&
            MathF.Abs(origin.X) <= size * 1e-5f && MathF.Abs(origin.Y) <= size * 1e-5f)) return false;

        eye /= size;
        min /= size;
        max /= size;
        var magnitude = Vector3.Max(Vector3.Abs(eye), Vector3.Max(Vector3.Abs(min), Vector3.Abs(max)));
        float pad = .0001f + 2e-6f * MathF.Max(magnitude.X, MathF.Max(magnitude.Y, magnitude.Z));
        if (!(pad < .05f)) return false; // Insufficient precision at very large grid coordinates.
        var gap = Vector3.Max(min - eye, eye - max);
        int first = gap.X >= gap.Y && gap.X >= gap.Z ? 0 : gap.Y >= gap.Z ? 1 : 2;
        var nearPlane = new Vector3(matrix.M13, matrix.M23, matrix.M33);
        // Bound work per group on long sightlines. Failure to prove coverage means draw.
        int budget = 256;
        for (int n = 0; n < 3; n++)
        {
            int axis = (first + n) % 3, u = (axis + 1) % 3, v = (axis + 2) % 3;
            float near = gap[axis];
            if (near <= pad) continue;
            int side = min[axis] > eye[axis] ? 1 : -1;
            float far = side > 0 ? max[axis] - eye[axis] : eye[axis] - min[axis];
            int plane = side > 0 ? (int)MathF.Floor(eye[axis]) + 1 : (int)MathF.Ceiling(eye[axis]) - 1;
            for (int step = 0; step < 32; step++, plane += side)
            {
                float depth = (plane - eye[axis]) * side;
                if (depth >= near - pad) break;
                if (depth <= pad) continue;
                float nearRatio = (depth + pad) / (near - pad), farRatio = (depth - pad) / (far + pad);
                var (u0, u1) = Project(eye[u], min[u], max[u], nearRatio, farRatio, pad);
                var (v0, v1) = Project(eye[v], min[v], max[v], nearRatio, farRatio, pad);

                // Minimum clip Z across this face rectangle. A near-clipped wall may be invisible.
                float low = plane * nearPlane[axis] +
                    (nearPlane[u] >= 0 ? u0 : u1 + 1) * nearPlane[u] +
                    (nearPlane[v] >= 0 ? v0 : v1 + 1) * nearPlane[v];
                if (!(low * size + matrix.M43 > pad * size)) continue;
                long area = (long)(u1 - u0 + 1) * (v1 - v0 + 1);
                if (area > budget) break;
                int cell = side > 0 ? plane : plane - 1;
                if (Covered(axis, cell, side, u0, u1, v0, v1, ref budget)) return true;
            }
        }
        return false;
    }

    // The extremes of each projected coordinate occur on the near or far side of the box.
    // Round outward. Even a one-cell hole anywhere in this rectangle prevents rejection.
    private static (int Low, int High) Project(float eye, float min, float max, float near, float far, float pad)
    {
        float a = min - eye, b = max - eye;
        return ((int)MathF.Floor(eye + MathF.Min(a * near, a * far) - pad),
            (int)MathF.Floor(eye + MathF.Max(b * near, b * far) + pad));
    }

    private bool Covered(int axis, int cell, int side, int u0, int u1, int v0, int v1, ref int budget)
    {
        for (int v = v0; v <= v1; v++)
            for (int u = u0; u <= u1; u++)
            {
                budget--;
                byte id = Material(axis, cell, u, v);
                // The mesher omits faces next to another solid, even a transparent one.
                if (id == 0 || _color(id).W != 1 || Material(axis, cell - side, u, v) != 0) return false;
            }
        return true;
    }

    private byte Material(int axis, int cell, int u, int v) => axis switch
    {
        0 => _world.Get(cell, u, v),
        1 => _world.Get(v, cell, u),
        _ => _world.Get(u, v, cell)
    };
}
