using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Screen-space ambient occlusion of the main camera. A pass after the camera depth prepass
/// compares points around each pixel with the depth buffer and darkens the indirect light of PBR
/// materials where surfaces meet. Direct sun and local light are unchanged. Requires
/// <see cref="Scene.Lighting"/>. See docs/reflections.md.
/// </summary>
/// <param name="Radius">World distance searched around each pixel, in meters.</param>
/// <param name="Intensity">Strength from zero (off) to <see cref="MaxIntensity"/>. One darkens a fully enclosed corner to black.</param>
/// <param name="Samples">Points tested per pixel, up to <see cref="MaxSamples"/>. Zero picks 8, 12 or 16 by host quality.</param>
public readonly record struct AmbientOcclusion(float Radius = .5f, float Intensity = 1, int Samples = 0)
{
    public const int MaxSamples = 16;
    public const float MaxIntensity = 4;

    /// <summary>
    /// Trace one of each 2 x 2 pixels and spread the result to its neighbors at the same distance. A quarter of the
    /// samples, for slightly softer contacts. Creases narrower than about four pixels lose some of their shading.
    /// </summary>
    public bool HalfResolution { get; init; }

    /// <summary>A half-meter radius at full strength.</summary>
    public AmbientOcclusion() : this(.5f) { }

    internal void Validate()
    {
        if (!(Radius is > 0 and <= 100))
            throw new ArgumentOutOfRangeException(nameof(Radius), "Expected an occlusion radius in (0, 100] meters.");
        if (!(Intensity is >= 0 and <= MaxIntensity))
            throw new ArgumentOutOfRangeException(nameof(Intensity), $"Expected an occlusion intensity in [0, {MaxIntensity}].");
        if (Samples is < 0 or > MaxSamples)
            throw new ArgumentOutOfRangeException(nameof(Samples), $"Expected zero or up to {MaxSamples} samples.");
    }

    /// <summary>Samples for a host quality preset when <see cref="Samples"/> is zero.</summary>
    public int SamplesFor(string quality) => Samples > 0 ? Samples : quality switch
    {
        "review" => 8,
        "cinematic" => MaxSamples,
        _ => 12
    };
}

/// <summary>
/// Screen-space reflections of the main camera. Lit PBR surfaces trace their mirror direction
/// through the camera depth prepass and shade the hit with the previous frame, reprojected.
/// Rays that leave the screen, pass behind geometry or land on a surface that was hidden in the
/// previous frame fall back to the reflection probes and then to <see cref="Scene.Environment"/>.
/// Requires <see cref="Scene.Lighting"/>. See docs/reflections.md.
/// </summary>
/// <param name="Intensity">Weight of traced reflections over the fallback, from zero to one.</param>
/// <param name="MaxDistance">Longest ray in meters.</param>
/// <param name="Steps">Depth tests per ray, up to <see cref="MaxSteps"/>. Zero picks 16, 32 or 48 by host quality.</param>
/// <param name="Thickness">Assumed depth of surfaces in the depth buffer, in meters. A ray further behind one passes it.</param>
/// <param name="MaxRoughness">Rougher surfaces use the fallback only. Traced reflections fade out toward this roughness.</param>
public readonly record struct ScreenReflections(float Intensity = 1, float MaxDistance = 24, int Steps = 0,
    float Thickness = .35f, float MaxRoughness = .6f)
{
    public const int MaxSteps = 64;

    /// <summary>
    /// Shift the steps by pixel and frame, so that temporal anti-aliasing can average fewer of them. Saves time, but
    /// reflections of thin objects speckle while the view moves fast. Does nothing without <see cref="Scene.Temporal"/>.
    /// </summary>
    public bool VarySteps { get; init; }

    /// <summary>Full strength, 24 meter rays and quality-dependent steps.</summary>
    public ScreenReflections() : this(1) { }

    internal void Validate()
    {
        if (!(Intensity is >= 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(Intensity), "Expected a reflection intensity in [0, 1].");
        if (!(MaxDistance is > 0 and <= 10000))
            throw new ArgumentOutOfRangeException(nameof(MaxDistance), "Expected a ray length in (0, 10000] meters.");
        if (Steps is < 0 or > MaxSteps)
            throw new ArgumentOutOfRangeException(nameof(Steps), $"Expected zero or up to {MaxSteps} steps.");
        if (!(Thickness is > 0 and <= 100))
            throw new ArgumentOutOfRangeException(nameof(Thickness), "Expected a thickness in (0, 100] meters.");
        if (!(MaxRoughness is > 0 and <= 1))
            throw new ArgumentOutOfRangeException(nameof(MaxRoughness), "Expected a maximum roughness in (0, 1].");
    }

    /// <summary>Steps for a host quality preset when <see cref="Steps"/> is zero.</summary>
    public int StepsFor(string quality) => Steps > 0 ? Steps : quality switch
    {
        "review" => 16,
        "cinematic" => 48,
        _ => 32
    };
}

/// <summary>
/// A local environment for reflections and indirect light inside a box, such as a room or a street.
/// The map is captured at <see cref="Center"/>. Reflections are corrected for the box, so a mirror
/// near a wall shows that wall at the right size. Weights fall from one at <see cref="Blend"/>
/// inside the box to zero at its faces. Earlier probes in <see cref="Scene.ReflectionProbes"/> take
/// precedence where boxes overlap, and <see cref="Scene.Environment"/> fills the rest.
/// </summary>
/// <param name="Map">Prepared radiance. It must have the size of the scene environment map.</param>
/// <param name="Center">Capture point and box center in world space.</param>
/// <param name="Extents">Half the box size along each world axis.</param>
/// <param name="Blend">Width of the transition band inside the box faces, in meters. Zero gives a hard edge.</param>
/// <param name="Intensity">Multiplier of the map's radiance.</param>
public sealed record ReflectionProbe(EnvironmentMap Map, Vector3 Center, Vector3 Extents, float Blend = 1, float Intensity = 1)
{
    /// <summary>Probes per scene. Each adds one environment map to the reflection atlas.</summary>
    public const int Limit = 4;

    internal void Validate(EnvironmentMap environment)
    {
        ArgumentNullException.ThrowIfNull(Map);
        if (Map.Size != environment.Size)
            throw new ArgumentException($"Reflection probes need maps of the environment size {environment.Size}, not {Map.Size}.");
        if (!float.IsFinite(Center.X) || !float.IsFinite(Center.Y) || !float.IsFinite(Center.Z))
            throw new ArgumentException("Expected a finite probe center.");
        if (!(Extents.X > 0 && Extents.Y > 0 && Extents.Z > 0 && float.IsFinite(Extents.X + Extents.Y + Extents.Z)))
            throw new ArgumentException("Expected positive finite probe extents.");
        if (!(Blend >= 0 && float.IsFinite(Blend)))
            throw new ArgumentOutOfRangeException(nameof(Blend), "Expected a nonnegative blend distance.");
        if (!(Intensity >= 0 && float.IsFinite(Intensity)))
            throw new ArgumentOutOfRangeException(nameof(Intensity), "Expected a nonnegative probe intensity.");
    }

    /// <summary>
    /// Influence at a world position: one inside the box by at least the blend distance, falling
    /// linearly to zero at the faces, zero outside. The lit shaders use the same formula.
    /// </summary>
    public float Weight(Vector3 position)
    {
        var inside = Extents - Vector3.Abs(position - Center);
        float margin = MathF.Min(inside.X, MathF.Min(inside.Y, inside.Z));
        if (margin <= 0) return 0;
        return Blend > 0 ? MathF.Min(margin / Blend, 1) : 1;
    }

    /// <summary>
    /// The direction to look up in the map for a reflection ray from a position inside the box:
    /// from the capture point to where the ray leaves the box. Outside the box this still returns
    /// the exit through the far faces.
    /// </summary>
    public Vector3 Project(Vector3 position, Vector3 direction)
    {
        var low = Center - Extents - position;
        var high = Center + Extents - position;
        float t = float.PositiveInfinity;
        for (int axis = 0; axis < 3; axis++)
        {
            float d = direction[axis];
            if (MathF.Abs(d) < 1e-6f) continue;
            t = MathF.Min(t, MathF.Max(low[axis] / d, high[axis] / d));
        }
        return float.IsFinite(t) ? position + direction * MathF.Max(t, 0) - Center : direction;
    }

    /// <summary>
    /// Blend weights of a probe list at a position, in list order. Each probe takes its weight from
    /// what earlier probes left. The remainder, returned separately, goes to the scene environment.
    /// </summary>
    public static float Weights(IReadOnlyList<ReflectionProbe> probes, Vector3 position, Span<float> weights)
    {
        ArgumentNullException.ThrowIfNull(probes);
        if (weights.Length < probes.Count) throw new ArgumentException("Expected one weight per probe.", nameof(weights));
        float rest = 1;
        for (int i = 0; i < probes.Count; i++)
        {
            float w = MathF.Min(probes[i].Weight(position), rest);
            weights[i] = w;
            rest -= w;
        }
        return rest;
    }
}

/// <summary>
/// Environment maps stacked for the lit shaders: the scene environment in rows 0 to 7, then eight
/// rows for each reflection probe in list order. All maps share one face size.
/// </summary>
public sealed class EnvironmentAtlas
{
    internal EnvironmentAtlas(Half[] pixels, int width, int height, int layers, int pitch = 0, (int, int) baked = default)
    {
        Pitch = pitch;
        Baked = baked;
        Pixels = pixels;
        Width = width;
        Height = height;
        Layers = layers;
    }

    public Half[] Pixels { get; }
    public int Width { get; }
    public int Height { get; }
    /// <summary>Size of one environment tile when <see cref="Scene.BakedLight"/> or <see cref="Scene.LiveLight"/> shares the image, otherwise zero.</summary>
    internal int Pitch { get; }
    /// <summary>Where the baked or live light starts.</summary>
    internal (int X, int Y) Baked { get; }
    /// <summary>One for the scene environment plus one per probe.</summary>
    public int Layers { get; }
    /// <summary>Where each of <see cref="Scene.LiveReflections"/> starts.</summary>
    internal (int X, int Y)[] Live { get; init; } = [];
}

/// <summary>
/// Per-frame data of ambient occlusion, reflection probes and screen-space reflections, shared by
/// both hosts. The lit shaders read <see cref="Data"/> as four matrices followed by twelve vectors.
/// The host keeps the previous frame's camera, world color and depth for reflections.
/// </summary>
public sealed class ReflectionBuffer
{
    /// <summary>Four matrices, then settings, history, probe header, pass flags and two vectors per probe.</summary>
    public const int Floats = 64 + 4 * Vectors;
    public const int Vectors = 4 + 2 * ReflectionProbe.Limit;
    /// <summary>Offset of the pass flags: ambient occlusion and reflections for the current pass.</summary>
    public const int FlagsOffset = 64 + 12;
    public float[] Data { get; } = new float[Floats];
    private readonly float[] _occlusion = new float[40];

    /// <summary>Occlusion pass block: camera and inverse, radius, intensity, samples, mode, then the eye and the pixels per traced one along each axis.</summary>
    public ReadOnlySpan<float> Occlusion => _occlusion;

    /// <summary>True when this frame traces reflections. Off on a history reset frame.</summary>
    public bool Tracing { get; private set; }
    /// <summary>True when the scene asks for screen-space reflections, even on a reset frame.</summary>
    public bool Requested { get; private set; }
    /// <summary>True when the scene asks for ambient occlusion.</summary>
    public bool Occluding { get; private set; }
    /// <summary>Reflection probes in this frame.</summary>
    public int Probes { get; private set; }
    /// <summary>Frames traced since the last history reset.</summary>
    public int Frame { get; private set; }
    /// <summary>History resets since the host started, including the first frame.</summary>
    public int Resets { get; private set; }
    /// <summary>Why the last reset happened: start, resize, format, cut, request, settings or failure.</summary>
    public string? LastReason { get; private set; }

    private Matrix4x4 _previous, _previousInverse, _current, _currentInverse;
    private (int Width, int Height, int Format, int Shot) _key;
    private bool _valid, _active;
    private string? _pending;

    /// <summary>
    /// Fill the buffer for this frame. ViewProjection must be the matrix every pass uses, jittered
    /// when temporal anti-aliasing is on. Format identifies the world color storage. Without a
    /// quality, automatic step and sample counts stay zero for the host to fill in. A host whose history
    /// images may have another size than this frame passes <paramref name="rescaled"/>, so a new size does not
    /// reset them.
    /// </summary>
    public void Begin(Scene scene, int width, int height, int format, string? quality, bool rescaled = false)
    {
        ArgumentNullException.ThrowIfNull(scene);
        Array.Clear(Data);
        Array.Clear(_occlusion);
        _current = ReversedDepth.Of(scene.ViewProjection);
        if (!ReversedDepth.Inverse(scene.ViewProjection, out _currentInverse)) _currentInverse = Matrix4x4.Identity;
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(0, 64));
        matrices[0] = _current;
        matrices[1] = _currentInverse;
        bool lit = scene.Lighting.HasValue;

        Occluding = lit && scene.AmbientOcclusion is not null;
        if (scene.AmbientOcclusion is { } ao && lit)
        {
            var block = MemoryMarshal.Cast<float, Matrix4x4>(_occlusion.AsSpan(0, 32));
            block[0] = _current;
            block[1] = _currentInverse;
            _occlusion[32] = ao.Radius;
            _occlusion[33] = ao.Intensity;
            _occlusion[34] = quality == null ? ao.Samples : ao.SamplesFor(quality);
            var eye = scene.Lighting!.Value.EyeTime;
            (_occlusion[36], _occlusion[37], _occlusion[38], _occlusion[39]) = (eye.X, eye.Y, eye.Z, ao.HalfResolution ? 2 : 1);
        }

        Probes = 0;
        if (lit && scene.Environment is not null)
        {
            var probes = scene.ReflectionProbes;
            Probes = probes.Count;
            for (int i = 0; i < probes.Count; i++)
            {
                var p = probes[i];
                Write(64 + 16 + 8 * i, new Vector4(p.Center, p.Blend));
                Write(64 + 20 + 8 * i, new Vector4(p.Extents, p.Intensity));
            }
        }
        Data[64 + 8] = Probes;
        Data[64 + 9] = Probes + 1;

        Requested = lit && scene.Reflections is not null;
        if (!Requested)
        {
            Stop();
            return;
        }
        var ssr = scene.Reflections!.Value;
        (int, int, int, int) key = (width, height, format, scene.CameraShot);
        string? reason = !_valid ? _pending ?? "start"
            : !rescaled && (key.Item1 != _key.Width || key.Item2 != _key.Height) ? "resize"
            : key.Item3 != _key.Format ? "format"
            : key.Item4 != _key.Shot ? "cut" : null;
        if (reason != null)
        {
            Frame = 0;
            Resets++;
            LastReason = reason;
        }
        else Frame++;
        _pending = null;
        _key = key;
        _active = true;
        // A reset frame has no history to reflect. It draws exactly like a frame without tracing.
        Tracing = reason == null;
        matrices[2] = Tracing ? _previous : _current;
        matrices[3] = Tracing ? _previousInverse : _currentInverse;
        Write(64, new Vector4(ssr.Intensity, ssr.MaxDistance, quality == null ? ssr.Steps : ssr.StepsFor(quality), ssr.Thickness));
        Write(68, new Vector4(ssr.MaxRoughness, ssr.VarySteps && scene.Temporal.HasValue ? Frame % 64 : -1, Tracing ? 1 : 0, 1));
    }

    /// <summary>
    /// Set the pass flags before pushing <see cref="Data"/>. Camera views and glass use none or only reflections.
    /// <paramref name="depth"/> says that the camera depth already holds this frame, one sample per pixel.
    /// </summary>
    public void SetPass(bool occlusion, bool reflections, bool depth = false)
    {
        Data[FlagsOffset + 2] = depth ? 1 : 0;
        Data[FlagsOffset] = occlusion && Occluding ? 1 : 0;
        Data[FlagsOffset + 1] = reflections && Tracing ? 1 : 0;
    }

    /// <summary>Keep this frame's camera for the next frame once the host stored its color and depth.</summary>
    public void End(bool submitted)
    {
        if (!_active) return;
        _active = false;
        if (!submitted)
        {
            _valid = false;
            _pending = "failure";
            return;
        }
        _previous = _current;
        _previousInverse = _currentInverse;
        _valid = true;
    }

    /// <summary>
    /// Draw this frame without tracing, for a host whose history images were just created. It
    /// counts as a reset for the same reason as the next one would.
    /// </summary>
    public void Discard()
    {
        if (!Tracing) return;
        Tracing = false;
        Frame = 0;
        Resets++;
        LastReason = "request";
        var matrices = MemoryMarshal.Cast<float, Matrix4x4>(Data.AsSpan(0, 64));
        matrices[2] = _current;
        matrices[3] = _currentInverse;
        Data[70] = 0;
    }

    /// <summary>Drop the history, for example after a replay seek. The next frame starts again.</summary>
    public void Invalidate()
    {
        _valid = false;
        _pending ??= "request";
    }

    private void Stop()
    {
        if (_valid) _pending = "settings";
        _valid = false;
        _active = false;
        Tracing = false;
        Frame = 0;
    }

    private void Write(int offset, Vector4 value)
    {
        Data[offset] = value.X;
        Data[offset + 1] = value.Y;
        Data[offset + 2] = value.Z;
        Data[offset + 3] = value.W;
    }

    private EnvironmentAtlas? _extended, _extendedFrom;
    private readonly List<(int, int)> _extendedSizes = [];

    /// <summary>
    /// The scene environment stacked with its probe maps, any baked light or room for live light, and room for live
    /// reflections, or null without them. The same object is returned while they are unchanged, so hosts upload it once.
    /// </summary>
    public EnvironmentAtlas? Atlas(Scene scene)
    {
        var fixedParts = FixedAtlas(scene);
        var live = scene.LiveReflections;
        if (fixedParts == null || live.Count == 0 || scene.Environment == null)
        {
            _extended = _extendedFrom = null;
            return fixedParts;
        }
        bool same = ReferenceEquals(fixedParts, _extendedFrom) && live.Count == _extendedSizes.Count;
        for (int i = 0; same && i < live.Count; i++) same = live[i].Block == _extendedSizes[i];
        if (same) return _extended;
        // A rejected layout must not give the previous image a new cache key.
        var extended = Extend(fixedParts, live, scene.Environment.Value.Map.Size + 2);
        _extendedFrom = fixedParts;
        _extendedSizes.Clear();
        foreach (var probe in live) _extendedSizes.Add(probe.Block);
        return _extended = extended;
    }

    // Stack the live reflections below or beside everything else, whichever takes less room.
    private static EnvironmentAtlas Extend(EnvironmentAtlas atlas, List<LiveReflection> live, int pitch)
    {
        int columns = 0, rows = 0;
        foreach (var probe in live) (columns, rows) = (Math.Max(columns, probe.Block.Width), rows + probe.Block.Height);
        const int limit = 8192;
        long beside = (long)(atlas.Width + columns) * Math.Max(atlas.Height, rows), below = (long)Math.Max(atlas.Width, columns) * (atlas.Height + rows);
        bool right = (beside <= below || atlas.Height + rows > limit) && atlas.Width + columns <= limit;
        int width = right ? atlas.Width + columns : Math.Max(atlas.Width, columns);
        int height = right ? Math.Max(atlas.Height, rows) : atlas.Height + rows;
        if (width > limit || height > limit)
            throw new ArgumentException($"The environment and its live reflections need a {width}x{height} image, more than {limit}. " +
                "Use smaller live reflections.");
        var pixels = new Half[width * height * 4];
        for (int row = 0; row < atlas.Height; row++)
            atlas.Pixels.AsSpan(row * atlas.Width * 4, atlas.Width * 4).CopyTo(pixels.AsSpan(row * width * 4));
        var places = new (int, int)[live.Count];
        int y = right ? 0 : atlas.Height;
        for (int i = 0; i < places.Length; i++)
        {
            places[i] = (right ? atlas.Width : 0, y);
            y += live[i].Block.Height;
        }
        return new(pixels, width, height, atlas.Layers, pitch, atlas.Baked) { Live = places };
    }

    private EnvironmentAtlas? _atlas;
    private EnvironmentMap? _atlasEnvironment;
    // The baked light, or the size of the room that live light fills on the GPU.
    private object? _atlasBlock;
    private readonly List<EnvironmentMap> _atlasProbes = [];

    private EnvironmentAtlas? FixedAtlas(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var map = scene.Environment?.Map;
        var live = scene.Lighting.HasValue ? scene.LiveLight : null;
        bool shared = live != null || scene.BakedLight != null;
        bool kept = live != null ? _atlasBlock is (int w, int h) && (w, h) == live.Size : ReferenceEquals(scene.BakedLight, _atlasBlock);
        if (map == null)
        {
            if (shared && kept && _atlas != null && _atlasEnvironment == null) return _atlas;
            _atlas = null;
            if (shared)
            {
                var (block, width, height) = Block();
                _atlas = new EnvironmentAtlas(block, width, height, 0);
            }
            _atlasBlock = live != null ? live.Size : scene.BakedLight;
            _atlasEnvironment = null;
            _atlasProbes.Clear();
            return _atlas;
        }
        var probes = scene.ReflectionProbes;
        bool same = _atlas != null && ReferenceEquals(map, _atlasEnvironment) && kept && probes.Count == _atlasProbes.Count;
        for (int i = 0; same && i < probes.Count; i++) same = ReferenceEquals(probes[i].Map, _atlasProbes[i]);
        if (same) return _atlas;
        EnvironmentAtlas atlas;
        if (shared) atlas = Share(map, probes, Block());
        else if (probes.Count == 0) atlas = new EnvironmentAtlas(map.Pixels, map.Width, map.Height, 1);
        else
        {
            var pixels = new Half[map.Pixels.Length * (probes.Count + 1)];
            map.Pixels.CopyTo(pixels, 0);
            for (int i = 0; i < probes.Count; i++) probes[i].Map.Pixels.CopyTo(pixels, map.Pixels.Length * (i + 1));
            atlas = new EnvironmentAtlas(pixels, map.Width, map.Height * (probes.Count + 1), probes.Count + 1);
        }
        _atlasEnvironment = map;
        _atlasBlock = live != null ? live.Size : scene.BakedLight;
        _atlasProbes.Clear();
        foreach (var probe in probes) _atlasProbes.Add(probe.Map);
        return _atlas = atlas;

        (Half[] Pixels, int Width, int Height) Block() => live is { Size: var (w, h) }
            ? (new Half[w * h * 4], w, h) : (scene.BakedLight!.Pixels, scene.BakedLight.Width, scene.BakedLight.Height);
    }

    // Lit programs have no free texture slot, so baked or live light moves in beside or below the environment.
    private static EnvironmentAtlas Share(EnvironmentMap map, List<ReflectionProbe> probes, (Half[] Pixels, int Width, int Height) baked)
    {
        int layers = probes.Count + 1, tall = map.Height * layers;
        long beside = (long)(map.Width + baked.Width) * Math.Max(tall, baked.Height), below = (long)Math.Max(map.Width, baked.Width) * (tall + baked.Height);
        const int limit = 8192;
        bool right = (beside <= below || tall + baked.Height > limit) && map.Width + baked.Width <= limit;
        int width = right ? map.Width + baked.Width : Math.Max(map.Width, baked.Width);
        int height = right ? Math.Max(tall, baked.Height) : tall + baked.Height;
        if (width > limit || height > limit)
            throw new ArgumentException($"The environment, reflection probes and baked or live light need a {width}x{height} image, more than {limit}. " +
                "Lower TexelsPerMeter, raise the live light's spacing or lower the environment size.");
        var pixels = new Half[width * height * 4];
        Copy(map.Pixels, map.Width, 0, 0);
        for (int i = 0; i < probes.Count; i++) Copy(probes[i].Map.Pixels, map.Width, 0, map.Height * (i + 1));
        var origin = right ? (map.Width, 0) : (0, tall);
        Copy(baked.Pixels, baked.Width, origin.Item1, origin.Item2);
        return new(pixels, width, height, layers, map.Size + 2, origin);

        void Copy(Half[] source, int columns, int x, int y)
        {
            for (int row = 0; row < source.Length / (columns * 4); row++)
                source.AsSpan(row * columns * 4, columns * 4).CopyTo(pixels.AsSpan(((y + row) * width + x) * 4));
        }
    }
}
