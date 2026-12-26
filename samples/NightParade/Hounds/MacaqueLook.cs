using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Great;

namespace MantisProject.Hounds;

/// <summary>Puts snow monkeys into the picture. Whoever wants one keeps a <see cref="SatoriMotion"/> on <see cref="MacaqueBody.Body"/> and one of these.</summary>
internal sealed class MacaqueLook
{
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];
    public static SkinnedModel Model(int level)
    {
        if (Models[level] is { } made) return made; var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque };
        var skin = stock.Surface("hounds_macaque").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.42f, .13f, .08f), ScatterDepth = .006f }, solid); var hair = stock.Surface("hounds_macaque_coat").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Hair = new HairShading(Depth: .03f, Backlight: .9f) }, solid);
        SurfaceMaps Cut(Atlas map) => new(new TextureMap(map, WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true); var tufts = Cut(ApeCoat.Tufts());
        using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Hounds/macaque-{(level == 0 ? "near" : level == 1 ? "middle" : "far")}.cast") ?? throw new InvalidDataException("The monkeys are missing under Assets/Hounds. Run Art/recipes.cs.");
        return Models[level] = new([.. Cast.Load(file).Select(p => p.Name is "coat" or "wreath" ? p.Part(MacaqueBody.Joint, hair, tufts) : p.Part(MacaqueBody.Joint, skin, null))], MacaqueBody.Body.Rest, []);
    }

    private readonly SkinPose?[] _poses = new SkinPose?[3];
    /// <param name="wet">From 0 to 1. Only its eyes shine by <paramref name="shine"/>.</param>
    public void Draw(Canvas canvas, SatoriMotion motion, Matrix4x4 place, float wet = 0, float shine = 0, float red = 0, int? detail = null)
    {
        float far = Vector3.Distance(Vector3.Transform(motion.Now[SatoriBones.Chest].Translation, place), canvas.Eye); int level = detail ?? (far < 1.7f ? 0 : far < 7.5f ? 1 : 2); var model = Model(level); var pose = _poses[level] ??= model.CreatePose(SkinningMode.Gpu);
        Span<float> face = stackalloc float[model.Morphs.Count]; for (int i = 0; i < SatoriFace.Shapes.Length; i++) face[model.FindMorph(SatoriFace.Shapes[i])] = float.Lerp(motion.FaceWas[i], motion.Face[i], canvas.Blend);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(wet, shine, red, 0));
    }

    /// <summary>"macaque" stands, "macaque-sits", "macaque-wet" and "macaque-walks", and the coarse one.</summary>
    public static void Show()
    {
        foreach (var (name, pose, wet, level) in ((string, SatoriPose, float, int)[])[("macaque", Monkeys.Upright, 0, 0), ("macaque-sits", Monkeys.Sitting, 0, 0), ("macaque-wet", Monkeys.Sitting, 1, 0), ("macaque-walks", Monkeys.Walk(.12f, true, 1), 0, 0), ("macaque-middle", Monkeys.Sitting, 0, 1), ("macaque-far", Monkeys.Sitting, 0, 2)])
        {
            SatoriMotion? shown = null; var look = new MacaqueLook(); MantisProject.Show.Add(name, canvas => { if (shown == null) { shown = new(MacaqueBody.Body); for (int i = 0; i < 60; i++) shown.Tick(pose, i < 1); } look.Draw(canvas, shown, Matrix4x4.CreateScale(MacaqueBody.Size * 2) * Matrix4x4.CreateRotationY(MathF.PI), wet, 0, 0, level); });
        }
    }
}
