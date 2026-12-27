using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class LowPolyTests
{
    [Fact]
    public void EachDetailLevelGetsFaceNormalsWithoutChangingShapeOrCollision()
    {
        var smooth = Solid.Cone(1, .25f, 2, 32);
        var flat = smooth.Faceted();
        Assert.Same(flat.Mesh, flat.Details.Levels[0].Mesh);
        Assert.Same(smooth.Surface, flat.Surface);
        Assert.Equal(smooth.Collider(), flat.Collider());
        Assert.Equal(smooth.ColliderError, flat.ColliderError);
        Assert.False(Solid.Plane(1, 1).Faceted().Closed);
        Assert.Equal(smooth.Details.Levels.Count, flat.Details.Levels.Count);
        foreach (var (original, level) in smooth.Details.Levels.Zip(flat.Details.Levels))
        {
            var mesh = level.Mesh;
            Assert.Equal(original.Mesh.IndexCount, mesh.IndexCount);
            for (int i = 0; i < mesh.IndexCount; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]];
                var b = mesh.Vertices[mesh.Indices[i + 1]];
                var c = mesh.Vertices[mesh.Indices[i + 2]];
                var face = Vector3.Normalize(Vector3.Cross(b.Position - a.Position, c.Position - a.Position));
                Assert.InRange(Vector3.Dot(face, a.Normal), .99999f, 1.00001f);
                for (int j = i; j < i + 3; j++)
                {
                    var before = original.Mesh.Vertices[original.Mesh.Indices[j]];
                    Assert.Equal(before with { Normal = a.Normal }, mesh.Vertices[mesh.Indices[j]]);
                }
            }
        }
    }

    [Fact]
    public void FlatShadingSharesCoplanarCornersAndKeepsBothUvsColorsAndMaterial()
    {
        Vector3[] points = [Vector3.Zero, Vector3.UnitX, Vector3.UnitY, new(1, 1, 0), Vector3.UnitZ];
        var source = new Mesh([.. points.Select((p, i) => new Vertex(p, Vector3.One, new(i / 5f), new(i, 0)))],
            [0, 1, 2, 2, 1, 3, 0, 4, 1])
        {
            Material = new(Vector4.One, 0, .8f), Maps = new(BaseColor: new(Atlas.White, 1)),
            Uv1 = [.. points.Select((_, i) => new Vector2(0, i))]
        };
        source.Describe(new("rock"));
        var flat = Geometry.FlatShaded(source);
        Assert.Same(source.Source, flat.Source);
        Assert.Same(source.Maps, flat.Maps);
        Assert.Equal(source.Material, flat.Material);
        Assert.Equal(7, flat.VertexCount);
        Assert.Equal(flat.VertexCount, flat.Uv1!.Length);
        for (int i = 0; i < source.IndexCount; i++)
        {
            uint before = source.Indices[i], after = flat.Indices[i];
            Assert.Equal(Vector3.One, source.Vertices[before].Normal);
            Assert.Equal(source.Vertices[before] with { Normal = i < 6 ? Vector3.UnitZ : Vector3.UnitY }, flat.Vertices[after]);
            Assert.Equal(source.Uv1[before], flat.Uv1[after]);
        }
    }

    [Fact]
    public void FlatShadingRejectsBadTriangles()
    {
        var cube = Geometry.Cube.Vertices;
        Assert.Throws<ArgumentException>(() => Geometry.FlatShaded(new(cube, [0, 1])));
        Assert.Throws<ArgumentException>(() => Geometry.FlatShaded(new(cube, [0, 1, 100])));
        Assert.Throws<ArgumentException>(() => Geometry.FlatShaded(new(cube, [0, 1, 1])));
        Assert.Throws<ArgumentException>(() => Geometry.FlatShaded(new(cube, [0, 1, 2]) { Uv1 = [] }));
    }

    [Fact]
    public void BatchesKeepFirstSeenOrderAndSeparateMaterialsAndPasses()
    {
        var items = new InstanceBatcher();
        var box = Solid.Box(Vector3.One);
        var painted = box.With(new(Vector4.One, 0, .8f));
        var at = Matrix4x4.Identity;
        items.Add(box.Mesh, at, Vector4.One);
        items.Add(painted, at, Vector4.One);
        items.Add(box.Mesh, at, Vector4.One, RenderPass.Color);
        items.Add(box.Mesh, Matrix4x4.CreateTranslation(2, 0, 0), Vector4.UnitW);
        var snapshot = items.Build();
        items.Clear();
        Assert.Empty(items.Build());
        Assert.Equal([box.Mesh, painted, box.Mesh], snapshot.Select(b => b.Mesh));
        Assert.Equal([RenderPass.Both, RenderPass.Both, RenderPass.Color], snapshot.Select(b => b.Passes));
        Assert.All(snapshot, b => Assert.Equal(0ul, b.InstanceRevision));
        Assert.Equal([Vector4.One, Vector4.UnitW], snapshot[0].Instances.Select(i => i.Color));
        Assert.Equal(2, snapshot[0].Instances[1].Model.Translation.X);
        Assert.Throws<ArgumentOutOfRangeException>(() => items.Add(box.Mesh, at, Vector4.One, RenderPass.Transparent));
    }

    [Fact]
    public void RepeatedAndAlternatingPropsKeepPassMasksAndResetFirstUse()
    {
        var items = new InstanceBatcher();
        var a = Geometry.Cube;
        var b = Solid.Icosphere(1).Mesh;
        void Add(Mesh mesh, int i, RenderPass pass = RenderPass.Both) =>
            items.Add(mesh, Matrix4x4.Identity, new Vector4(i), pass);
        Add(a, 1);
        Add(b, 2);
        Add(a, 3);
        Add(b, 4, RenderPass.Color);
        Add(b, 5);
        Add(b, 6, RenderPass.Color);
        Add(a, 7);
        var first = items.Build();
        Assert.Equal([1, 3, 7], first[0].Instances.Select(x => (int)x.Color.X));
        Assert.Equal([2, 5], first[1].Instances.Select(x => (int)x.Color.X));
        Assert.Equal([4, 6], first[2].Instances.Select(x => (int)x.Color.X));
        Assert.Equal(RenderPass.Color, first[2].Passes);
        items.Clear();
        Add(b, 8, RenderPass.Color);
        Add(b, 9);
        Add(a, 10);
        Assert.Equal([8, 9, 10], items.Build().Select(g => (int)Assert.Single(g.Instances).Color.X));
    }

    [Fact]
    public void LiveBatchesReuseStorageAndUpdateBoundsOnlyWhenChanged()
    {
        var scene = new Scene();
        var items = new InstanceBatcher();
        Batch Frame(float scale, int count = 1)
        {
            scene.Batches.Clear();
            items.Clear();
            for (int i = 0; i < count; i++) items.Add(Geometry.Cube, Matrix4x4.CreateScale(scale), Vector4.One);
            items.AppendTo(scene);
            return Assert.Single(scene.Batches);
        }

        var batch = Frame(1);
        ulong revision = batch.InstanceRevision;
        Assert.NotEqual(0ul, revision);
        Assert.Equal(1, InstanceBlocks.Of(batch).Orientation);
        Assert.Equal(revision, Frame(1).InstanceRevision);
        var mirrored = Frame(-2);
        Assert.Same(batch.Instances, mirrored.Instances);
        Assert.True(mirrored.InstanceRevision > revision);
        Assert.Equal(-1, InstanceBlocks.Of(mirrored).Orientation);
        Assert.Equal(Vector3.One, InstanceBlocks.Of(mirrored).Max(0));
        Assert.Equal(2, Frame(1, 2).Instances.Length);
        Assert.Single(Frame(1).Instances);
        items.Clear();
        scene.Batches.Clear();
        items.AppendTo(scene);
        Assert.Empty(scene.Batches);
    }
}
