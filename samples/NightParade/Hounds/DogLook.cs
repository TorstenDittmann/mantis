using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>The materials and models of the dog, made once and shared by all dogs.</summary>
internal static class DogLook
{
    private static readonly Assets Store = Assets.Load(typeof(DogLook).Assembly);
    public static ShaderMaterial Skin => field ??= Store.Surface("hounds_skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f) { Scatter = new(.35f, .12f, .08f), ScatterDepth = .004f }, new MaterialState { Blend = MaterialBlend.Opaque });
    private static ShaderMaterial Fur => field ??= Store.Surface("hounds_fur").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .016f, Backlight: .7f, Upright: true) });
    private static ShaderMaterial Hair => field ??= Store.Surface("hounds_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f) { Hair = new HairShading(Depth: .016f, Backlight: .8f) });

    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];
    /// <summary>0 for a dog one can touch, 1 across a clearing, 2 far off.</summary>
    public static SkinnedModel Model(int level) => Models[level] ??= DogBody.Build(Skin, Fur, Hair, level switch
    {
        0 => new(.0120f, .0030f, .0044f, 13, 19000, .0008f),
        1 => new(.0170f, .0060f, .0110f, 7, 5000, .0017f),
        _ => new(.0260f, .0120f, .0200f, 3, 700, .0060f)
    });
    public static int Level(float far) => far < 2.2f ? 0 : far < 9 ? 1 : 2;
}

/// <summary>Draws one dog between two ticks.</summary>
internal sealed class DogSight(DogMotion motion)
{
    private readonly SkinPose?[] _poses = new SkinPose?[3];
    /// <summary>How wet it is, and how much blood is on it, from 0 to 1.</summary>
    public float Wet, Blood;

    public void Draw(Scene scene, Vector3 eye, float blend, string id = "dog", int level = -1)
    {
        var (from, to) = (motion.PlaceBefore, motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        if (level < 0) level = DogLook.Level(Vector3.Distance(at + new Vector3(0, .4f, 0), eye));
        var pose = _poses[level] ??= DogLook.Model(level).CreatePose(SkinningMode.Gpu); pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count;
        pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * Matrix4x4.CreateTranslation(at), new(0, Wet, Blood, motion.Bristle));
        // The skin alone casts the shadow. Hairs are thinner than a texel of the map and only leave specks.
        for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = id, Passes = scene.Batches[i].Mesh.Shading != DogLook.Skin ? scene.Batches[i].Passes & ~RenderPass.Shadow : scene.Batches[i].Passes };
    }
}
