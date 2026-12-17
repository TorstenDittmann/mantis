using System.Numerics;

namespace Mantis.Core;

public readonly record struct VoxelCell(int X, int Y, int Z)
{
    public VoxelChunk Chunk => VoxelChunk.FromCell(X, Y, Z);
}

/// <summary>Coordinates of a 16³ chunk, in chunks. Cell storage is X-fastest, then Y, then Z.</summary>
public readonly record struct VoxelChunk(int X, int Y, int Z)
{
    public const int Size = 16;
    public const int Volume = Size * Size * Size;

    // Arithmetic shifts round toward negative infinity, unlike integer division.
    public static VoxelChunk FromCell(int x, int y, int z) => new(x >> 4, y >> 4, z >> 4);

    /// <summary>Offset within the chunk containing the given integer cell.</summary>
    public static int Index(int x, int y, int z) => (x & 15) | ((y & 15) << 4) | ((z & 15) << 8);

    public VoxelChunk Offset(int axis, int step) => axis switch
    {
        0 => this with { X = checked(X + step) },
        1 => this with { Y = checked(Y + step) },
        2 => this with { Z = checked(Z + step) },
        _ => throw new ArgumentOutOfRangeException(nameof(axis))
    };

    internal void Validate()
    {
        const int min = int.MinValue / Size, max = int.MaxValue / Size;
        if (X is < min or > max || Y is < min or > max || Z is < min or > max)
            throw new ArgumentOutOfRangeException(nameof(VoxelChunk), "Chunk exceeds the integer cell coordinate range.");
    }
}

/// <summary>
/// Single-owner editable grid. Zero is air. An absent chunk reads as air until it is loaded.
/// Mutate on the simulation thread, including when publishing a completed streaming window.
/// </summary>
public sealed partial class VoxelWorld
{
    private readonly Dictionary<VoxelChunk, byte[]> _chunks = [];

    /// <summary>A positive edit capacity keeps that many changed cells across chunk eviction.</summary>
    public VoxelWorld(float cellSize = 1, int capacity = 256, int editCapacity = 0)
    {
        if (!float.IsFinite(cellSize) || cellSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegative(editCapacity);
        CellSize = cellSize;
        Capacity = capacity;
        EditCapacity = editCapacity;
        if (editCapacity > 0) _edits = [];
    }

    public float CellSize { get; }
    public int Capacity { get; }
    public int Count => _chunks.Count;
    public IEnumerable<VoxelChunk> Chunks => _chunks.Keys;

    /// <summary>
    /// Invalidates the changed chunk and any loaded face neighbor whose exposed faces changed.
    /// Listeners should mark caches dirty, never mutate the world from a handler.
    /// </summary>
    public event Action<VoxelChunk>? Changed;

    public bool Contains(VoxelChunk chunk) => _chunks.ContainsKey(chunk);

    /// <summary>Borrow storage until the next mutation. An empty span denotes an unloaded chunk.</summary>
    public ReadOnlySpan<byte> Cells(VoxelChunk chunk) => _chunks.GetValueOrDefault(chunk);

    public byte Get(int x, int y, int z) => _chunks.TryGetValue(VoxelChunk.FromCell(x, y, z), out var cells)
        ? cells[VoxelChunk.Index(x, y, z)] : (byte)0;

    public VoxelCell CellAt(Vector3 position)
    {
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        var p = position / CellSize;
        return new(checked((int)MathF.Floor(p.X)), checked((int)MathF.Floor(p.Y)), checked((int)MathF.Floor(p.Z)));
    }

    /// <summary>Persistent worlds require a loaded base chunk. Otherwise a solid creates a chunk if needed.</summary>
    public bool Set(int x, int y, int z, byte material)
    {
        var chunk = VoxelChunk.FromCell(x, y, z);
        if (!_chunks.TryGetValue(chunk, out var cells))
        {
            if (_edits != null)
                throw new InvalidOperationException("Load the base chunk before editing a persistent voxel world.");
            if (material == 0) return false;
            CheckCapacity();
            _chunks.Add(chunk, cells = new byte[VoxelChunk.Volume]);
        }
        int offset = VoxelChunk.Index(x, y, z);
        byte previous = cells[offset];
        if (previous == material) return false;
        if (_edits != null) RecordEdit(chunk, offset, previous, material);
        cells[offset] = material;
        Changed?.Invoke(chunk);
        if (Changed is not null && (previous == 0 || material == 0))
        {
            for (int axis = 0, stride = 1; axis < 3; axis++, stride *= VoxelChunk.Size)
            {
                int side = ((offset / stride) & 15) switch { 0 => -1, 15 => 1, _ => 0 };
                if (side == 0) continue;
                var neighbor = chunk.Offset(axis, side);
                if (_chunks.TryGetValue(neighbor, out var other) && other[offset - side * 15 * stride] != 0)
                    Changed?.Invoke(neighbor);
            }
        }
        return true;
    }

    /// <summary>Copy a complete base chunk and apply any saved changes. Empty chunks remain resident.</summary>
    public bool Load(VoxelChunk chunk, ReadOnlySpan<byte> cells)
    {
        chunk.Validate();
        if (cells.Length != VoxelChunk.Volume)
            throw new ArgumentException("Expected exactly one chunk of cell data.", nameof(cells));
        if (_edits == null && Cells(chunk).SequenceEqual(cells)) return false;
        var next = cells.ToArray();
        ApplyEdits(chunk, next);
        return Publish(chunk, next);
    }

    // Only called with validated, private buffers owned by this world or staged by VoxelStream.
    internal bool Publish(VoxelChunk chunk, byte[] next)
    {
        var old = Cells(chunk);
        if (old.SequenceEqual(next)) return false;
        if (old.IsEmpty) CheckCapacity();
        _chunks[chunk] = next;
        Invalidate(chunk, old, next);
        return true;
    }

    public bool Unload(VoxelChunk chunk)
    {
        if (!_chunks.Remove(chunk, out var old)) return false;
        Invalidate(chunk, old, []);
        return true;
    }

    private void CheckCapacity()
    {
        if (Count >= Capacity)
            throw new InvalidOperationException("Voxel capacity reached. Unload a chunk before adding another.");
    }

    private void Invalidate(VoxelChunk chunk, ReadOnlySpan<byte> old, ReadOnlySpan<byte> next)
    {
        if (Changed is null) return;
        Changed(chunk);
        for (int axis = 0, stride = 1; axis < 3; axis++, stride *= VoxelChunk.Size)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var neighbor = chunk.Offset(axis, side);
                if (!_chunks.TryGetValue(neighbor, out var other)) continue;
                // Only the 16x16 shared plane can affect this neighbor.
                int start = side > 0 ? 15 * stride : 0;
                for (int i = 0; i < 256; i++)
                {
                    int index = start + (i / stride) * stride * 16 + i % stride;
                    if (other[index - side * 15 * stride] == 0) continue;
                    if ((!old.IsEmpty && old[index] != 0) == (!next.IsEmpty && next[index] != 0)) continue;
                    Changed?.Invoke(neighbor);
                    break;
                }
            }
        }
    }
}
