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
    internal const int HistoryThreshold = 256;
    private const int History = 512;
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
            if (_values.Length >= HistoryThreshold)
                (_changes ??= new int[History])[Revision % History] = index;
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
        if (revision != 0 && revision < Revision && Revision - revision <= History && _changes != null)
        {
            int count = (int)(Revision - revision);
            Span<int> indices = stackalloc int[count];
            for (int i = 0; i < count; i++) indices[i] = _changes[(Revision - (ulong)i) % History];
            indices.Sort();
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
