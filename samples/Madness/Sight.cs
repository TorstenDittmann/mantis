using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Where the picture is taken from, and what lights it. Whoever draws a lamp adds it to <paramref name="Lights"/>.</summary>
internal readonly record struct Sight(Vector3 Eye, Vector3 Forward, float Tick, float Blend, List<LocalLight> Lights, float Roll = 0)
{
    public float Seconds => Tick / 60;

    // The hands, tools and beam all use the rendered camera, including the
    // part of a lean between ticks. Invert the same roll as CameraPose.
    public Matrix4x4 Frame => Matrix4x4.CreateRotationZ(-Roll) *
        Matrix4x4.CreateWorld(Eye, Forward, MathF.Abs(Forward.Y) > .9999f ? Vector3.UnitZ : Vector3.UnitY);

    internal static CameraPose Interpolate(CameraPose from, CameraPose to, float blend)
    {
        if (blend <= 0) return from;
        if (blend >= 1) return to;
        var pose = CameraPose.Lerp(from, to, blend);
        var a = Vector3.Normalize(from.Target - from.Eye);
        var b = Vector3.Normalize(to.Target - to.Eye);
        // Preserve slow dollies and their focus. A fast reversal would put the
        // linearly blended target behind (or right on top of) the eye.
        if (Vector3.Dot(a, b) > .9f) return pose;
        float yaw = MathF.Atan2(a.X, -a.Z);
        yaw += MathF.IEEERemainder(MathF.Atan2(b.X, -b.Z) - yaw, MathF.Tau) * blend;
        float pitch = float.Lerp(MathF.Asin(Math.Clamp(a.Y, -1, 1)), MathF.Asin(Math.Clamp(b.Y, -1, 1)), blend);
        var (s, c) = MathF.SinCos(yaw);
        var (up, flat) = MathF.SinCos(pitch);
        return pose with { Target = pose.Eye + new Vector3(s * flat, up, -c * flat) };
    }
}
