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
    private readonly List<(TickCommand<T> Command, int Order)> _waiting = [];
    private TickCommand<T>[] _batch = [];
    private int _previous;
    private bool _ordered = true;
    public int Count => _waiting.Count;

    private static int Compare(TickCommand<T> a, TickCommand<T> b) =>
        (a.Phase, a.Entity, a.Generation, a.Issuer).CompareTo((b.Phase, b.Entity, b.Generation, b.Issuer));

    public void Enqueue(TickCommand<T> command)
    {
        if (_ordered && Count > 0 && Compare(_waiting[^1].Command, command) > 0) _ordered = false;
        _waiting.Add((command, Count));
    }

    /// <summary>The returned span lasts until the next drain or reset.</summary>
    public ReadOnlySpan<TickCommand<T>> Drain()
    {
        if (!_ordered)
            _waiting.Sort(static (a, b) =>
            {
                int order = Compare(a.Command, b.Command);
                return order == 0 ? a.Order.CompareTo(b.Order) : order;
            });
        _ordered = true;
        if (_batch.Length < Count) _batch = new TickCommand<T>[_waiting.Capacity];
        else if (Count < _previous) _batch.AsSpan(Count, _previous - Count).Clear();
        _previous = Count;
        var span = _batch.AsSpan(0, Count);
        for (int i = 0; i < span.Length; i++) span[i] = _waiting[i].Command;
        _waiting.Clear();
        return span;
    }

    public void Reset()
    {
        _waiting.Clear();
        _ordered = true;
        _batch.AsSpan(0, _previous).Clear();
        _previous = 0;
    }
}
