using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>A finite point or spot source for PBR surfaces. Intensity is linear RGB at unit distance.</summary>
public readonly record struct LocalLight
{
    /// <summary>Sources per scene. A clustered grid limits each pixel to the sources whose range reaches it.</summary>
    public const int Limit = 1024;
    /// <summary>Sources that may request shadows. Each one reserves a row of the shadow atlas.</summary>
    public const int ShadowLimit = 4;
    public Vector3 Position { get; init; }
    public Vector3 Intensity { get; init; }
    public float Range { get; init; }
    public bool Shadows { get; init; }
    public bool IsSpot { get; private init; }
    public Vector3 Direction { get; init; }
    public float InnerAngle { get; init; }
    public float OuterAngle { get; init; }
    /// <summary>
    /// Scale for this light in the fog, multiplied into <see cref="Atmosphere.LocalLights"/>. One by default. Zero
    /// keeps the light on surfaces and out of the fog.
    /// </summary>
    public float Scatter { get; init; } = 1;
    /// <summary>
    /// Scale for the specular highlight on surfaces. One, the default, is physical. Zero leaves only diffuse light, so
    /// wet or polished ground does not glint and metals receive nothing from this light.
    /// </summary>
    public float Specular { get; init; } = 1;

    /// <summary>A light with the default scales. Prefer <see cref="Point"/> and <see cref="Spot"/>.</summary>
    public LocalLight() { }

    public static LocalLight Point(Vector3 position, Vector3 intensity, float range, bool shadows = false) =>
        new() { Position = position, Intensity = intensity, Range = range, Shadows = shadows };

    /// <summary>Cone half angles in radians, measured from the light's outward direction.</summary>
    public static LocalLight Spot(Vector3 position, Vector3 intensity, float range,
        Vector3 direction, float innerAngle, float outerAngle, bool shadows = false) =>
        Point(position, intensity, range, shadows) with
        {
            IsSpot = true, Direction = direction, InnerAngle = innerAngle, OuterAngle = outerAngle
        };

    internal bool Casts => Shadows && Intensity != Vector3.Zero;

    internal void Validate()
    {
        if (!float.IsFinite(Position.LengthSquared()) || !float.IsFinite(Intensity.LengthSquared()) ||
            Intensity.X < 0 || Intensity.Y < 0 || Intensity.Z < 0)
            throw new ArgumentException("Expected a finite local light position and nonnegative RGB intensity.");
        if (!float.IsFinite(Range) || Range < .01f)
            throw new ArgumentOutOfRangeException(nameof(Range), "Expected a finite light range of at least 0.01.");
        if (!float.IsFinite(Scatter) || Scatter < 0)
            throw new ArgumentOutOfRangeException(nameof(Scatter), "Expected a finite nonnegative fog scale.");
        if (!float.IsFinite(Specular) || Specular < 0)
            throw new ArgumentOutOfRangeException(nameof(Specular), "Expected a finite nonnegative highlight scale.");
        if (!IsSpot) return;
        if (!float.IsFinite(Direction.LengthSquared()) || Direction.LengthSquared() < 1e-8f)
            throw new ArgumentException("Expected a finite nonzero spot direction.");
        if (!(0 <= InnerAngle && InnerAngle < OuterAngle && OuterAngle < MathF.PI / 2 &&
            MathF.Cos(InnerAngle) > MathF.Cos(OuterAngle)))
            throw new ArgumentException("Expected distinct spot cones with 0 <= inner < outer < pi/2 radians.");
    }
}

/// <summary>
/// Reusable light data shared by native and browser hosts. Update after validating a scene.
/// <see cref="Data"/> is a small uniform block: a header, the cluster grid, then six shadow matrices per shadow slot.
/// <see cref="Texels"/> is an RGBA32F texture <see cref="TextureWidth"/> texels wide. It holds four texels per light,
/// one (first, count) range per cluster packed two to a texel, then light indices packed four to a texel.
/// </summary>
public sealed class LocalLightBuffer
{
    public const int Columns = 6;
    public const int Rows = LocalLight.ShadowLimit;
    /// <summary>Screen tiles across and down NDC, and distance slices from the eye.</summary>
    public const int TilesX = 16, TilesY = 9, Slices = 24;
    public const int Clusters = TilesX * TilesY * Slices;
    public const int TextureWidth = 256;
    /// <summary>
    /// Texture rows the cluster lists may fill. WebGL 2 guarantees 2,048 texels per side, so 524,288 texels
    /// hold the records, ranges and about two million light-cluster pairs. Lists past that are truncated.
    /// </summary>
    public const int MaxTextureRows = 2048;
    private const int MatrixOffset = 4 * 3;
    // The std140 block in lit.frag has three header vectors, then six matrices per shadow slot.
    public const int Floats = MatrixOffset + Columns * Rows * 16;
    public float[] Data { get; } = new float[Floats];
    public int[] Tiles { get; } = new int[Columns * Rows];
    public int ShadowFaces { get; private set; }
    /// <summary>Shadowed lights that did not fit Scene.LocalShadowBudget in the last update.</summary>
    public int ShadowsDropped { get; private set; }
    /// <summary>RGBA32F texel data. Only the first <see cref="TextureRows"/> rows are meaningful.</summary>
    public float[] Texels { get; private set; } = [];
    public int TextureRows { get; private set; }
    /// <summary>Sources in the scene, lit or not, at the last update.</summary>
    public int Lights { get; private set; }
    /// <summary>Lights inside the view with nonzero intensity.</summary>
    public int VisibleLights { get; private set; }
    /// <summary>Light and cluster pairs. Their sum bounds the per-pixel shading work.</summary>
    public int Assignments { get; private set; }
    /// <summary>The longest list in one cluster before any truncation: the worst per-pixel light loop.</summary>
    public int PeakClusterLights { get; private set; }
    /// <summary>
    /// Light-cluster pairs dropped to fit <see cref="MaxTextureRows"/>. Every list is cut to the same length,
    /// keeping its lowest light indices, so nonzero values mean some pixels miss light.
    /// </summary>
    public int Overflow { get; private set; }
    /// <summary>CPU milliseconds spent in the last <see cref="Update(Scene, Matrix4x4, Vector3)"/>.</summary>
    public double BuildMs { get; private set; }

    private readonly int[] _counts = new int[Clusters];
    private readonly int[] _first = new int[Clusters];
    private readonly int[] _ends = new int[Clusters];
    private (int X0, int X1, int Y0, int Y1, int S0, int S1)[] _bounds = [];
    // Per tile: the unit axis of the cone through its corner rays, and the cone's half angle.
    private readonly Vector3[] _corners = new Vector3[(TilesX + 1) * (TilesY + 1)];
    private readonly (Vector3 Axis, float Angle, float Cos, float Sin)[] _cones =
        new (Vector3, float, float, float)[TilesX * TilesY];
    // Per light and slice: the reach plus a margin, with its cosine and sine, so tile tests need no arc cosine.
    private float[] _reach = [], _reachCos = [], _reachSin = [];
    private readonly bool[] _granted = new bool[LocalLight.Limit];

    // Rank casters by the distance from the eye to their range, then by index, and admit
    // each one whose faces still fit. A point light costs six projections, a spotlight one.
    private void Grant(Scene scene)
    {
        var lights = scene.LocalLights;
        Array.Clear(_granted);
        if (scene.LocalShadowBudget < 0)
            throw new ArgumentOutOfRangeException(nameof(scene.LocalShadowBudget), "Expected a nonnegative shadow budget.");
        Span<int> order = stackalloc int[Rows];
        Span<float> distance = stackalloc float[Rows];
        int casters = 0;
        var sun = scene.Lighting.GetValueOrDefault();
        var eye = new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z);
        for (int i = 0; i < lights.Length && casters < Rows; i++)
        {
            if (!lights[i].Casts) continue;
            float d = MathF.Max(0, Vector3.Distance(eye, lights[i].Position) - lights[i].Range);
            int at = casters++;
            while (at > 0 && distance[at - 1] > d)
            {
                order[at] = order[at - 1];
                distance[at] = distance[at - 1];
                at--;
            }
            order[at] = i;
            distance[at] = d;
        }
        int budget = scene.LocalShadowBudget;
        foreach (int i in order[..casters])
        {
            int faces = lights[i].IsSpot ? 1 : Columns;
            if (faces <= budget)
            {
                _granted[i] = true;
                budget -= faces;
            }
            else ShadowsDropped++;
        }
    }

    public Matrix4x4 Matrix(int tile) => MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(MatrixOffset))[tile];

    public void Update(Scene scene) => Update(scene, false);

    /// <summary>
    /// Build the main camera's clusters. <paramref name="refraction"/> tells mapped materials that the frame
    /// holds a copy of the opaque world, as in <see cref="FrameResource.RefractionColor"/>.
    /// </summary>
    public void Update(Scene scene, bool refraction)
    {
        Update(scene, scene.ViewProjection,
            scene.Lighting is { } sun ? new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z) : Vector3.Zero);
        Data[RefractionFlag] = refraction ? 1 : 0;
    }

    // The last component of the third header vector. Camera views draw without an opaque copy.
    private const int RefractionFlag = 11;

    /// <summary>Build the clusters for another camera, such as a <see cref="CameraView"/>.</summary>
    public void Update(Scene scene, Matrix4x4 viewProjection, Vector3 eye)
    {
        long start = Stopwatch.GetTimestamp();
        try { Build(scene, viewProjection, eye); }
        finally { BuildMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds; }
    }

    private void Build(Scene scene, Matrix4x4 viewProjection, Vector3 eye)
    {
        var lights = scene.LocalLights;
        ShadowFaces = ShadowsDropped = 0;
        Grant(scene);
        Array.Clear(Data, 0, MatrixOffset);
        Data[0] = Lights = lights.Length;
        // The spare header components control IBL. Zero intensity removes ambient light.
        if (scene.Environment is { } env)
        {
            Data[1] = env.Intensity;
            (Data[3], Data[2]) = MathF.SinCos(env.Rotation);
        }
        else Data[1] = -1;
        VisibleLights = Assignments = TextureRows = PeakClusterLights = Overflow = 0;
        if (lights.Length == 0) return;

        int headerStart = 4 * lights.Length, indexStart = headerStart + Clusters / 2;
        Reserve(indexStart);
        var texels = MemoryMarshal.Cast<float, Vector4>(Texels.AsSpan());
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(MatrixOffset));
        int slot = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            // Slots follow the shadow requests, so dimming a source never moves another source's row.
            int shadow = light.Shadows ? slot++ : -1;
            var axis = light.IsSpot ? Vector3.Normalize(light.Direction) : Vector3.Zero;
            texels[4 * i] = new(light.Position, light.Range);
            texels[4 * i + 1] = new(light.Intensity, light.IsSpot ? 1 : 0);
            texels[4 * i + 2] = new(axis, light.IsSpot ? MathF.Cos(light.OuterAngle) : 0);
            texels[4 * i + 3] = new(light.IsSpot ? MathF.Cos(light.InnerAngle) : 0, _granted[i] ? shadow + 1 : 0,
                light.Scatter, light.Specular);
            if (!_granted[i]) continue;

            float fov = light.IsSpot ? light.OuterAngle * 2 : MathF.PI / 2;
            var projection = Matrix4x4.CreatePerspectiveFieldOfView(fov, 1, MathF.Min(.02f, light.Range * .005f), light.Range);
            for (int face = 0; face < (light.IsSpot ? 1 : Columns); face++)
            {
                var forward = light.IsSpot ? axis : face switch
                {
                    0 => Vector3.UnitX, 1 => -Vector3.UnitX,
                    2 => Vector3.UnitY, 3 => -Vector3.UnitY,
                    4 => Vector3.UnitZ, _ => -Vector3.UnitZ
                };
                var up = MathF.Abs(forward.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
                int tile = shadow * Columns + face;
                Tiles[ShadowFaces++] = tile;
                matrices[tile] = Matrix4x4.CreateLookTo(light.Position, forward, up) * projection;
            }
        }

        float far = 0;
        foreach (ref readonly var light in lights.AsSpan())
            if (light.Intensity != Vector3.Zero)
                far = MathF.Max(far, Vector3.Distance(light.Position, eye) + light.Range);
        // Exponential slices from near to the farthest lit point. Pixels beyond it receive no local light.
        float closest = far;
        foreach (ref readonly var light in lights.AsSpan())
            if (light.Intensity != Vector3.Zero)
                closest = MathF.Min(closest, Vector3.Distance(light.Position, eye) - light.Range);
        // No light reaches nearer than the closest sphere, so the first slice can start there.
        float near = MathF.Max(MathF.Max(1e-3f, far / 1000), closest), scale = far > near ? Slices / MathF.Log(far / near) : 0;
        Data[4] = TilesX;
        Data[5] = TilesY;
        Data[6] = Slices;
        Data[7] = headerStart;
        Data[8] = near;
        Data[9] = scale;
        Data[10] = indexStart;

        Array.Clear(_counts);
        if (_bounds.Length < lights.Length) _bounds = new (int, int, int, int, int, int)[LocalLight.Limit];
        if (_reach.Length < lights.Length * Slices)
        {
            _reach = new float[LocalLight.Limit * Slices];
            _reachCos = new float[LocalLight.Limit * Slices];
            _reachSin = new float[LocalLight.Limit * Slices];
        }
        bool cones = Cones(viewProjection, eye);
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            _bounds[i] = (0, -1, 0, -1, 0, -1);
            if (light.Intensity == Vector3.Zero || scale == 0) continue;
            float distance = Vector3.Distance(light.Position, eye);
            // Widen both ends slightly so CPU and GPU rounding cannot drop a boundary pixel.
            int s0 = Slice(MathF.Max(0, distance - light.Range) * .999f, near, scale);
            int s1 = Math.Min(Slices - 1, Slice((distance + light.Range) * 1.001f, near, scale));
            if (!ScreenBounds(light.Position, light.Range, distance, viewProjection, out var min, out var max)) continue;
            int x0 = Tile(min.X, TilesX), x1 = Tile(max.X, TilesX);
            int y0 = Tile(min.Y, TilesY), y1 = Tile(max.Y, TilesY);
            _bounds[i] = (x0, x1, y0, y1, s0, s1);
            VisibleLights++;
            var direction = distance > 0 ? (light.Position - eye) / distance : Vector3.Zero;
            for (int s = s0; s <= s1; s++)
            {
                int at = i * Slices + s;
                float reach = cones && distance > 0 ? Reach(distance, light.Range, s, near, scale) : MathF.PI;
                // Widen by two milliradians so CPU and GPU rounding cannot drop a boundary pixel.
                _reach[at] = reach >= MathF.PI ? MathF.PI : reach + 2e-3f;
                (_reachSin[at], _reachCos[at]) = MathF.SinCos(_reach[at]);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (Covers(direction, at, x, y))
                        _counts[(s * TilesY + y) * TilesX + x]++;
            }
        }
        int limit = Limit(indexStart);
        for (int c = 0; c < Clusters; c++)
        {
            PeakClusterLights = Math.Max(PeakClusterLights, _counts[c]);
            int kept = Math.Min(_counts[c], limit);
            Overflow += _counts[c] - kept;
            _first[c] = Assignments;
            _ends[c] = Assignments + kept;
            Assignments += kept;
            _counts[c] = kept;
        }
        Reserve(indexStart + (Assignments + 3) / 4);
        var ranges = Texels.AsSpan(4 * headerStart, 2 * Clusters);
        var indices = Texels.AsSpan(4 * indexStart, Assignments);
        for (int c = 0; c < Clusters; c++)
        {
            ranges[2 * c] = _first[c];
            ranges[2 * c + 1] = _counts[c];
            _counts[c] = _first[c];
        }
        // Ascending light order within each cluster keeps both hosts' sums identical.
        for (int i = 0; i < lights.Length; i++)
        {
            var (x0, x1, y0, y1, s0, s1) = _bounds[i];
            var offset = lights[i].Position - eye;
            float distance = offset.Length();
            var direction = distance > 0 ? offset / distance : Vector3.Zero;
            for (int s = s0; s <= s1; s++)
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int c = (s * TilesY + y) * TilesX + x;
                if (_counts[c] < _ends[c] && Covers(direction, i * Slices + s, x, y))
                    indices[_counts[c]++] = i;
            }
        }
    }

    // The longest list every cluster may keep so that all of them fit MaxTextureRows.
    private int Limit(int indexStart)
    {
        long capacity = 4L * (MaxTextureRows * TextureWidth - indexStart), total = 0;
        int peak = 0;
        foreach (int count in _counts)
        {
            total += count;
            peak = Math.Max(peak, count);
        }
        if (total <= capacity) return peak;
        int low = 0, high = peak;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            long sum = 0;
            foreach (int count in _counts) sum += Math.Min(count, middle);
            if (sum <= capacity) low = middle;
            else high = middle - 1;
        }
        return low;
    }

    // Build a cone per screen tile when every tile corner ray starts at the eye.
    // Other projections, or an eye that does not match the camera, keep the screen boxes alone.
    private bool Cones(Matrix4x4 viewProjection, Vector3 eye)
    {
        if (!Matrix4x4.Invert(viewProjection, out var inverse)) return false;
        for (int y = 0; y <= TilesY; y++)
        for (int x = 0; x <= TilesX; x++)
        {
            float u = 2f * x / TilesX - 1, v = 2f * y / TilesY - 1;
            var a = Vector4.Transform(new Vector4(u, v, 0, 1), inverse);
            var b = Vector4.Transform(new Vector4(u, v, .5f, 1), inverse);
            if (a.W == 0 || b.W == 0) return false;
            var p = new Vector3(a.X, a.Y, a.Z) / a.W;
            var q = new Vector3(b.X, b.Y, b.Z) / b.W;
            var ray = q - p;
            float length = ray.Length(), reach = (p - eye).Length();
            if (!float.IsFinite(length) || length < 1e-6f) return false;
            ray /= length;
            // The eye must lie behind the near plane on this line.
            if (Vector3.Cross(p - eye, ray).Length() > 1e-3f * MathF.Max(1, reach) || Vector3.Dot(p - eye, ray) < -1e-4f)
                return false;
            _corners[y * (TilesX + 1) + x] = Vector3.Normalize(q - eye);
        }
        for (int y = 0; y < TilesY; y++)
        for (int x = 0; x < TilesX; x++)
        {
            int c = y * (TilesX + 1) + x;
            var a = _corners[c]; var b = _corners[c + 1];
            var d = _corners[c + TilesX + 1]; var e = _corners[c + TilesX + 2];
            var axis = Vector3.Normalize(a + b + d + e);
            float cos = MathF.Min(MathF.Min(Vector3.Dot(axis, a), Vector3.Dot(axis, b)),
                MathF.Min(Vector3.Dot(axis, d), Vector3.Dot(axis, e)));
            // Caps under 90 degrees are convex, so containing the corners contains the tile.
            if (cos <= .05f) return false;
            float angle = MathF.Acos(Math.Clamp(cos, -1, 1));
            _cones[y * TilesX + x] = (axis, angle, MathF.Cos(angle), MathF.Sin(angle));
        }
        return true;
    }

    // Widest angle from the light's direction at which a point between the slice's
    // radial bounds can still lie inside the light's sphere.
    private static float Reach(float distance, float range, int slice, float near, float scale)
    {
        float a = slice == 0 ? 0 : near * MathF.Exp(slice / scale) * .998f;
        float b = near * MathF.Exp((slice + 1) / scale) * 1.002f;
        a = MathF.Max(a, distance - range);
        b = MathF.Min(b, distance + range);
        if (a <= range - distance) return MathF.PI;
        // The angle peaks where the ray is tangent to the sphere.
        float t = Math.Clamp(MathF.Sqrt(MathF.Max(0, distance * distance - range * range)), a, MathF.Max(a, b));
        if (t <= 0) return MathF.PI;
        float cos = (distance * distance + t * t - range * range) / (2 * distance * t);
        return MathF.Acos(Math.Clamp(cos, -1, 1));
    }

    // The angle between the light's direction and the tile's axis is at most the tile's half angle plus the
    // light's reach. Compare cosines: cos(between) >= cos(angle + reach) while angle + reach stays under pi.
    private bool Covers(Vector3 direction, int at, int x, int y)
    {
        float reach = _reach[at];
        if (reach >= MathF.PI) return true;
        var (axis, angle, cos, sin) = _cones[y * TilesX + x];
        if (angle + reach >= MathF.PI) return true;
        return Vector3.Dot(axis, direction) >= cos * _reachCos[at] - sin * _reachSin[at];
    }

    private void Reserve(int texels)
    {
        TextureRows = (texels + TextureWidth - 1) / TextureWidth;
        int length = TextureRows * TextureWidth * 4;
        if (Texels.Length >= length) return;
        // Grow in steps of 16 rows so hosts rarely reallocate their textures.
        var larger = new float[(TextureRows + 15) / 16 * 16 * TextureWidth * 4];
        Texels.CopyTo(larger, 0);
        Texels = larger;
    }

    private static int Slice(float distance, float near, float scale) =>
        distance <= near ? 0 : (int)MathF.Floor(MathF.Log(distance / near) * scale);

    private static int Tile(float ndc, int tiles) => Math.Clamp((int)MathF.Floor((ndc * .5f + .5f) * tiles), 0, tiles - 1);

    // Normalized device bounds of the light's world box. Returns false outside the view.
    private static bool ScreenBounds(Vector3 center, float range, float distance, Matrix4x4 viewProjection,
        out Vector2 min, out Vector2 max)
    {
        min = new(-1);
        max = new(1);
        if (distance <= range) return true;
        if (!Geometry.Visible(center - new Vector3(range), center + new Vector3(range), viewProjection)) return false;
        var lo = new Vector2(float.MaxValue);
        var hi = new Vector2(float.MinValue);
        for (int corner = 0; corner < 8; corner++)
        {
            var p = center + range * new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
            var clip = Vector4.Transform(new Vector4(p, 1), viewProjection);
            // A corner at or behind the eye plane has no bounded projection.
            if (clip.W <= 1e-5f) return true;
            var ndc = new Vector2(clip.X, clip.Y) / clip.W;
            lo = Vector2.Min(lo, ndc);
            hi = Vector2.Max(hi, ndc);
        }
        const float margin = 1e-3f;
        min = Vector2.Max(lo - new Vector2(margin), new Vector2(-1));
        max = Vector2.Min(hi + new Vector2(margin), new Vector2(1));
        return min.X <= max.X && min.Y <= max.Y;
    }
}
