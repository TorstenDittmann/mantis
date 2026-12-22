using System.Numerics;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public sealed class ModelSceneTests
{
    // Parent indices deliberately follow children. One embedded image uses two different samplers.
    private const string Document = """
        {
          "asset":{"version":"2.0"},"scene":1,"scenes":[{"nodes":[4]},{"name":"Yard","nodes":[3]}],
          "nodes":[{"name":"Door","mesh":0,"translation":[1,0,0]},
                   {"name":"Mirror","mesh":0,"scale":[-1,1,1]},
                   {"name":"Pivot","children":[0],"translation":[0,1,0]},
                   {"name":"Root","children":[2,1],"translation":[3,0,0]},
                   {"name":"Other","mesh":0}],
          "meshes":[{"name":"Timber","primitives":[
            {"attributes":{"POSITION":0,"TEXCOORD_0":1,"TEXCOORD_1":2,"COLOR_0":3},"indices":4,"material":0},
            {"attributes":{"POSITION":0,"TEXCOORD_0":1},"material":1},
            {"attributes":{"POSITION":0}}]}],
          "materials":[
            {"name":"Paint","alphaMode":"MASK","alphaCutoff":0.4,"doubleSided":true,
             "pbrMetallicRoughness":{"baseColorFactor":[0.5,0.25,1,0.75],"metallicFactor":0.2,"roughnessFactor":0.7,
                "baseColorTexture":{"index":0},"metallicRoughnessTexture":{"index":1,"texCoord":1}},
             "normalTexture":{"index":1,"scale":0.3},"occlusionTexture":{"index":0,"strength":0.6},
             "emissiveTexture":{"index":0,"texCoord":1},"emissiveFactor":[0,0.1,0.2]},
            {"name":"Glass","alphaMode":"BLEND"}],
          "images":[{"bufferView":2,"mimeType":"image/png"}],
          "textures":[{"source":0},{"source":0,"sampler":0}],
          "samplers":[{"minFilter":9984,"magFilter":9728,"wrapS":33648,"wrapT":33071}],
          "buffers":[{"byteLength":172}],
          "bufferViews":[{"buffer":0,"byteLength":84,"byteStride":28},
            {"buffer":0,"byteOffset":84,"byteLength":3},{"buffer":0,"byteOffset":88,"byteLength":84}],
          "accessors":[
            {"bufferView":0,"count":3,"componentType":5126,"type":"VEC3"},
            {"bufferView":0,"byteOffset":12,"count":3,"componentType":5126,"type":"VEC2"},
            {"bufferView":0,"byteOffset":20,"count":3,"componentType":5123,"type":"VEC2","normalized":true},
            {"bufferView":0,"byteOffset":24,"count":3,"componentType":5121,"type":"VEC4","normalized":true},
            {"bufferView":1,"count":3,"componentType":5121,"type":"SCALAR"}]
        }
        """;

    private static MemoryStream Glb(string document)
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        byte[] json = Encoding.UTF8.GetBytes(document.PadRight((document.Length + 3) / 4 * 4));
        writer.Write(0x46546c67);
        writer.Write(2);
        writer.Write(28 + json.Length + 172);
        writer.Write(json.Length);
        writer.Write(0x4e4f534a);
        writer.Write(json);
        writer.Write(172);
        writer.Write(0x004e4942);
        foreach (var p in new[] { Vector3.Zero, Vector3.UnitX, Vector3.UnitY })
        {
            writer.Write(p.X);
            writer.Write(p.Y);
            writer.Write(p.Z);
            writer.Write(.125f);
            writer.Write(.75f);
            writer.Write(0x4000ffffu);
            writer.Write(0x80ff0040u);
        }
        writer.Write(0x00020100u);
        writer.Write(Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC"));
        stream.Position = 0;
        return stream;
    }

    private static ModelScene Read(string json = Document)
    {
        using var stream = Glb(json);
        var scene = Assets.ReadScene(stream);
        Assert.True(stream.CanRead);
        return scene;
    }

    [Fact]
    public void DefaultSceneRetainsSourceIndicesAndSharesUnmirroredGeometry()
    {
        var model = Read();
        Assert.Equal("Yard", model.Name);
        Assert.Empty(model.Diagnostics);
        Assert.Equal(5, model.Nodes.Count);
        Assert.Equal(2, model.FindNode("Pivot"));
        Assert.Equal(2, model.Nodes[0].Parent);
        Assert.Equal(-1, model.Nodes[3].Parent);
        Assert.Equal(new[] { 2, 1 }, model.Nodes[3].Children);
        Assert.Equal(Vector3.UnitX, model.Nodes[0].Local.Translation);
        Assert.Equal(new Vector3(4, 1, 0), model.Nodes[0].World.Translation);
        Assert.False(model.Nodes[4].Active);
        Assert.Throws<KeyNotFoundException>(() => model.FindNode("Other"));
        Assert.Equal(new[] { 0, 0, 0, 1, 1, 1 }, model.Primitives.Select(p => p.NodeIndex));
        Assert.True(model.Nodes[1].World.GetDeterminant() < 0);
        Assert.Same(model.Primitives[0].Mesh, model.Primitives[3].Mesh);
        Assert.Equal(new uint[] { 0, 1, 2 }, model.Primitives[3].Mesh.Indices);
        Assert.Equal(Vector3.UnitX, model.Primitives[3].Mesh.Vertices[1].Position);
        Assert.All(model.Primitives, p =>
        {
            Assert.Equal("Timber", p.MeshName);
            Assert.NotNull(p.Mesh.Maps);
            Assert.Null(p.Mesh.Material!.Value.Region);
            Assert.Equal(p.Mesh.Vertices.Length, p.Mesh.Uv1!.Length);
            Assert.All(p.Mesh.Vertices, v => Assert.Equal(Vector3.UnitZ, v.Normal));
        });
    }

    [Fact]
    public void MaterialsAndVertexColorsStayLinearWithDistinctUvsAndIndependentSamplers()
    {
        var scene = Read();
        var paint = scene.Primitives[0];
        Assert.Equal("Paint", paint.MaterialName);
        Assert.Equal(0, paint.MaterialIndex);
        var mesh = paint.Mesh;
        Assert.Equal(new PbrMaterial(new(.5f, .25f, 1, .75f), .2f, .7f, new(0, .1f, .2f), .3f, .6f),
            mesh.Material!.Value);
        var vertex = mesh.Vertices[0];
        Assert.Equal(new Vector4(64 / 255f, 0, 1, 128 / 255f), vertex.Color);
        Assert.Equal(new Vector2(.125f, .75f), vertex.UV);
        Assert.Equal(new Vector2(1, 16384 / 65535f), mesh.Uv1![0]);
        var maps = mesh.Maps!;
        Assert.Equal(AlphaMode.Mask, maps.Alpha);
        Assert.Equal(.4f, maps.Cutoff);
        Assert.True(maps.DoubleSided);
        var image = maps.BaseColor!.Image;
        Assert.Equal((2, 1), (image.Width, image.Height));
        Assert.Equal(new TextureMap(image), maps.BaseColor);
        Assert.Equal(new TextureMap(image, 0, 33648, 33071, 9984, 9728), maps.Normal);
        Assert.Equal(new TextureMap(image, 1, 33648, 33071, 9984, 9728), maps.MetallicRoughness);
        Assert.Equal(new TextureMap(image), maps.Occlusion);
        Assert.Equal(new TextureMap(image, 1), maps.Emissive);
        var fallback = scene.Primitives[2];
        Assert.Equal(-1, fallback.MaterialIndex);
        Assert.Equal(new PbrMaterial(Vector4.One, 1, 1), fallback.Mesh.Material!.Value);
        Assert.Equal(new SurfaceMaps(), fallback.Mesh.Maps);
        Assert.All(fallback.Mesh.Uv1!, v => Assert.Equal(Vector2.Zero, v));

        var bytes = Read(Document.Replace("\"componentType\":5123", "\"componentType\":5121"));
        Assert.Equal(Vector2.One, bytes.Primitives[0].Mesh.Uv1![0]);
    }

    [Fact]
    public void PivotOverrideMovesDescendantsAndDoesNotInvalidateRestBatches()
    {
        var model = Read();
        var scene = new Scene { Lighting = new Lighting() };
        model.AppendTo(scene);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
        var original = scene.Batches.ToArray();
        Assert.Equal(RenderPass.Both, original[0].Passes);
        Assert.Equal(RenderPass.Transparent, original[1].Passes);
        Assert.Equal(RenderPass.Both, original[2].Passes);
        int pivot = model.FindNode("Pivot");
        var pose = new Dictionary<int, Matrix4x4>
        {
            [pivot] = Matrix4x4.CreateRotationY(MathF.PI / 2) * model.Nodes[pivot].Local
        };
        var opened = model.Instantiate(localOverrides: pose);
        Assert.Same(original[0].Mesh, opened[0].Mesh);
        Assert.NotSame(original[0].Instances, opened[0].Instances);
        Assert.Same(original[3].Instances, opened[3].Instances);
        var translated = model.Instantiate(Matrix4x4.CreateTranslation(10, 0, 0), pose);
        for (int i = 0; i < 3; i++)
        {
            Assert.InRange(Vector3.Distance(new(3, 1, -1), opened[i].Instances[0].Model.Translation), 0, 1e-5f);
            Assert.InRange(Vector3.Distance(new(13, 1, -1), translated[i].Instances[0].Model.Translation), 0, 1e-5f);
        }
        Assert.Equal(new Vector3(13, 0, 0), translated[3].Instances[0].Model.Translation);
        scene.Batches.Clear();
        model.AppendTo(scene);
        Assert.Equal(original, scene.Batches.ToArray());
        pose[4] = Matrix4x4.Identity;
        Assert.Throws<ArgumentException>(() => model.Instantiate(localOverrides: pose));
        Assert.Throws<ArgumentException>(() => model.Instantiate(new Matrix4x4()));
    }

    [Fact]
    public void RepeatedRestSubmissionReusesAllDrawStorage()
    {
        var model = Read();
        var scene = new Scene();
        model.AppendTo(scene);
        var first = scene.Batches.ToArray();
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 128; i++)
        {
            scene.Batches.Clear();
            model.AppendTo(scene);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, allocated);
        Assert.Equal(first, scene.Batches.ToArray());
    }

    [Fact]
    public void OptionalExtensionsGiveOneDiagnosticAndRepeatedNamesRequireAnIndex()
    {
        var model = Read(Document.Replace("\"scene\":1", """
            "scene":1,"extensionsUsed":["KHR_texture_transform"]
            """).Replace("\"baseColorTexture\":{\"index\":0}", """
            "baseColorTexture":{"index":0,"extensions":{"KHR_texture_transform":{"scale":[2,2]}}}
            """).Replace("\"Mirror\"", "\"Door\""));
        Assert.Contains("KHR_texture_transform", Assert.Single(model.Diagnostics));
        Assert.Throws<ArgumentException>(() => model.FindNode("Door"));
    }

    [Fact]
    public void ManifestSharesTheSceneBudgetAndDecodesAnAliasedFileOnlyOnce()
    {
        // Unreferenced nodes are retained, so even a very small GLB can consume the node budget.
        string expanded = Document.Replace("{\"name\":\"Other\",\"mesh\":0}",
            "{\"name\":\"Other\",\"mesh\":0}" + string.Concat(Enumerable.Repeat(",{}", 32764)));
        using var aliases = new MemoryStream("""{"scenes":{"first":"a.glb","other":"a.glb"}}"""u8.ToArray());
        int opened = 0;
        var assets = Assets.Load(aliases, _ => { opened++; return Glb(expanded); });
        Assert.Equal(1, opened);
        Assert.Same(assets.Scene("first"), assets.Scene("other"));
        using var distinct = new MemoryStream("""{"scenes":{"first":"a.glb","other":"b.glb"}}"""u8.ToArray());
        var error = Assert.Throws<InvalidDataException>(() => Assets.Load(distinct, _ => Glb(expanded)));
        Assert.Contains("65536 glTF scene nodes", error.Message);
        Assert.Contains("b.glb", error.Message);
    }

    [Fact]
    public void FlatShadingChargesEveryDecodedPositionIncludingUnreferencedOnes()
    {
        const int positions = 100001, size = positions * 12 + 4;
        var doc = System.Text.Json.JsonSerializer.Serialize(new
        {
            asset = new { version = "2.0" }, scenes = new[] { new { nodes = new[] { 0 } } },
            nodes = new[] { new { mesh = 0 } },
            meshes = new[] { new { primitives = Enumerable.Repeat(new { attributes = new { POSITION = 0 }, indices = 1 }, 10) } },
            buffers = new[] { new { byteLength = size } },
            bufferViews = new[] { new { buffer = 0, byteLength = size } },
            accessors = new object[]
            {
                new { bufferView = 0, componentType = 5126, count = positions, type = "VEC3" },
                new { bufferView = 0, byteOffset = size - 4, componentType = 5121, count = 3, type = "SCALAR" }
            }
        });
        using var glb = Glb(doc);
        int binary = (int)glb.Length - 172;
        glb.SetLength(binary + size);
        using var writer = new BinaryWriter(glb, Encoding.UTF8, leaveOpen: true);
        glb.Position = 8;
        writer.Write((int)glb.Length);
        glb.Position = binary - 8;
        writer.Write(size);
        glb.Position = binary;
        writer.Write(new byte[size]);
        glb.Position = binary + size - 4;
        writer.Write(0x00020100);
        glb.Position = 0;
        var error = Assert.Throws<InvalidDataException>(() => Assets.ReadScene(glb));
        Assert.Contains("triangle count", error.Message);
    }

    [Fact]
    public void SignedNormalScaleIsLegalOnGltfTextures()
    {
        var model = Read(Document.Replace("\"scale\":0.3", "\"scale\":-0.6"));
        Assert.Equal(-.6f, model.Primitives[0].Mesh.Material!.Value.NormalScale);
        var scene = new Scene { Lighting = new Lighting() };
        model.AppendTo(scene);
        RenderGraph.ForScene(scene);
    }

    [Fact]
    public void MissingNormalsAreFlatEvenWhenTwoFacesShareIndices()
    {
        // Two opposite windings reuse all three positions and UV pairs.
        using var source = Glb(Document.Replace("\"byteLength\":172", "\"byteLength\":176")
            .Replace("\"byteOffset\":88", "\"byteOffset\":92").Replace("\"byteLength\":3}", "\"byteLength\":6}")
            .Replace("\"bufferView\":1,\"count\":3", "\"bufferView\":1,\"count\":6"));
        byte[] bytes = source.ToArray();
        int binary = bytes.Length - 172;
        using var expanded = new MemoryStream();
        using var writer = new BinaryWriter(expanded, Encoding.UTF8, leaveOpen: true);
        writer.Write(bytes, 0, binary + 84);
        writer.Write(new byte[] { 0, 1, 2, 0, 2, 1, 0, 0 });
        writer.Write(bytes, binary + 88, 84);
        expanded.Position = 8;
        writer.Write((int)expanded.Length);
        expanded.Position = binary - 8;
        writer.Write(176);
        expanded.Position = 0;
        var mesh = Assets.ReadScene(expanded).Primitives[0].Mesh;
        Assert.Equal(6, mesh.Vertices.Length);
        Assert.All(mesh.Vertices.Take(3), v => Assert.Equal(Vector3.UnitZ, v.Normal));
        Assert.All(mesh.Vertices.Skip(3), v => Assert.Equal(-Vector3.UnitZ, v.Normal));
        Assert.Equal(mesh.Vertices[2].UV, mesh.Vertices[4].UV);
        Assert.Equal(mesh.Uv1![2], mesh.Uv1[4]);
        Assert.Equal(mesh.Vertices[2].Color, mesh.Vertices[4].Color);
    }

    [Theory]
    [InlineData("\"version\":\"2.0\"", "\"version\":\"2.0\",\"minVersion\":\"2.2\"", "minVersion")]
    [InlineData("\"scene\":1", "\"scene\":1,\"extensionsRequired\":[\"KHR_draco_mesh_compression\"]", "KHR_draco")]
    [InlineData("\"source\":0", "\"source\":9", "source")]
    [InlineData("\"image/png\"", "\"image/webp\"", "image/webp")]
    [InlineData("\"bufferView\":2", "\"uri\":\"external.png\"", "embedded")]
    [InlineData("\"byteOffset\":88", "\"byteOffset\":2147483647", "image")]
    [InlineData("\"magFilter\":9728", "\"magFilter\":9987", "sampler")]
    [InlineData("\"wrapS\":33648", "\"wrapS\":0", "sampler")]
    [InlineData("\"texCoord\":1", "\"texCoord\":2", "texCoord")]
    [InlineData("\"TEXCOORD_1\":2,", "", "TEXCOORD_1")]
    [InlineData("\"normalized\":true", "\"normalized\":false", "TEXCOORD_1")]
    [InlineData("\"metallicFactor\":0.2", "\"metallicFactor\":-1", "metallicFactor")]
    [InlineData("\"MASK\"", "\"COVERAGE\"", "alphaMode")]
    [InlineData("\"material\":0", "\"material\":99", "material")]
    [InlineData("\"children\":[0]", "\"children\":[3]", "cycle")]
    [InlineData("\"children\":[0]", "\"children\":[1]", "repeated")]
    [InlineData("\"scale\":[-1,1,1]", "\"scale\":[0,1,1]", "singular")]
    public void UnsupportedOrMalformedDataIdentifiesTheProblem(string text, string replacement, string message)
    {
        var error = Assert.Throws<InvalidDataException>(() => Read(Document.Replace(text, replacement)));
        Assert.Contains(message, error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
