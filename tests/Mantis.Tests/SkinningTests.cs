using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public sealed class SkinningTests
{
    private static readonly Bone Root = new("root", -1, default, Quaternion.Identity, Vector3.One);
    private static readonly SkinWeights Single = new(0, 0, 0, 0, Vector4.UnitX);
    private static readonly Matrix4x4 Identity = Matrix4x4.Identity;
    private static Vertex Point(Vector3 position, Vector3 normal = default) =>
        new(position, normal, new(.1f, .2f, .3f, .4f), new(.2f, .7f));

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.InRange(Vector3.Distance(expected, actual), 0, 1e-5f);

    private static SkinnedModel Rig(params MotionClip[] clips) =>
        new(new Mesh([Point(Vector3.UnitX, Vector3.One)], [0, 0, 0]),
            [Root, new("tip", 0, Vector3.UnitX, Quaternion.Identity, Vector3.One)],
            [0], [Identity], [Single], clips);

    private static MotionClip Move() => new("move", [
        new(0, TrackPath.Translation, Interpolation.Linear, [0, 2], [default, 4 * Vector4.UnitX])
    ]);

    private static MotionClip Turn(int bone = 0) => new("turn", [
        new(bone, TrackPath.Rotation, Interpolation.Linear, [0, 1],
            [Vector4.UnitW, -Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 2 * MathF.PI / 3).AsVector4()])
    ]);

    [Fact]
    public void DroppingARigInvalidatesTheCachedCpuDeformation()
    {
        var model = Rig();
        var pose = model.CreatePose(SkinningMode.Gpu);
        var skin = pose.Mesh.Skin!;
        Assert.Single(skin.Deformed());
        model.DropCpuCopy();
        Assert.Contains("DropCpuCopy", Assert.Throws<InvalidOperationException>(() => skin.Deformed()).Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnUnavailableCpuModeLeavesTheGpuPoseUsable(bool reuse)
    {
        var model = Rig(Move());
        var pose = model.CreatePose(reuse ? SkinningMode.Cpu : SkinningMode.Gpu);
        pose.Mode = SkinningMode.Gpu;
        var mesh = pose.Mesh;
        model.DropCpuCopy();
        Assert.Throws<InvalidOperationException>(() => pose.Mode = SkinningMode.Cpu);
        Assert.Equal(SkinningMode.Gpu, pose.Mode);
        Assert.Same(mesh, pose.Mesh);
        pose.Sample("move", .5f);
        Near(Vector3.UnitX, pose.BoneWorld(0).Translation);
        Assert.Equal(2UL, pose.Mesh.Skin!.Revision);
    }

    [Fact]
    public void ASharedMeshDropAlsoBlocksPickingFromTheCache()
    {
        var model = Rig();
        var skin = model.CreatePose(SkinningMode.Gpu).Mesh.Skin!;
        Assert.Single(skin.Deformed());
        model.Parts[0].Mesh.DropCpuCopy();
        Assert.Throws<InvalidOperationException>(() => skin.Deformed());
    }

    [Fact]
    public void InvalidModesAndForeignParentsAreRejectedBeforeChangingThePose()
    {
        var model = Rig(Move());
        Assert.Throws<ArgumentOutOfRangeException>(() => model.CreatePose((SkinningMode)42));
        var pose = model.CreatePose();
        pose.Sample("move", .5f);
        var valid = model.Bones.ToArray();
        var invalid = model.Bones.ToArray();
        invalid[1] = invalid[1] with { Parent = -1 };
        Assert.Equal("from", Assert.Throws<ArgumentException>(() => pose.Blend(invalid, valid, 0)).ParamName);
        Assert.Equal("to", Assert.Throws<ArgumentException>(() => pose.Blend(valid, invalid, 1)).ParamName);
        pose.SetMorphs([]);
        Near(Vector3.UnitX, pose.BoneWorld(0).Translation);
        pose.SetLocal(valid);
        Near(Vector3.UnitX, pose.BoneWorld(1).Translation);
    }

    [Fact]
    public void SingleInfluencesCanAlternateIncludingUnlitAndCollapsedVertices()
    {
        var vertices = Enumerable.Range(0, 17).Select(i => Point(new(i, 1, 3), i % 3 == 0 ? Vector3.Zero : Vector3.One)).ToArray();
        var weights = vertices.Select((_, i) => Single with { A = i % 2, Weights = .999f * Vector4.UnitX }).ToArray();
        var model = new SkinnedModel(new Mesh(vertices, []),
            [Root, Root with { Name = "second" }], [0, 1], [Identity, Identity], weights, []);
        var pose = model.CreatePose();
        pose.SetLocal([Root with { Scale = new(-1, 2, 3) }, Root with { Scale = Vector3.Zero }]);
        for (int i = 0; i < vertices.Length; i++)
        {
            Near(i % 2 == 0 ? new(-i, 2, 9) : Vector3.Zero, pose.Mesh.Vertices[i].Position);
            Near(i % 3 == 0 ? Vector3.Zero : Vector3.Normalize(i % 2 == 0 ? new(-1, .5f, 1f / 3) : Vector3.One),
                pose.Mesh.Vertices[i].Normal);
        }
    }

    [Fact]
    public void AGameCanLayClipsAndPoseTheRigItself()
    {
        var model = Rig(Move(), Turn(1));
        MotionClip move = model.Clips[0], turn = model.Clips[1];
        Assert.Equal([(0, TrackPath.Translation)], move.Tracks.Select(t => (t.Bone, t.Path)));
        Assert.Equal([(1, TrackPath.Rotation)], turn.Tracks.Select(t => (t.Bone, t.Path)));

        // Each clip writes only its own channels.
        Bone[] local = [.. model.Bones];
        move.Sample(local, .5f);
        Assert.Equal(model.Bones[1], local[1]);
        turn.Sample(local, 3, loop: false);
        Assert.Equal(Vector3.UnitX, local[0].Translation);
        Assert.Equal(Vector3.UnitX, local[1].Translation);
        // Looping is the default and wraps negative times.
        Bone[] wrapped = [.. model.Bones];
        move.Sample(wrapped, -1.5f);
        Near(local[0].Translation, wrapped[0].Translation);

        var gpu = model.CreatePose(SkinningMode.Gpu);
        ulong revision = gpu.Mesh.Skin!.Revision;
        gpu.SetLocal(local);
        Assert.True(gpu.Mesh.Skin.Revision > revision);
        Near(new(2, 0, 0), gpu.BoneWorld(1).Translation);
        var sampled = model.CreatePose();
        sampled.Sample("move", .5f);
        var set = model.CreatePose();
        Bone[] same = [.. model.Bones];
        move.Sample(same, .5f);
        set.SetLocal(same);
        Assert.Equal(sampled.Mesh.Vertices, set.Mesh.Vertices);

        // A rejected pose leaves the current one in place.
        Assert.Throws<ArgumentException>(() => gpu.SetLocal(local.AsSpan(0, 1)));
        Assert.Throws<ArgumentException>(() => gpu.SetLocal([local[0], local[1] with { Parent = -1 }]));
        Near(new(2, 0, 0), gpu.BoneWorld(1).Translation);
        Assert.Throws<ArgumentException>(() => turn.Sample(local.AsSpan(0, 1), 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => turn.Sample(local, float.NaN));
    }

    [Fact]
    public void ReversePaletteAndInverseBindRotateAroundChildPivotAndUpdateExactBounds()
    {
        var source = new Mesh([
            Point(new(10, 2, -1)), Point(new(12, 2, 1), Vector3.UnitX), Point(new(8, 2, 0))
        ], [0, 1, 2]) { Surface = Surface.Emissive };
        Bone[] bones = [Root with { Translation = new(10, 0, 0) },
            new("tip", 0, new(0, 2, 0), Quaternion.Identity, Vector3.One)];
        int[] joints = [1, 0];
        Matrix4x4[] inverse = [Matrix4x4.CreateTranslation(-10, -2, 0), Matrix4x4.CreateTranslation(-10, 0, 0)];
        SkinWeights[] weights = [Single, new(0, 1, 0, 0, new(.25f, .75f, 0, 0)), Single];
        var model = new SkinnedModel(source, bones, joints, inverse, weights, [Turn(1)]);
        bones[0] = default;
        joints[0] = 0;
        inverse[0] = Identity;
        weights[1] = Single;
        var pose = model.CreatePose();
        var still = model.CreatePose();
        Assert.Equal(source.Vertices, pose.Mesh.Vertices);
        Assert.Same(source.Indices, pose.Mesh.Indices);
        Assert.NotSame(still.Mesh.Vertices, pose.Mesh.Vertices);
        Assert.NotSame(source.Vertices, pose.Mesh.Vertices);
        Assert.Equal(source.Surface, pose.Mesh.Surface);
        Assert.Equal(1UL, pose.Mesh.VertexRevision);

        pose.Sample("turn", .75f);
        Near(new(10, 2, 0), pose.BoneWorld(1).Translation);
        Near(new(11.5f, 2.5f, 1), pose.Mesh.Vertices[1].Position);
        Near(Vector3.Normalize(new(3, 1, 0)), pose.Mesh.Vertices[1].Normal);
        Near(new(10, 0, -1), pose.Min);
        Near(new(11.5f, 2.5f, 1), pose.Max);
        Assert.Equal(Vector3.Zero, pose.Mesh.Vertices[2].Normal);
        Assert.Equal(source.Vertices[1].UV, pose.Mesh.Vertices[1].UV);
        Assert.Equal(source.Vertices[1].Color, pose.Mesh.Vertices[1].Color);
        Assert.Equal(2UL, pose.Mesh.VertexRevision);
        Assert.Equal(0UL, source.VertexRevision);
        Assert.Equal(source.Vertices, still.Mesh.Vertices);
        pose.Bind();
        Assert.Equal(3UL, pose.Mesh.VertexRevision);
        Assert.Equal(source.Vertices, pose.Mesh.Vertices);
    }

    [Fact]
    public void AllFourWeightsAreRenormalizedAfterQuantization()
    {
        Bone[] bones = [Root, Root with { Translation = Vector3.UnitX },
            Root with { Translation = Vector3.UnitY }, Root with { Translation = Vector3.UnitZ }];
        var model = new SkinnedModel(new Mesh([Point(new(10))], []), bones, [0, 1, 2, 3],
            [Identity, Identity, Identity, Identity], [new(0, 1, 2, 3, new Vector4(.1f, .2f, .3f, .4f) * .996f)], []);
        Near(new(10.2f, 10.3f, 10.4f), model.CreatePose().Min);
    }

    [Fact]
    public void BlendUsesLocalTransformsShortestArcAndBindDefaultsBeforeParentComposition()
    {
        var pose = Rig(Move(), Turn()).CreatePose();
        pose.Blend("move", 2, "turn", 1, .5f, false);
        Near(new(2, 0, 0), pose.BoneWorld(0).Translation);
        Near(new(2.5f, MathF.Sqrt(.75f), 0), pose.BoneWorld(1).Translation);
        pose.Blend("move", 2, "turn", 1, 0, false);
        Near(new(5, 0, 0), pose.Min);
        pose.Blend("move", 2, "turn", 1, 1, false);
        Near(new(-.5f, MathF.Sqrt(.75f), 0), pose.Min);
        pose.Sample("turn", .5f);
        Near(new(.5f, MathF.Sqrt(.75f), 0), pose.Min);
        pose.Sample("move", -.5f);
        Near(new(4, 0, 0), pose.Min);
        pose.Sample("move", 2);
        Near(Vector3.UnitX, pose.Min);
        pose.Sample("move", -1, false);
        Near(Vector3.UnitX, pose.Min);
    }

    [Fact]
    public void StepKeysAndShortTracksSupportMirroredAndCollapsedScaleWithFiniteNormals()
    {
        var pose = Rig(new MotionClip("scale", [
            new(0, TrackPath.Scale, Interpolation.Step, [0, 1, 2],
                [new(1, 1, 1, 0), new(-2, .5f, 3, 0), Vector4.Zero]),
            new(0, TrackPath.Translation, Interpolation.Linear, [.25f, .5f], [Vector4.UnitY, Vector4.UnitZ])
        ])).CreatePose();
        pose.Sample("scale", 0);
        Near(new(1, 1, 0), pose.Min);
        pose.Sample("scale", .99f);
        Near(new(1, 0, 1), pose.Min);
        pose.Sample("scale", 1);
        Near(new(-2, 0, 1), pose.Min);
        Near(Vector3.Normalize(new(-.5f, 2, 1f / 3)), pose.Mesh.Vertices[0].Normal);
        pose.Sample("scale", 3, false);
        Near(Vector3.UnitZ, pose.Min);
        Near(Vector3.Normalize(Vector3.One), pose.Mesh.Vertices[0].Normal);
    }

    [Fact]
    public void MixedNormalsStayPerpendicularToTangentsUnderHierarchicalScaleAndRotation()
    {
        var mesh = new Mesh([Point(Vector3.Zero, Vector3.One)], []);
        var model = new SkinnedModel(mesh,
            [Root with { Scale = new(2, 3, 4) },
                new("joint", 0, default, Quaternion.CreateFromYawPitchRoll(.2f, .5f, -.7f), new(1, 2, 3))],
            [0, 1], [Identity, Identity], [new(0, 1, 0, 0, new(.25f, .75f, 0, 0))], []);
        var pose = model.CreatePose();
        var blend = pose.BoneWorld(0) * .25f + pose.BoneWorld(1) * .75f;
        var n = pose.Mesh.Vertices[0].Normal;
        Assert.Equal(1, n.Length(), 5);
        Assert.Equal(0, Vector3.Dot(n, Vector3.TransformNormal(new(1, -1, 0), blend)), 5);
        Assert.Equal(0, Vector3.Dot(n, Vector3.TransformNormal(new(0, -1, 1), blend)), 5);
    }

    [Fact]
    public void CubicUsesPerSecondTangentsAndNormalizesQuaternionAfterInterpolation()
    {
        float[] times = [0, 2];
        Vector4[] keys = [default, default, 4 * Vector4.UnitX, -2 * Vector4.UnitX, default, default];
        var clip = new MotionClip("curve", [
            new(0, TrackPath.Translation, Interpolation.CubicSpline, times, keys),
            new(0, TrackPath.Rotation, Interpolation.CubicSpline, times,
                [default, Vector4.UnitW, 4 * Vector4.UnitZ, default, Vector4.UnitW, default])
        ]);
        Array.Clear(keys);
        Array.Clear(times);
        Assert.Equal(2, clip.Duration);
        var pose = Rig(clip).CreatePose();
        pose.Sample("curve", 1);
        Near(new(1.5f, 1, 0), pose.Min);
        pose.Sample("curve", 2, false);
        Near(Vector3.UnitX, pose.Min);
    }

    [Fact]
    public void ConstantTracksAndDegenerateCubicRotationsStayDefined()
    {
        var pose = Rig(new("constant", [new(0, TrackPath.Translation, Interpolation.Step, [0], [Vector4.UnitY])]),
            new("antipodes", [new(0, TrackPath.Rotation, Interpolation.CubicSpline, [0, 1],
                [default, Vector4.UnitW, default, default, -Vector4.UnitW, default])])).CreatePose();
        pose.Sample("constant", -100);
        Near(new(1, 1, 0), pose.Max);
        pose.Sample("antipodes", .5f);
        Near(Vector3.UnitX, pose.Max);
    }

    [Fact]
    public void InvalidHierarchyBindingsAndWeightsFailAtConstruction()
    {
        var mesh = new Mesh([Point(default)], []);
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root with { Parent = 0 }], [0], [Identity], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0, 0], [Identity, Identity], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [1], [Identity], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0], [], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0], [default], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0], [Matrix4x4.CreateScale(0)], [Single], []));
        Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0], [Identity], [], []));
        foreach (var w in new[] { default, Single with { D = 1 }, Single with { Weights = new(2, -1, 0, 0) },
            Single with { Weights = new(float.NaN) }, Single with { Weights = Vector4.One } })
            Assert.Throws<ArgumentException>(() => new SkinnedModel(mesh, [Root], [0], [Identity], [w], []));
    }

    [Fact]
    public void InvalidTracksClipsAndSampleArgumentsFailBeforeDeformation()
    {
        static BoneTrack Track(float[] times) => new(0, TrackPath.Translation, Interpolation.Linear, times, [default, default]);
        Assert.Throws<ArgumentException>(() => Track([1, 1]));
        Assert.Throws<ArgumentException>(() => Track([-1, 1]));
        Assert.Throws<ArgumentException>(() => Track([0, float.NaN]));
        Assert.Throws<ArgumentException>(() => new BoneTrack(0, TrackPath.Rotation, Interpolation.Linear, [0], [default]));
        Assert.Throws<ArgumentException>(() => new BoneTrack(0, TrackPath.Scale, Interpolation.CubicSpline, [0], [default]));
        Assert.Throws<ArgumentException>(() => new MotionClip("duplicate", [Track([0, 1]), Track([0, 1])]));
        Assert.Throws<ArgumentException>(() => Rig(Move(), Move()));
        Assert.Throws<ArgumentException>(() => Rig(Turn(2)));
        var pose = Rig(Move()).CreatePose();
        Assert.Throws<ArgumentException>(() => pose.Sample("invalid", 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.Sample("move", float.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.Blend("move", 0, "move", 1, 1.1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => pose.BoneWorld(-1));
        Assert.Equal(1UL, pose.Mesh.VertexRevision);
    }

    [Fact]
    public void RepeatedSamplingBlendingAndBindingReuseAllBuffersWithoutAllocations()
    {
        var pose = Rig(Move(), Turn()).CreatePose();
        var mesh = pose.Mesh;
        var vertices = mesh.Vertices;
        void Animate()
        {
            pose.Bind();
            pose.Sample("turn", .5f);
            pose.Blend("move", 1, "turn", .5f, .5f);
        }
        Animate();
        var expected = vertices[0];
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) Animate();
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, allocated);
        Assert.Same(mesh, pose.Mesh);
        Assert.Same(vertices, pose.Mesh.Vertices);
        Assert.Equal(expected, vertices[0]);
    }
}
