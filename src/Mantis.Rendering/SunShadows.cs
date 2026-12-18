using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Opt-in cascaded shadows for the sun. Assign to <see cref="Scene.SunShadows"/> with Scene.Lighting.
/// The hosts split the camera frustum by view depth, fit each slice with a texel-snapped
/// orthographic map and blend neighboring cascades. Distances and softness are in world units.
/// </summary>
public sealed record SunShadows
{
    public const int MaxCascades = 4;
    /// <summary>Number of cascades, one to four. Removing one releases its share of the depth atlas.</summary>
    public int Cascades { get; init; } = 4;
    /// <summary>View depth covered by the last cascade, clamped to the camera's far plane.</summary>
    public float Distance { get; init; } = 60;
    /// <summary>Mix of logarithmic (1) and uniform (0) split placement.</summary>
    public float SplitBlend { get; init; } = .75f;
    /// <summary>Fraction of each cascade's depth range blended into the next one. The last cascade fades out.</summary>
    public float Transition { get; init; } = .15f;
    /// <summary>Penumbra radius in world units. A cascade never filters below one and a half of its texels.</summary>
    public float Softness { get; init; } = .04f;
    /// <summary>Screen-space ray length toward the sun for contact shadows. Zero disables the depth prepass.</summary>
    public float ContactLength { get; init; } = .3f;
    /// <summary>Edge length of each cascade's depth tile in pixels. A power of two from 256 to 2048.</summary>
    public int Resolution { get; init; } = 1024;
    /// <summary>Space behind each slice, toward the sun, from which casters still reach it.</summary>
    public float CasterReach { get; init; } = 40;
    /// <summary>Snap cascade origins to whole texels and quantize their size. Disable only to measure shimmer.</summary>
    public bool StableTexels { get; init; } = true;

    internal void Validate()
    {
        if (Cascades is < 1 or > MaxCascades)
            throw new ArgumentOutOfRangeException(nameof(Cascades), $"Expected one to {MaxCascades} cascades.");
        if (!float.IsFinite(Distance) || Distance <= 0)
            throw new ArgumentOutOfRangeException(nameof(Distance), "Expected a finite positive shadow distance.");
        if (!(SplitBlend is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(SplitBlend), "Expected a split blend in [0, 1].");
        if (!(Transition is >= 0 and <= .5f))
            throw new ArgumentOutOfRangeException(nameof(Transition), "Expected a transition fraction in [0, 0.5].");
        if (!(Softness is >= 0 and <= 10))
            throw new ArgumentOutOfRangeException(nameof(Softness), "Expected a softness radius in [0, 10] world units.");
        if (!(ContactLength is >= 0 and <= 10))
            throw new ArgumentOutOfRangeException(nameof(ContactLength), "Expected a contact length in [0, 10] world units.");
        if (Resolution is < 256 or > 2048 || (Resolution & (Resolution - 1)) != 0)
            throw new ArgumentOutOfRangeException(nameof(Resolution), "Expected a power of two from 256 to 2048.");
        if (!float.IsFinite(CasterReach) || CasterReach < 0)
            throw new ArgumentOutOfRangeException(nameof(CasterReach), "Expected a finite nonnegative caster reach.");
    }
}

/// <summary>One fitted cascade. Far is the view depth where it ends, Texel its world-space texel size.</summary>
public readonly record struct ShadowCascade(Matrix4x4 ViewProjection, Vector3 Center, float Radius, float Near,
    float Far, float Texel, float DepthRange);

/// <summary>Fits cascades to a camera. Pure and deterministic, so the CPU, SDL and WebGL agree exactly.</summary>
public static class SunCascades
{
    /// <summary>
    /// Split the camera frustum in view depth from <paramref name="eye"/> and fit one map per slice.
    /// Each slice is enclosed by a sphere, so rotating the camera never resizes a map.
    /// </summary>
    public static int Fit(Matrix4x4 viewProjection, Vector3 eye, Vector3 toSun, SunShadows settings,
        Span<ShadowCascade> cascades)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        if (cascades.Length < settings.Cascades)
            throw new ArgumentException($"Expected room for {settings.Cascades} cascades.", nameof(cascades));
        if (!float.IsFinite(toSun.LengthSquared()) || toSun.LengthSquared() < 1e-8f)
            throw new ArgumentException("Expected a finite nonzero sun direction.", nameof(toSun));
        if (!Matrix4x4.Invert(viewProjection, out var inverse))
            throw new ArgumentException("The camera view-projection is not invertible.", nameof(viewProjection));

        Span<Vector3> near = stackalloc Vector3[4], far = stackalloc Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? -1 : 1, y = (i & 2) == 0 ? -1 : 1;
            near[i] = Unproject(inverse, new(x, y, 0));
            far[i] = Unproject(inverse, new(x, y, 1));
        }
        var nearCenter = (near[0] + near[1] + near[2] + near[3]) * .25f;
        var farCenter = (far[0] + far[1] + far[2] + far[3]) * .25f;
        var forward = Vector3.Normalize(farCenter - nearCenter);
        float nearDepth = Vector3.Dot(nearCenter - eye, forward), farDepth = Vector3.Dot(farCenter - eye, forward);
        if (!float.IsFinite(nearDepth) || !float.IsFinite(farDepth) || farDepth <= nearDepth)
            throw new ArgumentException("Expected a finite camera frustum in front of the eye.", nameof(viewProjection));

        int count = settings.Cascades;
        float first = MathF.Max(nearDepth, .01f), last = MathF.Min(farDepth, MathF.Max(first + .01f, settings.Distance));
        var direction = Vector3.Normalize(toSun);
        var up = MathF.Abs(direction.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
        var rotation = Matrix4x4.CreateLookAt(Vector3.Zero, -direction, up);
        float previous = first;
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int c = 0; c < count; c++)
        {
            float t = (c + 1f) / count;
            float split = c == count - 1 ? last : float.Lerp(first + (last - first) * t,
                first * MathF.Pow(last / first, t), settings.SplitBlend);
            // Start early enough to contain the previous cascade's transition band.
            float start = c == 0 ? nearDepth : previous - (previous - (c == 1 ? first : cascades[c - 2].Far)) * settings.Transition;
            start = MathF.Max(nearDepth, start);
            for (int i = 0; i < 4; i++)
            {
                corners[i] = Vector3.Lerp(near[i], far[i], (start - nearDepth) / (farDepth - nearDepth));
                corners[i + 4] = Vector3.Lerp(near[i], far[i], (split - nearDepth) / (farDepth - nearDepth));
            }
            var center = Vector3.Zero;
            foreach (var corner in corners) center += corner;
            center /= 8;
            float radius = 0;
            foreach (var corner in corners) radius = MathF.Max(radius, Vector3.Distance(corner, center));
            float texel;
            var view = rotation;
            var local = Vector3.Transform(center, rotation);
            if (settings.StableTexels)
            {
                // Rotation changes the corners only by rounding error. Quantize the radius so
                // the projection keeps its exact size, then move the map in whole texels.
                radius = MathF.Ceiling(radius * 16 + .5f) / 16;
                texel = 2 * radius / settings.Resolution;
                local.X = MathF.Round(local.X / texel) * texel;
                local.Y = MathF.Round(local.Y / texel) * texel;
            }
            else texel = 2 * radius / settings.Resolution;
            float reach = settings.CasterReach + radius;
            view.M41 = -local.X;
            view.M42 = -local.Y;
            view.M43 = -local.Z - reach;
            float depthRange = reach + radius;
            var matrix = view * Matrix4x4.CreateOrthographic(2 * radius, 2 * radius, 0, depthRange);
            cascades[c] = new(matrix, center, radius, start, split, texel, depthRange);
            previous = split;
        }
        return count;
    }

    /// <summary>Camera forward direction from a view-projection, matching the shader's cascade selection.</summary>
    public static Vector3 Forward(Matrix4x4 viewProjection)
    {
        if (!Matrix4x4.Invert(viewProjection, out var inverse))
            throw new ArgumentException("The camera view-projection is not invertible.", nameof(viewProjection));
        return Vector3.Normalize(Unproject(inverse, new(0, 0, 1)) - Unproject(inverse, new(0, 0, 0)));
    }

    private static Vector3 Unproject(Matrix4x4 inverse, Vector3 ndc)
    {
        var p = Vector4.Transform(new Vector4(ndc, 1), inverse);
        return new Vector3(p.X, p.Y, p.Z) / p.W;
    }
}

/// <summary>
/// Shared native and browser uniform data for cascaded sun shadows. The std140 layout follows the
/// local lights in lit.frag: four cascade matrices, the camera inverse and view-projection, then
/// splits, texel sizes, depth ranges, the camera forward axis with the count, and the settings.
/// </summary>
public sealed class CascadeBuffer
{
    public const int Floats = 16 * SunShadows.MaxCascades + 32 + 20;
    public float[] Data { get; } = new float[Floats];
    private readonly ShadowCascade[] _cascades = new ShadowCascade[SunShadows.MaxCascades];

    /// <summary>Active cascades in the last update. Zero selects the single fitted map.</summary>
    public int Count { get; private set; }
    /// <summary>Tile edge in pixels for the active cascades, zero when off.</summary>
    public int Resolution { get; private set; }
    /// <summary>True when the frame needs the camera depth prepass for contact shadows.</summary>
    public bool Contact { get; private set; }
    public ReadOnlySpan<ShadowCascade> Cascades => _cascades.AsSpan(0, Count);

    public Matrix4x4 Matrix(int cascade) => MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan())[cascade];

    public void Update(Scene scene)
    {
        Array.Clear(Data);
        Count = Resolution = 0;
        Contact = false;
        if (scene.Lighting is not { } sun) return;
        // Refraction projects through the camera, also without cascades.
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan());
        Matrix4x4.Invert(scene.ViewProjection, out var inverse);
        matrices[4] = inverse;
        matrices[5] = scene.ViewProjection;
        if (scene.SunShadows is not { } settings) return;
        var eye = new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z);
        var toSun = new Vector3(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z);
        Count = SunCascades.Fit(scene.ViewProjection, eye, toSun, settings, _cascades);
        Resolution = settings.Resolution;
        Contact = settings.ContactLength > 0;
        for (int i = 0; i < Count; i++)
        {
            ref readonly var c = ref _cascades[i];
            matrices[i] = c.ViewProjection;
            Data[96 + i] = c.Far;
            Data[100 + i] = c.Texel;
            Data[104 + i] = c.DepthRange;
        }
        var forward = SunCascades.Forward(scene.ViewProjection);
        (Data[108], Data[109], Data[110], Data[111]) = (forward.X, forward.Y, forward.Z, Count);
        (Data[112], Data[113], Data[114], Data[115]) =
            // The near plane positions the first transition band like a previous split.
            (settings.Transition, settings.Softness, settings.ContactLength, MathF.Max(_cascades[0].Near, .01f));
    }

    /// <summary>
    /// Copy the cascades for a camera view at <paramref name="viewEye"/>. The shaders measure depth
    /// from the drawing camera's eye along the main camera's forward axis, so the splits shift to
    /// select the same cascade for each world point. Points beyond the main camera's cascades stay
    /// unshadowed. Views have no depth prepass, so contact shadows are off.
    /// </summary>
    public void CopyForView(Span<float> destination, Vector3 mainEye, Vector3 viewEye) =>
        CopyForView(destination, mainEye, viewEye, null);

    /// <summary>As above, replacing the camera matrices with the view's own projection.</summary>
    public void CopyForView(Span<float> destination, Vector3 mainEye, Vector3 viewEye, Matrix4x4? viewProjection)
    {
        Data.CopyTo(destination);
        if (viewProjection is { } camera && Matrix4x4.Invert(camera, out var inverse))
        {
            var matrices = MemoryMarshal.Cast<float, Matrix4x4>(destination);
            matrices[4] = inverse;
            matrices[5] = camera;
        }
        if (Count == 0) return;
        float shift = Vector3.Dot(viewEye - mainEye, new Vector3(Data[108], Data[109], Data[110]));
        for (int i = 0; i < Count; i++) destination[96 + i] -= shift;
        destination[115] -= shift;
        destination[114] = 0;
    }
}
