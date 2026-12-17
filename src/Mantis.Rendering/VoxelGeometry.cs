using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Lazily mesh solid cells into exposed, same-material rectangles. Meshes and instance arrays
/// retain their identities across frames until a change to the chunk or its shared faces.
/// </summary>
public sealed partial class VoxelGeometry : IDisposable
{
    private readonly VoxelWorld _world;
    private readonly Func<byte, Vector4> _color;
    private readonly Dictionary<VoxelChunk, Batch?> _cache = [];
    private bool _disposed;

    public VoxelGeometry(VoxelWorld world, Func<byte, Vector4> color)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(color);
        _world = world;
        _color = color;
        world.Changed += Invalidate;
    }

    public int CachedChunks => _cache.Count;

    private void Invalidate(VoxelChunk chunk) => _cache.Remove(chunk);

    /// <summary>Drop all cached batches, for example after changing the material palette.</summary>
    public void Clear() => _cache.Clear();

    public void Dispose()
    {
        _disposed = true;
        _world.Changed -= Invalidate;
        Clear();
    }

    /// <summary>Return null for missing, empty, or completely enclosed chunks.</summary>
    public Batch? Get(VoxelChunk chunk)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_cache.TryGetValue(chunk, out var batch)) return batch;
        var cells = _world.Cells(chunk);
        if (cells.IsEmpty) return null;
        var mesh = Build(chunk, cells);
        if (mesh is not null)
        {
            var model = Matrix4x4.CreateScale(_world.CellSize);
            model.Translation = Origin(chunk);
            batch = new Batch(mesh, [new Instance(model, Vector4.One)]);
        }
        _cache.Add(chunk, batch);
        return batch;
    }

    private Vector3 Origin(VoxelChunk chunk) =>
        new Vector3(chunk.X, chunk.Y, chunk.Z) * (VoxelChunk.Size * _world.CellSize);

    /// <summary>Append all resident geometry without culling.</summary>
    public void Append(Scene scene)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var chunk in _world.Chunks)
            if (Get(chunk) is Batch batch)
                scene.Batches.Add(batch);
    }

    /// <summary>Set the camera and light first. Offscreen shadow casters remain in the shadow pass.</summary>
    public void AppendVisible(Scene scene)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var size = new Vector3(VoxelChunk.Size * _world.CellSize);
        foreach (var chunk in _world.Chunks)
        {
            var min = Origin(chunk);
            var max = min + size;
            var passes = Geometry.Visible(min, max, scene.ViewProjection) ? RenderPass.Color : RenderPass.None;
            if (scene.Lighting is Lighting light && Geometry.Visible(min, max, light.LightViewProjection))
                passes |= RenderPass.Shadow;
            if (passes != RenderPass.None && Get(chunk) is Batch batch)
                scene.Batches.Add(batch with { Passes = passes });
        }
    }

    private Mesh? Build(VoxelChunk chunk, ReadOnlySpan<byte> cells)
    {
        const int size = VoxelChunk.Size;
        if (!cells.ContainsAnyExcept((byte)0)) return null;
        List<Vertex> vertices = [];
        List<uint> indices = [];
        Span<byte> mask = stackalloc byte[size * size];
        ReadOnlySpan<int> stride = [1, size, size * size];
        for (int axis = 0; axis < 3; axis++)
        {
            // Cyclic axes keep U cross V aligned with the outward positive normal.
            int u = (axis + 1) % 3, v = (axis + 2) % 3;
            for (int side = -1; side <= 1; side += 2)
            {
                var neighbor = _world.Cells(chunk.Offset(axis, side));
                Vector3 normal = default;
                normal[axis] = side;
                for (int slice = 0; slice < size; slice++)
                {
                    bool edge = slice + side is < 0 or >= size;
                    var other = edge ? neighbor : cells;
                    int delta = side * stride[axis] * (edge ? 1 - size : 1);
                    for (int y = 0; y < size; y++)
                    {
                        int row = slice * stride[axis] + y * stride[v];
                        for (int x = 0; x < size; x++)
                        {
                            int i = row + x * stride[u];
                            mask[x + y * size] = cells[i] != 0 && (other.IsEmpty || other[i + delta] == 0)
                                ? cells[i] : (byte)0;
                        }
                    }

                    // Peel rectangles from the face mask. Clear consumed cells so subsequent
                    // rows cannot emit the same area twice.
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                        {
                            int offset = y * size + x;
                            byte material = mask[offset];
                            if (material == 0) continue;
                            int w = 1, h = 1;
                            while (x + w < size && mask[offset + w] == material) w++;
                            while (y + h < size &&
                                !mask.Slice(offset + h * size, w).ContainsAnyExcept(material)) h++;
                            for (int row = 0; row < h; row++) mask.Slice(offset + row * size, w).Clear();

                            Vector3 p = default, du = default, dv = default;
                            p[axis] = slice + (side > 0 ? 1 : 0);
                            p[u] = x;
                            p[v] = y;
                            du[u] = w;
                            dv[v] = h;
                            if (side < 0) (du, dv) = (dv, du);
                            var color = _color(material);
                            uint start = (uint)vertices.Count;
                            vertices.Add(new(p, normal, color, default));
                            vertices.Add(new(p + du, normal, color, default));
                            vertices.Add(new(p + du + dv, normal, color, default));
                            vertices.Add(new(p + dv, normal, color, default));
                            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
                            x += w - 1;
                        }
                }
            }
        }
        return vertices.Count == 0 ? null : new Mesh(vertices.ToArray(), indices.ToArray());
    }
}
