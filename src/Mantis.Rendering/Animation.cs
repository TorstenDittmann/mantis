using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A value and its derivative in units per unit of time.</summary>
public readonly record struct CurveKey(float Time, float Value, float Tangent = 0);

/// <summary>A cubic Hermite track. Time may represent seconds, distance or normalized phase.</summary>
public sealed class AnimationCurve
{
    private readonly CurveKey[] _keys;

    public AnimationCurve(params CurveKey[] keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if (keys.Length < 2) throw new ArgumentException("At least two keys are required.", nameof(keys));
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            if (!float.IsFinite(k.Time) || !float.IsFinite(k.Value) || !float.IsFinite(k.Tangent) ||
                i > 0 && keys[i - 1].Time >= k.Time)
                throw new ArgumentException("Keys must be finite with strictly increasing time.", nameof(keys));
        }
        _keys = keys.ToArray();
    }

    /// <summary>Clamp outside the track. For a seamless loop, wrap time and match both end keys.</summary>
    public float Sample(float time)
    {
        if (time <= _keys[0].Time) return _keys[0].Value;
        if (time >= _keys[^1].Time) return _keys[^1].Value;
        int lo = 0, hi = _keys.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >> 1;
            if (time < _keys[mid].Time) hi = mid;
            else lo = mid;
        }
        var a = _keys[lo];
        var b = _keys[hi];
        float span = b.Time - a.Time, t = (time - a.Time) / span;
        float slope = (1 - t) * a.Tangent - t * b.Tangent;
        return float.Lerp(a.Value, b.Value, t * t * (3 - 2 * t)) + span * t * (1 - t) * slope;
    }
}

/// <summary>A rigid joint transform. Use unit quaternions, or supply local angles in radians.</summary>
public readonly record struct JointPose(Vector3 Position, Quaternion Rotation)
{
    public Matrix4x4 Matrix => Matrix4x4.CreateFromQuaternion(Rotation) * Matrix4x4.CreateTranslation(Position);

    /// <summary>Blend two poses, from 0 to 1. The rotation takes the shorter arc.</summary>
    public static JointPose Lerp(JointPose from, JointPose to, float amount) => amount <= 0 ? from : amount >= 1 ? to :
        new(Vector3.Lerp(from.Position, to.Position, amount), Quaternion.Normalize(Quaternion.Slerp(from.Rotation, to.Rotation, amount)));

    /// <summary>Attach a joint at an offset in this joint's frame. Returns a world-space pose.</summary>
    public JointPose Child(Vector3 offset, float yaw = 0, float pitch = 0, float roll = 0) =>
        new(Position + Vector3.Transform(offset, Rotation),
            Quaternion.Normalize(Rotation * Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll)));
}

/// <summary>Analytic two-link inverse kinematics for elbows, knees and other planar hinges.</summary>
public readonly record struct TwoBonePose(Vector3 Joint, Vector3 End)
{
    /// <summary>
    /// Bend toward a pole direction from the root. Targets outside the reachable annulus
    /// clamp to its boundary. A parallel or zero pole selects a perpendicular fallback.
    /// </summary>
    public static TwoBonePose Solve(Vector3 root, Vector3 target, Vector3 pole, float upper, float lower)
    {
        if (!(upper > 0 && float.IsFinite(upper))) throw new ArgumentOutOfRangeException(nameof(upper));
        if (!(lower > 0 && float.IsFinite(lower))) throw new ArgumentOutOfRangeException(nameof(lower));

        var delta = target - root;
        float length = delta.Length();
        var axis = length > 0 ? delta / length : Vector3.UnitY;
        var bend = pole - axis * Vector3.Dot(axis, pole);
        if (bend.LengthSquared() < 1e-10f)
            bend = Vector3.Cross(axis, MathF.Abs(axis.X) < .8f ? Vector3.UnitX : Vector3.UnitZ);
        float reach = Math.Clamp(length, MathF.Abs(upper - lower), upper + lower);
        float along = reach > 0 ? .5f * (reach + (upper - lower) * (upper + lower) / reach) : 0;
        float height = MathF.Sqrt(MathF.Max(0, upper * upper - along * along));
        return new(root + along * axis + height * Vector3.Normalize(bend), root + reach * axis);
    }
}
