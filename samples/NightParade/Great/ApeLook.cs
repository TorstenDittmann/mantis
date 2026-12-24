using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>The materials and the models of the giant ape, made once and shared.</summary>
internal static class ApeLook
{
    private static readonly Assets Stock = Assets.Load(typeof(ProjectGame).Assembly);
    private static readonly MaterialState Solid = new() { Blend = MaterialBlend.Opaque };
    private static readonly ShaderMaterial Skin = Stock.Surface("great_skin").CreateMaterial(new PbrMaterial(Vector4.One, 0, .55f) { Scatter = new(.42f, .16f, .10f), ScatterDepth = .009f }, Solid);
    private static readonly ShaderMaterial Hair = Stock.Surface("great_hair").CreateMaterial(new PbrMaterial(Vector4.One, 0, .44f) { Hair = new HairShading(Depth: .05f, Backlight: .7f) }, Solid);
    private static readonly SurfaceMaps Tufts = new(new TextureMap(ApeCoat.Tufts(), WrapS: 33071, WrapT: 33071, Anisotropy: 4), Alpha: AlphaMode.Mask, Cutoff: .34f, DoubleSided: true);
    // Sculpting takes seconds, so it begins with the title and is done before anybody meets it. A browser has one thread and does it when it must.
    private static readonly SkinnedModel?[] Models = new SkinnedModel?[3];
    private static readonly Task<SkinnedModel>[] Coming = OperatingSystem.IsBrowser() ? [] : [.. Enumerable.Range(0, 3).Select(i => Task.Run(() => Make(i)))];

    private static SkinnedModel Make(int level) => ApeBody.Build(Skin, Hair, Tufts, level switch { 0 => 1, 1 => 2, _ => 4 });

    /// <summary>0 up close, 1 across a clearing, 2 far away.</summary>
    public static SkinnedModel Model(int level) => Models[level] ??= Coming.Length > 0 ? Coming[level].Result : Make(level);

    /// <summary>Begin to sculpt.</summary>
    public static bool Warm() => Coming.Length > 0;

    /// <summary>Triangles of each part, for the studio.</summary>
    public static string Count() => string.Join("; ", Enumerable.Range(0, 3).Select(i => $"level {i}: " + string.Join(", ", Model(i).Parts.Select(p => $"{p.Name} {p.Mesh.Indices.Length / 3}"))));

    /// <summary>Put an ape into the picture, between its last two ticks.</summary>
    public static void Draw(Canvas canvas, Ape ape, SkinPose?[] poses, int? detail = null, Vector3 shift = default)
    {
        var motion = ape.Motion; var at = canvas.Between(ape.Before[(int)Part.Chest].A, ape.Heart) + shift; if (!canvas.Sees(at, 2.6f, 420)) return;
        float far = Vector3.Distance(at, canvas.Eye); int level = detail ?? (far < 9 ? 0 : far < 26 ? 1 : 2); var model = Model(level); var pose = poses[level] ??= model.CreatePose(SkinningMode.Gpu);
        Span<float> face = stackalloc float[model.Morphs.Count]; for (int i = 0; i < ApeFace.Shapes.Length; i++) face[model.FindMorph(ApeFace.Shapes[i])] = float.Lerp(motion.FaceWas[i], motion.Face[i], canvas.Blend);
        var bones = new Mantis.Rendering.Bone[motion.Now.Length]; for (int i = 0; i < bones.Length; i++) { bones[i] = Mantis.Rendering.Bone.Lerp(motion.Was[i], motion.Now[i], canvas.Blend); bones[i] = bones[i] with { Translation = bones[i].Translation - at + shift }; }
        pose.SetLocal(bones, face); int first = canvas.Scene.Batches.Count;
        // Its eyes throw the lantern back only when they look straight into it.
        var look = canvas.Eye - at; var front = -Vector3.Transform(Vector3.UnitZ, bones[ApeBones.Skull].Rotation); float shine = ape.Night ? motion.Glow * Grain.Smooth(.80f, .97f, Vector3.Dot(front, Vector3.Normalize(look - bones[ApeBones.Skull].Translation))) * Grain.Smooth(16, 5, far) : 0;
        pose.AddTo(canvas.Scene, Matrix4x4.CreateTranslation(at), new(0, shine, 0, 0));
        // Every piece of skin and coat knows the cuts that lie nearest to it, in the world, so that blood runs down whichever way the ape stands.
        var cuts = motion.Cuts.Select(c => c.Now(bones, at)).ToArray(); int coat = canvas.Scene.Batches.Count - ApeCoat.Regions;
        for (int i = first; i < canvas.Scene.Batches.Count; i++)
        {
            var batch = canvas.Scene.Batches[i]; bool hair = i >= coat; var middle = at + bones[Middle(hair ? i - coat : i - first < 3 ? 0 : 1)].Translation; var near = cuts.Where(c => Vector3.Distance(new(c.X, c.Y, c.Z), middle) < .85f).OrderBy(c => Vector3.Distance(new(c.X, c.Y, c.Z), middle) - 3 * (c.W - Floor(c.W))).Take(2).ToArray();
            var (one, two) = (near.ElementAtOrDefault(0), near.ElementAtOrDefault(1));
            canvas.Scene.Batches[i] = hair ? batch with { Layers = 3, ShadowCascades = level == 0 ? 1 : batch.ShadowCascades, Instances = [batch.Instances[0] with { Color = one }], Data = [two] } : batch with { Layers = 3, Data = [one] };
        }
    }

    /// <summary>The bone in the middle of each region of the coat.</summary>
    private static int Middle(int region) => region switch { 0 => ApeBones.Skull, 1 => ApeBones.Chest, 2 => ApeBones.Loin, 3 => ApeBones.Fore, 4 => ApeBones.Fore + 1, 5 => ApeBones.Shin, _ => ApeBones.Shin + 1 };
}
