using System.Numerics;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class AssetGlbTests
{
    private const string Document = """
        {
          "asset":{"version":"2.0"},"scene":1,"scenes":[{},{"nodes":[0]}],
          "nodes":[{"translation":[1,2,3],"children":[1,2]},
              {"scale":[2,1,1],"mesh":0},{"matrix":[-1,0,0,0,0,1,0,0,0,0,1,0,4,0,0,1],"mesh":0}],
          "meshes":[{"primitives":[{"attributes":{"POSITION":0,"COLOR_0":1,"NORMAL":2,"TEXCOORD_0":3},"indices":4,"material":0}]}],
          "materials":[{"pbrMetallicRoughness":{"baseColorFactor":[0.5,1,1,0.5]}}],
          "buffers":[{"byteLength":114}],
          "bufferViews":[{"buffer":0,"byteLength":108,"byteStride":36},{"buffer":0,"byteOffset":108,"byteLength":6}],
          "accessors":[
            {"bufferView":0,"count":3,"componentType":5126,"type":"VEC3"},
            {"bufferView":0,"byteOffset":12,"count":3,"componentType":5121,"type":"VEC4","normalized":true},
            {"bufferView":0,"byteOffset":16,"count":3,"componentType":5126,"type":"VEC3"},
            {"bufferView":0,"byteOffset":28,"count":3,"componentType":5126,"type":"VEC2"},
            {"bufferView":1,"count":3,"componentType":5123,"type":"SCALAR"}]
        }
        """;

    [Fact]
    public void DefaultSceneFlattensInstancesWithNormalsColorsAndCorrectMirroredWinding()
    {
        var mesh = Load(Document);
        Assert.Equal(new uint[] { 0, 1, 2, 3, 5, 4 }, mesh.Indices);
        Assert.Equal(new Vector3(3, 2, 3), mesh.Vertices[1].Position);
        Assert.Equal(new Vector3(4, 2, 3), mesh.Vertices[4].Position);
        var v = mesh.Vertices[0];
        Assert.Equal(new Vector2(.125f, .75f), v.UV);
        Assert.Equal(.73536f, v.Color.X, 5);
        Assert.Equal(.53807f, v.Color.Y, 5);
        Assert.Equal(.5f, v.Color.W);
        Assert.Equal(Vector3.Normalize(new Vector3(.5f, 1, 0)), v.Normal);
    }

    [Fact]
    public void LinearVertexColorsRecoverTheFlattenedTintForPbr()
    {
        var imported = Geometry.FlatShaded(Load(Document));
        var original = imported.Vertices[0];
        var matte = new PbrMaterial(Vector4.One, 0, .95f);
        var linear = imported.WithLinearVertexColors(matte);
        Assert.NotSame(imported.Vertices, linear.Vertices);
        Assert.Same(imported.Indices, linear.Indices);
        Assert.Equal("stool", linear.Source!.Asset);
        Assert.Equal(matte, linear.Material);
        Assert.Null(imported.Material);
        Assert.Equal(original, imported.Vertices[0]);
        foreach (var (before, after) in imported.Vertices.Zip(linear.Vertices))
        {
            Assert.Equal(before with { Color = after.Color }, after);
            Assert.Equal(.5f, after.Color.X, 6);
            Assert.Equal(64 / 255f, after.Color.Y, 6);
            Assert.Equal(0, after.Color.Z);
            Assert.Equal(.5f, after.Color.W);
        }
    }

    [Fact]
    public void MissingNormalsUseTheTransformedFaces()
    {
        var mesh = Load(Document.Replace("\"NORMAL\":2,", ""));
        Assert.All(mesh.Vertices, v => Assert.Equal(Vector3.UnitZ, v.Normal));
    }

    [Fact]
    public void MissingNormalsSplitSharedCornersEvenOnMirroredNodes()
    {
        // Use the six index bytes for two triangles facing opposite ways. Averaging their normals gives zero.
        string json = Document.Replace("\"NORMAL\":2,", "")
            .Replace("\"count\":3,\"componentType\":5123", "\"count\":6,\"componentType\":5121");
        var mesh = Load(json, twoSided: true);
        Assert.Equal(12, mesh.VertexCount);
        for (int i = 0; i < 12; i++)
        {
            var v = mesh.Vertices[mesh.Indices[i]];
            Assert.Equal(i % 6 < 3 ? Vector3.UnitZ : -Vector3.UnitZ, v.Normal);
            Assert.Equal(new Vector2(.125f, .75f), v.UV);
            Assert.Equal(.5f, v.Color.W);
        }
    }

    [Theory]
    [InlineData("\"scene\":1", "\"skins\":[{}]")]
    [InlineData("\"scene\":1", "\"textures\":[{}]")]
    [InlineData("\"scene\":1", "\"extensionsRequired\":[\"KHR_draco_mesh_compression\"]")]
    [InlineData("\"byteLength\":114", "\"byteLength\":114,\"uri\":\"remote.bin\"")]
    [InlineData("\"children\":[1,2]", "\"children\":[0]")]
    [InlineData("\"byteOffset\":108", "\"byteOffset\":2147483647")]
    [InlineData("\"byteStride\":36", "\"byteStride\":8")]
    [InlineData("\"count\":3", "\"count\":2147483647")]
    public void UnsupportedOrMalformedGeometryNamesItsResource(string key, string replacement)
    {
        var error = Assert.Throws<InvalidDataException>(() => Load(Document.Replace(key, replacement)));
        Assert.Contains("Assets/stool.glb", error.Message);
    }

    [Fact]
    public void RejectsIndexBeyondVertexCount() =>
        Assert.Throws<InvalidDataException>(() => Load(Document, 3));

    private static Mesh Load(string json, ushort last = 2, bool twoSided = false)
    {
        var glb = new MemoryStream();
        using var writer = new BinaryWriter(glb, Encoding.UTF8, leaveOpen: true);
        byte[] bytes = Encoding.UTF8.GetBytes(json.PadRight((json.Length + 3) / 4 * 4));
        writer.Write(0x46546c67);
        writer.Write(2);
        writer.Write(28 + bytes.Length + 116);
        writer.Write(bytes.Length);
        writer.Write(0x4e4f534a);
        writer.Write(bytes);
        writer.Write(116);
        writer.Write(0x004e4942);
        foreach (var v in new[] { Vector3.Zero, Vector3.UnitX, Vector3.UnitY })
        {
            writer.Write(v.X);
            writer.Write(v.Y);
            writer.Write(v.Z);
            writer.Write(0xff0040ffu);
            foreach (float value in new[] { 1f, 1f, 0f, .125f, .75f }) writer.Write(value);
        }
        if (twoSided) writer.Write(new byte[] { 0, 1, 2, 0, 2, 1 });
        else
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write(last);
        }
        writer.Write((ushort)0);
        glb.Position = 0;
        using var manifest = new MemoryStream("""{"meshes":{"stool":"stool.glb"}}"""u8.ToArray());
        return Assets.Load(manifest, _ => glb).Mesh("stool");
    }
}
