using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>A move, drawn as whole bodies at a few ticks.</summary>
internal sealed class Take
{
    /// <param name="Air">How far the drawing also owns the feet. At zero they stay locked to the ground where the fighter's steps put them.</param>
    public readonly record struct Shot(float At, Beast Body, float Air = 0, bool Still = false);
    private readonly Track[] _places; private readonly Spin _left, _right; private readonly Track _air, _bits;

    public Take(params Shot[] shots)
    {
        Track T(Func<Beast, Vector3> read) => new([.. shots.Select(s => (s.At, read(s.Body), s.Still))]); _places = [T(b => b.Hips), T(b => b.Pelvis), T(b => b.Chest), T(b => b.Head), T(b => b.PalmL), T(b => b.PalmR), T(b => b.SoleL.At), T(b => b.SoleR.At), T(b => new(b.SoleL.Yaw, b.SoleL.Heel, 0)), T(b => new(b.SoleR.Yaw, b.SoleR.Heel, 0)), T(b => new(b.ElbowL, b.ElbowR, b.Jaw)), T(b => new(b.GripL, b.GripR, 0))];
        _left = new([.. shots.Select(s => (s.At, s.Body.HandL, s.Still))]); _right = new([.. shots.Select(s => (s.At, s.Body.HandR, s.Still))]); _air = new([.. shots.Select(s => (s.At, new Vector3(s.Air, 0, 0), true))]); _bits = _air;
    }

    public Beast At(float t, in Sole left, in Sole right)
    {
        Vector3 a = _places[8].At(t), b = _places[9].At(t), c = _places[10].At(t), g = _places[11].At(t); float air = Math.Clamp(_air.At(t).X, 0, 1);
        return new()
        {
            Hips = _places[0].At(t), Pelvis = _places[1].At(t), Chest = _places[2].At(t), Head = _places[3].At(t), PalmL = _places[4].At(t), PalmR = _places[5].At(t), HandL = _left.At(t), HandR = _right.At(t), ElbowL = c.X, ElbowR = c.Y, Jaw = c.Z, GripL = g.X, GripR = g.Y,
            SoleL = Sole.Lerp(left, new(_places[6].At(t), a.X, a.Y), air), SoleR = Sole.Lerp(right, new(_places[7].At(t), b.X, b.Y), air),
        };
    }
}

/// <summary>A smooth path through places at uneven times. Its speed at a key never exceeds what the slower side allows, so it does not overshoot.</summary>
internal sealed class Track
{
    private readonly (float At, Vector3 Value, bool Still)[] _keys; private readonly Vector3[] _speed;
    public Track((float At, Vector3 Value, bool Still)[] keys)
    {
        _keys = keys; _speed = new Vector3[keys.Length];
        for (int i = 1; i + 1 < keys.Length; i++)
            if (!keys[i].Still) _speed[i] = Ease((keys[i].Value - keys[i - 1].Value) / (keys[i].At - keys[i - 1].At), (keys[i + 1].Value - keys[i].Value) / (keys[i + 1].At - keys[i].At), keys[i].At - keys[i - 1].At, keys[i + 1].At - keys[i].At);
    }

    internal static Vector3 Ease(Vector3 before, Vector3 after, float spanBefore, float spanAfter)
    {
        var speed = (before * spanAfter + after * spanBefore) / (spanBefore + spanAfter);
        // A turn in the path slows it down, and a slow side holds back a fast one.
        float along = Max(0, Vector3.Dot(speed, before) > 0 && Vector3.Dot(speed, after) > 0 ? 1 : .35f), most = 2.2f * Min(before.Length(), after.Length()), length = speed.Length();
        return length < 1e-7f ? default : speed * (along * Min(1, most / length));
    }

    public Vector3 At(float t)
    {
        if (_keys.Length == 1 || t <= _keys[0].At) return _keys[0].Value; if (t >= _keys[^1].At) return _keys[^1].Value;
        int i = 0; while (_keys[i + 1].At < t) i++;
        var (a, b) = (_keys[i], _keys[i + 1]); float span = b.At - a.At, u = (t - a.At) / span, v = 1 - u;
        return a.Value * (v * v * (1 + 2 * u)) + b.Value * (u * u * (1 + 2 * v)) + (_speed[i] * v - _speed[i + 1] * u) * (u * v * span);
    }
}

/// <summary>The same for rotations.</summary>
internal sealed class Spin
{
    private readonly (float At, Quaternion Value, bool Still)[] _keys; private readonly Vector3[] _speed;
    public Spin((float At, Quaternion Value, bool Still)[] keys)
    {
        _keys = keys; _speed = new Vector3[keys.Length];
        for (int i = 1; i + 1 < keys.Length; i++)
            if (!keys[i].Still) _speed[i] = Track.Ease(Vector(keys[i - 1].Value, keys[i].Value) / (keys[i].At - keys[i - 1].At), Vector(keys[i].Value, keys[i + 1].Value) / (keys[i + 1].At - keys[i].At), keys[i].At - keys[i - 1].At, keys[i + 1].At - keys[i].At);
    }

    /// <summary>The turn from one rotation to another as an axis times an angle, in world axes.</summary>
    public static Vector3 Vector(Quaternion from, Quaternion to)
    {
        var q = to * Quaternion.Conjugate(from); if (q.W < 0) q = -q;
        var axis = new Vector3(q.X, q.Y, q.Z); float s = axis.Length();
        return s < 1e-7f ? axis * 2 : axis * (2 * Atan2(s, q.W) / s);
    }
    public static Quaternion Turned(Quaternion from, Vector3 by)
    {
        float angle = by.Length(); return angle < 1e-7f ? from : Quaternion.Normalize(Quaternion.CreateFromAxisAngle(by / angle, angle) * from);
    }

    public Quaternion At(float t)
    {
        if (_keys.Length == 1 || t <= _keys[0].At) return _keys[0].Value; if (t >= _keys[^1].At) return _keys[^1].Value;
        int i = 0; while (_keys[i + 1].At < t) i++;
        var (a, b) = (_keys[i], _keys[i + 1]); float span = b.At - a.At, u = (t - a.At) / span;
        // A cubic curve on the sphere of rotations, by repeated halving of great arcs.
        Quaternion p = a.Value, q = Turned(a.Value, _speed[i] * (span / 3)), r = Turned(b.Value, -_speed[i + 1] * (span / 3)), s = b.Value;
        Quaternion pq = Arc(p, q), qr = Arc(q, r), rs = Arc(r, s);
        return Quaternion.Normalize(Arc(Arc(pq, qr), Arc(qr, rs)));
        Quaternion Arc(Quaternion from, Quaternion to) => Quaternion.Slerp(from, to, u);
    }
}
