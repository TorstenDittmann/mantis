using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class MorphTests
{
    private const int Side = 8;

    // A bumpy sheet over two joints, with a rigid tooth that shares the jaw's shape.
    private static SkinnedModel Rig(bool normals = false, params MotionClip[] clips)
    {
        var vertices = new Vertex[Side * Side];
        var weights = new SkinWeights[vertices.Length];
        var open = new Vector3[vertices.Length];
        var smile = new Vector3[vertices.Length];
        for (int y = 0; y < Side; y++)
        for (int x = 0; x < Side; x++)
        {
            int i = y * Side + x;
            float u = x / (Side - 1f), v = y / (Side - 1f);
            vertices[i] = new(new(u, v, 0), Vector3.UnitZ, Vector4.One, new(u, v));
            weights[i] = new(0, 1, 0, 0, new(1 - v, v, 0, 0));
            if (v < .5f) open[i] = new(0, -.4f * (.5f - v), .3f * (.5f - v));
            if (u > .5f) smile[i] = new(.2f * (u - .5f), .5f * (u - .5f), 0);
        }
        List<uint> indices = [];
        for (int y = 0; y + 1 < Side; y++)
        for (int x = 0; x + 1 < Side; x++)
        {
            uint a = (uint)(y * Side + x), b = a + 1, c = a + Side, d = c + 1;
            indices.AddRange([a, b, c, b, d, c]);
        }
        var up = Enumerable.Repeat(new Vector3(.5f, 0, 0), vertices.Length).ToArray();
        var tooth = new Mesh([new(default, Vector3.UnitZ, Vector4.One, default), new(new(.1f, 0, 0), Vector3.UnitZ, Vector4.One, default),
            new(new(0, .1f, 0), Vector3.UnitZ, Vector4.One, default)], [0, 1, 2]);
        return new SkinnedModel([
            new SkinPart("face", new Mesh(vertices, [.. indices]), [0, 1], [Matrix4x4.Identity, Matrix4x4.Identity], weights,
                new("smile", smile), new("open", open, normals ? up : null) { Default = .25f }),
            SkinPart.Rigid("tooth", tooth, 1, new MorphTarget("open", [new(0, -1, 0), new(0, -1, 0), new(0, -1, 0)]))
        ], [new("root", -1, default, Quaternion.Identity, Vector3.One), new("tip", 0, default, Quaternion.Identity, Vector3.One)], clips);
    }

    private static Vertex[] Shown(SkinPose pose, int part) => pose.Meshes[part].Skin?.Deformed() ?? pose.Meshes[part].Vertices;

    [Fact]
    public void PartsShareShapesByNameAndStartAtTheDefaults()
    {
        var rig = Rig();
        Assert.Equal(["smile", "open"], rig.Morphs);
        Assert.Equal([0, .25f], rig.MorphDefaults);
        Assert.Equal(1, rig.FindMorph("open"));
        Assert.Throws<KeyNotFoundException>(() => rig.FindMorph("frown"));
        var pose = rig.CreatePose();
        Assert.Equal([0, .25f], pose.Morphs.ToArray());
        Assert.Equal(-.25f, Shown(pose, 1)[0].Position.Y);
        pose.SetMorphs([0, 1]);
        Assert.Equal(-1, Shown(pose, 1)[0].Position.Y);
        Assert.Equal(-.2f, Shown(pose, 0)[0].Position.Y, 5);
        pose.Bind();
        Assert.Equal(-.25f, Shown(pose, 1)[0].Position.Y);
        Assert.Throws<ArgumentException>(() => pose.SetMorphs([1]));
        Assert.Throws<ArgumentException>(() => pose.SetMorphs([float.NaN, 0]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShapesWithoutNormalsTurnWithTheirSurface(bool authored)
    {
        var pose = Rig(authored).CreatePose();
        pose.SetMorphs([0, 1]);
        var moved = Shown(pose, 0)[0].Normal;
        Assert.Equal(1, moved.Length(), 5);
        // The opened part leans forward by .3 for each .4 it stretches down, on top of its own unit length.
        var expected = authored ? Vector3.Normalize(new(.5f, 0, 1)) : Vector3.Normalize(new Vector3(0, .3f, 1.4f));
        Assert.True(Vector3.Distance(expected, moved) < 1e-4f, $"{moved}");
        if (!authored) Assert.Equal(Vector3.UnitZ, Shown(pose, 0)[^1].Normal);
    }

    [Fact]
    public void GpuPosesMatchTheCpuAndTheirBoundsHoldEveryWeight()
    {
        var rig = Rig();
        var cpu = rig.CreatePose();
        var gpu = rig.CreatePose(SkinningMode.Gpu);
        Bone[] bones = [.. rig.Bones];
        var random = new Random(4);
        for (int i = 0; i < 40; i++)
        {
            float[] weights = [random.NextSingle() * 3 - 1, random.NextSingle() * 3 - 1];
            bones[1] = bones[1] with { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, random.NextSingle() * 3) };
            cpu.SetLocal(bones, weights);
            gpu.SetLocal(bones, weights);
            for (int part = 0; part < 2; part++)
            {
                Assert.Equal(Shown(cpu, part), Shown(gpu, part));
                var skin = gpu.Meshes[part].Skin!;
                foreach (var v in Shown(gpu, part))
                    Assert.True(Vector3.Max(skin.Min - v.Position, v.Position - skin.Max) is var o && MathF.Max(o.X, MathF.Max(o.Y, o.Z)) < 1e-5f);
            }
        }
    }

    [Fact]
    public void OnlyPartsWhoseShapesMovedChange()
    {
        var pose = Rig().CreatePose(SkinningMode.Gpu);
        var before = pose.Meshes.Select(m => m.Skin!.Revision).ToArray();
        pose.SetMorphs(pose.Morphs.ToArray());
        Assert.Equal(before, pose.Meshes.Select(m => m.Skin!.Revision));
        pose.SetMorphs([1, .25f]);
        Assert.Equal([before[0] + 1, before[1]], pose.Meshes.Select(m => m.Skin!.Revision));
        // Vertices that no shape moves take no space: 49 starts and 7 words for each vertex a shape reaches.
        var skin = pose.Meshes[0].Skin!;
        Assert.Equal(Side * Side + 1 + 7 * (int)skin.MorphTable[Side * Side], skin.MorphTable.Length);
        Assert.True(skin.MorphTable[Side * Side] < Side * Side * 2);
    }

    [Fact]
    public void ClipsBlendShapesWithBones()
    {
        var talk = new MotionClip("talk", [], new MorphTrack(1, Interpolation.Linear, [0, 2], [0, 1]));
        var curve = new MotionClip("curve", [new(1, TrackPath.Translation, Interpolation.Linear, [0, 1], [default, Vector4.UnitX])],
            new MorphTrack(0, Interpolation.CubicSpline, [0, 1], [0, 0, 0, 0, 1, 0]), new MorphTrack(1, Interpolation.Step, [0, .5f], [.1f, .9f]));
        var rig = Rig(clips: [talk, curve]);
        Assert.Equal(2, talk.Duration);
        var pose = rig.CreatePose();
        pose.Sample("talk", .5f);
        Assert.Equal([0, .25f], pose.Morphs.ToArray());
        pose.Sample("talk", 5, loop: false);
        Assert.Equal([0, 1], pose.Morphs.ToArray());
        pose.Sample("curve", .25f);
        Assert.Equal([.15625f, .1f], pose.Morphs.ToArray());
        pose.Blend("talk", 1, "curve", .5f, .5f);
        Assert.Equal([.25f, .7f], pose.Morphs.ToArray());
        // Laying a clip over another changes only its own channels.
        float[] weights = [.8f, .8f];
        talk.SampleMorphs(weights, 1, loop: false);
        Assert.Equal([.8f, .5f], weights);
        Bone[] bones = [.. rig.Bones];
        curve.Sample(bones, weights, .5f);
        Assert.Equal(.5f, bones[1].Translation.X);
        Assert.Equal([.5f, .9f], weights);
        pose.Blend(rig.Bones.ToArray(), bones, [0, 0], [1, .5f], .5f);
        Assert.Equal([.5f, .25f], pose.Morphs.ToArray());
        Assert.Equal(.25f, pose.BoneWorld(1).Translation.X);
        Assert.Throws<ArgumentException>(() => talk.SampleMorphs(new float[1], 0));
        Assert.Throws<ArgumentException>(() => new MotionClip("none", []));
        Assert.Throws<ArgumentException>(() => new MotionClip("twice", [], talk.Morphs[0], talk.Morphs[0]));
        Assert.Throws<ArgumentException>(() => Rig(clips: new MotionClip("far", [], new MorphTrack(2, Interpolation.Step, [0], [0]))));
    }

    [Fact]
    public void AnimatorsBlendShapesAndMasksLeaveThemAlone()
    {
        MotionClip Hold(string name, float smile) => new(name, [new(0, TrackPath.Translation, Interpolation.Step, [0, 1], [default, default])],
            new MorphTrack(0, Interpolation.Step, [0, 1], [smile, smile]));
        var rig = Rig(clips: [Hold("happy", 1), Hold("flat", 0), new MotionClip("still", [new(0, TrackPath.Translation, Interpolation.Step, [0], [default])])]);
        Animator Build(string below, string above, BoneMask? mask, LayerBlend blend = LayerBlend.Override) => new AnimatorGraph(rig, [], [
            new("base", [new(below, new ClipMotion(below))], []),
            new("top", [new(above, new ClipMotion(above))], []) { Mask = mask, Weight = .5f, Blend = blend }
        ]).CreateAnimator();
        var pose = rig.CreatePose();
        Build("flat", "happy", null).Apply(pose);
        Assert.Equal([.5f, .25f], pose.Morphs.ToArray());
        Build("happy", "happy", null, LayerBlend.Additive).Apply(pose);
        Assert.Equal([1.5f, .25f], pose.Morphs.ToArray());
        Build("flat", "happy", new BoneMask(rig, ("root", 1))).Apply(pose);
        Assert.Equal([0, .25f], pose.Morphs.ToArray());
        var weights = new float[2];
        Build("flat", "happy", new BoneMask(rig, ("root", 1)) { Morphs = .5f }).Evaluate(new Bone[2], weights);
        Assert.Equal([.25f, .25f], weights);
        // Without a clip that moves a shape, the game's own weights stay.
        pose.SetMorphs([.7f, .6f]);
        Build("still", "still", null).Apply(pose);
        Assert.Equal([.7f, .6f], pose.Morphs.ToArray());
    }

    [Fact]
    public void ShapesAreValidated()
    {
        var mesh = new Mesh([new(default, Vector3.UnitZ, Vector4.One, default)], []);
        void Fails(params MorphTarget[] shapes) => Assert.Throws<ArgumentException>(() => SkinPart.Rigid("part", mesh, 0, shapes));
        Fails(new MorphTarget("a", []));
        Fails(new MorphTarget("", [default]));
        Fails(new MorphTarget("a", [default]), new MorphTarget("a", [default]));
        Fails(new MorphTarget("a", [new(float.NaN)]));
        Fails(new MorphTarget("a", [default], []));
    }
}
