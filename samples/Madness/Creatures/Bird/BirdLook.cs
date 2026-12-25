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
    private static readonly SkinnedModel?[] _tall = new SkinnedModel?[3], _small = new SkinnedModel?[3];
    private static IEnumerable<SkinnedModel?> Build(bool small, int kind) => (small, kind) switch
    {
        (false, 0) => BirdBody.Build(Skin, Down, .011f, 46000, .0062f), (false, 1) => BirdBody.Build(Skin, Down, .020f, 11000, .0125f), (false, _) => BirdBody.Build(Skin, Down, .034f, 0, .02f),
        (true, 0) => BirdBody.Build(Skin, Down, .011f, 40000, .0060f, true), (true, 1) => BirdBody.Build(Skin, Down, .020f, 9000, .0125f, true), (true, _) => BirdBody.Build(Skin, Down, .024f, 0, .02f, true),
    };
    /// <summary>One of the tall white ones of the deep or of the small ones of the shore: 0 for close by, 1 for some steps away, 2 for far.</summary>
    public static SkinnedModel Of(bool small, int kind) => (small ? _small : _tall)[kind] ??= Sip.Whole(Build(small, kind)).Drawn();
    /// <summary>Builds the three of a kind behind the page, a little at a time.</summary>
    public static IEnumerable<bool> Load(bool small) { var into = small ? _small : _tall; for (int k = 2; k >= 0; k--) if (into[k] == null) foreach (var step in Build(small, k)) { into[k] = step?.Drawn() ?? into[k]; yield return true; } }

    public static void Forget(bool small) => Array.Clear(small ? _small : _tall);

    [ModuleInitializer]
    internal static void Turntable()
    {
        Add("bird", null, 0, true); Add("bird-walk", null, .8f, true); Add("bird-run", null, 2.4f, true); foreach (string act in (string[])["call", "fear", "sleep", "peck", "bite", "preen", "dead"]) Add("bird-" + act, act, 0, true); Add("penguin", null, 0, false); Add("penguin-slip", "slip", 0, false); Add("penguin-bow", "bow", 0, false); Add("penguin-walk", null, 1.0f, false);
        static void Add(string name, string? act, float pace, bool blind)
        {
            BirdMotion? motion = null; SkinPose? pose = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                motion ??= new(3); while (done <= tick) { int t = done % (act == "bite" ? 70 : 240); motion.Tick(new(new(0, 0, -pace * done / 60f), 0, act, t, null, act == "dead", blind), at => at with { Y = 0 }); done++; } pose ??= Of(!blind, 0).CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); float size = blind ? 1 : .38f; pose.AddTo(scene, Matrix4x4.CreateScale(blind ? 1 : size * 1.12f, size, blind ? 1 : size * 1.12f), new(blind ? 0 : 1, 0, 0, .3f));
            }, blind ? 2.1f : .9f);
        }
    }
}
