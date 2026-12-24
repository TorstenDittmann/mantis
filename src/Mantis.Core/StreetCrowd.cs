using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Walks a <see cref="NavCrowd"/> through a street with <see cref="Core.Traffic"/>. People wait at the kerb until they can cross,
/// vehicles stop for them, and nobody steps in front of a vehicle that can no longer stop. Build the crowd's mesh from the
/// pavements and the crossings only, so that all routes over the road use a crossing. Call <see cref="Step"/> once per tick
/// instead of the steps of the crowd and the traffic.
/// </summary>
public sealed class StreetCrowd(NavCrowd crowd, Traffic traffic)
{
    private const float Kerb = .05f; // How far from the road people wait.
    private readonly List<int> _on = []; // The crossing that each agent has started to walk over, or -1.

    public NavCrowd Crowd { get; } = crowd ?? throw new ArgumentNullException(nameof(crowd));
    public Traffic Traffic { get; } = traffic ?? throw new ArgumentNullException(nameof(traffic));

    /// <summary>People who wait at a kerb or in front of a vehicle since the last step.</summary>
    public int Waiting { get; private set; }
    /// <summary>People on a crossing since the last step.</summary>
    public int Crossing { get; private set; }

    /// <summary>The crossing that an agent is on, or -1.</summary>
    public int CrossingOf(int agent) => Crowd.Contains(agent) ? agent < _on.Count ? _on[agent] : -1 : throw new ArgumentOutOfRangeException(nameof(agent));

    public void Step(float seconds = Physics3D.TickSeconds)
    {
        while (_on.Count < Crowd.Capacity) _on.Add(-1);
        Waiting = Crossing = 0;
        for (int i = 0; i < Crowd.Capacity; i++)
        {
            if (!Crowd.Contains(i)) { _on[i] = -1; continue; }
            Guide(i);
            if (_on[i] >= 0) Crossing++;
        }
        Crowd.Step(seconds);
        for (int i = 0; i < Crowd.Capacity; i++)
            if (Crowd.Contains(i)) Tell(i);
        Traffic.Step(seconds);
    }

    private const uint Magic = 0x3143534D; // "MSC1"

    /// <summary>Save the crowd, the traffic and who is on which crossing. The rest comes from the constructors.</summary>
    public byte[] Save() => SaveData.Write(Magic, w =>
    {
        w.Write(_on.Count);
        foreach (int crossing in _on) w.Write(crossing);
        w.Write(Waiting);
        w.Write(Crossing);
        foreach (byte[] part in (byte[][])[Crowd.Save(), Traffic.Save()])
        {
            w.Write(part.Length);
            w.Write(part);
        }
    });

    /// <summary>
    /// Continue bit for bit from a save of a street that was built the same way. Restore the obstacles of the mesh first, as for
    /// <see cref="NavCrowd.Restore"/>. Damaged data or another street throws <see cref="InvalidDataException"/> and changes nothing.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        var (on, waiting, crossing, apply) = SaveData.Read(save, Magic, "street", r =>
        {
            var on = new int[r.ReadCount(4)];
            for (int i = 0; i < on.Length; i++) on[i] = r.ReadIndex(Traffic.Map.Crossings.Count, -1);
            int waiting = r.ReadInt32(), crossing = r.ReadInt32();
            var crowd = Crowd.Prepare(r.ReadBytes(r.ReadCount(1)));
            return (on, waiting, crossing, crowd + Traffic.Prepare(r.ReadBytes(r.ReadCount(1))));
        });
        apply();
        _on.Clear();
        _on.AddRange(on);
        (Waiting, Crossing) = (waiting, crossing);
    }

    // Open or close the way ahead of one agent.
    private void Guide(int id)
    {
        var agent = Crowd[id];
        Crowd.ClearFence(id);
        var at = agent.Position;
        if (Traffic.Map.CrossingsNear(at) is not { } near) { _on[id] = -1; return; }
        float radius = Crowd.Radius(id), speed = Crowd.Speed(id);
        if (_on[id] >= 0)
        {
            var strip = Traffic.Map.Crossings[_on[id]];
            var local = strip.Local(at);
            if (Inside(strip, local, radius)) { Hold(id, agent, strip, local, radius); return; }
            _on[id] = -1;
        }
        // Where two crossings meet at a corner, the line that is closer counts.
        float closest = float.PositiveInfinity;
        bool waits = false;
        foreach (int crossing in near)
        {
            var strip = Traffic.Map.Crossings[crossing];
            var local = strip.Local(at);
            if (!strip.SameLevel(at) || MathF.Abs(local.Y) > strip.Width / 2 + radius + .4f) continue;
            // At the edge of the pavement the middle of the body can be a little over the kerb.
            float edge = MathF.Min(radius + .1f, strip.Length / 4);
            if (local.X > edge && local.X < strip.Length - edge)
            {
                if (!Inside(strip, local, radius)) continue;
                _on[id] = crossing;
                Crowd.ClearFence(id);
                Hold(id, agent, strip, local, radius);
                return;
            }
            float along = agent.Wanted.X * strip.Axis.X + agent.Wanted.Z * strip.Axis.Y;
            bool forward = local.X < strip.Length / 2;
            float before = forward ? -local.X : local.X - strip.Length;
            // Someone who walks past the end of a crossing must not cut the corner onto it either.
            bool wants = (forward ? along : -along) > .05f * speed;
            if (before > (wants ? 1.5f : .6f)) continue;
            // Someone at walking speed needs this long to be off the road.
            if (Traffic.CanCross(crossing, (strip.Length + MathF.Max(0, before)) / MathF.Max(speed, .1f))) continue;
            if (before < closest)
            {
                closest = before;
                Fence(id, strip, forward ? -Kerb : strip.Length + Kerb, forward);
            }
            if (!wants) continue;
            if (before < .8f) Traffic.RequestCrossing(crossing);
            waits = true;
        }
        if (waits) Waiting++;
    }

    private static bool Inside(RoadCrossing strip, Vector2 local, float radius) =>
        local.X > 0 && local.X < strip.Length && MathF.Abs(local.Y) <= strip.Width / 2 + radius + .1f;

    // Someone on the crossing stops for a vehicle that stands in the way.
    private void Hold(int id, NavAgent agent, RoadCrossing strip, Vector2 local, float radius)
    {
        float along = agent.Wanted.X * strip.Axis.X + agent.Wanted.Z * strip.Axis.Y;
        bool forward = along >= 0;
        float limit = Traffic.FreeUntil(strip.Id, local, forward, radius);
        if (!float.IsFinite(limit) || MathF.Abs(limit - local.X) > 2) return;
        // Already closer than that: stand still instead of walking backwards.
        limit = forward ? MathF.Max(limit, local.X) : MathF.Min(limit, local.X);
        Fence(id, strip, limit, forward);
        Waiting++;
    }

    private void Fence(int id, RoadCrossing strip, float along, bool forward)
    {
        var axis = new Vector3(strip.Axis.X, 0, strip.Axis.Y);
        Crowd.SetFence(id, strip.From + axis * along, forward ? axis : -axis);
    }

    // Vehicles need to know about everyone near the road.
    private void Tell(int id)
    {
        var agent = Crowd[id];
        if (Traffic.Map.SegmentsNear(agent.Position) is null) return;
        // On the pavement only the actual motion counts, because someone at the kerb wants to walk but waits.
        Traffic.Report(agent.Position, _on[id] >= 0 ? agent.Wanted : agent.Velocity, Crowd.Radius(id));
    }
}
