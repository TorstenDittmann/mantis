using System.Numerics;

namespace Mantis.Core;

/// <summary>Moves the points of a cloth or of hair out of colliders during a tick. It holds no state between ticks.</summary>
internal sealed class ClothContacts(int points, float room, float friction)
{
    private ClothCollider[] _now = [], _last = [];
    // Which of the first 64 colliders a point can meet in this tick while it stays within a distance of where it was asked.
    private readonly ulong[] _near = new ulong[points];
    private readonly Vector3[] _asked = new Vector3[points];
    private readonly float[] _stray = new float[points];
    private float[] _shift = [];
    private bool _met;

    /// <summary>Start a tick in which the colliders move from one place to another. A different number of them appears at once.</summary>
    public void Begin(ReadOnlySpan<ClothCollider> from, ReadOnlySpan<ClothCollider> to, ReadOnlySpan<Vector3> at, ReadOnlySpan<Vector3> speed)
    {
        if (_now.Length != to.Length) (_now, _last) = (new ClothCollider[to.Length], new ClothCollider[to.Length]);
        _met = from.Length == to.Length;
        for (int c = 0; c < to.Length; c++) _now[c] = _met ? from[c] : to[c];
        if (_shift.Length != to.Length) _shift = new float[to.Length];
        for (int c = 0; c < to.Length; c++)
        {
            _shift[c] = 0;
            if (!_met || from[c].Kind != to[c].Kind) continue;
            ref readonly var a = ref from[c];
            ref readonly var b = ref to[c];
            _shift[c] = MathF.Max(RigidMath.Length(b.A - a.A), RigidMath.Length(b.B - a.B)) + MathF.Max(0, MathF.Max(a.RadiusA, a.RadiusB) - MathF.Max(b.RadiusA, b.RadiusB));
        }
        for (int i = 0; i < at.Length; i++)
        {
            _stray[i] = room + RigidMath.Length(speed[i]) / 40;
            Look(i, at[i], to);
        }
    }

    /// <summary>Move the colliders to a share of their way.</summary>
    public void Advance(ReadOnlySpan<ClothCollider> from, ReadOnlySpan<ClothCollider> to, float t)
    {
        (_now, _last) = (_last, _now);
        for (int c = 0; c < to.Length; c++) _now[c] = _met ? ClothCollider.Between(from[c], to[c], t) : to[c];
    }

    /// <summary>Where a point ends up that moved from <paramref name="start"/> to <paramref name="p"/> in this step.</summary>
    public Vector3 Clear(int i, Vector3 start, Vector3 p, ReadOnlySpan<ClothCollider> to, out bool touched)
    {
        touched = false;
        if (Strayed(i, p)) Look(i, p, to);
        ulong left = _near[i];
        for (int c = 0; c < to.Length; c++)
        {
            if (c < 64)
            {
                if (left == 0) { c = 63; continue; }
                c = BitOperations.TrailingZeroCount(left);
                left &= left - 1;
            }
            float depth = _now[c].Depth(p, room, out var normal);
            if (!(depth > 0)) continue;
            touched = true;
            p += RigidMath.Scale(normal, depth);
            if (friction > 0)
            {
                var slide = p - start - Drift(_last[c], _now[c], p);
                slide -= RigidMath.Scale(normal, RigidMath.Dot(slide, normal));
                float moved = RigidMath.Length(slide);
                if (moved > 0) p -= RigidMath.Scale(slide, MathF.Min(1, friction * depth / moved));
            }
            if (c >= 64 || !Strayed(i, p)) continue;
            Look(i, p, to);
            left = c == 63 ? 0 : _near[i] & ~0ul << c + 1;
        }
        return p;
    }

    private bool Strayed(int i, Vector3 p)
    {
        var way = p - _asked[i];
        return RigidMath.Dot(way, way) > _stray[i] * _stray[i];
    }

    // Leave out the limbs that are too far away to matter. The answer holds until the point strays, so it never changes
    // the result.
    private void Look(int i, Vector3 p, ReadOnlySpan<ClothCollider> colliders)
    {
        ulong near = 0;
        for (int c = 0; c < Math.Min(64, colliders.Length); c++)
        {
            ref readonly var to = ref colliders[c];
            if (to.Kind == ClothCollider.Shape.Capsule)
            {
                var along = to.B - to.A;
                var past = p - to.A;
                float length = RigidMath.Dot(along, along);
                if (length > 0) past -= RigidMath.Scale(along, Math.Clamp(RigidMath.Dot(past, along) / length, 0, 1));
                float reach = 1.001f * (MathF.Max(to.RadiusA, to.RadiusB) + room + _stray[i] + _shift[c]);
                if (RigidMath.Dot(past, past) > reach * reach) continue;
            }
            near |= 1ul << c;
        }
        (_near[i], _asked[i]) = (near, p);
    }

    // How far a collider carried what touches it during one step.
    private static Vector3 Drift(in ClothCollider from, in ClothCollider to, Vector3 p)
    {
        if (from.Kind != to.Kind || from == to) return default;
        if (to.Kind == ClothCollider.Shape.Plane) return to.A - from.A;
        if (to.Kind == ClothCollider.Shape.Box)
            return p - from.A - RigidMath.Rotate(from.Turn, RigidMath.Rotate(RigidMath.Conjugate(to.Turn), p - to.A));
        var along = to.B - to.A;
        float length = RigidMath.Dot(along, along);
        float t = length > 0 ? Math.Clamp(RigidMath.Dot(p - to.A, along) / length, 0, 1) : 0;
        return RigidMath.Scale(to.A - from.A, 1 - t) + RigidMath.Scale(to.B - from.B, t);
    }
}
