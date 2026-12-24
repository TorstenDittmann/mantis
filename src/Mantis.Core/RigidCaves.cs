using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Sculpted ground as a static body without shapes of its own. Each chunk acts like a static triangle mesh that knows the
// triangles across its border, and the samples tell what lies inside the ground.
public sealed partial class RigidWorld
{
    private readonly List<int> _caves = [];
    // Chunks as parts, and the ones near the shape that is looked at.
    private readonly Dictionary<(int Body, GroundChunk Chunk), RigidPart> _caveParts = [];
    private readonly List<RigidPart> _caveNear = [];
    private int[] _caveTriangles = new int[32];

    /// <summary>
    /// Add sculpted ground as a static body. Dynamic bodies rest, roll and slide on its triangles, inside caves too, and wake when
    /// the ground around them is dug up or filled. What gets buried is pushed out. All of this also works where no chunk is resident,
    /// so streaming never changes a simulation. The ground cannot move or change its motion type.
    /// </summary>
    public int AddGround(SculptedGround ground, float friction = .6f, float restitution = 0)
    {
        ArgumentNullException.ThrowIfNull(ground);
        return AddSurface(new() { Sculpted = ground, Friction = friction, Restitution = restitution }, _caves);
    }

    // A static body whose surface is not made of shapes.
    private int AddSurface(Body body, List<int> surfaces)
    {
        if (!float.IsFinite(body.Friction) || body.Friction < 0) throw new ArgumentOutOfRangeException("friction");
        if (!float.IsFinite(body.Restitution) || body.Restitution is < 0 or > 1) throw new ArgumentOutOfRangeException("restitution");
        int id = FreeBody(0);
        bool reused = id >= 0;
        body.Motion = RigidMotion.Static;
        body.Rotation = Quaternion.Identity;
        body.FirstPart = reused ? _bodies[id].FirstPart : _parts.Count;
        if (reused)
        {
            _bodies[id] = body;
            _removedBodies--;
        }
        else
        {
            id = _bodies.Count;
            _bodies.Add(body);
        }
        // A slot may have held the other kind of ground before.
        int at = surfaces.BinarySearch(id);
        if (at < 0) surfaces.Insert(~at, id);
        _groundSeen = -1;
        return id;
    }

    private SculptedGround? CaveOf(int id) => _bodies[id] is { Removed: false, Disabled: false } b ? b.Sculpted : null;

    // The chunks with a surface that a box may touch, in a fixed order. The next call reuses the list.
    private List<RigidPart> Caves(int id, SculptedGround ground, Vector3 min, Vector3 max)
    {
        _caveNear.Clear();
        float width = ground.ChunkSize;
        // Triangles can lie exactly on the border of the chunk before.
        const float room = 1e-3f;
        int x0 = At(min.X - room), y0 = At(min.Y - room), z0 = At(min.Z - room), x1 = At(max.X + room), y1 = At(max.Y + room), z1 = At(max.Z + room);
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var chunk = new GroundChunk(x, y, z);
                    if (ground.Surface(chunk) is not { } mesh) continue;
                    if (!_caveParts.TryGetValue((id, chunk), out var part) || part.Shape.Mesh != mesh)
                    {
                        // Parts of chunks that are gone or have changed. Nothing depends on which ones are kept.
                        if (_caveParts.Count >= 4096) _caveParts.Clear();
                        var shape = RigidShape.Triangles(mesh);
                        _caveParts[(id, chunk)] = part = new() { Shape = shape, Body = id, LocalPosition = shape.Position, LocalRotation = shape.Rotation };
                        part.Pose(Vector3.Zero, Quaternion.Identity);
                    }
                    if (!Apart(part, min, max)) _caveNear.Add(part);
                }
        return _caveNear;

        int At(float v) => (int)MathF.Floor(Math.Clamp(v, -SculptedGround.MaxExtent, SculptedGround.MaxExtent) / width);
    }

    // How a point in solid ground gets out. The depth is negative.
    private bool Buried(int cave, SculptedGround ground, Vector3 p, out float depth, out Vector3 way)
    {
        (depth, way) = (0, default);
        const float edge = SculptedGround.MaxExtent * .99f;
        if (!(MathF.Abs(p.X) < edge && MathF.Abs(p.Y) < edge && MathF.Abs(p.Z) < edge) || (depth = ground.Distance(p)) >= 0) return false;
        // Triangles cut a little off the bumps between the samples and fill a little of the hollows. Near them their own side counts.
        if (depth > -ground.CellSize)
        {
            var room = new Vector3(ground.CellSize);
            float nearest = float.PositiveInfinity, facing = 0;
            foreach (var chunk in Caves(cave, ground, p - room, p + room))
                foreach (int index in MeshCollision.Near(chunk, p - room, p + room, ref _caveTriangles))
                {
                    var t = new MeshTriangle(chunk, index);
                    var off = p - GroundCollision.Closest(t.A, t.B, t.C, t.Normal, p, out _);
                    float square = Dot(off, off), side = Dot(off, t.Normal);
                    // Triangles that share the nearest edge are equally far away, and the one that looks straight at the point knows best.
                    if (square > nearest + 1e-9f || square > nearest - 1e-9f && MathF.Abs(side) <= MathF.Abs(facing)) continue;
                    (nearest, facing) = (MathF.Min(square, nearest), side);
                    way = square > 1e-8f ? Scale(-off, 1 / MathF.Sqrt(square)) : t.Normal;
                }
            if (!float.IsPositiveInfinity(nearest))
            {
                if (facing >= 0) return false;
                depth = -MathF.Sqrt(nearest);
                return true;
            }
        }
        // The samples below the surface do not tell the way: a hole that was filled again leaves small distances where its walls were.
        // Where no air is near, up is as good as any.
        var air = ground.NearestAir(p);
        way = air == null ? Vector3.UnitY : Normalize(air.Value - p);
        if (air != null) depth = MathF.Min(depth, -MathF.Max(Length(air.Value - p) - ground.CellSize, .5f * ground.CellSize));
        return true;
    }

    // Add the ground around a body to a hash, or return false when none is near.
    private bool CavesUnder(int id, ref Fnv hash)
    {
        bool touches = false;
        var b = _bodies[id];
        foreach (int cave in _caves)
        {
            if (CaveOf(cave) is not { } ground || Linked(cave, id)) continue;
            for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
            {
                var part = _parts[i];
                touches |= CaveUnder(cave, ground, part.Min, part.Max, (ulong)i, ref hash);
            }
        }
        return touches;
    }

    private bool CaveUnder(int cave, SculptedGround ground, Vector3 min, Vector3 max, ulong key, ref Fnv hash)
    {
        var room = new Vector3(SpeculativeDistance);
        if (Caves(cave, ground, min - room, max + room).Count == 0 && !ground.IsSolid(Scale(min + max, .5f))) return false;
        hash.Add(key);
        int x0 = Low(min.X), y0 = Low(min.Y), z0 = Low(min.Z), x1 = High(max.X), y1 = High(max.Y), z1 = High(max.Z);
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) hash.Add((ushort)ground.Sample(x, y, z).Distance);
        return true;

        int Low(float v) => (int)MathF.Floor((v - SpeculativeDistance) / ground.CellSize);
        int High(float v) => (int)MathF.Ceiling((v + SpeculativeDistance) / ground.CellSize);
    }

    private void CollideCaves(float seconds, ref int pairs, ref int deep, ref float penetration)
    {
        foreach (int cave in _caves)
        {
            if (CaveOf(cave) is not { } ground) continue;
            for (int i = 0; i < _parts.Count; i++)
            {
                var part = _parts[i];
                ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[part.Body];
                if (b.Motion != RigidMotion.Dynamic || b.Disabled || Linked(cave, part.Body)) continue;
                ulong key = GroundKey | (ulong)(uint)cave << 32 | (uint)i;
                if (b.Sleeping)
                {
                    if (!_previous.TryGetValue(key, out int old)) continue;
                    pairs++;
                    for (; old < _previousManifoldCount && _previousManifolds[old].Key == key; old++) Carry(old);
                    continue;
                }
                TouchCave(cave, ground, part, SpeculativeDistance + Reach(b, seconds), .5f * b.MinExtent, _touching);
                if (_touching.Count == 0) continue;
                pairs++;
                int first = _manifoldCount;
                for (int m = 0; m < _touching.Count; m++)
                {
                    var found = _touching.Manifold(m, out var normal);
                    foreach (ref readonly var point in found)
                    {
                        penetration = MathF.Max(penetration, -point.Separation);
                        if (point.Separation < -.1f) deep++;
                    }
                    AddManifold(key, cave, part.Body, normal, found, part.Round);
                }
                ContinueGround(first, key);
            }
        }
    }

    // Where a part touches sculpted ground. A part whose middle is buried gets one contact that leads out.
    private void TouchCave(int cave, SculptedGround ground, RigidPart part, float margin, float inner, GroundContacts touching)
    {
        touching.Clear();
        if (Buried(cave, ground, part.Centroid, out float depth, out var way))
        {
            // The triangles face the other way here.
            touching.Add(way, new() { Position = part.Centroid, Separation = depth - inner, Id = uint.MaxValue });
            return;
        }
        var grow = new Vector3(margin);
        foreach (var chunk in Caves(cave, ground, part.Min - grow, part.Max + grow)) MeshCollision.Collide(part, chunk, margin, touching);
    }

    // A lower bound on the distance from a part to the ground.
    private float CaveSeparation(int cave, SculptedGround ground, RigidPart part, float enough)
    {
        if (Buried(cave, ground, part.Centroid, out float least, out _)) return least;
        least = enough;
        var grow = new Vector3(MathF.Max(enough, 0));
        foreach (var chunk in Caves(cave, ground, part.Min - grow, part.Max + grow)) least = MathF.Min(least, MeshCollision.Separation(part, chunk, least));
        return least;
    }

    private bool CastOntoCaves(RigidPart asked, int cave, SculptedGround ground, Vector3 d, out RigidRayHit hit)
    {
        hit = new(cave, 1, default, default);
        if (Buried(cave, ground, asked.Centroid, out _, out var way))
        {
            if (Dot(way, d) >= 0) return false;
            hit = new(cave, 0, asked.Centroid, way);
            return true;
        }
        bool any = false;
        var grow = new Vector3(LinearSlop);
        foreach (var chunk in Caves(cave, ground, Vector3.Min(asked.Min, asked.Min + d) - grow, Vector3.Max(asked.Max, asked.Max + d) + grow))
        {
            if (!CastOntoMesh(asked, chunk, d, out var found) || any && found.Fraction >= hit.Fraction) continue;
            (any, hit) = (true, found with { Body = cave });
        }
        return any;
    }

    private bool RayIntoCaves(int cave, Vector3 from, Vector3 d, out RigidRayHit hit)
    {
        hit = default;
        if (CaveOf(cave) is not { } ground || !ground.Cast(from, d, false, out float t, out var normal)) return false;
        hit = new(cave, t, from + Scale(d, t), normal);
        return true;
    }
}
