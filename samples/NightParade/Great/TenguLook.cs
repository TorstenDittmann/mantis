using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject.Great;

/// <summary>The materials and the models of the abbot of the long wind, read when somebody first sees it, and the turntable.</summary>
internal static class TenguLook
{
    private static readonly string[] Names = ["near", "middle", "far"];
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];

    public static SkinnedModel Wing(int level)
    {
        if (Models[level] is { } made) return made; var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque };
        var plume = stock.Surface("great_feather").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), solid with { Cull = MaterialCull.None }); var edges = new SurfaceMaps(new TextureMap(WingBody.Edges(), TexCoord: 1, WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .5f, DoubleSided: true);
        using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/wings-{Names[level]}.cast") ?? throw new InvalidDataException("The wings are missing under Assets/Great. Run Art/recipes.cs.");
        return Models[level] = new([.. Cast.Load(file).Select(p => p.Part(Wings.At, plume, edges, v => new((MathF.Floor(v.Color.X) + (v.Color.X - MathF.Floor(v.Color.X) - .05f) / .9f * .98f + .01f) / 4, v.Color.Z)))], Wings.Rest, []);
    }

    private static readonly Lock Making = new();
    /// <summary>All of him is read while one is still on the road.</summary>
    public static IEnumerable<Action> Parts() { for (int l = 0; l < 3; l++) { int level = l; yield return () => { lock (Making) Wing(level); }; yield return () => { lock (Making) Body(level); }; } }
    private static readonly SkinnedModel?[] Bodies = new SkinnedModel?[3];
    public static SkinnedModel Body(int level)
    {
        if (Bodies[level] is { } made) return made; var stock = Assets.Load(typeof(ProjectGame).Assembly); var solid = new MaterialState { Blend = MaterialBlend.Opaque }; var both = solid with { Cull = MaterialCull.None };
        var skin = stock.Surface("great_crow").CreateMaterial(new PbrMaterial(Vector4.One, 0, .5f) { Scatter = new(.30f, .10f, .07f), ScatterDepth = .010f }, solid); var robe = stock.Surface("great_robe").CreateMaterial(new PbrMaterial(Vector4.One, 0, .8f), both); var plume = stock.Surface("great_feather").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), both);
        var threads = new SurfaceMaps(new TextureMap(SaruRobe.Threads(), TexCoord: 1, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .5f, DoubleSided: true); using var file = Assets.Open(typeof(ProjectGame).Assembly, $"Great/tengu-{Names[level]}.cast") ?? throw new InvalidDataException("The abbot is missing under Assets/Great. Run Art/recipes.cs.");
        return Bodies[level] = new([.. Cast.Load(file).Select(p => p.Name switch { "shade" => p.Part(TenguBones.At, null, null), "robe" => p.Part(TenguBones.At, robe, threads, v => new(v.UV.X * 2.2f, v.Color.Z)), "plume" => p.Part(TenguBones.At, plume, null), _ => p.Part(TenguBones.At, skin, null) })], TenguBones.Body.Rest, []);
    }

    /// <summary>Put the whole abbot into the picture, between his last two ticks. <paramref name="at"/> is the ground below him, wherever his hips are.</summary>
    public static void Draw(Canvas canvas, TenguMotion motion, Vector3 at, Quaternion turn, int? detail = null, float shine = 0)
    {
        var place = Matrix4x4.CreateScale(TenguBones.Size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at); var middle = Vector3.Transform(motion.Now[SatoriBones.Chest].Translation, place); if (!canvas.Sees(middle, 4.4f, 600)) return;
        float far = Vector3.Distance(middle, canvas.Eye); int level = detail ?? (far < 6 ? 0 : far < 20 ? 1 : 2); var model = Body(level); var pose = motion.Bodies[level] ??= model.CreatePose(SkinningMode.Gpu);
        Span<float> face = stackalloc float[model.Morphs.Count]; for (int i = 0; i < SatoriFace.Shapes.Length; i++) face[model.FindMorph(SatoriFace.Shapes[i])] = float.Lerp(motion.FaceWas[i], motion.Face[i], canvas.Blend);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend);
        pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count; pose.AddTo(canvas.Scene, place, new(0, shine, 0, 0)); for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = i == canvas.Scene.Batches.Count - 1 ? RenderPass.Shadow : RenderPass.Color };
        // The wings are as large as they are. Only the place where they grow is measured on the small body.
        var (where, way) = motion.Yoke(canvas.Blend); Draw(canvas, motion.Wings, motion.Spread, Matrix4x4.CreateFromQuaternion(way) * Matrix4x4.CreateTranslation(where * TenguBones.Size) * Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(at), detail);
    }

    /// <summary>Put a pair of wings into the picture, between their last two ticks. <paramref name="place"/> is the middle between the shoulders.</summary>
    public static void Draw(Canvas canvas, WingMotion motion, SkinPose?[] poses, Matrix4x4 place, int? detail = null)
    {
        if (!canvas.Sees(place.Translation, 4.2f, 600)) return; float far = Vector3.Distance(place.Translation, canvas.Eye); int level = detail ?? (far < 9 ? 0 : far < 28 ? 1 : 2); var pose = poses[level] ??= Wing(level).CreatePose(SkinningMode.Gpu);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend); pose.SetLocal(bones, []); pose.AddTo(canvas.Scene, place, default);
    }

    // ---------------------------------------------------------------- the turntable

    /// <summary>"tengu" stands, leans down to you, sits on the ridge and glides. "wings" glide, "wings-folded" hang, "wings-half" are on their way, and "wings-beat" push down.</summary>
    public static void Show()
    {
        foreach (var (name, body, wing) in ((string, SatoriPose, WingPose)[])[("tengu", TenguPose.Stand, WingPose.Folded), ("tengu-lean", TenguPose.Lean, WingPose.Folded with { Open = .12f }), ("tengu-sit", TenguPose.Sit, WingPose.Folded with { Open = .2f }), ("tengu-glide", TenguPose.Fly, WingPose.Glide)])
            for (int l = 0; l < 3; l++) { int level = l; TenguMotion? shown = null; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => { if (shown == null) { shown = new(); for (int i = 0; i < 60; i++) shown.Tick(body, wing, wing, 0, i < 1); } Draw(canvas, shown, new(0, name == "tengu-glide" ? 1.2f : 0, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI), level); }); }
        foreach (var (name, how) in ((string, WingPose)[])[("wings", WingPose.Glide), ("wings-folded", WingPose.Folded), ("wings-half", WingPose.Mix(WingPose.Folded, WingPose.Glide, .5f)), ("wings-beat", WingPose.Glide with { Lift = -.45f, Hand = .30f, Load = 1, Pitch = .15f })])
            for (int l = 0; l < 3; l++) { int level = l; WingMotion? shown = null; var poses = new SkinPose?[3]; MantisProject.Show.Add(l == 0 ? name : $"{name}-level{l}", canvas => { if (shown == null) { shown = new(); for (int i = 0; i < 30; i++) shown.Tick(how, how, 0, i < 1); } Draw(canvas, shown, poses, Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, 2, 0), level); }); }
    }
}
