using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Hounds;

/// <summary>Draws the hind between two ticks.</summary>
internal sealed class HindSight(HindMotion motion)
{
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[HindBody.Levels.Length];
    private static SkinnedModel Model(int level) => Models[level] ??= DogCoat.Grow(Kept.Load("hind-" + HindBody.Levels[level].Name), HindBody.Levels[level].Detail.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, HindBody.Frame);
    private readonly SkinPose?[] _poses = new SkinPose?[HindBody.Levels.Length];

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        var (from, to) = (motion.PlaceBefore, motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        Add(level >= 0 ? level : Vector3.Distance(at, eye) < 7 ? 0 : 1, false); Add(HindBody.Levels.Length - 1, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model] ??= Model(model).CreatePose(SkinningMode.Gpu); pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count;
            pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * Matrix4x4.CreateTranslation(at), new(1, 0, 0, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "hind-shade" : "hind", Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }
}
