using System.Buffers.Binary;

namespace Mantis.Core;

public sealed partial class VoxelWorld
{
    // Keep only the first source value and the latest change. Sorted offsets follow X-fastest order.
    private readonly record struct Edit(byte Source, byte Material);
    private Dictionary<VoxelChunk, SortedDictionary<int, Edit>>? _edits;
    public int EditCapacity { get; }
    public int EditCount { get; private set; }

    private void RecordEdit(VoxelChunk chunk, int offset, byte previous, byte material)
    {
        if (_edits!.TryGetValue(chunk, out var changes) && changes.TryGetValue(offset, out var old))
        {
            if (old.Source == material)
            {
                changes.Remove(offset);
                if (changes.Count == 0) _edits.Remove(chunk);
                EditCount--;
            }
            else changes[offset] = old with { Material = material };
            return;
        }
        if (EditCount >= EditCapacity)
            throw new InvalidOperationException("Voxel edit capacity reached. Revert a change before editing a new cell.");
        if (changes == null) _edits.Add(chunk, changes = []);
        changes.Add(offset, new(previous, material));
        EditCount++;
    }

    internal void ApplyEdits(VoxelChunk chunk, byte[] cells)
    {
        if (_edits != null && _edits.TryGetValue(chunk, out var changes))
            Apply(chunk, cells, changes);
    }

    private static void Apply(VoxelChunk chunk, byte[] cells, SortedDictionary<int, Edit> changes)
    {
        foreach (var (offset, edit) in changes)
        {
            if (cells[offset] != edit.Source)
                throw new InvalidDataException($"Voxel source changed at chunk {chunk}, offset {offset}.");
            cells[offset] = edit.Material;
        }
    }

    // MVX1, count, then signed global X/Y/Z, source byte and replacement byte per cell.
    private const int HeaderBytes = 8, EntryBytes = 14;

    /// <summary>Snapshot all resident and evicted changes in deterministic little-endian order.</summary>
    public byte[] CaptureEdits()
    {
        if (_edits == null) throw new InvalidOperationException("Specify a positive editCapacity to track voxel edits.");
        var result = new byte[checked(HeaderBytes + EditCount * EntryBytes)];
        "MVX1"u8.CopyTo(result);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(4), EditCount);
        var entry = result.AsSpan(HeaderBytes);
        foreach (var (key, changes) in _edits.OrderBy(p => (p.Key.Z, p.Key.Y, p.Key.X)))
            foreach (var (offset, edit) in changes)
            {
                BinaryPrimitives.WriteInt32LittleEndian(entry, key.X * 16 + (offset & 15));
                BinaryPrimitives.WriteInt32LittleEndian(entry[4..], key.Y * 16 + ((offset >> 4) & 15));
                BinaryPrimitives.WriteInt32LittleEndian(entry[8..], key.Z * 16 + (offset >> 8));
                entry[12] = edit.Source;
                entry[13] = edit.Material;
                entry = entry[EntryBytes..];
            }
        return result;
    }

    /// <summary>
    /// Replace all edits. Refresh affected residents immediately and check nonresident source cells on load.
    /// The caller owns the snapshot. No chunk is loaded or evicted.
    /// </summary>
    public void RestoreEdits(ReadOnlySpan<byte> data)
    {
        if (_edits == null) throw new InvalidOperationException("Specify a positive editCapacity to track voxel edits.");
        if (data.Length < HeaderBytes || !data.StartsWith("MVX1"u8))
            throw new InvalidDataException("Expected an MVX1 voxel edit snapshot.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (count < 0 || count > EditCapacity || data.Length != HeaderBytes + (long)count * EntryBytes)
            throw new InvalidDataException("Invalid voxel edit count, size or capacity.");
        var next = new Dictionary<VoxelChunk, SortedDictionary<int, Edit>>();
        for (var entry = data[HeaderBytes..]; !entry.IsEmpty; entry = entry[EntryBytes..])
        {
            int x = BinaryPrimitives.ReadInt32LittleEndian(entry);
            int y = BinaryPrimitives.ReadInt32LittleEndian(entry[4..]);
            int z = BinaryPrimitives.ReadInt32LittleEndian(entry[8..]);
            var chunk = VoxelChunk.FromCell(x, y, z);
            if (!next.TryGetValue(chunk, out var changes)) next.Add(chunk, changes = []);
            if (entry[12] == entry[13] || !changes.TryAdd(VoxelChunk.Index(x, y, z), new(entry[12], entry[13])))
                throw new InvalidDataException("Expected distinct changed voxel cells.");
        }

        // Recover the original base from the old changes without asking the source to reload.
        // Stage all affected chunks first so a mismatch leaves the current world untouched.
        var replacements = new Dictionary<VoxelChunk, byte[]>();
        foreach (var (chunk, cells) in _chunks)
        {
            var old = _edits.GetValueOrDefault(chunk);
            var updates = next.GetValueOrDefault(chunk);
            if (old == null && updates == null) continue;
            var copy = cells.ToArray();
            if (old != null)
                foreach (var (offset, edit) in old) copy[offset] = edit.Source;
            if (updates != null) Apply(chunk, copy, updates);
            replacements.Add(chunk, copy);
        }
        _edits = next;
        EditCount = count;
        foreach (var (chunk, cells) in replacements) Publish(chunk, cells);
    }
}
