using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>A finite point or spot source for PBR surfaces. Intensity is linear RGB at unit distance.</summary>
public readonly record struct LocalLight
{
    /// <summary>Sources per scene. A clustered grid limits each pixel to the sources whose range reaches it.</summary>
    public const int Limit = 1024;
    /// <summary>
    /// Most shadow projections one frame can hold: six per point light, one per spotlight. Any number of sources
    /// may ask. <see cref="Scene.LocalShadowBudget"/> sets how many projections a scene spends.
    /// </summary>
    public const int ShadowFaceLimit = 96;
    public Vector3 Position { get; init; }
    public Vector3 Intensity { get; init; }
    public float Range { get; init; }
    /// <summary>
    /// Ask for a shadow. The lights that matter most on screen get one, see <see cref="Scene.LocalShadowBudget"/>.
    /// Leave it off for a light that lives a few frames, such as a muzzle flash, which would push out another.
    /// </summary>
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

    /// <summary>
    /// The layers this light reaches, one bit each. It lights the batches whose <see cref="Batch.Layers"/> share a bit.
    /// All by default. Without layer 1 the light also stays out of the fog and of bounced light.
    /// </summary>
    public int Layers { get; init; } = AllLayers;
    /// <summary>
    /// The layers that cast into this light's shadow. All by default. Leave out the layer of the arms and the gun of
    /// whoever carries the light, and put them in no other layer.
    /// </summary>
    public int ShadowLayers { get; init; } = AllLayers;
    /// <summary>Sixteen layers, bits 0 to 15.</summary>
    public const int AllLayers = 0xFFFF;
    /// <summary>
    /// The light fades with the distance to this power, up to <see cref="Range"/>. Two, the default, is physical. One
    /// carries a beam much further, and zero keeps it even. The light at one unit is the same for all.
    /// </summary>
    public float Falloff { get; init; } = 2;
    /// <summary>
    /// Nothing closer to the light than this casts its shadow. Zero, the default, chooses a small distance. Set it for a
    /// light that stands hundreds of units away, whose shadow would otherwise be too coarse in depth.
    /// </summary>
    public float Near { get; init; }
    /// <summary>A rectangle that shines, from <see cref="Area"/>.</summary>
    public bool IsArea { get; private init; }
    /// <summary>Width and height of an area light in world units.</summary>
    public Vector2 Size { get; init; }
    /// <summary>
    /// The direction an area light's height runs along, as far as it lies in the light's plane. For a light with a
    /// <see cref="Pattern"/>, the way up in the pattern. Zero stands for world Y, or Z where the light runs along Y.
    /// </summary>
    public Vector3 Up { get; init; }
    /// <summary>
    /// A picture that a spotlight or point light throws, or how bright a measured lamp is in each direction. Null, the
    /// default, shines evenly. A point light with a pattern points along <see cref="Direction"/>, or down without one.
    /// </summary>
    public LampPattern? Pattern { get; init; }
    /// <summary>
    /// Scale for the flare that this light makes in the lens when it shines at the camera, for
    /// <see cref="Scene.LensFlares"/>. Zero, the default, makes none. One is a lens with good coating.
    /// </summary>
    public float Flare { get; init; }
    /// <summary>
    /// World units from <see cref="Position"/> to the edge of the bulb, for the flare. Whatever covers a part of that disk
    /// dims the flare by as much. Surfaces that stand no further in front of the light, such as its own glass, do not count.
    /// </summary>
    public float FlareRadius { get; init; } = .05f;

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

    /// <summary>
    /// A rectangle that shines to the side it faces: a window, a neon sign, a screen or a long tube. Nearby surfaces get
    /// soft, even light, and smooth ones mirror its shape. Its shadow is that of a point in its middle.
    /// </summary>
    /// <param name="position">World center of the rectangle.</param>
    /// <param name="intensity">Linear RGB one unit in front of a small light. A larger one of the same intensity is dimmer per area.</param>
    /// <param name="range">World units from the center after which nothing is lit.</param>
    /// <param name="direction">The side that shines.</param>
    /// <param name="width">World units across.</param>
    /// <param name="height">World units along <paramref name="up"/>.</param>
    /// <param name="up">World Y when null, or Z for a light that faces up or down.</param>
    /// <param name="shadows">Ask for a shadow, which takes as much of the budget as a point light's.</param>
    public static LocalLight Area(Vector3 position, Vector3 intensity, float range, Vector3 direction,
        float width, float height, Vector3? up = null, bool shadows = false) =>
        Point(position, intensity, range, shadows) with
        {
            IsArea = true, Direction = direction, Size = new(width, height),
            Up = up ?? (MathF.Abs(direction.Y) > .99f * direction.Length() ? Vector3.UnitZ : Vector3.UnitY)
        };

    // Programs that do not know area lights take them for spotlights that fade to nothing at 90 degrees.
    internal bool IsAimed => IsSpot || IsArea;
    internal float InnerCosine => IsArea ? 1 : IsSpot ? MathF.Cos(InnerAngle) : 0;
    internal float OuterCosine => IsSpot ? MathF.Cos(OuterAngle) : 0;
    // The exponent of the squared distance on top of the inverse square.
    internal float OwnFalloff => 1 - .5f * Falloff;
    // Three more texels in LocalLightBuffer.
    internal bool Extended => IsArea || Pattern != null || Layers != AllLayers || Falloff != 2;

    // Half of the width and half of the height as world vectors.
    internal (Vector3 Side, Vector3 Rise) Halves()
    {
        var side = Vector3.Normalize(Vector3.Cross(Up, Direction));
        var rise = Vector3.Normalize(Vector3.Cross(Direction, side));
        return (side * (.5f * Size.X), rise * (.5f * Size.Y));
    }

    // The direction that a pattern points in, then its right and its top as someone at the light sees them.
    internal (Vector3 Axis, Vector3 Right, Vector3 Rise) PatternAxes()
    {
        var axis = Direction == Vector3.Zero ? -Vector3.UnitY : Vector3.Normalize(Direction);
        var up = Up != Vector3.Zero ? Up : MathF.Abs(axis.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(axis, up));
        return (axis, right, Vector3.Cross(right, axis));
    }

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
        if ((Layers & ~AllLayers) != 0 || (ShadowLayers & ~AllLayers) != 0)
            throw new ArgumentOutOfRangeException(nameof(Layers), "Expected light layers in bits 0 to 15.");
        if (!(Falloff is >= 0 and <= 4))
            throw new ArgumentOutOfRangeException(nameof(Falloff), "Expected a falloff from 0 to 4.");
        if (!(Near >= 0 && Near < Range))
            throw new ArgumentOutOfRangeException(nameof(Near), "Expected a near distance from zero to below the range.");
        if (!(Flare is >= 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(Flare), "Expected a flare scale in [0, 1000].");
        if (!(FlareRadius is > 0 and <= 1000))
            throw new ArgumentOutOfRangeException(nameof(FlareRadius), "Expected a flare radius in (0, 1000] world units.");
        if (Pattern != null)
        {
            if (IsArea) throw new ArgumentException("An area light takes no pattern. Use a point light or a spotlight.");
            if (!float.IsFinite(Direction.LengthSquared()) || !float.IsFinite(Up.LengthSquared()))
                throw new ArgumentException("Expected a finite direction and up direction for a lamp pattern.");
            var axis = Direction == Vector3.Zero ? -Vector3.UnitY : Direction;
            if (Up != Vector3.Zero && !(Vector3.Cross(Up, axis).LengthSquared() > 1e-8f * Up.LengthSquared() * axis.LengthSquared()))
                throw new ArgumentException("Expected an up direction that does not run along the direction of a lamp pattern.");
        }
        if (IsArea)
        {
            if (!float.IsFinite(Direction.LengthSquared()) || Direction.LengthSquared() < 1e-8f)
                throw new ArgumentException("Expected a finite nonzero direction for an area light.");
            if (!(Size.X is >= .001f and <= 1e4f && Size.Y is >= .001f and <= 1e4f))
                throw new ArgumentOutOfRangeException(nameof(Size), "Expected an area light from 0.001 to 10,000 units wide and high.");
            if (!float.IsFinite(Up.LengthSquared()) || !(Vector3.Cross(Up, Direction).LengthSquared() > 1e-8f * Up.LengthSquared() * Direction.LengthSquared()))
                throw new ArgumentException("Expected an up direction that does not run along the area light's direction.");
        }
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
/// <see cref="Data"/> is a small uniform block: a header, the cluster grid, then the first 24 shadow matrices.
/// <see cref="Texels"/> is an RGBA32F texture <see cref="TextureWidth"/> texels wide. It holds four texels per light,
/// four per tile of the shadow atlas while any light has a shadow, three more per light while any has layers, a falloff,
/// a surface or a pattern of its own, one (first, count) range per cluster packed two to
/// a texel, then light indices packed four to a texel.
/// </summary>
/// <param name="shadows">
/// The buffer of the main camera, whose shadow maps this one reads. Null for a buffer that places its own.
/// </param>
public sealed class LocalLightBuffer(LocalLightBuffer? shadows = null)
{
    /// <summary>Tiles across the shadow atlas, one per face of a point light.</summary>
    public const int Columns = 6;
    /// <summary>Fewest rows of the shadow atlas. A larger <see cref="Scene.LocalShadowBudget"/> adds rows.</summary>
    public const int MinRows = 4;
    public const int MaxRows = LocalLight.ShadowFaceLimit / Columns;
    /// <summary>Screen tiles across and down NDC, and distance slices from the eye.</summary>
    public const int TilesX = 16, TilesY = 9, Slices = 24;
    public const int Clusters = TilesX * TilesY * Slices;
    public const int TextureWidth = 256;
    /// <summary>
    /// Texture rows the cluster lists may fill. The 524,288 texels
    /// hold the records, ranges and about two million light-cluster pairs. Lists past that are truncated.
    /// </summary>
    public const int MaxTextureRows = 2048;
    private const int MatrixOffset = 4 * 3;
    // The std140 block in lit.frag has three header vectors, then the matrices of the first four atlas rows. Surfaces
    // prepared before the atlas could grow read those. Current programs read every matrix from Texels.
    public const int Floats = MatrixOffset + Columns * MinRows * 16;
    public float[] Data { get; } = new float[Floats];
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
    // lampGlow visits individual clusters (0), all lights (1), or per-tile masks at this texel (>1).
    internal int FogSelection { get; private set; }
    internal int FogCandidates { get; private set; }
    // The patterns of this frame's lamps. One keeps its place while lamps use it, so hosts upload it once.
    internal LampPattern.Tile?[] Patterns { get; } = new LampPattern.Tile?[LampPattern.Limit];
    private readonly bool[] _patternUsed = new bool[LampPattern.Limit];
    private readonly List<(int Texel, int Slot)> _patternPlaces = [];
    /// <summary>Places for patterns up to the last one in use.</summary>
    internal int PatternSlots { get; private set; }

    /// <summary>CPU milliseconds spent in the last <see cref="Update(Scene, Matrix4x4, Vector3)"/>.</summary>
    public double BuildMs { get; private set; }

    private readonly int[] _counts = new int[Clusters];
    // One bit per light in each cluster. One 64-light plane at a time keeps adjacent tiles together.
    private ulong[] _members = [];
    private float[] _distances = [];
    private Matrix4x4 _coneView;
    private Vector3 _coneEye;
    private bool _hasCones;
    // Per tile: the unit axis of the cone through its corner rays, and the cone's half angle.
    private readonly Vector3[] _corners = new Vector3[(TilesX + 1) * (TilesY + 1)];
    private readonly (Vector3 Axis, float Angle, float Cos, float Sin)[] _cones =
        new (Vector3, float, float, float)[TilesX * TilesY];
    private readonly LocalShadowSlots _shadows = shadows?._shadows ?? new();
    private readonly bool _places = shadows == null;
    /// <summary>The smoke in front of the sun and the shadowed lights. Other cameras share the main one's.</summary>
    internal SmokeShadowBuffer Smoke { get; } = shadows?.Smoke ?? new();

    /// <summary>Atlas tiles with a shadow this frame, in light order. Only the first <see cref="ShadowFaces"/> count.</summary>
    public int[] Tiles => _shadows.Tiles;
    /// <summary>Rows of the shadow atlas.</summary>
    public int ShadowRows => _shadows.Rows;
    public int ShadowFaces => _shadows.Faces;
    /// <summary>Lights in view that asked for a shadow and did not fit Scene.LocalShadowBudget in the last update.</summary>
    public int ShadowsDropped => _shadows.Dropped;
    /// <summary>How much of one light's shadow shows, from zero without a place to one.</summary>
    public float ShadowStrength(int light) => _shadows.Strength(light);
    /// <summary>The index in Scene.LocalLights that one entry of <see cref="Tiles"/> belongs to.</summary>
    internal int TileLight(int entry) => _shadows.TileLights[entry];

    /// <summary>The projection of one atlas tile.</summary>
    public Matrix4x4 Matrix(int tile) => _shadows.Matrices[tile];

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
    internal const int RefractionFlag = 11;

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
        if (_places)
        {
            _shadows.Update(scene);
            Smoke.Update(scene, _shadows);
        }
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
        FogSelection = FogCandidates = 0;
        FindPatterns(lights);
        if (lights.Length == 0) return;

        int matrixTexels = ShadowFaces == 0 ? 0 : 4 * Columns * ShadowRows;
        // A light in smoke keeps its more texels for the place of its smoke map.
        bool extended = Smoke.Lamps > 0;
        foreach (ref readonly var light in lights.AsSpan()) extended |= light.Extended;
        int moreStart = 4 * lights.Length + matrixTexels;
        int headerStart = moreStart + (extended ? 3 * lights.Length : 0), indexStart = headerStart + Clusters / 2;
        Reserve(indexStart);
        var texels = MemoryMarshal.Cast<float, Vector4>(Texels.AsSpan());
        if (matrixTexels != 0)
        {
            var matrices = _shadows.Matrices.AsSpan(0, Columns * ShadowRows);
            MemoryMarshal.Cast<Matrix4x4, Vector4>(matrices).CopyTo(texels[(4 * lights.Length)..]);
            matrices[..(Columns * MinRows)].CopyTo(MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(MatrixOffset)));
        }
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            var axis = light.IsAimed ? Vector3.Normalize(light.Direction) : Vector3.Zero;
            var (right, tile) = (Vector3.Zero, light.Pattern?.For(light));
            if (tile != null)
            {
                (axis, right, _) = light.PatternAxes();
                // A picture reaches the edge of the cone.
                if (!tile.Around) right /= MathF.Tan(light.OuterAngle);
            }
            // 0 is a point light and 1 a spotlight. Lights with more texels step one further out, to -1 and 2.
            int smoke = Smoke.MapOf(i);
            texels[4 * i] = new(light.Position, light.Range);
            texels[4 * i + 1] = new(light.Intensity, (light.IsAimed ? 1 : 0) + (light.Extended || smoke >= 0 ? light.IsAimed ? 1 : -1 : 0));
            texels[4 * i + 2] = new(axis, light.OuterCosine);
            // The fog belongs to the default layer.
            texels[4 * i + 3] = new(light.InnerCosine, _shadows.Setting(i), (light.Layers & 1) != 0 ? light.Scatter : 0, light.Specular);
            if (!extended) continue;
            var (side, rise) = light.IsArea ? light.Halves() : default;
            texels[moreStart + 3 * i] = new(light.Layers, light.OwnFalloff, light.IsArea ? light.Size.X * light.Size.Y : tile != null ? -1 : 0, smoke + 1);
            var span = smoke >= 0 ? Smoke.Span(smoke) : default;
            texels[moreStart + 3 * i + 1] = new(side, span.Start);
            texels[moreStart + 3 * i + 2] = new(rise, span.Scale);
            if (tile == null) continue;
            // The host knows where the patterns stand in its texture. See PlacePatterns.
            texels[moreStart + 3 * i + 1] = new(right, span.Start);
            texels[moreStart + 3 * i + 2] = new(0, 0, tile.Kind, span.Scale);
            _patternPlaces.Add((moreStart + 3 * i + 2, Array.IndexOf(Patterns, tile)));
        }

        // Measure the distance once for both slice endpoints and the tile tests.
        if (_distances.Length < lights.Length) _distances = new float[LocalLight.Limit];
        float far = 0, closest = float.PositiveInfinity;
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            if (light.Intensity == Vector3.Zero) continue;
            float distance = _distances[i] = Vector3.Distance(light.Position, eye);
            far = MathF.Max(far, distance + light.Range);
            closest = MathF.Min(closest, distance - light.Range);
        }
        closest = MathF.Min(closest, far);
        // No light reaches nearer than the closest sphere, so the first slice can start there.
        float near = MathF.Max(MathF.Max(1e-3f, far / 1000), closest), scale = far > near ? Slices / MathF.Log(far / near) : 0;
        Data[4] = TilesX;
        Data[5] = TilesY;
        Data[6] = Slices;
        Data[7] = headerStart;
        Data[8] = near;
        Data[9] = scale;
        Data[10] = indexStart;

        int planes = (lights.Length + 63) / 64;
        int words = planes * Clusters;
        if (_members.Length < words)
            _members = new ulong[(int)BitOperations.RoundUpToPowerOf2((uint)planes) * Clusters];
        else Array.Clear(_members, 0, words);
        if (!_hasCones || _coneView != viewProjection || _coneEye != eye)
        {
            _hasCones = Cones(viewProjection, eye);
            _coneView = viewProjection;
            _coneEye = eye;
        }
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            if (light.Intensity == Vector3.Zero || scale == 0) continue;
            float distance = _distances[i];
            // Widen both ends slightly so CPU and GPU rounding cannot drop a boundary pixel.
            int s0 = Slice(MathF.Max(0, distance - light.Range) * .999f, near, scale);
            int s1 = Math.Min(Slices - 1, Slice((distance + light.Range) * 1.001f, near, scale));
            if (!ScreenBounds(light.Position, light.Range, distance, viewProjection, out var min, out var max)) continue;
            int x0 = Tile(min.X, TilesX), x1 = Tile(max.X, TilesX);
            int y0 = Tile(min.Y, TilesY), y1 = Tile(max.Y, TilesY);
            int plane = (i >> 6) * Clusters;
            ulong bit = 1UL << (i & 63);
            VisibleLights++;
            var direction = distance > 0 ? (light.Position - eye) / distance : Vector3.Zero;
            for (int s = s0; s <= s1; s++)
            {
                float reach = _hasCones && distance > 0 ? Reach(distance, light.Range, s, near, scale) : MathF.PI;
                // Widen by two milliradians so CPU and GPU rounding cannot drop a boundary pixel.
                reach += 2e-3f;
                bool all = reach >= MathF.PI;
                var (sin, cos) = all ? (0f, 0f) : MathF.SinCos(reach);
                int start = plane + s * TilesX * TilesY;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    int tile = y * TilesX + x;
                    if (all || Covers(direction, tile, reach, sin, cos)) _members[start + tile] |= bit;
                }
            }
        }
        CountMembers(words, indexStart);
        Reserve(indexStart + (Assignments + 3) / 4);
        var ranges = Texels.AsSpan(4 * headerStart, 2 * Clusters);
        var indices = Texels.AsSpan(4 * indexStart, Assignments);
        // Enumerate low bits first, including when a full texture truncates a list mid-word.
        int next = 0;
        for (int c = 0; c < Clusters; c++)
        {
            ranges[2 * c] = next;
            ranges[2 * c + 1] = _counts[c];
            int end = next + _counts[c];
            for (int word = 0; next < end; word++)
                for (ulong mask = _members[c + word * Clusters]; mask != 0 && next < end; mask &= mask - 1)
                    indices[next++] = word * 64 + BitOperations.TrailingZeroCount(mask);
        }

        // A truncated grid must keep testing the cluster where the ray enters the sphere.
        // Sparse grids also keep their early exit at the surface's distance.
        const int tiles = TilesX * TilesY;
        if (Overflow != 0 || Lights > 64 && Assignments <= tiles * Lights) return;
        FogSelection = 1;
        if (Lights > 64 && _hasCones && _places && scene.Atmosphere is { LocalLights: > 0 } fog)
            BuildFogMasks(lights, eye, fog.Distance, indexStart + (Assignments + 3) / 4);
    }

    private void FindPatterns(ReadOnlySpan<LocalLight> lights)
    {
        _patternPlaces.Clear();
        Array.Clear(_patternUsed);
        foreach (ref readonly var light in lights)
            if (light.Pattern?.For(light) is { } known && Array.IndexOf(Patterns, known) is var place and >= 0) _patternUsed[place] = true;
        for (int i = 0; i < Patterns.Length; i++)
            if (!_patternUsed[i]) Patterns[i] = null;
        foreach (ref readonly var light in lights)
        {
            if (light.Pattern?.For(light) is not { } tile || Array.IndexOf(Patterns, tile) >= 0) continue;
            int free = Array.IndexOf(Patterns, null);
            if (free < 0) throw new ArgumentException($"The lamps of a scene accept at most {LampPattern.Limit} different patterns.");
            Patterns[free] = tile;
        }
        PatternSlots = Array.FindLastIndex(Patterns, static t => t != null) + 1;
    }

    /// <summary>Two patterns stand above each other, and pairs beside each other.</summary>
    internal static (int Column, int Row) PatternPlace(int slot) => (slot / 2 * LampPattern.TileWidth, slot % 2 * LampPattern.Side);

    /// <summary>Tell the lamps where their patterns stand, once the host knows the first column.</summary>
    internal void PlacePatterns(int column)
    {
        var texels = MemoryMarshal.Cast<float, Vector4>(Texels.AsSpan());
        foreach (var (texel, slot) in _patternPlaces)
        {
            var (x, y) = PatternPlace(slot);
            texels[texel] = texels[texel] with { X = column + x, Y = y };
        }
    }

    // Each RGBA32F channel represents 24 bits exactly, so 96 lamps fit in one texel per tile.
    // Keep the indices in scene order, including gaps for lamps that don't scatter.
    private void BuildFogMasks(ReadOnlySpan<LocalLight> lights, Vector3 eye, float limit, int start)
    {
        const int tiles = TilesX * TilesY;
        int end = start + tiles * ((Lights + 95) / 96);
        if (end > MaxTextureRows * TextureWidth) return;
        int rows = TextureRows;
        Reserve(end);
        var masks = Texels.AsSpan(4 * start, 4 * (end - start));
        masks.Clear();
        int count = 0;
        for (int i = 0; i < lights.Length; i++)
        {
            ref readonly var light = ref lights[i];
            if (light.Intensity == Vector3.Zero || light.Scatter == 0 || (light.Layers & 1) == 0) continue;
            var delta = light.Position - eye;
            float distance = delta.Length();
            if (distance - light.Range > limit * 1.001f) continue;
            // The whole ray starts at the eye, even before the near plane. Bound the sphere by its tangent
            // cone with the same angular margin as the clusters. A sphere around the eye reaches all tiles.
            bool all = distance <= light.Range;
            var direction = all ? Vector3.Zero : delta / distance;
            var (sin, cos) = MathF.SinCos(all ? 0 : MathF.Asin(light.Range / distance) + .002f);
            int first = i / 96 * tiles * 4 + i / 24 % 4;
            int bit = 1 << (i % 24);
            for (int tile = 0; tile < tiles; tile++)
            {
                var cone = _cones[tile];
                if (!all && Vector3.Dot(direction, cone.Axis) < cone.Cos * cos - cone.Sin * sin) continue;
                masks[first + 4 * tile] += bit;
                count++;
            }
        }
        // With little to cull the extra fetch and bit scans would only slow the direct loop.
        if (count * 4 > 3 * tiles * Lights)
        {
            TextureRows = rows;
            return;
        }
        FogSelection = start;
        FogCandidates = count;
    }

    private void CountMembers(int words, int indexStart)
    {
        // For a single plane, count each cluster and track the peak and total in one pass.
        int peak = 0, total = 0;
        if (words == Clusters)
        {
            for (int c = 0; c < Clusters; c++)
            {
                int count = _counts[c] = BitOperations.PopCount(_members[c]);
                total += count;
                peak = Math.Max(peak, count);
            }
        }
        else
        {
            for (int c = 0; c < Clusters; c++) _counts[c] = BitOperations.PopCount(_members[c]);
            for (int start = Clusters; start < words; start += Clusters)
                for (int c = 0; c < Clusters; c++) _counts[c] += BitOperations.PopCount(_members[start + c]);
            foreach (int count in _counts)
            {
                total += count;
                peak = Math.Max(peak, count);
            }
        }
        PeakClusterLights = peak;
        Assignments = total;
        int capacity = 4 * (MaxTextureRows * TextureWidth - indexStart);
        if (total <= capacity) return;
        // Find the longest common cap that keeps all the lists within MaxTextureRows.
        int low = 0, high = peak;
        while (low < high)
        {
            int middle = (low + high + 1) / 2;
            long sum = 0;
            foreach (int count in _counts) sum += Math.Min(count, middle);
            if (sum <= capacity) low = middle;
            else high = middle - 1;
        }
        Assignments = 0;
        for (int c = 0; c < Clusters; c++)
        {
            _counts[c] = Math.Min(_counts[c], low);
            Assignments += _counts[c];
        }
        Overflow = total - Assignments;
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
    private bool Covers(Vector3 direction, int tile, float reach, float reachSin, float reachCos)
    {
        var (axis, angle, cos, sin) = _cones[tile];
        if (angle + reach >= MathF.PI) return true;
        return Vector3.Dot(axis, direction) >= cos * reachCos - sin * reachSin;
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
