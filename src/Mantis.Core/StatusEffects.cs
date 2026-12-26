namespace Mantis.Core;

public readonly record struct StatusGrant(int Status, int Source, long Id);
public readonly record struct StatusChange(int Status, bool Active);

/// <summary>Count independent grants on one character. Only the first grant and final removal change active state.</summary>
public sealed class StatusEffects
{
    private long _next;
    private readonly Dictionary<int, int> _counts = [];
    private readonly HashSet<StatusGrant> _grants = [];
    private readonly TickQueue<StatusGrant> _expiry = new();
    private readonly List<StatusChange> _changes = [];

    public int Count(int status) => _counts.GetValueOrDefault(status);
    public IReadOnlyList<StatusChange> Changes => _changes;
    public void ClearChanges() => _changes.Clear();

    /// <summary>Optional expiry is an absolute game tick. Call Expire at the desired phase of each tick.</summary>
    public StatusGrant Grant(int status, int source, long? expiresAt = null)
    {
        var grant = new StatusGrant(status, source, checked(++_next));
        _grants.Add(grant);
        if (expiresAt is { } due) _expiry.Schedule(new(grant.Id, due, grant));
        int before = Count(status);
        _counts[status] = before + 1;
        if (before == 0) _changes.Add(new(status, true));
        return grant;
    }

    public bool Release(StatusGrant grant)
    {
        if (!_grants.Remove(grant)) return false;
        _expiry.Cancel(grant.Id);
        if (--_counts[grant.Status] == 0)
        {
            _counts.Remove(grant.Status);
            _changes.Add(new(grant.Status, false));
        }
        return true;
    }

    public void Expire(long tick)
    {
        while (_expiry.TryTake(tick, out var entry)) Release(entry.Value);
    }

    public sealed record Snapshot(long LastId, StatusGrant[] Grants, TickEvent<StatusGrant>[] Expirations, StatusChange[] Changes);
    public Snapshot Save() => new(_next, [.. _grants.OrderBy(g => g.Id)], _expiry.Save(), [.. _changes]);

    public void Restore(Snapshot state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _next = state.LastId;
        _counts.Clear();
        _grants.Clear();
        foreach (var grant in state.Grants)
        {
            _grants.Add(grant);
            _counts[grant.Status] = Count(grant.Status) + 1;
        }
        _expiry.Restore(state.Expirations);
        _changes.Clear();
        _changes.AddRange(state.Changes);
    }
}
