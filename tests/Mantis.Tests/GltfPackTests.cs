using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class GltfPackTests
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC";
    private const string Gray = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAAAAADRSSBWAAAABUlEQVR4nGNgEEBjomEAAAAGSURBVAYAABYAFOTe8WIAAAAASUVORK5CYII=";

    private static (JsonElement Root, byte[] Data) Unpack(byte[] glb)
    {
        int Int32(int offset) => BinaryPrimitives.ReadInt32LittleEndian(glb.AsSpan(offset));
        Assert.Equal(0x46546c67, Int32(0));
        Assert.Equal(2, Int32(4));
        Assert.Equal(glb.Length, Int32(8));
        int n = Int32(12);
        Assert.Equal(0, n % 4);
        Assert.Equal(0x4e4f534a, Int32(16));
        using var doc = JsonDocument.Parse(glb.AsMemory(20, n));
        byte[] data = glb[(28 + n)..];
        Assert.Equal(data.Length, Int32(20 + n));
        Assert.Equal(0x004e4942, Int32(24 + n));
        Assert.Equal(0, data.Length % 4);
        var buffer = Assert.Single(doc.RootElement.GetProperty("buffers").EnumerateArray());
        Assert.Equal(data.Length, buffer.GetProperty("byteLength").GetInt32());
        Assert.False(buffer.TryGetProperty("uri", out _));
        return (doc.RootElement.Clone(), data);
    }

    [Fact]
    public void MultipleBuffersUseRelativeDependenciesAndPreserveSceneAndTextureSemantics()
    {
        string json = $$$$"""
            {
              "asset":{"version":"2.0"},"extensionsUsed":["KHR_materials_unlit"],
              "buffers":[{"uri":"Parts/mesh%20A.bin","byteLength":64},{"uri":"data:application/gltf-buffer;base64,AAEC","byteLength":3}],
              "bufferViews":[{"buffer":1,"byteLength":3},{"buffer":0,"byteOffset":4,"byteLength":60,"byteStride":20}],
              "accessors":[{"bufferView":1,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[1,1,0]},
                           {"bufferView":1,"byteOffset":12,"componentType":5126,"count":3,"type":"VEC2"},
                           {"bufferView":0,"componentType":5121,"count":3,"type":"SCALAR"}],
              "images":[{"uri":"Maps/panel.png","name":"panel"},{"uri":"data:image/png;base64,{{{{Png}}}}"},{"uri":"Maps/panel.png","name":"alias"}],
              "textures":[{"source":0,"sampler":0}],"samplers":[{"wrapS":33071}],
              "materials":[{"normalTexture":{"index":0,"texCoord":1},"extensions":{"KHR_materials_unlit":{}}}],
              "scenes":[{"nodes":[0]}],"nodes":[{"children":[1]},{"mesh":0}],
              "meshes":[{"primitives":[{"attributes":{"POSITION":0,"TEXCOORD_0":1,"TEXCOORD_1":1},"indices":2,"material":0}]}]
            }
            """;
        var reads = new List<string>();
        byte[] mesh = new byte[64];
        mesh[0] = 99;
        BinaryPrimitives.WriteSingleLittleEndian(mesh.AsSpan(24), 1);
        BinaryPrimitives.WriteSingleLittleEndian(mesh.AsSpan(48), 1);
        byte[] Read(string path)
        {
            reads.Add(path);
            return path switch
            {
                "Models/door.gltf" => Encoding.UTF8.GetBytes(json),
                "Models/Parts/mesh A.bin" => mesh,
                "Models/Maps/panel.png" => Convert.FromBase64String(Png),
                _ => throw new InvalidOperationException(path)
            };
        }
        byte[] packed = GltfPack.Pack("Models/door.gltf", Read, (_, _) => throw new Exception("Unexpected conversion"));
        Assert.Equal(["Models/door.gltf", "Models/Parts/mesh A.bin", "Models/Maps/panel.png"], reads);
        var (root, data) = Unpack(packed);
        using var original = JsonDocument.Parse(json);
        foreach (string field in new[] { "textures", "samplers", "materials", "scenes", "nodes", "meshes", "extensionsUsed" })
            Assert.True(JsonElement.DeepEquals(original.RootElement.GetProperty(field), root.GetProperty(field)));
        Assert.Equal(new byte[] { 0, 1, 2, 0 }, data[..4]);
        Assert.Equal(mesh[4..], data[4..64]);
        var views = root.GetProperty("bufferViews");
        Assert.Equal(20, views[1].GetProperty("byteStride").GetInt32());
        foreach (var view in views.EnumerateArray())
        {
            Assert.Equal(0, view.GetProperty("buffer").GetInt32());
            Assert.Equal(0, view.GetProperty("byteOffset").GetInt32() % 4);
        }
        var images = root.GetProperty("images");
        Assert.Equal("panel", images[0].GetProperty("name").GetString());
        Assert.Equal("alias", images[2].GetProperty("name").GetString());
        foreach (var image in images.EnumerateArray())
        {
            Assert.False(image.TryGetProperty("uri", out _));
            Assert.Equal("image/png", image.GetProperty("mimeType").GetString());
            var view = views[image.GetProperty("bufferView").GetInt32()];
            int offset = view.GetProperty("byteOffset").GetInt32();
            Assert.Equal(Png, Convert.ToBase64String(data, offset, view.GetProperty("byteLength").GetInt32()));
        }
        Assert.Equal(packed, GltfPack.Pack("self.glb", name => name == "self.glb" ? packed : throw new Exception(name)));
    }

    [Fact]
    public void ConvertsAnEmbeddedJpegInPlaceAlongsideAnExternalBufferAndStripsPadding()
    {
        const string json = """
            {"asset":{"version":"2.0"},"buffers":[{"byteLength":3},{"byteLength":1,"uri":"index.bin"}],
             "bufferViews":[{"buffer":0,"byteLength":3},{"buffer":1,"byteLength":1}],
             "images":[{"bufferView":0,"mimeType":"image/jpeg","name":"paint"}]}
            """;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        int aligned = (json.Length + 3) & ~3;
        writer.Write(0x46546c67);
        writer.Write(2);
        writer.Write(28 + aligned + 4);
        writer.Write(aligned);
        writer.Write(0x4e4f534a);
        writer.Write(Encoding.UTF8.GetBytes(json.PadRight(aligned)));
        writer.Write(4);
        writer.Write(0x004e4942);
        writer.Write(new byte[] { 255, 216, 255, 0 }); // Signature only. The injected decoder is a test double.
        byte[] Read(string file) => file == "index.bin" ? [42] : stream.ToArray();
        Assert.Throws<InvalidDataException>(() => GltfPack.Pack("door.glb", Read));
        var packed = GltfPack.Pack("door.glb", Read, (bytes, mime) =>
        {
            Assert.Equal("image/jpeg", mime);
            Assert.Equal(new byte[] { 255, 216, 255 }, bytes);
            return Convert.FromBase64String(Png);
        });
        var (root, data) = Unpack(packed);
        Assert.Equal("image/png", root.GetProperty("images")[0].GetProperty("mimeType").GetString());
        int length = root.GetProperty("bufferViews")[0].GetProperty("byteLength").GetInt32();
        Assert.Equal(Png, Convert.ToBase64String(data, 0, length));
        Assert.Equal(42, data[root.GetProperty("bufferViews")[1].GetProperty("byteOffset").GetInt32()]);
        byte[] malformed = stream.ToArray();
        malformed[8] ^= 1;
        Assert.Throws<InvalidDataException>(() => GltfPack.Pack("bad.glb", _ => malformed));
    }

    [Fact]
    public void NonBaselinePngRequiresAValidatedConverterResult()
    {
        byte[] source = Encoding.UTF8.GetBytes($$$$"""
            {"asset":{"version":"2.0"},"images":[{"uri":"data:image/png;base64,{{{{Gray}}}}"}]}
            """);
        Assert.Throws<InvalidDataException>(() => GltfPack.Pack("x.gltf", _ => source));
        Assert.Throws<InvalidDataException>(() => GltfPack.Pack("x.gltf", _ => source, (bytes, _) => bytes));
        var output = GltfPack.Pack("x.gltf", _ => source, (bytes, mime) =>
        {
            Assert.Equal("image/png", mime);
            Assert.Equal(Gray, Convert.ToBase64String(bytes));
            return Convert.FromBase64String(Png);
        });
        var (root, data) = Unpack(output);
        Assert.Equal(Png, Convert.ToBase64String(data, 0, root.GetProperty("bufferViews")[0].GetProperty("byteLength").GetInt32()));
    }

    [Fact]
    public void CheckEveryPngVariantBeforeInvokingAConverter()
    {
        foreach (var source in new[] { Png, Gray })
        {
            byte[] input = Convert.FromBase64String(source);
            Assert.Equal(source == Gray, GltfPack.NeedsConversion(input));
            foreach (var chunk in new[] { "acTL", "fcTL", "fdAT" })
            {
                byte[] animation = (byte[])input.Clone();
                Encoding.ASCII.GetBytes(chunk).CopyTo(animation, 37);
                var error = Assert.Throws<InvalidDataException>(() => GltfPack.NeedsConversion(animation));
                Assert.Contains("Animated", error.Message);
            }
            BinaryPrimitives.WriteInt32BigEndian(input.AsSpan(16), 4097);
            Assert.Throws<InvalidDataException>(() => GltfPack.NeedsConversion(input));
        }
    }

    [Theory]
    [InlineData("https://example.invalid/file")]
    [InlineData("/absolute.bin")]
    [InlineData("C:/drive.bin")]
    [InlineData("NUL.bin")]
    [InlineData("COM2.bin")]
    [InlineData("../asset.bin")]
    [InlineData("folder/%2e%2e/asset.bin")]
    [InlineData("folder/a%2fb.bin")]
    [InlineData("%252e%252e/asset.bin")]
    [InlineData(@"sub\asset.bin")]
    [InlineData("folder//a.bin")]
    [InlineData("a.bin#fragment")]
    [InlineData("a.bin?query")]
    [InlineData("data:text/plain;base64,AQ==")]
    public void UnsafeDependenciesNeverReachTheProjectReader(string uri)
    {
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(new
        {
            asset = new { version = "2.0" }, buffers = new[] { new { byteLength = 1, uri } }
        });
        var error = Assert.Throws<InvalidDataException>(() => GltfPack.Pack("Models/test.gltf", name =>
        {
            Assert.Equal("Models/test.gltf", name);
            return json;
        }));
        Assert.Contains("Models/test.gltf", error.Message);
    }

    [Theory]
    [InlineData("""{"asset":{"version":"1.0"}}""")]
    [InlineData("""{"asset":{"version":"2.0","version":"2.0"}}""")]
    [InlineData("""{"asset":{"version":"2.0"},"buffers":[{"byteLength":4,"uri":"data:application/octet-stream;base64,AQ=="}]}""")]
    [InlineData("""{"asset":{"version":"2.0"},"buffers":[{"byteLength":1,"uri":"data:application/octet-stream;base64,AQ=="}],"bufferViews":[{"buffer":0,"byteLength":2}]}""")]
    [InlineData("""{"asset":{"version":"2.0"},"images":[{"uri":"tex.png","bufferView":0,"mimeType":"image/png"}]}""")]
    [InlineData("""{"asset":{"version":"2.0"},"images":[{"uri":"data:image/jpeg;base64,AAAA"}]}""")]
    public void InvalidContainersAndResourcesAreRejected(string json) =>
        Assert.Throws<InvalidDataException>(() => GltfPack.Pack("x.gltf", _ => Encoding.UTF8.GetBytes(json)));

    [Theory]
    [InlineData(""" "extensionsRequired":["KHR_materials_unlit"]""", "Unsupported required glTF extension")]
    [InlineData(""" "extensions":{"test":{"nested":{"uri":"x.bin"}}}""", "extension resource")]
    [InlineData(""" "nodes":[{"extensions":{"test":{"bufferView":0}}}]""", "extension resource")]
    [InlineData(""" "textures":[{"extensions":{"EXT_texture_webp":{"source":0}}}]""", "extension resource")]
    public void ExtensionsCannotIntroduceAdditionalResources(string field, string detail)
    {
        string json = """
            {"asset":{"version":"2.0"},"buffers":[{"byteLength":1,"uri":"data:application/octet-stream;base64,AQ=="}],
             "bufferViews":[{"buffer":0,"byteLength":1}],
            """ + field + "}";
        var error = Assert.Throws<InvalidDataException>(() => GltfPack.Pack("x.gltf", _ => Encoding.UTF8.GetBytes(json)));
        Assert.Contains(detail, error.Message);
    }
}
