using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The materials and the models of the dogs, made once. All dogs share them and differ by the coat in the instance.</summary>
internal static class HoundLook
{
    private static ShaderMaterial Skin => field ??= Stock.Core.Surface("creatures_hound").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque });
    private static ShaderMaterial Fur => field ??= Stock.Core.Surface("creatures_houndfur").CreateMaterial(new PbrMaterial(Vector4.One, 0, .46f) { Hair = new HairShading(Depth: .018f, Backlight: .8f) }, new MaterialState { Blend = MaterialBlend.Opaque });
    private static SkinnedModel? _near, _middle, _far, _speck;
    /// <summary>Builds all four behind the page, a little at a time.</summary>
    public static IEnumerable<bool> Load()
    {
        if (_speck == null) foreach (var step in HoundBody.Build(Skin, Fur, .046f, 0, 0)) { _speck = step?.Drawn() ?? _speck; yield return true; }
        if (_far == null) foreach (var step in HoundBody.Build(Skin, Fur, .022f, 1200, .018f)) { _far = step?.Drawn() ?? _far; yield return true; }
        if (_middle == null) foreach (var step in HoundBody.Build(Skin, Fur, .015f, 4200, .0098f)) { _middle = step?.Drawn() ?? _middle; yield return true; }
        if (_near == null) foreach (var step in HoundBody.Build(Skin, Fur, .008f, 30000, .0034f)) { _near = step?.Drawn() ?? _near; yield return true; }
    }
    public static void Forget() => _near = _middle = _far = null;
    public static SkinnedModel Near => _near ??= Sip.Whole(HoundBody.Build(Skin, Fur, .008f, 30000, .0034f)).Drawn();
    public static SkinnedModel Middle => _middle ??= Sip.Whole(HoundBody.Build(Skin, Fur, .015f, 4200, .0098f)).Drawn();
    public static SkinnedModel Far => _far ??= Sip.Whole(HoundBody.Build(Skin, Fur, .022f, 1200, .018f)).Drawn();

    /// <summary>For a dog that is only a few points of the picture: no hair, no teeth, no lids.</summary>
    public static SkinnedModel Speck => _speck ??= Sip.Whole(HoundBody.Build(Skin, Fur, .046f, 0, 0)).Drawn();

    [ModuleInitializer]
    internal static void Turntable()
    {
        Add("dog", 1, null, 0); Add("juno", 0, null, 0); foreach (string act in (string[])["sit", "lie", "sleep", "howl", "bark", "growl", "fear", "eat", "sniff", "pull", "listen", "greet", "play", "hang", "bite", "dead"]) Add("dog-" + act, act is "greet" or "play" or "listen" ? 0 : 2 + act.Length % 4, act, 0); Add("dog-walk", 1, null, 1); Add("dog-trot", 0, null, 3); Add("dog-run", 3, null, 7);
        Show.Add("dogs", Pack, 3.2f); Show.Add("dogs-far", Distant, 3.2f);
        static void Distant(Scene scene, float tick) { for (int i = 0; i < 6; i++) { var motion = new HoundMotion(i / 2 * 7 + 1); for (int t = 0; t < 90; t++) motion.Tick(new(new(0, 0, i > 3 ? -3 * t / 60f : 0), 0, null, t, null, false, 0), at => at with { Y = 0 }); var pose = (i % 2 == 0 ? Far : Speck).CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); pose.AddTo(scene, Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(i * 1.3f - 3.2f, 0, 0), new(1 + i / 2, 0, 0, .3f)); } }
        static void Add(string name, int coat, string? act, float pace)
        {
            HoundMotion? motion = null; SkinPose? pose = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                motion ??= new(3); while (done <= tick) { motion.Tick(new(new(0, 0, -pace * done / 60f), 0, act, done, null, act == "dead", act == null && coat == 0 && pace == 0 ? 1 : 0), at => at with { Y = 0 }); done++; } pose ??= Near.CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); pose.AddTo(scene, Matrix4x4.Identity, new(coat, MathF.Floor(motion.Dread * 8), 0, .3f)); if (coat == 0) Knitted.On(scene, motion, 1, Matrix4x4.Identity);
            }, 1.35f);
        }
        static void Pack(Scene scene, float tick) { for (int i = 0; i < 6; i++) { var motion = new HoundMotion(i * 7 + 1, i % 4); for (int t = 0; t < 60 + tick; t++) motion.Tick(new(default, 0, null, t, null, false, 0), at => at with { Y = 0 }); var pose = Middle.CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); pose.AddTo(scene, Matrix4x4.CreateTranslation(i % 3 * .9f - .9f, 0, i / 3 * 1.3f - .6f), new(i, 0, 0, i * .23f % 1)); } }
    }
}
