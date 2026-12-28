using System.Numerics;

namespace Mantis.Core;

// Scalar vector and rotation helpers for the rigid-body solver. Every operation spells out its
// evaluation order, so the JIT, the WebAssembly interpreter and AOT all round identically.
// System.Numerics is used for storage and element-wise arithmetic only.
internal static class RigidMath
{
    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    public static Vector3 Cross(Vector3 a, Vector3 b) =>
        new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    public static float Length(Vector3 v) => MathF.Sqrt(Dot(v, v));

    /// <summary>The cube root of a positive number by Newton's method. MathF.Cbrt can differ between platforms.</summary>
    public static float CubeRoot(float value)
    {
        if (!(value > 0)) return 0;
        // A third of the exponent is within a factor of two.
        float root = BitConverter.Int32BitsToSingle(BitConverter.SingleToInt32Bits(value) / 3 + 709921077);
        for (int i = 0; i < 4; i++) root = (2 * root + value / (root * root)) / 3;
        return root;
    }

    public static Vector3 Scale(Vector3 v, float s) => new(v.X * s, v.Y * s, v.Z * s);

    public static Vector3 Normalize(Vector3 v)
    {
        float length = Length(v);
        return length > 0 ? new(v.X / length, v.Y / length, v.Z / length) : default;
    }

    public static Quaternion Multiply(Quaternion a, Quaternion b) => new(
        a.W * b.X + a.X * b.W + a.Y * b.Z - a.Z * b.Y,
        a.W * b.Y - a.X * b.Z + a.Y * b.W + a.Z * b.X,
        a.W * b.Z + a.X * b.Y - a.Y * b.X + a.Z * b.W,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

    public static Quaternion Conjugate(Quaternion q) => new(-q.X, -q.Y, -q.Z, q.W);

    public static Quaternion Normalize(Quaternion q)
    {
        float length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        // Finite inputs can still overflow when squared. Leave ordinary poses bit-identical.
        if (float.IsPositiveInfinity(length) && Finite(q))
        {
            float scale = MathF.Max(MathF.Max(MathF.Abs(q.X), MathF.Abs(q.Y)), MathF.Max(MathF.Abs(q.Z), MathF.Abs(q.W)));
            q = new(q.X / scale, q.Y / scale, q.Z / scale, q.W / scale);
            length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        }
        if (!(length > 0)) return Quaternion.Identity;
        return new(q.X / length, q.Y / length, q.Z / length, q.W / length);
    }

    public static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Scale(Cross(u, v), 2);
        return v + Scale(t, q.W) + Cross(u, t);
    }

    /// <summary>First-order integration of an angular velocity, followed by normalization.</summary>
    public static Quaternion Integrate(Quaternion q, Vector3 w, float seconds)
    {
        float half = seconds * .5f;
        var spin = Multiply(new Quaternion(w.X * half, w.Y * half, w.Z * half, 0), q);
        return Normalize(new Quaternion(q.X + spin.X, q.Y + spin.Y, q.Z + spin.Z, q.W + spin.W));
    }

    /// <summary>A unit tangent basis for a unit normal, chosen without branches on tiny components.</summary>
    public static (Vector3 T1, Vector3 T2) Basis(Vector3 n)
    {
        var t1 = MathF.Abs(n.X) >= .57735f ? new Vector3(n.Y, -n.X, 0) : new Vector3(0, n.Z, -n.Y);
        t1 = Normalize(t1);
        return (t1, Cross(n, t1));
    }

    /// <summary>
    /// The angle of (x, y) in radians, from basic arithmetic only. MathF.Atan2 differs between platforms.
    /// The polynomial is the single-precision arctangent of the Cephes library, accurate to about 2e-7.
    /// </summary>
    public static float Atan2(float y, float x)
    {
        float ax = MathF.Abs(x), ay = MathF.Abs(y);
        float high = MathF.Max(ax, ay);
        if (!(high > 0)) return 0;
        float t = MathF.Min(ax, ay) / high, angle = 0;
        if (t > .41421356f)
        {
            t = (t - 1) / (t + 1);
            angle = .25f * MathF.PI;
        }
        float z = t * t;
        angle += (((8.05374449538e-2f * z - 1.38776856032e-1f) * z + 1.99777106478e-1f) * z - 3.33329491539e-1f) * z * t + t;
        if (ay > ax) angle = .5f * MathF.PI - angle;
        if (x < 0) angle = MathF.PI - angle;
        return y < 0 ? -angle : angle;
    }

    /// <summary>
    /// A turn about a unit axis by up to half a turn either way, from basic arithmetic only. The polynomials are
    /// the single-precision sine and cosine of the Cephes library.
    /// </summary>
    public static Quaternion Turn(Vector3 axis, float angle)
    {
        // A quarter of the angle stays within the range of the polynomials. The double-angle formulas give the half.
        float x = .25f * angle, z = x * x;
        float s = ((-1.9515295891e-4f * z + 8.3321608736e-3f) * z - 1.6666654611e-1f) * z * x + x;
        float c = ((2.443315711809948e-5f * z - 1.388731625493765e-3f) * z + 4.166664568298827e-2f) * z * z - .5f * z + 1;
        float sin = 2 * s * c, cos = 1 - 2 * s * s;
        return Normalize(new Quaternion(axis.X * sin, axis.Y * sin, axis.Z * sin, cos));
    }

    /// <summary>The rotation of a placement that only turns and shifts.</summary>
    public static Quaternion Rotation(in Matrix4x4 m)
    {
        float trace = m.M11 + m.M22 + m.M33;
        if (trace > 0) return Normalize(new Quaternion(m.M23 - m.M32, m.M31 - m.M13, m.M12 - m.M21, trace + 1));
        if (m.M11 >= m.M22 && m.M11 >= m.M33) return Normalize(new Quaternion(1 + m.M11 - m.M22 - m.M33, m.M12 + m.M21, m.M13 + m.M31, m.M23 - m.M32));
        if (m.M22 >= m.M33) return Normalize(new Quaternion(m.M12 + m.M21, 1 + m.M22 - m.M11 - m.M33, m.M23 + m.M32, m.M31 - m.M13));
        return Normalize(new Quaternion(m.M13 + m.M31, m.M23 + m.M32, 1 + m.M33 - m.M11 - m.M22, m.M12 - m.M21));
    }

    /// <summary>The shortest turn that takes one unit vector to another.</summary>
    public static Quaternion Arc(Vector3 from, Vector3 to)
    {
        float along = Dot(from, to);
        // Opposite directions have no shortest turn. Any axis across them will do.
        if (along < -.9999f)
        {
            var axis = Basis(from).T1;
            return new(axis.X, axis.Y, axis.Z, 0);
        }
        var cross = Cross(from, to);
        return Normalize(new Quaternion(cross.X, cross.Y, cross.Z, 1 + along));
    }

    /// <summary>Between two rotations along the shorter way, with a normalized linear blend.</summary>
    public static Quaternion Between(Quaternion a, Quaternion b, float t)
    {
        float s = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0 ? -t : t, r = 1 - t;
        return Normalize(new Quaternion(a.X * r + b.X * s, a.Y * r + b.Y * s, a.Z * r + b.Z * s, a.W * r + b.W * s));
    }

    public static bool Finite(Quaternion q) =>
        float.IsFinite(q.X) && float.IsFinite(q.Y) && float.IsFinite(q.Z) && float.IsFinite(q.W);
}

/// <summary>Row-major 3×3 matrix for inertia tensors.</summary>
internal readonly record struct Mat3(
    float M00, float M01, float M02,
    float M10, float M11, float M12,
    float M20, float M21, float M22)
{
    public static readonly Mat3 Zero = default;
    public static readonly Mat3 Identity = Diagonal(1, 1, 1);

    public static Mat3 Diagonal(float x, float y, float z) => new(x, 0, 0, 0, y, 0, 0, 0, z);

    public static Mat3 FromQuaternion(Quaternion q)
    {
        float xx = q.X * q.X, yy = q.Y * q.Y, zz = q.Z * q.Z;
        float xy = q.X * q.Y, xz = q.X * q.Z, yz = q.Y * q.Z;
        float wx = q.W * q.X, wy = q.W * q.Y, wz = q.W * q.Z;
        return new(
            1 - 2 * (yy + zz), 2 * (xy - wz), 2 * (xz + wy),
            2 * (xy + wz), 1 - 2 * (xx + zz), 2 * (yz - wx),
            2 * (xz - wy), 2 * (yz + wx), 1 - 2 * (xx + yy));
    }

    public static Mat3 Outer(Vector3 a, Vector3 b) => new(
        a.X * b.X, a.X * b.Y, a.X * b.Z,
        a.Y * b.X, a.Y * b.Y, a.Y * b.Z,
        a.Z * b.X, a.Z * b.Y, a.Z * b.Z);

    public Mat3 Transpose() => new(M00, M10, M20, M01, M11, M21, M02, M12, M22);

    public float Trace => M00 + M11 + M22;

    public Vector3 Transform(Vector3 v) => new(
        M00 * v.X + M01 * v.Y + M02 * v.Z,
        M10 * v.X + M11 * v.Y + M12 * v.Z,
        M20 * v.X + M21 * v.Y + M22 * v.Z);

    public static Mat3 operator +(Mat3 a, Mat3 b) => new(
        a.M00 + b.M00, a.M01 + b.M01, a.M02 + b.M02,
        a.M10 + b.M10, a.M11 + b.M11, a.M12 + b.M12,
        a.M20 + b.M20, a.M21 + b.M21, a.M22 + b.M22);

    public static Mat3 operator -(Mat3 a, Mat3 b) => a + b * -1;

    public static Mat3 operator *(Mat3 a, float s) => new(
        a.M00 * s, a.M01 * s, a.M02 * s,
        a.M10 * s, a.M11 * s, a.M12 * s,
        a.M20 * s, a.M21 * s, a.M22 * s);

    public static Mat3 operator *(Mat3 a, Mat3 b) => new(
        a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20,
        a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21,
        a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
        a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20,
        a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21,
        a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
        a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20,
        a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21,
        a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22);

    public Mat3 Inverse()
    {
        float c00 = M11 * M22 - M12 * M21, c01 = M12 * M20 - M10 * M22, c02 = M10 * M21 - M11 * M20;
        float det = M00 * c00 + M01 * c01 + M02 * c02;
        if (!(MathF.Abs(det) > 0)) return Zero;
        float inv = 1 / det;
        return new(
            c00 * inv, (M02 * M21 - M01 * M22) * inv, (M01 * M12 - M02 * M11) * inv,
            c01 * inv, (M00 * M22 - M02 * M20) * inv, (M02 * M10 - M00 * M12) * inv,
            c02 * inv, (M01 * M20 - M00 * M21) * inv, (M00 * M11 - M01 * M10) * inv);
    }

    /// <summary>R·M·Rᵀ for a rotation R.</summary>
    public Mat3 Rotated(Mat3 rotation) => rotation * this * rotation.Transpose();
}
