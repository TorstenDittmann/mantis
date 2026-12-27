using System.Buffers.Binary;
using System.Numerics;

namespace Mantis.Core;

public sealed partial class Terrain
{
    private readonly record struct Edit(float Source, float Height);
    private Dictionary<(int X, int Z), Edit> _edits = [];
    /// <summary>Counts edits and restores, also those outside the resident tiles.</summary>
    internal long Revision { get; private set; }

    public int EditCapacity { get; }
    /// <summary>Samples that differ from the height function, including those of evicted tiles.</summary>
    public int EditCount => _edits.Count;

    /// <summary>Set one lattice sample. The tile does not have to be resident. Returns false if nothing changed.</summary>
    public bool Set(int x, int z, float height) => Write([(x, z, height)]) != 0;

    /// <summary>
    /// Set many lattice samples as one edit, for example a crater of the game's own shape. It is much faster than one
    /// call each, because navigation, plants and drawing hear of it once. The last one counts where a sample appears
    /// twice. A height that is not allowed changes nothing at all. Returns the number of changed samples.
    /// </summary>
    public int Set(ReadOnlySpan<(int X, int Z, float Height)> samples)
    {
        var changes = new List<(int X, int Z, float Height)>(samples.Length);
        var places = new Dictionary<(int, int), int>(samples.Length);
        foreach (var sample in samples)
            if (places.TryAdd((sample.X, sample.Z), changes.Count)) changes.Add(sample);
            else changes[places[(sample.X, sample.Z)]] = sample;
        return Write(changes);
    }

    /// <summary>
    /// Raise or lower a round patch. The change is the full amount at the center and fades smoothly to nothing at
    /// the radius. Returns the number of changed samples.
    /// </summary>
    public int Deform(Vector2 center, float radius, float amount)
    {
        if (!float.IsFinite(amount)) throw new ArgumentOutOfRangeException(nameof(amount));
        return Brush(center, center, radius, (_, d, height) =>
        {
            double fade = 1 - d * d / ((double)radius * radius);
            return height + amount * fade * fade;
        });
    }

    /// <summary>
    /// Level a strip between two points, such as a road or, with equal points, a building site. The ground follows
    /// the straight line between their heights up to the inner distance from it and blends back into the terrain
    /// at the outer one. Returns the number of changed samples.
    /// </summary>
    public int Grade(Vector3 from, Vector3 to, float inner, float outer)
    {
        if (!float.IsFinite(from.Y) || !float.IsFinite(to.Y)) throw new ArgumentException("Expected finite points.");
        if (!(inner >= 0) || !(outer > inner)) throw new ArgumentException("Expected an outer distance beyond the inner one.", nameof(outer));
        return Brush(new(from.X, from.Z), new(to.X, to.Z), outer, (t, d, height) =>
        {
            double blend = Math.Clamp((outer - d) / ((double)outer - inner), 0, 1);
            blend = blend * blend * (3 - 2 * blend);
            return height + blend * (from.Y + t * ((double)to.Y - from.Y) - height);
        });
    }

    // Visit the samples within a distance of a segment. The function gets the position along it from 0 to 1, the
    // distance in world units and the current height.
    private int Brush(Vector2 from, Vector2 to, float radius, Func<double, double, double, double> height)
    {
        if (!float.IsFinite((to - from).LengthSquared())) throw new ArgumentException("Expected finite points.");
        if (!(radius > 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        var (u0, v0) = Lattice(Math.Min(from.X, to.X) - (double)radius, Math.Min(from.Y, to.Y) - (double)radius);
        var (u1, v1) = Lattice(Math.Max(from.X, to.X) + (double)radius, Math.Max(from.Y, to.Y) + (double)radius);
        double sx = (double)to.X - from.X, sz = (double)to.Y - from.Y, length = sx * sx + sz * sz;
        var changes = new List<(int, int, float)>();
        for (int z = (int)Math.Ceiling(v0); z <= v1; z++)
        {
            double row = (double)z * CellSize;
            var (left, right) = TerrainPath.RowBounds(from, to, radius, row, row);
            // Round outwards. The distance test below decides which samples to keep.
            int x0 = (int)Math.Max(Math.Ceiling(u0), Math.Floor(left / CellSize));
            int x1 = (int)Math.Min(Math.Floor(u1), Math.Ceiling(right / CellSize));
            for (int x = x0; x <= x1; x++)
            {
                double dx = (double)x * CellSize - from.X, dz = row - from.Y;
                double t = length == 0 ? 0 : Math.Clamp((dx * sx + dz * sz) / length, 0, 1);
                dx -= t * sx;
                dz -= t * sz;
                double d = Math.Sqrt(dx * dx + dz * dz);
                if (d < radius) changes.Add((x, z, (float)height(t, d, Sample(x, z))));
            }
        }
        return Write(changes);
    }

    // Validate everything first, so a rejected edit changes nothing.
    private int Write(List<(int X, int Z, float Height)> changes)
    {
        if (Loose is not null) throw new InvalidOperationException("Dig and pour through the LooseGround. Its surface takes no edits.");
        var next = new List<((int, int) Key, Edit Edit)>();
        int count = EditCount, x0 = int.MaxValue, z0 = int.MaxValue, x1 = int.MinValue, z1 = int.MinValue;
        foreach (var (x, z, height) in changes)
        {
            if (!InRange(x, z)) throw new ArgumentOutOfRangeException(nameof(x), "The sample lies outside the terrain extent.");
            if (!(MathF.Abs(height) <= MaxHeight)) throw new ArgumentOutOfRangeException(nameof(height), "Expected a height within MaxHeight.");
            bool edited = _edits.TryGetValue((x, z), out var old);
            float source = edited ? old.Source : Source(x, z);
            if (height == (edited ? old.Height : source)) continue;
            next.Add(((x, z), new(source, height)));
            count += (height != source ? 1 : 0) - (edited ? 1 : 0);
            (x0, z0, x1, z1) = (Math.Min(x0, x), Math.Min(z0, z), Math.Max(x1, x), Math.Max(z1, z));
        }
        if (next.Count == 0) return 0;
        if (count > EditCapacity) throw new InvalidOperationException("Terrain edit capacity reached.");
        foreach (var (key, edit) in next)
            if (edit.Height == edit.Source) _edits.Remove(key);
            else _edits[key] = edit;

        Revision++;

        // Up to four tiles store a sample, because each keeps a border.
        var touched = new HashSet<Data>();
        foreach (var ((x, z), edit) in next)
            for (int tz = (z - 2) >> 5; tz <= (z + 1) >> 5; tz++)
                for (int tx = (x - 2) >> 5; tx <= (x + 1) >> 5; tx++)
                {
                    if (!_tiles.TryGetValue(new(tx, tz), out var data)) continue;
                    data.Heights[(z - tz * TerrainTile.Size + 1) * Stride + x - tx * TerrainTile.Size + 1] = edit.Height;
                    touched.Add(data);
                }
        foreach (var data in touched) data.Measure();
        Notify(new(x0 - 1, z0 - 1, x1 + 1, z1 + 1, Edit: true));
        return next.Count;
    }

    // MTR1, count, then X, Z, source height and new height per sample.
    private const int HeaderBytes = 8, EntryBytes = 16;

    /// <summary>All edits of resident and evicted tiles in a fixed little-endian order.</summary>
    public byte[] CaptureEdits()
    {
        var result = new byte[HeaderBytes + EditCount * EntryBytes];
        "MTR1"u8.CopyTo(result);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(4), EditCount);
        var entry = result.AsSpan(HeaderBytes);
        foreach (var (key, edit) in _edits.OrderBy(e => (e.Key.Z, e.Key.X)))
        {
            BinaryPrimitives.WriteInt32LittleEndian(entry, key.X);
            BinaryPrimitives.WriteInt32LittleEndian(entry[4..], key.Z);
            BinaryPrimitives.WriteSingleLittleEndian(entry[8..], edit.Source);
            BinaryPrimitives.WriteSingleLittleEndian(entry[12..], edit.Height);
            entry = entry[EntryBytes..];
        }
        return result;
    }

    /// <summary>
    /// Replace all edits and refresh the resident tiles. A save from another seed or cell size throws
    /// <see cref="InvalidDataException"/>, because its source heights differ, and changes nothing.
    /// </summary>
    public void RestoreEdits(ReadOnlySpan<byte> data)
    {
        if (Loose is not null) throw new InvalidOperationException("Restore the LooseGround instead of its surface.");
        if (data.Length < HeaderBytes || !data.StartsWith("MTR1"u8)) throw new InvalidDataException("Expected an MTR1 terrain edit snapshot.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (count < 0 || count > EditCapacity || data.Length != HeaderBytes + (long)count * EntryBytes)
            throw new InvalidDataException("Invalid terrain edit count, size or capacity.");
        var next = new Dictionary<(int X, int Z), Edit>(count);
        for (var entry = data[HeaderBytes..]; !entry.IsEmpty; entry = entry[EntryBytes..])
        {
            int x = BinaryPrimitives.ReadInt32LittleEndian(entry), z = BinaryPrimitives.ReadInt32LittleEndian(entry[4..]);
            var edit = new Edit(BinaryPrimitives.ReadSingleLittleEndian(entry[8..]), BinaryPrimitives.ReadSingleLittleEndian(entry[12..]));
            if (!InRange(x, z) || !(MathF.Abs(edit.Height) <= MaxHeight) || edit.Height == edit.Source || !next.TryAdd((x, z), edit))
                throw new InvalidDataException("Expected distinct changed terrain samples.");
            if (Source(x, z) != edit.Source) throw new InvalidDataException($"The terrain source differs at sample ({x}, {z}).");
        }
        var old = _edits;
        _edits = next;
        Revision++;
        var tiles = new HashSet<TerrainTile>();
        foreach (var (x, z) in old.Keys.Concat(next.Keys))
        {
            if (old.TryGetValue((x, z), out var a) && next.TryGetValue((x, z), out var b) && a == b) continue;
            for (int tz = (z - 2) >> 5; tz <= (z + 1) >> 5; tz++)
                for (int tx = (x - 2) >> 5; tx <= (x + 1) >> 5; tx++)
                    if (_tiles.ContainsKey(new(tx, tz))) tiles.Add(new(tx, tz));
        }
        foreach (var tile in tiles.OrderBy(t => (t.Z, t.X)))
        {
            Fill(tile, _tiles[tile]);
            Notify(AreaOf(tile));
        }
    }
}
