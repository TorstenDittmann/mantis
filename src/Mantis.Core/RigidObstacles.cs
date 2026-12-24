using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Keeps the resting bodies of a <see cref="RigidWorld"/> on a <see cref="NavMesh"/>, so agents walk around a crate that
/// fell in their way. A body blocks while it sleeps. It leaves the mesh when something wakes it. Use
/// <see cref="StructureObstacles"/> for the pieces of a <see cref="Structure"/> and exclude them here.
/// </summary>
public sealed class RigidObstacles(NavMesh mesh, RigidWorld world, Func<int, bool>? include = null)
{
    private const float Width = .5f; // A tilted body gets several boxes of this width instead of one large box.

    private struct Entry
    {
        public bool Resting;
        public Vector3 Position;
        public Quaternion Rotation;
        public float Mass;
        public PhysicsBox[] Boxes;
        public int[] Ids;
    }

    private readonly NavMesh _mesh = mesh ?? throw new ArgumentNullException(nameof(mesh));
    private readonly RigidWorld _world = world ?? throw new ArgumentNullException(nameof(world));
    private Entry[] _entries = [];

    /// <summary>The upright boxes around a resting body, for <see cref="CharacterMotor"/>. Empty while it moves.</summary>
    public IReadOnlyList<PhysicsBox> Boxes(int body) =>
        body >= 0 && body < _entries.Length && _entries[body].Resting ? _entries[body].Boxes : [];

    /// <summary>The boxes around every resting body, ordered by body.</summary>
    public IEnumerable<PhysicsBox> AllBoxes => _entries.Where(e => e.Resting).SelectMany(e => e.Boxes);

    /// <summary>Apply what changed since the last call. Call it once per tick after the world steps and before the agents plan.</summary>
    public void Sync()
    {
        int count = _world.BodySlots;
        if (_entries.Length < count) Array.Resize(ref _entries, count);
        for (int i = 0; i < _entries.Length; i++)
        {
            ref var e = ref _entries[i];
            bool rests = i < count && _world.Rests(i) && (include is null || include(i));
            var body = rests ? _world[i] : default;
            if (rests == e.Resting && (!rests || body.Position == e.Position && body.Orientation == e.Rotation && body.Mass == e.Mass)) continue;
            if (e.Resting)
                foreach (int id in e.Ids) _mesh.RemoveObstacle(id);
            e = default;
            if (!rests) continue;
            var boxes = _world.Cover(i, Width);
            e = new() { Resting = true, Position = body.Position, Rotation = body.Orientation, Mass = body.Mass, Boxes = boxes, Ids = [.. boxes.Select(_mesh.AddObstacle)] };
        }
    }

    /// <summary>Take every body off the mesh. The next <see cref="Sync"/> puts them back.</summary>
    public void Clear()
    {
        foreach (var e in _entries)
            if (e.Resting)
                foreach (int id in e.Ids) _mesh.RemoveObstacle(id);
        _entries = [];
    }
}
