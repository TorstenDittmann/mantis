using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class VoxelGeometryTests
{
    [Fact]
    public void UniformChunkMergesToSixOutwardFacesAndPreservesScale()
    {
        var world = new VoxelWorld(.25f);
        VoxelChunk key = new(-1, 1, 2);
        world.Load(key, Enumerable.Repeat((byte)7, VoxelChunk.Volume).ToArray());
        using var geometry = new VoxelGeometry(world, m => new(m, 0, 0, 1));
        var scene = new Scene();
        geometry.Append(scene);
        var batch = Assert.Single(scene.Batches);
        var model = Assert.Single(batch.Instances).Model;
        Assert.Equal(new Vector3(-4, 4, 8), model.Translation);
        Assert.Equal(new Vector3(0, 8, 12), Vector3.Transform(new(16), model));
        Assert.Equal(24, batch.Mesh.Vertices.Length);
        Assert.Equal(36, batch.Mesh.Indices.Length);
        var mesh = batch.Mesh;
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            var a = mesh.Vertices[mesh.Indices[i]];
            var b = mesh.Vertices[mesh.Indices[i + 1]];
            var c = mesh.Vertices[mesh.Indices[i + 2]];
            Assert.Equal(7, a.Color.X);
            var cross = Vector3.Cross(b.Position - a.Position, c.Position - a.Position);
            Assert.Equal(a.Normal, Vector3.Normalize(cross));
            Assert.Equal(8, Vector3.Dot(a.Position - new Vector3(8), a.Normal));
        }
    }

    [Fact]
    public void EdgeEditRebuildsOnlyTheTouchingPairAndRestoresFacesAfterEviction()
    {
        var world = new VoxelWorld();
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        VoxelChunk left = new(-1, 0, 0), right = default, far = new(2, 0, 0);
        world.Set(-1, 2, 3, 1);
        world.Set(1, 2, 3, 1);
        world.Set(39, 1, 0, 1);
        var a = geometry.Get(left)!.Value;
        var b = geometry.Get(right)!.Value;
        var c = geometry.Get(far)!.Value;
        Assert.Equal(3, geometry.CachedChunks);
        Assert.Equal(36, a.Mesh.Indices.Length);
        world.Set(0, 2, 3, 1);
        Assert.Equal(1, geometry.CachedChunks);
        var newA = geometry.Get(left)!.Value;
        var newB = geometry.Get(right)!.Value;
        Assert.NotSame(a.Mesh, newA.Mesh);
        Assert.NotSame(b.Mesh, newB.Mesh);
        Assert.Equal(30, newA.Mesh.Indices.Length);
        Assert.Equal(30, newB.Mesh.Indices.Length);
        Assert.Equal(c, geometry.Get(far));
        world.Set(0, 2, 3, 2); // Recoloring a solid keeps its neighbor occluded.
        Assert.Equal(newA, geometry.Get(left));
        Assert.NotEqual(newB, geometry.Get(right));
        Assert.Equal(54, geometry.Get(right)!.Value.Mesh.Indices.Length);
        world.Unload(right);
        Assert.Null(geometry.Get(right));
        Assert.Equal(36, geometry.Get(left)!.Value.Mesh.Indices.Length);
        Assert.Equal(c, geometry.Get(far));
    }

    [Fact]
    public void CompletelyEnclosedOrEmptyChunksHaveNoDrawUntilExposed()
    {
        var world = new VoxelWorld();
        var solid = Enumerable.Repeat((byte)1, VoxelChunk.Volume).ToArray();
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        world.Load(default, solid);
        for (int axis = 0; axis < 3; axis++)
            foreach (int side in new[] { -1, 1 })
                world.Load(default(VoxelChunk).Offset(axis, side), solid);
        Assert.Null(geometry.Get(default));
        world.Set(6, -1, 5, 0);
        Assert.Equal(6, geometry.Get(default)!.Value.Mesh.Indices.Length);
        world.Load(default, new byte[VoxelChunk.Volume]);
        Assert.Null(geometry.Get(default));
    }

    [Fact]
    public void FrustaChooseSeparatePassesWithoutReplacingMeshesOrInstances()
    {
        var world = new VoxelWorld();
        world.Set(0, 0, 0, 2);
        world.Set(32, 0, 0, 3);
        world.Set(64, 0, 0, 4);
        using var geometry = new VoxelGeometry(world, _ => Vector4.One);
        var light = Matrix4x4.CreateTranslation(-32, 0, 0);
        var scene = new Scene { Lighting = new Lighting(light, default, default, default, default) };
        geometry.AppendVisible(scene);
        Assert.Equal([RenderPass.Color, RenderPass.Shadow], scene.Batches.Select(b => b.Passes));
        Assert.Equal(2, geometry.CachedChunks);
        var shadow = scene.Batches[1];
        scene.Batches.Clear();
        scene.ViewProjection = light;
        geometry.AppendVisible(scene);
        Assert.Equal(shadow with { Passes = RenderPass.Both }, Assert.Single(scene.Batches));
    }
}
