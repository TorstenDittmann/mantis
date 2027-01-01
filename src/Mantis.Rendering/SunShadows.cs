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
    /// <summary>Allowed deviation in each cascade's texels for projected resident LOD.
    /// Zero (the default) keeps the finest geometry regardless of the camera's pixel budget.</summary>
    public float LodTexelError { get; init; }
    /// <summary>Space behind each slice, toward the sun, from which casters still reach it.</summary>
    public float CasterReach { get; init; } = 40;
    /// <summary>Snap cascade origins to whole texels and quantize their size. Disable only to measure shimmer.</summary>
    public bool StableTexels { get; init; } = true;
    /// <summary>
    /// Extra map radius around each slice, as a fraction of the slice radius. A map then holds still
    /// until its slice drifts into the margin, so the hosts keep static casters cached while the camera
    /// moves. Wider margins redraw less often and spread each texel wider. Zero refits every frame.
    /// </summary>
    public float CacheMargin { get; init; } = .1f;
    /// <summary>
    /// Cache depth for static casters (see <see cref="Batch.StaticShadow"/>) and refresh it when
    /// maps or casters change. Costs one extra atlas of memory. Disable to draw every caster every frame.
    /// </summary>
    public bool CacheStatic { get; init; } = true;
    /// <summary>With CacheStatic, restrict caster invalidation to intersecting cascades and
    /// reuse the sampled atlas when no overlay needs drawing or erasing. Ranged resident pages
    /// and explicitly stable vertex programs can participate. Off by default.</summary>
    public bool ReuseTiles { get; init; }
    /// <summary>With ReuseTiles, store moving sun casters in a separate layer of the depth atlas.
    /// Each tap compares the closer of the two depths. Disable for the copy-based path.</summary>
    public bool LayeredDepth { get; init; } = true;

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
        if (!(LodTexelError >= 0 && float.IsFinite(LodTexelError)))
            throw new ArgumentOutOfRangeException(nameof(LodTexelError));
        if (Resolution is < 256 or > 2048 || (Resolution & (Resolution - 1)) != 0)
            throw new ArgumentOutOfRangeException(nameof(Resolution), "Expected a power of two from 256 to 2048.");
        if (!float.IsFinite(CasterReach) || CasterReach < 0)
            throw new ArgumentOutOfRangeException(nameof(CasterReach), "Expected a finite nonnegative caster reach.");
        if (!(CacheMargin is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(CacheMargin), "Expected a cache margin in [0, 1].");
    }
}

/// <summary>One fitted cascade. Far is the view depth where it ends, Texel its world-space texel size.</summary>
public readonly record struct ShadowCascade(Matrix4x4 ViewProjection, Vector3 Center, float Radius, float Near,
    float Far, float Texel, float DepthRange);

/// <summary>Fits cascades to a camera. Pure and deterministic, so every host agrees exactly.</summary>
public static class SunCascades
{
    /// <summary>
    /// Split the camera frustum in view depth from <paramref name="eye"/> and fit one map per slice.
    /// Each slice is enclosed by a sphere, so rotating the camera never resizes a map.
    /// </summary>
    public static int Fit(Matrix4x4 viewProjection, Vector3 eye, Vector3 toSun, SunShadows settings,
        Span<ShadowCascade> cascades) => Fit(viewProjection, eye, toSun, settings, cascades, default);

    /// <summary>
    /// As above, keeping each map of <paramref name="previous"/> whose slice still lies inside it with
    /// the same filter margin a fresh fit leaves. A kept map has the same matrix, so its static casters
    /// need no redraw. Pass the previous fit only for the same sun direction and settings. Without
    /// <see cref="SunShadows.CacheMargin"/> every map is refitted.
    /// </summary>
    public static int Fit(Matrix4x4 viewProjection, Vector3 eye, Vector3 toSun, SunShadows settings,
        Span<ShadowCascade> cascades, ReadOnlySpan<ShadowCascade> previous)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        if (cascades.Length < settings.Cascades)
            throw new ArgumentException($"Expected room for {settings.Cascades} cascades.", nameof(cascades));
        if (!float.IsFinite(toSun.LengthSquared()) || toSun.LengthSquared() < 1e-8f)
            throw new ArgumentException("Expected a finite nonzero sun direction.", nameof(toSun));

        // A distant far plane comes from subtracting nearly equal float columns. Its slight
        // tilt can move the far corners by meters as the camera turns. Only intersect it
        // on the center ray. Advance the four side rays by the same depth in parallel planes.
        var forward = Axis(viewProjection, out var nearCenter, out var farCenter);
        float depthRate = Vector3.Dot(forward, new(viewProjection.M13, viewProjection.M23, viewProjection.M33));
        Span<Vector3> near = stackalloc Vector3[4], rays = stackalloc Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float x = (i & 1) == 0 ? -1 : 1, y = (i & 2) == 0 ? -1 : 1;
            if (!Corner(viewProjection, x, y, 0, out near[i], out var ray))
                throw new ArgumentException("The camera view-projection is not invertible.", nameof(viewProjection));
            rays[i] = ray * depthRate;
        }
        float nearDepth = Vector3.Dot(nearCenter - eye, forward), farDepth = Vector3.Dot(farCenter - eye, forward);
        if (!float.IsFinite(nearDepth) || !float.IsFinite(farDepth) || farDepth <= nearDepth)
            throw new ArgumentException("Expected a finite camera frustum in front of the eye.", nameof(viewProjection));

        int count = settings.Cascades;
        float first = MathF.Max(nearDepth, .01f), last = MathF.Min(farDepth, MathF.Max(first + .01f, settings.Distance));
        // Logarithmic splits amplify tiny errors in near depth far from the origin. Round
        // the input to millimeters for split placement only. Keep the true transition bounds.
        float splitNear = settings.StableTexels ? MathF.Round(first * 1000) / 1000 : first;
        var direction = Vector3.Normalize(toSun);
        var up = MathF.Abs(direction.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
        var rotation = Matrix4x4.CreateLookAt(Vector3.Zero, -direction, up);
        float prior = first;
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int c = 0; c < count; c++)
        {
            float t = (c + 1f) / count;
            float split = c == count - 1 ? last : float.Lerp(splitNear + (last - splitNear) * t,
                splitNear * MathF.Pow(last / splitNear, t), settings.SplitBlend);
            // Start early enough to contain the previous cascade's transition band.
            float start = c == 0 ? nearDepth : prior - (prior - (c == 1 ? first : cascades[c - 2].Far)) * settings.Transition;
            start = MathF.Max(nearDepth, start);
            for (int i = 0; i < 4; i++)
            {
                corners[i] = near[i] + rays[i] * (start - nearDepth);
                corners[i + 4] = near[i] + rays[i] * (split - nearDepth);
            }
            var center = Vector3.Zero;
            foreach (var corner in corners) center += corner;
            center /= 8;
            float radiusSquared = 0;
            foreach (var corner in corners) radiusSquared = MathF.Max(radiusSquared, Vector3.DistanceSquared(corner, center));
            float radius = MathF.Sqrt(radiusSquared);
            // Rotation changes the corners only by rounding error. Quantize the radius so
            // the projection keeps its exact size.
            float slice = settings.StableTexels ? MathF.Ceiling(radius * 16 + .5f) / 16 : radius;
            radius = settings.CacheMargin == 0 ? slice
                : settings.StableTexels ? MathF.Ceiling(slice * (1 + settings.CacheMargin) * 16) / 16
                : slice * (1 + settings.CacheMargin);
            if (c < previous.Length && settings.CacheMargin > 0 && Holds(previous[c], center, slice, radius, settings))
            {
                cascades[c] = previous[c] with { Center = center, Near = start, Far = split };
                prior = split;
                continue;
            }
            float texel = 2 * radius / settings.Resolution;
            var view = rotation;
            var local = Vector3.Transform(center, rotation);
            if (settings.StableTexels)
            {
                // Move the map in whole texels.
                local.X = MathF.Round(local.X / texel) * texel;
                local.Y = MathF.Round(local.Y / texel) * texel;
            }
            float reach = settings.CasterReach + radius;
            view.M41 = -local.X;
            view.M42 = -local.Y;
            view.M43 = -local.Z - reach;
            float depthRange = reach + radius;
            var matrix = view * Matrix4x4.CreateOrthographic(2 * radius, 2 * radius, 0, depthRange);
            cascades[c] = new(matrix, center, radius, start, split, texel, depthRange);
            prior = split;
        }
        return count;
    }

    // How much smaller a fresh map may be before it replaces a kept one, so that zooming in still sharpens the shadows.
    private const float Shrink = .85f;

    // The slice sphere must stay inside the kept map, and the caster reach toward the sun with it. A slice that grows, as
    // when the view widens, uses up the margin like one that moves.
    private static bool Holds(in ShadowCascade map, Vector3 center, float slice, float radius, SunShadows settings)
    {
        if (radius < map.Radius * Shrink || map.DepthRange != settings.CasterReach + map.Radius + map.Radius) return false;
        var p = Vector4.Transform(new Vector4(center, 1), map.ViewProjection);
        float side = 1 - slice / map.Radius, depth = p.Z * map.DepthRange;
        return MathF.Abs(p.X) <= side && MathF.Abs(p.Y) <= side
            && depth >= settings.CasterReach + slice && depth <= map.DepthRange - slice;
    }

    // The world point at a position in normalized device coordinates, where three planes of the projection meet. A near
    // plane at centimeters and a far one at a kilometer leave a float inverse with errors of decimeters, so a map would
    // change its size from frame to frame. Doubles keep the corners on their rays.
    private static bool Corner(in Matrix4x4 m, double x, double y, double z, out Vector3 point, out Vector3 ray)
    {
        double ax = m.M11 - x * m.M14, ay = m.M21 - x * m.M24, az = m.M31 - x * m.M34, aw = m.M41 - x * m.M44;
        double bx = m.M12 - y * m.M14, by = m.M22 - y * m.M24, bz = m.M32 - y * m.M34, bw = m.M42 - y * m.M44;
        double cx = m.M13 - z * m.M14, cy = m.M23 - z * m.M24, cz = m.M33 - z * m.M34, cw = m.M43 - z * m.M44;
        double ux = by * cz - bz * cy, uy = bz * cx - bx * cz, uz = bx * cy - by * cx;
        double determinant = ax * ux + ay * uy + az * uz;
        double vx = cy * az - cz * ay, vy = cz * ax - cx * az, vz = cx * ay - cy * ax;
        double wx = ay * bz - az * by, wy = az * bx - ax * bz, wz = ax * by - ay * bx;
        // The cross product of the two side plane normals points along the ray.
        // Dividing by its dot with the third normal gives one unit of travel in that plane's depth.
        double scale = 1 / determinant;
        ray = new((float)(wx * scale), (float)(wy * scale), (float)(wz * scale));
        point = new((float)(-(aw * ux + bw * vx + cw * wx) * scale),
            (float)(-(aw * uy + bw * vy + cw * wy) * scale), (float)(-(aw * uz + bw * vz + cw * wz) * scale));
        return determinant != 0 && double.IsFinite(determinant);
    }

    /// <summary>Camera forward direction from a view-projection, matching the shader's cascade selection.</summary>
    public static Vector3 Forward(Matrix4x4 viewProjection) => Axis(viewProjection, out _, out _);

    private static Vector3 Axis(in Matrix4x4 viewProjection, out Vector3 near, out Vector3 far)
    {
        if (!Corner(viewProjection, 0, 0, 0, out near, out _) || !Corner(viewProjection, 0, 0, 1, out far, out _))
            throw new ArgumentException("The camera view-projection is not invertible.", nameof(viewProjection));
        return Vector3.Normalize(far - near);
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

    public void Update(Scene scene) => Update(scene, scene.ViewProjection);

    /// <summary>
    /// As above, fitting the maps to <paramref name="fitCamera"/>, the camera the game culled with.
    /// A temporal frame passes its unjittered camera, so culling and drawing share the same maps.
    /// </summary>
    public void Update(Scene scene, Matrix4x4 fitCamera)
    {
        Array.Clear(Data);
        Count = Resolution = 0;
        Contact = false;
        if (scene.Lighting is not { } sun) return;
        // Refraction projects through the camera, also without cascades.
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan());
        ReversedDepth.Inverse(scene.ViewProjection, out var inverse);
        matrices[4] = inverse;
        matrices[5] = ReversedDepth.Of(scene.ViewProjection);
        if (scene.SunShadows is not { } settings) return;
        var fitted = scene.FitSunCascades(fitCamera);
        fitted.CopyTo(_cascades);
        Count = fitted.Length;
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
        var forward = SunCascades.Forward(fitCamera);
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
        if (viewProjection is { } camera && ReversedDepth.Inverse(camera, out var inverse))
        {
            var matrices = MemoryMarshal.Cast<float, Matrix4x4>(destination);
            matrices[4] = inverse;
            matrices[5] = ReversedDepth.Of(camera);
        }
        if (Count == 0) return;
        float shift = Vector3.Dot(viewEye - mainEye, new Vector3(Data[108], Data[109], Data[110]));
        for (int i = 0; i < Count; i++) destination[96 + i] -= shift;
        destination[115] -= shift;
        destination[114] = 0;
    }
}
