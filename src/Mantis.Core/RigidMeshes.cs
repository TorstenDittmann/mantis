using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Contacts with triangle meshes, which can push a shape in several directions at once.
public sealed partial class RigidWorld
{
    // Next to GroundKey it marks a contact with a mesh. The rest of the key holds the mesh's part and the other one.
    private const ulong MeshKey = GroundKey | 1UL << 62;

    private ulong MeshContact(int partA, int partB) => _parts[partA].Shape.Mesh is not null
        ? MeshKey | (ulong)(uint)partA << 32 | (uint)partB : MeshKey | (ulong)(uint)partB << 32 | (uint)partA;

    private void CollideMesh(ulong key, float margin, ref int deep, ref float penetration)
    {
        RigidPart mesh = _parts[(int)(key >> 32 & 0x3FFF_FFFF)], part = _parts[(int)(uint)key];
        _touching.Clear();
        MeshCollision.Collide(part, mesh, margin, _touching);
        int first = _manifoldCount;
        for (int m = 0; m < _touching.Count; m++)
        {
            var found = _touching.Manifold(m, out var normal);
            foreach (ref readonly var point in found)
            {
                penetration = MathF.Max(penetration, -point.Separation);
                if (point.Separation < -.1f) deep++;
            }
            AddManifold(key, mesh.Body, part.Body, normal, found, part.Round);
        }
        ContinueGround(first, key);
    }
}
