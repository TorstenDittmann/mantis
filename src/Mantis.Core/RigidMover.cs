using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// What an upright character sees of the world. Bodies lighter than Light neither block nor carry it.
internal readonly record struct MoverView(RigidFilter See, int Self, float Light)
{
    public int Skip { get; init; } = -1;
}

// The nearest places of a character and one surface. The normal points toward the character.
internal readonly record struct MoverContact(int Body, float Time, float Gap, Vector3 Point, Vector3 Normal);

// Casts and distances for CharacterCapsule. They use the true distance to every triangle, so nothing has to guess which
// seams between triangles or bodies are real: a character that keeps a small gap to a floor never touches its seams.
public sealed partial class RigidWorld
{
    // A touch from behind a triangle does not count. This much is rounding.
    private const float Behind = -1e-3f;
    // Cores nearer than this cross.
    private const float Crossed = 1e-4f;
    private readonly GroundPatch _moverPatch = new();
    private int[] _moverNear = new int[32];

    private bool Blocks(in MoverView view, int id)
    {
        if (id == view.Self || id == view.Skip || !Sees(view.See, id)) return false;
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        return b.Motion != RigidMotion.Dynamic || b.Mass >= view.Light;
    }

    /// <summary>Move a core with a radius along a vector up to the first surface that it comes closer to.</summary>
    internal bool CastMover(ReadOnlySpan<Vector3> core, float radius, Vector3 d, in MoverView view, out MoverContact hit)
    {
        var (min, max) = Bounds(core, radius);
        (min, max) = (Vector3.Min(min, min + d), Vector3.Max(max, max + d));
        float limit = 1;
        hit = new(-1, 1, 0, default, default);
        Span<Vector3> corners = stackalloc Vector3[3];
        foreach (int i in Near(min, max))
        {
            var part = _parts[i];
            if (Apart(part, min, max) || !Blocks(view, part.Body)) continue;
            if (part.Shape.Mesh is null)
            {
                if (!RigidDistance.Cast(part.Points, core, part.Shape.Radius + radius, d, limit, out float t, out var at) ||
                    at.Normal == Vector3.Zero || t >= limit && hit.Body >= 0) continue;
                limit = t;
                hit = new(part.Body, t, at.Distance - part.Shape.Radius - radius, at.OnA + Scale(at.Normal, part.Shape.Radius), at.Normal);
                continue;
            }
            foreach (int index in MeshCollision.Near(part, min, max, ref _moverNear))
            {
                var t = new MeshTriangle(part, index);
                (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                CastOnto(corners, t.Normal, part.Body, core, radius, d, ref limit, ref hit);
            }
        }
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain || !Blocks(view, ground) || !_moverPatch.Read(terrain, min, max, LinearSlop) || min.Y > _moverPatch.Highest) continue;
            for (int z = _moverPatch.Z0; z < _moverPatch.Z1; z++)
                for (int x = _moverPatch.X0; x < _moverPatch.X1; x++)
                    for (int side = 0; side < 2; side++)
                    {
                        var t = new GroundTriangle(_moverPatch, x, z, side == 0);
                        (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                        CastOnto(corners, t.Normal, ground, core, radius, d, ref limit, ref hit);
                    }
        }
        foreach (int cave in _caves)
        {
            if (CaveOf(cave) is not { } sculpted || !Blocks(view, cave)) continue;
            foreach (var chunk in Caves(cave, sculpted, min, max))
                foreach (int index in MeshCollision.Near(chunk, min, max, ref _moverNear))
                {
                    var t = new MeshTriangle(chunk, index);
                    (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                    CastOnto(corners, t.Normal, cave, core, radius, d, ref limit, ref hit);
                }
        }
        return hit.Body >= 0;
    }

    private static void CastOnto(ReadOnlySpan<Vector3> corners, Vector3 normal, int body, ReadOnlySpan<Vector3> core, float radius, Vector3 d, ref float limit, ref MoverContact hit)
    {
        // Skip triangles that the core sees from behind or stays away from all the way.
        float least = float.PositiveInfinity, most = float.NegativeInfinity, along = Dot(normal, d);
        foreach (var p in core)
        {
            float height = Dot(normal, p - corners[0]);
            least = MathF.Min(least, height);
            most = MathF.Max(most, height);
        }
        if (least + MathF.Min(along, 0) > radius + LinearSlop || most + MathF.Max(along, 0) < -LinearSlop) return;
        if (!RigidDistance.Cast(corners, core, radius, d, limit, out float t, out var at) || at.Normal == Vector3.Zero ||
            Dot(normal, at.Normal) < Behind || t >= limit && hit.Body >= 0) return;
        limit = t;
        hit = new(body, t, at.Distance - radius, at.OnA, at.Normal);
    }

    /// <summary>List every surface nearer to a core than its radius and a margin.</summary>
    internal void TouchMover(ReadOnlySpan<Vector3> core, float radius, float margin, in MoverView view, List<MoverContact> touches)
    {
        touches.Clear();
        float reach = radius + margin;
        var (min, max) = Bounds(core, reach);
        Span<Vector3> corners = stackalloc Vector3[3];
        foreach (int i in Near(min, max))
        {
            var part = _parts[i];
            if (Apart(part, min, max) || !Blocks(view, part.Body)) continue;
            if (part.Shape.Mesh is null)
            {
                float own = part.Shape.Radius;
                var at = RigidDistance.Between(part.Points, core);
                if (at.Normal != Vector3.Zero && at.Distance > Crossed || part.Shape.Hull is null)
                {
                    var normal = at.Normal == Vector3.Zero ? Vector3.UnitY : at.Normal;
                    if (at.Distance - own <= reach) touches.Add(new(part.Body, 0, at.Distance - own - radius, at.OnA + Scale(normal, own), normal));
                    continue;
                }
                float depth = CapsuleCollision.Depth(core, part, out var way, out var surface);
                touches.Add(new(part.Body, 0, depth - radius, surface, way));
                continue;
            }
            foreach (int index in MeshCollision.Near(part, min, max, ref _moverNear))
            {
                var t = new MeshTriangle(part, index);
                (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                Touch(corners, t.Normal, part.Body, core, radius, margin, touches);
            }
        }
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain || !Blocks(view, ground) || !_moverPatch.Read(terrain, min, max, LinearSlop) || min.Y > _moverPatch.Highest) continue;
            // Ground is solid all the way down.
            var foot = core[0];
            float under = _moverPatch.HeightUnder(foot) - foot.Y;
            if (under > 0 && MathF.Abs(foot.X) < terrain.Limit * terrain.CellSize && MathF.Abs(foot.Z) < terrain.Limit * terrain.CellSize)
            {
                touches.Add(new(ground, 0, -under - radius, foot + new Vector3(0, under, 0), Vector3.UnitY));
                continue;
            }
            for (int z = _moverPatch.Z0; z < _moverPatch.Z1; z++)
                for (int x = _moverPatch.X0; x < _moverPatch.X1; x++)
                    for (int side = 0; side < 2; side++)
                    {
                        var t = new GroundTriangle(_moverPatch, x, z, side == 0);
                        (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                        Touch(corners, t.Normal, ground, core, radius, margin, touches);
                    }
        }
        foreach (int cave in _caves)
        {
            if (CaveOf(cave) is not { } sculpted || !Blocks(view, cave)) continue;
            // Ground that was filled up around the character pushes it out.
            bool buried = false;
            foreach (var p in core)
            {
                if (!Buried(cave, sculpted, p, out float depth, out var way)) continue;
                touches.Add(new(cave, 0, depth - radius, p - Scale(way, depth), way));
                buried = true;
            }
            if (buried) continue;
            foreach (var chunk in Caves(cave, sculpted, min, max))
                foreach (int index in MeshCollision.Near(chunk, min, max, ref _moverNear))
                {
                    var t = new MeshTriangle(chunk, index);
                    (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                    Touch(corners, t.Normal, cave, core, radius, margin, touches);
                }
        }
    }

    private static void Touch(ReadOnlySpan<Vector3> corners, Vector3 normal, int body, ReadOnlySpan<Vector3> core, float radius, float margin, List<MoverContact> touches)
    {
        float least = float.PositiveInfinity, most = float.NegativeInfinity;
        foreach (var p in core)
        {
            float height = Dot(normal, p - corners[0]);
            least = MathF.Min(least, height);
            most = MathF.Max(most, height);
        }
        if (least > radius + margin || most < 0) return;
        var at = RigidDistance.Between(corners, core);
        // A core that crosses a triangle came through its open back.
        if (at.Normal == Vector3.Zero || at.Distance <= Crossed || at.Distance > radius + margin || Dot(normal, at.Normal) < Behind) return;
        touches.Add(new(body, 0, at.Distance - radius, at.OnA, at.Normal));
    }

    private static (Vector3 Min, Vector3 Max) Bounds(ReadOnlySpan<Vector3> core, float reach)
    {
        Vector3 min = core[0], max = core[0], grow = new(reach);
        foreach (var p in core[1..]) (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
        return (min - grow, max + grow);
    }

    /// <summary>The first front face on a ray that blocks a character.</summary>
    internal bool RayMover(Vector3 from, Vector3 d, in MoverView view, out MoverContact hit)
    {
        hit = new(-1, 1, 0, default, default);
        int bestPart = -1;
        foreach (int i in Along(BoxSweep.Ray(from, d), ordered: false))
            if (Blocks(view, _parts[i].Body) && RayMeets(i, from, d, out float t, out var normal, hit.Time)
                && (t < hit.Time || t == hit.Time && i < bestPart))
            {
                bestPart = i;
                hit = new(_parts[i].Body, t, 0, from + Scale(d, t), normal);
            }
        foreach (int ground in _grounds)
            if (GroundOf(ground) is { } terrain && Blocks(view, ground) && terrain.Cast(from, d, out float t, out var normal) && t < hit.Time)
                hit = new(ground, t, 0, from + Scale(d, t), normal);
        foreach (int cave in _caves)
            if (Blocks(view, cave) && RayIntoCaves(cave, from, d, out var found) && found.Fraction < hit.Time)
                hit = new(cave, found.Fraction, 0, found.Point, found.Normal);
        return hit.Body >= 0;
    }

    /// <summary>The velocity of a point that moves with a body.</summary>
    internal Vector3 VelocityAt(int id, Vector3 point)
    {
        ref readonly var b = ref Get(id);
        return b.Motion == RigidMotion.Static || b.Sleeping ? default : b.Velocity + Cross(b.AngularVelocity, point - b.Center);
    }

    /// <summary>How easily an impulse at a point along a direction moves a body: the inverse of the mass that it meets there.</summary>
    internal float Ease(int id, Vector3 point, Vector3 normal)
    {
        ref readonly var b = ref Get(id);
        if (b.Motion != RigidMotion.Dynamic) return 0;
        var arm = Cross(point - b.Center, normal);
        return b.InverseMass + Dot(arm, WorldInverseInertia(b).Transform(arm));
    }

    internal bool MoverMass(int id, out float mass)
    {
        ref readonly var b = ref Get(id);
        mass = b.Mass;
        return b.Motion == RigidMotion.Dynamic;
    }

    internal bool IsStill(int id)
    {
        ref readonly var b = ref Get(id);
        return b.Motion == RigidMotion.Static || b.Sleeping;
    }

    internal bool IsHere(int id) => Contains(id) && !_bodies[id].Disabled;
}
