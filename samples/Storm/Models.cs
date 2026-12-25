using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The models that Art/ builds. Each file loads when it is first drawn, so a headless run never decodes a picture.</summary>
internal static class Models
{
    private static readonly ConcurrentDictionary<string, ModelScene> Loaded = new();
    public static Assets Assets { get; } = Assets.Load(typeof(ProjectGame).Assembly);

    public static ModelScene Scene(string file) => Loaded.GetOrAdd(file, static file =>
    {
        using var stream = Open(file + ".glb", file);
        return Assets.ReadScene(stream);
    });

    /// <summary>A file in Assets/, from the game or beside an export.</summary>
    public static Stream Open(string file, string script) => Assets.Open(typeof(ProjectGame).Assembly, file)
        ?? throw new InvalidOperationException($"Missing Assets/{file}. Run Art/{script}.py.");

    /// <summary>The meshes of one node, one for each material. A material with a shader of its own name in Art/ gets it.</summary>
    public static Mesh[] Part(string file, string node, params ReadOnlySpan<(string Material, ShaderMaterial Shading)> shaders)
    {
        var scene = Scene(file);
        var found = new List<Mesh>();
        foreach (var part in scene.Primitives)
        {
            if (scene.Nodes[part.NodeIndex].Name != node) continue;
            var mesh = part.Mesh;
            foreach (var (material, shading) in shaders)
                if (part.MaterialName == material) mesh = new(mesh.Vertices, mesh.Indices) { Shading = shading, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
            found.Add(mesh);
        }
        return found.Count > 0 ? [.. found] : throw new InvalidOperationException($"{file}.glb has no node named {node}. Run Art/{file}.py.");
    }

    /// <summary>The meshes of one node with the names of their materials.</summary>
    public static List<(string Material, Mesh Mesh)> Split(string file, string node)
    {
        var scene = Scene(file);
        return [.. scene.Primitives.Where(p => scene.Nodes[p.NodeIndex].Name == node).Select(p => (p.MaterialName ?? "", p.Mesh))];
    }

    public static Mesh With(Mesh mesh, ShaderMaterial shading) => new(mesh.Vertices, mesh.Indices) { Shading = shading };

    /// <summary>A square of one meter around the origin that faces along Z.</summary>
    public static Mesh Quad(ShaderMaterial shading) => new(
        [new(new(-.5f, -.5f, 0), Vector3.UnitZ, default, new(0, 1)), new(new(.5f, -.5f, 0), Vector3.UnitZ, default, new(1, 1)),
            new(new(.5f, .5f, 0), Vector3.UnitZ, default, new(1, 0)), new(new(-.5f, .5f, 0), Vector3.UnitZ, default, new(0, 0))], [0, 1, 2, 0, 2, 3]) { Shading = shading };

    public static ShaderMaterial Shader(string name, float metallic = 0, float roughness = 1) =>
        Assets.Surface(name).CreateMaterial(new PbrMaterial(Vector4.One, metallic, roughness));

    public static Matrix4x4 Place(JointPose pose) => Matrix4x4.CreateFromQuaternion(pose.Rotation) * Matrix4x4.CreateTranslation(pose.Position);
}
