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

    private static readonly Hounds.Stock Models = new(Levels.Length, Model);
    private static SkinnedModel Model(int level) => DogCoat.Grow(CatSight.Painted(Paint, Kept.Load("tanuki-" + Levels[level].Name)), DogLook.Skin, TanukiBody.Frame);
    /// <summary>Makes it beside the game. True when it can be drawn without a stop.</summary>
    public static bool Ready() => Models.Ready();
    public static IEnumerable<Action> Parts() { for (int i = 0; i < Levels.Length; i++) { int level = i; yield return () => Models.Model(level); } }

    private readonly Hounds.Stock.Poses _poses = Models.Own();
    /// <summary>The way from its own space into the world.</summary>
    public Matrix4x4 Place(float blend) => Fallen <= 0 ? Motion.Set_(blend) * Matrix4x4.CreateScale(Size) : Lies * Motion.Set_(blend) * Matrix4x4.CreateScale(Size);
    /// <summary>How far it has fallen on its side, all four legs stiff, from 0 to 1. It is not dead. It only wants you to think so.</summary>
    public float Fallen; /// <summary>How wet its coat is.</summary>
    public float Wet;
    private Matrix4x4 Lies => Matrix4x4.CreateTranslation(0, -.20f, 0) * Matrix4x4.CreateRotationZ(1.62f * Fallen) * Matrix4x4.CreateTranslation(0, .20f - .085f * Fallen, 0);
    /// <summary>The top of its head, where the leaf lies.</summary>
    public Matrix4x4 Crown(float blend)
    {
        var (a, b) = (Motion.Before[FoxBody.Skull], Motion.Bones[FoxBody.Skull]); var turn = Quaternion.Slerp(a.Rotation, b.Rotation, blend) * Quaternion.Conjugate(FoxBody.Bind[FoxBody.Skull].Turn); var at = Vector3.Lerp(a.Translation, b.Translation, blend) + Vector3.Transform(new Vector3(0, .536f, -.278f) - FoxBody.Bind[FoxBody.Skull].At, turn);
        return Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at) * Place(blend);
    }

    public void Shine(Canvas canvas) { if (Ready()) FoxSight.Shine(canvas, Motion.Before, Motion.Bones, Place(canvas.Blend), seed); }
    public void Draw(Scene scene, Vector3 eye, float blend, int level = -1)
    {
        if (!Ready()) return; var place = Place(blend); Add(level >= 0 ? level : Pelts.Level(place.Translation, eye, 3.2f, 16), false); if (Vector3.Distance(place.Translation, eye) < 20) Add(2, true);
        void Add(int model, bool shadow)
        {
            var pose = _poses[model]; pose.Blend(Motion.Before, Motion.Bones, blend); int first = scene.Batches.Count; pose.AddTo(scene, place, new(10, Wet, 0, 0));
            for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = shadow ? "tanuki-shade" : "tanuki", Passes = shadow ? scene.Batches[i].Passes & RenderPass.Shadow : scene.Batches[i].Passes & ~RenderPass.Shadow };
        }
    }

    public static void Shows()
    {
        foreach (var act in (FoxAct[])[FoxAct.Stands, FoxAct.Goes, FoxAct.Sits, FoxAct.Drums, FoxAct.Begs]) { TanukiSight? one = null; int steps = 0; Show.Add("tanuki-" + act.ToString().ToLowerInvariant(), c => { one ??= new(3); for (; steps <= c.Time * 60; steps++) one.Tick(default(Vector3) + (act == FoxAct.Goes ? new Vector3(MathF.Sin(.6f), 0, -MathF.Cos(.6f)) * (steps * .012f - .5f) : default), .6f, act, steps, null, .2f); one.Draw(c.Scene, c.Eye, 1); }); }
    }
}
