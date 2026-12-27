using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Yokai.LanternBody;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>The materials and the mesh of the lanterns, made once and shared.</summary>
internal static class LanternLook
{
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static ShaderMaterial Skin => field ??= Files.Surface("yokai_lantern").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque });
    /// <summary>For other small things of wood, lacquer and iron.</summary>
    public static ShaderMaterial Wood => Skin;
    private static ShaderMaterial Fire => field ??= Files.Surface("yokai_flame").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add });
    public static SkinnedModel Model => field ??= LanternBody.Build(Skin);
    /// <summary>The same lantern as it was sold.</summary>
    public static SkinnedModel Plain => field ??= LanternBody.Build(Skin, false);
    /// <summary>Both again for six metres and more, and for every shadow.</summary>
    public static SkinnedModel ModelFar => field ??= LanternBody.Build(Skin, true, true);
    public static SkinnedModel PlainFar => field ??= LanternBody.Build(Skin, false, true);
    /// <summary>What it has for a tongue.</summary>
    public static SkinnedModel Lick => field ??= LanternBody.Fire(Fire);
    /// <summary>A flame seen from anywhere: one card that turns to the eye. One unit high, its root at 0.</summary>
    public static Mesh Flame => field ??= new([.. ((Vector2[])[new(0, 0), new(1, 0), new(1, 1), new(0, 1)]).Select(q => new Vertex(new(q.X - .5f, q.Y, 0), Vector3.UnitZ, Vector4.One, q))], [0, 1, 2, 0, 2, 3]) { Shading = Fire };
}

/// <summary>Draws one lantern: hangs the paper on the hoops, lights the candle and lets the shadow inside look at you.</summary>
internal sealed class LanternShape
{
    /// <summary>The layer of a lantern whose light somebody else hangs in it. That light must leave this layer out, or it burns the paper white from a hand's breadth away.</summary>
    public const int Own = 1 << 6;
    private readonly Joint[] _bones = (Joint[])Rest.Clone(); private SkinPose? _pose, _plain, _lick; private SkinPose?[] _far = new SkinPose?[2]; private float _size = 1; private Vector3 _about; private Vector3 Sized(Vector3 p) => _about + (p - _about) * _size;

    private void Put(int bone, in LanternJoints.Frame f, float wide = 1, float high = 1)
    {
        var y = Vector3.Normalize(f.Up); var x = Vector3.Normalize(f.Right - y * Vector3.Dot(f.Right, y)); var z = Vector3.Cross(x, y);
        _bones[bone] = _bones[bone] with { Translation = Sized(f.At), Rotation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))), Scale = new Vector3(wide, high, wide) * _size };
    }

    public void Draw(Canvas canvas, in LanternJoints before, in LanternJoints now, float own = 0, bool plain = false, float size = 1, bool light = true, float bright = 2.2f)
    {
        _size = size;
        var j = LanternJoints.Between(before, now, canvas.Blend); var scene = canvas.Scene; _about = j.HandleAt.At + j.HandleAt.Up * .118f;
        for (int i = 0; i <= Gaps; i++) Put(Hoop + i, j.Hoop[i], j.Hoop[i].Wide);
        for (int i = 0; i < Gaps; i++)
        {
            LanternJoints.Frame a = j.Hoop[i], b = j.Hoop[i + 1]; float gap = Vector3.Distance(a.At, b.At), paper = Rise * 1.06f;
            // Paper keeps its length. When the hoops come close it folds inward, and when they part it is drawn tight.
            float fold = i == Tear ? 0 : .5f * Sqrt(Math.Max(0, paper * paper - gap * gap)) * .92f - .0040f, r = Wide((i + .5f) / Gaps);
            // Drawn long it gets a waist between every two hoops, as wet paper does.
            if (i != Tear) fold += .030f * Math.Clamp((gap / Rise - 1.25f) / 1.6f, 0, 1);
            var m = new LanternJoints.Frame { At = (a.At + b.At) / 2, Right = a.Right + b.Right, Up = a.Up + b.Up }; Put(Fold + i, m, (a.Wide + b.Wide) / 2 * (1 - fold / r), Math.Max(.25f, Math.Min(1.6f, gap / Rise)));
        }
        Put(Foot, j.Hoop[0]); Put(Top, j.Hoop[Gaps]); Put(Bail, j.HandleAt); for (int i = 0; i < Tongues; i++) Put(Tongue + i, j.Tongue[i], Math.Min(1, j.Tongue[i].Wide));
        // The coals float where the paper has holes, and look at you.
        for (int s = 0; s < 2; s++)
        {
            int hoop = (int)Round(EyeHigh / Rise); var f = j.Hoop[hoop]; var home = Bind[Eye + s].At - new Vector3(0, hoop * Rise, 0); var at = f.At + f.Right * home.X * f.Wide + f.Up * home.Y + f.Back * home.Z * f.Wide; var back = -Vector3.Normalize(j.Watch - at); var right = Vector3.Normalize(Vector3.Cross(f.Up, back));
            var gaze = new LanternJoints.Frame { At = at - back * .010f, Right = right, Up = Vector3.Cross(back, right) }; float glow = .55f + .45f * j.Awake; Put(Eye + s, gaze, glow, glow);
        }
        // Without a light of its own it throws no shadow, or it would shut in the light that the caller hangs in it.
        var far = _far[plain ? 1 : 0] ??= (plain ? LanternLook.PlainFar : LanternLook.ModelFar).CreatePose(SkinningMode.Gpu); bool close = Vector3.DistanceSquared(canvas.Eye, j.Fire) < 36; Vector4 state = new(light ? j.Flame : j.Flame * bright, j.ShadeTurn, j.Shade + 2 * MathF.Round(j.Reach * 100), j.Awake + 2 * MathF.Round(own * 100)); if (light || !close) { far.SetLocal(_bones); far.AddTo(scene, Matrix4x4.Identity, state, !light ? RenderPass.Color : close ? RenderPass.Shadow : RenderPass.Both, light ? 1 : Own); }
        if (close) { var pose = plain ? _plain ??= LanternLook.Plain.CreatePose(SkinningMode.Gpu) : _pose ??= LanternLook.Model.CreatePose(SkinningMode.Gpu); pose.SetLocal(_bones); pose.AddTo(scene, Matrix4x4.Identity, state, RenderPass.Color, light ? 1 : Own); }
        if (j.Flame < .03f) return;
        if (!plain && j.Tongue[0].Wide > .59f) { _lick ??= LanternLook.Lick.CreatePose(SkinningMode.Gpu); _lick.SetLocal(_bones); _lick.AddTo(scene, Matrix4x4.Identity, new(j.Flame, 10 + own, 0, 0), RenderPass.Transparent); }
        var root = Sized(j.Fire - j.Hoop[0].Up * .034f); var to = canvas.Eye - root; to.Y = 0; to = Vector3.Normalize(to); var side = Vector3.Cross(Vector3.UnitY, to); float tall = (.055f + .060f * Sqrt(j.Flame)) * size, wide = tall * .62f; var rise = Vector3.Normalize(Vector3.UnitY + (j.Fire - (before.Fire + (now.Fire - before.Fire) * (canvas.Blend + 3))) * 4);
        scene.Batches.Add(new(LanternLook.Flame, [new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, rise.X * tall, rise.Y * tall, rise.Z * tall, 0, to.X, to.Y, to.Z, 0, root.X, root.Y, root.Z, 1), new(j.Flame, own, 0, 0))]) { Passes = RenderPass.Transparent });
        if (!light) return;
        // The light hangs under the foot, or before the mouth when that is open. In the candle it would drown the paper, and the shadow on it.
        float before_ = Math.Max(Math.Clamp(j.Open * 1.5f, 0, 1), j.Stand);
        float open = Math.Clamp(j.Open * 1.5f, 0, 1); canvas.Lights.Add(LocalLight.Point(j.Fire + new Vector3(0, -.27f + .43f * before_, 0) + j.Out * (.06f + .40f * before_), new Vector3(1, .50f - .05f * open, .19f) * (.075f + .055f * open) * j.Flame, 9 + 2 * j.Flame) with { Scatter = .5f, Falloff = 1.3f });
    }
}

/// <summary>The lantern on the turntable: "show:lantern", and "show:lantern-ACT" for each act of <see cref="LanternPose"/>.</summary>
internal static class LanternShow
{
    public static void Add()
    {
        foreach (string act in (string[])["still", "carried", "gape", "laugh", "spring", "spit", "swallow", "hurt", "gutter", "dark", "lick"])
        {
            LanternMotion? motion = null; LanternShape? shape = null; int tick = 0;
            Show.Add(act == "still" ? "lantern" : "lantern-" + act, canvas =>
            {
                motion ??= new(); shape ??= new(); int now = (int)(canvas.Time * 60);
                for (; tick <= now; tick++)
                {
                    // Nobody walks there, but it bobs in the step of a person.
                    float walk = act == "carried" ? tick * .115f : 0; var hook = new Vector3(.050f * Exact.SinCos(walk).Sin, 1.16f + .030f * Math.Abs(Exact.SinCos(walk).Cos), 0);
                    motion.Tick(hook, new(0, 0, 1), tick < 60 && act is not ("carried" or "dark" or "gutter") ? "still" : act, tick < 60 ? tick + 90 : tick - 60, new(.4f, 1.5f, 3), 0);
                }
                shape.Draw(canvas, motion.Before, motion.Now, .3f);
            });
        }
    }
}
