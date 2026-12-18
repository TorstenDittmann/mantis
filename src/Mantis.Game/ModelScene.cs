using System.Numerics;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>Source node indices are stable. Parent and MeshIndex use -1 when absent.</summary>
public sealed record ModelNode(int Index, string Name, int Parent, IReadOnlyList<int> Children,
    int MeshIndex, Matrix4x4 Local, Matrix4x4 World, bool Active);

/// <summary>One material slot on an active node. Repeated references share their mesh.</summary>
public sealed record ModelPrimitive(int NodeIndex, int MeshIndex, int PrimitiveIndex, string MeshName,
    int MaterialIndex, string MaterialName, Mesh Mesh);

/// <summary>A glTF default scene. Nodes retain file order. Draws follow the authored hierarchy.</summary>
public sealed class ModelScene
{
    private readonly int[] _order;
    private readonly Batch[] _rest;
    public string Name { get; }
    public IReadOnlyList<ModelNode> Nodes { get; }
    public IReadOnlyList<ModelPrimitive> Primitives { get; }
    public IReadOnlyList<string> Diagnostics { get; }

    internal ModelScene(string name, ModelNode[] nodes, ModelPrimitive[] primitives, int[] order, string[] diagnostics)
    {
        Name = name;
        Nodes = Array.AsReadOnly(nodes);
        Primitives = Array.AsReadOnly(primitives);
        Diagnostics = Array.AsReadOnly(diagnostics);
        _order = order;
        _rest = Build(null);
    }

    /// <summary>Resolve a unique active node. Use source indices to disambiguate duplicate names.</summary>
    public int FindNode(string name)
    {
        int found = -1;
        foreach (int index in _order)
        {
            if (Nodes[index].Name != name) continue;
            if (found != -1) throw new ArgumentException($"Ambiguous scene node '{name}'. Use a node index.", nameof(name));
            found = index;
        }
        return found >= 0 ? found : throw new KeyNotFoundException($"Unknown scene node '{name}'.");
    }

    /// <summary>
    /// Override the factors of one named material on one active node. All primitives using that
    /// slot retain their geometry buffers, samplers and alpha mode. Cache the result across frames.
    /// </summary>
    public ModelScene WithMaterial(string nodeName, string materialName, PbrMaterial material)
    {
        int node = FindNode(nodeName);
        material.ValidateMapped();
        int? slot = null;
        var parts = Primitives.ToArray();
        var rest = (Batch[])_rest.Clone();
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.NodeIndex != node || part.MaterialName != materialName) continue;
            if (slot.HasValue && slot != part.MaterialIndex)
                throw new ArgumentException($"Ambiguous material '{materialName}' on node '{nodeName}'.", nameof(materialName));
            slot = part.MaterialIndex;
            var source = part.Mesh;
            var mesh = new Mesh(source.Vertices, source.Indices)
            {
                Surface = source.Surface, Material = material, Maps = source.Maps, Uv1 = source.Uv1
            };
            parts[i] = part with { Mesh = mesh };
            rest[i] = rest[i] with { Mesh = mesh };
        }
        if (!slot.HasValue) throw new KeyNotFoundException($"Unknown material '{materialName}' on node '{nodeName}'.");
        return new ModelScene(this, parts, rest);
    }

    /// <summary>
    /// Give lit primitives a detail finish from <see cref="Finishes"/>. The callback returns the maps and the
    /// tile size in mesh units, or null maps to keep a primitive unchanged. Primitives that already carry
    /// their own maps or no PBR material are skipped. Cache the result across frames.
    /// </summary>
    public ModelScene WithFinish(Func<ModelPrimitive, (SurfaceMaps? Maps, float Tile)> choose)
    {
        ArgumentNullException.ThrowIfNull(choose);
        var parts = Primitives.ToArray();
        var rest = (Batch[])_rest.Clone();
        var done = new Dictionary<Mesh, Mesh>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < parts.Length; i++)
        {
            var source = parts[i].Mesh;
            var own = source.Maps;
            if (own is { BaseColor: not null } or { Normal: not null } or { MetallicRoughness: not null } or { Occlusion: not null }
                or { Emissive: not null } || source.Material is not { Region: null } || source.Shading != null) continue;
            var (maps, tile) = choose(parts[i]);
            if (maps == null) continue;
            if (!done.TryGetValue(source, out var mesh)) done[source] = mesh = Finishes.Apply(source, maps, tile);
            parts[i] = parts[i] with { Mesh = mesh };
            if (ReferenceEquals(rest[i].Mesh, source)) rest[i] = rest[i] with { Mesh = mesh };
        }
        return new ModelScene(this, parts, rest);
    }

    private ModelScene(ModelScene source, ModelPrimitive[] primitives, Batch[] rest)
    {
        Name = source.Name;
        Nodes = source.Nodes;
        Primitives = Array.AsReadOnly(primitives);
        Diagnostics = source.Diagnostics;
        _order = source._order;
        _rest = rest;
    }

    /// <summary>Create an independent pose for frequent placement or local transform changes.</summary>
    public ModelPose CreatePose() => new(this, _order, _rest);

    /// <summary>Append the original pose using cached instance arrays, without per-frame allocation.</summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        scene.Batches.AddRange(_rest);
    }

    /// <summary>
    /// Place a copy with optional replacement local matrices keyed by active node index.
    /// Children inherit changes. Retain these batches and reuse them until the pose changes.
    /// </summary>
    public Batch[] Instantiate(Matrix4x4? placement = null, IReadOnlyDictionary<int, Matrix4x4>? localOverrides = null)
    {
        if (placement == null && localOverrides is not { Count: > 0 }) return (Batch[])_rest.Clone();
        if (placement.HasValue && !Valid(placement.Value))
            throw new ArgumentException("Expected an invertible finite affine placement.", nameof(placement));
        if (localOverrides != null)
            foreach (var (index, local) in localOverrides)
                if ((uint)index >= Nodes.Count || !Nodes[index].Active || !Valid(local))
                    throw new ArgumentException($"Invalid node or local transform at index {index}.", nameof(localOverrides));

        var worlds = new Matrix4x4[Nodes.Count];
        foreach (int index in _order)
        {
            var node = Nodes[index];
            var local = localOverrides != null && localOverrides.TryGetValue(index, out var change) ? change : node.Local;
            var parent = node.Parent < 0 ? placement ?? Matrix4x4.Identity : worlds[node.Parent];
            worlds[index] = local * parent;
            if (!Valid(worlds[index])) throw new ArgumentException($"Invalid world transform at node {index}.");
        }
        return Build(worlds);
    }

    private Batch[] Build(Matrix4x4[]? worlds)
    {
        var result = new Batch[Primitives.Count];
        int previous = -1;
        Instance[] instances = [];
        for (int i = 0; i < result.Length; i++)
        {
            var part = Primitives[i];
            if (previous != part.NodeIndex)
            {
                previous = part.NodeIndex;
                var world = worlds == null ? Nodes[previous].World : worlds[previous];
                instances = worlds != null && world == Nodes[previous].World
                    ? _rest[i].Instances : [new Instance(world, Vector4.One)];
            }
            var pass = part.Mesh.Maps!.Alpha == AlphaMode.Blend ? RenderPass.Transparent : RenderPass.Both;
            result[i] = new Batch(part.Mesh, instances) { Passes = pass, Id = Nodes[part.NodeIndex].Name };
        }
        return result;
    }

    internal static bool Valid(in Matrix4x4 matrix)
    {
        if (matrix.M14 != 0 || matrix.M24 != 0 || matrix.M34 != 0 || matrix.M44 != 1) return false;
        float determinant = matrix.GetDeterminant();
        return float.IsFinite(determinant) && determinant != 0 && float.IsFinite(matrix.Translation.LengthSquared());
    }
}
