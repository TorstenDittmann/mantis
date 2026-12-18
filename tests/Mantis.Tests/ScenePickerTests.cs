using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ScenePickerTests
{
    private const int Width = 32, Height = 18;
    private static readonly Instance Unit = new(Matrix4x4.Identity, Vector4.One);
    private static readonly Matrix4x4 Camera =
        Matrix4x4.CreateLookAt(new(0, 0, 4), Vector3.Zero, Vector3.UnitY) *
        Matrix4x4.CreatePerspectiveFieldOfView(1, (float)Width / Height, .1f, 20);

    // A counter-clockwise square facing +Z, the camera, centered at the origin.
    private static Mesh Quad(float size = 1, float z = 0, Vector4? color = null)
    {
        Vertex V(float x, float y, float u, float v) =>
            new(new(x * size, y * size, z), Vector3.UnitZ, color ?? Vector4.One, new(u, v));
        return new([V(-1, -1, 0, 1), V(1, -1, 1, 1), V(1, 1, 1, 0), V(-1, 1, 0, 0)], [0, 1, 2, 0, 2, 3]);
    }

    private static Scene World(bool lit = true) => new() { ViewProjection = Camera, Lighting = lit ? new Lighting() : null };

    private static PickResult Center(Scene scene) => ScenePicker.Pick(scene, Width, Height, Width / 2, Height / 2);

    private static string[] Decisions(PickResult result) =>
        result.Layers.Select(l => $"{l.Object.ObjectId}:{l.Decision}").ToArray();

    [Fact]
    public void NearerSurfaceIsVisibleAndFartherIsOccluded()
    {
        var scene = World();
        scene.Batches.Add(new(Quad(z: 1), [Unit]) { Id = "front" });
        scene.Batches.Add(new(Quad(z: -1), [Unit]) { Id = "back" });
        var result = Center(scene);
        Assert.Equal(["front:visible", "back:occluded"], Decisions(result));
        Assert.Equal("front", result.Hit!.Object.ObjectId);
        Assert.Equal(1, result.Point!.Position[2], 3);
        Assert.InRange(result.Point.Depth, 0, 1);
        Assert.False(result.Truncated);

        var corner = ScenePicker.Pick(scene, Width, Height, 0, 0);
        Assert.Null(corner.Hit);
        Assert.Empty(corner.Layers);
    }

    [Fact]
    public void EqualDepthResolvesToTheLaterDrawLikeLessOrEqual()
    {
        var scene = World();
        scene.Batches.Add(new(Quad(), [Unit]) { Id = "first" });
        scene.Batches.Add(new(Quad(), [Unit]) { Id = "second" });
        Assert.Equal(["second:visible", "first:occluded"], Decisions(Center(scene)));
    }

    [Fact]
    public void TransparentOverlayShadowAndSkyLayersExplainTheDecision()
    {
        var scene = World();
        var sky = Quad(20, -10);
        scene.Batches.Add(new(new Mesh(sky.Vertices, sky.Indices) { Surface = Surface.Sky }, [Unit]) { Id = "sky" });
        scene.Batches.Add(new(Quad(z: 2), [Unit]) { Id = "caster", Passes = RenderPass.Shadow });
        scene.Batches.Add(new(Quad(z: 1), [Unit]) { Id = "glass", Passes = RenderPass.Transparent });
        Assert.Equal(["caster:shadowOnly", "glass:blended", "sky:visible"], Decisions(Center(scene)));

        scene.Batches.Add(new(Quad(), [Unit]) { Id = "wall" });
        var result = Center(scene);
        Assert.Equal(["caster:shadowOnly", "glass:blended", "wall:visible"], Decisions(result));
        Assert.Equal("glass", result.Hit!.Object.ObjectId);
        Assert.Equal("sky", ScenePicker.Pick(scene, Width, Height, 0, 0).Hit!.Object.ObjectId);
        Assert.Equal("sky", ScenePicker.Pick(scene, Width, Height, 0, 0).Hit!.Object.Stage);

        // A HUD panel covers everything. World surfaces stay listed below it.
        scene.Batches.Add(new(Quad(.2f), [Unit]) { Id = "hud", Passes = RenderPass.Overlay });
        result = Center(scene);
        Assert.Equal(["hud:visible", "glass:covered", "wall:covered"], Decisions(result));
        Assert.Equal("overlay", result.Hit!.Object.Stage);
        Assert.Equal(0, result.Point!.Depth);
    }

    [Fact]
    public void SingleSidedMapsCullBackFacesUnlessTheInstanceIsMirrored()
    {
        var scene = World();
        var maps = new SurfaceMaps();
        var quad = Quad();
        var mapped = new Mesh(quad.Vertices, quad.Indices) { Material = new(Vector4.One, 0, .5f), Maps = maps, Uv1 = new Vector2[4] };
        var away = new Instance(Matrix4x4.CreateRotationY(MathF.PI), Vector4.One);
        scene.Batches.Add(new(mapped, [away]) { Id = "door" });
        scene.Batches.Add(new(Quad(z: -1), [Unit]) { Id = "wall" });
        Assert.Equal(["door:backFace", "wall:visible"], Decisions(Center(scene)));

        // Mirroring reverses the winding, and the shader flips its test to match.
        scene.Batches[0] = scene.Batches[0] with { Instances = [new(Matrix4x4.CreateScale(-1, 1, 1), Vector4.One)] };
        Assert.Equal(["door:visible", "wall:occluded"], Decisions(Center(scene)));
        scene.Batches[0] = scene.Batches[0] with { Instances = [away], Mesh = new Mesh(quad.Vertices, quad.Indices)
            { Material = new(Vector4.One, 0, .5f), Maps = maps with { DoubleSided = true }, Uv1 = new Vector2[4] } };
        Assert.Equal(["door:visible", "wall:occluded"], Decisions(Center(scene)));
    }

    [Fact]
    public void AlphaMaskAndBasicDiscardUseTheSampledTexel()
    {
        // Left texel transparent, right texel opaque.
        var image = new Atlas(2, 1, [255, 255, 255, 0, 255, 255, 255, 255]);
        var quad = Quad();
        var scene = World();
        scene.Batches.Add(new(new Mesh(quad.Vertices, quad.Indices)
        {
            Material = new(Vector4.One, 0, .5f), Uv1 = new Vector2[4],
            Maps = new SurfaceMaps(BaseColor: new TextureMap(image), Alpha: AlphaMode.Mask)
        }, [Unit]) { Id = "leaf" });
        scene.Batches.Add(new(Quad(z: -1), [Unit]) { Id = "wall" });
        Assert.Equal(["leaf:alphaMask", "wall:visible"], Decisions(ScenePicker.Pick(scene, Width, Height, 13, 9)));
        Assert.Equal(["leaf:visible", "wall:occluded"], Decisions(ScenePicker.Pick(scene, Width, Height, 18, 9)));

        var flat = World(lit: false);
        flat.Texture = image;
        flat.Batches.Add(new(Quad(), [Unit]) { Id = "sprite" });
        Assert.Equal(["sprite:alphaDiscard"], Decisions(ScenePicker.Pick(flat, Width, Height, 13, 9)));
        Assert.Equal("basic", ScenePicker.Pick(flat, Width, Height, 18, 9).Hit!.Object.Material.Kind);
    }

    [Fact]
    public void ObjectIdsAndSourcesFollowTheBuffers()
    {
        var quad = Quad();
        quad.Describe(new("crate", "Body", "Painted pine"));
        quad.Describe(new("ignored"));
        var variant = new Mesh(quad.Vertices, quad.Indices) { Material = new(new(1, 0, 0, 1), .2f, .7f) };
        var recolored = new Mesh(quad.Vertices.Select(v => v with { Color = Vector4.UnitW }).ToArray(), quad.Indices);
        Assert.Equal(new MeshSource("crate", "Body", "Painted pine"), variant.Source);
        Assert.Equal(quad.Source, recolored.Source);
        Assert.Null(Quad().Source);

        var scene = World();
        scene.Batches.Add(new(Quad(z: -1), [Unit]));
        Assert.Equal("draw-0", Center(scene).Hit!.Object.ObjectId);
        scene.Batches.Add(new(variant, [new(Matrix4x4.CreateTranslation(5, 0, 0), Vector4.One), Unit]));
        var hit = Center(scene).Hit!.Object;
        Assert.Equal(("crate", 1, 1), (hit.ObjectId, hit.Draw, hit.Instance));
        Assert.Equal("pbr", hit.Material.Kind);
        Assert.Equal("Painted pine", hit.Material.Name);
        Assert.Equal([1f, 0, 0, 1], hit.Material.BaseColor);
        Assert.Equal((.2f, .7f), (hit.Material.Metallic, hit.Material.Roughness));
    }

    [Fact]
    public void SurfaceShaderInstancesReportTheirParameters()
    {
        var shader = new SurfaceShader("patina", ["wear"], [new Vector4(.25f, 0, 0, 0)],
            [3, 2, 35, 7, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], "fragment main0() {}", "void surface() {}");
        var material = shader.CreateMaterial(new(Vector4.One, 1, .3f)).With("wear", .8f);
        var quad = Quad();
        var scene = World();
        scene.Batches.Add(new(new Mesh(quad.Vertices, quad.Indices) { Shading = material }, [Unit]));
        var picked = Center(scene).Hit!.Object.Material;
        Assert.Equal(("surface", "patina"), (picked.Kind, picked.Shader));
        Assert.Equal([.8f, 0, 0, 0], picked.Parameters!["wear"]);
        Assert.Equal(1, picked.Metallic);
    }

    [Fact]
    public void MapMatchesSinglePicksAtEveryPixel()
    {
        var scene = World();
        var sky = Quad(6, -12);
        scene.Batches.Add(new(new Mesh(sky.Vertices, sky.Indices) { Surface = Surface.Sky }, [Unit]) { Id = "sky" });
        var tilted = Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateRotationX(-.4f);
        scene.Batches.Add(new(Quad(.8f), [new(tilted, Vector4.One), new(Matrix4x4.CreateTranslation(.6f, .2f, -.5f), Vector4.One)]) { Id = "cards" });
        scene.Batches.Add(new(Quad(.5f, .5f), [new(Matrix4x4.CreateTranslation(-.4f, -.1f, 0), Vector4.One)]) { Id = "glass", Passes = RenderPass.Transparent });
        // A floor that crosses the eye plane exercises the unclipped bounds.
        scene.Batches.Add(new(Quad(30), [new(Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(0, -.8f, 0), Vector4.One)]) { Id = "floor" });
        scene.Batches.Add(new(Quad(.15f), [new(Matrix4x4.CreateTranslation(.7f, .7f, 0), Vector4.One)]) { Id = "hud", Passes = RenderPass.Overlay });

        var map = ScenePicker.Map(scene, Width, Height);
        Assert.Equal(Width * Height, map.Pixels.Length);
        var seen = new HashSet<string>();
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var single = ScenePicker.Pick(scene, Width, Height, x, y);
            int index = map.Pixels[y * Width + x];
            var layers = index < 0 ? [] : map.Signatures[index].Layers;
            Assert.Equal(Json(single.Layers), Json(layers));
            Assert.Equal(single.Truncated, index >= 0 && map.Signatures[index].Truncated);
            Assert.Equal(Json(single.Hit), Json(index < 0 ? null : map.Signatures[index].Hit));
            if (single.Hit != null) seen.Add(single.Hit.Object.ObjectId);
        }
        Assert.Equal(["cards", "floor", "glass", "hud", "sky"], seen.Order());
        Assert.Throws<ArgumentException>(() => ScenePicker.Map(scene, 1281, 720));
        Assert.Throws<ArgumentOutOfRangeException>(() => ScenePicker.Pick(scene, Width, Height, Width, 0));

        static string Json(object? value) => JsonSerializer.Serialize(value);
    }

    [Fact]
    public void LabelledPoseReportsTheDoorAndKeepsItsLabelWhenItMoves()
    {
        using var file = File.OpenRead(Courtyard());
        var model = Assets.ReadScene(file);
        var pose = model.CreatePose();
        int pivot = model.FindNode("LeafPivot");
        var scene = new Scene();
        pose.AppendTo(scene);
        Assert.Equal(model.Primitives.Select(p => model.Nodes[p.NodeIndex].Name), scene.Batches.Select(b => b.Id));

        pose.Label(pivot, "door");
        pose.SetLocal(pivot, Matrix4x4.CreateRotationY(-1) * pose.GetLocal(pivot));
        scene.Batches.Clear();
        pose.AppendTo(scene);
        var labelled = model.Primitives.Index().Where(p => scene.Batches[p.Index].Id == "door").Select(p => model.Nodes[p.Item.NodeIndex].Name).Distinct();
        Assert.Contains("Door", labelled);
        Assert.DoesNotContain("Casing", labelled);
        Assert.All(model.Primitives.Index().Where(p => scene.Batches[p.Index].Id == "door"),
            p => Assert.NotEqual(0ul, scene.Batches[p.Index].InstanceRevision));

        pose.Label(pivot, null);
        scene.Batches.Clear();
        pose.AppendTo(scene);
        Assert.DoesNotContain(scene.Batches, b => b.Id == "door");
    }

    private static string Courtyard([CallerFilePath] string source = "") =>
        Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "samples", "Threshold", "Assets", "courtyard.glb");
}
