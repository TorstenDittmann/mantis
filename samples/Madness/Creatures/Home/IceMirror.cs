using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>A slab of clear ice, taller than a man, that the men have stood on end as a wall against the wind. Whoever stands before it sees himself.</summary>
/// <param name="foot">The middle of its face on the ground.</param>
/// <param name="way">Where the face looks.</param>
internal sealed class IceMirror(Vector3 foot, Vector3 way) : Place
{
    public const float Half = 1.55f, High = 3.3f, Thick = .34f; private Vector3 _at; private Batch? _slab;
    private static ShaderMaterial Ice => field ??= Stock.Core.Surface("creatures_slab").CreateMaterial(new PbrMaterial(Vector4.One, 0, .1f), new MaterialState { Blend = MaterialBlend.Mix, Cull = MaterialCull.Back, DepthWrite = false }).With("extent", new Vector4(Half, High, 0, 0));
    public override void Lay(World world, Level level) { _at = level.On(foot.X, foot.Z); level.Solid([RigidShape.Box(new(Half, High / 2, Thick / 2))], _at + new Vector3(0, High / 2, 0) - Scale(way, Thick / 2), Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(way.X, way.Z)), Stuff.Ice); }
    public override IEnumerable<float> Load(World world) { _at = world.Level.On(foot.X, foot.Z); foreach (float done in Reflected.Load(_at, way)) yield return done; }
    private static Mesh Build()
    {
        // The face looks along +Z. Its outline is broken, and it stands a little in the snow.
        const int Wide = 40, Rows = 44; var points = new List<Vertex>(); var order = new List<uint>(); Vector3 At(int i, int j, float z)
        {
            float u = i / (float)Wide * 2 - 1, v = j / (float)Rows, side = Half - .10f * Grain.At(new(MathF.Sign(u) * 3, v * 9, 1)) - .10f * v, top = High - .22f * Grain.At(new(u * 3.2f, 5, 2)) - .16f * (u + 1); return new(u * side, -.25f + v * (top + .25f), z);
        }
        foreach (float z in (ReadOnlySpan<float>)[0, -Thick])
        {
            uint first = (uint)points.Count; var n = new Vector3(0, 0, z == 0 ? 1 : -1); for (int j = 0; j <= Rows; j++) for (int i = 0; i <= Wide; i++) { var p = At(i, j, z); points.Add(new(p, n, Vector4.One, new(p.X, p.Y))); }
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Wide; i++) { uint a = first + (uint)(j * (Wide + 1) + i), b = a + 1, c = a + Wide + 1, d = c + 1; order.AddRange(z == 0 ? [a, b, c, b, d, c] : [a, c, b, b, c, d]); }
        }
        var rim = new List<(int I, int J)>(); for (int j = 0; j < Rows; j++) rim.Add((Wide, j)); for (int i = Wide; i > 0; i--) rim.Add((i, Rows)); for (int j = Rows; j >= 0; j--) rim.Add((0, j));
        for (int k = 0; k + 1 < rim.Count; k++)
        {
            Vector3 a = At(rim[k].I, rim[k].J, 0), b = At(rim[k + 1].I, rim[k + 1].J, 0), back = new(0, 0, -Thick); var n = Vector3.Normalize(Vector3.Cross(back, b - a)); var none = new Vector4(0, 0, 0, 1); uint first = (uint)points.Count;
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b, b + back, a + back]) points.Add(new(p, n, none, new(p.X + p.Z, p.Y))); order.AddRange([first, first + 2, first + 1, first, first + 3, first + 2]);
        }
        return new Mesh([.. points], [.. order]) { Shading = Ice };
    }
    public override void Every(Scene scene) => Reflected.Every(scene);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.DistanceSquared(sight.Eye, _at) > 90 * 90) return; if (_slab == null) { _slab = new(Build(), [new(Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(_at), Vector4.One)]) { Id = "ice-mirror", Passes = RenderPass.Transparent, StaticTransforms = true }; }
        scene.Batches.Add(_slab.Value);
    }
}

/// <summary>What the player is, as the ice shows it. It stands as far behind the face as he stands before it, turns when he turns, and opens its wings when he does.</summary>
internal sealed class Reflected(string id, Vector3 foot, Vector3 way) : Being(id, foot - way * 4)
{
    public override float Tall => 2.45f; protected override (float, Vector3) Grey => (0, default);
    /// <summary>It opens its wings and leaves the ground.</summary>
    public bool Opens { get; set; }
    private readonly ElderMotion _motion = new(515); private SkinPose? _pose; private int _open; private static SkinnedModel? _model;
    private static ShaderMaterial Light => field ??= Stock.Core.Surface("creatures_image").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None });

    /// <summary>Builds the body a little at a time. Its look knows where the ice stands.</summary>
    public static IEnumerable<float> Load(Vector3 foot, Vector3 way)
    {
        if (_model != null) yield break; var look = Light.With("pane", new Vector4(foot.X, foot.Z, way.X, way.Z)).With("stand", new Vector4(foot.Y, IceMirror.Half - .17f, IceMirror.High - .30f, 1));
        foreach (var step in ElderSkin.Steps(look, look, .3f)) { if (step != null) { _model = step.Drawn(); Stock.Passing(() => _model = null); } yield return .5f; }
    }

    public static void Every(Scene scene) { int first = scene.Batches.Count; _model?.CreatePose(SkinningMode.Gpu).AddTo(scene, Matrix4x4.Identity, Vector4.One); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Passes = RenderPass.Color }; }

    public override void Tick(World world)
    {
        base.Tick(world); var hero = world.Hero; float far = Dot(hero.Feet - foot, way); var ahead = hero.Forward; var turned = ahead - Scale(way, 2 * Dot(ahead, way)); if (Opens) _open++;
        Step(hero.Feet - Scale(way, 2 * far) + new Vector3(0, .5f * MathF.Min(1, _open / 100f), 0), 0); Yaw = (float)Math.Atan2(turned.X, -turned.Z); string? act = Opens ? "fly" : world.Role is Elder { Share: > 0 } ? "warm" : null; if (Doing != act) Act(act);
        if (far < 9) _motion.Tick(new(Feet, Yaw, Doing, Since, "none", 0, foot + new Vector3(0, 1.7f, 0), hero.Eye - Scale(way, 1.2f * far), false, false), at => world.Level.Floor(at, 1, 1.6f));
    }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (_motion.Bones[0].Name == null || Vector3.Dot(sight.Eye - foot, way) is < 0 or > 9) return; if (_model == null) foreach (float _ in Load(foot, way)) ; var (from, to) = (_motion.PlaceBefore, _motion.Place);
        _pose ??= _model!.CreatePose(SkinningMode.Gpu); _pose.Blend(_motion.Before, _motion.Bones, sight.Blend); int first = scene.Batches.Count;
        _pose.AddTo(scene, Matrix4x4.CreateRotationY(-float.Lerp(from.Turn, to.Turn, sight.Blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(from.At, to.At, sight.Blend)), Vector4.One); for (int i = first; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Id = Id, Passes = RenderPass.Color };
    }
}
