using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SurfaceOverlapTests
{
    private static readonly Vector4 Red = new(.6f, .1f, .1f, 1), Green = new(.1f, .5f, .1f, 1);

    private static Scene Look(params Batch[] batches) => LookFrom(new(0, 4, 8), batches);

    private static Scene LookFrom(Vector3 eye, params Batch[] batches)
    {
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 16f / 9, .1f, 500),
            Lighting = new(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default)
        };
        scene.Batches.AddRange(batches);
        return scene;
    }

    private static Batch Box(string id, Vector3 size, Vector3 at, Vector4 color, float yaw = 0) =>
        new(Geometry.Cube, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at), color)]) { Id = id };

    private static Mesh Sheet(Vector4 color, bool turned = false)
    {
        Vertex V(float x, float z) => new(new(x, 0, z), turned ? -Vector3.UnitY : Vector3.UnitY, color, default);
        return new([V(-1, 1), V(1, 1), V(1, -1), V(-1, -1)], turned ? [0, 2, 1, 0, 3, 2] : [0, 1, 2, 0, 2, 3]);
    }

    private static SurfaceOverlapReport Find(Scene scene) => SurfaceOverlaps.Find(scene, 1280, 720);

    // A floor whose top is at zero, and a rug of the given height above it.
    private static Batch Floor => Box("floor", new(20, 1, 20), new(0, -.5f, 0), Green);
    private static Batch Rug(float top) => Box("rug", new(2, .2f, 1), new(0, top - .1f, 0), Red, .3f);

    [Fact]
    public void NamesBothObjectsThePlaceAndTheWayOut()
    {
        var overlap = Assert.Single(Find(Look(Floor, Rug(0))).Overlaps);
        Assert.Equal(("floor", "rug"), (overlap.First.ObjectId, overlap.Second.ObjectId));
        Assert.Equal([0, 1, 0], overlap.Normal);
        Assert.Equal(.01, overlap.Move);
        Assert.Equal(1, overlap.Count);
        Assert.InRange(overlap.Area, 1.95, 2.01);
        var place = Assert.Single(overlap.Places);
        Assert.True(place.Seen);
        Assert.InRange(place.Pixels, 5_000, 100_000);
        Assert.InRange(place.X, .4, .6);
        Assert.InRange(Math.Abs(place.Position[0]), 0, 1);
        Assert.InRange(Math.Abs(place.Position[1]), 0, 1e-4);
        Assert.Contains("\"rug\" and \"floor\"", overlap.Message);
        Assert.Contains("Move \"rug\" by 0.01 or more along (0, 1, 0)", overlap.Fix);

        // The smaller one moves, whatever the order.
        Assert.Equal("rug", Assert.Single(Find(Look(Rug(0), Floor)).Overlaps).Second.ObjectId);
    }

    [Theory]
    [InlineData(.01f)]
    [InlineData(-.01f)]
    [InlineData(.001f)]
    public void TheAdvisedStepIsEnough(float top) => Assert.Empty(Find(Look(Floor, Rug(top))).Overlaps);

    [Fact]
    public void WarnsInAnAuditWithoutFailingIt()
    {
        var report = GeometryAudit.Inspect(Look(Floor, Rug(0)), 1280, 720);
        Assert.Equal((0, 1), (report.Errors, report.Warnings));
        var issue = Assert.Single(report.Issues);
        Assert.Equal(("overlappingFaces", "warning", 1, 0), (issue.Code, issue.Severity, issue.Draw, issue.Index));
        Assert.Equal(issue.Message, Assert.Single(report.Overlaps).Message);
    }

    [Fact]
    public void WhatStandsOnTheGroundOrTouchesSideBySideIsFine()
    {
        Assert.Empty(Find(Look(Floor, Box("crate", Vector3.One, new(0, .5f, 0), Red), Box("next", Vector3.One, new(1, .5f, 0), Green))).Overlaps);
        // The undersides of two things on the ground, without anything below them.
        Assert.Empty(Find(Look(Box("slab", new(4, 1, 4), new(0, .5f, 0), Green), Box("post", new(1, 3, 1), new(0, 1.5f, 0), Red))).Overlaps);
    }

    [Fact]
    public void FacesInsideASolidAreHiddenForGood()
    {
        Batch[] inner = [Box("a", Vector3.One, new(0, 0, 0), Red), Box("b", new(.5f, 1, .5f), new(0, 0, 0), Green, .2f)];
        Assert.NotEmpty(Find(Look(inner)).Overlaps);
        Assert.Empty(Find(Look([.. inner, Box("rock", new(3, 3, 3), Vector3.Zero, Green)])).Overlaps);
    }

    [Fact]
    public void FindsWhatTheCameraDoesNotSeeNow()
    {
        var overlap = Assert.Single(Find(LookFrom(new(0, 4, -80), Floor, Rug(0), Box("wall", new(30, 30, 1), new(0, 0, -40), Green))).Overlaps);
        Assert.False(overlap.Places[0].Seen);
        Assert.Contains("when the camera sees them", overlap.Message);
    }

    [Fact]
    public void FacesThatLookAlikeMayMeet()
    {
        Assert.Empty(Find(Look(Floor, Rug(0) with { Instances = [Rug(0).Instances[0] with { Color = Green }] })).Overlaps);
        // The same texture in another place shows a seam that jumps.
        var image = new Atlas(2, 1, [255, 255, 255, 255, 0, 0, 0, 255]);
        var textured = Look(Floor, Rug(0) with { Instances = [Rug(0).Instances[0] with { Color = Green }] });
        textured.Texture = image;
        bool mapped = Geometry.Cube.Vertices.Any(v => v.UV != Geometry.Cube.Vertices[0].UV);
        Assert.Equal(mapped ? 1 : 0, Find(textured).Total);
    }

    [Fact]
    public void TheSameTrianglesInOnePlaceKeepOneOrder() =>
        Assert.Empty(Find(Look(Box("base", Vector3.One, Vector3.Zero, Red), Box("coat", Vector3.One, Vector3.Zero, Green))).Overlaps);

    [Fact]
    public void FindsASheetThatLiesWrongSideUp()
    {
        var sheet = new Batch(Sheet(Red, turned: true), [new(Matrix4x4.CreateRotationY(.3f), Vector4.One)]) { Id = "sheet" };
        Assert.Equal("sheet", Assert.Single(Find(Look(Floor, sheet)).Overlaps).Second.ObjectId);
    }

    [Fact]
    public void FindsGlassOnAWallButNotTwoPanesOfGlass()
    {
        var pane = new Batch(Sheet(Red), [new(Matrix4x4.CreateRotationY(.3f), Vector4.One)]) { Id = "pane", Passes = RenderPass.Transparent };
        var other = new Batch(Sheet(Green), [new(Matrix4x4.Identity, Vector4.One)]) { Id = "other", Passes = RenderPass.Transparent };
        Assert.Single(Find(Look(Floor, pane)).Overlaps);
        Assert.Empty(Find(Look(pane, other)).Overlaps);
    }

    [Fact]
    public void FindsTwoBoxesInsideOneMesh()
    {
        Vertex[] vertices = [.. Geometry.Cube.Vertices.Select(v => v with { Color = Red }),
            .. Geometry.Cube.Vertices.Select(v => v with { Position = v.Position * new Vector3(.5f, 1, .5f), Color = Green })];
        int half = Geometry.Cube.Vertices.Length;
        var mesh = new Mesh(vertices, [.. Geometry.Cube.Indices, .. Geometry.Cube.Indices.Select(i => i + (uint)half)]);
        var overlap = Assert.Single(Find(Look(new Batch(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Id = "house" })).Overlaps);
        Assert.StartsWith("Two faces of \"house\"", overlap.Message);
    }

    [Fact]
    public void CountsTheSamePairOnceForAllItsPlaces()
    {
        Instance[] At(Vector3 size, float y, Vector4 color) => [.. Enumerable.Range(0, 20).Select(i =>
            new Instance(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(3 * i - 30, y, 0), color))];
        var scene = Look(new Batch(Geometry.Cube, At(Vector3.One, 0, Red)) { Id = "table" }, new Batch(Geometry.Cube, At(new(.4f, .2f, .4f), .4f, Green)) { Id = "plate" });
        var overlap = Assert.Single(Find(scene).Overlaps);
        Assert.Equal((20, 8), (overlap.Count, overlap.Places.Length));
        Assert.Equal(20 * .16, overlap.Area, 3);
        Assert.True(overlap.Places[0].Pixels >= overlap.Places[1].Pixels);
        Assert.Contains("19 more places", overlap.Message);
        Assert.Equal(2, SurfaceOverlaps.Find(scene, 1280, 720, places: 2).Overlaps[0].Places.Length);
    }

    [Fact]
    public void LeavesSparePartsAndFlatGamesAlone()
    {
        var spares = Enumerable.Range(0, 200).Select(i => new Instance(Matrix4x4.CreateScale(1, 1, .2f + i * .001f), i % 2 == 0 ? Red : Green)).ToArray();
        Assert.Empty(Find(Look(new Batch(Geometry.Cube, spares))).Overlaps);

        // Sprites on one plane, straight in front of the camera: the later one wins.
        var flat = new Scene { ViewProjection = Matrix4x4.CreateOrthographic(8, 5, -1, 1) };
        var upright = Matrix4x4.CreateRotationX(MathF.PI / 2);
        flat.Add(Sheet(Green), upright, Vector4.One);
        flat.Add(Sheet(Red), Matrix4x4.CreateScale(.5f) * upright, Vector4.One);
        Assert.Empty(Find(flat).Overlaps);
    }

    [Fact]
    public void GivesTheSameAnswerTwice()
    {
        var random = new Random(4);
        var scene = Look([.. Enumerable.Range(0, 300).Select(i => Box($"box{i % 40}", new(1, 1 + random.Next(3), 1),
            new(random.Next(12) * .5f - 3, 0, random.Next(12) * .5f - 3), new(random.NextSingle(), random.NextSingle(), .3f, 1)))]);
        var first = Find(scene);
        Assert.True(first.Total > 16 && first.Overlaps.Length == 16);
        Assert.Equal(first.Overlaps.Select(o => (o.Message, o.Area)), Find(scene).Overlaps.Select(o => (o.Message, o.Area)));
    }
}
