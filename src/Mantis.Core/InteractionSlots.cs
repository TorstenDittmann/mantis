namespace Mantis.Core;

/// <summary>Only the current owner of this generation can release the slot.</summary>
public readonly record struct SlotClaim(int SlotId, int OwnerId, long Generation);
public readonly record struct SlotRequest(int SlotId, int OwnerId, int Priority = 0);

/// <summary>
/// Arbitration for seats, workstations or cover. Submit requests during a tick and resolve once at its end.
/// An agent may own several slots. Submit only one request per agent if they should compete for a single place.
/// </summary>
public sealed class InteractionSlots
{
    private long _generation;
    private readonly Dictionary<int, SlotClaim> _occupied = [];
    private readonly Dictionary<int, SlotRequest> _requests = [];
    private readonly List<int> _order = [];

    public SlotClaim? Occupant(int slotId) => _occupied.TryGetValue(slotId, out var claim) ? claim : null;

    public void Request(SlotRequest request)
    {
        if (!_requests.TryGetValue(request.SlotId, out var other)) _order.Add(request.SlotId);
        else if (other.Priority > request.Priority ||
                 other.Priority == request.Priority && other.OwnerId <= request.OwnerId) return;
        _requests[request.SlotId] = request;
    }

    /// <summary>Clear the result list and fill it with new claims in slot order. Existing owners keep their slots.</summary>
    public void Resolve(List<SlotClaim> granted)
    {
        ArgumentNullException.ThrowIfNull(granted);
        granted.Clear();
        _order.Sort();
        foreach (int id in _order)
        {
            if (_occupied.ContainsKey(id)) continue;
            var claim = new SlotClaim(id, _requests[id].OwnerId, checked(++_generation));
            _occupied.Add(id, claim);
            granted.Add(claim);
        }
        _order.Clear();
        _requests.Clear();
    }

    public bool Release(SlotClaim claim) => Occupant(claim.SlotId) == claim && _occupied.Remove(claim.SlotId);

    public sealed record Snapshot(long Generation, SlotClaim[] Claims, SlotRequest[] Pending);

    public Snapshot Save() => new(_generation, [.. _occupied.Values.OrderBy(c => c.SlotId)],
        [.. _requests.Values.OrderBy(r => r.SlotId)]);

    public void Restore(Snapshot state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _occupied.Clear();
        _requests.Clear();
        _order.Clear();
        _generation = state.Generation;
        foreach (var claim in state.Claims) _occupied.Add(claim.SlotId, claim);
        foreach (var request in state.Pending) Request(request);
    }
}
