using System.Numerics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class CourtyardTests
{
    private static string TestsDirectory([CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, ".."));

    [Fact]
    public void CourtyardMatchesBlenderReimportBeforeAndAfterOpeningTheDoor()
    {
        string tests = TestsDirectory();
        using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(tests, "courtyard-reference.json")));
        using var stream = File.OpenRead(Path.Combine(tests, "..", "samples", "Threshold", "Assets", "courtyard.glb"));
        var reference = json.RootElement;
        Verify(Assets.ReadScene(stream), reference);
        // The normal unit run uses the checked-in GLB. The Blender round-trip test also
        // feeds both freshly exported forms through the exact CLI packing path.
        if (Environment.GetEnvironmentVariable("MANTIS_BLENDER_EXPORT") is not { Length: > 0 } folder) return;
        foreach (string source in new[] { "courtyard.glb", "external/courtyard.gltf" })
        {
            byte[] bytes = Cli.GltfPack.Pack(source, path => File.ReadAllBytes(Path.Combine(folder, path)));
            using var packed = new MemoryStream(bytes, false);
            Verify(Assets.ReadScene(packed), reference);
        }
    }

    private static void Verify(ModelScene model, JsonElement reference)
    {
        Assert.Empty(model.Diagnostics);
        CheckHierarchy(model, reference.GetProperty("nodes"));
        CheckMeshes(model, reference);
        CheckMaterials(model, reference.GetProperty("materials"));

        var scene = new Scene { Lighting = new Lighting() };
        model.AppendTo(scene);
        var closed = scene.Batches;
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
        Bounds(reference.GetProperty("bounds"), closed);

        int pivot = model.FindNode("LeafPivot");
        var pose = new Dictionary<int, Matrix4x4>
        {
            [pivot] = Matrix4x4.CreateRotationY(-MathF.PI / 2) * model.Nodes[pivot].Local
        };
        var opened = model.Instantiate(localOverrides: pose);
        int door = model.FindNode("Door");
        Bounds(reference.GetProperty("openDoorBounds"), opened.Where((_, i) => model.Primitives[i].NodeIndex == door));
        for (int i = 0; i < opened.Length; i++)
        {
            var part = model.Primitives[i];
            Assert.Same(closed[i].Mesh, opened[i].Mesh);
            Assert.Equal(model.Nodes[part.NodeIndex].Parent == pivot,
                opened[i].Instances[0].Model != closed[i].Instances[0].Model);
        }
    }

    private static void CheckHierarchy(ModelScene model, JsonElement nodes)
    {
        Assert.Equal(nodes.EnumerateObject().Count(), model.Nodes.Count);
        foreach (var node in model.Nodes)
        {
            var expected = nodes.GetProperty(node.Name);
            Assert.True(node.Active);
            Assert.Equal(node.Index, model.FindNode(node.Name));
            Assert.Equal(expected.GetProperty("parent").GetString(),
                node.Parent < 0 ? null : model.Nodes[node.Parent].Name);
            Assert.Equal(expected.GetProperty("mesh").GetString(),
                model.Primitives.FirstOrDefault(p => p.NodeIndex == node.Index)?.MeshName);
            Assert.All(node.Children, child => Assert.Equal(node.Index, model.Nodes[child].Parent));

            // All authored rotations are identity in the closed pose. Reconstruct the Blender
            // transforms independently in row-vector order, including the child pivot offsets.
            Matrix4x4 local = Local(expected), world = local;
            while (expected.GetProperty("parent").GetString() is string parent)
            {
                expected = nodes.GetProperty(parent);
                world *= Local(expected);
            }
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 4; col++)
                {
                    Near(local[row, col], node.Local[row, col], node.Name);
                    Near(world[row, col], node.World[row, col], node.Name);
                }
        }

        static Matrix4x4 Local(JsonElement node) =>
            Matrix4x4.CreateScale(Vector(node.GetProperty("scale"))) *
            Matrix4x4.CreateTranslation(Vector(node.GetProperty("translation")));
    }

    private static void CheckMeshes(ModelScene model, JsonElement reference)
    {
        var unique = model.Primitives.GroupBy(p => (p.MeshIndex, p.PrimitiveIndex)).Select(group =>
        {
            var first = group.First();
            Assert.All(group, p => Assert.Same(first.Mesh, p.Mesh));
            return first;
        }).ToArray();
        var meshes = reference.GetProperty("meshes");
        Assert.Equal(reference.GetProperty("triangles").GetInt32(), unique.Sum(p => p.Mesh.Indices.Length / 3));
        Assert.Equal(reference.GetProperty("drawTriangles").GetInt32(),
            model.Primitives.Sum(p => p.Mesh.Indices.Length / 3));
        var groups = unique.GroupBy(p => p.MeshIndex).ToArray();
        Assert.Equal(meshes.EnumerateObject().Count(), groups.Length);
        foreach (var group in groups)
        {
            string name = group.First().MeshName;
            var expected = meshes.GetProperty(name);
            var slots = expected.GetProperty("slots");
            Assert.Equal(slots.GetArrayLength(), group.Count());
            foreach (var part in group)
            {
                var slot = slots[part.PrimitiveIndex];
                Assert.Equal(slot.GetProperty("material").GetString(), part.MaterialName);
                Assert.Equal(slot.GetProperty("triangles").GetInt32(), part.Mesh.Indices.Length / 3);
            }
            var sets = expected.GetProperty("uv");
            for (int channel = 0; channel < sets.GetArrayLength(); channel++)
            {
                var min = new Vector2(float.PositiveInfinity);
                var max = new Vector2(float.NegativeInfinity);
                foreach (var part in group)
                    foreach (uint index in part.Mesh.Indices)
                    {
                        var uv = channel == 0 ? part.Mesh.Vertices[index].UV : part.Mesh.Uv1![index];
                        min = Vector2.Min(min, uv);
                        max = Vector2.Max(max, uv);
                    }
                var rect = new Vector4(min.X, min.Y, max.X, max.Y);
                for (int i = 0; i < 4; i++) Near(sets[channel][i].GetSingle(), rect[i], $"{name} UV{channel}");
            }
        }
    }

    private static void CheckMaterials(ModelScene model, JsonElement materials)
    {
        var groups = model.Primitives.GroupBy(p => p.MaterialIndex).ToArray();
        Assert.Equal(materials.EnumerateObject().Count(), groups.Length);
        string[] channels = ["baseColor", "normal", "metallicRoughness", "occlusion", "emissive"];
        foreach (var group in groups)
        {
            var first = group.First();
            string name = first.MaterialName;
            var expected = materials.GetProperty(name);
            var factors = first.Mesh.Material!.Value;
            var maps = first.Mesh.Maps!;
            foreach (var part in group)
            {
                Assert.Equal(name, part.MaterialName);
                Assert.Equal(factors, part.Mesh.Material!.Value);
                Assert.Equal(maps, part.Mesh.Maps);
            }
            for (int i = 0; i < 4; i++)
                Near(expected.GetProperty("baseColor")[i].GetSingle(), factors.BaseColor[i], name);
            Near(expected.GetProperty("metallic").GetSingle(), factors.Metallic, name);
            Near(expected.GetProperty("roughness").GetSingle(), factors.Roughness, name);
            Assert.Equal(expected.GetProperty("alphaMode").GetString(), maps.Alpha.ToString().ToUpperInvariant());
            Assert.Equal(expected.GetProperty("doubleSided").GetBoolean(), maps.DoubleSided);
            var textures = expected.GetProperty("maps");
            for (int i = 0; i < channels.Length; i++)
            {
                if (!textures.TryGetProperty(channels[i], out var texture))
                {
                    Assert.Null(maps[i]);
                    continue;
                }
                var map = Assert.IsType<TextureMap>(maps[i]);
                Assert.Equal(texture.GetProperty("uv").GetInt32(), map.TexCoord);
                Assert.Equal(texture.GetProperty("wrap").GetInt32(), map.WrapS);
                Assert.Equal(map.WrapS, map.WrapT);
                // Blender exposes linear sampling but the GLB also specifies trilinear minification.
                Assert.Equal((9987, 9729), (map.MinFilter, map.MagFilter));
                Assert.Equal((256, 256), (map.Image.Width, map.Image.Height));
                Assert.Equal(texture.GetProperty("sha256").GetString(),
                    Convert.ToHexStringLower(SHA256.HashData(map.Image.Pixels)));
            }
        }
    }

    private static void Bounds(JsonElement expected, IEnumerable<Batch> draws)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var batch in draws)
        {
            var model = Assert.Single(batch.Instances).Model;
            foreach (uint index in batch.Mesh.Indices)
            {
                var p = Vector3.Transform(batch.Mesh.Vertices[index].Position, model);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        }
        Assert.InRange(Vector3.Distance(Vector(expected[0]), min), 0, 1e-5f);
        Assert.InRange(Vector3.Distance(Vector(expected[1]), max), 0, 1e-5f);
    }

    private static Vector3 Vector(JsonElement v) => new(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
    private static void Near(float expected, float actual, string label) =>
        Assert.True(MathF.Abs(expected - actual) <= 1e-5f, $"{label} expected {expected}, got {actual}.");
}
