using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The materials and the models of the penguins, made once.</summary>
internal static class BirdLook
{
    private static ShaderMaterial Skin => field ??= Stock.Core.Surface("creatures_bird").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f) { Scatter = new(.32f, .14f, .10f), ScatterDepth = .012f }, new MaterialState { Blend = MaterialBlend.Opaque });
    private static ShaderMaterial Down => field ??= Stock.Core.Surface("creatures_bird").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f) { Hair = new HairShading(Depth: .014f, Backlight: .7f) }, new MaterialState { Blend = MaterialBlend.Opaque });
    private static SkinnedModel? _near, _middle, _far;
    public static SkinnedModel Near => _near ??= BirdBody.Build(Skin, Down, .011f, 17000, .0060f);
    public static SkinnedModel Middle => _middle ??= BirdBody.Build(Skin, Down, .020f, 3600, .013f);
    public static SkinnedModel Far => _far ??= BirdBody.Build(Skin, Down, .034f, 0, .02f);

    /// <summary>The same three for the small ones of the shore.</summary>
    public static SkinnedModel[] Small => field ??= [BirdBody.Build(Skin, Down, .011f, 20000, .0042f, true), BirdBody.Build(Skin, Down, .020f, 3600, .010f, true), BirdBody.Build(Skin, Down, .024f, 0, .02f, true)];

    [ModuleInitializer]
    internal static void Turntable()
    {
        Add("bird", null, 0, true); Add("bird-walk", null, .8f, true); Add("bird-run", null, 2.4f, true); foreach (string act in (string[])["call", "fear", "sleep", "peck", "bite", "preen", "dead"]) Add("bird-" + act, act, 0, true); Add("penguin", null, 0, false); Add("penguin-walk", null, 1.0f, false);
        static void Add(string name, string? act, float pace, bool blind)
        {
            BirdMotion? motion = null; SkinPose? pose = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                motion ??= new(3); while (done <= tick) { int t = done % (act == "bite" ? 70 : 240); motion.Tick(new(new(0, 0, -pace * done / 60f), 0, act, t, null, act == "dead", blind), at => at with { Y = 0 }); done++; } pose ??= (blind ? Near : Small[0]).CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); float size = blind ? 1 : .38f; pose.AddTo(scene, Matrix4x4.CreateScale(blind ? 1 : size * 1.12f, size, blind ? 1 : size * 1.12f), new(blind ? 0 : 1, 0, 0, .3f));
            }, blind ? 2.1f : .9f);
        }
    }
}
