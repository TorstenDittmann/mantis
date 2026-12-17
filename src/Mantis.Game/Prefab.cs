using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>A drawable leaf. Id is relative to its prefab, for example west/door/panel.</summary>
public readonly record struct PrefabPart(string Id, string Kind, string AssetId, Mesh Mesh,
    Matrix4x4 Transform, string? MaterialId, Vector4 Tint);

/// <summary>Precompiled static composition in authored draw order. Mesh resources are shared.</summary>
public sealed class Prefab
{
    private readonly PrefabPart[] _parts;
    private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);

    internal Prefab(string id, PrefabPart[] parts, int depth)
    {
        Id = id;
        Depth = depth;
        _parts = parts;
        for (int i = 0; i < parts.Length; i++) _index.Add(parts[i].Id, i);
    }

    public string Id { get; }
    public ReadOnlySpan<PrefabPart> Parts => _parts;
    public PrefabPart this[string path] => _index.TryGetValue(path, out int index) ? _parts[index]
        : throw new InvalidDataException($"Unknown part '{path}' in prefab '{Id}'.");
    internal int Depth { get; }

    /// <summary>Place once, then reuse the returned batches across frames. Adjacent equal meshes share a draw.</summary>
    public Batch[] Instantiate(Matrix4x4? world = null)
    {
        var batches = new List<Batch>();
        for (int start = 0; start < _parts.Length;)
        {
            var mesh = _parts[start].Mesh;
            int end = start + 1;
            while (end < _parts.Length && _parts[end].Mesh == mesh) end++;
            var instances = new Instance[end - start];
            for (int i = start; i < end; i++)
            {
                ref readonly var part = ref _parts[i];
                var model = world.HasValue ? part.Transform * world.Value : part.Transform;
                if (!IsAffine(model))
                    throw new ArgumentException($"Expected a finite affine transform at '{Id}/{part.Id}'.", nameof(world));
                instances[i - start] = new(model, part.Tint);
            }
            batches.Add(new(mesh, instances));
            start = end;
        }
        return batches.ToArray();
    }

    internal static bool IsAffine(in Matrix4x4 matrix)
    {
        for (int row = 0; row < 4; row++)
            for (int column = 0; column < 3; column++)
                if (!float.IsFinite(matrix[row, column])) return false;
        return matrix.M14 == 0 && matrix.M24 == 0 && matrix.M34 == 0 && matrix.M44 == 1;
    }
}
