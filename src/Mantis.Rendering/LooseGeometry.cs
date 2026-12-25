using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws <see cref="LooseGround"/> together with the terrain below it. Terrain tiles that nothing touched are drawn by their
/// <see cref="TerrainGeometry"/>. The others are divided into squares of 32 × 32 quads, small ones where a rut is near and larger ones
/// far away, so ruts stay visible long after the player has moved on. The squares use the material, the weights and the lighting of the terrain.
/// </summary>
public sealed class LooseGeometry : IDisposable
{
    private const int Size = TerrainTile.Size, Shift = 5, Row = Size + 1, Samples = Size + 3;
    // The grid, and a wall down from each edge, which closes the gap to a neighbor with another number of quads.
    private const int Corners = Row * Row, VertexCount = Corners + 4 * Row;
    private static readonly uint[] Indices = Index();

    // A square of one level: 2^level squares of the loose ground wide.
    private readonly record struct Node(int Level, int X, int Z);

    private sealed class Patch
    {
        public Vertex[] Vertices = new Vertex[VertexCount];
        public Mesh? Mesh;
        public Batch Batch;
        public Vector3 Min, Max;
        // The vertices to read again, as columns and rows of the grid. None when the last comes before the first.
        public int X0, Z0, X1 = Size, Z1 = Size;
        public bool Stale => X1 >= X0;
        // The sides where the terrain's own tile goes on, one bit each.
        public int Open;
        public long Seen;
        public Instance[]? Instances;
        public ShaderMaterial? Shading;
        public PbrMaterial? Material;
    }

    private readonly LooseGround _loose;
    private readonly TerrainGeometry _ground;
    // The color comes first: the browser's interpreter reads a Vector4 after a LooseSpot from the wrong place.
    private readonly Func<Vector4, LooseSpot, Vector4> _tint;
    private readonly int _levels;
    private readonly Dictionary<Node, Patch> _patches = [];
    // For each touched square, how far each level lies from the exact surface.
    private readonly Dictionary<TerrainTile, float[]?> _errors = [];
    private readonly Dictionary<TerrainTile, HashSet<TerrainTile>> _touched = [];
    private readonly HashSet<TerrainTile> _covered = [];
    private readonly List<Node> _nodes = [];
    private readonly float[] _heights = new float[Samples * Samples], _rises = new float[Samples * Samples];
    private readonly LooseSpot[] _spots = new LooseSpot[Samples * Samples];
    private long _frame;
    private bool _disposed;

    /// <param name="loose">The loose ground.</param>
    /// <param name="ground">Draws the terrain that the loose ground lies on.</param>
    /// <param name="tint">The vertex color at a place, from the terrain's own color and what lies there. A surface shader can
    /// read it as i.color. Without it, pressed material is darker.</param>
    public LooseGeometry(LooseGround loose, TerrainGeometry ground, Func<Vector4, LooseSpot, Vector4>? tint = null)
    {
        ArgumentNullException.ThrowIfNull(loose);
        ArgumentNullException.ThrowIfNull(ground);
        if (!ReferenceEquals(ground.Terrain, loose.Ground)) throw new ArgumentException("Expected the geometry of the terrain below the loose ground.", nameof(ground));
        (_loose, _ground, _tint) = (loose, ground, tint ?? Darken);
        _levels = BitOperations.Log2((uint)loose.Detail) + 1;
        foreach (var (x, z) in loose.Touched) Touch(x * Size, z * Size, x * Size + Size - 1, z * Size + Size - 1);
        loose.Stirred += Touch;
        ground.Terrain.Changed += Follow;
    }

    /// <summary>
    /// How much smaller the error of ruts must be than the scene's <see cref="Scene.LodPixelError"/>. Ruts are narrow, so
    /// a rough grid shows sooner than on hills.
    /// </summary>
    public float Sharpness
    {
        get;
        set => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 4;

    /// <summary>Squares drawn in the latest frame, for the camera or the sun.</summary>
    public int Squares { get; private set; }

    public void Dispose()
    {
        _disposed = true;
        _loose.Stirred -= Touch;
        _ground.Terrain.Changed -= Follow;
        _patches.Clear();
    }

    /// <summary>Drop all cached meshes, for example after changing what the tint returns.</summary>
    public void Clear() => _patches.Clear();

    private static Vector4 Darken(Vector4 color, LooseSpot spot)
    {
        float share = 1 - .3f * MathF.Min(1, spot.Pressed / .06f) + .05f * spot.Loosened;
        return new(color.X * share, color.Y * share, color.Z * share, color.W);
    }

    // Samples of one square changed, from the first to the last. The first ones of a square are also the last ones of the squares before
    // it, which may belong to another tile.
    private void Touch(int x0, int z0, int x1, int z1)
    {
        int shift = _levels - 1;
        for (int z = z0 - 1 >> Shift; z <= z1 >> Shift; z++)
            for (int x = x0 - 1 >> Shift; x <= x1 >> Shift; x++)
            {
                var tile = new TerrainTile(x >> shift, z >> shift);
                if (!_touched.TryGetValue(tile, out var squares)) _touched.Add(tile, squares = []);
                squares.Add(new(x, z));
                _errors[new(x, z)] = null;
            }
        // Normals also depend on the samples next to a vertex, and a far grid averages a few more.
        for (int level = 0; level < _levels; level++)
        {
            int step = 1 << level, near = 2 * step, wide = Size << level;
            for (int z = FloorDiv(z0 - near, wide); z <= FloorDiv(z1 + near, wide); z++)
                for (int x = FloorDiv(x0 - near, wide); x <= FloorDiv(x1 + near, wide); x++)
                {
                    if (!_patches.TryGetValue(new(level, x, z), out var patch)) continue;
                    int left = x * wide, top = z * wide;
                    Renew(patch, Math.Max(0, FloorDiv(x0 - near - left, step)), Math.Max(0, FloorDiv(z0 - near - top, step)),
                        Math.Min(Size, FloorDiv(x1 + near - left, step) + 1), Math.Min(Size, FloorDiv(z1 + near - top, step) + 1));
                }
        }

        static int FloorDiv(int a, int powerOfTwo) => a >> BitOperations.Log2((uint)powerOfTwo);
    }

    private static void Renew(Patch patch, int x0, int z0, int x1, int z1) => (patch.X0, patch.Z0, patch.X1, patch.Z1) = patch.Stale
        ? (Math.Min(patch.X0, x0), Math.Min(patch.Z0, z0), Math.Max(patch.X1, x1), Math.Max(patch.Z1, z1)) : (x0, z0, x1, z1);

    // The hard ground changed, and with it the height of all that lies on it.
    private void Follow(TerrainArea area)
    {
        if (!area.Edit) return;
        foreach (var (node, patch) in _patches)
        {
            // In cells of the terrain.
            float size = (float)(Size << node.Level) / _loose.Detail;
            if (node.X * size <= area.X1 + 1 && (node.X + 1) * size >= area.X0 - 1 && node.Z * size <= area.Z1 + 1 && (node.Z + 1) * size >= area.Z0 - 1) Renew(patch, 0, 0, Size, Size);
        }
    }

    /// <summary>
    /// Append the terrain and the loose ground that the camera or the sun sees. Call it instead of <see cref="TerrainGeometry.AppendVisible(Scene, int, int)"/>,
    /// after setting the scene's camera, lighting and pixel error. Returns the number of triangles for the camera.
    /// </summary>
    public int AppendVisible(Scene scene, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _frame++;
        var projection = LodProjection.Create(scene.ViewProjection, width, height, scene.LodPixelError / Sharpness);
        _covered.Clear();
        _nodes.Clear();
        foreach (var (tile, squares) in _touched)
        {
            if (!_ground.Terrain.Contains(tile)) continue;
            var top = new Node(_levels - 1, tile.X, tile.Z);
            var (low, high) = Bounds(top, tile);
            if (!Geometry.Visible(low, high, scene.ViewProjection) && !scene.VisibleToLight(low, high))
            {
                _covered.Add(tile);
                continue;
            }
            // Too far away to see any of it.
            float allowed = projection.AllowedError(new(low, high)), most = 0;
            foreach (var square in squares) most = MathF.Max(most, Errors(square)[_levels]);
            if (most <= allowed) continue;
            _covered.Add(tile);
            Divide(top, tile, squares, projection, scene.ViewProjection);
        }
        int triangles = _ground.AppendVisible(scene, width, height, _covered);
        Squares = 0;
        foreach (var node in _nodes)
        {
            var patch = Get(node);
            bool seen = Geometry.Visible(patch.Min, patch.Max, scene.ViewProjection), lit = scene.VisibleToLight(patch.Min, patch.Max);
            if (!seen && !lit) continue;
            scene.Batches.Add(patch.Batch with { Passes = seen && lit ? RenderPass.Color | RenderPass.Shadow : seen ? RenderPass.Color : RenderPass.Shadow });
            Squares++;
            if (seen) triangles += Indices.Length / 3;
        }
        if ((_frame & 63) == 0)
            foreach (var (node, patch) in _patches)
                if (_frame - patch.Seen > 240) _patches.Remove(node);
        return triangles;
    }

    // Split a square until its grid is fine enough for the ruts in it. What only casts a shadow into the picture stays coarse.
    private void Divide(Node node, TerrainTile tile, HashSet<TerrainTile> squares, in LodProjection projection, in Matrix4x4 view)
    {
        if (node.Level > 0)
        {
            float error = 0;
            int wide = 1 << node.Level, x0 = node.X << node.Level, z0 = node.Z << node.Level;
            foreach (var square in squares)
                if (square.X >= x0 && square.Z >= z0 && square.X < x0 + wide && square.Z < z0 + wide) error = MathF.Max(error, Errors(square)[node.Level]);
            var (low, high) = Bounds(node, tile);
            if (error > projection.AllowedError(new(low, high)) && Geometry.Visible(low, high, view))
            {
                for (int i = 0; i < 4; i++) Divide(new(node.Level - 1, node.X * 2 + (i & 1), node.Z * 2 + (i >> 1)), tile, squares, projection, view);
                return;
            }
        }
        _nodes.Add(node);
    }

    private (Vector3 Low, Vector3 High) Bounds(Node node, TerrainTile tile)
    {
        if (_patches.TryGetValue(node, out var patch) && !patch.Stale) return (patch.Min, patch.Max);
        // The terrain's range with room for what lies on it.
        var (low, high) = _ground.Terrain.Range(tile);
        float size = _loose.CellSize * (Size << node.Level), room = 0;
        if (_touched.TryGetValue(tile, out var squares))
            foreach (var square in squares) room = MathF.Max(room, Errors(square)[_levels]);
        return (new(node.X * size, low - room, node.Z * size), new((node.X + 1) * size, high + room, (node.Z + 1) * size));
    }

    // How far the grids of all levels are from the exact surface, and last the largest rise or rut of all.
    private float[] Errors(TerrainTile square)
    {
        if (_errors.TryGetValue(square, out var known) && known != null) return known;
        Span<float> rise = stackalloc float[Row * Row];
        _loose.Rises(square.X * Size, square.Z * Size, Row, rise);
        var errors = new float[_levels + 1];
        foreach (float r in rise) errors[_levels] = MathF.Max(errors[_levels], MathF.Abs(r));
        for (int level = 1; level < _levels; level++)
        {
            int step = 1 << level;
            float error = errors[level - 1];
            for (int z = 0; z < Row; z++)
                for (int x = 0; x < Row; x++)
                {
                    int x0 = Math.Min(x & -step, Size - step), z0 = Math.Min(z & -step, Size - step);
                    float fx = (x - x0) / (float)step, fz = (z - z0) / (float)step;
                    float a = rise[z0 * Row + x0], d = rise[(z0 + step) * Row + x0 + step];
                    float b = fx >= fz ? rise[z0 * Row + x0 + step] : rise[(z0 + step) * Row + x0];
                    float h = fx >= fz ? a + fx * (b - a) + fz * (d - b) : a + fz * (b - a) + fx * (d - b);
                    error = MathF.Max(error, MathF.Abs(h - rise[z * Row + x]));
                }
            errors[level] = error;
        }
        _errors[square] = errors;
        return errors;
    }

    private Patch Get(Node node)
    {
        if (!_patches.TryGetValue(node, out var patch)) _patches.Add(node, patch = new());
        patch.Seen = _frame;
        int shift = _levels - 1 - node.Level;
        var tile = new TerrainTile(node.X >> shift, node.Z >> shift);
        var (shading, instances) = _ground.Look(tile);
        bool restyled = patch.Mesh == null || !ReferenceEquals(shading, patch.Shading) || !ReferenceEquals(instances, patch.Instances) || _ground.Material != patch.Material;
        int open = Open(node, tile);
        if (patch.Stale || patch.Open != open)
        {
            // Another edge moves vertices anywhere along it.
            if (patch.Open != open) Renew(patch, 0, 0, Size, Size);
            patch.Open = open;
            Fill(node, tile, patch);
            (patch.X0, patch.X1) = (0, -1);
        }
        else if (!restyled) return patch;
        if (restyled)
        {
            patch.Mesh = new Mesh(patch.Vertices, Indices) { Material = _ground.Material, Shading = shading };
            patch.Mesh.VertexStore.Morphs = true;
            (patch.Shading, patch.Instances, patch.Material) = (shading, instances, _ground.Material);
        }
        patch.Mesh!.MarkVerticesChanged();
        patch.Batch = new Batch(patch.Mesh, instances) { StaticTransforms = true };
        return patch;
    }

    // A tile whose ruts are too small to see is drawn without them, so a rut that crosses into it has to end there.
    private int Open(Node node, TerrainTile tile)
    {
        int wide = 1 << _levels - 1 - node.Level, x = node.X - tile.X * wide, z = node.Z - tile.Z * wide, open = 0;
        if (x == 0 && !_covered.Contains(new(tile.X - 1, tile.Z))) open |= 1;
        if (x == wide - 1 && !_covered.Contains(new(tile.X + 1, tile.Z))) open |= 2;
        if (z == 0 && !_covered.Contains(new(tile.X, tile.Z - 1))) open |= 4;
        if (z == wide - 1 && !_covered.Contains(new(tile.X, tile.Z + 1))) open |= 8;
        return open;
    }

    private void Fill(Node node, TerrainTile tile, Patch patch)
    {
        int step = 1 << node.Level, x0 = (node.X << node.Level) * Size, z0 = (node.Z << node.Level) * Size;
        float cell = _loose.CellSize;
        // The vertices to renew with one more sample around them.
        int left = patch.X0, top = patch.Z0, wide = patch.X1 - left + 3, deep = patch.Z1 - top + 3;
        _loose.Gather(x0 + (left - 1) * step, z0 + (top - 1) * step, step, wide, deep, _heights, _rises, _spots);
        Slopes(x0, z0, step);
        // Relative to the corner of the terrain tile, as its own vertices are.
        int tx = tile.X * Size * _loose.Detail, tz = tile.Z * Size * _loose.Detail;
        for (int z = top; z <= patch.Z1; z++)
            for (int x = left; x <= patch.X1; x++)
            {
                int i = (z - top + 1) * wide + x - left + 1;
                // The terrain's tile has no wall below its edge, so take exactly its vertices there and move those between them onto one of them.
                bool level = x == 0 && (patch.Open & 1) != 0 || x == Size && (patch.Open & 2) != 0 || z == 0 && (patch.Open & 4) != 0 || z == Size && (patch.Open & 8) != 0;
                float height = level ? _ground.Terrain.Sample((x0 + x * step) / _loose.Detail, (z0 + z * step) / _loose.Detail) : _heights[i];
                // The terrain's own smooth slope, and that of what lies on it.
                var slope = Slope(x0 + x * step, z0 + z * step) + new Vector2(_rises[i + 1] - _rises[i - 1], _rises[i + wide] - _rises[i - wide]) / (2 * step * cell);
                var normal = Vector3.Normalize(new(-slope.X, 1, -slope.Y));
                var world = new Vector3((x0 + x * step) * cell, height, (z0 + z * step) * cell);
                patch.Vertices[z * Row + x] = new(new((x0 - tx + x * step) * cell, height, (z0 - tz + z * step) * cell), normal,
                    _tint(_ground.ColorAt(world, normal), _spots[i]), new(world.X, world.Z));
            }
        int apart = _loose.Detail / step;
        for (int side = 0; side < 4 && apart > 1; side++)
            for (int k = 0; k < Row && (patch.Open >> side & 1) != 0; k++)
                patch.Vertices[Edge(side, k)] = patch.Vertices[Edge(side, k / apart * apart)];
        float low = float.PositiveInfinity, high = float.NegativeInfinity;
        foreach (ref readonly var vertex in patch.Vertices.AsSpan(0, Corners)) (low, high) = (MathF.Min(low, vertex.Position.Y), MathF.Max(high, vertex.Position.Y));
        float drop = .02f + .5f * step * cell;
        for (int side = 0; side < 4; side++)
            for (int k = 0; k < Row; k++)
            {
                var v = patch.Vertices[Edge(side, k)];
                // Lean out a little below the neighbor. An edge with more vertices than the one beside it leaves gaps as thin as rounding.
                patch.Vertices[Corners + side * Row + k] = v with { Position = v.Position + new Vector3(side == 0 ? -.1f : side == 1 ? .1f : 0, -1, side == 2 ? -.1f : side == 3 ? .1f : 0) * drop };
            }
        patch.Min = new(x0 * cell, low - drop, z0 * cell);
        patch.Max = new((x0 + Size * step) * cell, high, (z0 + Size * step) * cell);
    }

    // Slopes at the terrain's own samples below a square. Between them the terrain is lit as if they blended.
    private void Slopes(int x0, int z0, int step)
    {
        int shift = _levels - 1;
        (_sx, _sz) = (x0 >> shift, z0 >> shift);
        _wide = (x0 + Size * step >> shift) - _sx + 2;
        if (_slopes.Length < _wide * _wide) _slopes = new Vector2[_wide * _wide];
        var terrain = _ground.Terrain;
        for (int z = 0; z < _wide; z++)
            for (int x = 0; x < _wide; x++)
                _slopes[z * _wide + x] = new Vector2(terrain.Sample(_sx + x + 1, _sz + z) - terrain.Sample(_sx + x - 1, _sz + z),
                    terrain.Sample(_sx + x, _sz + z + 1) - terrain.Sample(_sx + x, _sz + z - 1)) / (2 * terrain.CellSize);
    }

    private Vector2 Slope(int x, int z)
    {
        int shift = _levels - 1, cx = x >> shift, cz = z >> shift, i = (cz - _sz) * _wide + cx - _sx;
        float u = (x - (cx << shift)) / (float)_loose.Detail, v = (z - (cz << shift)) / (float)_loose.Detail;
        Vector2 a = _slopes[i], d = _slopes[i + _wide + 1];
        if (u >= v) return a + u * (_slopes[i + 1] - a) + v * (d - _slopes[i + 1]);
        return a + v * (_slopes[i + _wide] - a) + u * (d - _slopes[i + _wide]);
    }

    private Vector2[] _slopes = [];
    private int _sx, _sz, _wide;

    // Along each edge so that its wall looks outward.
    private static int Edge(int side, int k) => side switch
    {
        0 => k * Row,
        1 => (Size - k) * Row + Size,
        2 => Size - k,
        _ => Size * Row + k
    };

    private static uint[] Index()
    {
        var indices = new List<uint>(Size * Size * 6 + 4 * Size * 6);
        for (uint z = 0; z < Size; z++)
            for (uint x = 0; x < Size; x++)
            {
                uint a = z * Row + x, b = a + 1, c = a + Row, d = c + 1;
                indices.AddRange([a, d, b, a, c, d]);
            }
        for (int side = 0; side < 4; side++)
            for (int k = 0; k < Size; k++)
            {
                uint a = (uint)Edge(side, k), b = (uint)Edge(side, k + 1), low = (uint)(Corners + side * Row + k);
                indices.AddRange([a, low, b, b, low, low + 1]);
            }
        return [.. indices];
    }
}
