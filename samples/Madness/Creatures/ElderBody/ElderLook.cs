using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>The materials and the models of the Old Ones, made once.</summary>
internal static class ElderLook
{
    private static SkinnedModel? _near, _far; private static readonly Mesh Table = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(new(.20f, .13f, .08f, 1), 0, .7f) };
    // The pictures leave with the chapter, so the material must not outlive them.
    public static ShaderMaterial Flesh { get { if (_flesh == null) { var hide = Hide; _flesh = Stock.Core.Surface("creatures_elder").CreateMaterial(new PbrMaterial(Vector4.One, 0, .6f) { Scatter = new(.30f, .16f, .12f), ScatterDepth = .012f, Translucency = new(.3f) }, new MaterialState { Blend = MaterialBlend.Opaque }).With("hide", hide.Normal!).With("hidedata", hide.MetallicRoughness!); Stock.Passing(() => _flesh = null); } return _flesh; } }
    private static ShaderMaterial? _flesh;
    /// <summary>The pictures of Art/creatures/skins.gltf.</summary>
    private static SurfaceMaps Hide => Stock.Of("hide").Scene("creatures_skins").Primitives.First(p => p.MaterialName == "hide").Mesh.Maps!;
    /// <summary>What a chapter needs when it shows an Old One or an arm of one.</summary>
    public static string[] Packs(int chapter) => chapter is 3 or 4 or 6 or 8 or 9 or 10 or 11 or 13 or > Book.Yard - 2 ? ["hide"] : [];
    public static ShaderMaterial Hair => field ??= Stock.Core.Surface("creatures_cilia").CreateMaterial(new PbrMaterial(Vector4.One, 0, .28f) { Hair = new HairShading(Depth: .02f, Backlight: .45f) }, new MaterialState { Blend = MaterialBlend.Opaque });
    /// <summary>Builds both behind the page, a little at a time.</summary>
    public static IEnumerable<bool> Load()
    {
        if (_far == null) foreach (var step in ElderSkin.Steps(Flesh, Hair, .3f)) { _far = step?.Drawn() ?? _far; yield return true; }
        if (_near == null) foreach (var step in ElderSkin.Steps(Flesh, Hair, 1)) { _near = step?.Drawn() ?? _near; yield return true; }
    }
    public static void Forget() => _near = _far = null;
    public static SkinnedModel Near => _near ??= ElderSkin.Build(Flesh, Hair, 1).Drawn();
    public static SkinnedModel Far => _far ??= ElderSkin.Build(Flesh, Hair, .3f).Drawn();

    [ModuleInitializer]
    internal static void Turntable()
    {
        SkinPose? pose = null; var bones = new Bone[Elderly.Bones]; var body = new ElderPose();
        void Add(string name, Func<float, ElderPose> stand, float size = 2.7f) => Show.Add(name, (scene, tick) => { pose ??= Near.CreatePose(SkinningMode.Gpu); ElderSkin.Rest.CopyTo(bones, 0); stand(tick / 60).Solve(bones); pose.SetLocal(bones); pose.AddTo(scene, Matrix4x4.Identity, new(0, .6f, 0, name.EndsWith("-snow") ? 1.6f : 1)); Dim(scene, name); }, size);
        Add("oldone", t => body.Calm(t)); Add("oldone-asleep", t => body.Asleep());
        Add("oldone-wings", t => { body.Calm(t); for (int s = 0; s < 5; s++) body.Wings[s] = new(1, 0, .15f, .25f); return body; }, 4.4f);
        Add("oldone-flight", t => { body.Calm(t); for (int s = 0; s < 5; s++) body.Wings[s] = new(1, 0, .35f * MathF.Sin(t * 4), 1.35f); return body; }, 4.4f);
        Add("oldone-lamp", t => body.Calm(t)); Add("oldone-dusk", t => body.Calm(t)); Add("oldone-snow", t => body.Calm(t));
        // Every act and every move of a fight, as it runs: MAD_STAGE=show:elder-tear and so on. A move takes a second for each of its phases.
        foreach (string act in (string[])["frozen", "lying", "cut", "thaw", "listen", "pipe", "examine", "prowl", "shadow", "tear", "grab", "carve", "warm", "mourn", "recoil", "retreat", "fly", "dead", "headless", "climb", "rise", "shield", "jink"]) Act(act, "none", act == "jink" ? 3 : 0); Act("crawl", "none", .6f); Act("stray", "none"); Act("lamp", "none"); foreach (string move in (string[])["lash", "grasp", "slam", "throw", "spread", "drop"]) Act(move, "fight");
        Act("glide", "none", 1.1f); Act("rush", "none", 4.6f);
        static void Act(string name, string kind, float pace = 0)
        {
            ElderMotion? motion = null; SkinPose? pose = null; int done = 0; Show.Add("elder-" + name, (scene, tick) =>
            {
                motion ??= new(3); if (name == "stray") motion.Stray = (int)(tick / 20) % 6; while (done <= tick) { int long_ = name == "rise" ? 780 : name == "dead" ? 330 : 180, t = done % long_; if (t == 1 && name is "dead" or "recoil") motion.Shove(new(.35f, 0, .94f), .9f); string phase = kind == "none" ? "none" : t < 60 ? "windup" : t < 120 ? "strike" : "recover"; var feet = new Vector3(0, name == "fly" ? .8f : 0, -pace * done / 60f); motion.Tick(new(feet, 0, pace > 0 && name != "crawl" ? null : name == "stray" ? "cut" : name, t, phase, t % 60 / 60f, feet + new Vector3(.25f, kind == "none" ? 1.35f : 1.5f, kind == "none" ? -1.25f : -2.1f), feet + new Vector3(1, 1.6f, -3), kind != "none", name == "dead"), at => at with { Y = 0 }); done++; }
                pose ??= Near.CreatePose(SkinningMode.Gpu); pose.SetLocal(motion.Bones); pose.AddTo(scene, Matrix4x4.Identity, new(name is "frozen" or "lying" ? .75f : 0, name is "frozen" or "lying" ? 0 : .6f, motion.Glow, 1)); if (name is "rise" or "cut" or "stray") scene.Add(Table, [new Instance(Matrix4x4.CreateScale(.92f, .06f, 2.0f) * Matrix4x4.CreateTranslation(0, .97f, -.05f), Vector4.One)]);
                if (name is "dead" or "recoil") for (int i = 0; i < scene.Batches.Count; i++) if (scene.Batches[i].Mesh != Table) scene.Batches[i] = scene.Batches[i] with { Data = new Vector4[scene.Batches[i].Instances.Length].Select(_ => new Vector4(233.55f, 245.35f, 0, 0)).ToArray() };
            }, 3.6f);
        }
    }

    // ---- Not under even light: a lamp in a hand, and dusk on the snow

    private static readonly EnvironmentMap Night = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => i / 16 < 4 ? new Vector3(.010f, .013f, .019f) : new(.006f, .006f, .007f))]), Evening = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => i / 16 < 4 ? new Vector3(.075f, .10f, .15f) : new(.05f, .065f, .09f))]);
    private static void Dim(Scene scene, string name)
    {
        if (name.EndsWith("-lamp")) { scene.SunLight = default; scene.Environment = new EnvironmentLighting(Night); scene.ClearColor = new(.004f, .005f, .007f, 1); scene.LocalLights = [LocalLight.Point(new(1.0f, 1.55f, -1.5f), new Vector3(1, .62f, .30f) * 13, 9, true)]; }
        else if (name.EndsWith("-dusk")) { scene.SunLight = new Vector3(.34f, .30f, .34f); scene.Environment = new EnvironmentLighting(Evening); scene.ClearColor = new(.10f, .13f, .19f, 1); }
    }
}
