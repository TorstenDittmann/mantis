using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>The materials and the models of Sarugami, read when somebody first sees it, and the turntable.</summary>
internal static class SaruLook
{
    private static readonly string[] Names = ["near", "middle", "far"];
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];

    public static SkinnedModel Model(int level)
    {
        if (Models[level] is { } made) return made;
        var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque };
        var skin = stock.Surface("great_mask").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.42f, .12f, .07f), ScatterDepth = .010f }, solid); var robe = stock.Surface("great_robe").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f), solid with { Cull = MaterialCull.None });
        var hair = stock.Surface("great_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .44f) { Hair = new HairShading(Depth: .05f, Backlight: .8f) }, solid); var tufts = new SurfaceMaps(new TextureMap(level == 0 ? SatoriCoat.Locks() : ApeCoat.Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true);
        var threads = new SurfaceMaps(new TextureMap(SaruRobe.Threads(), TexCoord: 1, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .5f, DoubleSided: true);
        using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/saru-{Names[level]}.cast") ?? throw new InvalidDataException("Sarugami is missing under Assets/Great. Run Art/recipes.cs.");
        return Models[level] = new([.. Cast.Load(file).Select(p => p.Name switch { "shade" => p.Part(SaruBones.At, null, null), "coat" => p.Part(SaruBones.At, hair, tufts), "robe" => p.Part(SaruBones.At, robe, threads, v => new(v.UV.X * 2.2f, v.Color.Z)), _ => p.Part(SaruBones.At, skin, null) })], SaruBones.Body.Rest, []);
    }

    private static readonly SkinnedModel?[] Troops = new SkinnedModel?[3];
    /// <summary>One of the thirty: 0 beside you, 1 across the hall, 2 at the edge of the wood.</summary>
    public static SkinnedModel Small(int level)
    {
        if (Troops[level] is { } made) return made; var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque }; var skin = stock.Surface("great_mask").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f), solid);
        var hair = stock.Surface("great_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .44f) { Hair = new HairShading(Depth: .02f, Backlight: .8f) }, solid); var tufts = new SurfaceMaps(new TextureMap(ApeCoat.Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true);
        using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/troop-{Names[level]}.cast") ?? throw new InvalidDataException("The troop is missing under Assets/Great. Run Art/recipes.cs."); return Troops[level] = new([.. Cast.Load(file).Select(p => p.Name == "coat" ? p.Part(TroopBody.At, hair, tufts) : p.Part(TroopBody.At, skin, null))], TroopBody.Body.Rest, []);
    }

    /// <summary>Put it into the picture, between its last two ticks. <paramref name="at"/> is the ground, or the beam, on which it sits.</summary>
    public static void Draw(Canvas canvas, SaruMotion motion, SkinPose?[] poses, Vector3 at, float yaw, int? detail = null, float shine = 0)
    {
        const float Size = SaruBones.Size; if (!canvas.Sees(at + new Vector3(0, 1.4f, 0), 4.6f, 420)) return; var place = Matrix4x4.CreateScale(Size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at);
        float far = Vector3.Distance(Vector3.Transform(motion.Now[SatoriBones.Skull].Translation, place), canvas.Eye); int level = detail ?? (far < 6.5f ? 0 : far < 20 ? 1 : 2); var model = Model(level); var pose = poses[level] ??= model.CreatePose(SkinningMode.Gpu);
        Span<float> face = stackalloc float[model.Morphs.Count]; for (int i = 0; i < SatoriFace.Shapes.Length; i++) face[model.FindMorph(SatoriFace.Shapes[i])] = float.Lerp(motion.FaceWas[i], motion.Face[i], canvas.Blend);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(0, shine, 0, 0));
        for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == canvas.Scene.Batches.Count - 1 ? RenderPass.Shadow : RenderPass.Color };
    }

    // ---------------------------------------------------------------- the turntable

    /// <summary>"saru" stands, "saru-perch" sits on a beam, "saru-reach" reaches down from it, and each has its levels.</summary>
    public static void Show()
    {
        foreach (var (name, pose, up) in ((string, SatoriPose, float)[])[("saru", SaruPose.Stand, 0), ("saru-perch", SaruPose.Perch, 0), ("saru-reach", SaruPose.Reach, 4)])
            for (int l = 0; l < 3; l++) { int level = l; var how = pose; float high = up; SaruMotion? shown = null; var poses = new SkinPose?[3]; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => { if (shown == null) { shown = new(); var p = how; for (int i = 0; i < 60; i++) shown.Tick(p, i < 1); } Draw(canvas, shown, poses, new(0, high, 0), MathF.PI, level); }); }
    }
}
