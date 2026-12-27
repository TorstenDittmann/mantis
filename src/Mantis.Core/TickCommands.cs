using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>An operation on a particular lifetime of a game object. Lower phases run first.</summary>
public readonly record struct TickCommand<T>(int Phase, int Entity, long Generation, int Issuer, T Value);

/// <summary>
/// Buffer mutations until all agents have acted. Drain orders by phase, entity, generation and issuer,
/// preserving emission order within a tie. Enqueue during consumption to defer work until the next drain.
/// The game checks the generation against its own entity store before applying a command.
/// </summary>
public sealed class TickCommands<T>
{
    private List<TickCommand<T>> _waiting = [], _batch = [];
    private int[] _order = [];
    private Comparison<int>? _compareIndices;
    private bool _ordered = true;
    public int Count => _waiting.Count;

    private static int Compare(in TickCommand<T> a, in TickCommand<T> b)
    {
        if (a.Phase != b.Phase) return a.Phase.CompareTo(b.Phase);
        if (a.Entity != b.Entity) return a.Entity.CompareTo(b.Entity);
        if (a.Generation != b.Generation) return a.Generation.CompareTo(b.Generation);
        return a.Issuer.CompareTo(b.Issuer);
    }

    private int CompareIndices(int left, int right)
    {
        var items = CollectionsMarshal.AsSpan(_waiting);
        int order = Compare(items[left], items[right]);
        return order == 0 ? left.CompareTo(right) : order;
    }

    public void Enqueue(TickCommand<T> command)
    {
        if (_ordered && Count > 0 && Compare(CollectionsMarshal.AsSpan(_waiting)[^1], command) > 0) _ordered = false;
        _waiting.Add(command);
    }

    /// <summary>The returned span lasts until the next drain or reset.</summary>
    public ReadOnlySpan<TickCommand<T>> Drain()
    {
        _batch.Clear();
        if (_ordered)
        {
            // Keep the returned storage separate from writes during consumption.
            (_batch, _waiting) = (_waiting, _batch);
            return CollectionsMarshal.AsSpan(_batch);
        }

        // Sort small indices and move each payload once. The original index breaks ties.
        if (_order.Length < Count) _order = new int[_waiting.Capacity];
        var order = _order.AsSpan(0, Count);
        for (int i = 0; i < order.Length; i++) order[i] = i;
        order.Sort(_compareIndices ??= CompareIndices);
        _batch.EnsureCapacity(Count);
        var waiting = CollectionsMarshal.AsSpan(_waiting);
        foreach (int i in order) _batch.Add(waiting[i]);
        _waiting.Clear();
        _ordered = true;
        return CollectionsMarshal.AsSpan(_batch);
    }

    public void Reset()
    {
        _waiting.Clear();
        _ordered = true;
        _batch.Clear();
    }
}
