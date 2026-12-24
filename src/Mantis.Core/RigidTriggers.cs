using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>A body that entered or left a trigger in the latest tick.</summary>
public readonly record struct RigidTriggerEvent(int Trigger, int Body, bool Entered);

// Areas that stop nothing and report who is inside.
public sealed partial class RigidWorld
{
    // Trigger bodies in ascending order, and the pairs that overlap: the trigger in the high half, the body in the low half.
    private readonly List<int> _triggers = [];
    private List<ulong> _inside = [], _wasInside = [];
    private readonly List<RigidTriggerEvent> _triggerEvents = [];
    // Bodies that were removed inside a trigger since the last tick.
    private readonly List<ulong> _gone = [];

    /// <summary>
    /// Add an area that reports the kinematic and dynamic bodies which enter and leave it, such as a pressure plate or a goal.
    /// It touches nothing. A kinematic trigger moves with its velocity, and any trigger can be moved with <see cref="SetPose"/>. Read
    /// <see cref="TriggerEvents"/> after each step.
    /// </summary>
    public int AddTrigger(ReadOnlySpan<RigidShape> shapes, Vector3 position, Quaternion? orientation = null,
        RigidMotion motion = RigidMotion.Static, int layer = 0)
    {
        if (motion == RigidMotion.Dynamic) throw new ArgumentException("A trigger cannot be dynamic.", nameof(motion));
        int id = Insert(motion, shapes, position, orientation, 0, 0, layer, true);
        int at = _triggers.BinarySearch(id);
        if (at < 0) _triggers.Insert(~at, id);
        return id;
    }

    /// <summary>
    /// Who entered and left a trigger in the latest tick, ordered by trigger and then by body. A body that crosses a thin trigger
    /// within one tick enters and leaves it. One that is removed or disabled inside leaves on the next tick. A body counts as inside
    /// once it reaches deeper than <see cref="LinearSlop"/>, so one that rests against the area stays outside.
    /// </summary>
    public ReadOnlySpan<RigidTriggerEvent> TriggerEvents => CollectionsMarshal.AsSpan(_triggerEvents);

    /// <summary>Whether a body was inside a trigger after the latest tick.</summary>
    public bool IsInside(int trigger, int body) => _inside.BinarySearch(TriggerPair(trigger, body)) >= 0;

    /// <summary>List the bodies that were inside a trigger after the latest tick, in the order of their ids.</summary>
    public int Inside(int trigger, List<int> bodies)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        bodies.Clear();
        int at = _inside.BinarySearch(TriggerPair(trigger, 0));
        for (int i = at < 0 ? ~at : at; i < _inside.Count && (int)(_inside[i] >> 32) == trigger; i++) bodies.Add((int)(uint)_inside[i]);
        return bodies.Count;
    }

    private static ulong TriggerPair(int trigger, int body) => (ulong)(uint)trigger << 32 | (uint)body;

    private void LeaveTriggers(int id)
    {
        // A removed trigger forgets who was inside.
        _inside.RemoveAll(pair => (int)(pair >> 32) == id);
        _gone.RemoveAll(pair => (int)(pair >> 32) == id);
        foreach (ulong pair in _inside)
            if ((int)(uint)pair == id) _gone.Add(pair);
        _inside.RemoveAll(pair => (int)(uint)pair == id);
    }

    private void FindTriggered()
    {
        _triggerEvents.Clear();
        if (_triggers.Count == 0) return;
        foreach (ulong pair in _gone) _triggerEvents.Add(new((int)(pair >> 32), (int)(uint)pair, false));
        _gone.Clear();
        (_inside, _wasInside) = (_wasInside, _inside);
        _inside.Clear();
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        FindPassing(bodies);
        int before = 0;
        foreach (int trigger in _triggers)
        {
            if (bodies[trigger] is { Removed: true } or { Trigger: false }) continue;
            int first = _inside.Count;
            if (!bodies[trigger].Disabled) FindInside(trigger, bodies);
            CollectionsMarshal.AsSpan(_inside)[first..].Sort();

            // Both lists are in order, so one pass finds what changed. Fast bodies in between add an event of each kind.
            FindCrossed(trigger, bodies, first);
            int now = first, crossed = 0;
            while (before < _wasInside.Count && (int)(_wasInside[before] >> 32) < trigger) before++;
            while (true)
            {
                ulong a = before < _wasInside.Count && (int)(_wasInside[before] >> 32) == trigger ? _wasInside[before] : ulong.MaxValue;
                ulong b = now < _inside.Count ? _inside[now] : ulong.MaxValue;
                ulong c = crossed < _crossed.Count ? _crossed[crossed] : ulong.MaxValue;
                ulong next = Math.Min(a, Math.Min(b, c));
                if (next == ulong.MaxValue) break;
                int body = (int)(uint)next;
                if (a != next) _triggerEvents.Add(new(trigger, body, true));
                if (b != next) _triggerEvents.Add(new(trigger, body, false));
                if (a == next) before++;
                if (b == next) now++;
                if (c == next) crossed++;
            }
        }
    }

    private readonly List<ulong> _passing = [], _crossed = [];

    private void FindInside(int trigger, Span<Body> bodies)
    {
        ref readonly var area = ref bodies[trigger];
        int first = _inside.Count;
        for (int i = area.FirstPart; i < area.FirstPart + area.PartCount; i++)
        {
            var part = _parts[i];
            foreach (int k in Near(part.Min, part.Max))
            {
                var other = _parts[k];
                if (!Triggers(trigger, other.Body, bodies) || Apart(part, other.Min, other.Max)) continue;
                ulong pair = TriggerPair(trigger, other.Body);
                if (CollectionsMarshal.AsSpan(_inside)[first..].Contains(pair)) continue;
                if (RigidCollision.Separation(part, other, 0) < -LinearSlop) _inside.Add(pair);
            }
        }
    }

    // Triggers near the way of each body that moved this tick, in the order of the triggers and then of the bodies.
    private void FindPassing(Span<Body> bodies)
    {
        _passing.Clear();
        foreach (int i in _solving.AsSpan(0, _solvingCount))
        {
            ref readonly var b = ref bodies[i];
            if (b.Trigger || !(Traveled(b) > LinearSlop)) continue;
            var reach = new Vector3(b.MaxExtent);
            Vector3 low = Vector3.Min(b.Center, b.StartCenter) - reach, high = Vector3.Max(b.Center, b.StartCenter) + reach;
            foreach (int k in Near(low, high))
            {
                var part = _parts[k];
                if (bodies[part.Body] is { Trigger: true, Disabled: false } && !Apart(part, low, high)) _passing.Add(TriggerPair(part.Body, i));
            }
        }
        _passing.Sort();
    }

    // Bodies that went all the way through since the start of the tick.
    private void FindCrossed(int trigger, Span<Body> bodies, int first)
    {
        _crossed.Clear();
        ref readonly var area = ref bodies[trigger];
        int at = _passing.BinarySearch(TriggerPair(trigger, 0));
        ulong last = ulong.MaxValue;
        for (int n = at < 0 ? ~at : at; n < _passing.Count && (int)(_passing[n] >> 32) == trigger; n++)
        {
            // A body near several parts of the trigger is listed once for each.
            ulong pair = _passing[n];
            if (pair == last) continue;
            last = pair;
            int i = (int)(uint)pair;
            if (!Triggers(trigger, i, bodies)) continue;
            if (CollectionsMarshal.AsSpan(_inside)[first..].BinarySearch(pair) >= 0 || _wasInside.BinarySearch(pair) >= 0) continue;
            if (PassesThrough(area, bodies[i])) _crossed.Add(pair);
        }
    }

    private bool PassesThrough(in Body area, in Body b)
    {
        float travel = Traveled(b);
        var reach = new Vector3(b.MaxExtent);
        Vector3 low = Vector3.Min(b.Center, b.StartCenter) - reach, high = Vector3.Max(b.Center, b.StartCenter) + reach;
        for (int p = area.FirstPart; p < area.FirstPart + area.PartCount; p++)
        {
            if (Apart(_parts[p], low, high)) continue;
            for (int k = b.FirstPart; k < b.FirstPart + b.PartCount; k++)
                if (Crosses(_parts[k].Probe, _parts[p], b, travel)) return true;
        }
        return false;
    }

    private static float Traveled(in Body b) => Length(b.Center - b.StartCenter) + TurnBound(b.DeltaRotation) * b.MaxExtent;

    // Whether a shape sinks deeper than the slop into another one on its way.
    private static bool Crosses(RigidPart probe, RigidPart area, in Body b, float travel)
    {
        var to = b.Rotation;
        var from = b.StartRotation;
        if (from.X * to.X + from.Y * to.Y + from.Z * to.Z + from.W * to.W < 0) to = new(-to.X, -to.Y, -to.Z, -to.W);
        float t = 0;
        for (int iteration = 0; iteration < 64 && t < 1; iteration++)
        {
            probe.Pose(b.StartCenter + Scale(b.Center - b.StartCenter, t), Lerp(from, to, t));
            float depth = RigidCollision.Separation(probe, area, (1 - t) * travel + LinearSlop);
            if (depth < -LinearSlop) return true;
            // Overlap cannot grow faster than the body moves.
            t += (depth + 1.5f * LinearSlop) / travel;
        }
        return false;
    }

    private bool Triggers(int trigger, int body, Span<Body> bodies) =>
        bodies[body] is { Motion: not RigidMotion.Static, Trigger: false, Disabled: false, Removed: false } && !Linked(trigger, body);

    private static bool Apart(RigidPart part, Vector3 min, Vector3 max) =>
        part.Min.X > max.X || part.Max.X < min.X || part.Min.Y > max.Y || part.Max.Y < min.Y || part.Min.Z > max.Z || part.Max.Z < min.Z;

    // The layers, who is inside, and the latest events.
    private void TransferTriggers(Codec codec)
    {
        if (codec.Version < 6)
        {
            _inside.Clear();
            _gone.Clear();
            _triggerEvents.Clear();
            return;
        }
        for (int i = 0; i < LayerCount; i++) _meets[i] = codec.Value(_meets[i]);
        FindLayered();
        foreach (var list in (ReadOnlySpan<List<ulong>>)[_inside, _gone])
        {
            int count = codec.Value(list.Count);
            if (codec.Reading) CollectionsMarshal.SetCount(list, count);
            foreach (ref ulong pair in CollectionsMarshal.AsSpan(list)) pair = codec.Value(pair);
        }
        int events = codec.Value(_triggerEvents.Count);
        if (codec.Reading) CollectionsMarshal.SetCount(_triggerEvents, events);
        foreach (ref var e in CollectionsMarshal.AsSpan(_triggerEvents)) e = new(codec.Value(e.Trigger), codec.Value(e.Body), codec.Value(e.Entered));
    }
}
