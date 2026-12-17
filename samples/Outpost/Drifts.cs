using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

// One grid drives the torch, walking collisions and exposed ice faces.
internal sealed class Drifts
{
    private readonly VoxelWorld _ice = new(cellSize: .25f, capacity: 4);
    private VoxelGeometry? _geometry;
    public int Removed { get; private set; }

    public void Reset()
    {
        foreach (var chunk in _ice.Chunks.ToArray()) _ice.Unload(chunk);
        Removed = 0;
        var random = new Random(42);
        Bank(-16, 16, 9, 8, 1);
        Bank(15, -16, 6, 10, -1);
        Bank(-16, -44, 9, 12, 1);

        void Bank(int wall, int start, int width, int depth, int side)
        {
            for (int z = 0; z < depth; z++)
                for (int x = 0; x < width; x++)
                {
                    float edge = 2f * (z + .5f) / depth - 1;
                    float slope = (float)x / width;
                    int height = Math.Min(6, (int)(6.2f - slope * 5 - edge * edge * 2.8f + random.NextSingle() * 1.3f));
                    for (int y = 0; y < height; y++)
                    {
                        int tint = y == height - 1 ? random.Next(5, 7) : Math.Min(4, 1 + y / 2 + random.Next(2));
                        _ice.Set(wall + x * side, y, start + z, (byte)tint);
                    }
                }
        }
    }

    public void Query(PhysicsBox bounds, List<PhysicsBox> results) => _ice.Query(bounds, results);

    public bool Chip(Vector3 eye, Vector3 forward, float range)
    {
        if (!_ice.Raycast(eye, forward, range, out var hit)) return false;
        var p = hit.Cell;
        _ice.Set(p.X, p.Y, p.Z, 0);
        Removed++;
        return true;
    }

    public void Draw(Scene scene)
    {
        _geometry ??= new VoxelGeometry(_ice, material => material switch
        {
            1 => new(.18f, .51f, .62f, 1),
            2 => new(.28f, .65f, .77f, 1),
            3 => new(.47f, .78f, .84f, 1),
            4 => new(.64f, .87f, .94f, 1),
            5 => new(.84f, .95f, .99f, 1),
            _ => new(.94f, .99f, 1, 1)
        });
        _geometry.AppendVisible(scene);
    }
}
