using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// Rooms and the portals between them, for hearing around corners. Rooms are axis-aligned boxes. A portal is a door, a
/// window or an arch between two rooms or to the outdoors. Pass it to <see cref="Perception.Listen(Vector3, Noise, SoundRooms)"/>.
/// The result depends only on the rooms, the portals and the positions, so set <see cref="SetOpen"/> from game state.
/// </summary>
public sealed class SoundRooms
{
    /// <summary>The space outside every room.</summary>
    public const int Outdoors = -1;
    private const float WallThickness = .5f; // Room sides closer than this along the line belong to the same wall.

    private readonly record struct Room(Vector3 Min, Vector3 Max)
    {
        public bool Contains(Vector3 p) => p.X >= Min.X && p.X <= Max.X && p.Y >= Min.Y && p.Y <= Max.Y && p.Z >= Min.Z && p.Z <= Max.Z;
        public float Volume => (Max.X - Min.X) * (Max.Y - Min.Y) * (Max.Z - Min.Z);
    }

    private record struct Portal(Vector3 Center, Vector3 HalfSize, int Room, int Other, float Open);

    // A way from the noise to a portal. Passed is the share of the noise's radius that is left.
    private readonly record struct Way(int Portal, Vector3 At, int Room, float Length, float Passed, int Portals);

    private readonly List<Room> _rooms = [];
    private readonly List<Portal> _portals = [];
    // Index zero belongs to Outdoors. Keep each room's portals in their original insertion order.
    private readonly List<List<int>> _exits = [[]];
    private readonly PriorityQueue<Way, (float, int)> _open = new();
    private readonly List<(float Room, float Other)> _passed = [];
    private readonly List<float> _sides = [];
    private float _door = .4f, _wall = .25f, _corner = .95f;

    /// <summary>The share of a noise's radius that passes a closed portal. Defaults to 0.4.</summary>
    public float DoorMuffling { get => _door; set => _door = Share(value); }

    /// <summary>The share of a noise's radius that passes each wall between two rooms. Defaults to 0.25.</summary>
    public float WallMuffling { get => _wall; set => _wall = Share(value); }

    /// <summary>The share of a noise's radius that passes an open portal. Defaults to 0.95.</summary>
    public float PortalMuffling { get => _corner; set => _corner = Share(value); }

    public int RoomCount => _rooms.Count;
    public int PortalCount => _portals.Count;

    /// <summary>Add a room and return its id. Rooms may lie inside others, such as a booth in a hall.</summary>
    public int AddRoom(Vector3 min, Vector3 max)
    {
        if (!(Physics3D.Finite(min) && Physics3D.Finite(max) && min.X < max.X && min.Y < max.Y && min.Z < max.Z))
            throw new ArgumentException("Expected finite bounds with min below max on every axis.");
        _rooms.Add(new(min, max));
        _exits.Add([]);
        return _rooms.Count - 1;
    }

    /// <summary>
    /// Add an opening between two rooms, or a room and <see cref="Outdoors"/>, and return its id. Sound passes at its
    /// center, or with a half size at the point of the opening that is closest to the straight way.
    /// </summary>
    public int AddPortal(Vector3 center, int room, int other = Outdoors, float open = 1, Vector3 halfSize = default)
    {
        if (!Physics3D.Finite(center)) throw new ArgumentException("Expected a finite position.", nameof(center));
        if (!Physics3D.Finite(halfSize) || halfSize.X < 0 || halfSize.Y < 0 || halfSize.Z < 0) throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (room < Outdoors || room >= _rooms.Count) throw new ArgumentOutOfRangeException(nameof(room));
        if (other < Outdoors || other >= _rooms.Count) throw new ArgumentOutOfRangeException(nameof(other));
        if (room == other) throw new ArgumentException("A portal joins two different spaces.");
        int id = _portals.Count;
        _portals.Add(new(center, halfSize, room, other, Share(open)));
        _exits[room + 1].Add(id);
        _exits[other + 1].Add(id);
        _passed.Add(default);
        return id;
    }

    /// <summary>How far a portal is open, from 0, shut, to 1.</summary>
    public float Open(int portal) => At(portal).Open;

    public void SetOpen(int portal, float open) => At(portal).Open = Share(open);

    /// <summary>The smallest room that contains the point, or <see cref="Outdoors"/>.</summary>
    public int RoomAt(Vector3 point)
    {
        int best = Outdoors;
        for (int i = 0; i < _rooms.Count; i++)
            if (_rooms[i].Contains(point) && (best < 0 || _rooms[i].Volume < _rooms[best].Volume)) best = i;
        return best;
    }

    internal Hearing Listen(Vector3 ear, Noise noise)
    {
        int from = RoomAt(noise.Position), to = RoomAt(ear);
        float straight = Length(ear - noise.Position);
        if (from == to) return Heard(straight, 1, 0, 0, noise.Position);
        int walls = Walls(noise.Position, ear);
        // MathF.Pow can round differently in WebAssembly.
        float through = 1;
        for (int i = 0; i < walls; i++) through *= _wall;
        var best = Heard(straight, through, walls, 0, noise.Position);

        // Follow the ways in order of length. A way is worth keeping unless another one is shorter and passes as much.
        _open.Clear();
        var passed = CollectionsMarshal.AsSpan(_passed);
        passed.Clear();
        int order = 0;
        Spread(noise.Position, from, 0, 1, 0);
        while (_open.TryDequeue(out var way, out _))
        {
            // Every step adds a nonnegative distance, so every earlier arrival was at least as short.
            // A longer route is useful only if it passes more sound through this side of the portal.
            ref var sides = ref passed[way.Portal];
            ref float previous = ref (way.Room == _portals[way.Portal].Room ? ref sides.Room : ref sides.Other);
            if (previous >= way.Passed) continue;
            previous = way.Passed;
            if (way.Room == to)
            {
                var heard = Heard(way.Length + Length(ear - way.At), way.Passed, 0, way.Portals, way.At);
                if (heard.Loudness > best.Loudness) best = heard;
            }
            Spread(way.At, way.Room, way.Length, way.Passed, way.Portals);
        }
        return best;

        void Spread(Vector3 at, int room, float length, float passed, int portals)
        {
            foreach (int i in _exits[room + 1])
            {
                ref readonly var portal = ref CollectionsMarshal.AsSpan(_portals)[i];
                float through = passed * (_door + (_corner - _door) * portal.Open);
                var point = portal.HalfSize == default ? portal.Center : Through(portal, at, ear);
                float walked = length + Length(point - at);
                // The noise has faded before it gets here.
                if (walked >= noise.Radius * through) continue;
                _open.Enqueue(new(i, point, portal.Room == room ? portal.Other : portal.Room, walked, through, portals + 1), (walked, order++));
            }
        }

        Hearing Heard(float distance, float passed, int walls, int portals, Vector3 apparent)
        {
            float reach = noise.Radius * passed;
            float loudness = reach > 0 ? MathF.Max(0, 1 - distance / reach) : 0;
            return new(loudness > 0, distance, loudness, walls) { Portals = portals, Apparent = apparent };
        }
    }

    // The point of an opening closest to the line between two others. The opening is thin along one axis.
    private static Vector3 Through(in Portal portal, Vector3 from, Vector3 to)
    {
        var line = to - from;
        int axis = portal.HalfSize.X <= portal.HalfSize.Y && portal.HalfSize.X <= portal.HalfSize.Z ? 0 : portal.HalfSize.Y <= portal.HalfSize.Z ? 1 : 2;
        float t = line[axis] == 0 ? .5f : Math.Clamp((portal.Center[axis] - from[axis]) / line[axis], 0, 1);
        return Vector3.Min(Vector3.Max(from + line * t, portal.Center - portal.HalfSize), portal.Center + portal.HalfSize);
    }

    // The walls on a straight line. Two rooms side by side have one wall between them.
    private int Walls(Vector3 from, Vector3 to)
    {
        _sides.Clear();
        var line = to - from;
        float length = Length(line);
        foreach (var room in _rooms)
        {
            float enter = 0, exit = 1;
            bool meets = true;
            for (int axis = 0; axis < 3 && meets; axis++)
            {
                if (line[axis] == 0)
                {
                    meets = from[axis] >= room.Min[axis] && from[axis] <= room.Max[axis];
                    continue;
                }
                float a = (room.Min[axis] - from[axis]) / line[axis], b = (room.Max[axis] - from[axis]) / line[axis];
                enter = MathF.Max(enter, MathF.Min(a, b));
                exit = MathF.Min(exit, MathF.Max(a, b));
                meets = enter < exit;
            }
            if (!meets) continue;
            if (enter > 0) _sides.Add(enter * length);
            if (exit < 1) _sides.Add(exit * length);
        }
        _sides.Sort();
        int walls = 0;
        float last = float.NegativeInfinity;
        foreach (float side in _sides)
        {
            if (side - last <= WallThickness) continue;
            walls++;
            last = side;
        }
        // The two ends are in different spaces, so at least one wall is between them.
        return Math.Max(walls, 1);
    }

    private ref Portal At(int portal)
    {
        if (portal < 0 || portal >= _portals.Count) throw new ArgumentOutOfRangeException(nameof(portal));
        return ref CollectionsMarshal.AsSpan(_portals)[portal];
    }

    private static float Share(float value) => value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected a share between 0 and 1.");

    private static float Length(Vector3 v) => MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
}
