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
    public static ShaderMaterial Fur => field ??= Store.Surface("hounds_fur").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .016f, Backlight: .7f, Upright: true) });
    public static ShaderMaterial Hair => field ??= Store.Surface("hounds_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .45f) { Hair = new HairShading(Depth: .016f, Backlight: .8f) });

    /// <summary>Locks that lie along the body.</summary>
    public static ShaderMaterial Lock => field ??= Store.Surface("hounds_lock").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .010f, Backlight: .25f) }, new MaterialState { Blend = MaterialBlend.Opaque });

    /// <summary>The short hair of the face.</summary>
    public static ShaderMaterial Plush => field ??= Store.Surface("hounds_plush").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { Hair = new HairShading(Depth: .006f, Backlight: .2f) }, new MaterialState { Blend = MaterialBlend.Opaque });

    private static readonly SkinnedModel?[] Models = new SkinnedModel?[DogBody.Levels.Length];
    /// <summary>0 for a dog one can touch, 1 beside you, 2 across a clearing, 3 far off, 4 what casts its shadow.</summary>
    public static SkinnedModel Model(int level) => Models[level] ??= DogCoat.Grow(Kept.Load("dog-" + DogBody.Levels[level].Name), DogBody.Levels[level].Detail.Shells, Skin, Fur, Hair, lock_: Lock, plush: Plush);
    public const int Shade = 4;
    public static int Level(float far) => far < 1.7f ? 0 : far < 5 ? 1 : far < 14 ? 2 : 3;
}

/// <summary>Draws one dog between two ticks.</summary>
internal sealed class DogSight(DogMotion motion)
{
    private readonly SkinPose?[] _poses = new SkinPose?[DogBody.Levels.Length];
    /// <summary>How wet it is, and how much blood is on it, from 0 to 1.</summary>
    public float Wet, Blood;
    /// <summary>Lights with this layer fall on the dog and on nothing else.</summary>
    public const int Own = 1 << 10;

    public void Draw(Scene scene, Vector3 eye, float blend, string id = "dog", int level = -1)
    {
        var (from, to) = (motion.PlaceBefore, motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        if (level < 0) level = DogLook.Level(Vector3.Distance(at + new Vector3(0, .4f, 0), eye));
        // A smooth body as wide as the fur casts the shadow. Hairs are thinner than a texel of the map and only leave specks.
        Add(level, RenderPass.Shadow, false); Add(DogLook.Shade, RenderPass.Shadow, true);

        void Add(int model, RenderPass shadow, bool only)
        {
            var pose = _poses[model] ??= DogLook.Model(model).CreatePose(SkinningMode.Gpu); pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count;
            pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * Matrix4x4.CreateTranslation(at), new(0, Wet, Blood, motion.Bristle));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = only ? id + "-shade" : id, Layers = only ? scene.Batches[i].Layers : scene.Batches[i].Layers | Own, Passes = only ? scene.Batches[i].Passes & shadow : scene.Batches[i].Passes & ~shadow };
        }
    }
}
