using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// How the house carries a noise to a vampire. Within a room, walls and pillars dull it. From one room to another it takes the loudest way, through
/// open doors and up or down the stairs, and a shut door lets less than half of it pass. The doors follow the facts of the story, so the
/// rules never depend on what the loudspeakers play.
/// </summary>
internal sealed class Ears
{
    private readonly SoundRooms _rooms = new(); private readonly List<(int Portal, string Fact)> _doors = [];

    public Ears()
    {
        var ids = new Dictionary<string, int>(); foreach (var (name, min, max) in Chambers.Rooms) ids[name] = _rooms.AddRoom(min, max);
        foreach (var way in Chambers.Ways) { int portal = _rooms.AddPortal(way.At, ids[way.Room], way.Other == null ? SoundRooms.Outdoors : ids[way.Other], way.Open); if (way.Fact != null) _doors.Add((portal, way.Fact)); }
    }

    /// <summary>Look which doors stand open. Call it once a tick, before anybody listens.</summary>
    public void Follow(HashSet<string> facts) { foreach (var (portal, fact) in _doors) _rooms.SetOpen(portal, facts.Contains(fact) ? 1 : 0); }

    /// <summary>What an ear gets of a noise. Muffling is the share that passes each wall or pillar within a room.</summary>
    public Hearing Listen(Vector3 ear, Noise noise, ReadOnlySpan<PhysicsBox> solids, float muffling) =>
        _rooms.RoomAt(ear) == _rooms.RoomAt(noise.Position) ? Perception.Listen(ear, noise, solids, muffling) : Perception.Listen(ear, noise, _rooms);
}
