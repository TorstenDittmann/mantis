using System.Numerics;

namespace Mantis.Core;

public readonly record struct VoxelHit(
    VoxelCell Cell, byte Material, float Distance, Vector3 Position, Vector3 Normal);

public sealed partial class VoxelWorld
{
    /// <summary>
    /// Append occupied horizontal runs overlapping a closed world-space box. Include the entire
    /// swept volume (and any margin for contact resolution) when gathering solids for Physics3D.
    /// </summary>
    public void Query(PhysicsBox bounds, List<PhysicsBox> solids)
    {
        ArgumentNullException.ThrowIfNull(solids);
        if (!Physics3D.Finite(bounds.Min) || !Physics3D.Finite(bounds.Max) ||
            Vector3.Min(bounds.HalfSize, Vector3.Zero) != Vector3.Zero)
            throw new ArgumentOutOfRangeException(nameof(bounds));

        // Include a cell that ends exactly on the low face, e.g. the floor under a resting actor.
        var min = bounds.Min / CellSize;
        var max = bounds.Max / CellSize;
        var lo = new VoxelCell(Low(min.X), Low(min.Y), Low(min.Z));
        var hi = new VoxelCell(High(max.X), High(max.Y), High(max.Z));
        var a = lo.Chunk;
        var b = hi.Chunk;
        double volume = (double)(b.X - a.X + 1) * (b.Y - a.Y + 1) * (b.Z - a.Z + 1);
        if (volume <= Math.Max(64, Count))
        {
            for (int z = a.Z; z <= b.Z; z++)
                for (int y = a.Y; y <= b.Y; y++)
                    for (int x = a.X; x <= b.X; x++)
                        AppendRuns(new(x, y, z), lo, hi, solids);
        }
        else
            QuerySparse(lo, hi, solids);

        static int Low(float value) => int.CreateSaturating(Math.Ceiling((double)value) - 1);
        static int High(float value) => int.CreateSaturating(MathF.Floor(value));
    }

    private void QuerySparse(VoxelCell lo, VoxelCell hi, List<PhysicsBox> solids)
    {
        // Bound sparse searches by resident count, retaining the same contact order
        // regardless of which chunks arrived first.
        var a = lo.Chunk;
        var b = hi.Chunk;
        var candidates = _chunks.Keys.Where(k => k.X >= a.X && k.X <= b.X &&
            k.Y >= a.Y && k.Y <= b.Y && k.Z >= a.Z && k.Z <= b.Z);
        foreach (var chunk in candidates.OrderBy(k => k.Z).ThenBy(k => k.Y).ThenBy(k => k.X))
            AppendRuns(chunk, lo, hi, solids);
    }

    private void AppendRuns(VoxelChunk chunk, VoxelCell lo, VoxelCell hi, List<PhysicsBox> solids)
    {
        if (!_chunks.TryGetValue(chunk, out var cells)) return;
        int ox = chunk.X * VoxelChunk.Size, oy = chunk.Y * VoxelChunk.Size, oz = chunk.Z * VoxelChunk.Size;
        int x0 = Math.Max(lo.X, ox) - ox, x1 = Math.Min(hi.X, ox + 15) - ox;
        int y0 = Math.Max(lo.Y, oy) - oy, y1 = Math.Min(hi.Y, oy + 15) - oy;
        int z0 = Math.Max(lo.Z, oz) - oz, z1 = Math.Min(hi.Z, oz + 15) - oz;
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
            {
                int row = VoxelChunk.Index(0, y, z);
                for (int x = x0; x <= x1; x++)
                {
                    if (cells[row + x] == 0) continue;
                    int start = x;
                    while (x < x1 && cells[row + x + 1] != 0) x++;
                    var low = new Vector3(ox + start, oy + y, oz + z);
                    solids.Add(PhysicsBox.FromBounds(low * CellSize,
                        (low + new Vector3(x - start + 1, 1, 1)) * CellSize));
                }
            }
    }

    /// <summary>
    /// Trace the first solid cell through an inclusive distance in world units.
    /// At a grid plane, start in the cell entered by the ray. A hit at the origin has zero normal.
    /// </summary>
    public bool Raycast(Vector3 origin, Vector3 direction, float distance, out VoxelHit hit)
    {
        if (!Physics3D.Finite(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        if (!Physics3D.Finite(direction) || direction == Vector3.Zero)
            throw new ArgumentOutOfRangeException(nameof(direction));
        if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
        hit = default;
        if (Count == 0) return false;

        // Grid traversal in cell units. Use double precision for plane crossings, and normalize
        // independently of the magnitude of the original direction.
        double length = Math.Sqrt((double)direction.X * direction.X + (double)direction.Y * direction.Y +
            (double)direction.Z * direction.Z);
        double limit = (double)distance / CellSize;
        var p = origin / CellSize;
        Span<double> d = [direction.X / length, direction.Y / length, direction.Z / length];
        bool found = false;
        // Only chunks around the segment can hold a hit. Look them up when they are fewer than the resident
        // ones, and otherwise filter the resident ones, so a ray many kilometres long stays bounded.
        Span<int> from = stackalloc int[3], to = stackalloc int[3];
        double span = 1;
        for (int axis = 0; axis < 3; axis++)
        {
            double a = p[axis], b = a + d[axis] * limit;
            from[axis] = int.CreateSaturating(Math.Floor(Math.Min(a, b) / VoxelChunk.Size) - 1);
            to[axis] = int.CreateSaturating(Math.Floor(Math.Max(a, b) / VoxelChunk.Size) + 1);
            span *= (double)to[axis] - from[axis] + 1;
        }
        if (span < _chunks.Count && Math.Max(to[0], Math.Max(to[1], to[2])) < int.MaxValue)
        {
            for (int z = from[2]; z <= to[2]; z++)
                for (int y = from[1]; y <= to[1]; y++)
                    for (int x = from[0]; x <= to[0]; x++)
                        if (_chunks.TryGetValue(new(x, y, z), out var cells)) Trace(new(x, y, z), cells, d, ref hit);
        }
        else
            foreach (var (chunk, cells) in _chunks)
                if (chunk.X >= from[0] && chunk.X <= to[0] && chunk.Y >= from[1] && chunk.Y <= to[1]
                    && chunk.Z >= from[2] && chunk.Z <= to[2]) Trace(chunk, cells, d, ref hit);
        return found;

        // Chunks cover disjoint parts of the ray, so the order they are tried in does not matter.
        void Trace(VoxelChunk chunk, byte[] cells, ReadOnlySpan<double> d, ref VoxelHit hit)
        {
            Span<int> cell = stackalloc int[3];
            Span<double> next = stackalloc double[3];
            // Clip against the chunk first, with no per-cell dictionary lookups in the inner loop.
            var start = new Vector3(chunk.X, chunk.Y, chunk.Z) * VoxelChunk.Size;
            double enter = 0, exit = double.PositiveInfinity;
            int face = -1;
            for (int axis = 0; axis < 3; axis++)
            {
                double low = start[axis] - (double)p[axis], high = low + VoxelChunk.Size;
                if (d[axis] == 0)
                {
                    if (low > 0 || high <= 0) exit = -1;
                    continue;
                }
                double near = (d[axis] > 0 ? low : high) / d[axis];
                if (near > enter)
                {
                    enter = near;
                    face = axis;
                }
                exit = Math.Min(exit, (d[axis] > 0 ? high : low) / d[axis]);
            }
            if (enter > limit || enter >= exit) return;

            for (int axis = 0; axis < 3; axis++)
            {
                double pos = p[axis] - start[axis] + enter * d[axis];
                int first = d[axis] < 0 ? (int)Math.Ceiling(pos) - 1 : (int)Math.Floor(pos);
                cell[axis] = Math.Clamp(first, 0, 15);
            }
            while (enter <= limit)
            {
                byte material = cells[VoxelChunk.Index(cell[0], cell[1], cell[2])];
                if (material != 0)
                {
                    var voxel = new VoxelCell(chunk.X * 16 + cell[0], chunk.Y * 16 + cell[1], chunk.Z * 16 + cell[2]);
                    Vector3 normal = default;
                    if (face >= 0) normal[face] = -Math.Sign(d[face]);
                    float travel = (float)(enter * CellSize);
                    var unit = new Vector3((float)d[0], (float)d[1], (float)d[2]);
                    hit = new(voxel, material, travel, origin + unit * travel, normal);
                    limit = enter;
                    found = true;
                    break;
                }
                for (int axis = 0; axis < 3; axis++)
                {
                    int plane = cell[axis] + (d[axis] > 0 ? 1 : 0);
                    next[axis] = d[axis] == 0 ? double.PositiveInfinity :
                        (start[axis] - (double)p[axis] + plane) / d[axis];
                }
                enter = Math.Min(next[0], Math.Min(next[1], next[2]));
                if (enter >= exit) break;
                // Step all tied axes at a corner. Never hit a voxel touched only at an edge.
                for (int axis = 2; axis >= 0; axis--)
                {
                    if (next[axis] != enter) continue;
                    cell[axis] += Math.Sign(d[axis]);
                    face = axis;
                }
            }
        }
    }
}
