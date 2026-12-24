using System.Buffers.Binary;
using System.Numerics;

namespace Mantis.Core;

/// <summary>What a brush did to the ground. Volumes are in cubic world units.</summary>
public sealed class GroundEdit
{
    private readonly Dictionary<byte, float> _removed = [];

    internal GroundEdit(PhysicsBox bounds) => Bounds = bounds;

    /// <summary>Samples that changed.</summary>
    public int Samples { get; internal set; }
    /// <summary>A box around every place whose surface may have changed, for <see cref="NavMesh.Update(PhysicsBox)"/>.</summary>
    public PhysicsBox Bounds { get; }
    /// <summary>How much solid ground is gone.</summary>
    public float Removed { get; private set; }
    /// <summary>How much solid ground is new.</summary>
    public float Added { get; private set; }
    /// <summary>The materials that were removed, in ascending order.</summary>
    public IEnumerable<byte> Materials => _removed.Keys.Order();
    /// <summary>How much of one material was removed.</summary>
    public float Of(byte material) => _removed.GetValueOrDefault(material);

    internal void Count(float volume, byte material)
    {
        if (volume >= 0)
        {
            Added += volume;
            return;
        }
        Removed -= volume;
        _removed[material] = _removed.GetValueOrDefault(material) - volume;
    }
}

public sealed partial class SculptedGround
{
    // Beyond this many cells from a brush its distance no longer matters to the surface or its normals.
    private const int Reach = 3;
    private const int Volume = Size * Size * Size;

    // One entry per sample of a chunk: the distance, the material and a bit that marks an edit.
    private sealed class Edits
    {
        public readonly int[] Samples = new int[Volume];
        public int Count;
    }

    private const int Marked = 1 << 24;
    private Dictionary<GroundChunk, Edits> _edits = [];

    /// <summary>Counts edits and restores, also those outside the resident chunks.</summary>
    internal long Revision { get; private set; }

    /// <summary>Most chunks that can hold edits.</summary>
    public int EditCapacity { get; }
    /// <summary>Chunks that hold edits, resident or not.</summary>
    public int EditedChunks => _edits.Count;
    /// <summary>Samples that differ from the generated ground, including those of evicted chunks.</summary>
    public int EditCount => _edits.Values.Sum(e => e.Count);

    private static int Pack(short distance, byte material) => (ushort)distance | material << 16 | Marked;
    private static int Slot(int x, int y, int z) => (((z & 15) << 4) + (y & 15) << 4) + (x & 15);

    private (short, byte)? Edited(int x, int y, int z) =>
        _edits.Count != 0 && _edits.TryGetValue(GroundChunk.FromSample(x, y, z), out var edits) && edits.Samples[Slot(x, y, z)] is not 0 and var packed
            ? ((short)packed, (byte)(packed >> 16)) : null;

    // Whether any sample of a chunk's arrays may be edited, including the ones that belong to its neighbors.
    private bool HasEdits(GroundChunk chunk)
    {
        if (_edits.Count == 0) return false;
        for (int i = 0; i < 27; i++)
            if (_edits.ContainsKey(new(chunk.X + i % 3 - 1, chunk.Y + i / 3 % 3 - 1, chunk.Z + i / 9 - 1))) return true;
        return false;
    }

    /// <summary>
    /// Take a brush out of the ground. The blend width rounds the rim of the hole. The chunks do not have to be resident.
    /// The brush needs an end, and it may not be larger than 128 cells.
    /// </summary>
    /// <param name="brush">What to remove, in world space.</param>
    /// <param name="blend">Width over which the hole flows into the surface.</param>
    /// <param name="yields">Which materials give way, or null for all. The others stay as they are.</param>
    public GroundEdit Dig(Sculpture brush, float blend = 0, Predicate<byte>? yields = null)
    {
        CheckBlend(blend);
        return Apply(brush, blend, (old, at) =>
        {
            if (yields != null && !yields(old.Material)) return old;
            float a = old.Distance, b = -at.Distance / CellSize * Steps;
            return (Round(MathF.Max(a, b) + Swell(MathF.Abs(a - b), blend / CellSize * Steps)), old.Material);
        });
    }

    /// <summary>Add a brush to the ground with the materials of the brush. The blend width fills the corner where both meet.</summary>
    public GroundEdit Fill(Sculpture brush, float blend = 0)
    {
        CheckBlend(blend);
        return Apply(brush, blend, (old, at) =>
        {
            float a = old.Distance, b = at.Distance / CellSize * Steps;
            // Air takes the new material before the surface gets there, so a second fill beside it does not mix them up.
            return (Round(MathF.Min(a, b) - Swell(MathF.Abs(a - b), blend / CellSize * Steps), -1), a >= 0 || b < a ? at.Material : old.Material);
        });
    }

    /// <summary>Change the material of the solid ground within a brush.</summary>
    public GroundEdit Paint(Sculpture brush) =>
        Apply(brush, 0, (old, at) => (old.Distance, old.Distance < 0 && at.Distance < 0 ? at.Material : old.Material));

    /// <summary>
    /// Even out bumps and thin edges within a brush. An amount of 1 takes the full average of the neighboring samples, and
    /// calls add up.
    /// </summary>
    public GroundEdit Smooth(Sculpture brush, float amount = 1)
    {
        if (!(amount is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(amount));
        return Apply(brush, 0, null, (x, y, z, at, old) =>
        {
            if (at.Distance >= 0) return old;
            int sum = 0;
            for (int i = 0; i < 6; i++)
            {
                int d = (i & 1) * 2 - 1;
                sum += Sample(x + (i < 2 ? d : 0), y + (i is 2 or 3 ? d : 0), z + (i > 3 ? d : 0)).Distance;
            }
            // Fade out toward the rim, so the brush leaves no step.
            float weight = amount * MathF.Min(1, -at.Distance / (2 * CellSize));
            return (Round(old.Distance + (sum / 6f - old.Distance) * weight), old.Material);
        });
    }

    private static void CheckBlend(float blend)
    {
        if (!(blend >= 0) || !float.IsFinite(blend)) throw new ArgumentOutOfRangeException(nameof(blend));
    }

    private static float Swell(float difference, float blend)
    {
        if (!(difference < blend)) return 0;
        float h = (blend - difference) / blend;
        return h * h * blend * .25f;
    }

    // A sample is never exactly on the surface. A fill takes it and a dig frees it, so filling a hole again leaves no slit.
    private static short Round(float steps, short zero = 1)
    {
        if (float.IsNaN(steps)) throw new ArgumentException("The brush returned a distance that is not a number.");
        int whole = (int)MathF.Floor(Math.Clamp(steps, -Most, Most) + .5f);
        return (short)(whole == 0 ? zero : whole);
    }

    private GroundEdit Apply(Sculpture brush, float blend, Func<(short Distance, byte Material), SculpturePoint, (short, byte)>? change,
        Func<int, int, int, SculpturePoint, (short Distance, byte Material), (short, byte)>? local = null)
    {
        ArgumentNullException.ThrowIfNull(brush);
        if (!brush.Finite) throw new ArgumentException("A brush needs an end. Keep it within another shape.", nameof(brush));
        float room = Reach * CellSize + blend;
        var grow = new Vector3(room);
        Vector3 min = brush.Bounds.Min - grow, max = brush.Bounds.Max + grow;
        int x0 = Low(min.X), y0 = Low(min.Y), z0 = Low(min.Z), x1 = High(max.X), y1 = High(max.Y), z1 = High(max.Z);
        var result = new GroundEdit(PhysicsBox.FromBounds(min, Vector3.Max(min, max)));
        if (x1 < x0 || y1 < y0 || z1 < z0) return result;
        float widest = (128 + 2 * Reach) * CellSize + 2 * blend;
        if (max.X - min.X > widest || max.Y - min.Y > widest || max.Z - min.Z > widest) throw new ArgumentException("The brush is larger than 128 cells.", nameof(brush));
        CheckRange(GroundChunk.FromSample(x0, y0, z0));
        CheckRange(GroundChunk.FromSample(x1, y1, z1));

        // Work out everything first, so a brush that is not allowed changes nothing.
        var changes = new List<(int X, int Y, int Z, int Packed)>();
        float cell = CellSize * CellSize * CellSize;
        for (int cz = z0 >> 4; cz <= z1 >> 4; cz++)
            for (int cy = y0 >> 4; cy <= y1 >> 4; cy++)
                for (int cx = x0 >> 4; cx <= x1 >> 4; cx++)
                {
                    var center = new Vector3((cx * Size + 8) * CellSize, (cy * Size + 8) * CellSize, (cz * Size + 8) * CellSize);
                    float radius = 14 * CellSize;
                    if (brush.Range(center, radius).Low > room) continue;
                    var near = brush.Focus(center, radius);
                    for (int z = Math.Max(z0, cz * Size); z <= Math.Min(z1, cz * Size + 15); z++)
                        for (int y = Math.Max(y0, cy * Size); y <= Math.Min(y1, cy * Size + 15); y++)
                            for (int x = Math.Max(x0, cx * Size); x <= Math.Min(x1, cx * Size + 15); x++)
                            {
                                var at = near.At(new(x * CellSize, y * CellSize, z * CellSize));
                                if (at.Distance > room) continue;
                                var old = Sample(x, y, z);
                                var next = change != null ? change(old, at) : local!(x, y, z, at, old);
                                if (next == old) continue;
                                changes.Add((x, y, z, Pack(next.Item1, next.Item2)));
                                float volume = (Filled(next.Item1) - Filled(old.Distance)) * cell;
                                if (volume != 0) result.Count(volume, old.Material);
                            }
                }
        result.Samples = changes.Count;
        Write(changes);
        return result;

        int Low(float v) => (int)Math.Clamp(Math.Ceiling(v / (double)CellSize), int.MinValue / 2, int.MaxValue / 2);
        int High(float v) => (int)Math.Clamp(Math.Floor(v / (double)CellSize), int.MinValue / 2, int.MaxValue / 2);

        // The part of a cell around a sample that is solid.
        static float Filled(short distance) => Math.Clamp(.5f - (float)distance / Steps, 0, 1);
    }

    private void Write(List<(int X, int Y, int Z, int Packed)> changes)
    {
        if (changes.Count == 0) return;
        var fresh = new HashSet<GroundChunk>();
        foreach (var (x, y, z, _) in changes)
            if (GroundChunk.FromSample(x, y, z) is var chunk && !_edits.ContainsKey(chunk)) fresh.Add(chunk);
        if (_edits.Count + fresh.Count > EditCapacity) throw new InvalidOperationException("Ground edit capacity reached.");
        var touched = new HashSet<GroundChunk>();
        foreach (var (x, y, z, packed) in changes)
        {
            var chunk = GroundChunk.FromSample(x, y, z);
            if (!_edits.TryGetValue(chunk, out var edits)) _edits.Add(chunk, edits = new());
            ref int slot = ref edits.Samples[Slot(x, y, z)];
            if (slot == 0) edits.Count++;
            slot = packed;
            // Up to eight chunks store a sample, because each keeps a border.
            for (int cz = (z - 2) >> 4; cz <= (z + 1) >> 4; cz++)
                for (int cy = (y - 2) >> 4; cy <= (y + 1) >> 4; cy++)
                    for (int cx = (x - 2) >> 4; cx <= (x + 1) >> 4; cx++)
                    {
                        var near = new GroundChunk(cx, cy, cz);
                        touched.Add(near);
                        if (!_chunks.TryGetValue(near, out var data) || data.Distances == null) continue;
                        int i = Offset(x - cx * Size, y - cy * Size, z - cz * Size);
                        data.Distances[i] = (short)packed;
                        data.Materials![i] = (byte)(packed >> 16);
                    }
        }
        Revision++;
        foreach (var chunk in touched.OrderBy(c => c.Order))
        {
            _aside.Remove(chunk);
            _surfaces.Remove(chunk);
            if (!_chunks.TryGetValue(chunk, out var data)) continue;
            // A brush broke into a chunk without samples.
            if (data.Distances == null) _chunks[chunk] = Generate(chunk);
            Changed?.Invoke(chunk);
        }
    }

    // MSG1, cell size, count, then for each chunk its place, a hash of generated samples (SourceHash), one bit for
    // each edited sample, and their distances and materials.
    private const int HeaderBytes = 12, ChunkBytes = 20 + Volume / 8;

    /// <summary>All edits of resident and evicted chunks in a fixed little-endian order.</summary>
    public byte[] CaptureEdits()
    {
        var result = new byte[HeaderBytes + _edits.Count * ChunkBytes + 3 * EditCount];
        "MSG1"u8.CopyTo(result);
        BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(4), CellSize);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(8), _edits.Count);
        var to = result.AsSpan(HeaderBytes);
        foreach (var (chunk, edits) in _edits.OrderBy(e => e.Key.Order))
        {
            BinaryPrimitives.WriteInt32LittleEndian(to, chunk.X);
            BinaryPrimitives.WriteInt32LittleEndian(to[4..], chunk.Y);
            BinaryPrimitives.WriteInt32LittleEndian(to[8..], chunk.Z);
            BinaryPrimitives.WriteUInt64LittleEndian(to[12..], SourceHash(chunk, edits));
            var mask = to.Slice(20, Volume / 8);
            to = to[ChunkBytes..];
            for (int i = 0; i < Volume; i++)
            {
                if (edits.Samples[i] is not (not 0 and var packed)) continue;
                mask[i >> 3] |= (byte)(1 << (i & 7));
                BinaryPrimitives.WriteInt16LittleEndian(to, (short)packed);
                to[2] = (byte)(packed >> 16);
                to = to[3..];
            }
        }
        return result;
    }

    /// <summary>
    /// Replace all edits and refresh the resident chunks. A save from other ground throws
    /// <see cref="InvalidDataException"/>, because its generated samples differ, and changes nothing.
    /// </summary>
    public void RestoreEdits(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderBytes || !data.StartsWith("MSG1"u8)) throw new InvalidDataException("Expected an MSG1 ground edit snapshot.");
        if (BinaryPrimitives.ReadSingleLittleEndian(data[4..]) != CellSize) throw new InvalidDataException("The cell size differs.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[8..]);
        if (count < 0 || count > EditCapacity) throw new InvalidDataException("Invalid ground edit count or capacity.");
        var next = new Dictionary<GroundChunk, Edits>(count);
        var from = data[HeaderBytes..];
        for (int c = 0; c < count; c++)
        {
            if (from.Length < ChunkBytes) throw new InvalidDataException("The ground edits end too early.");
            var chunk = new GroundChunk(BinaryPrimitives.ReadInt32LittleEndian(from), BinaryPrimitives.ReadInt32LittleEndian(from[4..]), BinaryPrimitives.ReadInt32LittleEndian(from[8..]));
            ulong hash = BinaryPrimitives.ReadUInt64LittleEndian(from[12..]);
            var mask = from.Slice(20, Volume / 8);
            from = from[ChunkBytes..];
            var edits = new Edits();
            for (int i = 0; i < Volume; i++)
            {
                if ((mask[i >> 3] & 1 << (i & 7)) == 0) continue;
                if (from.Length < 3) throw new InvalidDataException("The ground edits end too early.");
                short distance = BinaryPrimitives.ReadInt16LittleEndian(from);
                if (distance is 0 or short.MinValue) throw new InvalidDataException("Expected changed ground samples.");
                edits.Samples[i] = Pack(distance, from[2]);
                edits.Count++;
                from = from[3..];
            }
            if (edits.Count == 0 || !Fits(chunk) || !next.TryAdd(chunk, edits)) throw new InvalidDataException("Expected distinct chunks with edits.");
            if (SourceHash(chunk, edits) != hash) throw new InvalidDataException($"The generated ground differs in chunk ({chunk.X}, {chunk.Y}, {chunk.Z}).");
        }
        if (!from.IsEmpty) throw new InvalidDataException("The ground edits are too long.");
        var old = _edits;
        _edits = next;
        Revision++;
        var touched = new HashSet<GroundChunk>();
        foreach (var chunk in old.Keys.Concat(next.Keys))
        {
            if (old.TryGetValue(chunk, out var a) && next.TryGetValue(chunk, out var b) && a.Samples.AsSpan().SequenceEqual(b.Samples)) continue;
            for (int i = 0; i < 27; i++) touched.Add(new(chunk.X + i % 3 - 1, chunk.Y + i / 3 % 3 - 1, chunk.Z + i / 9 - 1));
        }
        foreach (var chunk in touched.OrderBy(c => c.Order))
        {
            _aside.Remove(chunk);
            _surfaces.Remove(chunk);
            if (!_chunks.ContainsKey(chunk)) continue;
            _chunks[chunk] = Generate(chunk);
            Changed?.Invoke(chunk);
        }
    }

    // FNV-1a over what the shape gives where the chunk was edited, and at every fourth sample along each axis: an edit
    // can lie where two different grounds agree.
    private ulong SourceHash(GroundChunk chunk, Edits edits)
    {
        var shape = Shape.Focus(new((chunk.X * Size + 8) * CellSize, (chunk.Y * Size + 8) * CellSize, (chunk.Z * Size + 8) * CellSize), 14 * CellSize);
        ulong hash = 14695981039346656037;
        for (int i = 0; i < Volume; i++)
        {
            if (edits.Samples[i] == 0 && (i & 0x333) != 0) continue;
            var (distance, material) = Source(shape, chunk.X * Size + (i & 15), chunk.Y * Size + (i >> 4 & 15), chunk.Z * Size + (i >> 8));
            hash = (hash ^ ((ushort)distance | (uint)material << 16)) * 1099511628211;
        }
        return hash;
    }
}
