using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class GeometryAuditTests
{
    private static readonly Instance Unit = new(Matrix4x4.Identity, Vector4.One);
    private static Vertex V(float x, float y, float z = .5f) =>
        new(new(x, y, z), Vector3.UnitZ, Vector4.One, Vector2.Zero);

    private static Mesh Triangle(float side = 1) =>
        new([V(0, 0), V(side, 0), V(0, side)], [0, 1, 2]);

    private static Batch Copies(int count, float side = .25f) =>
        new(Triangle(side), Enumerable.Repeat(Unit, count).ToArray());

    private static GeometryReport Inspect(params Batch[] batches)
    {
        var scene = new Scene();
        scene.Batches.AddRange(batches);
        return GeometryAudit.Inspect(scene, 8, 8);
    }

    [Fact]
    public void ParticleSlotsContainSimulationDataAndAreNeverProjectedAsMatrices()
    {
        var emitter = new ParticleEmitter(new ParticleEffect { Capacity = 8, Bursts = [new(0, 2)] },
            23, Vector3.One, 0);
        emitter.Advance(.1f);
        var report = Inspect(emitter.Batch);
        Assert.Empty(report.Issues);
        Assert.Equal(16, report.Triangles);
        Assert.Equal(0, report.ProjectedPixels);

        var bad = emitter.Batch with { Instances = [new(Matrix4x4.CreateTranslation(float.NaN, 1, 1), Vector4.One)] };
        Assert.Equal("invalidParticle", Assert.Single(Inspect(bad).Issues).Code);
    }

    [Fact]
    public void HudShapesPackTheirCornersAndAreNeverCheckedAsMatrices()
    {
        // A round panel without a border has a zero determinant when its data is read as a matrix.
        var hud = new Hud();
        hud.Begin(16 / 9f);
        hud.Panel(new(10, 10, 2.5f, 2.5f), new(Vector4.One, Radius: 1.25f));
        var scene = new Scene();
        hud.AppendTo(scene);
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Empty(report.Issues);
        Assert.Equal(2, report.Triangles);

        var bad = Assert.Single(scene.Batches) with { Instances = [new(Matrix4x4.CreateTranslation(float.NaN, 1, 1), Vector4.One)] };
        Assert.Equal("invalidTransform", Assert.Single(Inspect(bad).Issues).Code);
    }

    [Fact]
    public void RequiresSceneAndPositiveViewport()
    {
        Assert.Throws<ArgumentNullException>(() => GeometryAudit.Inspect(null!, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => GeometryAudit.Inspect(new(), -1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => GeometryAudit.Inspect(new(), 1, 0));
        Assert.Empty(Inspect().Issues);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    [InlineData(-1, -1)]
    public void FrustumBoundaryClipsToAQuadrantRegardlessOfWinding(int x, int y)
    {
        // Both legs extend twice as far as the edge of the viewport.
        var mesh = new Mesh([V(0, 0), V(2 * x, 0), V(0, 2 * y)], [0, 1, 2]);
        var report = Inspect(new Batch(mesh, [Unit]));
        Assert.Equal(16, report.ProjectedPixels);
        Assert.Equal(0, report.FullyVisibleTriangles);
        Assert.Equal(0, report.SubpixelTriangles);
        Assert.Empty(report.Issues);
    }

    [Theory]
    [InlineData(-.5f)]
    [InlineData(1.5f)]
    public void DepthClipRemovesOneQuarterWithoutCountingAPartialTriangleAsTiny(float z)
    {
        var mesh = new Mesh([V(0, 0, z), V(1, 0), V(0, 1)], [0, 1, 2]);
        var report = Inspect(new Batch(mesh, [Unit, new(Matrix4x4.CreateScale(.25f, .25f, 1), Vector4.One)]));
        Assert.Equal(6 + .375, report.ProjectedPixels);
        Assert.Equal(0, report.FullyVisibleTriangles);
        Assert.Equal(0, report.SubpixelTriangles);
    }

    [Fact]
    public void TriangleCrossingTheEyeClipsBeforePerspectiveDivision()
    {
        // w = -z, depth = -.5z - .25. At z = -.5, the near plane cuts the two
        // sides to a projected trapezoid of height 1 and widths 4 and 6 pixels.
        var scene = new Scene { ViewProjection = Matrix4x4.Identity with { M33 = -.5f, M34 = -1, M43 = -.25f, M44 = 0 } };
        var mesh = new Mesh([V(-.5f, -.5f, -1), V(.5f, -.5f, -1), V(0, 1, 1)], [0, 1, 2]);
        scene.Add(mesh, [Unit, new(Matrix4x4.CreateTranslation(0, 0, 2), Vector4.One)]);
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(5, report.ProjectedPixels);
        Assert.Equal(2, report.Triangles);
        Assert.Equal(0, report.FullyVisibleTriangles);
        Assert.Empty(report.Issues);
    }

    [Fact]
    public void OnePixelIsNotSubpixelAndScaleChangesWithViewport()
    {
        var scene = new Scene();
        scene.Batches.Add(Copies(32));
        var small = GeometryAudit.Inspect(scene, 8, 8);
        var large = GeometryAudit.Inspect(scene, 16, 8);
        Assert.Equal(16, small.ProjectedPixels);
        Assert.Equal(32, small.SubpixelTriangles);
        Assert.Single(small.Candidates);
        Assert.Equal(32, large.ProjectedPixels);
        Assert.Equal(32, large.FullyVisibleTriangles);
        Assert.Equal(0, large.SubpixelTriangles);
        Assert.Empty(large.Candidates);
    }

    [Fact]
    public void CountsHiddenAndShadowStorageOnceButOnlyProjectsCameraAndOverlayPasses()
    {
        var scene = new Scene { ViewProjection = Matrix4x4.CreateTranslation(3, 0, 0), Lighting = new Lighting() };
        var draw = Copies(1, 1);
        scene.Batches.Add(draw with { Passes = RenderPass.None });
        scene.Batches.Add(Copies(1) with { Passes = RenderPass.Shadow });
        scene.Batches.Add(draw with { Passes = RenderPass.Transparent | RenderPass.Shadow });
        scene.Batches.Add(draw with { Passes = RenderPass.Overlay });
        scene.Add(Triangle(), []);
        RenderGraph.ForScene(scene);
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(5, report.BatchCount);
        Assert.Equal(2, report.Triangles);
        Assert.Equal(2 * (3 * 48 + 3 * 4 + 80), report.Bytes);
        Assert.Equal([2, 3], report.Draws.Select(d => d.Draw));
        Assert.Equal([0d, 8d], report.Draws.Select(d => d.ProjectedPixels));
        Assert.Empty(report.Issues);
    }

    [Fact]
    public void CombinedWorldAndHudBatchContributesToBothViews()
    {
        var scene = new Scene { ViewProjection = Matrix4x4.CreateScale(.5f) };
        scene.Batches.Add(Copies(1, 1) with { Passes = RenderPass.Color | RenderPass.Overlay });
        RenderGraph.ForScene(scene);
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(2, report.Triangles);
        Assert.Equal(2, report.FullyVisibleTriangles);
        Assert.Equal(2 + 8, report.ProjectedPixels);
        Assert.Equal(3 * 48 + 3 * 4 + 80, report.Bytes);
        Assert.All(report.Draws, d => Assert.Equal(0, d.Draw));
        Assert.Equal([false, true], report.Draws.Select(d => d.Overlay));
        Assert.Equal([2d, 8d], report.Draws.Select(d => d.ProjectedPixels));
    }

    [Fact]
    public void InvalidPassMaskYieldsAnIssueWithoutHidingTheNextValidSuggestion()
    {
        var bad = Copies(64) with { Passes = RenderPass.Transparent | RenderPass.Color };
        var report = Inspect(bad, Copies(32));
        var issue = Assert.Single(report.Issues);
        Assert.Equal("invalidPasses", issue.Code);
        Assert.Equal(0, issue.Draw);
        Assert.Equal(1, Assert.Single(report.Candidates).Draw);
    }

    [Fact]
    public void SkyUsesFarDepthAndNeitherSkyNorHudOffersSimplification()
    {
        var scene = new Scene { Lighting = new Lighting() };
        var batch = Copies(32);
        var sky = new Mesh(batch.Mesh.Vertices.Select(v => v with { Position = v.Position with { Z = 2 } }).ToArray(),
            batch.Mesh.Indices) { Surface = Surface.Sky };
        scene.Batches.Add(batch with { Mesh = sky });
        scene.Batches.Add(batch with { Passes = RenderPass.Overlay });
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(64, report.SubpixelTriangles);
        Assert.Empty(report.Candidates);
        Assert.Empty(report.Issues);
    }

    [Fact]
    public void MappedGeometryAndLiveInstancesShareStorageAndKeepRevisionOwnership()
    {
        var scene = new Scene { Lighting = new Lighting() };
        var triangle = Triangle();
        var mesh = new Mesh(triangle.Vertices, triangle.Indices)
        {
            Material = new PbrMaterial(Vector4.One, .2f, .6f),
            Maps = new(BaseColor: new(Atlas.White, 1)), Uv1 = new Vector2[3]
        };
        var moving = new DynamicInstances([Unit]);
        scene.Batches.Add(moving.Bind(mesh));
        scene.Batches.Add(moving.Bind(mesh));
        RenderGraph.ForScene(scene);
        var first = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(3 * (48 + 8) + 3 * 4 + 80, first.Bytes);
        Assert.All(first.Draws, d => Assert.Equal(first.Bytes, d.Bytes));
        Assert.Equal(16, first.ProjectedPixels);
        Assert.Equal(1UL, moving.Revision);
        moving[0] = Unit with { Model = Matrix4x4.CreateScale(.5f) };
        var second = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(4, second.ProjectedPixels);
        Assert.Equal(2UL, moving.Revision);
        Assert.Equal(0UL, mesh.VertexRevision);
        Assert.Empty(second.Issues);
    }

    [Fact]
    public void OnlyLitGeometryRequiresNormalsAndNonsingularDepth()
    {
        var mesh = Triangle();
        mesh.Vertices[1] = mesh.Vertices[1] with { Normal = Vector3.Zero };
        var scene = new Scene();
        scene.Add(mesh, Matrix4x4.CreateScale(1, 1, 0), Vector4.One);
        Assert.Empty(GeometryAudit.Inspect(scene, 8, 8).Issues);
        scene.Lighting = new Lighting();
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Equal(2, report.Errors);
        Assert.Contains(report.Issues, i => i.Code == "invalidNormal" && i.Index == 1);
        Assert.Contains(report.Issues, i => i.Code == "invalidTransform" && i.Index == 0);
    }

    [Fact]
    public void CorruptInputsIdentifyTheFirstBadElementAndRemainSerializable()
    {
        var mesh = Triangle();
        mesh.Vertices[0] = mesh.Vertices[0] with { Color = new(float.NaN), UV = new(float.PositiveInfinity) };
        mesh.Vertices[1] = mesh.Vertices[1] with { Normal = new(float.NaN), Position = new(float.NegativeInfinity) };
        var bad = new Mesh(mesh.Vertices, [0, 1, 2, 1, 4, uint.MaxValue, 1]);
        var report = Inspect(default(Batch), new(bad, [Unit, Unit with { Color = new(float.NaN) }]));
        Assert.Equal(9, report.Errors);
        Assert.Contains(report.Issues, i => i.Code == "missingBuffer" && i.Draw == 0);
        Assert.Contains(report.Issues, i => i.Code == "invalidIndex" && i.Index == 4);
        Assert.Contains(report.Issues, i => i.Code == "incompleteTriangle" && i.Index == 6);
        Assert.Contains(report.Issues, i => i.Code == "invalidProjection" && i.Index == 0);
        Assert.Contains(report.Issues, i => i.Code == "invalidTint" && i.Index == 1);
        Assert.All(report.Issues, i => Assert.False(string.IsNullOrWhiteSpace(i.Fix)));
        Assert.Equal(0, report.ProjectedPixels);
        JsonSerializer.Serialize(report);
    }

    [Fact]
    public void BrokenMaterialAndSceneReportSlotAndBatchEvenWithoutAUsableCamera()
    {
        var scene = new Scene { Lighting = new Lighting(), Texture = new Atlas(1, 1, [0]), ViewProjection = default };
        var mesh = new Mesh(Triangle().Vertices, [0, 1, 2])
        {
            Material = new PbrMaterial(Vector4.One, 0, .5f),
            Maps = new(Emissive: new(null!)), Uv1 = [new(float.NaN)]
        };
        scene.Add(mesh, [Unit]);
        var report = GeometryAudit.Inspect(scene, 8, 8);
        Assert.Contains(report.Issues, i => i.Code == "invalidCamera" && i.Draw == -1);
        Assert.Contains(report.Issues, i => i.Code == "invalidAtlas" && i.Draw == -1);
        Assert.Contains(report.Issues, i => i.Code == "invalidTexture" && i.Draw == 0 && i.Index == 4);
        Assert.Contains(report.Issues, i => i.Code == "invalidUv1" && i.Draw == 0);
        Assert.Contains(report.Issues, i => i.Code == "invalidUv" && i.Index == 0);
    }

    [Fact]
    public void DegeneratesAndLongNormalsWarnOncePerDraw()
    {
        var mesh = new Mesh([V(0, 0), V(1, 0), V(2, 0) with { Normal = Vector3.UnitY * 2 }], [0, 1, 2, 2, 2, 2]);
        var report = Inspect(new Batch(mesh, [Unit]));
        Assert.Equal(0, report.Errors);
        Assert.Equal(2, report.Warnings);
        Assert.All(report.Issues, i => Assert.Equal("warning", i.Severity));
        Assert.Contains(report.Issues, i => i.Code == "degenerateTriangle" && i.Index == 0);
        Assert.Contains(report.Issues, i => i.Code == "normalLength" && i.Index == 2);
        Assert.Equal(0, report.FullyVisibleTriangles);
    }

    [Fact]
    public void SuggestionsRequireValidDrawsWithAtLeastThirtyTwoTinyTrianglesAndOneQuarterCoverage()
    {
        var exact = Copies(32);
        var large = Unit with { Model = Matrix4x4.CreateScale(2, 2, 1) };
        var mixed = exact with { Instances = [.. exact.Instances, .. Enumerable.Repeat(large, 96)] };
        var invalid = Copies(128);
        invalid.Mesh.Vertices[0] = invalid.Mesh.Vertices[0] with { Color = new(float.NaN) };
        var report = Inspect(Copies(31), mixed, mixed with { Instances = [.. mixed.Instances, large] }, invalid);
        var suggestion = Assert.Single(report.Candidates);
        Assert.Equal(1, suggestion.Draw);
        Assert.Equal(128, suggestion.FullyVisibleTriangles);
        Assert.Equal(32, suggestion.SubpixelTriangles);
        Assert.False(string.IsNullOrWhiteSpace(suggestion.Fix));
    }

    [Fact]
    public void RankingUsesTinyCountThenTotalTrianglesThenBytesThenOriginalIndex()
    {
        var a = Copies(32);
        var b = a with { Instances = [.. a.Instances, Unit with { Model = Matrix4x4.CreateTranslation(5, 0, 0) }] };
        var c = b with { Mesh = new Mesh([.. b.Mesh.Vertices, V(0, 0)], b.Mesh.Indices) };
        var report = Inspect(a, b, c, a, Copies(33));
        Assert.Equal([4, 2, 1, 0, 3], report.Candidates.Select(c => c.Draw));
        Assert.Equal([33L, 32, 32, 32, 32], report.Candidates.Select(c => c.SubpixelTriangles));
    }

    [Fact]
    public void OutputCapsPreserveTotalsAndCanRankADrawBeyondTheReturnedRows()
    {
        var draws = Enumerable.Repeat(Copies(32), 65).Append(Copies(128)).ToArray();
        var report = Inspect(draws);
        Assert.True(report.Truncated);
        Assert.False(report.Incomplete);
        Assert.Equal(66, report.InspectedDraws);
        Assert.Equal(64, report.Draws.Length);
        Assert.Equal(16, report.Candidates.Length);
        Assert.Equal(65, report.Candidates[0].Draw);
        Assert.Equal(65 * 32 + 128, report.Triangles);
        var invalid = Inspect(new Batch[33]);
        Assert.True(invalid.Truncated);
        Assert.False(invalid.Incomplete);
        Assert.Equal(33, invalid.Errors);
        Assert.Equal(32, invalid.Issues.Length);
    }

    [Fact]
    public void EarlyWarningsCannotHideTheFirstErrorBeyondTheIssueCap()
    {
        var flat = new Mesh(Triangle().Vertices, [0, 0, 0]);
        var warnings = Enumerable.Repeat(new Batch(flat, [Unit]), 32);
        var report = Inspect(warnings.Append(default(Batch)).ToArray());
        Assert.True(report.Truncated);
        Assert.Equal(32, report.Warnings);
        Assert.Equal(1, report.Errors);
        Assert.Equal(32, report.Issues.Length);
        Assert.Contains(report.Issues, i => i.Draw == 32 && i.Code == "missingBuffer" && i.Severity == "error");
    }

    [Fact]
    public void WorkLimitRejectsAHugeInstanceProductBeforeIterationAndKeepsEarlierResults()
    {
        var mesh = new Mesh(Triangle().Vertices, new uint[3 * 50_000]);
        var report = Inspect(Copies(1), new(mesh, new Instance[50_000]), Copies(2));
        Assert.True(report.Incomplete);
        Assert.False(report.Truncated);
        Assert.Equal(1, report.Triangles);
        var issue = Assert.Single(report.Issues);
        Assert.Equal("scanLimit", issue.Code);
        Assert.Equal(1, issue.Draw);
    }

    [Fact]
    public void EmptyBatchesAreBoundedEvenWhenNoTrianglesAreSubmitted()
    {
        var empty = new Batch(Triangle(), []);
        var report = Inspect(Enumerable.Repeat(empty, 16_385).ToArray());
        Assert.True(report.Incomplete);
        Assert.Equal(16_384, Assert.Single(report.Issues).Draw);
        Assert.Empty(report.Draws);
    }
}
