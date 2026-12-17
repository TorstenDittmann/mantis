using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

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
        }
    }

    public Batch Bind(Mesh mesh, RenderPass passes = RenderPass.Both)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        return new Batch(mesh, _values) { Passes = passes };
    }

    internal static ulong RevisionOf(Instance[] values) =>
        values != null && Volatile.Read(ref _owners) is { } owners && owners.TryGetValue(values, out var owner)
            ? owner.Revision : 0;
}
