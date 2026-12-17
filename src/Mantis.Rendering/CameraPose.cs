using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Y-up perspective camera with vertical field of view and roll in radians.</summary>
public readonly record struct CameraPose(Vector3 Eye, Vector3 Target, float FieldOfView, float Roll = 0)
{
    public Matrix4x4 ViewProjection(float aspect, float near = .05f, float far = 500)
    {
        if (!float.IsFinite(aspect) || aspect <= 0) throw new ArgumentOutOfRangeException(nameof(aspect));
        var forward = Target - Eye;
        if (forward.LengthSquared() < 1e-10f || !float.IsFinite(forward.LengthSquared()))
            throw new InvalidOperationException("A camera needs a finite viewing direction.");
        forward = Vector3.Normalize(forward);
        var up = MathF.Abs(forward.Y) > .9999f ? Vector3.UnitZ : Vector3.UnitY;
        return Matrix4x4.CreateLookAt(Eye, Target, up) * Matrix4x4.CreateRotationZ(Roll)
            * Matrix4x4.CreatePerspectiveFieldOfView(FieldOfView, aspect, near, far);
    }

    /// <summary>Interpolate a dolly move. Supply an eased time to change the speed along the shot.</summary>
    public static CameraPose Lerp(CameraPose from, CameraPose to, float amount) =>
        new(Vector3.Lerp(from.Eye, to.Eye, amount), Vector3.Lerp(from.Target, to.Target, amount),
            float.Lerp(from.FieldOfView, to.FieldOfView, amount), float.Lerp(from.Roll, to.Roll, amount));
}
