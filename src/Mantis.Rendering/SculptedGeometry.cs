using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws the resident chunks of <see cref="SculptedGround"/>. Each chunk picks the coarsest of four meshes whose error stays
/// below the scene's <see cref="Scene.LodPixelError"/>. Where two chunks meet, the finer one ends in the line of the coarser,
/// so there are no cracks at any pair of levels. Shadows come from meshes that do not depend on the camera.
/// </summary>
public sealed class SculptedGeometry : IDisposable
{
    /// <summary>Meshes per chunk, from cells of the ground's own size to cells eight times as wide.</summary>
    public const int Levels = GroundMesher.Levels;

    private sealed class Entry
    {
        public readonly float[] Errors = new float[Levels];
        public bool Empty;
        public Vector3 Min, Max;
        public Instance[] Instances = [];
        public readonly Drawn Color = new(), Shadow = new();
    }

    // What a chunk last drew, and the levels of itself and its neighbors that it was made for.
    private sealed class Drawn
    {
        public Batch Batch;
        public long Shape = -1;
    }

    private readonly SculptedGround _ground;
    private readonly Vector4[] _palette = new Vector4[256];
    private readonly Dictionary<GroundChunk, Entry> _chunks = [];
    private bool _disposed;

    /// <summary>Draw with <see cref="Shading"/> or <see cref="Material"/> and no tint.</summary>
    public SculptedGeometry(SculptedGround ground) : this(ground, static _ => Vector4.One) { }

    /// <param name="ground">The ground to draw.</param>
    /// <param name="palette">
    /// Linear RGBA for a material. It becomes the vertex color, mixed where materials meet. A surface shader can read four
    /// materials from it as shares, with one of red, green, blue and alpha set to 1 for each.
    /// </param>
    public SculptedGeometry(SculptedGround ground, Func<byte, Vector4> palette)
    {
        ArgumentNullException.ThrowIfNull(ground);
        ArgumentNullException.ThrowIfNull(palette);
        _ground = ground;
        for (int i = 0; i < 256; i++) _palette[i] = palette((byte)i);
        ground.Changed += Invalidate;
    }

    /// <summary>Material for every chunk. Texture coordinates are world X and Z.</summary>
    public PbrMaterial? Material
    {
        get;
        set
        {
            field = value;
            Restyle();
        }
    }

    /// <summary>Project surface shader for every chunk. Replaces <see cref="Material"/>. Project textures by position, because walls have no coordinates that fit.</summary>
    public ShaderMaterial? Shading
    {
        get;
        set
        {
            field = value;
            Restyle();
        }
    }

    /// <summary>Largest error in world units of the meshes that cast shadows. They stay the same wherever the camera is.</summary>
    public float ShadowError
    {
        get;
        set
        {
            field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
            Restyle();
        }
    } = .05f;

    public int CachedChunks => _chunks.Count;

    /// <summary>Drop all cached meshes.</summary>
    public void Clear() => _chunks.Clear();

    public void Dispose()
    {
        _disposed = true;
        _ground.Changed -= Invalidate;
        Clear();
    }

    private void Restyle()
    {
        foreach (var entry in _chunks.Values) entry.Color.Shape = entry.Shadow.Shape = -1;
    }

    private void Invalidate(GroundChunk chunk) => _chunks.Remove(chunk);

    /// <summary>
    /// Append the chunks that the camera or the sun sees. Set the scene's camera, lighting, live reflections and pixel error first, and pass the
    /// render size in pixels. Returns the number of triangles for the camera.
    /// </summary>
    public int AppendVisible(Scene scene, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var projection = LodProjection.Create(scene.ViewProjection, width, height, scene.LodPixelError);
        _shown.Clear();
        _due.Clear();
        foreach (var chunk in _ground.Chunks)
        {
            var entry = Get(chunk);
            if (entry.Empty) continue;
            bool seen = Geometry.Visible(entry.Min, entry.Max, scene.ViewProjection) || scene.Reflects(entry.Min, entry.Max);
            bool lit = scene.VisibleToLight(entry.Min, entry.Max);
            if (seen) Plan(chunk, entry.Color, projection);
            if (lit) Plan(chunk, entry.Shadow, null);
            if (seen || lit) _shown.Add((entry, seen, lit));
        }
        // A step of the camera can give several chunks another level, and a mesh takes milliseconds.
        if (_due.Count > 1 && !OperatingSystem.IsBrowser()) Parallel.ForEach(_due, Make);
        else foreach (var due in _due) Make(due);
        _due.Clear();
        int triangles = 0;
        foreach (var (entry, seen, lit) in _shown)
        {
            // A coarse mesh can lose all of a small surface.
            if (seen && entry.Color.Batch.Mesh.IndexCount > 0)
            {
                scene.Batches.Add(entry.Color.Batch with { Passes = RenderPass.Color });
                triangles += entry.Color.Batch.Mesh.IndexCount / 3;
            }
            if (lit && entry.Shadow.Batch.Mesh.IndexCount > 0) scene.Batches.Add(entry.Shadow.Batch with { Passes = RenderPass.Shadow });
        }
        return triangles;
    }

    /// <summary>The mesh that a chunk uses for a camera, from 0 for full detail to 3.</summary>
    public int Level(GroundChunk chunk, in LodProjection projection)
    {
        if (!_ground.Contains(chunk)) throw new ArgumentException("The chunk is not resident.", nameof(chunk));
        return Level(Get(chunk), projection);
    }

    // Null stands for the shadows.
    private int Level(Entry entry, in LodProjection? projection)
    {
        if (entry.Empty) return 0;
        float allowed = projection?.AllowedError(new(entry.Min, entry.Max)) ?? ShadowError;
        int level = Levels - 1;
        while (level > 0 && entry.Errors[level] > allowed) level--;
        return level;
    }

    /// <summary>The mesh of a resident chunk for a camera, with its border matched to its neighbors, or null without a surface.</summary>
    public Batch? Get(GroundChunk chunk, in LodProjection projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_ground.Contains(chunk)) throw new ArgumentException("The chunk is not resident.", nameof(chunk));
        var entry = Get(chunk);
        if (entry.Empty) return null;
        _due.Clear();
        Plan(chunk, entry.Color, projection);
        foreach (var due in _due) Make(due);
        return entry.Color.Batch.Mesh.IndexCount == 0 ? null : entry.Color.Batch;
    }

    /// <summary>The mesh of a chunk with a level for itself and each chunk around it, for tests. The levels come in the order of <see cref="GroundMesher.Neighbor"/>.</summary>
    internal Mesh Build(GroundChunk chunk, ReadOnlySpan<int> levels) => Build(chunk, _ground.Look(chunk), GroundMesher.Shape(levels));

    private readonly record struct Due(GroundChunk Chunk, Entry Entry, SculptedGround.Data Data, Drawn Drawn, long Shape);
    private readonly List<Due> _due = [];
    private readonly List<(Entry Entry, bool Seen, bool Lit)> _shown = [];

    // Add the mesh to those that are due if the chunk or one around it has another level than before.
    private void Plan(GroundChunk chunk, Drawn drawn, in LodProjection? projection)
    {
        Span<int> levels = stackalloc int[27];
        for (int z = -1; z <= 1; z++)
            for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    var near = new GroundChunk(chunk.X + x, chunk.Y + y, chunk.Z + z);
                    // No side touches a corner.
                    levels[GroundMesher.Neighbor(x, y, z)] = x != 0 && y != 0 && z != 0 || !_ground.Contains(near) ? 0 : Level(Get(near), projection);
                }
        long shape = GroundMesher.Shape(levels);
        if (drawn.Shape != shape) _due.Add(new(chunk, Get(chunk), _ground.Look(chunk), drawn, shape));
    }

    private void Make(Due due)
    {
        var batch = new Batch(Build(due.Chunk, due.Data, due.Shape), due.Entry.Instances) { StaticTransforms = true, HeightError = Most(due.Entry.Errors, due.Shape) };
        (due.Drawn.Batch, due.Drawn.Shape) = (batch, due.Shape);
    }

    // The error of the coarsest level that the shape contains.
    private static float Most(float[] errors, long shape)
    {
        int most = 0;
        for (int i = 0; i < 19; i++, shape >>= 2) most = Math.Max(most, (int)(shape & 3));
        return errors[most];
    }

    private Mesh Build(GroundChunk chunk, SculptedGround.Data data, long shape)
    {
        var (surface, colors) = GroundMesher.Build(data.Distances!, data.Materials!, shape, _palette);
        var origin = _ground.Origin(chunk);
        var vertices = new Vertex[surface.Positions.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            // Every mesh takes its normals from the full samples, so shared vertices are lit alike.
            var local = surface.Positions[i] * _ground.CellSize;
            vertices[i] = new(local, Normal(data.Distances!, surface.Positions[i]), colors[i], new(origin.X + local.X, origin.Z + local.Z));
        }
        return new Mesh(vertices, Array.ConvertAll(surface.Indices, i => (uint)i)) { Material = Material, Shading = Shading };
    }

    private Entry Get(GroundChunk chunk)
    {
        if (_chunks.TryGetValue(chunk, out var entry)) return entry;
        entry = new();
        _chunks.Add(chunk, entry);
        var data = _ground.Look(chunk);
        if (data.Distances is not { } samples)
        {
            entry.Empty = true;
            return entry;
        }
        var fine = GroundMesher.Build(samples, data.Materials!, 0, _palette).Mesh;
        if (fine.Indices.Length == 0)
        {
            entry.Empty = true;
            return entry;
        }
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var p in fine.Positions) (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
        for (int level = 1; level < Levels; level++) entry.Errors[level] = MathF.Max(entry.Errors[level - 1], Error(samples, fine.Positions, level) * _ground.CellSize);
        var origin = _ground.Origin(chunk);
        // Coarser meshes reach a little farther, but never out of the chunk.
        var room = new Vector3(entry.Errors[^1]);
        (entry.Min, entry.Max) = (origin + Vector3.Max(min * _ground.CellSize - room, Vector3.Zero), origin + Vector3.Min(max * _ground.CellSize + room, new(_ground.ChunkSize)));
        entry.Instances = [new Instance(Matrix4x4.CreateTranslation(origin), Vector4.One)];
        return entry;
    }

    // How far the surface of a coarser grid lies from the full mesh, in cells: the value of the coarse samples at its vertices.
    private static float Error(short[] samples, Vector3[] surface, int level)
    {
        int wide = 1 << level;
        float most = 0;
        foreach (var p in surface)
        {
            int x = Math.Min((int)p.X & -wide, 16 - wide), y = Math.Min((int)p.Y & -wide, 16 - wide), z = Math.Min((int)p.Z & -wide, 16 - wide);
            most = MathF.Max(most, MathF.Abs(Between(samples, x, y, z, wide, (p - new Vector3(x, y, z)) / wide)));
        }
        return most / SculptedGround.Steps;
    }

    private static float Between(short[] samples, int x, int y, int z, int wide, Vector3 at)
    {
        float Line(int y, int z) => samples[SculptedGround.Offset(x, y, z)] * (1 - at.X) + samples[SculptedGround.Offset(x + wide, y, z)] * at.X;
        float Square(int z) => Line(y, z) * (1 - at.Y) + Line(y + wide, z) * at.Y;
        return Square(z) * (1 - at.Z) + Square(z + wide) * at.Z;
    }

    // The direction in which the distance grows, between the slopes at the eight samples around a place.
    internal static Vector3 Normal(short[] samples, Vector3 p)
    {
        int x = Math.Min((int)p.X, 15), y = Math.Min((int)p.Y, 15), z = Math.Min((int)p.Z, 15);
        Vector3 at = p - new Vector3(x, y, z), sum = default;
        for (int i = 0; i < 8; i++)
        {
            int dx = i & 1, dy = i >> 1 & 1, dz = i >> 2, o = SculptedGround.Offset(x + dx, y + dy, z + dz);
            float weight = (dx == 0 ? 1 - at.X : at.X) * (dy == 0 ? 1 - at.Y : at.Y) * (dz == 0 ? 1 - at.Z : at.Z);
            sum += new Vector3(samples[o + 1] - samples[o - 1], samples[o + SculptedGround.Stride] - samples[o - SculptedGround.Stride],
                samples[o + SculptedGround.Stride * SculptedGround.Stride] - samples[o - SculptedGround.Stride * SculptedGround.Stride]) * weight;
        }
        return RigidMath.Normalize(sum) is var normal && normal != Vector3.Zero ? normal : Vector3.UnitY;
    }
}
