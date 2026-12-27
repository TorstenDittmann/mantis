using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Hounds;

/// <summary>Draws the hind between two ticks.</summary>
internal sealed class HindSight(HindMotion motion)
{
    private static Stock Models => Pelts.Of(Kin.Hind);
    private readonly Stock.Poses _poses = Models.Own();

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        var (from, to) = (motion.PlaceBefore, motion.Place); var at = Vector3.Lerp(from.At, to.At, blend); float turn = to.Turn - from.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau;
        Add(level >= 0 ? level : Vector3.Distance(at, eye) is var far && far < 5 ? 0 : far < 12 ? 1 : far < 26 ? 2 : HindBody.Levels.Length - 1, false); if (Vector3.Distance(at, eye) < 32) Add(HindBody.Levels.Length - 1, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model]; pose.Blend(motion.Before, motion.Bones, blend); int first = scene.Batches.Count;
            pose.AddTo(scene, Matrix4x4.CreateRotationY(-(from.Turn + turn * blend)) * Matrix4x4.CreateTranslation(at), new(1, 0, 0, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "hind-shade" : "hind", ShadowCascades = 0b0011, Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }
}
