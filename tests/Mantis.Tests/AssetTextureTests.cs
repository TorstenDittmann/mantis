using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class AssetTextureTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mantis-textures-");
    private string At(string name) => Path.Combine(_root.FullName, name);
    private const string Recipe = """
        {
          "scenes": {"panel": "panel.glb"},
          "licenses": {"panel.glb": "test", "color.png": "test", "normal.png": "test"},
          "textures": {"formats": ["bc", "astc"], "anisotropy": 4},
          "targets": {"web": {"textures": {"formats": ["etc2", "rgba8"], "anisotropy": 2}}}
        }
        """;

    // One triangle with a cutout color map and a normal map, both referencing PNG files beside the GLB.
    private const string Document = """
        {
          "asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0}],
          "meshes":[{"primitives":[{"attributes":{"POSITION":0,"NORMAL":1,"TEXCOORD_0":2},"material":0}]}],
          "materials":[{"alphaMode":"MASK","alphaCutoff":0.5,"normalTexture":{"index":1},
            "pbrMetallicRoughness":{"baseColorTexture":{"index":0}}}],
          "textures":[{"source":0},{"source":1}],
          "images":[{"uri":"color.png"},{"uri":"normal.png"}],
          "buffers":[{"byteLength":96}],
          "bufferViews":[{"buffer":0,"byteLength":36},{"buffer":0,"byteOffset":36,"byteLength":36},
            {"buffer":0,"byteOffset":72,"byteLength":24}],
          "accessors":[
            {"bufferView":0,"count":3,"componentType":5126,"type":"VEC3","min":[0,0,0],"max":[1,1,0]},
            {"bufferView":1,"count":3,"componentType":5126,"type":"VEC3"},
            {"bufferView":2,"count":3,"componentType":5126,"type":"VEC2"}]
        }
        """;

    public AssetTextureTests()
    {
        _root.CreateSubdirectory("Art");
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        File.WriteAllText(At("Art/prepare.json"), Recipe);
        File.WriteAllBytes(At("Art/panel.glb"), Glb());
        var color = new byte[16 * 16 * 4];
        var normal = new byte[16 * 16 * 4];
        for (int i = 0; i < 256; i++)
        {
            color[i * 4] = (byte)(i * 7);
            color[i * 4 + 1] = 120;
            color[i * 4 + 3] = (byte)(i % 16 < 8 ? 255 : 0);
            normal[i * 4] = (byte)(128 + i % 16 * 4);
            normal[i * 4 + 1] = 128;
            normal[i * 4 + 2] = 240;
            normal[i * 4 + 3] = 255;
        }
        File.WriteAllBytes(At("Art/color.png"), AssetPrep.Png(16, 16, color));
        File.WriteAllBytes(At("Art/normal.png"), AssetPrep.Png(16, 16, normal));
    }

    public void Dispose() => _root.Delete(true);

    private static byte[] Glb()
    {
        var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        byte[] json = Encoding.UTF8.GetBytes(Document.PadRight((Document.Length + 3) / 4 * 4));
        writer.Write(0x46546c67);
        writer.Write(2);
        writer.Write(28 + json.Length + 96);
        writer.Write(json.Length);
        writer.Write(0x4e4f534a);
        writer.Write(json);
        writer.Write(96);
        writer.Write(0x004e4942);
        foreach (float f in new float[] { 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 1, 1, 0, 0 })
            writer.Write(f);
        writer.Flush();
        return stream.ToArray();
    }

    private JsonNode Run(int expected, params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(expected, AssetPrep.Execute(_root.FullName, options, output));
        return JsonNode.Parse(output.ToString())!;
    }

    private SurfaceMaps Load(string glb)
    {
        string folder = At("Assets/Prepared");
        using var stream = File.OpenRead(Path.Combine(folder, glb));
        var scene = Assets.ReadScene(stream, name => File.OpenRead(Path.Combine(folder, name)));
        return Assert.Single(scene.Primitives).Mesh.Maps!;
    }

    [Fact]
    public void PreparesMipChainsPerTargetAndLoadsThemWithoutPngs()
    {
        var textures = Run(0, "--target", "desktop")["textures"]!;
        Assert.Equal(2, (int)textures["count"]!);
        Assert.Equal(2, textures["encoded"]!.AsArray().Count);
        Assert.InRange((long)textures["downloadBytes"]!, 1, (long)textures["diskBytes"]!);
        // 16 bytes per 4x4 block for levels 16, 8, 4, 2 and 1: 16 + 4 + 1 + 1 + 1 blocks.
        Assert.Equal(23 * 16, (long)textures["formats"]!["bc7"]!["gpuBytes"]!);
        Assert.Equal(23 * 16, (long)textures["formats"]!["bc5"]!["gpuBytes"]!);
        Assert.Equal(2 * 23 * 16, (long)textures["formats"]!["astc4x4"]!["gpuBytes"]!);
        Assert.Equal(2 * 4 * (256 + 64 + 16 + 4 + 1), (long)textures["fallbackGpuBytes"]!);

        var maps = Load(Output());
        var color = maps.BaseColor!.Image.Prepared!;
        var normal = maps.Normal!.Image.Prepared!;
        Assert.Equal((TextureRole.Color, 5, 4), (color.Role, color.Levels, color.Anisotropy));
        Assert.Equal(TextureRole.Normal, normal.Role);
        Assert.Equal([TextureFormat.Bc7, TextureFormat.Astc4x4], color.Chains.Select(c => c.Format));
        Assert.Equal([TextureFormat.Bc5, TextureFormat.Astc4x4], normal.Chains.Select(c => c.Format));
        Assert.Equal(4, maps.BaseColor.Anisotropy);
        Assert.Equal(16 * 16 * 4, maps.BaseColor.Image.Pixels.Length);
        // Prepared normals keep X and Y only. The flag tells the shader to rebuild Z.
        var flags = (int)maps.Uniforms(new PbrMaterial(Vector4.One, 0, 1)).Region.W;
        Assert.Equal(SurfaceMaps.TwoChannelNormal, flags & SurfaceMaps.TwoChannelNormal);
    }

    [Fact]
    public void TextureSettingsArePartOfTheCacheKeyAndTargetsReuseIdenticalEncodings()
    {
        var first = Run(0, "--target", "desktop");
        var again = Run(0, "--target", "desktop");
        Assert.True((bool)again["cached"]!);
        Assert.Empty(again["textures"]!["encoded"]!.AsArray());
        Assert.Equal((long)first["textures"]!["diskBytes"]!, (long)again["textures"]!["diskBytes"]!);

        // The web target overrides the whole section: new formats and anisotropy encode new files.
        Run(1, "--check", "--target", "web");
        var web = Run(0, "--target", "web");
        Assert.Equal(2, web["textures"]!["encoded"]!.AsArray().Count);
        var maps = Load(Output());
        Assert.Equal(2, maps.BaseColor!.Anisotropy);
        Assert.Equal([TextureFormat.Etc2Rgba, TextureFormat.Rgba8], maps.BaseColor.Image.Prepared!.Chains.Select(c => c.Format));
        Assert.Equal([TextureFormat.EacRg, TextureFormat.Rgba8], maps.Normal!.Image.Prepared!.Chains.Select(c => c.Format));

        // Changing one setting encodes again. Unknown formats are rejected before anything is written.
        File.WriteAllText(At("Art/prepare.json"), Recipe.Replace("\"anisotropy\": 4", "\"anisotropy\": 16"));
        var changed = Run(0, "--target", "desktop");
        Assert.Equal(2, changed["textures"]!["encoded"]!.AsArray().Count);
        Assert.Equal(16, Load(Output()).BaseColor!.Anisotropy);
        File.WriteAllText(At("Art/prepare.json"), Recipe.Replace("\"formats\": [\"bc\", \"astc\"]", "\"formats\": [\"rgba9\"]"));
        Assert.Throws<InvalidDataException>(() => Run(0, "--target", "desktop"));
    }

    private string Output()
    {
        var metadata = JsonNode.Parse(File.ReadAllBytes(At("Assets/Prepared/metadata.json")))!;
        var scene = metadata["scenes"]!["panel.glb"]!;
        Assert.Equal(2, scene["textures"]!.AsArray().Count);
        string output = ((string)scene["output"]!).Split('/')[1];
        var glb = Encoding.UTF8.GetString(File.ReadAllBytes(At("Assets/Prepared/" + output)));
        Assert.DoesNotContain(".png", glb);
        Assert.Contains(Assets.PreparedMime, glb);
        return output;
    }
}
