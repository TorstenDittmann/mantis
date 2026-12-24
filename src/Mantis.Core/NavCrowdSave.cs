using System.Numerics;

namespace Mantis.Core;

public sealed partial class NavCrowd
{
    private const uint Magic = 0x31434E4D; // "MNC1"

    /// <summary>Save every agent with its goal, path and link. The mesh and the settings of the crowd are not in the save.</summary>
    public byte[] Save()
    {
        // An agent that is on a link of its path shares it with the path. Agents share equal ones, so that the bytes do not
        // depend on when the mesh tested a link.
        var leaps = new List<NavLeap>();
        var places = new Dictionary<NavLeap, int>(new SameLeap());
        foreach (var m in _members)
        {
            foreach (var leap in m.Path?.Leaps ?? []) Place(leap);
            Place(m.Leap);
        }
        var changes = new List<NavMesh.Rect>(_changes);
        bool known = Mesh.ChangesSince(_version, changes);
        return SaveData.Write(Magic, w =>
        {
            w.Write(Mesh.Body.HalfSize);
            w.Write(Mesh.Body.StepHeight);
            w.Write(Mesh.Content);
            w.Write(_planner);
            w.Write(_steps);
            w.Write(known);
            w.Write(changes.Count);
            foreach (var area in changes)
            {
                w.Write(new Vector2(area.X0, area.Z0));
                w.Write(new Vector2(area.X1, area.Z1));
            }
            w.Write(leaps.Count);
            foreach (var leap in leaps)
            {
                Write(w, leap.Link);
                w.Write(leap.Settings.JumpSpeed);
                w.Write(leap.Cost);
                w.Write(leap.Track.Length);
                foreach (var at in leap.Track) w.Write(at);
            }
            w.Write(_members.Count);
            foreach (var m in _members)
            {
                w.Write(m.Used);
                if (!m.Used) continue;
                foreach (bool value in (ReadOnlySpan<bool>)[m.Arrived, m.Outside, m.Stale, m.Fenced, m.Driven, m.Falling, m.Leap is not null && m.LeapVersion == Mesh.Version,
                    m.Goal is not null, m.Path is not null]) w.Write(value);
                foreach (var value in (ReadOnlySpan<Vector3>)[m.Position, m.Velocity, m.Foot, m.Offset, m.Goal ?? default]) w.Write(value);
                foreach (var value in (ReadOnlySpan<Vector2>)[m.Wanted, m.Chosen, m.FencePoint, m.FenceNormal]) w.Write(value);
                foreach (float value in (ReadOnlySpan<float>)[m.Speed, m.Radius, m.Seconds, m.FallSpeed, m.Run]) w.Write(value);
                foreach (int value in (ReadOnlySpan<int>)[m.Next, (int)m.Links, m.Ticks, m.Leap is null ? -1 : places[m.Leap]]) w.Write(value);
                if (m.Path is not { } path) continue;
                w.Write(path.Length);
                w.Write(path.Complete);
                w.Write(path.Points.Count);
                for (int i = 0; i < path.Points.Count; i++) w.Write(path.Points[i]);
                w.Write(path.Links.Count);
                foreach (var (index, link) in path.Links)
                {
                    w.Write(index);
                    Write(w, link);
                    w.Write(places[path.LeapAt(index)!]);
                }
            }
        });

        void Place(NavLeap? leap)
        {
            if (leap is not null && places.TryAdd(leap, leaps.Count)) leaps.Add(leap);
        }

        static void Write(BinaryWriter w, NavLink link)
        {
            w.Write((int)link.Kind);
            w.Write(link.From);
            w.Write(link.To);
            w.Write(link.Cost);
        }
    }

    private sealed class SameLeap : IEqualityComparer<NavLeap>
    {
        public bool Equals(NavLeap? a, NavLeap? b) => ReferenceEquals(a, b) || a is not null && b is not null && a.Link == b.Link && a.Cost == b.Cost &&
            a.Settings.JumpSpeed == b.Settings.JumpSpeed && a.Track.AsSpan().SequenceEqual(b.Track);
        public int GetHashCode(NavLeap leap) => leap.Link.GetHashCode();
    }

    /// <summary>
    /// Continue bit for bit from a save of a crowd for the same body and with the same settings. Bring the obstacles and links
    /// of the mesh back first. On a mesh that differs from the saved one the agents plan again. Damaged data or
    /// another body throws <see cref="InvalidDataException"/> and changes nothing.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save) => Prepare(save)();

    /// <summary>Read a save without changing anything. The result applies it.</summary>
    internal Action Prepare(ReadOnlySpan<byte> save) => SaveData.Read<Action>(save, Magic, "crowd", r =>
    {
        if (r.ReadVector3() != Mesh.Body.HalfSize || r.ReadSingle() != Mesh.Body.StepHeight) throw new InvalidDataException("The save belongs to a crowd for another body.");
        int version = Mesh.Version;
        bool same = r.ReadUInt64() == Mesh.Content;
        int planner = r.ReadIndex(int.MaxValue), steps = r.ReadInt32();
        bool known = r.ReadBoolean() && same;
        var changes = new NavMesh.Rect[r.ReadCount(16)];
        for (int i = 0; i < changes.Length; i++) changes[i] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        var leaps = new NavLeap[r.ReadCount(40)];
        var settings = Mesh.LinkSettings;
        for (int i = 0; i < leaps.Length; i++)
        {
            leaps[i] = new(ReadLink()) { Tested = true, Settings = settings with { JumpSpeed = r.ReadSingle() }, Cost = r.ReadSingle() };
            var track = leaps[i].Track = new Vector3[r.ReadCount(12)];
            if (track.Length == 0) throw new ArgumentException("A link is empty.");
            for (int k = 0; k < track.Length; k++) track[k] = r.ReadVector3();
        }
        var members = new Member[r.ReadCount(1)];
        for (int i = 0; i < members.Length; i++)
        {
            if (!r.ReadBoolean()) continue;
            var m = new Member
            {
                Used = true, Arrived = r.ReadBoolean(), Outside = r.ReadBoolean(), Stale = r.ReadBoolean(), Fenced = r.ReadBoolean(),
                Driven = r.ReadBoolean(), Falling = r.ReadBoolean(), LeapVersion = r.ReadBoolean() && same ? version : -1
            };
            bool goes = r.ReadBoolean(), planned = r.ReadBoolean();
            (m.Position, m.Velocity, m.Foot, m.Offset) = (r.ReadVector3(), r.ReadVector3(), r.ReadVector3(), r.ReadVector3());
            var goal = r.ReadVector3();
            if (goes) m.Goal = goal;
            (m.Wanted, m.Chosen, m.FencePoint, m.FenceNormal) = (r.ReadVector2(), r.ReadVector2(), r.ReadVector2(), r.ReadVector2());
            (m.Speed, m.Radius, m.Seconds, m.FallSpeed, m.Run) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            (m.Next, m.Links, m.Ticks) = (r.ReadIndex(int.MaxValue), (NavLinkKind)r.ReadInt32(), r.ReadInt32());
            if (r.ReadIndex(leaps.Length, -1) is >= 0 and var leap) m.Leap = leaps[leap];
            if (planned)
            {
                m.Path = ReadPath();
                if (m.Next >= m.Path.Points.Count) throw new ArgumentException("A path ends too early.");
                m.Stale |= !known;
            }
            members[i] = m;
        }
        return () =>
        {
            _members.Clear();
            _members.AddRange(members);
            _changes.Clear();
            _changes.AddRange(changes);
            (_planner, _steps, _version) = (planner, steps, version);
        };

        NavLink ReadLink() => new((NavLinkKind)r.ReadInt32(), r.ReadVector3(), r.ReadVector3(), r.ReadSingle());

        NavPath ReadPath()
        {
            float length = r.ReadSingle();
            bool complete = r.ReadBoolean();
            var points = new Vector3[r.ReadCount(12)];
            if (points.Length == 0) throw new ArgumentException("A path is empty.");
            for (int i = 0; i < points.Length; i++) points[i] = r.ReadVector3();
            var path = new NavPath(points, length, complete);
            int count = r.ReadCount(40);
            if (count == 0) return path;
            var on = new NavLeap?[points.Length];
            var links = new (int, NavLink)[count];
            for (int i = 0; i < count; i++)
            {
                int index = r.ReadIndex(points.Length - 1);
                links[i] = (index, ReadLink());
                on[index] = leaps[r.ReadIndex(leaps.Length)];
            }
            return path with { Links = links, Leaps = on };
        }
    });
}
