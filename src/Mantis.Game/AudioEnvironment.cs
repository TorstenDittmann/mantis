using System.Numerics;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>How a space sounds: the settings its <see cref="Reverb"/> takes while the listener is inside.</summary>
public readonly record struct RoomAcoustics(float RoomSize, float Damping, float Wet)
{
    /// <summary>Open air: a faint, short reflection from the ground and nearby walls.</summary>
    public static RoomAcoustics Outdoors => new(.2f, .7f, .04f);
    /// <summary>A small furnished room with a short, dull tail.</summary>
    public static RoomAcoustics Room => new(.45f, .6f, .18f);
    /// <summary>A stone hall, church or hangar with a long, bright tail.</summary>
    public static RoomAcoustics Hall => new(.9f, .25f, .42f);

    internal RoomAcoustics Checked() =>
        RoomSize is >= 0 and <= 1 && Damping is >= 0 and <= 1 && Wet is >= 0 and <= 1 ? this
            : throw new ArgumentOutOfRangeException(nameof(RoomAcoustics), "Room size, damping and wet must be between 0 and 1.");

    internal RoomAcoustics Add(RoomAcoustics other, float weight) =>
        new(RoomSize + other.RoomSize * weight, Damping + other.Damping * weight, Wet + other.Wet * weight);
}

/// <summary>An axis-aligned space with its own acoustics, added with <see cref="AudioEnvironment.AddRoom"/>.</summary>
public sealed class AcousticRoom
{
    internal AcousticRoom(string name, int index, Vector3 min, Vector3 max, RoomAcoustics acoustics)
    {
        Name = name;
        Index = index;
        Min = min;
        Max = max;
        Acoustics = acoustics;
    }

    public string Name { get; }
    internal int Index { get; }
    public Vector3 Min { get; }
    public Vector3 Max { get; }
    public RoomAcoustics Acoustics { get; }

    public bool Contains(Vector3 point) =>
        point.X >= Min.X && point.X <= Max.X && point.Y >= Min.Y && point.Y <= Max.Y && point.Z >= Min.Z && point.Z <= Max.Z;

    /// <summary>
    /// Distance from the point to the nearest wall: positive inside, negative outside. Walls are the four sides.
    /// The floor and ceiling bound the room but do not count, so a listener standing on the floor is still deep inside.
    /// </summary>
    public float Depth(Vector3 point)
    {
        var inside = Vector3.Min(point - Min, Max - point);
        if (inside.X >= 0 && inside.Y >= 0 && inside.Z >= 0) return MathF.Min(inside.X, inside.Z);
        return -Vector3.Max(Vector3.Zero, -inside).Length();
    }

    internal float Volume => (Max.X - Min.X) * (Max.Y - Min.Y) * (Max.Z - Min.Z);
}

/// <summary>
/// An opening between a room and its neighbor or the outdoors, such as a door, window or archway. Sound
/// passes through it in proportion to <see cref="Open"/>.
/// </summary>
public sealed class AcousticPortal
{
    private readonly SoundRooms _sound;
    private readonly int _id;

    internal AcousticPortal(string name, Vector3 position, AcousticRoom room, AcousticRoom? other, SoundRooms sound, int id)
    {
        (_sound, _id) = (sound, id);
        Name = name;
        Position = position;
        Room = room;
        Other = other;
    }

    public string Name { get; }
    /// <summary>The center of the opening. Sound heard through the portal arrives from here.</summary>
    public Vector3 Position { get; }
    public AcousticRoom Room { get; }
    /// <summary>The room on the other side, or null for the outdoors.</summary>
    public AcousticRoom? Other { get; }

    /// <summary>How far the portal is open, from 0, shut, to 1. Set it from game state, such as a door's swing.</summary>
    public float Open
    {
        get => _sound.Open(_id);
        set => _sound.SetOpen(_id, value);
    }

    internal bool Joins(AcousticRoom? room) => ReferenceEquals(Room, room) || ReferenceEquals(Other, room);
    internal AcousticRoom? Across(AcousticRoom? room) => ReferenceEquals(Room, room) ? Other : Room;
}

/// <summary>Where and how a sound reaches the listener once rooms and portals are considered.</summary>
public readonly record struct AcousticPath(AcousticRoom? SourceRoom, AcousticRoom? ListenerRoom, int Portals,
    float Transmission, float Distance, float Occlusion);

/// <summary>
/// Rooms, the portals between them and an acoustics bus whose <see cref="Reverb"/> follows the listener.
/// <see cref="Update"/> blends the reverb between the rooms around the listener, so walking from outdoors
/// into a hall grows the tail across <see cref="Blend"/> units instead of switching it at the wall.
/// <see cref="Place"/> rewrites a positioned sound for the listener: a source in another room is occluded by
/// the walls, and through an open portal it is heard from the portal's direction at the length of the path
/// around the walls. Everything here is a function of the rooms, the portals' openness and the positions, so
/// set them from game state in a tick and replays send the same commands.
/// </summary>
public sealed class AudioEnvironment
{
    public const int MaxRooms = 32, MaxPortals = 64;
    private const int MaxHops = 3;
    private readonly List<AcousticRoom> _rooms = [];
    private readonly List<AcousticPortal> _portals = [];
    private RoomAcoustics _outdoors = RoomAcoustics.Outdoors;
    private float _blend = 1.5f, _wall = 1, _portalLoss = .15f;

    /// <summary>Add a bus named <paramref name="bus"/> with a <see cref="Reverb"/>, feeding output or the effects group's bus.</summary>
    public AudioEnvironment(AudioMixer mixer, string bus = "acoustics", AudioBus? output = null)
    {
        ArgumentNullException.ThrowIfNull(mixer);
        Bus = mixer.AddBus(bus, output ?? mixer.Bus(AudioGroup.Effects));
        Reverb = new Reverb { RoomSize = _outdoors.RoomSize, Damping = _outdoors.Damping, Wet = _outdoors.Wet };
        Bus.Effects.Add(Reverb);
    }

    /// <summary>The bus that <see cref="Place"/> routes sounds to. Add effects after the reverb if needed.</summary>
    public AudioBus Bus { get; }
    public Reverb Reverb { get; }
    public IReadOnlyList<AcousticRoom> Rooms => _rooms;
    public IReadOnlyList<AcousticPortal> Portals => _portals;

    /// <summary>
    /// The same rooms and portals for the ears of an AI. Pass it to <see cref="Perception.Listen(Vector3, Noise, SoundRooms)"/>,
    /// so guards hear what the player's speakers would play.
    /// </summary>
    public SoundRooms Sound { get; } = new();

    /// <summary>The acoustics outside every room. Defaults to <see cref="RoomAcoustics.Outdoors"/>.</summary>
    public RoomAcoustics Outdoors
    {
        get => _outdoors;
        set => _outdoors = value.Checked();
    }

    /// <summary>Units across a wall over which the reverb moves from one space to the next. Defaults to 1.5.</summary>
    public float Blend
    {
        get => _blend;
        set => _blend = float.IsFinite(value) && value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Occlusion of a sound with no open path to the listener, from 0 to 1. Defaults to 1.</summary>
    public float WallOcclusion
    {
        get => _wall;
        set => _wall = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>Occlusion added by each fully open portal on the path, from 0 to 1. Defaults to 0.15.</summary>
    public float PortalLoss
    {
        get => _portalLoss;
        set => _portalLoss = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    /// <summary>The reverb settings applied by the last <see cref="Update"/>.</summary>
    public RoomAcoustics Current { get; private set; } = RoomAcoustics.Outdoors;

    public AcousticRoom AddRoom(string name, Vector3 min, Vector3 max, RoomAcoustics acoustics)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        if (!(Finite(min) && Finite(max) && min.X < max.X && min.Y < max.Y && min.Z < max.Z))
            throw new ArgumentException("Expected finite bounds with min below max on every axis.");
        if (_rooms.Any(r => r.Name == name)) throw new ArgumentException($"Room '{name}' already exists.", nameof(name));
        if (_rooms.Count == MaxRooms) throw new InvalidOperationException($"At most {MaxRooms} rooms.");
        var room = new AcousticRoom(name, _rooms.Count, min, max, acoustics.Checked());
        _rooms.Add(room);
        Sound.AddRoom(min, max);
        return room;
    }

    /// <summary>Add an opening at position between room and other, or the outdoors when other is null.</summary>
    public AcousticPortal AddPortal(string name, Vector3 position, AcousticRoom room, AcousticRoom? other = null, float open = 1)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(room);
        if (!Finite(position)) throw new ArgumentException("Expected a finite position.", nameof(position));
        if (!_rooms.Contains(room) || other != null && !_rooms.Contains(other))
            throw new ArgumentException("Portals join rooms of this environment.");
        if (ReferenceEquals(room, other)) throw new ArgumentException("A portal joins two different spaces.");
        if (_portals.Any(p => p.Name == name)) throw new ArgumentException($"Portal '{name}' already exists.", nameof(name));
        if (_portals.Count == MaxPortals) throw new InvalidOperationException($"At most {MaxPortals} portals.");
        var portal = new AcousticPortal(name, position, room, other, Sound,
            Sound.AddPortal(position, room.Index, other?.Index ?? SoundRooms.Outdoors, open));
        _portals.Add(portal);
        return portal;
    }

    /// <summary>The smallest room containing the point, or null outdoors.</summary>
    public AcousticRoom? RoomAt(Vector3 point)
    {
        AcousticRoom? best = null;
        foreach (var room in _rooms)
            if (room.Contains(point) && (best == null || room.Volume < best.Volume)) best = room;
        return best;
    }

    /// <summary>
    /// Blend the reverb for a listener at this position. Each room within half of <see cref="Blend"/> of its walls
    /// weighs in by how deep the listener stands, and the outdoors takes what is left. Call it once per tick.
    /// </summary>
    public RoomAcoustics Update(Vector3 listener)
    {
        if (!Finite(listener)) throw new ArgumentException("Expected a finite position.", nameof(listener));
        float total = 0;
        var sum = default(RoomAcoustics);
        AcousticRoom? inner = RoomAt(listener);
        foreach (var room in _rooms)
        {
            // A room inside the listener's room counts only near its walls, and the outer room gives way to it.
            float w = Smooth(room.Depth(listener) / _blend + .5f);
            if (w <= 0) continue;
            if (inner != null && !ReferenceEquals(room, inner) && room.Contains(inner.Min) && room.Contains(inner.Max))
                w *= 1 - Smooth(inner.Depth(listener) / _blend + .5f);
            sum = sum.Add(room.Acoustics, w);
            total += w;
        }
        if (total < 1) sum = sum.Add(_outdoors, 1 - total);
        else sum = default(RoomAcoustics).Add(sum, 1 / total);
        Current = new(Math.Clamp(sum.RoomSize, 0, 1), Math.Clamp(sum.Damping, 0, 1), Math.Clamp(sum.Wet, 0, 1));
        Reverb.RoomSize = Current.RoomSize;
        Reverb.Damping = Current.Damping;
        Reverb.Wet = Current.Wet;
        return Current;
    }

    /// <summary>
    /// The path from a source to the listener: the portals it crosses, how much passes through them, the
    /// distance around the walls and the resulting occlusion.
    /// </summary>
    public AcousticPath Trace(Vector3 source, Vector3 listener) => Trace(source, listener, out _);

    private AcousticPath Trace(Vector3 source, Vector3 listener, out AcousticPortal? first)
    {
        if (!Finite(source) || !Finite(listener)) throw new ArgumentException("Expected finite positions.");
        var from = RoomAt(source);
        var to = RoomAt(listener);
        first = null;
        float straight = Vector3.Distance(source, listener);
        if (ReferenceEquals(from, to)) return new(from, to, 0, 1, straight, 0);

        // Search paths of up to three portals from the listener's room. Keep the most open, then the shortest.
        Span<int> path = stackalloc int[MaxHops];
        float bestOpen = 0, bestLength = float.PositiveInfinity;
        int bestHops = 0;
        AcousticPortal? bestFirst = null;
        void Search(AcousticRoom? room, Vector3 at, int depth, float open, float length, Span<int> used)
        {
            for (int i = 0; i < _portals.Count; i++)
            {
                var portal = _portals[i];
                if (!portal.Joins(room) || used[..depth].Contains(i)) continue;
                float through = open * portal.Open;
                if (through <= 0) continue;
                float walked = length + Vector3.Distance(at, portal.Position);
                var next = portal.Across(room);
                used[depth] = i;
                if (ReferenceEquals(next, from))
                {
                    float total = walked + Vector3.Distance(portal.Position, source);
                    if (through > bestOpen + 1e-6f || MathF.Abs(through - bestOpen) <= 1e-6f && total < bestLength)
                    {
                        (bestOpen, bestLength, bestHops) = (through, total, depth + 1);
                        bestFirst = _portals[used[0]];
                    }
                }
                else if (depth + 1 < MaxHops) Search(next, portal.Position, depth + 1, through, walked, used);
            }
        }
        Search(to, listener, 0, 1, 0, path);
        first = bestFirst;
        float occlusion = float.Lerp(_wall, MathF.Min(1, bestHops * _portalLoss), bestOpen);
        float distance = bestOpen > 0 ? float.Lerp(straight, bestLength, bestOpen) : straight;
        return new(from, to, bestHops, bestOpen, distance, occlusion);
    }

    /// <summary>
    /// Rewrite a sound for the listener. A positioned sound in another space gains occlusion from the walls
    /// and, through open portals, moves to arrive from the nearest portal at the length of the path. The
    /// stronger of its own and the computed occlusion applies. Sounds without a bus go to <see cref="Bus"/>,
    /// and sounds without a position pass through unchanged.
    /// </summary>
    public SpatialSound Place(SpatialSound sound, Vector3 listener)
    {
        if (sound.Position is not { } source) return sound;
        var trace = Trace(source, listener, out var first);
        var placed = sound with { Bus = sound.Bus ?? Bus.Name, Occlusion = MathF.Max(sound.Occlusion, trace.Occlusion) };
        if (first == null || trace.Transmission <= 0) return placed;
        // Turn the source toward the portal and push it out to the length of the path around the walls.
        var direct = source - listener;
        var portal = first.Position - listener;
        var toward = Direction(direct, portal);
        var through = Direction(portal, direct);
        var heard = Vector3.Lerp(toward, through, trace.Transmission);
        heard = heard.LengthSquared() > 1e-8f ? Vector3.Normalize(heard) : through;
        return placed with { Position = listener + heard * MathF.Max(trace.Distance, 1e-3f) };
    }

    private static Vector3 Direction(Vector3 v, Vector3 fallback) =>
        v.LengthSquared() > 1e-8f ? Vector3.Normalize(v) : fallback.LengthSquared() > 1e-8f ? Vector3.Normalize(fallback) : Vector3.UnitZ;

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
