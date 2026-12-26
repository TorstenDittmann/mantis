namespace Mantis.Core;

/// <summary>A scheduled game event. Equal deadlines run in ascending game ID order. A zero period runs once.</summary>
public readonly record struct TickEvent<T>(long Id, long Due, T Value, int Period = 0);

/// <summary>
/// An absolute simulation tick queue for sparse timers. Supply unique IDs while events are queued.
/// Drain with TryTake until it returns false, including every expiration crossed during fast forward.
/// Use immutable payloads or copy their contents when checkpointing.
/// </summary>
public sealed class TickQueue<T>
{
    private readonly PriorityQueue<TickEvent<T>, (long Due, long Id)> _queue = new();
    private readonly HashSet<long> _ids = [];

    public int Count => _queue.Count;

    public void Schedule(TickEvent<T> entry)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(entry.Period);
        if (!_ids.Add(entry.Id)) throw new ArgumentException("An event with that ID is already queued.", nameof(entry));
        _queue.Enqueue(entry, (entry.Due, entry.Id));
    }

    /// <summary>Cancellation searches the heap. Taking the next due event only visits one heap path.</summary>
    public bool Cancel(long id)
    {
        if (!_ids.Remove(id)) return false;
        _queue.Remove(new(id, 0, default!), out _, out _, IdComparer.Instance);
        return true;
    }

    public bool TryTake(long tick, out TickEvent<T> entry)
    {
        if (!_queue.TryPeek(out entry, out _) || entry.Due > tick)
        {
            entry = default;
            return false;
        }
        if (entry.Period > 0 && entry.Due <= long.MaxValue - entry.Period)
        {
            var next = entry with { Due = entry.Due + entry.Period };
            _queue.DequeueEnqueue(next, (next.Due, next.Id));
        }
        else
        {
            _queue.Dequeue();
            _ids.Remove(entry.Id);
        }
        return true;
    }

    public TickEvent<T>[] Save() => [.. _queue.UnorderedItems.OrderBy(x => x.Priority).Select(x => x.Element)];

    public void Restore(ReadOnlySpan<TickEvent<T>> events)
    {
        _queue.Clear();
        _ids.Clear();
        foreach (var e in events) Schedule(e);
    }

    private sealed class IdComparer : IEqualityComparer<TickEvent<T>>
    {
        internal static readonly IdComparer Instance = new();
        public bool Equals(TickEvent<T> x, TickEvent<T> y) => x.Id == y.Id;
        public int GetHashCode(TickEvent<T> entry) => entry.Id.GetHashCode();
    }
}
