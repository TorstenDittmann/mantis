using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Heightmap terrain as a static body without shapes of its own.
public sealed partial class RigidWorld
{
    // Marks a contact with terrain. The rest of the key holds the terrain's body and the other shape. A shape can
    // touch the ground in several directions, so consecutive manifolds may share one key.
    private const ulong GroundKey = 1UL << 63;
    private readonly List<int> _grounds = [];
    private readonly GroundPatch _patch = new();
    private readonly GroundContacts _touching = new();
    // The surface that sleeping bodies were last compared with.
    private long _groundSeen = -1;

    /// <summary>
    /// Add terrain as a static body. Dynamic bodies rest, roll and slide on its triangles and wake when the ground
    /// under them is edited. They also stand on ground whose tile is not resident, because the height function and
    /// the edits define it, so streaming never changes a simulation. Terrain cannot move or change its motion type.
    /// </summary>
    public int AddTerrain(Terrain terrain, float friction = .6f, float restitution = 0)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        if (!float.IsFinite(friction) || friction < 0) throw new ArgumentOutOfRangeException(nameof(friction));
        if (!float.IsFinite(restitution) || restitution is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(restitution));
        int id = FreeBody(0);
        bool reused = id >= 0;
        var body = new Body
        {
            Motion = RigidMotion.Static, Rotation = Quaternion.Identity, Friction = friction, Restitution = restitution,
            Terrain = terrain, FirstPart = reused ? _bodies[id].FirstPart : _parts.Count
        };
        if (reused)
        {
            _bodies[id] = body;
            _removedBodies--;
        }
        else
        {
            id = _bodies.Count;
            _bodies.Add(body);
            _grounds.Add(id);
        }
        _groundSeen = -1;
        return id;
    }

    private Terrain? GroundOf(int id) => _bodies[id] is { Removed: false, Disabled: false } b ? b.Terrain : null;

    // Compare the ground itself and not the edits, so it makes no difference in which order a game restores the
    // terrain and the world, and a restored crater does not wake what already lay in it.
    private void WakeOnChangedGround()
    {
        if (_grounds.Count == 0) return;
        long revision = 0;
        foreach (int id in _grounds) revision += GroundOf(id)?.Revision ?? 0;
        if (revision == _groundSeen) return;
        _groundSeen = revision;
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i] is { Motion: RigidMotion.Dynamic, Sleeping: true, Disabled: false } && GroundUnder(i) != bodies[i].Ground) Wake(ref bodies[i]);
    }

    // A hash of the heights under a body, or zero while it is clear of the ground.
    private ulong GroundUnder(int id)
    {
        if (_grounds.Count == 0) return 0;
        ulong hash = 0;
        var b = _bodies[id];
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain || Linked(ground, id)) continue;
            for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
            {
                var part = _parts[i];
                if (!_patch.Read(terrain, part.Min, part.Max, SpeculativeDistance) || part.Min.Y - SpeculativeDistance > _patch.Highest) continue;
                if (hash == 0) hash = 14695981039346656037;
                hash = (hash ^ (ulong)i) * 1099511628211;
                for (int z = _patch.Z0; z <= _patch.Z1; z++)
                    for (int x = _patch.X0; x <= _patch.X1; x++)
                        hash = (hash ^ BitConverter.SingleToUInt32Bits(_patch.Height(x, z))) * 1099511628211;
            }
        }
        return hash;
    }

    private void CollideGround(float seconds, ref int pairs, ref int deep, ref float penetration)
    {
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain) continue;
            for (int i = 0; i < _parts.Count; i++)
            {
                var part = _parts[i];
                ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[part.Body];
                if (b.Motion != RigidMotion.Dynamic || b.Disabled || Linked(ground, part.Body)) continue;
                ulong key = GroundKey | (ulong)(uint)ground << 32 | (uint)i;
                if (b.Sleeping)
                {
                    if (!_previous.TryGetValue(key, out int old)) continue;
                    pairs++;
                    for (; old < _previousManifoldCount && _previousManifolds[old].Key == key; old++) Carry(old);
                    continue;
                }
                float margin = SpeculativeDistance + Reach(b, seconds);
                if (!_patch.Read(terrain, part.Min, part.Max, margin) || part.Min.Y - margin > _patch.Highest) continue;
                pairs++;
                _touching.Clear();
                int first = _manifoldCount;
                GroundCollision.Collide(part, _patch, margin, _touching);
                for (int m = 0; m < _touching.Count; m++)
                {
                    var found = _touching.Manifold(m, out var normal);
                    foreach (ref readonly var point in found)
                    {
                        penetration = MathF.Max(penetration, -point.Separation);
                        if (point.Separation < -.1f) deep++;
                    }
                    AddManifold(key, ground, part.Body, normal, found, part.Shape.Hull is null);
                }
                ContinueGround(first, key);
            }
        }
    }

    // Take over the impulses of the previous tick. A shape that rocks on uneven ground keeps trading one feature
    // for another beside it, so the nearest point left over continues where the same one is gone.
    private void ContinueGround(int first, ulong key)
    {
        if (first == _manifoldCount || !_previous.TryGetValue(key, out int old)) return;
        int end = old;
        while (end < _previousManifoldCount && _previousManifolds[end].Key == key) end++;
        // A negative mass marks a point that is taken or has found its predecessor. The solver computes it later.
        for (int q = _previousManifolds[old].First; q < _previousManifolds[end - 1].First + _previousManifolds[end - 1].Count; q++) _previousPoints[q].NormalMass = 0;
        for (int pass = 0; pass < 2; pass++)
            for (int i = first; i < _manifoldCount; i++)
            {
                ref readonly var m = ref _manifolds[i];
                for (int k = m.First; k < m.First + m.Count; k++)
                {
                    ref var p = ref _points[k];
                    if (p.NormalMass < 0) continue;
                    float nearest = .1f * .1f;
                    int from = -1, best = -1;
                    for (int o = old; o < end; o++)
                    {
                        ref readonly var before = ref _previousManifolds[o];
                        if (Dot(before.Normal, m.Normal) < .95f) continue;
                        for (int q = before.First; q < before.First + before.Count; q++)
                        {
                            if (_previousPoints[q].NormalMass < 0 || pass == 0 && _previousPoints[q].Id != p.Id) continue;
                            var d = _previousPoints[q].AnchorB - p.AnchorB;
                            if (Dot(d, d) < nearest) (nearest, from, best) = (Dot(d, d), o, q);
                        }
                    }
                    if (best < 0) continue;
                    ref var match = ref _previousPoints[best];
                    ref readonly var source = ref _previousManifolds[from];
                    p.NormalImpulse = match.NormalImpulse;
                    var friction = Scale(source.Tangent1, match.TangentImpulse1) + Scale(source.Tangent2, match.TangentImpulse2);
                    p.TangentImpulse1 = Dot(friction, m.Tangent1);
                    p.TangentImpulse2 = Dot(friction, m.Tangent2);
                    p.NormalMass = match.NormalMass = -1;
                }
            }
    }

    // A lower bound on the distance from a part to terrain. Look farther first, which covers a flight above it in few steps.
    private float GroundSeparation(Terrain terrain, RigidPart part, float travel)
    {
        float near = MathF.Max(terrain.CellSize, travel / 16), far = 4 * near;
        if (!_patch.Read(terrain, part.Min, part.Max, far)) return far;
        float gap = part.Min.Y - _patch.Highest;
        if (gap >= near) return MathF.Min(gap, far);
        return _patch.Read(terrain, part.Min, part.Max, near) ? GroundCollision.Separation(part, _patch, near) : near;
    }

    private void CastGround(Vector3 from, Vector3 to, ref RigidRayHit hit)
    {
        var d = to - from;
        foreach (int ground in _grounds)
            if (GroundOf(ground)?.Cast(from, d, out float fraction, out var normal) == true && fraction < hit.Fraction)
                hit = new(ground, fraction, from + Scale(d, fraction), normal);
    }
}
