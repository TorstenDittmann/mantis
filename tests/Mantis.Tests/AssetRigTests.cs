using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class AssetRigTests
{
    // Node order is deliberately different from traversal order. The palette starts
    // with the child and the mesh has a transform that must not move skinned vertices.
    private const string Source = """
        {
          "asset":{"version":"2.0"}, "scenes":[{"nodes":[2,1]}],
          "nodes":[{"name":"tip","translation":[1,0,0]},
                   {"mesh":0,"skin":0,"translation":[100,0,0]},
                   {"name":"root","children":[0]}],
          "skins":[{"joints":[0,2],"skeleton":2,"inverseBindMatrices":3}],
          "meshes":[{"primitives":[{"attributes":{"POSITION":0,"JOINTS_0":1,"WEIGHTS_0":2}}]}],
          "animations":[
            {"name":"reach","samplers":[{"input":4,"output":5},{"input":4,"output":6,"interpolation":"STEP"}],
             "channels":[{"sampler":0,"target":{"node":0,"path":"translation"}},
                         {"sampler":1,"target":{"node":2,"path":"scale"}}]},
            {"name":"turn","samplers":[{"input":4,"output":7,"interpolation":"CUBICSPLINE"}],
             "channels":[{"sampler":0,"target":{"node":0,"path":"rotation"}}]}]
        }
        """;

    private static Assets Import(Action<JsonObject>? mutate = null, string section = "rigs", bool wide = false,
        int rotation = 5126, bool extraBind = false, bool textured = false)
    {
        var stream = Model(mutate, wide, rotation, extraBind, textured);
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes(
            "{\"" + section + "\":{\"arm\":\"robot.glb\",\"alias\":\"robot.glb\"}}"));
        return Assets.Load(manifest, _ => stream);
    }

    // Two RGBA texels.
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAAEUlEQVR4nGM4kWL0X0TD5j8AEWsD1coLHlkAAAAASUVORK5CYII=");

    // A textured model adds UV0 as accessor 8 and the image as buffer view 9, used by its only material.
    private static MemoryStream Model(Action<JsonObject>? mutate = null, bool wide = false,
        int rotation = 5126, bool extraBind = false, bool textured = false, byte[]? picture = null)
    {
        picture ??= Png;
        var root = JsonNode.Parse(Source)!.AsObject();
        using var binary = new MemoryStream();
        using var w = new BinaryWriter(binary);
        var views = new JsonArray();
        var accessors = new JsonArray();
        void Add(int count, string type, Action write, int component = 5126, bool normalized = false)
        {
            int start = (int)binary.Position;
            write();
            accessors.Add(JsonSerializer.SerializeToNode(new { bufferView = views.Count, count, componentType = component, type, normalized }));
            views.Add(JsonSerializer.SerializeToNode(new { buffer = 0, byteOffset = start, byteLength = (int)binary.Position - start }));
        }
        void Floats(params float[] values) { foreach (float value in values) w.Write(value); }
        Add(3, "VEC3", () => Floats(1,0,0, 2,0,0, 1,1,0));
        Add(3, "VEC4", () =>
        {
            for (int i = 0; i < 3; i++)
                if (wide) w.Write(65536UL); else w.Write(256u);
        }, wide ? 5123 : 5121);
        if (wide)
            Add(3, "VEC4", () => Floats(1,0,0,0, .5f,.5f,0,0, 0,1,0,0));
        else
            Add(3, "VEC4", () => w.Write(new byte[] {255,0,0,0, 128,127,0,0, 0,255,0,0}), 5121, true);
        Add(extraBind ? 3 : 2, "MAT4", () =>
        {
            foreach (int offset in extraBind ? new[] { -1, 0, 7 } : new[] { -1, 0 }) Floats(1,0,0,0, 0,1,0,0, 0,0,1,0, offset,0,0,1);
        });
        Add(2, "SCALAR", () => Floats(0,1));
        Add(2, "VEC3", () => Floats(1,0,0, 3,0,0));
        Add(2, "VEC3", () => Floats(1,1,1, 1,2,1));
        Add(6, "VEC4", () =>
        {
            // Opposite turn for signed formats also detects unsigned decoding.
            float z = rotation is 5120 or 5122 ? -.70710677f : .70710677f;
            foreach (float v in new float[] { 0,0,0,0, 0,0,0,1, 0,0,0,0, 0,0,0,0, 0,0,z,.70710677f, 0,0,0,0 })
                switch (rotation)
                {
                    case 5120: w.Write((sbyte)MathF.Round(v * 127)); break;
                    case 5121: w.Write((byte)MathF.Round(v * 255)); break;
                    case 5122: w.Write((short)MathF.Round(v * 32767)); break;
                    case 5123: w.Write((ushort)MathF.Round(v * 65535)); break;
                    default: w.Write(v); break;
                }
        }, rotation, rotation != 5126);
        if (textured)
        {
            Add(3, "VEC2", () => Floats(0,0, 1,0, .25f,.5f));
            views.Add(JsonSerializer.SerializeToNode(new { buffer = 0, byteOffset = (int)binary.Position, byteLength = picture.Length }));
            w.Write(picture);
            while (binary.Position % 4 != 0) w.Write((byte)0);
            root["images"] = JsonNode.Parse("""[{"bufferView":9,"mimeType":"image/png"}]""");
            root["textures"] = JsonNode.Parse("""[{"source":0}]""");
            root["materials"] = JsonNode.Parse("""
                [{"name":"skin","pbrMetallicRoughness":{"baseColorFactor":[1,0.5,1,1],"metallicFactor":0,"baseColorTexture":{"index":0}}}]
                """);
            var primitive = root["meshes"]![0]!["primitives"]![0]!;
            primitive["material"] = 0;
            primitive["attributes"]!["TEXCOORD_0"] = 8;
        }
        root["buffers"] = JsonSerializer.SerializeToNode(new[] { new { byteLength = binary.Length } });
        root["bufferViews"] = views;
        root["accessors"] = accessors;
        mutate?.Invoke(root);
        byte[] json = Encoding.UTF8.GetBytes(root.ToJsonString());
        int padded = (json.Length + 3) & ~3;
        var stream = new MemoryStream();
        using var glb = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        glb.Write(0x46546c67);
        glb.Write(2);
        glb.Write(28 + padded + (int)binary.Length);
        glb.Write(padded);
        glb.Write(0x4e4f534a);
        glb.Write(json);
        for (int i = json.Length; i < padded; i++) glb.Write((byte)32);
        glb.Write((int)binary.Length);
        glb.Write(0x004e4942);
        glb.Write(binary.ToArray());
        stream.Position = 0;
        return stream;
    }

    // Two shapes over the existing buffers: the positions as dense offsets, and a sparse one for the first two vertices.
    private static void Shapes(JsonObject root)
    {
        var accessors = root["accessors"]!.AsArray();
        accessors.Add(JsonNode.Parse("""
            {"componentType":5126,"count":3,"type":"VEC3","sparse":{"count":2,
             "indices":{"bufferView":1,"componentType":5121},"values":{"bufferView":0}}}
            """));
        accessors.Add(JsonNode.Parse("""{"bufferView":5,"componentType":5126,"count":4,"type":"SCALAR"}"""));
        var mesh = root["meshes"]![0]!;
        mesh["primitives"]![0]!["targets"] = JsonNode.Parse("""[{"POSITION":0,"NORMAL":0},{"POSITION":8}]""");
        mesh["weights"] = JsonNode.Parse("[0.5,0]");
        mesh["extras"] = JsonNode.Parse("""{"targetNames":["smile","jawOpen"]}""");
        root["animations"]!.AsArray().Add(JsonNode.Parse("""
            {"name":"talk","samplers":[{"input":4,"output":9}],"channels":[{"sampler":0,"target":{"node":1,"path":"weights"}}]}
            """));
    }

    [Fact]
    public void ReleasedRigIsReadAgain()
    {
        byte[] file = Model().ToArray();
        int reads = 0;
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("""{"rigs":{"arm":"robot.glb","alias":"robot.glb"}}"""));
        var assets = Assets.Load(manifest, _ => { reads++; return new MemoryStream(file); });
        var before = assets.Rig("arm");
        var pose = before.CreatePose();
        assets.ReleaseRig("alias");
        Assert.Equal(1, reads);
        var after = assets.Rig("arm");
        Assert.Equal(2, reads);
        Assert.NotSame(before, after);
        Assert.Same(after, assets.Rig("alias"));
        Assert.Equal(before.Parts[0].Mesh.Vertices, after.Parts[0].Mesh.Vertices);
        Assert.Equal(before.Parts[0].Mesh.Source, after.Parts[0].Mesh.Source);
        Assert.Equal(Vector3.UnitX, pose.Min);
        Assert.Throws<InvalidDataException>(() => assets.ReleaseRig("leg"));
    }

    [Fact]
    public void ShapesLoadWithNamesDefaultsAndClips()
    {
        var assets = Import(Shapes);
        var rig = assets.Rig("arm");
        Assert.Equal(["smile", "jawOpen"], rig.Morphs);
        Assert.Equal([.5f, 0], rig.MorphDefaults);
        Assert.Empty(rig.Diagnostics);
        Assert.Equal(["smile", "jawOpen"], assets.Metadata.First(a => a.Id == "arm").Morphs);
        var pose = rig.CreatePose();
        var rest = pose.Mesh.Vertices.Select(v => v.Position).ToArray();
        pose.SetMorphs([.5f, 1]);
        // The sparse values are the first two positions. The third vertex keeps its place.
        Assert.Equal([new(1, 0, 0), new(2, 0, 0), default], pose.Mesh.Vertices.Zip(rest, (v, r) => v.Position - r));
        pose.Sample("talk", .5f);
        Assert.Equal([.5f, 1.5f], pose.Morphs.ToArray());
        pose.Sample("reach", 0);
        Assert.Equal([.5f, 0], pose.Morphs.ToArray());

        // A node's weights win over its mesh's, and unnamed shapes get names from the mesh.
        rig = Import(root =>
        {
            Shapes(root);
            root["nodes"]![1]!["weights"] = JsonNode.Parse("[0,1]");
            root["meshes"]![0]!["name"] = "head";
            root["meshes"]![0]!.AsObject().Remove("extras");
        }).Rig("arm");
        Assert.Equal(["head-shape-0", "head-shape-1"], rig.Morphs);
        Assert.Equal([0, 1], rig.MorphDefaults);
    }

    [Fact]
    public void MeshesThatDisagreeAboutASharedShapeAreReported()
    {
        var rig = Import(root =>
        {
            Shapes(root);
            root["nodes"]!.AsArray().Add(JsonNode.Parse("""{"mesh":0,"skin":0,"weights":[0,0]}"""));
            root["scenes"]![0]!["nodes"]!.AsArray().Add(3);
            var talk = root["animations"]![2]!;
            talk["samplers"]!.AsArray().Add(JsonNode.Parse("""{"input":4,"output":9,"interpolation":"STEP"}"""));
            talk["channels"]!.AsArray().Add(JsonNode.Parse("""{"sampler":1,"target":{"node":3,"path":"weights"}}"""));
        }).Rig("arm");
        Assert.Equal(2, rig.Morphs.Count);
        Assert.Equal(3, rig.Diagnostics.Count);
        Assert.Equal([.5f, 0], rig.MorphDefaults);
    }

    [Fact]
    public void MalformedShapesFail()
    {
        void Fails(Action<JsonObject> change) => Assert.Throws<InvalidDataException>(() => Import(root => { Shapes(root); change(root); }));
        Fails(root => root["meshes"]![0]!["weights"] = JsonNode.Parse("[1]"));
        Fails(root => root["accessors"]![8]!["count"] = 2);
        Fails(root => root["accessors"]![8]!["sparse"]!["count"] = 3); // The third index repeats zero.
        Fails(root => root["accessors"]![8]!["sparse"]!["values"]!["byteOffset"] = 16);
        Fails(root => root["accessors"]![9]!["count"] = 2);
        Fails(root => root["animations"]![2]!["channels"]![0]!["target"]!["node"] = 0);
        Fails(root => root["meshes"]![0]!["primitives"]!.AsArray().Add(JsonNode.Parse("""{"attributes":{"POSITION":0,"JOINTS_0":1,"WEIGHTS_0":2}}""")));
    }

    [Fact]
    public void ReadRigLoadsAStreamAndLeavesItOpen()
    {
        using var stream = Model();
        var rig = Assets.ReadRig(stream);
        Assert.Equal(["reach", "turn"], rig.Clips.Select(c => c.Name));
        Assert.Empty(rig.Diagnostics);
        Assert.Null(rig.Mesh.Maps);
        Assert.Null(rig.Mesh.Material);
        Assert.True(stream.CanRead);
        Assert.Throws<ArgumentNullException>(() => Assets.ReadRig(null!));
        Assert.Throws<InvalidDataException>(() => Assets.ReadRig(new MemoryStream(new byte[64])));
    }

    [Theory]
    [InlineData(SkinningMode.Cpu)]
    [InlineData(SkinningMode.Gpu)]
    public void TexturedRigsKeepTheirMapsOnEveryPose(SkinningMode mode)
    {
        var assets = Import(textured: true);
        Assert.Null(assets.Metadata[0].Diagnostics);
        var rig = assets.Rig("arm");
        Assert.Empty(rig.Diagnostics);
        // The factor stays in the material instead of the vertex color.
        Assert.Equal(new Vector4(1, .5f, 1, 1), rig.Mesh.Material!.Value.BaseColor);
        Assert.All(rig.Mesh.Vertices, v => Assert.Equal(Vector4.One, v.Color));

        var pose = rig.CreatePose(mode);
        pose.Sample("reach", .5f);
        var image = pose.Mesh.Maps!.BaseColor!.Image;
        Assert.Equal((2, 1), (image.Width, image.Height));
        Assert.Equal([200, 100, 50, 255, 20, 40, 60, 255], image.Pixels);
        Assert.Equal(rig.Mesh.Material, pose.Mesh.Material);
        Assert.Equal(pose.Mesh.Vertices.Length, pose.Mesh.Uv1!.Length);
        Assert.Equal(new Vector2(.25f, .5f), pose.Mesh.Vertices[2].UV);
    }

    [Fact]
    public void PrimitivesWithTheirOwnTextureBecomeParts()
    {
        using var stream = Model(d =>
        {
            d["materials"]!.AsArray().Add(JsonNode.Parse("""{"name":"plain","pbrMetallicRoughness":{"baseColorFactor":[0,1,0,1]}}"""));
            d["materials"]!.AsArray().Add(JsonNode.Parse(
                """{"name":"veil","alphaMode":"BLEND","pbrMetallicRoughness":{"baseColorTexture":{"index":0}}}"""));
            var primitives = d["meshes"]![0]!["primitives"]!.AsArray();
            foreach (int material in new[] { 1, 0, 2, 1 })
            {
                var copy = primitives[0]!.DeepClone();
                copy["material"] = material;
                primitives.Add(copy);
            }
        }, textured: true);
        var rig = Assets.ReadRig(stream);
        // Untextured primitives still share one part, and so do primitives with one textured material.
        Assert.Equal(["part-0", "part-1", "part-2"], rig.Parts.Select(p => p.Name));
        Assert.Equal([6, 6, 3], rig.Parts.Select(p => p.Mesh.Vertices.Length));
        Assert.Null(rig.Parts[1].Mesh.Maps);
        Assert.Equal(new Vector4(0, 1, 0, 1), rig.Parts[1].Mesh.Vertices[0].Color);
        Assert.Same(rig.Parts[0].Mesh.Maps!.BaseColor!.Image, rig.Parts[2].Mesh.Maps!.BaseColor!.Image);

        // A blended part has to draw in the transparent pass.
        var scene = new Scene();
        rig.CreatePose().AddTo(scene, Matrix4x4.Identity, Vector4.One);
        Assert.Equal([RenderPass.Both, RenderPass.Both, RenderPass.Transparent], scene.Batches.Select(b => b.Passes));
        rig.CreatePose().AddTo(scene, Matrix4x4.Identity, Vector4.One, RenderPass.Shadow);
        Assert.Equal([RenderPass.Shadow, RenderPass.Shadow, RenderPass.None], scene.Batches.Skip(3).Select(b => b.Passes));

        using var named = Model(d =>
        {
            d["nodes"]![1]!["name"] = "body";
            var primitives = d["meshes"]![0]!["primitives"]!.AsArray();
            var copy = primitives[0]!.DeepClone().AsObject();
            copy.Remove("material");
            primitives.Insert(0, copy);
        }, textured: true);
        Assert.Equal(["body", "body-skin"], Assets.ReadRig(named).Parts.Select(p => p.Name));
    }

    [Fact]
    public void RigsAndScenesReadEmbeddedJpegs()
    {
        byte[] jpeg = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "jpeg", "progressive-420.jpg"));
        void Tag(JsonObject d) => d["images"]![0]!["mimeType"] = "image/jpeg";
        using var glb = Model(Tag, textured: true, picture: jpeg);
        var rig = Assets.ReadRig(glb);
        Assert.Empty(rig.Diagnostics);
        var image = rig.Mesh.Maps!.BaseColor!.Image;
        Assert.Equal((41, 27), (image.Width, image.Height));

        using var still = Model(d =>
        {
            Tag(d);
            d.Remove("skins");
            d.Remove("animations");
            d["nodes"]![1]!.AsObject().Remove("skin");
            var attributes = d["meshes"]![0]!["primitives"]![0]!["attributes"]!.AsObject();
            attributes.Remove("JOINTS_0");
            attributes.Remove("WEIGHTS_0");
        }, textured: true, picture: jpeg);
        var scene = Assets.ReadScene(still);
        Assert.Equal(image.Pixels, Assert.Single(scene.Primitives).Mesh.Maps!.BaseColor!.Image.Pixels);
    }

    [Fact]
    public void ARigWithoutTexturesKeepsItsMaterialsOnRequest()
    {
        byte[] file;
        using (var glb = Model(d =>
        {
            d["materials"] = JsonNode.Parse("""[{"name":"Paint","pbrMetallicRoughness":{"baseColorFactor":[1,0.5,1,1],"metallicFactor":0,"roughnessFactor":0.9}},{"name":"Trim"}]""");
            var primitives = d["meshes"]![0]!["primitives"]!.AsArray();
            primitives[0]!["material"] = 0;
            foreach (int? material in new int?[] { 1, null })
            {
                var more = primitives[0]!.DeepClone();
                if (material != null) more["material"] = material; else more.AsObject().Remove("material");
                primitives.Add(more);
            }
        })) file = glb.ToArray();
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes(
            """{"rigs":{"old":"robot.glb","lit":{"path":"robot.glb","materials":true},"off":{"path":"robot.glb","materials":false}}}"""));
        var assets = Assets.Load(manifest, _ => new MemoryStream(file));
        Assert.Same(assets.Rig("old"), assets.Rig("off"));
        Assert.Null(Assert.Single(assets.Rig("old").Parts).Mesh.Material);

        void Lit(SkinnedModel rig)
        {
            Assert.Equal(3, rig.Parts.Count);
            Assert.All(rig.Parts, part => Assert.Null(part.Mesh.Maps));
            var paint = rig.Mesh.Material!.Value;
            Assert.Equal((new Vector4(1, .5f, 1, 1), 0f, .9f), (paint.BaseColor, paint.Metallic, paint.Roughness));
            Assert.Equal(Vector4.One, rig.Mesh.Vertices[0].Color);
            Assert.Equal((1f, 1f), (rig.Parts[2].Mesh.Material!.Value.Metallic, rig.Parts[2].Mesh.Material!.Value.Roughness));
        }
        Lit(assets.Rig("lit"));
        Lit(Assets.ReadRig(new MemoryStream(file), materials: true));
        // Reading the file again keeps the choice.
        assets.ReleaseRig("lit");
        Lit(assets.Rig("lit"));

        // The renderer says what to do about the other one.
        string Draw(string id)
        {
            var scene = new Scene { Lighting = new Lighting(), HdrExposure = 0 };
            assets.Rig(id).CreatePose().AddTo(scene, Matrix4x4.Identity, Vector4.One);
            return Record.Exception(() => RenderGraph.ForScene(scene))?.Message ?? "";
        }
        Assert.Contains("'old' has none.", Draw("old"));
        Assert.Equal("", Draw("lit"));
    }

    [Fact]
    public void PreparationKeepsTheChoiceForEachTarget()
    {
        var root = Directory.CreateTempSubdirectory("mantis-rigs-");
        try
        {
            string At(string name) => Path.Combine(root.FullName, name);
            root.CreateSubdirectory("Art");
            File.WriteAllText(At("Game.csproj"), "<Project/>");
            using (var glb = Model()) File.WriteAllBytes(At("Art/robot.glb"), glb.ToArray());
            JsonNode Prepare(string entry, string target)
            {
                File.WriteAllText(At("Art/prepare.json"), """{"rigs":{"arm":ENTRY},"targets":{"web":{"rigs":{"arm":{"path":"robot.glb","materials":true}}}}}""".Replace("ENTRY", entry));
                Assert.Equal(0, Cli.AssetPrep.Execute(root.FullName, ["--target", target], TextWriter.Null));
                return JsonNode.Parse(File.ReadAllBytes(At("Assets/manifest.json")))!["rigs"]!["arm"]!;
            }
            Assert.StartsWith("Prepared/", (string?)Prepare("\"robot.glb\"", "desktop"));
            Assert.True((bool)Prepare("\"robot.glb\"", "web")["materials"]!);
            // The files stay the same, so only the setting makes the manifest stale.
            Assert.True((bool)Prepare("""{"path":"robot.glb","materials":true}""", "desktop")["materials"]!);
            Assert.StartsWith("Prepared/", (string?)Prepare("""{"path":"robot.glb"}""", "desktop"));
            Assert.Throws<InvalidDataException>(() => Prepare("""{"path":"robot.glb","lit":true}""", "desktop"));
        }
        finally { root.Delete(true); }
    }

    [Theory]
    [InlineData("""{"materials":true}""")]
    [InlineData("""{"path":"robot.glb","materials":1}""")]
    [InlineData("""{"path":"robot.glb","lit":true}""")]
    public void RigEntriesRejectUnknownSettings(string entry)
    {
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes("""{"rigs":{"arm":ENTRY}}""".Replace("ENTRY", entry)));
        Assert.Contains("'arm'", Assert.Throws<InvalidDataException>(() => Assets.Load(manifest, _ => Model())).Message);
    }

    // three.js aligns an image to four bytes and counts the zeros as part of it.
    [Theory]
    [InlineData(new byte[] { 0 }, true)]
    [InlineData(new byte[] { 0, 0, 0 }, true)]
    [InlineData(new byte[] { 0, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 0, 1 }, false)]
    public void AnEmbeddedPngMayEndInUpToThreeZeroBytes(byte[] padding, bool read)
    {
        byte[] picture = [.. Png, .. padding];
        using var glb = Model(textured: true, picture: picture);
        var rig = Assets.ReadRig(glb);
        Assert.Equal(read, rig.Mesh.Maps?.BaseColor != null);
        Assert.Equal(read, rig.Diagnostics.Count == 0);
        // Preparation reads the same files.
        byte[] source = Encoding.UTF8.GetBytes($$$"""{"asset":{"version":"2.0"},"images":[{"mimeType":"image/png","bufferView":0}],"bufferViews":[{"buffer":0,"byteLength":{{{picture.Length}}}}],"buffers":[{"byteLength":{{{picture.Length}}},"uri":"data:application/octet-stream;base64,{{{Convert.ToBase64String(picture)}}}"}]}""");
        var error = Record.Exception(() => Cli.GltfPack.Pack("x.gltf", _ => source));
        Assert.Equal(read, error == null);
        // A file of its own has no reason for padding.
        Assert.Throws<InvalidDataException>(() => Assets.ReadPng(new MemoryStream(picture)));
    }

    [Fact]
    public void UnreadableTexturesAreSkippedWithADiagnostic()
    {
        var assets = Import(d =>
        {
            // The bytes are a PNG.
            d["images"]![0]!["mimeType"] = "image/jpeg";
            // Without their texture, these factors would make the surface metal and glowing.
            d["materials"]![0]!["emissiveFactor"] = new JsonArray(1, 1, 1);
            d["materials"]![0]!["emissiveTexture"] = JsonNode.Parse("""{"index":0}""");
        }, textured: true);
        var rig = assets.Rig("arm");
        string message = Assert.Single(rig.Diagnostics);
        Assert.Contains("glTF image 0 (image/jpeg)", message);
        Assert.Equal(rig.Diagnostics, assets.Metadata[0].Diagnostics!);
        // The base color factor colors the vertices, as in a model without textures.
        Assert.Null(rig.Mesh.Maps);
        Assert.Null(rig.Mesh.Material);
        Assert.Equal(.7353569f, rig.Mesh.Vertices[0].Color.Y, 5);

        // One unreadable image leaves the others in place.
        using var mixed = Model(d =>
        {
            d["images"]!.AsArray().Add(JsonNode.Parse("""{"uri":"external.png"}"""));
            d["textures"]!.AsArray().Add(JsonNode.Parse("""{"source":1}"""));
            var material = d["materials"]![0]!;
            material["pbrMetallicRoughness"]!.AsObject().Remove("metallicFactor");
            material["pbrMetallicRoughness"]!["metallicRoughnessTexture"] = JsonNode.Parse("""{"index":1}""");
            material["emissiveFactor"] = new JsonArray(1, 1, 1);
            material["emissiveTexture"] = JsonNode.Parse("""{"index":1,"texCoord":1}""");
        }, textured: true);
        rig = Assets.ReadRig(mixed);
        Assert.Contains("glTF image 1.", Assert.Single(rig.Diagnostics));
        Assert.NotNull(rig.Mesh.Maps!.BaseColor);
        Assert.Null(rig.Mesh.Maps.MetallicRoughness);
        Assert.Equal((0, Vector3.Zero), (rig.Mesh.Material!.Value.Metallic, rig.Mesh.Material.Value.Emissive));

        // A texture needs its coordinates, and a static mesh still refuses textures.
        Assert.Throws<InvalidDataException>(() => Import(d =>
            d["meshes"]![0]!["primitives"]![0]!["attributes"]!.AsObject().Remove("TEXCOORD_0"), textured: true));
        Assert.Throws<InvalidDataException>(() => Import(section: "meshes", textured: true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BindsByPaletteAndAnimatesParentChildAndMixedWeights(bool wide)
    {
        var assets = Import(wide: wide);
        var model = assets.Rig("arm");
        Assert.Same(model, assets.Rig("alias"));
        Assert.Equal(0, model.Bones[1].Parent);
        Assert.Equal("tip", model.Bones[1].Name);
        Assert.Equal(3, assets.Metadata[0].Bones);
        Assert.Equal(1f, assets.Metadata[0].Clips!["turn"]);
        var pose = model.CreatePose();
        Assert.Equal(Vector3.UnitX, pose.Min);
        Assert.Equal(new Vector3(2, 1, 0), pose.Max);
        Assert.Equal(Vector3.UnitZ, pose.Mesh.Vertices[0].Normal);
        pose.Sample("reach", .5f);
        Assert.Equal(new Vector3(2, 0, 0), pose.Mesh.Vertices[0].Position);
        Assert.Equal(2 + (wide ? .5f : 128 / 255f), pose.Max.X, 5);
        Assert.Equal(new Vector3(1, 1, 0), pose.Mesh.Vertices[2].Position);
        pose.Sample("reach", 1, loop: false);
        Assert.Equal(new Vector3(1, 2, 0), pose.Mesh.Vertices[2].Position);
        pose.Sample("turn", .5f);
        Assert.Equal(MathF.Sqrt(.5f) * (wide ? .5f : 128 / 255f), pose.Mesh.Vertices[1].Position.Y, 5);
        pose.Blend("reach", .5f, "turn", 0f, .25f);
        Assert.Equal(1.75f, pose.Mesh.Vertices[0].Position.X, 5);
        Assert.Equal(Vector3.UnitX, model.Mesh.Vertices[0].Position);
    }

    [Fact]
    public void MultiMeshRigsKeepRigidAndSkinnedPartsInTraversalOrder()
    {
        // A rigid helmet under the tip and a second mesh node sharing the skin.
        var assets = Import(d =>
        {
            d["nodes"]![0]!["children"] = new JsonArray(3);
            d["nodes"]!.AsArray().Add(JsonNode.Parse("""{"name":"helmet","mesh":1,"translation":[0,0,1]}"""));
            d["nodes"]!.AsArray().Add(JsonNode.Parse("""{"name":"sleeve","mesh":0,"skin":0}"""));
            d["scenes"]![0]!["nodes"]!.AsArray().Add(4);
            d["meshes"]!.AsArray().Add(JsonNode.Parse("""{"name":"visor","primitives":[{"attributes":{"POSITION":0}}]}"""));
        });
        var model = assets.Rig("arm");
        Assert.Equal(["helmet", "part-1", "sleeve"], model.Parts.Select(p => p.Name));
        Assert.Equal(["helmet", "part-1", "sleeve"], assets.Metadata[0].Parts!);
        Assert.Equal((9, 3), (assets.Metadata[0].Vertices, assets.Metadata[0].Triangles));
        Assert.Equal(new MeshSource("arm", "sleeve"), model.Parts[2].Mesh.Source);
        Assert.Same(model.Parts[0].Mesh, model.Mesh);
        Assert.Equal([model.FindBone("helmet")], model.Parts[0].Palette);
        Assert.Equal([model.FindBone("tip"), model.FindBone("root")], model.Parts[2].Palette);

        var pose = model.CreatePose();
        var gpu = model.CreatePose(SkinningMode.Gpu);
        Assert.Equal(3, pose.Meshes.Count);
        // The helmet's vertices stay in its node's space and follow the node rigidly.
        Assert.Equal(new Vector3(2, 0, 1), pose.Meshes[0].Vertices[0].Position);
        pose.Sample("reach", .5f);
        gpu.Sample("reach", .5f);
        Assert.Equal(new Vector3(3, 0, 1), pose.Meshes[0].Vertices[0].Position);
        // Both skinned nodes deform with the shared skin, ignoring their own transforms.
        Assert.Equal(pose.Meshes[1].Vertices, pose.Meshes[2].Vertices);
        Assert.Equal(new Vector3(2, 0, 0), pose.Meshes[2].Vertices[0].Position);
        for (int part = 0; part < 3; part++)
        {
            Assert.Same(model.Parts[part].Mesh.Vertices, gpu.Meshes[part].Vertices);
            Assert.Equal(pose.Meshes[part].Vertices, gpu.Meshes[part].Skin!.Deformed());
        }

        // A missing mesh or skin, and a skin without a mesh.
        Action<JsonObject>[] invalid =
        [
            d => d["nodes"]![1]!["mesh"] = 7,
            d => d["nodes"]![1]!["skin"] = 3,
            d => d["nodes"]![0]!["skin"] = 0,
        ];
        foreach (var mutate in invalid)
        {
            var error = Assert.Throws<InvalidDataException>(() => Import(mutate));
            Assert.Contains("Asset 'arm' (Assets/robot.glb)", error.Message);
        }
        // A mesh without a skin follows its node, so it must not carry joints.
        Assert.Throws<InvalidDataException>(() => Import(d => ((JsonObject)d["nodes"]![1]!).Remove("skin")));
    }

    [Theory]
    [InlineData(5120, -1)]
    [InlineData(5121, 1)]
    [InlineData(5122, -1)]
    [InlineData(5123, 1)]
    public void NormalizedQuaternionKeysTurnInTheExpectedDirection(int type, int sign)
    {
        var pose = Import(rotation: type).Rig("arm").CreatePose();
        pose.Sample("turn", 1, loop: false);
        Assert.Equal(sign * 128 / 255f, pose.Mesh.Vertices[1].Position.Y, 5);
        Assert.Throws<InvalidDataException>(() =>
            Import(d => d["accessors"]![7]!["normalized"] = false, rotation: type));
    }

    [Fact]
    public void ExtraMatricesAfterTheJointPaletteAreIgnored()
    {
        var pose = Import(extraBind: true).Rig("arm").CreatePose();
        Assert.Equal(Vector3.UnitX, pose.Min);
        Assert.Equal(new Vector3(2, 1, 0), pose.Max);
    }

    [Fact]
    public void OptionalInverseBindsAreIdentityAndUnnamedClipsGetStableNames()
    {
        var rig = Import(doc =>
        {
            doc["skins"]![0]!.AsObject().Remove("inverseBindMatrices");
            doc["animations"]![0]!.AsObject().Remove("name");
        }).Rig("arm");
        Assert.Equal("clip-0", rig.Clips[0].Name);
        Assert.Equal(2f, rig.CreatePose().Mesh.Vertices[0].Position.X);
    }

    [Fact]
    public void InvalidRigErrorsIncludeSourceAndId()
    {
        Action<JsonObject>[] invalid =
        [
            d => d["nodes"]![2]!["children"]![0] = 2,
            d => d["nodes"]![1]!["skin"] = 1,
            d => d["skins"]![0]!["joints"]![1] = 0,
            d => d["skins"]![0]!["skeleton"] = 1,
            d => d["meshes"]![0]!["primitives"]![0]!["attributes"]!["JOINTS_1"] = 1,
            d => d["meshes"]![0]!["primitives"]![0]!["attributes"]!.AsObject().Remove("WEIGHTS_0"),
            d => d["accessors"]![1]!["normalized"] = true,
            d => d["accessors"]![2]!["normalized"] = false,
            d => d["accessors"]![3]!["type"] = "VEC4",
            d => d["accessors"]![3]!["count"] = 1,
            d => d["accessors"]![7]!["count"] = 2,
            d => d["bufferViews"]![4]!["byteOffset"] = 1,
            d => d["animations"]![1]!["name"] = "reach",
            d => d["animations"]![1]!["channels"]![0]!["target"]!["path"] = "weights",
            d => d["animations"]![1]!["samplers"]![0]!["interpolation"] = "FAKE",
            d => d["animations"]![0]!["samplers"]![0]!["input"] = 99999,
            d => d["animations"]![0]!["channels"]![0]!["target"]!["node"] = 99
        ];
        foreach (var mutate in invalid)
        {
            var error = Assert.Throws<InvalidDataException>(() => Import(mutate));
            Assert.Contains("Asset 'arm' (Assets/robot.glb)", error.Message);
        }
        Assert.Throws<InvalidDataException>(() => Import(section: "meshes"));
    }
}
