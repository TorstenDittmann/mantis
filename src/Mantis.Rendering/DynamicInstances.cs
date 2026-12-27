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
            }
        }
    }

    /// <summary>
    /// Collect sorted runs since a consumer's own revision. Pass zero for a new buffer. When history
    /// or output space is insufficient, return one run covering everything. Reading does not clear history.
    /// </summary>
    public int ChangesSince(ulong revision, Span<InstanceRange> ranges)
    {
        if (revision == Revision) return 0;
        if (ranges.IsEmpty) throw new ArgumentException("Leave space for at least one range.", nameof(ranges));
        if (revision != 0 && revision < Revision && _changes != null && Revision - revision <= (ulong)_changes.Length)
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
            int runs = 0;
            for (int i = 0; i < count;)
            {
                if (runs == ranges.Length)
                {
                    ranges[0] = new(0, Count);
                    return 1;
                }
                int start = indices[i++], end = start;
                while (i < count && indices[i] <= end + 1) end = indices[i++];
                ranges[runs++] = new(start, end - start + 1);
            }
            return runs;
        }
        ranges[0] = new(0, Count);
        return 1;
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
