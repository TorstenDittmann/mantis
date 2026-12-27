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
    public void OnlyTheProjectedMeshKeepsItsSlotInLargeTransparentSorts()
    {
        var decal = DecalProjector.Project(Geometry.Cube, Matrix4x4.Identity,
            new(new(0, 0, .5f), Vector3.UnitZ, Vector3.One), Grime)!;
        Assert.True(DecalProjector.IsDecal(decal));
        var variant = new Mesh(decal.Vertices, decal.Indices) { Material = decal.Material, Maps = decal.Maps, Uv1 = decal.Uv1 };
        Assert.False(DecalProjector.IsDecal(variant));
        foreach (int count in new[] { 2, 255, 256, 257, 901 })
        {
            var batches = new List<Batch>();
            var order = new List<Batch>();
            for (int i = 0; i < count; i++)
            {
                Vector3 at = new(i % 17, 0, 0);
                var batch = new Batch(variant, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Transparent, Bounds = new(at, at) };
                batches.Add(batch);
                order.Add(batch);
                if (i % 7 == 0) batches.Add(batch with { Mesh = decal, Instances = [new(Matrix4x4.Identity, Vector4.One)] });
                if (i % 9 == 0) batches.Add(batch with { Instances = [] });
            }
            foreach (var eye in new[] { Vector3.Zero, new Vector3(20, 0, 0), Vector3.Zero })
            {
                var before = batches.ToArray();
                order = [.. order.OrderByDescending(b => Vector3.DistanceSquared(eye, TransparentOrder.Position(b)))];
                Assert.True(TransparentOrder.Sort(batches, eye));
                int next = 0;
                for (int i = 0; i < batches.Count; i++)
                {
                    var original = before[i];
                    var expected = original.Mesh == decal || original.Instances.Length == 0 ? original : order[next++];
                    Assert.Same(expected.Instances, batches[i].Instances);
                }
                Assert.Equal(count, next);
                Assert.False(TransparentOrder.Sort(batches, eye));
            }
        }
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

    // A bumpy floor of n x n squares, 10 m wide, facing up.
    private static Mesh Floor(int n, bool reversed = false)
    {
        var vertices = new Vertex[(n + 1) * (n + 1)];
        for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
                vertices[z * (n + 1) + x] = new(new(10f * x / n - 5, .02f * MathF.Sin(x * 1.7f + z), 10f * z / n - 5), Vector3.UnitY, Vector4.One, default);
        var indices = new List<uint>();
        for (uint z = 0; z < n; z++)
            for (uint x = 0; x < n; x++)
            {
                uint a = z * (uint)(n + 1) + x, b = a + 1, c = a + (uint)n + 1, d = c + 1;
                indices.AddRange(reversed ? [a, b, c, b, d, c] : [a, c, b, b, c, d]);
            }
        return new(vertices, [.. indices]);
    }

    private static readonly DecalBox Burn = new(new(0, 0, 0), Vector3.UnitY, new(1, 1, 1));
    private static Batch Place(Mesh mesh, params Vector3[] at) =>
        new(mesh, [.. at.Select(p => new Instance(Matrix4x4.CreateTranslation(p), Vector4.One))]) { Passes = RenderPass.Color };

    private static Scene Frame(params ResidentScene[] residents)
    {
        var scene = Lit();
        foreach (var resident in residents) resident.AppendTo(scene);
        return scene;
    }

    private static float Area(Mesh mesh) => Enumerable.Range(0, mesh.Indices.Length / 3).Sum(t => Vector3.Cross(
        mesh.Vertices[mesh.Indices[3 * t + 1]].Position - mesh.Vertices[mesh.Indices[3 * t]].Position,
        mesh.Vertices[mesh.Indices[3 * t + 2]].Position - mesh.Vertices[mesh.Indices[3 * t]].Position).Y / 2);

    [Fact]
    public void TheIndexFindsTheSameTrianglesAsAScan()
    {
        var random = new Random(7);
        foreach (var source in new[] { Floor(60), Floor(60, reversed: true) })
        {
            var indexed = new Mesh([.. source.Vertices], [.. source.Indices]);
            DecalProjector.Prepare(indexed);
            Assert.True(TriangleIndex.Ready(indexed));
            for (int i = 0; i < 40; i++)
            {
                // A mesh that was marked as changed is always scanned.
                var scanned = new Mesh([.. source.Vertices], [.. source.Indices]);
                scanned.MarkVerticesChanged();
                DecalProjector.Prepare(scanned);
                Assert.False(TriangleIndex.Ready(scanned));
                var box = new DecalBox(new(random.NextSingle() * 12 - 6, 0, random.NextSingle() * 12 - 6),
                    new(random.NextSingle() - .5f, 1, random.NextSingle() - .5f), new(random.NextSingle() * 3 + .1f, 1, 1), random.NextSingle() * 6);
                var model = Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateScale(1 + i % 3, 1, 1);
                var (a, b) = (DecalProjector.Project(indexed, model, box, Grime), DecalProjector.Project(scanned, model, box, Grime));
                Assert.Equal(b?.Vertices, a?.Vertices);
                Assert.Equal(b?.Indices, a?.Indices);
            }
        }
        // Every triangle is reachable, and a broken mesh is named by the projection.
        var whole = Floor(40);
        DecalProjector.Prepare(whole);
        Matrix4x4.Invert(Matrix4x4.Identity, out var unit);
        Assert.Equal(whole.Indices.Length / 3, TriangleIndex.Near(whole, Matrix4x4.CreateScale(20) * unit).Count);
        whole = Floor(40);
        whole.Indices[^1] = uint.MaxValue;
        Assert.Throws<ArgumentException>(() => DecalProjector.Prepare(whole));
        Assert.Throws<ArgumentException>(() => DecalProjector.Project(whole, Matrix4x4.Identity, Burn, Grime));
    }

    [Fact]
    public void NormalsDecideTheFrontOfATriangle()
    {
        var up = DecalProjector.Project(Floor(4), Matrix4x4.Identity, Burn, Grime)!;
        var down = DecalProjector.Project(Floor(4, reversed: true), Matrix4x4.Identity, Burn, Grime)!;
        // The decal itself always faces the projector, so culling keeps it.
        Assert.Equal(1, Area(up), 3);
        Assert.Equal(1, Area(down), 3);
        var mirrored = new DecalSet().Add(Burn, Grime, 0, DecalSurface.World(Floor(4), Matrix4x4.CreateScale(-1, 1, 1)))!;
        Assert.Equal(1, Area(mirrored.Mesh), 3);
    }

    [Fact]
    public void OneDecalLiesOnGroundRoadAndWall()
    {
        ResidentScene scene = new(), other = new();
        int ground = scene.Add(Place(Floor(8), Vector3.Zero) with { Id = "ground" });
        int road = other.Add(Place(Geometry.Cube, new(0, -.45f, 0), new(3, 0, 0)));
        var wall = Wall("wall", Matrix4x4.CreateTranslation(.7f, 0, 0));
        var set = new DecalSet(capacity: 1);
        var tilted = Burn with { Normal = new(-1, 1, 0) };
        var decal = set.Add(tilted, Grime, 0, DecalSurface.Of(scene, ground), DecalSurface.Of(other, road), DecalSurface.Of(wall),
            DecalSurface.World(Floor(2), Matrix4x4.CreateTranslation(50, 0, 0)))!;
        // Three surfaces, one decal against the capacity.
        Assert.Equal(3, decal.Meshes.Count());
        Assert.Equal(1, set.Live);
        var frame = Frame(scene, other);
        frame.Batches.Add(wall);
        Assert.Equal(1, set.Submit(frame, 0));
        var drawn = frame.Batches.Where(b => DecalProjector.IsDecal(b.Mesh)).ToArray();
        Assert.Equal(["ground", null, "wall"], drawn.Select(b => b.Id));
        Assert.All(drawn[..2], b => Assert.Equal(Matrix4x4.CreateTranslation(tilted.Center), b.Instances[0].Model));
        Assert.All(drawn[..2], b => Assert.NotNull(b.Bounds));
        RenderGraph.ForScene(frame);

        // Each surface takes only its own part away. The last one takes the decal.
        Assert.Equal(1, set.Remove("wall"));
        Assert.Equal(0, set.RemovedCount);
        scene.Replace(ground, Place(Floor(8), Vector3.Zero));
        frame = Frame(scene, other);
        Assert.Equal(1, set.Submit(frame, 0));
        Assert.Single(frame.Batches, b => DecalProjector.IsDecal(b.Mesh));
        // A scene that is not drawn this frame hides its decals and keeps them.
        Assert.Equal(0, set.Submit(Frame(scene), 0));
        Assert.Single(set.Decals);
        other.Remove(road);
        Assert.Equal(0, set.Submit(Frame(scene, other), 0));
        Assert.Empty(set.Decals);
        Assert.NotNull(decal.Mesh);
        Assert.Equal((0, 1L), (set.Live, set.RemovedCount));
    }

    [Fact]
    public void ADecalWithoutATargetStaysInTheWorld()
    {
        var set = new DecalSet();
        var decal = set.Add(Burn with { Center = new(100, 0, 0) }, Grime, 0, DecalSurface.World(Floor(4), Matrix4x4.CreateTranslation(100, 0, 0)))!;
        Assert.Null(decal.Target);
        // Precise far from the origin: vertices are relative to the box.
        Assert.All(decal.Mesh.Vertices, v => Assert.True(v.Position.Length() < 1));
        Assert.Equal(1, set.Submit(Lit(), 0));
        Assert.True(set.Remove(decal));
        Assert.Null(set.Add(Burn, Grime, 0));
        Assert.Throws<ArgumentException>(() => set.Add(Burn, Grime, 0, default(DecalSurface)));
        Assert.Throws<ArgumentException>(() => set.Add(Burn, Grime, 0, DecalSurface.Of(new ResidentScene(), 1)));
        Assert.Throws<ArgumentException>(() => set.Add(Burn, Grime, 0, DecalSurface.Of(new ResidentGroups(), 1)));
    }

    [Fact]
    public void DecalsOnAGroupLeaveInTheFrameThatShowsItsReplacement()
    {
        var color = new ResidentScene();
        var groups = new ResidentGroups();
        ResidentPart Part(params Vector3[] at)
        {
            var part = new ResidentPart();
            if (at.Length != 0) part.In(color).Add(Place(Geometry.Cube, at) with { Id = "bricks" });
            return part;
        }
        var top = Burn with { Center = new(0, .5f, 0), Size = new(3, 3, .5f) };
        int wall = groups.Add(Part(default(Vector3), new(1, 0, 0)));
        DecalSet gone = new(), kept = new();
        Assert.NotNull(gone.Add(top, Grime, 0, DecalSurface.Of(groups, wall)));
        var decal = kept.Add(top, Grime, 0, DecalSurface.Of(groups, wall) with { Reproject = true })!;
        Assert.Equal(2, Area(decal.Mesh), 3);

        using var release = new ManualResetEventSlim();
        groups.Replace(wall, () => { release.Wait(); return Part(new Vector3(1, 0, 0)); });
        // The other tests can keep the thread that prepares the part waiting for seconds.
        var time = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; ; i++)
        {
            Assert.True(time.Elapsed < TimeSpan.FromSeconds(60));
            var frame = Lit();
            groups.Update(frame, wait: false);
            color.AppendTo(frame);
            bool broken = frame.Batches.Sum(b => b.Instances.Length) == 1;
            Assert.Equal(broken ? 0 : 1, gone.Submit(frame, 0));
            Assert.Equal(1, kept.Submit(frame, 0));
            Assert.Equal(broken ? 1 : 2, Area(decal.Mesh), 3);
            if (broken) break;
            if (i == 3) release.Set();
            if (i > 3) Thread.Sleep(1);
        }
        Assert.Empty(gone.Decals);
        // A seek past the break places the same mark.
        var fresh = new DecalSet().Add(top, Grime, 0, DecalSurface.Of(groups, wall))!;
        Assert.Equal(fresh.Mesh.Vertices, decal.Mesh.Vertices);
        // Nothing is left to lie on.
        groups.Replace(wall, Part());
        Assert.Equal(0, kept.Submit(Frame(color), 0));
        Assert.Empty(kept.Decals);
        Assert.Null(kept.Add(top, Grime, 0, DecalSurface.Of(groups, wall)));
    }

    [Fact]
    public void ADecalShowsWithTheLevelItLiesOn()
    {
        var color = new ResidentScene();
        var levels = new LodHierarchy();
        var groups = new ResidentGroups();
        var part = new ResidentPart();
        part.In(color).Add(Place(Geometry.Cube, Vector3.Zero), until: 10);
        part.In(color).Add(Place(Floor(2), new Vector3(0, .5f, 0)), from: 10);
        // Neither shadow casters nor cutouts take a mark.
        part.In(color).Add(Place(Geometry.Cube, Vector3.Zero) with { Passes = RenderPass.Shadow });
        part.In(color).Add(Place(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Surface = Surface.Foliage }, Vector3.Zero));
        var tree = part.In(levels);
        tree.Group([tree.Add(Place(Geometry.Cube, Vector3.Zero))], 20, children => children[0]);
        int group = groups.Add(part);
        var set = new DecalSet();
        var decal = set.Add(Burn with { Center = new(0, .5f, 0) }, Grime, 0, DecalSurface.Of(groups, group))!;
        Assert.Equal(4, decal.Meshes.Count());
        foreach (var (eye, expected) in new[] { (5f, "1010"), (15, "0110"), (30, "0101") })
        {
            var frame = Lit();
            color.AppendTo(frame);
            levels.AppendTo(frame);
            Assert.Equal(1, set.Submit(frame, 0));
            var shown = frame.Batches.Where(b => DecalProjector.IsDecal(b.Mesh)).Select(b => b.Shown!.InRange(new(0, eye + .5f, 0), default) ? '1' : '0');
            Assert.Equal(expected, new string([.. shown]));
        }
        // Instances that pick their own detail carry their own marks.
        var own = new ResidentScene();
        int bricks = own.Add(Place(Geometry.Cube, Vector3.Zero, new(1, 0, 0)),
            [ResidentRange.Detail(new(new(-.5f), new(.5f)), 0, .1f, perInstance: true)]);
        Assert.Equal(2, new DecalSet().Add(Burn with { Center = new(.5f, .5f, 0) }, Grime, 0, DecalSurface.Of(own, bricks))!.Meshes.Count());
    }
}
