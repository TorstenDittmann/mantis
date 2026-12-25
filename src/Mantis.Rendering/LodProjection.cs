using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Projected detail budget for ordinary draws and custom scene traversal.
/// Prepare once per unjittered camera using its render dimensions. Resident pages do this automatically.</summary>
public readonly struct LodProjection
{
    private readonly Vector4 _w, _near;
    internal readonly float ErrorPerW;

    private LodProjection(Vector4 w, Vector4 near, float errorPerW) => (_w, _near, ErrorPerW) = (w, near, errorPerW);

    /// <summary>Use the same view-projection and pixel budget as the scene. The default struct selects full detail.</summary>
    public static LodProjection Create(in Matrix4x4 view, int width, int height, float pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (!(pixels >= 0 && float.IsFinite(pixels))) throw new ArgumentOutOfRangeException(nameof(pixels));
        if (pixels == 0) return default;
        Vector4 w = new(view.M14, view.M24, view.M34, view.M44);
        Vector4 near = new(view.M13, view.M23, view.M33, view.M43);
        // Remove the off-axis (including jitter) component along the optical axis.
        var axis = w.AsVector3();
        float norm = axis.LengthSquared();
        float Scale(Vector3 column) =>
            (norm > 0 ? column - axis * (Vector3.Dot(column, axis) / norm) : column).Length();
        float focal = .5f * MathF.Max(width * Scale(new(view.M11, view.M21, view.M31)),
            height * Scale(new(view.M12, view.M22, view.M32)));
        return focal > 0 && float.IsFinite(focal) ? new(w, near, pixels / focal) : default;
    }

    /// <summary>Largest world-space deviation allowed at the nearest depth of the box.
    /// Returns zero for a box touching or crossing the near plane.</summary>
    public float AllowedError(BatchBounds bounds) => Limit((bounds.Min + bounds.Max) * .5f, (bounds.Max - bounds.Min) * .5f);

    internal float Limit(Vector3 center, Vector3 radius)
    {
        if (ErrorPerW == 0 || Minimum(_near, center, radius) <= 0) return 0;
        return MathF.Max(0, Minimum(_w, center, radius)) * ErrorPerW;
    }

    /// <summary>The largest tolerance anywhere in the box.</summary>
    internal float Most(Vector3 center, Vector3 radius) =>
        MathF.Max(0, Vector3.Dot(_w.AsVector3(), center) + _w.W + Vector3.Dot(Vector3.Abs(_w.AsVector3()), radius)) * ErrorPerW;

    private static float Minimum(Vector4 plane, Vector3 center, Vector3 radius) =>
        Vector3.Dot(plane.AsVector3(), center) + plane.W - Vector3.Dot(Vector3.Abs(plane.AsVector3()), radius);

    internal float LocalLimit(Vector3 center, Vector3 radius, in Matrix4x4 model)
    {
        if (ErrorPerW == 0) return 0;
        Vector3 x = new(model.M11, model.M12, model.M13), y = new(model.M21, model.M22, model.M23),
            z = new(model.M31, model.M32, model.M33);
        var extent = Vector3.Abs(x) * radius.X + Vector3.Abs(y) * radius.Y + Vector3.Abs(z) * radius.Z;
        float stretch = Stretch(x, y, z);
        return stretch > 0 ? Limit(Vector3.Transform(center, model), extent) / stretch : 0;
    }

    /// <summary>The most that a transform with these axes lengthens anything.</summary>
    internal static float Stretch(Vector3 x, Vector3 y, Vector3 z)
    {
        // Largest absolute row sum of the Gram matrix bounds squared stretch under shear.
        // For orthogonal axes this is exactly the largest squared scale.
        float xy = MathF.Abs(Vector3.Dot(x, y)), xz = MathF.Abs(Vector3.Dot(x, z)), yz = MathF.Abs(Vector3.Dot(y, z));
        return MathF.Sqrt(MathF.Max(x.LengthSquared() + xy + xz,
            MathF.Max(y.LengthSquared() + xy + yz, z.LengthSquared() + xz + yz)));
    }
}
