using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace Mantis.Breach;

/// <summary>
/// A square of (2 * scale + 1)² chunks. Scale increases the forest around one
/// gatehouse, leaving the camera, draw distance and breach workload unchanged.
/// </summary>
public sealed class BreachScene
{
    private readonly record struct Chunk(Vector3 Center, Instance[] Blocks);

    private readonly Scene _scene = new() { ClearColor = new(.62f, .84f, .91f, 1) };
    private readonly Chunk[] _chunks;
    private readonly int _center;
    private bool _breached;

    public BreachScene(int scale)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(scale, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(scale, 8);
        int side = 2 * scale + 1;
        _chunks = new Chunk[side * side];
        _center = _chunks.Length / 2;
        _scene.Batches.EnsureCapacity(_chunks.Length);

        int index = 0;
        for (int z = -scale; z <= scale; z++)
            for (int x = -scale; x <= scale; x++)
            {
                var blocks = Ruins.Build(x, z, false);
                var center = new Vector3(x * Ruins.Size, 0, z * Ruins.Size);
                _chunks[index++] = new Chunk(center, blocks);
                TotalInstances += blocks.Length;
            }
    }

    public int TotalChunks => _chunks.Length;
    public int TotalInstances { get; private set; }
    public int VisibleChunks => _scene.Batches.Count;
    public int VisibleInstances { get; private set; }
    public int RebuiltChunks { get; private set; }

    /// <summary>Changed instance payload in the last edit, excluding initial uploads and driver padding.</summary>
    public int LastUploadBytes { get; private set; }

    /// <summary>Point collision in the plane of the central wall, in metres relative to its bottom center.</summary>
    public bool IsBlocked(float x, float y) => Wall.IsBlocked(x, y, _breached);

    /// <summary>Whether a 0.8 m wide, 1.8 m tall upright player fits through the center.</summary>
    public bool CanCross => Wall.CanCross(_breached);

    /// <summary>Remove the central stones once. Static chunks keep their original GPU cache keys.</summary>
    public void Breach()
    {
        if (_breached)
        {
            RebuiltChunks = LastUploadBytes = 0;
            return;
        }

        var blocks = Ruins.Build(0, 0, true);
        TotalInstances += blocks.Length - _chunks[_center].Blocks.Length;
        _chunks[_center] = new Chunk(Vector3.Zero, blocks);
        _breached = true;
        RebuiltChunks = 1;
        LastUploadBytes = blocks.Length * Unsafe.SizeOf<Instance>();
    }

    /// <summary>Returns a reused draw list. Camera yaw is an offset in radians.</summary>
    public Scene Draw(float aspect, float yaw)
    {
        if (!float.IsFinite(aspect) || aspect <= 0)
            throw new ArgumentOutOfRangeException(nameof(aspect));
        if (!float.IsFinite(yaw))
            throw new ArgumentOutOfRangeException(nameof(yaw));

        float angle = yaw + .16f;
        var eye = new Vector3(13 * MathF.Sin(angle), 4.6f, 13 * MathF.Cos(angle));
        var view = Matrix4x4.CreateLookAt(eye, new Vector3(0, 1.9f, 0), Vector3.UnitY);
        var projection = Matrix4x4.CreatePerspectiveFieldOfView(.77f, aspect, .1f, 66);
        _scene.ViewProjection = view * projection;
        _scene.Batches.Clear();
        VisibleInstances = 0;
        foreach (var chunk in _chunks)
        {
            const float half = Ruins.Size / 2f;
            var min = chunk.Center - new Vector3(half, 1, half);
            var max = chunk.Center + new Vector3(half, 10, half);
            if (!Geometry.Visible(min, max, _scene.ViewProjection))
                continue;
            _scene.Add(Geometry.Cube, chunk.Blocks);
            VisibleInstances += chunk.Blocks.Length;
        }
        return _scene;
    }
}
