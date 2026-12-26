using System.IO.Compression;
using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws <see cref="Water"/>: the sea out to the horizon, its rivers, and the view from under the surface. The GPU
/// moves the sea with the same waves that <see cref="Water.Sample"/> computes, so floating things sit on the drawn
/// surface. The water refracts and reflects, absorbs light with depth, foams at shores and crests, and throws caustics
/// on the ground. Drawing never changes the simulation.
/// </summary>
public sealed partial class WaterGeometry
{
    // A sea tile has 32 by 32 quads. It splits while the eye is closer than one and a half times its size, so its quads
    // are never wider than a 48th of the distance, which the vertex program relies on.
    private const int Quads = 32;
    private const float Finest = 8, SplitRange = 1.5f;
    private const float ChunkLength = 32;
    // The surface from below covers what the view through the water has drawn.
    private const int BelowOrder = -30, SeaOrder = -20, RiverOrder = -10;

    private sealed record Stretch(Mesh Mesh, Vector3 Min, Vector3 Max);

    private static Vertex[]? _tile;
    private static readonly uint[]?[] TileIndices = new uint[16][];
    private static SurfaceShader? _seaShader, _riverShader, _belowShader;

    private readonly Water _water;
    private readonly TextureMap? _bed, _ripple;
    private static readonly PbrMaterial Factors = new(Vector4.One, 0, .1f);
    private readonly float[]? _floor;
    private readonly int _blocks;
    private readonly Dictionary<(int, int, int), float> _lowest = [];
    private readonly List<Stretch> _stretches = [];
    private readonly Atlas? _ripples;
    private readonly float[]? _heights, _foam;
    private bool _drawnRipples;
    private readonly DynamicInstances _riverInstance = new(1), _belowInstance = new(1);
    private readonly Vector4[] _belowData = new Vector4[1];
    private readonly List<Instance>[] _visible = [.. Enumerable.Range(0, 16).Select(_ => new List<Instance>())];
    private readonly Dictionary<(int Edges, int Count), DynamicInstances> _instances = [];
    private readonly Mesh?[] _seaMeshes = new Mesh?[16];
    private readonly ShaderMaterial _sea, _river, _below;
    private ShaderMaterial? _shownSea, _shownRiver;

    public WaterGeometry(Water water)
    {
        ArgumentNullException.ThrowIfNull(water);
        _water = water;
        if (water.Bed is { } bed)
        {
            _bed = Encode(bed);
            // The lowest ground in blocks of eight samples finds sea tiles that lie under land.
            _blocks = (bed.Resolution + 6) / 8;
            _floor = new float[_blocks * _blocks];
            for (int z = 0; z < _blocks; z++)
                for (int x = 0; x < _blocks; x++)
                {
                    int low = ushort.MaxValue;
                    for (int j = z * 8; j <= Math.Min(z * 8 + 8, bed.Resolution - 1); j++)
                        for (int i = x * 8; i <= Math.Min(x * 8 + 8, bed.Resolution - 1); i++) low = Math.Min(low, bed.Samples[j * bed.Resolution + i]);
                    _floor[z * _blocks + x] = bed.Low + low / 65535f * (bed.High - bed.Low);
                }
        }
        if (water.Ripples is { } ripples)
        {
            _ripples = new Atlas(ripples.Cells, ripples.Cells, new byte[ripples.Cells * ripples.Cells * 4]);
            (_heights, _foam) = (new float[ripples.Cells * ripples.Cells], new float[ripples.Cells * ripples.Cells]);
            Calm();
        }
        foreach (var river in water.Rivers) Build(river);

        _ripple = _ripples == null ? null : new TextureMap(_ripples, 0, 33071, 33071, 9729, 9729);
        _sea = Create(ref _seaShader, "sea", new() { Blend = MaterialBlend.Mix, DepthWrite = true, Order = SeaOrder });
        _river = Create(ref _riverShader, "river", new() { Blend = MaterialBlend.Mix, DepthWrite = true, Order = RiverOrder });
        _below = Create(ref _belowShader, "below", new() { Blend = MaterialBlend.Mix, DepthTest = false, DepthWrite = false, Fog = false, Order = BelowOrder });
    }

    private ShaderMaterial Create(ref SurfaceShader? shader, string name, MaterialState state) =>
        (shader ??= Load(name)).CreateMaterial(Factors, state).With("bed", _bed).With("ripple", _ripple).With("grain", WaterPatterns.Grain);

    /// <summary>Look of the sea.</summary>
    public WaterLook Sea
    {
        get;
        set
        {
            value.Validate();
            field = value;
        }
    } = WaterLook.Sea;

    /// <summary>Look of the rivers.</summary>
    public WaterLook Rivers
    {
        get;
        set
        {
            value.Validate();
            field = value;
        }
    } = WaterLook.River;

    /// <summary>The sea ends this far from the eye. Keep it beyond the haze or the far plane.</summary>
    public float Distance
    {
        get;
        set => field = value is >= 16 and <= 100_000 ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected 16 to 100000.");
    } = 2000;

    /// <summary>Seconds that the water of a frame has run: the time between the latest two ticks.</summary>
    public double SecondsAt(float blend) => Math.Max(0, _water.Seconds - (1 - blend) / 60);

    /// <summary>
    /// Append the visible water. Set the scene's camera and lighting first. The water draws in the transparent pass
    /// and writes depth: submit it before other transparent draws or call <see cref="Scene.SortTransparent"/>.
    /// Returns the number of triangles.
    /// </summary>
    /// <param name="scene">The scene to add to.</param>
    /// <param name="blend">Position between the previous tick (0) and the current one (1).</param>
    public int Append(Scene scene, float blend = 1)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Water needs Scene.Lighting.");
        if (!(blend is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(blend));
        var eye = new Vector3(lighting.EyeTime.X, lighting.EyeTime.Y, lighting.EyeTime.Z);
        float level = _water.LevelAt(blend);
        double seconds = SecondsAt(blend);
        var map = DrawRipples(blend);

        // The program adds this to the scene's clock, which may start at another time.
        var crest = new Vector4(_water.Waves?.Sharpness ?? 0, _water.Waves?.Spread ?? 0, level, (float)(seconds - lighting.EyeTime.W));
        // Rivers have no waves and end where they reach the sea.
        var calm = crest with { X = 0, Y = 0, Z = _water.HasSea ? level : -1e6f };
        Submerge(scene, eye, level, crest, calm, map);

        int triangles = 0;
        if (_water.HasSea) triangles += AppendSea(scene, eye, level, crest, map);
        triangles += AppendFalls(scene, eye, blend, crest, map);
        if (_stretches.Count == 0) return triangles;
        _riverInstance[0] = new(Matrix4x4.Identity, map);
        var shading = Reuse(ref _shownRiver, Style(_river, Rivers, default, calm, _water.Bed));
        foreach (var stretch in _stretches)
        {
            if (Vector3.Distance(Vector3.Clamp(eye, stretch.Min, stretch.Max), eye) > Distance
                || !Geometry.Visible(stretch.Min, stretch.Max, scene.ViewProjection)) continue;
            var mesh = new Mesh(stretch.Mesh.Vertices, stretch.Mesh.Indices) { Shading = shading };
            scene.Batches.Add(_riverInstance.Bind(mesh, RenderPass.Transparent) with { Bounds = new(stretch.Min, stretch.Max) });
            triangles += mesh.Indices.Length / 3;
        }
        return triangles;
    }

    /// <summary>
    /// Append one patch of every other surface that this water can show later: the view from under it, its rivers, its
    /// falls and what stands in a hull. Call it after <see cref="Append"/> and the hulls, and only for a look that
    /// nobody sees, so that a host can prepare its shaders. See docs/pipeline-cache.md.
    /// </summary>
    public void AppendKinds(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (_water.HasSea || _stretches.Count > 0) Patch(_below);
        if (_hold != null) Patch(_hold);
        else if (_stretches.Count > 0) Patch(_river);
        foreach (var other in (ReadOnlySpan<ShaderMaterial?>)[_lid, _veil, _boil]) if (other != null) Patch(other);

        void Patch(ShaderMaterial shading) => scene.Batches.Add(new(new Mesh(Window.Vertices, Window.Indices) { Shading = shading },
            [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent });
    }

    // Keep the material object of the last frame while nothing changed.
    private static ShaderMaterial Reuse(ref ShaderMaterial? shown, ShaderMaterial next)
    {
        if (shown != null && shown.Factors == next.Factors && shown.Values.SequenceEqual(next.Values)) return shown;
        return shown = next;
    }

    private static ShaderMaterial Style(ShaderMaterial material, in WaterLook look, Vector4 waves, Vector4 crest, WaterBed? bed) => material
        .With(material.Factors with { BaseColor = new(look.Scatter, 1 - look.Ripple), Emissive = look.Absorption })
        .With("seaway", waves).With("crest", crest)
        .With("seabed", bed == null ? new Vector4(0, 0, 1, 0) : new Vector4(bed.Corner, bed.Size, bed.Low))
        .With("finish", new Vector4(bed == null ? 0 : bed.High - bed.Low, look.Foam, look.Caustics, look.Turbidity));

    private Vector4 Waves => _water.Waves is { } w ? new(w.Direction, w.Wavelength, w.Amplitude) : default;

    private float Reach => (_water.Waves?.Reach ?? 0) + (_ripples == null ? 0 : WaterRipples.Limit);

    // The sea

    private int AppendSea(Scene scene, Vector3 eye, float level, Vector4 crest, Vector4 map)
    {
        float root = Finest;
        while (root < Distance) root *= 2;
        foreach (var list in _visible) list.Clear();
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        int x0 = (int)MathF.Floor(eye.X / root - .5f), z0 = (int)MathF.Floor(eye.Z / root - .5f);
        for (int z = z0; z <= z0 + 1; z++)
            for (int x = x0; x <= x0 + 1; x++) Visit(x, z, root);

        bool ends = Lip(eye, out var edge, out var span);
        var shading = Reuse(ref _shownSea, Style(_sea, Sea, ends ? edge : Waves, ends ? crest with { X = span.X, Y = span.Y } : crest, _water.Bed));
        int triangles = 0;
        for (int edges = 0; edges < 16; edges++)
        {
            var tiles = _visible[edges];
            if (tiles.Count == 0) continue;
            // Steps of four keep the number of buffers low. The rest of a buffer holds tiles too small to see. The audit rejects a size of zero.
            int count = (tiles.Count + 3) & ~3;
            if (!_instances.TryGetValue((edges, count), out var instances)) _instances.Add((edges, count), instances = new(count));
            for (int i = 0; i < count; i++)
                instances[i] = i < tiles.Count ? tiles[i] : new(Matrix4x4.CreateScale(1e-5f, 1, 1e-5f) * Matrix4x4.CreateTranslation(min), map);
            if (_seaMeshes[edges]?.Shading != shading)
                _seaMeshes[edges] = new(_tile ??= Tile(), TileIndices[edges] ??= Index(edges)) { Shading = shading };
            var mesh = _seaMeshes[edges]!;
            scene.Batches.Add(instances.Bind(mesh, RenderPass.Transparent) with { Bounds = new(min, max) });
            triangles += tiles.Count * mesh.Indices.Length / 3;
        }
        return triangles;

        void Visit(int x, int z, float size)
        {
            float gap = Gap(x, z, size);
            if (gap > Distance) return;
            float sway = Reach;
            Vector3 low = new(x * size - sway, level - sway, z * size - sway), high = new((x + 1) * size + sway, level + sway, (z + 1) * size + sway);
            if (!Geometry.Visible(low, high, scene.ViewProjection) || Lowest(x, z, size) > level + sway) return;
            if (size > Finest && gap < SplitRange * size)
            {
                for (int k = 0; k < 4; k++) Visit(2 * x + (k & 1), 2 * z + (k >> 1), size / 2);
                return;
            }
            // An edge next to a coarser tile leaves out every second vertex.
            int edges = (Coarser(x - 1, z) ? 1 : 0) | (Coarser(x + 1, z) ? 2 : 0) | (Coarser(x, z - 1) ? 4 : 0) | (Coarser(x, z + 1) ? 8 : 0);
            _visible[edges].Add(new(Matrix4x4.CreateScale(size, 1, size) * Matrix4x4.CreateTranslation(x * size, level, z * size), map));
            (min, max) = (Vector3.Min(min, low), Vector3.Max(max, high));

            // The neighbor's parent stays whole when the eye is far enough from it.
            bool Coarser(int i, int j) => size < root && (i >> 1 != x >> 1 || j >> 1 != z >> 1) && Gap(i >> 1, j >> 1, size * 2) >= SplitRange * size * 2;
        }

        float Gap(int x, int z, float size) => Vector3.Distance(eye,
            new(Math.Clamp(eye.X, x * size, (x + 1) * size), level, Math.Clamp(eye.Z, z * size, (z + 1) * size)));
    }

    private float Lowest(int x, int z, float size)
    {
        if (_water.Bed is not { } bed) return float.NegativeInfinity;
        var key = (x, z, (int)size);
        if (_lowest.TryGetValue(key, out float low)) return low;
        float scale = (bed.Resolution - 1) / (8 * bed.Size);
        int x0 = Block(x * size - bed.Corner.X), x1 = Block((x + 1) * size - bed.Corner.X);
        int z0 = Block(z * size - bed.Corner.Y), z1 = Block((z + 1) * size - bed.Corner.Y);
        low = float.PositiveInfinity;
        for (int j = z0; j <= z1; j++)
            for (int i = x0; i <= x1; i++) low = MathF.Min(low, _floor![j * _blocks + i]);
        if (_lowest.Count > 20_000) _lowest.Clear();
        _lowest.Add(key, low);
        return low;

        int Block(float distance) => (int)Math.Clamp(distance * scale, 0, _blocks - 1);
    }

    private static Vertex[] Tile()
    {
        var vertices = new Vertex[(Quads + 1) * (Quads + 1)];
        for (int z = 0, at = 0; z <= Quads; z++)
            for (int x = 0; x <= Quads; x++)
                vertices[at++] = new(new((float)x / Quads, 0, (float)z / Quads), Vector3.UnitY, Vector4.One, default);
        return vertices;
    }

    private static uint[] Index(int edges)
    {
        var indices = new List<uint>(Quads * Quads * 6);
        for (int z = 0; z < Quads; z++)
            for (int x = 0; x < Quads; x++)
            {
                uint a = Corner(x, z), b = Corner(x + 1, z), c = Corner(x, z + 1), d = Corner(x + 1, z + 1);
                // Alternate the diagonal, so that no direction stands out in the waves.
                if ((x + z) % 2 == 0)
                {
                    Add(a, d, b);
                    Add(a, c, d);
                }
                else
                {
                    Add(a, c, b);
                    Add(b, c, d);
                }
            }
        return [.. indices];

        uint Corner(int x, int z)
        {
            if (x == 0 && (edges & 1) != 0 || x == Quads && (edges & 2) != 0) z &= ~1;
            if (z == 0 && (edges & 4) != 0 || z == Quads && (edges & 8) != 0) x &= ~1;
            return (uint)(z * (Quads + 1) + x);
        }

        void Add(uint a, uint b, uint c)
        {
            if (a != b && b != c && a != c) indices.AddRange([a, b, c]);
        }
    }

    // Rivers

    private void Build(River river)
    {
        var path = river.Path;
        int columns = Math.Clamp((int)MathF.Ceiling(2 * (river.HalfWidth + river.Margin) / .6f), 4, 64), chunks = Math.Max(1, (int)MathF.Round(path.Length / ChunkLength));
        var rows = new List<(Vector2 Center, Vector2 Direction, float Height, float Slope, float Along, float Half)>();
        for (int i = 0; i + 1 < path.Points.Count; i++)
        {
            TerrainPathPoint a = path.At(i), b = path.At(i + 1);
            float start = river.HalfWidthAt(a), end = river.HalfWidthAt(b);
            int steps = Math.Max(1, (int)MathF.Ceiling((b.Along - a.Along) / .8f));
            for (int k = 0; k < steps + (i + 2 == path.Points.Count ? 1 : 0); k++)
            {
                float t = (float)k / steps;
                var p = Vector3.Lerp(path.Points[i], path.Points[i + 1], t);
                rows.Add((new(p.X, p.Z), Vector2.Normalize(Vector2.Lerp(a.Direction, b.Direction, t)), p.Y - river.Freeboard,
                    float.Lerp(a.Slope, b.Slope, t), float.Lerp(a.Along, b.Along, t),
                    (start == end ? start : float.Lerp(start, end, t)) + river.Margin));
            }
        }
        for (int chunk = 0, first = 0; chunk < chunks && first < rows.Count - 1; chunk++)
        {
            int last = first + 1;
            while (last < rows.Count - 1 && (chunk == chunks - 1 || rows[last].Along < (chunk + 1) * path.Length / chunks)) last++;
            var vertices = new Vertex[(last - first + 1) * (columns + 1)];
            var indices = new uint[(last - first) * columns * 6];
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            int v = 0, n = 0;
            for (int row = first; row <= last; row++)
            {
                var (center, direction, height, slope, _, half) = rows[row];
                var normal = Vector3.Normalize(new(direction.X * slope, 1, direction.Y * slope));
                for (int column = 0; column <= columns; column++, v++)
                {
                    float side = half * (2f * column / columns - 1);
                    var at = center + side * new Vector2(-direction.Y, direction.X);
                    river.Sample(at.X, at.Y, out _, out var current, out float rough);
                    var position = new Vector3(at.X, height, at.Y);
                    vertices[v] = new(position, normal, new(current, rough, 1), default);
                    (min, max) = (Vector3.Min(min, position), Vector3.Max(max, position));
                    if (row == last || column == columns) continue;
                    uint a = (uint)v, b = a + 1, c = a + (uint)columns + 1, d = c + 1;
                    foreach (uint index in (ReadOnlySpan<uint>)[a, c, b, b, c, d]) indices[n++] = index;
                }
            }
            float sway = _water.Ripples == null ? 0 : WaterRipples.Limit;
            _stretches.Add(new(new(vertices, indices), min - new Vector3(0, sway, 0), max + new Vector3(0, sway, 0)));
            first = last;
        }
    }

    // Under water

    private void Submerge(Scene scene, Vector3 eye, float level, Vector4 crest, Vector4 calm, Vector4 map)
    {
        if (!Matrix4x4.Invert(scene.ViewProjection, out var inverse)) return;
        // A rectangle just behind the near plane, as large as the view.
        Vector3 a = Corner(-1, -1), right = Corner(1, -1) - a, up = Corner(-1, 1) - a;
        float lowest = MathF.Min(MathF.Min(a.Y, a.Y + right.Y), MathF.Min(a.Y + up.Y, a.Y + right.Y + up.Y));
        bool sea = _water.HasSea && lowest < level + Reach && (_water.Bed is not { } bed || bed.Height(eye.X, eye.Z) < eye.Y);
        float surface = level;
        bool river = false;
        foreach (var stream in _water.Rivers)
            if (stream.Sample(eye.X, eye.Z, out float height, out _, out _) && (!_water.HasSea || height > level)
                && lowest < height + (_ripples == null ? 0 : WaterRipples.Limit))
                (river, surface) = (true, height);
        if (!sea && !river) return;
        var world = new Matrix4x4(right.X, right.Y, right.Z, 0, up.X, up.Y, up.Z, 0, 0, 0, 0, 0, a.X, a.Y, a.Z, 1);
        _belowInstance[0] = new(world, map);
        var data = new Vector4(surface, river ? 1 : 0, 0, 0);
        if (_belowData[0] != data)
        {
            _belowData[0] = data;
            InstanceData.MarkChanged(_belowData);
        }
        // An unlit material keeps its fog switch and blend in the factors that light would use.
        var shading = Style(_below, river ? Rivers : Sea, river ? default : Waves, river ? calm : crest, _water.Bed);
        scene.Batches.Add(_belowInstance.Bind(new Mesh(Window.Vertices, Window.Indices) { Shading = shading }, RenderPass.Transparent)
            with { Data = _belowData, Bounds = new(Vector3.Min(eye, a) - new Vector3(1000), Vector3.Max(eye, a) + new Vector3(1000)) });

        Vector3 Corner(float x, float y)
        {
            Vector4 near = Vector4.Transform(new Vector4(x, y, 0, 1), inverse), far = Vector4.Transform(new Vector4(x, y, 1, 1), inverse);
            Vector3 p = new Vector3(near.X, near.Y, near.Z) / near.W, q = new Vector3(far.X, far.Y, far.Z) / far.W;
            return p + (p - eye) * .02f + (q - p) * 1e-5f;
        }
    }

    private static class Window
    {
        public static readonly Vertex[] Vertices =
        [
            new(default, Vector3.UnitY, Vector4.One, default), new(new(1, 0, 0), Vector3.UnitY, Vector4.One, default),
            new(new(0, 1, 0), Vector3.UnitY, Vector4.One, default), new(new(1, 1, 0), Vector3.UnitY, Vector4.One, default)
        ];
        public static readonly uint[] Indices = [0, 1, 2, 2, 1, 3];
    }

    // Textures

    // Heights of the ground with the high byte in red and the low byte in green.
    private static TextureMap Encode(WaterBed bed)
    {
        var samples = bed.Samples;
        var pixels = new byte[samples.Length * 4];
        for (int i = 0; i < samples.Length; i++)
        {
            pixels[i * 4] = (byte)(samples[i] >> 8);
            pixels[i * 4 + 1] = (byte)samples[i];
            pixels[i * 4 + 3] = 255;
        }
        return new(new Atlas(bed.Resolution, bed.Resolution, pixels), 0, 33071, 33071, 9728, 9728);
    }

    private void Calm()
    {
        var pixels = _ripples!.Pixels;
        for (int i = 0; i < pixels.Length; i += 4) (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = (128, 128, 0, 128);
    }

    private Vector4 DrawRipples(float blend)
    {
        if (_water.Ripples is not { } ripples) return new(0, 0, 1, 0);
        var map = new Vector4(ripples.Corner, ripples.Size, ripples.Active ? 1 : 0);
        if (!ripples.Active)
        {
            if (_drawnRipples)
            {
                Calm();
                _ripples!.MarkPixelsChanged();
            }
            _drawnRipples = false;
            return map;
        }
        _drawnRipples = true;
        ripples.Read(blend, _heights, _foam);
        int n = ripples.Cells;
        float scale = .5f / ripples.CellSize;
        var pixels = _ripples!.Pixels;
        for (int z = 0, i = 0; z < n; z++)
            for (int x = 0; x < n; x++, i++)
            {
                float across = (_heights![x < n - 1 ? i + 1 : i] - _heights[x > 0 ? i - 1 : i]) * scale;
                float along = (_heights[z < n - 1 ? i + n : i] - _heights[z > 0 ? i - n : i]) * scale;
                pixels[i * 4] = Slope(across);
                pixels[i * 4 + 1] = Slope(along);
                pixels[i * 4 + 2] = (byte)(Math.Clamp(_foam![i], 0, 1) * 255 + .5f);
                pixels[i * 4 + 3] = (byte)(128.5f + 127 * Math.Clamp(_heights[i] / WaterRipples.Limit, -1, 1));
            }
        _ripples.MarkPixelsChanged();
        return map;

        static byte Slope(float s) => (byte)(128.5f + 127 * MathF.CopySign(MathF.Sqrt(MathF.Min(MathF.Abs(s), 1)), s));
    }

    private static SurfaceShader Load(string name)
    {
        using var stream = typeof(WaterGeometry).Assembly.GetManifestResourceStream($"Mantis.Rendering.{name}.surface.gz")
            ?? throw new InvalidOperationException("Mantis.Rendering is missing its water programs.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        return SurfaceShader.Load(gzip);
    }
}
