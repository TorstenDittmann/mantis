using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Where a blade met a body: the point on its surface, the way the blade was going and the bone below.</summary>
internal readonly record struct Touch(Vector3 At, Vector3 Way, int Bone);

/// <summary>Finds out what a blade meets on its way between two ticks.</summary>
internal static class Clash
{
    // The body as capsules between two bones, in the proportions of the bind pose.
    private static readonly (int A, int B, float Radius, float Beyond)[] Body =
    [
        (Rig.Hips, Rig.Belly, .165f, 0), (Rig.Belly, Rig.Neck, .175f, 0), (Rig.Neck, Rig.Head, .125f, .12f),
        (Rig.ArmL, Rig.ForeL, .075f, 0), (Rig.ForeL, Rig.HandL, .060f, .06f), (Rig.ArmR, Rig.ForeR, .075f, 0), (Rig.ForeR, Rig.HandR, .060f, .06f),
        (Rig.ThighL, Rig.ShinL, .100f, 0), (Rig.ShinL, Rig.FootL, .075f, 0), (Rig.ThighR, Rig.ShinR, .100f, 0), (Rig.ShinR, Rig.FootR, .075f, 0),
    ];

    /// <summary>Sweep an edge from its last place to this one. The blade turns between the ticks, so its tip follows the arc.</summary>
    public static bool Sweep(Edge edge, JointPose was, JointPose now, float scale, Fighter body, out Touch touch)
    {
        touch = default; float reach = (edge.To.Length() + 1.3f) * scale + 1.4f * body.Kind.Scale;
        if (Vector3.DistanceSquared(now.Position, body.Middle) > reach * reach) return false;
        const int Parts = 5; Vector3 lastTip = default;
        for (int i = 0; i <= Parts; i++)
        {
            var at = JointPose.Lerp(was, now, (float)i / Parts); Vector3 from = at.Position + Vector3.Transform(edge.From * scale, at.Rotation), to = at.Position + Vector3.Transform(edge.To * scale, at.Rotation);
            float best = float.PositiveInfinity;
            foreach (var (a, b, radius, beyond) in Body)
            {
                Vector3 p = body.Joint(a).Position, q = body.Joint(b).Position; if (beyond > 0) q += Vector3.Normalize(q - p + new Vector3(0, 1e-5f, 0)) * beyond * body.Kind.Scale;
                float far = Closest(from, to, p, q, out var onEdge, out var onBody), limit = radius * body.Kind.Scale + edge.Radius * scale;
                if (far > limit || far - limit > best) continue;
                best = far - limit; var out_ = onEdge - onBody; var point = onBody + (out_.LengthSquared() > 1e-6f ? Vector3.Normalize(out_) : -Vector3.Normalize(to - from)) * radius * body.Kind.Scale;
                touch = new(point, default, a);
            }
            if (best < float.PositiveInfinity)
            {
                var before = JointPose.Lerp(was, now, Max(0, (i - 1f) / Parts)); var after = JointPose.Lerp(was, now, Max(1f, i) / Parts); var middle = (edge.From + edge.To) * (.5f * scale);
                var way = after.Position + Vector3.Transform(middle, after.Rotation) - before.Position - Vector3.Transform(middle, before.Rotation); if (i == 0) way = now.Position - was.Position + to - lastTip;
                touch = touch with { Way = way.LengthSquared() > 1e-8f ? Vector3.Normalize(way) : Vector3.Normalize(to - from) }; return true;
            }
            lastTip = to;
        }
        return false;
    }

    /// <summary>The distance between two segments and the nearest point on each.</summary>
    public static float Closest(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out Vector3 p, out Vector3 q)
    {
        Vector3 u = b - a, v = d - c, w = a - c; float uu = u.LengthSquared(), vv = v.LengthSquared(), uv = Vector3.Dot(u, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), s, t;
        float area = uu * vv - uv * uv; s = area > 1e-9f ? Math.Clamp((uv * vw - uw * vv) / area, 0, 1) : 0;
        t = vv > 1e-9f ? (uv * s + vw) / vv : 0;
        if (t < 0) { t = 0; s = uu > 1e-9f ? Math.Clamp(-uw / uu, 0, 1) : 0; } else if (t > 1) { t = 1; s = uu > 1e-9f ? Math.Clamp((uv - uw) / uu, 0, 1) : 0; }
        p = a + u * s; q = c + v * t; return Vector3.Distance(p, q);
    }

    /// <summary>Whether a blade reaches into the castle, and at what share of its length.</summary>
    public static bool Wall(Level level, Vector3 body, Vector3 from, Vector3 to, out float share, out Vector3 at, out Vector3 normal)
    {
        // A hand that is itself inside a wall says nothing about the blade, so start at the body.
        share = 1; at = to; normal = Vector3.UnitY; bool found = false; var way = to - from;
        foreach (var solid in level.Solids)
        {
            Vector3 min = solid.Min, max = solid.Max; if (max.X < Min(from.X, to.X) || min.X > Max(from.X, to.X) || max.Y < Min(from.Y, to.Y) || min.Y > Max(from.Y, to.Y) || max.Z < Min(from.Z, to.Z) || min.Z > Max(from.Z, to.Z)) continue;
            float enter = 0, leave = 1; int axis = -1; bool hits = true;
            for (int i = 0; i < 3 && hits; i++)
            {
                if (Abs(way[i]) < 1e-7f) { hits = from[i] >= min[i] && from[i] <= max[i]; continue; }
                float a = (min[i] - from[i]) / way[i], b = (max[i] - from[i]) / way[i]; if (a > b) (a, b) = (b, a);
                if (a > enter) (enter, axis) = (a, i); leave = Min(leave, b); hits = enter <= leave;
            }
            if (!hits || enter >= share) continue;
            share = enter; at = from + way * enter; found = true; normal = Vector3.UnitY; if (axis >= 0) { normal = default; normal[axis] = -Sign(way[axis]); }
        }
        return found;
    }

    /// <summary>Judge all blows of a tick, after everyone has moved.</summary>
    public static void Resolve(World world) { foreach (var fighter in world.Fighters) fighter.Cuts(world); }
}
