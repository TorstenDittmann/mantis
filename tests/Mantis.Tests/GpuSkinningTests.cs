using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class GpuSkinningTests
{
    private static Vertex Point(Vector3 position, Vector3 normal) => new(position, normal, new(.1f, .2f, .3f, 1), new(.4f, .6f));

    // A three-part rig: a body skinned smoothly over three joints, an arm whose palette lists its joints in
    // another order, and a rigid hat modeled in the head's space.
    private static SkinnedModel Rig()
    {
        Bone B(string name, int parent, Vector3 t) => new(name, parent, t, Quaternion.Identity, Vector3.One);
        Bone[] bones = [B("root", -1, default), B("spine", 0, new(0, 1, 0)), B("chest", 1, new(0, 1, 0)),
            B("head", 2, new(0, .5f, 0)), B("elbow", 2, new(1, 0, 0))];
        List<Vertex> body = [];
        List<SkinWeights> bodyWeights = [];
        List<uint> bodyIndices = [];
        for (int ring = 0; ring <= 8; ring++)
        for (int side = 0; side < 6; side++)
        {
            float y = ring * .25f, angle = side * MathF.PI / 3;
            var n = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            body.Add(Point(new Vector3(0, y, 0) + .3f * n, n));
            var w = new Vector4(MathF.Max(0, 1 - y), MathF.Max(0, 1 - MathF.Abs(y - 1)), MathF.Max(0, Math.Min(1, y - 1)), 0);
            bodyWeights.Add(new(0, 1, 2, 0, w / Vector4.Sum(w)));
            if (ring < 8)
            {
                uint a = (uint)(ring * 6 + side), b = (uint)(ring * 6 + (side + 1) % 6);
                bodyIndices.AddRange([a, a + 6, b, b, a + 6, b + 6]);
            }
        }
        var arm = new[] { 0f, .5f, 1, 1.5f, 2 }.SelectMany(x => new[]
            { Point(new(x, 2, -.1f), -Vector3.UnitZ), Point(new(x, 2, .1f), Vector3.UnitZ) }).ToArray();
        var armWeights = arm.Select(v => v.Position.X < 1
            ? new SkinWeights(1, 0, 0, 0, Vector4.UnitX)
            : new SkinWeights(0, 1, 0, 0, new Vector4(v.Position.X - 1, 2 - v.Position.X, 0, 0))).ToArray();
        armWeights = [.. armWeights.Select(w => w with { Weights = w.Weights / Vector4.Sum(w.Weights) })];
        uint[] armIndices = [.. Enumerable.Range(0, 4).SelectMany(i => new uint[] { 0, 1, 2, 2, 1, 3 }.Select(k => (uint)(2 * i) + k))];
        var hat = SkinPart.Rigid("hat", new Mesh([Point(new(-.2f, 0, 0), Vector3.UnitY), Point(new(.2f, 0, 0), Vector3.UnitY),
            Point(new(0, .3f, 0), Vector3.UnitZ)], [0, 1, 2]), 3);
        Vector4 Turn(Vector3 axis, float angle) => Quaternion.CreateFromAxisAngle(axis, angle).AsVector4();
        float[] times = [0, 1, 2];
        var clip = new MotionClip("bend", [
            new(0, TrackPath.Translation, Interpolation.Linear, times, [default, new(3, 0, 0, 0), default]),
            new(1, TrackPath.Rotation, Interpolation.Linear, times, [Vector4.UnitW, Turn(Vector3.UnitZ, .8f), Vector4.UnitW]),
            new(4, TrackPath.Rotation, Interpolation.Linear, times, [Vector4.UnitW, Turn(Vector3.UnitY, -1.3f), Vector4.UnitW]),
            new(3, TrackPath.Scale, Interpolation.Linear, times, [Vector4.One with { W = 0 }, new(2, -1, 1, 0), Vector4.One with { W = 0 }])
        ]);
        return new SkinnedModel([
            new SkinPart("body", new Mesh([.. body], [.. bodyIndices]) { Material = new PbrMaterial(Vector4.One, 0, .5f) }, [0, 1, 2],
                [Matrix4x4.Identity, Matrix4x4.CreateTranslation(0, -1, 0), Matrix4x4.CreateTranslation(0, -2, 0)], [.. bodyWeights]),
            new SkinPart("arm", new Mesh(arm, armIndices), [2, 4],
                [Matrix4x4.CreateTranslation(0, -2, 0), Matrix4x4.CreateTranslation(-1, -2, 0)], armWeights),
            hat
        ], bones, [clip]);
    }

    private static (Vector3 Min, Vector3 Max) Exact(SkinPose pose, int part)
    {
        var vertices = pose.Meshes[part].Skin?.Deformed() ?? pose.Meshes[part].Vertices;
        return (vertices.Aggregate(new Vector3(float.MaxValue), (m, v) => Vector3.Min(m, v.Position)),
            vertices.Aggregate(new Vector3(float.MinValue), (m, v) => Vector3.Max(m, v.Position)));
    }

    [Fact]
    public void GpuPosesKeepTheBindVerticesAndDeformLikeTheCpuReference()
    {
        var model = Rig();
        var cpu = model.CreatePose();
        var gpu = model.CreatePose(SkinningMode.Gpu);
        Assert.Equal(SkinningMode.Gpu, gpu.Mode);
        for (int part = 0; part < 3; part++)
        {
            var mesh = gpu.Meshes[part];
            Assert.Same(model.Parts[part].Mesh.Vertices, mesh.Vertices);
            Assert.Same(model.Parts[part].Mesh.Indices, mesh.Indices);
            Assert.Equal(model.Parts[part].Mesh.Material, mesh.Material);
            Assert.Same(mesh.Vertices, mesh.Skin!.Bind);
            Assert.Equal(model.Parts[part].Palette.Count, mesh.Skin.Palette.Length);
            Assert.Equal(mesh.Vertices.Length, model.Parts[part].Influences.Count);
            Assert.All(model.Parts[part].Influences, w => Assert.Equal(1, w.Weights.X + w.Weights.Y + w.Weights.Z + w.Weights.W, 3));
            Assert.Null(cpu.Meshes[part].Skin);
            Assert.Equal(1ul, mesh.Skin.Revision);
        }
        foreach (float t in new[] { 0, .2f, .5f, .9f, 1, 1.3f, 1.75f })
        {
            cpu.Sample("bend", t);
            gpu.Sample("bend", t);
            for (int part = 0; part < 3; part++)
            {
                // The lazy CPU copy runs the same reference code as a CPU pose.
                Assert.Equal(cpu.Meshes[part].Vertices, gpu.Meshes[part].Skin!.Deformed());
                // Joint bounds contain every deformed vertex and stay close to the exact box.
                var (min, max) = Exact(cpu, part);
                var skin = gpu.Meshes[part].Skin!;
                Assert.True(Vector3.LessThanOrEqualAll(skin.Min, min + new Vector3(1e-4f)), $"{t} {part} {skin.Min} {min}");
                Assert.True(Vector3.GreaterThanOrEqualAll(skin.Max, max - new Vector3(1e-4f)), $"{t} {part} {skin.Max} {max}");
                Assert.True((skin.Max - skin.Min - (max - min)).Length() < .8f, $"{t} {part} loose bounds");
            }
            Assert.True(Vector3.LessThanOrEqualAll(gpu.Min, cpu.Min + new Vector3(1e-4f)));
            Assert.True(Vector3.GreaterThanOrEqualAll(gpu.Max, cpu.Max - new Vector3(1e-4f)));
        }
        // The hat follows the head rigidly, including its mirrored scale.
        cpu.Sample("bend", 1);
        var head = cpu.BoneWorld(3);
        Assert.Equal(Vector3.Transform(new Vector3(0, .3f, 0), head), cpu.Meshes[2].Vertices[2].Position);
        Assert.Equal(Vector3.UnitZ, cpu.Meshes[2].Vertices[2].Normal);
    }

    [Fact]
    public void APartInAnotherMeshSharesItsWeightsAndMovesAlike()
    {
        var model = Rig();
        var body = model.Parts[0];
        var red = new PbrMaterial(new(1, 0, 0, 1), 0, .5f);
        var same = body.With(new Mesh(body.Mesh.Vertices, body.Mesh.Indices) { Material = red }, "red");
        Vertex[] wider = [.. body.Mesh.Vertices.Select(v => v with { Position = v.Position * new Vector3(2, 1, 2) })];
        var wide = body.With(new Mesh(wider, [.. body.Mesh.Indices.Take(6)]));
        Assert.Equal("red", same.Name);
        Assert.Equal("body", wide.Name);
        Assert.Equal(red, same.Mesh.Material);
        Assert.Same(body.WeightStore, same.WeightStore);

        var pose = new SkinnedModel([body, same, wide], [.. model.Bones], [.. model.Clips]).CreatePose(SkinningMode.Gpu);
        pose.Sample("bend", .7f);
        Assert.Same(pose.Meshes[0].Skin!.Weights, pose.Meshes[2].Skin!.Weights);
        Assert.Equal(pose.Meshes[0].Skin!.Deformed(), pose.Meshes[1].Skin!.Deformed());
        Assert.Equal(pose.Meshes[0].Skin!.Min, pose.Meshes[1].Skin!.Min);
        // The bounds follow the vertices of the new mesh.
        var (min, max) = Exact(pose, 2);
        Assert.True(Vector3.LessThanOrEqualAll(pose.Meshes[2].Skin!.Min, min + new Vector3(1e-4f)));
        Assert.True(Vector3.GreaterThanOrEqualAll(pose.Meshes[2].Skin!.Max, max - new Vector3(1e-4f)));

        Assert.Throws<ArgumentException>(() => body.With(new Mesh(wider[1..], [0, 1, 2])));
        Assert.Throws<ArgumentException>(() => body.With(new Mesh([.. wider], [0, 1, 999])));
        Assert.Throws<ArgumentException>(() => body.With(new Mesh([.. wider.Select(v => v with { Normal = new(float.NaN) })], [0, 1, 2])));
    }

    [Fact]
    public void AnUnchangedPaletteKeepsItsRevisionAndModesSwitchWithoutLosingThePose()
    {
        var model = Rig();
        var pose = model.CreatePose(SkinningMode.Gpu);
        var skin = pose.Mesh.Skin!;
        pose.Sample("bend", .5f);
        Assert.Equal(2ul, skin.Revision);
        pose.Sample("bend", .5f);
        Assert.Equal(2ul, skin.Revision);
        // Only the parts whose joints moved change: the head scale alone leaves the body and arm alone.
        pose.Bind();
        Assert.Equal(3ul, skin.Revision);
        var deformed = skin.Deformed();
        Assert.Same(deformed, skin.Deformed());

        pose.Sample("bend", 1.25f);
        var expected = pose.Meshes.Select(m => m.Skin!.Deformed().ToArray()).ToArray();
        pose.Mode = SkinningMode.Cpu;
        Assert.Null(pose.Mesh.Skin);
        Assert.NotSame(model.Mesh.Vertices, pose.Mesh.Vertices);
        for (int part = 0; part < 3; part++) Assert.Equal(expected[part], pose.Meshes[part].Vertices);
        pose.Mode = SkinningMode.Gpu;
        Assert.Same(skin, pose.Mesh.Skin);
        Assert.Equal(expected[0], skin.Deformed());
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.Mode = (SkinningMode)7);
    }

    [Fact]
    public void GpuPosesAreMovingCastersAndCullWithTheirAnimatedBounds()
    {
        var model = Rig();
        var pose = model.CreatePose(SkinningMode.Gpu);
        Instance[] placement = [new(Matrix4x4.CreateTranslation(10, 0, 0), Vector4.One)];
        Assert.True(new Batch(model.Mesh, placement).StaticShadow);
        Assert.False(new Batch(pose.Mesh, placement).StaticShadow);

        var batch = new Batch(pose.Mesh, placement);
        var blocks = InstanceBlocks.Of(batch);
        Assert.Equal(10 + pose.Meshes[0].Skin!.Min.X, blocks.Min(0).X, 4);
        // The root walks three units at t = 1. Block bounds follow without touching the instances.
        pose.Sample("bend", 1);
        blocks = InstanceBlocks.Of(batch);
        Assert.Equal(10 + pose.Meshes[0].Skin!.Min.X, blocks.Min(0).X, 4);
        Assert.True(blocks.Min(0).X > 12, $"{blocks.Min(0)}");
        var ahead = Matrix4x4.CreateLookAt(new(12.5f, 1, 6), new(12.5f, 1, 0), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.3f, 1, .1f, 20);
        Span<(int, int)> runs = stackalloc (int, int)[1];
        Assert.Equal(1, blocks.Visible(ahead, 1, runs));
        pose.Bind();
        Assert.Equal(0, InstanceBlocks.Of(batch).Visible(ahead, 1, runs));

        // Transparent ordering uses the same animated center.
        Assert.Equal(new Vector3(10, 0, 0) + (pose.Mesh.Skin!.Min + pose.Mesh.Skin.Max) / 2, TransparentOrder.Position(batch));
    }

    [Fact]
    public void AddToSharesOnePlacementAndPickingHitsTheDeformedPose()
    {
        var model = Rig();
        var pose = model.CreatePose(SkinningMode.Gpu);
        pose.Sample("bend", 1);
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(3, 1, 8), new(3, 1, 0), Vector3.UnitY)
                * Matrix4x4.CreatePerspectiveFieldOfView(.8f, 1, .1f, 50)
        };
        pose.AddTo(scene, Matrix4x4.Identity, Vector4.One, RenderPass.Color, layers: 5);
        Assert.All(scene.Batches, b => Assert.Equal(5, b.Layers));
        Assert.Equal(3, scene.Batches.Count);
        Assert.All(scene.Batches, b => Assert.Same(scene.Batches[0].Instances, b.Instances));
        Assert.All(scene.Batches, b => Assert.Equal(RenderPass.Color, b.Passes));
        // The body has walked three units. Its bind pose at the origin is empty now.
        Assert.Equal(0, ScenePicker.Pick(scene, 64, 64, 32, 32).Hit?.Object.Draw);
        Assert.Null(ScenePicker.Pick(scene, 64, 64, 4, 32).Hit);
    }
}
