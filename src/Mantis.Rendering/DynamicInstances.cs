using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>A contiguous run of changed instances.</summary>
public readonly record struct InstanceRange(int Start, int Count);

/// <summary>
/// A fixed-size, mutable instance buffer. Bind it to any number of draws and update it
/// through the indexer before rendering. Bound arrays are live, read-only views for consumers.
/// </summary>
public sealed class DynamicInstances
{
    // Register only owner-created arrays. A batch copy or alias must see the same revision.
    // Projects that use immutable instances exclusively never create or query the table.
    private static ConditionalWeakTable<Instance[], DynamicInstances>? _owners;
    private readonly Instance[] _values;
    // Particle pools in the lower detail modes often have 75–225 slots. Bound the
    // edit log to 256 bytes for those pools. Tiny draws still upload as a unit.
    internal const int MinTrackedCount = 64;
    internal const int LargeCount = 256;
    private int[]? _changes;
    // One stamp per visibility block survives ring wrap, independent of how many
    // meshes, views and physical buffers still need an older revision.
    private ulong[]? _blockRevisions;

    /// <summary>Create storage for a fixed number of entries. Initialize them before drawing.</summary>
    public DynamicInstances(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        _values = new Instance[count];
        LazyInitializer.EnsureInitialized(ref _owners).Add(_values, this);
    }

    public DynamicInstances(ReadOnlySpan<Instance> initial)
    {
        if (initial.IsEmpty) throw new ArgumentException("Expected at least one instance.", nameof(initial));
        _values = initial.ToArray();
        LazyInitializer.EnsureInitialized(ref _owners).Add(_values, this);
    }

    public int Count => _values.Length;
    public ulong Revision { get; private set; } = 1;

    public Instance this[int index]
    {
        get => _values[index];
        set
        {
            if (_values[index] == value) return;
            _values[index] = value;
            Revision++;
            if (_values.Length >= MinTrackedCount)
            {
                // Both log sizes are powers of two so wrapping takes one mask per edit.
                var edits = _changes ??= new int[_values.Length < LargeCount ? 64 : 512];
                edits[(int)(Revision & (ulong)(edits.Length - 1))] = index;
                if (Count >= LargeCount)
                {
                    var blocks = _blockRevisions ??= new ulong[(Count + InstanceBlocks.Size - 1) / InstanceBlocks.Size];
                    blocks[index / InstanceBlocks.Size] = Revision;
                }
            }
        }
    }

    /// <summary>
    /// Collect sorted runs covering changes since a consumer's own revision. Pass zero for a new buffer.
    /// Large buffers can include unchanged neighbors to fit the supplied space, or whole blocks after
    /// the exact history wraps. Small buffers fall back to a full run. Reading never clears history.
    /// </summary>
    public int ChangesSince(ulong revision, Span<InstanceRange> ranges)
    {
        if (revision == Revision) return 0;
        if (ranges.IsEmpty) throw new ArgumentException("Leave space for at least one range.", nameof(ranges));
        if (revision == 0 || revision > Revision || _changes == null ||
            (Revision - revision > (ulong)_changes.Length && _blockRevisions == null))
        {
            ranges[0] = new(0, Count);
            return 1;
        }

        int runs = 0;
        if (Revision - revision <= (ulong)_changes.Length)
        {
            int count = (int)(Revision - revision);
            Span<int> indices = stackalloc int[count];
            // Spawns commonly fill consecutive slots. Walk the ring in emission order
            // so those changes coalesce without sorting.
            bool ordered = true;
            int cursor = (int)(revision & (ulong)(_changes.Length - 1));
            for (int i = 0; i < count; i++)
            {
                if (++cursor == _changes.Length) cursor = 0;
                indices[i] = _changes[cursor];
                if (i > 0 && indices[i] < indices[i - 1]) ordered = false;
            }
            if (!ordered) indices.Sort();
            for (int i = 0; i < count;)
            {
                if (runs == ranges.Length && _blockRevisions == null)
                {
                    ranges[0] = new(0, Count);
                    return 1;
                }
                int start = indices[i++], end = start;
                while (i < count && indices[i] <= end + 1) end = indices[i++];
                Append(ranges, ref runs, start, end + 1);
            }
        }
        else
        {
            int next = 0;
            while (NextChangedBlocks(revision, next, out int first, out int end))
            {
                Append(ranges, ref runs, first * InstanceBlocks.Size, Math.Min(end * InstanceBlocks.Size, Count));
                next = end;
            }
        }
        return runs;
    }

    // Bounds can consume every dirty block directly, without bridging gaps to fit a copy budget.
    internal bool NextChangedBlocks(ulong revision, int next, out int first, out int end)
    {
        var blocks = _blockRevisions!;
        first = next;
        while (first < blocks.Length && blocks[first] <= revision) first++;
        end = first;
        while (end < blocks.Length && blocks[end] > revision) end++;
        return first < end;
    }

    private static void Append(Span<InstanceRange> ranges, ref int runs, int start, int end)
    {
        if (runs == ranges.Length)
        {
            // Keep the largest gaps open. The new run may be cheaper to join to
            // its neighbor than any earlier pair. Only overflow pays for this scan.
            int join = runs, gap = start - (ranges[^1].Start + ranges[^1].Count);
            for (int i = 1; i < runs; i++)
            {
                int distance = ranges[i].Start - (ranges[i - 1].Start + ranges[i - 1].Count);
                if (distance < gap) (join, gap) = (i, distance);
            }
            int left = ranges[join - 1].Start;
            if (join == runs)
            {
                ranges[^1] = new(left, end - left);
                return;
            }
            ranges[join - 1] = new(left, ranges[join].Start + ranges[join].Count - left);
            ranges[(join + 1)..].CopyTo(ranges[join..]);
            runs--;
        }
        ranges[runs++] = new(start, end - start);
    }

    internal static DynamicInstances? Owner(Instance[] values) =>
        Volatile.Read(ref _owners) is { } owners && owners.TryGetValue(values, out var owner) ? owner : null;

    public Batch Bind(Mesh mesh, RenderPass passes = RenderPass.Both)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        return new Batch(mesh, _values) { Passes = passes };
    }

    internal static ulong RevisionOf(Instance[] values) =>
        values != null ? Owner(values)?.Revision ?? 0 : 0;
}
