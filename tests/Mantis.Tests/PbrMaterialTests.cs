using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class PbrMaterialTests
{
    private static readonly PbrMaterial Copper = new(new(.9f, .45f, .3f, 1), 1, .2f);
    private static readonly Instance[] Objects = [new(Matrix4x4.Identity, Vector4.One)];
    private static Mesh Box(PbrMaterial material, Surface surface = Surface.Standard) =>
        new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = material, Surface = surface };

    private static Scene Build(PbrMaterial material, RenderPass pass = RenderPass.Both)
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.Add(new(Box(material), Objects) { Passes = pass });
        return scene;
    }

    [Fact]
    public void ReusingValidatedFactorsStillChecksTheCurrentSceneAndBatch()
    {
        var scene = Build(Copper);
        var batch = scene.Batches[0];
        RenderGraph.ForScene(scene);
        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Lighting = new Lighting();
        scene.Batches.Add(batch with { Passes = RenderPass.Overlay });
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Batches.RemoveAt(1);
        scene.Batches[0] = batch with { Data = new Vector4[2] };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Batches[0] = batch;
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Opaque));

        var invalid = Build(Copper with { Metallic = 2 });
        for (int i = 0; i < 2; i++)
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(invalid));
    }

    [Fact]
    public void PackedRegionValidityFollowsTheCurrentAtlasSize()
    {
        var scene = Build(Copper with { Region = new(0, 0, .5f, 1) });
        var wide = new Atlas(8, 4, new byte[128]);
        scene.Texture = wide;
        RenderGraph.ForScene(scene);
        scene.Texture = new Atlas(6, 4, new byte[96]);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        scene.Texture = new Atlas(8, 3, new byte[96]);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        scene.Texture = new Atlas(8, 8, new byte[256]);
        RenderGraph.ForScene(scene);
        scene.Texture = wide;
        RenderGraph.ForScene(scene);

        var empty = Build(Copper with { Region = new(0, 0, 1, 1) });
        empty.Texture = new Atlas(0, 0, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(empty));
    }

    [Fact]
    public void TranslucencyStaysBetweenZeroAndOne()
    {
        RenderGraph.ForScene(Build(Copper with { Translucency = new(1, .5f, 0), TranslucencyDepth = 2 }));
        foreach (var bad in new[] { new Vector3(1.1f, 0, 0), new(0, -.1f, 0), new(0, 0, float.NaN) })
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(Build(Copper with { Translucency = bad })));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(Build(Copper with { TranslucencyDepth = -1 })));

        // A surface prepared before the setting existed would ignore it.
        var old = new SurfaceShader("leaf", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}");
        var scene = Build(Copper);
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = old.CreateMaterial(Copper with { Translucency = Vector3.One }) }, Objects));
        Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
    }

    [Fact]
    public void SkinAndHairNeedValidDepthsAndExcludeEachOther()
    {
        var skin = new PbrMaterial(new(.8f, .5f, .4f, 1), 0, .4f) { Scatter = new(.5f, .2f, .1f), ScatterDepth = .006f };
        var hair = new PbrMaterial(new(.2f, .1f, .05f, 1), 0, .3f) { Hair = new HairShading() };
        RenderGraph.ForScene(Build(skin));
        RenderGraph.ForScene(Build(hair));
        PbrMaterial[] outside =
        [
            skin with { Scatter = new(1.1f, 0, 0) }, skin with { Scatter = new(0, float.NaN, 0) }, skin with { ScatterDepth = 0 },
            skin with { ScatterDepth = -1 }, skin with { ScatterDepth = float.PositiveInfinity }, hair with { Hair = new(Depth: 0) },
            hair with { Hair = new(Backlight: -1) }, hair with { Hair = new(Lean: .4f) }, hair with { Hair = new(Lean: float.NaN) }
        ];
        foreach (var bad in outside)
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(Build(bad)));
        foreach (var bad in new[] { hair with { Metallic = .5f }, skin with { Hair = new HairShading() } })
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(bad)));

        // A surface prepared before the settings existed would ignore them.
        var old = new SurfaceShader("face", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}");
        foreach (var factors in new[] { skin, hair })
        {
            var scene = Build(Copper);
            scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = old.CreateMaterial(factors) }, Objects));
            Assert.Contains("mantis prepare", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
        }
    }

    [Fact]
    public void AClearCoatCoversAnySurfaceButHair()
    {
        var paint = Copper with { ClearCoat = .8f, ClearCoatRoughness = .1f };
        RenderGraph.ForScene(Build(paint));
        Assert.NotEqual(Copper, paint);
        Assert.NotEqual(paint, paint with { ClearCoatRoughness = .2f });
        Assert.NotEqual(Copper.GetHashCode(), paint.GetHashCode());
        // It shares a vector of the draw with hair, which older surfaces read as no hair.
        Assert.Equal(new Vector4(.8f, .1f, 0, -1), paint.LayerUniform);
        Assert.Equal(Vector4.Zero, (Copper with { ClearCoatRoughness = .5f }).LayerUniform);
        foreach (var bad in new[] { paint with { ClearCoat = 1.1f }, paint with { ClearCoat = float.NaN }, paint with { ClearCoatRoughness = -.1f } })
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(Build(bad)));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new PbrMaterial(Vector4.One, 0, .3f) { Hair = new HairShading(), ClearCoat = 1 })));

        var old = new SurfaceShader("paint", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}");
        var scene = Build(Copper);
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = old.CreateMaterial(paint) }, Objects));
        Assert.Contains("PbrMaterial.ClearCoat", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
    }

    [Fact]
    public void BrowserAndNativeUniformsPackFiveContiguousVec4s()
    {
        var material = Copper with
        {
            Emissive = new(.1f, .2f, .3f), NormalScale = .4f, OcclusionStrength = .5f,
            Region = new(.25f, .5f, .75f, .5f)
        };
        var uniforms = material.Uniforms;
        var words = MemoryMarshal.Cast<PbrUniforms, float>(new[] { uniforms }.AsSpan());
        // The fifth vector carries mapped transmission and stays zero for factor materials.
        Assert.Equal(new float[] { .9f, .45f, .3f, 1, .1f, .2f, .3f, .4f, 1, .2f, .5f, 1, .25f, .5f, .75f, .5f, 0, 0, 0, 0 },
            words.ToArray());
        Assert.Equal(0, Copper.Uniforms.Factors.W);
        Assert.Equal(Vector4.Zero, Copper.Uniforms.Region);
        Assert.False(Enum.IsDefined((Surface)PbrMaterial.ShaderId));
    }

    [Fact]
    public void RejectInvalidFactorsAndRegionsBeforeOpeningADevice()
    {
        PbrMaterial[] invalid =
        [
            Copper with { BaseColor = new(1, -1, 1, 1) }, Copper with { BaseColor = new(float.NaN) },
            Copper with { Metallic = 1.01f }, Copper with { Roughness = float.NaN },
            Copper with { NormalScale = -1 }, Copper with { Emissive = new(float.PositiveInfinity) },
            Copper with { OcclusionStrength = -.5f }, Copper with { Region = new(float.NaN) },
            Copper with { Region = new(0, 0, .25f, 1) }, // Odd texel width.
            Copper with { Region = new(.01f, 0, .5f, 1) }, // Partial texel.
            Copper with { Region = new(.75f, 0, .5f, 1) } // Out of bounds.
        ];
        foreach (var material in invalid)
        {
            var scene = Build(material);
            scene.Texture = new(4, 4, new byte[64]);
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void MaterialNeedsLitWorldAndCannotBeSpoofedByLegacySurface()
    {
        var scene = Build(Copper);
        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene = Build(Copper, RenderPass.Overlay);
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene = Build(Copper);
        scene.Batches.Add(new(Box(Copper, Surface.Water), Objects));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Batches.Clear();
        scene.Add(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = (Surface)8 }, Objects);
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void PackedMapsFitNonPowerOfTwoSizesAndPreserveTransparentPass()
    {
        var packed = PbrAtlas.Pack(new PbrMaps(BaseColor: new Atlas(3, 5, new byte[60])),
            new PbrMaps(Orm: new Atlas(7, 11, new byte[308])));
        foreach (var region in packed.Regions)
        {
            var scene = Build(Copper with { Region = region }, RenderPass.Transparent);
            scene.Texture = packed.Texture;
            Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Transparent));
            scene.Texture = Atlas.White;
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void ChangingLevelOfDetailCannotSilentlyChangeMaterials()
    {
        Batch full = new(Box(Copper), Objects);
        _ = new LodGroup(full, Box(Copper), 5);
        Assert.Throws<ArgumentException>(() => new LodGroup(full, Box(Copper with { Metallic = 0 }), 5));
        Assert.Throws<ArgumentException>(() => new LodGroup(full, Geometry.Cube, 5));
    }
}
