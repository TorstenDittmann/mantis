using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Sweep a sphere of <paramref name="radius"/> from <paramref name="origin"/> along a unit
/// <paramref name="direction"/> and return how far it travels, from 0 to <paramref name="distance"/>,
/// before it touches an obstacle. A <see cref="CameraDirector"/> uses it to keep the camera and its
/// near plane out of walls. Return 0 when the sphere already overlaps an obstacle at the origin.
/// </summary>
public delegate float CameraProbe(Vector3 origin, Vector3 direction, float distance, float radius);

/// <summary>
/// One ray against camera obstacles in world units. Return the hit distance and the surface normal.
/// The normal may face either way.
/// </summary>
public delegate bool CameraRay(Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal);

/// <summary>Ready-made <see cref="CameraProbe"/> adapters for rigid worlds, boxes, meshes, voxels and custom rays.</summary>
public static class CameraProbes
{
    /// <summary>
    /// Sweep the camera sphere through a rigid world at its current poses. Use the filter to pass through
    /// the subject or loose objects. The director supplies a positive radius even when the rig's radius is zero.
    /// </summary>
    public static CameraProbe Rigid(RigidWorld world, RigidFilter? filter = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        return (origin, direction, distance, radius) =>
            world.CastShape(RigidShape.Sphere(radius), origin, origin + direction * distance, out var hit, filter: filter)
                ? hit.Fraction * distance : distance;
    }

    /// <summary>
    /// Axis-aligned boxes, such as the solids a game already passes to <see cref="Physics3D"/>. The sweep
    /// treats each box grown by the radius as solid, so it stops a little early near box corners and never late.
    /// The list is read on every probe, so the game may change it between ticks.
    /// </summary>
    public static CameraProbe Boxes(IReadOnlyList<PhysicsBox> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        return (origin, direction, distance, radius) =>
        {
            float free = distance;
            for (int i = 0; i < boxes.Count; i++)
                free = MathF.Min(free, Sweep(boxes[i], origin, direction, free, radius));
            return free;
        };
    }

    /// <summary>
    /// A triangle mesh in world space, such as a <see cref="MeshCollider"/> built from the level's
    /// collision mesh. See <see cref="Rays"/> for how the sphere is approximated.
    /// </summary>
    public static CameraProbe Mesh(MeshCollider collider)
    {
        ArgumentNullException.ThrowIfNull(collider);
        return Rays((Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal) =>
        {
            bool found = collider.Raycast(origin, direction, distance, out var mesh);
            hit = mesh.Distance;
            normal = mesh.Normal;
            return found;
        });
    }

    /// <summary>The solid cells of a voxel world. See <see cref="Rays"/> for how the sphere is approximated.</summary>
    public static CameraProbe Voxels(VoxelWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return Rays((Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal) =>
        {
            bool found = world.Raycast(origin, direction, distance, out var voxel);
            hit = voxel.Distance;
            normal = voxel.Normal;
            return found;
        });
    }

    /// <summary>
    /// Approximate a sphere sweep with nine parallel rays: one through the center and eight on a ring of
    /// the sphere's radius. Each hit stops the sphere where it would touch the plane of the surface that
    /// was hit. Obstacles thinner than the gap between ring rays (about 0.77 × radius) can slip between them.
    /// </summary>
    public static CameraProbe Rays(CameraRay ray)
    {
        ArgumentNullException.ThrowIfNull(ray);
        return (origin, direction, distance, radius) =>
        {
            var side = Vector3.Normalize(Vector3.Cross(direction, MathF.Abs(direction.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var up = Vector3.Cross(side, direction);
            float free = distance;
            for (int i = 0; i < Ring.Length; i++)
            {
                var start = origin + (side * Ring[i].X + up * Ring[i].Y) * radius;
                if (!ray(start, direction, distance, out float hit, out var normal) || !float.IsFinite(hit)) continue;
                hit = Math.Clamp(hit, 0, distance);
                float stop = hit;
                if (normal.LengthSquared() > 1e-12f)
                {
                    normal = Vector3.Normalize(normal);
                    float facing = Vector3.Dot(direction, normal);
                    if (facing > 0) { normal = -normal; facing = -facing; }
                    // The center stops one radius in front of the plane through the hit point. When the
                    // center starts beside that plane rather than in front of it, as in a doorway whose
                    // wall faces lie level with the camera, the ring ray's own hit is the contact.
                    float ahead = Vector3.Dot(origin - (start + direction * hit), normal);
                    if (facing < -1e-3f && ahead >= radius)
                        stop = MathF.Min(hit, (radius - ahead) / facing);
                }
                free = MathF.Min(free, MathF.Max(0, stop));
            }
            return free;
        };
    }

    /// <summary>Use the shortest free distance of several probes.</summary>
    public static CameraProbe Combine(params CameraProbe[] probes)
    {
        ArgumentNullException.ThrowIfNull(probes);
        var copy = probes.ToArray();
        foreach (var probe in copy) ArgumentNullException.ThrowIfNull(probe, nameof(probes));
        return (origin, direction, distance, radius) =>
        {
            float free = distance;
            foreach (var probe in copy) free = MathF.Min(free, probe(origin, direction, free, radius));
            return free;
        };
    }

    // Center, then eight points on the unit circle.
    private static readonly Vector2[] Ring =
    [
        Vector2.Zero, new(1, 0), new(.70710677f, .70710677f), new(0, 1), new(-.70710677f, .70710677f),
        new(-1, 0), new(-.70710677f, -.70710677f), new(0, -1), new(.70710677f, -.70710677f)
    ];

    /// <summary>Distance along the ray to the box grown by radius, or the full distance when it misses.</summary>
    internal static float Sweep(PhysicsBox box, Vector3 origin, Vector3 direction, float distance, float radius)
    {
        var min = box.Min - new Vector3(radius);
        var max = box.Max + new Vector3(radius);
        float enter = 0, exit = distance;
        for (int axis = 0; axis < 3; axis++)
        {
            float o = origin[axis], d = direction[axis], lo = min[axis], hi = max[axis];
            if (MathF.Abs(d) < 1e-9f)
            {
                if (o <= lo || o >= hi) return distance;
                continue;
            }
            float a = (lo - o) / d, b = (hi - o) / d;
            if (a > b) (a, b) = (b, a);
            enter = MathF.Max(enter, a);
            exit = MathF.Min(exit, b);
            if (enter > exit) return distance;
        }
        return enter;
    }
}
