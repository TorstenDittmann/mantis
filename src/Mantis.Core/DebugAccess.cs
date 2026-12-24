using System.Numerics;

namespace Mantis.Core;

/// <summary>Hears about every sight and hearing check on its thread. Debug drawing sets one while a game ticks.</summary>
internal interface IPerceptionObserver
{
    void Looked(Vector3 eye, Vector3 forward, SightCone cone, Vector3 target, in Sighting sighting);
    void Listened(Vector3 ear, Noise noise, in Hearing hearing);
}

public static partial class Perception
{
    [ThreadStatic] internal static IPerceptionObserver? Observer;
}

public sealed partial class RigidWorld
{
    /// <summary>The number of shapes on a body. Terrain has none.</summary>
    public int ShapeCount(int body) => Get(body).PartCount;

    /// <summary>One of the shapes that <see cref="Add"/> gave a body, in the same order. Its offset is from the body origin.</summary>
    public RigidShape Shape(int body, int index)
    {
        ref readonly var b = ref Get(body);
        if ((uint)index >= (uint)b.PartCount) throw new ArgumentOutOfRangeException(nameof(index));
        return _parts[b.FirstPart + index].Shape;
    }

    internal bool HasJoint(int id) => !_joints[id].Removed;
}

public sealed partial class NavMesh
{
    // The corners of each cell as last built. Unlike Surfaces this applies no pending change, because the time of a
    // rebuild shows in Version and TilesBuilt, which a game may keep in its state.
    internal IEnumerable<(Vector3 A, Vector3 B, Vector3 C, Vector3 D)> BuiltCells()
    {
        foreach (var tile in _tiles.Values)
            foreach (var c in tile.Cells)
                yield return (At(c, c.X0, c.Z0), At(c, c.X1, c.Z0), At(c, c.X1, c.Z1), At(c, c.X0, c.Z1));

        static Vector3 At(Cell c, float x, float z) => new(x, c.Height(x, z), z);
    }
}
