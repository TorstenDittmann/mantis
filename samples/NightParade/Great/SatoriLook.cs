using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>The materials and the models of Satori, read when somebody first sees it, and the turntable.</summary>
internal static class SatoriLook
{
    private static readonly string[] Names = ["near", "middle", "far"];
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];

    public static SkinnedModel Model(int level)
    {
        if (Models[level] is { } made) return made;
        var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque };
        var skin = stock.Surface("great_pale").CreateMaterial(new PbrMaterial(Vector4.One, 0, .55f) { Scatter = new(.45f, .22f, .16f), ScatterDepth = .0045f }, solid);
        var hair = stock.Surface("great_rime").CreateMaterial(new PbrMaterial(Vector4.One, 0, .44f) { Hair = new HairShading(Depth: .02f, Backlight: .9f) }, solid);
        var tufts = new SurfaceMaps(new TextureMap(level == 0 ? SatoriCoat.Locks() : ApeCoat.Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true);
        using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/satori-{Names[level]}.cast") ?? throw new InvalidDataException("Satori is missing under Assets/Great. Run Art/recipes.cs.");
        return Models[level] = new([.. Cast.Load(file).Select(p => p.Name == "shade" ? p.Part(SatoriBones.At, null, null) : p.Name == "coat" ? p.Part(SatoriBones.At, hair, tufts) : p.Part(SatoriBones.At, skin, null))], SatoriBones.Rest, []);
    }

    /// <summary>Put it into the picture, between its last two ticks.</summary>
    public static void Draw(Canvas canvas, SatoriMotion motion, SkinPose?[] poses, Vector3 at, float yaw, int? detail = null)
    {
        if (!canvas.Sees(at + new Vector3(0, .9f, 0), 1.3f, 200)) return;
        float far = Vector3.Distance(at + new Vector3(0, 1, 0), canvas.Eye); int level = detail ?? (far < 3.4f ? 0 : far < 11 ? 1 : 2); var model = Model(level); var pose = poses[level] ??= model.CreatePose(SkinningMode.Gpu);
        Span<float> face = stackalloc float[model.Morphs.Count]; for (int i = 0; i < SatoriFace.Shapes.Length; i++) face[model.FindMorph(SatoriFace.Shapes[i])] = float.Lerp(motion.FaceWas[i], motion.Face[i], canvas.Blend);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at), Vector4.One);
        for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == canvas.Scene.Batches.Count - 1 ? RenderPass.Shadow : RenderPass.Color };
    }

    // ---------------------------------------------------------------- the turntable

    /// <summary>"satori" stands, "satori-squat" sits at a fire, "satori-face" is its head at arm's length, and "satori-FACE" one shape of the face.</summary>
    public static void Show()
    {
        SaruLook.Show(); TenguLook.Show(); LordLook.Show(); NurseLook.Show(); HanzakiLook.Show(); Quiet.Show();
        MantisProject.Show.Add("satori-built", canvas => Draw(canvas, Built, Poses, default, MathF.PI, 0));
        foreach (var (name, pose, face) in ((string, SatoriPose, int)[])[("satori", SatoriPose.Stand, -1), ("satori-squat", SatoriPose.Squat, -1), .. SatoriFace.Shapes.Select((s, i) => ("satori-" + s, SatoriPose.Squat, i))])
            for (int l = 0; l < 3; l++) { int level = l, shape = face; var how = pose; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => Put(canvas, how, shape, level)); }
    }
    private static readonly SatoriMotion Built = new();
    private static SatoriMotion? _shown; private static readonly SkinPose?[] Poses = new SkinPose?[3];
    private static void Put(Canvas canvas, in SatoriPose pose, int shape, int level)
    {
        if (_shown == null) { _shown = new(); if (shape >= 0) _shown.Want[shape] = 1; var p = pose; if (shape == 7) p.Mouth = .35f; for (int i = 0; i < 40; i++) _shown.Tick(p, i < 39); }
        Draw(canvas, _shown, Poses, default, MathF.PI, level);
    }
}
