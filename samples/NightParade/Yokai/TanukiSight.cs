using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using static MantisProject.Hounds.TanukiBody;

namespace MantisProject.Yokai;

/// <summary>Draws a tanuki between two ticks. It moves as a fox does, a third larger, so whoever moves it uses <see cref="Tick"/>.</summary>
internal sealed class TanukiSight(int seed = 0)
{
    public const float Size = 1.42f;
    public readonly FoxMotion Motion = new(seed);
    /// <summary>As <see cref="FoxMotion.Tick"/>, in the metres of the world.</summary>
    public void Tick(Vector3 feet, float yaw, FoxAct act, int ticks, Vector3? watch = null, float dark = 0, float slope = 0) => Motion.Tick(feet / Size, yaw, act, ticks, watch / Size, dark, slope);

    private static readonly SkinnedModel?[] Models = new SkinnedModel?[Levels.Length]; private static Task? _coming;
    private static SkinnedModel Model(int level) => Models[level] ??= DogCoat.Grow(CatSight.Painted(Paint, Kept.Load("tanuki-" + Levels[level].Name)), Levels[level].Detail.Shells, DogLook.Skin, DogLook.Fur, DogLook.Hair, TanukiBody.Frame);
    /// <summary>Makes it beside the game. True when it can be drawn without a stop.</summary>
    public static bool Ready()
    {
        if (OperatingSystem.IsBrowser() || Show.Still) return true; var task = _coming ??= Backstage.Run(() => { for (int i = 0; i < Levels.Length; i++) Model(i); }); if (task.IsFaulted) task.GetAwaiter().GetResult(); return task.IsCompleted;
    }
    public static IEnumerable<Action> Parts() { for (int i = 0; i < Levels.Length; i++) { int level = i; yield return () => Model(level); } }

    private readonly SkinPose?[] _poses = new SkinPose?[Levels.Length];
    /// <summary>The way from its own space into the world.</summary>
    public Matrix4x4 Place(float blend) => Motion.Set_(blend) * Matrix4x4.CreateScale(Size);
    /// <summary>The top of its head, where the leaf lies.</summary>
    public Matrix4x4 Crown(float blend)
    {
        var (a, b) = (Motion.Before[FoxBody.Skull], Motion.Bones[FoxBody.Skull]); var turn = Quaternion.Slerp(a.Rotation, b.Rotation, blend) * Quaternion.Conjugate(FoxBody.Bind[FoxBody.Skull].Turn); var at = Vector3.Lerp(a.Translation, b.Translation, blend) + Vector3.Transform(new Vector3(0, .536f, -.278f) - FoxBody.Bind[FoxBody.Skull].At, turn);
        return Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at) * Place(blend);
    }

    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        if (!Ready()) return; var place = Place(blend); Add(level >= 0 ? level : Vector3.Distance(place.Translation, eye) < 7 ? 0 : 1, false); Add(2, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model] ??= Model(model).CreatePose(SkinningMode.Gpu); pose.Blend(Motion.Before, Motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, place, new(10, 0, 0, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "tanuki-shade" : "tanuki", Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }

    public static void Shows()
    {
        foreach (var act in (FoxAct[])[FoxAct.Stands, FoxAct.Goes, FoxAct.Sits, FoxAct.Drums, FoxAct.Begs]) { TanukiSight? one = null; int steps = 0; Show.Add("tanuki-" + act.ToString().ToLowerInvariant(), c => { one ??= new(3); for (; steps <= c.Time * 60; steps++) one.Tick(default(Vector3) + (act == FoxAct.Goes ? new Vector3(MathF.Sin(.6f), 0, -MathF.Cos(.6f)) * (steps * .012f - .5f) : default), .6f, act, steps, null, .2f); one.Draw(c.Scene, c.Eye, 1, 0); }); }
    }
}
