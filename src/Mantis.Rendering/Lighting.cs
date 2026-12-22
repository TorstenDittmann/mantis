using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>Surface shader for a mesh in a lit scene. Numeric values are part of the GPU layout.</summary>
public enum Surface { Standard, Foliage, Water, Emissive, Street, Smoke, Wood, Sky }

/// <summary>
/// Shared native/WebGL lighting uniforms. EyeTime packs world eye and seconds, SunExposure packs the
/// unit direction to the sun and exposure. The exposure scales the whole picture, so keep it at one and dim the sun or
/// moon with <see cref="Scene.SunLight"/>. Flash is a point source (position and intensity), Haze is
/// the horizon color and extinction coefficient, see also <see cref="Scene.HazeAway"/> and
/// <see cref="Scene.HazeGlow"/>. LightViewProjection maps depth to [0,1].
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Lighting(Matrix4x4 LightViewProjection, Vector4 EyeTime, Vector4 SunExposure,
    Vector4 Flash, Vector4 Haze)
{
    /// <summary>Fit a directional shadow camera to a world-space region. Snap its origin to shadow texels.</summary>
    public static Matrix4x4 DirectionalShadow(Vector3 focus, Vector3 toSun, float span, int resolution = 2048)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(span);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resolution);
        if (!float.IsFinite(span) || !float.IsFinite(toSun.LengthSquared()) || toSun.LengthSquared() < 1e-8f)
            throw new ArgumentException("Expected a finite span and a nonzero sun direction.");
        var direction = Vector3.Normalize(toSun);
        var up = MathF.Abs(direction.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
        var view = Matrix4x4.CreateLookAt(focus + direction * (span * 1.5f), focus, up);
        float texel = span / resolution;
        view.M41 = MathF.Round(view.M41 / texel) * texel;
        view.M42 = MathF.Round(view.M42 / texel) * texel;
        return view * Matrix4x4.CreateOrthographic(span, span, .05f, span * 3);
    }
}
