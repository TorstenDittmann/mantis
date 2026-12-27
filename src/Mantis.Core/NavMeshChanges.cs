using System.Numerics;

namespace Mantis.Core;

// Where the mesh changed lately, so that a path that a change cannot affect stays in use.
public sealed partial class NavMesh
{
    private const int MaxChanges = 256, MaxChangedTiles = 32;
    private readonly List<(int Version, Rect Area)> _changes = [];
    private int _forgotten; // Changes up to this version are no longer in the list.
    private ulong _content;

    /// <summary>
    /// A hash of everything that shapes the mesh and its links, whatever order it was built in. Two meshes for the same
    /// body with the same hash give the same paths.
    /// </summary>
    internal ulong Content
    {
        get
        {
            Refresh();
            ulong sum = _content;
            foreach (var leap in _placed.Values)
            {
                var hash = new Fnv();
                hash.Add((ulong)leap.Link.Kind);
                Add(ref hash, leap.Link.From);
                Add(ref hash, leap.Link.To);
                hash.Add(leap.Link.Cost);
                sum += Mix(hash.Value);
            }
            return sum;
        }
    }

    private static ulong Hash((int X, int Z) key, Tile tile, List<PhysicsBox> obstacles, Patch? patch)
    {
        int spots = tile.Spots?.Count ?? 0;
        if (tile.Solids.Count + tile.Ramps.Count + obstacles.Count + spots == 0 && patch is null) return 0;
        ulong sum = 0;
        foreach (var solid in tile.Solids) sum += Of(solid);
        foreach (var solid in obstacles) sum += Of(solid);
        foreach (var ramp in tile.Ramps)
        {
            var one = new Fnv();
            foreach (float value in (ReadOnlySpan<float>)[ramp.Min.X, ramp.Min.Y, ramp.Max.X, ramp.Max.Y, ramp.BaseHeight, ramp.Gradient.X, ramp.Gradient.Y]) one.Add(value);
            sum += Mix(one.Value);
        }
        var hash = new Fnv();
        hash.Add((uint)key.X);
        hash.Add((uint)key.Z);
        hash.Add(sum);
        patch?.AddTo(ref hash);
        for (int i = 0; i < spots; i++)
        {
            var spot = tile.Spots![i];
            hash.Add((uint)spot.X);
            hash.Add((uint)spot.Z);
            foreach (float value in (ReadOnlySpan<float>)[spot.Y, spot.Gx, spot.Gz]) hash.Add(value);
        }
        return Mix(hash.Value);

        static ulong Of(PhysicsBox solid)
        {
            var one = new Fnv();
            Add(ref one, solid.Center);
            Add(ref one, solid.HalfSize);
            return Mix(one.Value);
        }
    }

    private static void Add(ref Fnv hash, Vector3 v)
    {
        hash.Add(v.X);
        hash.Add(v.Y);
        hash.Add(v.Z);
    }

    // Spread the bits, so that sums of hashes do not cancel out.
    private static ulong Mix(ulong h)
    {
        h = (h ^ h >> 30) * 0xBF58476D1CE4E5B9;
        h = (h ^ h >> 27) * 0x94D049BB133111EB;
        return h ^ h >> 31;
    }

    private void Remember(IReadOnlyCollection<(int X, int Z)> tiles, float pad)
    {
        if (tiles.Count <= MaxChangedTiles)
        {
            foreach (var (x, z) in tiles)
                Remember(new Rect(x * TileSize, z * TileSize, (x + 1) * TileSize, (z + 1) * TileSize).Pad(pad));
            return;
        }

        // Keep distant changes separate without growing the history for large edits. Split the
        // enclosing grid into at most 4 by 4 bins and record only the occupied extent of each.
        int x0 = int.MaxValue, x1 = int.MinValue, z0 = int.MaxValue, z1 = int.MinValue;
        foreach (var (x, z) in tiles)
        {
            x0 = Math.Min(x0, x);
            x1 = Math.Max(x1, x);
            z0 = Math.Min(z0, z);
            z1 = Math.Max(z1, z);
        }
        Span<Rect?> bins = stackalloc Rect?[16];
        bins.Clear();
        foreach (var (x, z) in tiles)
        {
            int col = (int)(4 * ((long)x - x0) / ((long)x1 - x0 + 1));
            int row = (int)(4 * ((long)z - z0) / ((long)z1 - z0 + 1));
            ref var bin = ref bins[4 * row + col];
            var area = new Rect(x * TileSize, z * TileSize, (x + 1) * TileSize, (z + 1) * TileSize);
            bin = bin is not { } a ? area : new Rect(MathF.Min(a.X0, area.X0), MathF.Min(a.Z0, area.Z0),
                MathF.Max(a.X1, area.X1), MathF.Max(a.Z1, area.Z1));
        }
        foreach (var bin in bins)
            if (bin is { } bounds) Remember(bounds.Pad(pad));
    }

    private void Remember(Rect area)
    {
        if (_changes.Count == MaxChanges)
        {
            _forgotten = _changes[MaxChanges / 2 - 1].Version;
            _changes.RemoveRange(0, MaxChanges / 2);
        }
        _changes.Add((_version, area));
    }

    /// <summary>Add the areas that changed after a version, latest first. False if the mesh no longer knows them all.</summary>
    internal bool ChangesSince(int version, List<Rect> areas)
    {
        Refresh();
        for (int i = _changes.Count - 1; i >= 0 && _changes[i].Version > version; i--) areas.Add(_changes[i].Area);
        return version >= _forgotten;
    }

    /// <summary>
    /// Whether the rest of a complete path is still open and still the shortest after changes in some areas. That is certain
    /// if even the straight way to each area and on to the goal is longer. Next is the point that the agent walks to.
    /// </summary>
    internal static bool StillShortest(NavPath path, int next, Vector3 position, List<Rect> changes)
    {
        if (!path.Complete) return false;
        var goal = path.Points[^1];
        double left = next < path.Points.Count ? Flat2(position, path.Points[next]) : Flat2(position, goal);
        for (int i = next; i + 1 < path.Points.Count; i++) left += path.LeapAt(i)?.Cost ?? Flat2(path.Points[i], path.Points[i + 1]);
        foreach (var area in changes)
            if (Away(area, position) + Away(area, goal) <= left + .01) return false;
        return true;

        static double Flat2(Vector3 a, Vector3 b) => Distance(a.X, a.Z, b.X, b.Z);
        static double Away(Rect area, Vector3 p) =>
            Distance(p.X, p.Z, Math.Clamp(p.X, area.X0, area.X1), Math.Clamp(p.Z, area.Z0, area.Z1));
    }
}
