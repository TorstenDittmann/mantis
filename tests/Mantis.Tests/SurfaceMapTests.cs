using Mantis.Rendering;
using System.Numerics;
using Xunit;

namespace Mantis.Tests;

public sealed class SurfaceMapTests
{
    private static readonly PbrMaterial Paint = new(Vector4.One, .3f, .6f);
    private static readonly TextureMap White = new(Atlas.White);

    private static Scene Build(SurfaceMaps maps, RenderPass passes = RenderPass.Both,
        bool uv = true, PbrMaterial? material = null)
    {
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Maps = maps, Material = material ?? Paint,
            Uv1 = uv ? new Vector2[Geometry.Cube.Vertices.Length] : null
        };
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.Add(new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = passes });
        return scene;
    }

    [Fact]
    public void IndependentSamplersAndCoordinatesArePackedInSlotOrder()
    {
        var second = White with { TexCoord = 1, WrapS = 33071, WrapT = 33648, MinFilter = 9728 };
        var maps = new SurfaceMaps(White, second, null, White, second, AlphaMode.Mask, .23f, true);
        RenderGraph.ForScene(Build(maps));
        var packed = maps.Uniforms(Paint);
        Assert.Equal(new Vector4(27, 18, .23f, 5), packed.Region);
        Assert.Equal(Paint.Uniforms with { Region = packed.Region }, packed);
        Assert.Equal(new TextureMap?[] { White, second, null, White, second }, Enumerable.Range(0, 5).Select(i => maps[i]));
        Assert.Throws<ArgumentOutOfRangeException>(() => maps[5]);
    }

    [Theory]
    [InlineData(9728)]
    [InlineData(9729)]
    [InlineData(9984)]
    [InlineData(9985)]
    [InlineData(9986)]
    [InlineData(9987)]
    public void AllGltfMinificationModesAreAccepted(int filter) =>
        RenderGraph.ForScene(Build(new(White with { MinFilter = filter })));

    [Fact]
    public void InvalidSamplersImagesAndAlphaAreRejectedBeforeEitherHostDraws()
    {
        TextureMap[] invalid = [White with { TexCoord = -1 }, White with { TexCoord = 2 },
            White with { WrapS = 0 }, White with { WrapT = 4 }, White with { MagFilter = 9984 },
            White with { MinFilter = 9983 }, White with { MinFilter = 9988 },
            White with { Image = new(0, 1, []) }, White with { Image = new(2, 1, [0, 0, 0, 0]) }];
        foreach (var map in invalid)
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(Emissive: map))));
        foreach (var cutoff in new[] { float.NaN, float.PositiveInfinity, -.1f })
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(Cutoff: cutoff))));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(Alpha: (AlphaMode)3))));
    }

    [Fact]
    public void MappedMaterialsNeedMatchingUv1AndLitUnpackedPbr()
    {
        var scene = Build(new(White));
        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(White), uv: false)));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(White),
            material: Paint with { Region = new(0, 0, 1, 1) })));
        var mesh = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Maps = new(), Uv1 = [] };
        scene = new Scene { Lighting = new Lighting() };
        scene.Add(mesh, Matrix4x4.Identity, Vector4.One);
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Theory]
    [InlineData(AlphaMode.Blend, RenderPass.Both)]
    [InlineData(AlphaMode.Blend, RenderPass.Shadow)]
    [InlineData(AlphaMode.Blend, RenderPass.Shadow | RenderPass.Transparent)]
    [InlineData(AlphaMode.Mask, RenderPass.Transparent)]
    [InlineData(AlphaMode.Opaque, RenderPass.Transparent)]
    [InlineData(AlphaMode.Opaque, RenderPass.Overlay)]
    public void RejectMismatchedPasses(AlphaMode mode, RenderPass passes) =>
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(Build(new(Alpha: mode), passes)));

    [Fact]
    public void BlendedMaterialsMayBeHiddenOrDrawnAfterOpaqueGeometry()
    {
        var maps = new SurfaceMaps(Alpha: AlphaMode.Blend);
        Assert.True(RenderGraph.ForScene(Build(maps, RenderPass.Transparent)).Has(FrameStage.Transparent));
        Assert.False(RenderGraph.ForScene(Build(maps, RenderPass.None)).Has(FrameStage.Transparent));
    }
}
