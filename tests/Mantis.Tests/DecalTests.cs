using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class DecalTests
{
    private static readonly TextureMap Sheet = new(new Atlas(2, 2, [90, 70, 50, 255, 40, 30, 20, 200, 40, 30, 20, 200, 90, 70, 50, 255]));
    private static readonly DecalMaterial Grime = new(new PbrMaterial(new(1, 1, 1, .8f), 0, .9f),
        new SurfaceMaps(Sheet, Alpha: AlphaMode.Blend)) { Offset = 0 };

    private static Scene Lit(params Batch[] batches)
    {
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.AddRange(batches);
        return scene;
    }

    private static Batch Wall(string id, Matrix4x4 model) =>
        new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new(new(.6f, .6f, .6f, 1), 0, .8f) },
            [new(model, Vector4.One)]) { Id = id };

    private static float UvArea(Mesh mesh)
    {
        float sum = 0;
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            Vector2 a = mesh.Vertices[mesh.Indices[i]].UV, b = mesh.Vertices[mesh.Indices[i + 1]].UV,
                c = mesh.Vertices[mesh.Indices[i + 2]].UV;
            sum += MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)) / 2;
        }
        return sum;
    }

    [Fact]
    public void BoxMapsTheUnitCubeAroundTheCenterWithTheImageUpright()
    {
        var wall = new DecalBox(new(1, 2, 3), Vector3.UnitZ, new(2, 1, .5f)).World;
        Assert.Equal(new Vector3(2, 2.5f, 3.25f), Vector3.Transform(new(.5f, .5f, .5f), wall));
        // On a floor the top of the image faces -Z. A quarter turn about the normal moves it to -X.
        var floor = new DecalBox(Vector3.Zero, Vector3.UnitY, Vector3.One).World;
        Assert.True(Vector3.Distance(-Vector3.UnitZ, Vector3.TransformNormal(Vector3.UnitY, floor)) < 1e-6f);
        var turned = new DecalBox(Vector3.Zero, Vector3.UnitY, Vector3.One, MathF.PI / 2).World;
        Assert.True(Vector3.Distance(-Vector3.UnitX, Vector3.TransformNormal(Vector3.UnitY, turned)) < 1e-6f);
        Assert.Throws<ArgumentException>(() => new DecalBox(Vector3.Zero, Vector3.Zero, Vector3.One).World);
        Assert.Throws<ArgumentException>(() => new DecalBox(Vector3.Zero, Vector3.UnitZ, new(1, 0, 1)).World);
    }

    [Fact]
    public void DecalWrapsACornerWithoutCracksOrGaps()
    {
        // A two-meter cube. The box straddles the vertical edge at x = z = 1 and faces it at 45 degrees.
        var model = Matrix4x4.CreateScale(2);
        var normal = Vector3.Normalize(new(1, 0, 1));
        var mesh = DecalProjector.Project(Geometry.Cube, model, new(new(1, 0, 1), normal, new(1, 1, 2)), Grime)!;
        Assert.NotNull(mesh);
        Assert.Equal(mesh.Vertices.Length, mesh.Uv1!.Length);
        var onX = mesh.Vertices.Where(v => v.Normal == Vector3.UnitX).ToArray();
        var onZ = mesh.Vertices.Where(v => v.Normal == Vector3.UnitZ).ToArray();
        Assert.Equal(mesh.Vertices.Length, onX.Length + onZ.Length);
        Assert.NotEmpty(onX);
        Assert.NotEmpty(onZ);
        // Both faces cut the shared edge at the same points with the same image coordinates.
        var seamX = onX.Where(v => v.Position.Z == .5f).Select(v => (v.Position, v.UV)).Distinct().OrderBy(v => v.Position.Y).ToArray();
        var seamZ = onZ.Where(v => v.Position.X == .5f).Select(v => (v.Position, v.UV)).Distinct().OrderBy(v => v.Position.Y).ToArray();
        Assert.Equal(2, seamX.Length);
        Assert.Equal(seamX, seamZ);
        Assert.Equal(.5f, seamX[0].UV.X, 5);
        // The two faces cover the whole image exactly once, at full opacity on both sides.
        Assert.Equal(1, UvArea(mesh), 4);
        Assert.All(mesh.Vertices, v => Assert.Equal(1, v.Color.W, 4));
        // Vertices stay in the cube's own space, so the decal draws with the cube's model matrix.
        Assert.All(mesh.Vertices, v => Assert.InRange(MathF.Max(MathF.Abs(v.Position.X), MathF.Abs(v.Position.Z)), .5f - 1e-6f, .5f + 1e-6f));
        Assert.Same(Grime.Factors.GetType(), mesh.Material!.Value.GetType());
        Assert.Same(Grime.Maps, mesh.Maps);
    }

    [Fact]
    public void FacesTurnedAwayFromTheProjectorFadeOrAreSkipped()
    {
        // Straight onto the +Z face beside the edge. The +X face is edge-on and the back face is skipped.
        var mesh = DecalProjector.Project(Geometry.Cube, Matrix4x4.Identity,
            new(new(.4f, 0, .5f), Vector3.UnitZ, new(.6f, .6f, 2)), Grime)!;
        Assert.All(mesh.Vertices, v => Assert.Equal(Vector3.UnitZ, v.Normal));
        // Only the two thirds over the face remain, clipped at the edge.
        Assert.Equal(2 / 3f, UvArea(mesh), 4);
        // A plate turned 80 and 60 degrees from the projector is partly transparent, and at 85 it is skipped.
        Vertex Corner(float x, float y) => new(new(x, y, 0), Vector3.UnitZ, Vector4.One, default);
        var plate = new Mesh([Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1)], [0, 1, 2, 0, 2, 3]);
        foreach (var degrees in new[] { 85f, 80f, 60f, 0f })
        {
            var tilted = DecalProjector.Project(plate, Matrix4x4.CreateRotationX(degrees * MathF.PI / 180),
                new(Vector3.Zero, Vector3.UnitZ, new(.2f, .2f, 1)), Grime with { DepthFade = 0 });
            float cosine = MathF.Cos(degrees * MathF.PI / 180), t = Math.Clamp((cosine - .1f) / .25f, 0, 1);
            if (cosine <= .1f) { Assert.Null(tilted); continue; }
            Assert.All(tilted!.Vertices, v => Assert.Equal(t * t * (3 - 2 * t), v.Color.W, 4));
        }
        // A box that ends before the surface draws nothing.
        Assert.Null(DecalProjector.Project(Geometry.Cube, Matrix4x4.Identity, new(new(0, 0, 2), Vector3.UnitZ, Vector3.One), Grime));
    }

    [Fact]
    public void OffsetLiftsEveryVertexTowardTheProjector()
    {
        var model = Matrix4x4.CreateScale(4, 2, 1) * Matrix4x4.CreateRotationY(.3f) * Matrix4x4.CreateTranslation(5, 0, 0);
        var normal = Vector3.TransformNormal(Vector3.UnitZ, Matrix4x4.CreateRotationY(.3f));
        var center = Vector3.Transform(new(0, 0, .5f), model);
        var lifted = DecalProjector.Project(Geometry.Cube, model, new(center, normal, new(1, 1, 1)), Grime with { Offset = .01f })!;
        var flat = DecalProjector.Project(Geometry.Cube, model, new(center, normal, new(1, 1, 1)), Grime)!;
        for (int i = 0; i < flat.Vertices.Length; i++)
        {
            var moved = Vector3.Transform(lifted.Vertices[i].Position, model) - Vector3.Transform(flat.Vertices[i].Position, model);
            Assert.True(Vector3.Distance(moved, normal * .01f) < 1e-5f);
        }
        // A mirrored instance keeps its outward faces.
        var mirrored = Matrix4x4.CreateScale(-1, 1, 1);
        Assert.NotNull(DecalProjector.Project(Geometry.Cube, mirrored, new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime));
    }

    [Fact]
    public void MaterialsMustBlendFromUv0WithinTheUnitSquare()
    {
        DecalMaterial[] invalid =
        [
            Grime with { Maps = new SurfaceMaps(Sheet) },
            Grime with { Maps = new SurfaceMaps(Sheet, Alpha: AlphaMode.Blend) { Transmission = .5f } },
            Grime with { Maps = new SurfaceMaps(Sheet with { TexCoord = 1 }, Alpha: AlphaMode.Blend) },
            Grime with { Region = new(.5f, 0, .6f, 1) }, Grime with { Offset = -1 }, Grime with { Facing = new(.5f, .5f) },
            Grime with { Lifetime = 10, FadeIn = 6, FadeOut = 6 }, Grime with { FadeOut = -1 },
            Grime with { Factors = Grime.Factors with { Region = new(0, 0, 1, 1) } }
        ];
        foreach (var material in invalid)
            Assert.Throws<ArgumentException>(() => DecalProjector.Project(Geometry.Cube, Matrix4x4.Identity,
                new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), material));
        // A region of a shared sheet maps the box into that rectangle.
        var mesh = DecalProjector.Project(Geometry.Cube, Matrix4x4.Identity, new(new(0, 0, .5f), Vector3.UnitZ, new(.5f, .5f, 1)),
            Grime with { Region = new(.5f, .25f, .5f, .25f) })!;
        Assert.Equal(new Vector2(.5f, .25f), mesh.Vertices.Select(v => v.UV).Aggregate(Vector2.Min));
        Assert.Equal(new Vector2(1, .5f), mesh.Vertices.Select(v => v.UV).Aggregate(Vector2.Max));
    }

    [Fact]
    public void DecalsFollowTheirSurfaceAndDrawBeforeOtherTransparentLayers()
    {
        var set = new DecalSet();
        var wall = Wall("wall", Matrix4x4.Identity);
        var decal = set.Add(wall, new(new(0, 0, .5f), Vector3.UnitZ, new(.5f, .5f, 1)), Grime, tick: 0)!;
        Assert.Equal("wall", decal.Target);
        Assert.Throws<ArgumentException>(() => set.Add(wall with { Id = null }, new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime, 0));

        // The wall moves. The decal draws with its new model matrix, after the opaque wall and before the glass.
        var moved = Matrix4x4.CreateRotationY(1) * Matrix4x4.CreateTranslation(3, 0, 0);
        var glass = new Batch(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
        {
            Material = new(new(1, 1, 1, .3f), 0, .1f), Maps = new SurfaceMaps(Alpha: AlphaMode.Blend), Uv1 = new Vector2[24]
        }, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent };
        var scene = Lit(Wall("wall", moved), glass);
        Assert.Equal(1, set.Submit(scene, 5));
        Assert.Equal(3, scene.Batches.Count);
        var drawn = scene.Batches[1];
        Assert.Same(decal.Mesh, drawn.Mesh);
        Assert.Equal(RenderPass.Transparent, drawn.Passes);
        Assert.Equal("wall", drawn.Id);
        Assert.Equal(moved, drawn.Instances[0].Model);
        Assert.Equal(new Vector4(1, 1, 1, 1), drawn.Instances[0].Color);
        Assert.Same(glass.Mesh, scene.Batches[2].Mesh);
        // The renderers accept the decal batch.
        RenderGraph.ForScene(scene);
        Assert.True(DecalProjector.IsDecal(drawn.Mesh));
        Assert.False(DecalProjector.IsDecal(glass.Mesh));

        // A second set draws after the first. Sorting moves the glass but never the decals.
        var later = new DecalSet();
        later.Add(wall, new(new(0, 0, .5f), Vector3.UnitZ, new(.25f, .25f, 1)), Grime, 0);
        var far = glass with { Instances = [new(Matrix4x4.CreateTranslation(0, 0, -20), Vector4.One)] };
        var layered = Lit(Wall("wall", moved), glass, far);
        set.Submit(layered, 5);
        later.Submit(layered, 5);
        Assert.True(layered.SortTransparent(new(0, 0, 10)));
        Assert.Equal([decal.Mesh, later.Decals[0].Mesh, far.Mesh, glass.Mesh], layered.Batches.Skip(1).Select(b => b.Mesh));
        Assert.Same(far.Instances, layered.Batches[3].Instances);

        // A frame without the wall, for example culled, skips the decal and keeps it.
        var empty = Lit();
        Assert.Equal(0, set.Submit(empty, 6));
        Assert.Single(set.Decals);
        // The instance buffer is reused between frames.
        var again = Lit(Wall("wall", Matrix4x4.Identity));
        set.Submit(again, 7);
        Assert.Same(drawn.Instances, again.Batches[1].Instances);
    }

    [Fact]
    public void DecalsFadeInAndOutOverTheirLifetime()
    {
        var footprint = Grime with { FadeIn = 10, Lifetime = 100, FadeOut = 40 };
        var set = new DecalSet();
        var decal = set.Add(Wall("floor", Matrix4x4.Identity), new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), footprint, 20)!;
        Assert.Equal(120, decal.Ends);
        Assert.Equal(0, decal.Opacity(20));
        Assert.Equal(.5f, decal.Opacity(25));
        Assert.Equal(1, decal.Opacity(80));
        Assert.Equal(.5f, decal.Opacity(100));
        Assert.Equal(0, decal.Opacity(120));
        var scene = Lit(Wall("floor", Matrix4x4.Identity));
        set.Submit(scene, 100);
        Assert.Equal(.5f, scene.Batches[1].Instances[0].Color.W);
        // The decal is gone once the lifetime ends.
        Assert.Equal(0, set.Submit(Lit(Wall("floor", Matrix4x4.Identity)), 120));
        Assert.Empty(set.Decals);
        Assert.Equal(1, set.ExpiredCount);
        // A permanent decal never ends unless evicted.
        Assert.Null(set.Add(Wall("floor", Matrix4x4.Identity), new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime, 0)!.Ends);
    }

    [Fact]
    public void TheOldestDecalsFadeOutWhenTheSetIsFull()
    {
        var set = new DecalSet(capacity: 2);
        var floor = Wall("floor", Matrix4x4.Identity);
        Decal Place(int tick) => set.Add(floor, new(new(0, 0, .5f), Vector3.UnitZ, new(.2f, .2f, 1)), Grime with { FadeOut = 10 }, tick)!;
        var first = Place(0);
        var second = Place(1);
        var third = Place(2);
        Assert.Equal(2, set.Live);
        Assert.Equal(3, set.Decals.Count);
        Assert.Equal(2, first.Evicted);
        Assert.Equal(12, first.Ends);
        Assert.Equal(.5f, first.Opacity(7));
        Assert.Null(second.Evicted);
        Assert.Equal(1, set.EvictedCount);
        // The evicted decal still draws while fading, then leaves.
        Assert.Equal(3, set.Submit(Lit(floor), 7));
        Assert.Equal(2, set.Submit(Lit(floor), 12));
        Assert.Equal([second, third], set.Decals);
        Assert.Equal(0, set.ExpiredCount);
        // A burst evicts many at once. Fading decals never exceed the capacity.
        for (int tick = 20; tick < 30; tick++) Place(tick);
        Assert.Equal(2, set.Live);
        Assert.Equal(4, set.Decals.Count);
        // With no fade, eviction is immediate.
        var instant = new DecalSet(1);
        instant.Add(floor, new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime with { FadeOut = 0 }, 0);
        instant.Add(floor, new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime with { FadeOut = 0 }, 0);
        Assert.Equal(1, instant.Submit(Lit(floor), 0));
        Assert.Single(instant.Decals);
    }

    [Fact]
    public void RemovingAWallRemovesItsDecals()
    {
        var set = new DecalSet();
        var wall = Wall("wall", Matrix4x4.Identity);
        var crate = Wall("crate", Matrix4x4.CreateTranslation(3, 0, 0));
        set.Add(wall, new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime, 0);
        set.Add(wall, new(new(.5f, 0, 0), Vector3.UnitX, Vector3.One), Grime, 0);
        var kept = set.Add(crate, new(new(3, 0, .5f), Vector3.UnitZ, Vector3.One), Grime, 0)!;
        Assert.Equal(2, set.Remove("wall"));
        Assert.Equal([kept], set.Decals);
        Assert.Equal(1, set.Live);
        Assert.Equal(2, set.RemovedCount);
        // A replacement wall under the same ID starts clean.
        var scene = Lit(wall, crate);
        Assert.Equal(1, set.Submit(scene, 1));
        Assert.Equal("crate", scene.Batches[2].Id);
        Assert.True(set.Remove(kept));
        Assert.False(set.Remove(kept));
        Assert.Equal(0, set.Live);
    }
}
