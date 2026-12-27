using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>
/// The body of the monk: a robe on a chain of joints, that can be as low as a child and as high as a cedar. His breadth and his head grow more slowly than his height,
/// so the higher he is, the thinner he looks from below. The head is one of those that Folk makes.
/// </summary>
internal sealed class MikoshiPicture
{
    private const int Joints = 15; private const float Collar = 1.27f, Man = 1.56f;
    private static readonly ConditionalWeakTable<ProjectGame, MikoshiPicture> All = [];
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static Folk.Likeness? _face;
    private readonly SkinPose[] _poses = new SkinPose[2]; private readonly Joint[] _bones = new Joint[Joints]; private ParticleEmitter? _smoke; private long _puffed = -1; private float _dread;

    public static void Draw(ProjectGame w, Canvas canvas) { if (Vector3.Distance(canvas.Eye, Mikoshi.At) < 150 && Folk.Likeness.Here("monk")) All.GetValue(w, _ => new()).Show(w, canvas); }

    // ---------------------------------------------------------------- the cloth

    private static ShaderMaterial Cloth(Vector4 tone, float worn) => Files.Surface("folk_robe").CreateMaterial(new PbrMaterial(Vector4.One, 0, .7f), new MaterialState { Blend = MaterialBlend.Opaque, Cull = MaterialCull.None }).With("tone", tone).With("other", tone).With("cut", new Vector4(0, .02f, worn, 0));
    private static ShaderMaterial Robe => field ??= Cloth(new(.026f, .027f, .031f, .84f), .7f);
    private static ShaderMaterial Under => field ??= Cloth(new(.40f, .37f, .31f, .80f), .5f);
    private static ShaderMaterial Sash => field ??= Cloth(new(.205f, .105f, .030f, .78f), .6f);
    // The beads are small enough to be of the same cloth. That saves a surface of their own.
    private static ShaderMaterial Wood => field ??= Cloth(new(.115f, .042f, .018f, .35f), 0);
    private static SkinnedModel Near => field ??= Sewn(1); private static SkinnedModel Far => field ??= Sewn(.42f);

    private static float Line(float y, ReadOnlySpan<Vector2> of) { for (int i = 1; i < of.Length; i++) if (y <= of[i].X || i == of.Length - 1) return float.Lerp(of[i - 1].Y, of[i].Y, Clay.Smooth(of[i - 1].X, of[i].X, y)); return 0; }
    private static readonly Vector2[] Wide = [new(0, .325f), new(.45f, .255f), new(.85f, .212f), new(1.06f, .205f), new(1.16f, .160f), new(1.23f, .088f), new(Collar, .066f)];
    private static readonly Vector2[] Deep = [new(0, .290f), new(.45f, .225f), new(.85f, .172f), new(1.06f, .150f), new(1.17f, .112f), new(1.24f, .084f), new(Collar, .070f)];
    /// <summary>How far a fold stands out: long ones that begin at the belt and at the shoulders and open toward the hem.</summary>
    private static float Fold(float a, float y)
    {
        float low = Clay.Smooth(1.05f, .05f, y), one = Sin(a * 8 + 1.3f * Sin(y * 2.1f) + .9f * Sin(a * 3 + 1)), two = Sin(a * 19 + 2.2f * Sin(y * 3.3f + a)); one = one > 0 ? Pow(one, .7f) : -Pow(-one, 1.6f);
        return low * (.030f * one + .010f * two) + .0045f * Sin(a * 13 + y * 9) * (1 - low);
    }
    private static Vector3 Body(float a, float y, float off = 0) { var (s, c) = SinCos(a); float f = 1 + Fold(a, y) / .25f; return new(s * (Line(y, Wide) * f + off), y - (y < .03f ? .012f * Sin(a * 8) : 0), c * (Line(y, Deep) * f + off) + .010f); }
    private static Hold On(Vector3 p) { float t = Math.Clamp(p.Y / Collar, 0, 1) * (Joints - 1); int k = Math.Min(Joints - 2, (int)t); return new(k, 1 - (t - k), k + 1, t - k); }

    private static SkinnedModel Sewn(float fine)
    {
        int N(int n) => Math.Max(3, (int)(n * fine)); var robe = new Flesh(); var under = new Flesh(); var sash = new Flesh(); var beads = new Flesh();
        void Sheet(Flesh to, int a, int b, Func<float, float, Vector3> f, Func<float, float, Vector2> metres, float panel, Func<float, float, float> open, Func<Vector3, bool>? gone = null) => to.Sheet(N(a), N(b), f, (u, v) => On(f(u, v)), (u, v, p) => new(open(u, v), Clay.Smooth(.30f, 0, p.Y), panel / 5, 1), metres, false, gone);
        Sheet(robe, 132, 60, (u, v) => Body(u * Tau, v * Collar), (u, v) => new(u * 1.5f, v * Collar), 1, (u, v) => .62f + 9 * Fold(u * Tau, v * Collar) * Clay.Smooth(1, .3f, v) + .25f * v, p => p.Z > .03f && p.Y > 1.0f && Abs(p.X) < .10f * (p.Y - 1.0f) / .24f);
        // White cloth in the opening on the breast.
        Sheet(under, 14, 12, (u, v) => { var p = Body((u - .5f) * 1.7f, .97f + .30f * v, -.002f); p.Z -= .010f * Sin(u * PI) * v; return p; }, (u, v) => new(u * .3f, v * .3f), 5, (u, v) => .55f + .3f * Abs(u - .5f) * 2);
        // Two collars, black over white, that cross on the breast.
        foreach (int s in (int[])[1, -1]) for (int k = 0; k < 2; k++)
        {
            int side = s; float inner = k == 0 ? .030f : 0, lift = (k == 0 ? .004f : .010f) + (s > 0 ? .005f : 0);
            Vector3 Band(float u, float v)
            {
                // From behind the neck round to the front, and then down over the breast.
                float t = v, y = t < .4f ? Collar + .024f + inner * .55f - .028f * Clay.Smooth(.1f, .4f, t) : float.Lerp(Collar - .004f + inner * .55f, .80f, (t - .4f) / .6f), a = t < .4f ? float.Lerp(PI, .55f, t / .4f) : float.Lerp(.55f, -.42f, Clay.Smooth(.4f, 1, t)), wide = .034f;
                var p = Body(a * side, Min(y, Collar), lift + .006f); p.Y = y; if (y > Collar - .02f) { float r = float.Lerp(1, .93f, (y - Collar + .02f) / .06f); p.X *= r; p.Z = (p.Z - .01f) * r + .01f; }
                var away = t < .4f ? new Vector3(0, -1, 0) : Vector3.Normalize(new(side * .75f, -.35f, 0)); p += away * (u - .5f + (k == 0 ? -.30f : 0)) * wide; p.Z += .004f * Sin(u * PI); return p;
            }
            Sheet(k == 0 ? under : robe, 6, 44, Band, (u, v) => new(v * .8f, u * .034f), 5, (_, _) => .9f);
        }
        // A cloth round the throat, up to the jaw.
        Sheet(under, 40, 8, (u, v) => { float a = u * Tau, t = Min(1, v * 1.6f), r = v < .62f ? .058f + .006f * Sin(t * PI) + .0025f * Sin(a * 5 + t * 6) : .058f * (1 - (v - .62f) / .38f); return new(Sin(a) * r, Collar - .03f + .068f * t + (v > .62f ? -.02f * (v - .62f) : 0), Cos(a) * r * 1.05f + .012f); }, (u, v) => new(u * .4f, v * .1f), 5, (u, v) => v < .62f ? .6f + .3f * v : .2f);
        // Wide sleeves. The hands are inside, one in the other, and the bags hang below them.
        foreach (int s in (int[])[1, -1])
        {
            int side = s; Vector3 a = new(side * .135f, 1.120f, 0), b = new(side * .285f, .93f, .035f), c = new(side * .015f, .865f, .245f);
            Vector3 Path(float t) => a * ((1 - t) * (1 - t)) + b * (2 * t * (1 - t)) * 1.12f + c * (t * t);
            Vector3 Sleeve(float u, float v)
            {
                float t = v, turn = u * Tau; var p = Path(t); var g = Path(Min(1, t + .02f)) - Path(Max(0, t - .02f)); var x = Vector3.Normalize(new Vector3(g.Z, 0, -g.X) * side + new Vector3(1e-5f, 0, 0)); float drop = float.Lerp(.085f, .40f, Clay.Smooth(.15f, .85f, t)), thick = float.Lerp(.075f, .050f, t) * (1 + .20f * Sin(t * 21 + 5 * Cos(turn)));
                var (sn, cs) = SinCos(turn); float shut = v > .985f ? .15f : 1, high = cs > 0 ? .058f * cs : drop * -Pow(-cs, .75f); float slack = cs < 0 ? .020f * Sin(cs * 9 + t * 11 + side) * -cs : 0;
                return p + x * (sn * thick * (1 - .35f * Max(0, -cs)) + slack) * shut + new Vector3(0, high, 0) + new Vector3(0, 0, .030f * Max(0, -cs) * t);
            }
            Sheet(robe, 34, 40, Sleeve, (u, v) => new(u * .9f + side, v * .55f), side > 0 ? 2 : 3, (u, v) => .55f + .35f * Max(0, Cos(u * Tau)) + .2f * Sin(v * 21 + 5 * Cos(u * Tau)));
        }
        // A sash of ochre over the left shoulder, under the right arm, with its seams across.
        Sheet(sash, 90, 8, (u, v) =>
        {
            float a = u * Tau; float y = 1.00f + .165f * Sin(a) + (v - .5f) * (.15f + .05f * Max(0, -Sin(a))); return Body(a, Min(y, 1.21f), .013f + .010f * Max(0, Sin(a)) + .003f * Sin(v * 9 + a * 3)) with { Y = Min(y, 1.215f) };
        }, (u, v) => new(u * 1.4f, v * .2f), 4, (u, v) => .75f + .2f * Sin(v * 9 + u * 19));
        // Prayer beads hang from where the hands are.
        int many = fine < 1 ? 14 : 27; for (int i = 0; i < many; i++)
        {
            float t = (i + .5f) / many, h = Sin(t * PI); var at = new Vector3((t - .5f) * .105f * (1.2f - .3f * h), .80f - .235f * h, .305f + .012f * h); float r = i == many / 2 ? .0145f : .0095f * (fine < 1 ? 1.5f : 1);
            beads.Sheet(fine < 1 ? 6 : 10, fine < 1 ? 4 : 6, (u, v) => { var (sa, ca) = SinCos(u * Tau); var (sb, cb) = SinCos((v - .5f) * PI); return at + new Vector3(sa * cb, sb, ca * cb) * r; }, (_, _) => On(new(0, .80f, 0)), (_, v, _) => new(.4f + .6f * v, 0, .2f, 1), (u, v) => new(u, v));
        }
        (Vector3 At, Quaternion Turn)[] bind = [.. Enumerable.Range(0, Joints).Select(i => (new Vector3(0, i * Collar / (Joints - 1), 0), Quaternion.Identity))];
        return new([robe.Part("robe", Robe, bind), under.Part("under", Under, bind), sash.Part("sash", Sash, bind), beads.Part("beads", Wood, bind)], [.. bind.Select((b, i) => new Joint($"m{i}", -1, b.At, b.Turn, Vector3.One))], []);
    }

    // ---------------------------------------------------------------- where it is

    /// <summary>How broad he is beside a man.</summary>
    private static float Broad(float high) => high < Mikoshi.Child ? .76f * high / Mikoshi.Child : high < Man ? float.Lerp(.76f, 1, (high - Mikoshi.Child) / (Man - Mikoshi.Child)) : Pow(high / Man, .66f);
    private static Quaternion Facing(Vector3 up, Vector3 ahead) { up = Vector3.Normalize(up); var z = Vector3.Normalize(ahead - up * Vector3.Dot(ahead, up)); var x = Vector3.Cross(up, z); return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, up.X, up.Y, up.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1))); }

    /// <param name="over">To what he bends, when he does.</param>
    /// <param name="falls">From 0 to 1 while there is nobody in the robe any more.</param>
    private void Body(Canvas canvas, Vector3 feet, Vector3 ahead, float high, float bends, float bows, Vector3 over, float falls)
    {
        float broad = Broad(high) * (1 + .5f * falls), top = MathF.Max(.05f, (high - .285f * broad) * (1 - falls)), t_ = canvas.Time, sway = .010f * high * Clay.Smooth(1, 6, high); var out_ = over - feet; out_.Y = 0; float away = out_.Length(); out_ = away > .01f ? out_ / away : ahead;
        float reach = bends * Max(0, Min(.40f * high, away - .9f)); var side = Vector3.Cross(Vector3.UnitY, ahead);
        Vector3 Way(float t) => feet + new Vector3(0, top * (t - .13f * bends * t * t * t * t), 0) + out_ * reach * Pow(t, 2.4f) + ahead * bows * broad * .34f * Pow(Max(0, t - .35f), 1.5f) + side * sway * Sin(t_ * .9f + t * 2) * t * t;
        for (int i = 0; i < Joints; i++)
        {
            float t = i / (Joints - 1f); var up = Way(Min(1, t + .03f)) - Way(Max(0, t - .03f)); if (falls > 0) up = Vector3.UnitY; float wide = broad * (1 + .02f * Sin(t_ * 1.5f) * Clay.Smooth(.6f, .85f, t));
            _bones[i] = new($"m{i}", -1, Way(t), Facing(up, ahead), new Vector3(wide, broad, wide));
        }
        float near = Vector3.Distance(canvas.Eye, feet + new Vector3(0, Min(high, 1.5f), 0)) / broad; int which = near < 9 ? 0 : 1; var pose = _poses[which] ??= (which == 0 ? Near : Far).CreatePose(SkinningMode.Gpu); pose.SetLocal(_bones); pose.AddTo(canvas.Scene, Matrix4x4.Identity, Vector4.One);
        if (falls > .8f || !Folk.Likeness.Here("monk")) return;
        // The head looks at you, wherever you are.
        var face = _face ??= new("monk"); var collar = Way(1); var eyes = collar + new Vector3(0, .15f * broad, 0); var look = Vector3.Normalize(canvas.Eye - eyes); if (Vector3.Dot(look with { Y = 0 }, ahead) < .15f && bends < .3f) look = ahead; look = Vector3.Normalize(Vector3.Lerp(ahead, look, .8f) - new Vector3(0, bows * .55f, 0));
        var turn = Matrix4x4.CreateFromQuaternion(Facing(Vector3.Normalize(Vector3.UnitY + (Way(1) - Way(.94f)) / (top * .06f) * .5f), look)); var rest = Folk.Likeness.Worlds([.. face.Full.Bones])[face.Full.FindBone("neck")].Translation; var place = Matrix4x4.CreateTranslation(-rest - new Vector3(0, .078f, .008f)) * Matrix4x4.CreateScale(broad * 1.12f) * turn * Matrix4x4.CreateTranslation(collar);
        // Small he is grave. The higher he gets, the more he likes it.
        float glad = Clay.Smooth(2, 9, high), wink = Exp(-Pow((t_ % 4.7f - 3.1f) / .10f, 2)); _dread += (glad - _dread) * .1f; face["mouthSmileLeft"] = face["mouthSmileRight"] = .15f + .85f * glad; face["eyeWideLeft"] = face["eyeWideRight"] = .7f * glad; face["browInnerUp"] = .3f + .4f * glad; face["jawOpen"] = .22f * glad; face["eyeBlinkLeft"] = face["eyeBlinkRight"] = Max(wink, .25f * (1 - glad) + bows * .6f);
        Matrix4x4.Invert(place, out var back); var to = Vector3.Transform(canvas.Eye, back) - (rest + new Vector3(0, .13f, .08f)); face.Gaze = to.Z > .05f ? new(Math.Clamp(Atan2(to.X, to.Z), -.4f, .4f), Math.Clamp(Atan2(to.Y, to.Z), -.3f, .3f)) : default;
        face.Alone(canvas, place, broad);
    }

    private static readonly House Mark = new("mikoshi-stone", (m, _, _) =>
    {
        // An old stone for the miles, sunk into the bank, with a flat head.
        m.Slab(Looks.Field, new(0, .16f, 0), new(.34f, .60f, .27f), .2f, new(.60f, .60f, .56f), 6); m.Slab(Looks.Field, new(.30f, .02f, .10f), new(.26f, .16f, .22f), .9f, new(.52f, .53f, .48f), 4);
    }, 1);
    private static readonly House Hat = new("mikoshi-hat", (m, _, _) => m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = .245f * v; return new(Cos(a) * r, .150f * (1 - v * (.86f + .14f * v)) + .0015f * Sin(v * 90), Sin(a) * r); }, 48, 24, Vector3.UnitY, (u, v) => new(u * 1.5f, v * .25f), (_, v) => new(.55f, .50f, .42f, .6f + .4f * v)), 1);

    private void Show(ProjectGame w, Canvas canvas)
    {
        var m = w.Mikoshi; float b = canvas.Blend; Mark.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(Mikoshi.On.X, Mikoshi.On.Z)) * Matrix4x4.CreateTranslation(Mikoshi.Stone));
        if (w.Fact("mikoshi") == "cut" && (m.Mood != MikoshiMood.Smoke || m.Ticks > 20)) { float t = m.Mood == MikoshiMood.Smoke ? Clay.Smooth(20, 75, m.Ticks + b) : 1; Hat.Draw(canvas, Matrix4x4.CreateRotationX(.12f + 5 * (1 - t)) * Matrix4x4.CreateRotationY(1 + 4 * (1 - t)) * Matrix4x4.CreateTranslation(Mikoshi.At + new Vector3(0, .02f + 1.6f * (1 - t), 0)), moves: t < 1); }
        if (m.Mood == MikoshiMood.Smoke)
        {
            // Out of the empty robe comes smoke, and then there is no robe either.
            float t = m.Ticks + b, high = m.High; if (_puffed != w.Tick - m.Ticks) { _puffed = w.Tick - m.Ticks; float size = .5f + high * .14f; _smoke = new(new ParticleEffect { Capacity = 56, Bursts = [new(0, 26), new(.12f, 16), new(.25f, 12)], Duration = .4f, Lifetime = new(1.2f, 2.3f), Shape = ParticleShape.Box, ShapeSize = new(size * .4f, high * .42f, size * .4f), Spread = PI, Speed = new(.2f, .9f), Gravity = new(0, .35f, 0), Drag = 1.6f, Size = new(size * .7f, size * 1.2f), SizeCurve = new(.5f, 1.2f, 1.8f, 2.3f), Opacity = new(0, .8f, .4f, 0), StartColor = new(.16f), EndColor = new(.30f), Look = ParticleLook.Puff, Erosion = .75f, Billows = 2 }, 41, m.Feet + new Vector3(0, high * .5f, 0), canvas.Time - t / 60); }
            _smoke!.Advance(canvas.Time); _smoke.Draw(canvas.Scene); if (t < 16) Body(canvas, m.Feet, m.Ahead, high, 0, 0, w.Hunter.Feet, Clay.Smooth(0, 16, t) * .98f + .01f); return;
        }
        if (!m.Here) return; var feet = canvas.Between(m.Before, m.Feet); float tall = float.Lerp(m.Was, m.High, b), tips = m.Tips + b; if (!canvas.Sees(feet + new Vector3(0, tall / 2, 0), tall, 140)) return;
        var ahead = Vector3.Normalize(Vector3.Lerp(m.AheadBefore, m.Ahead, b) + new Vector3(1e-5f, 0, 0)); float bows = Clay.Smooth(0, 22, tips) * (1 - Clay.Smooth(60, 95, tips));
        Body(canvas, feet, ahead, tall, float.Lerp(m.BendsBefore, m.Bends, b), bows, canvas.Between(w.Hunter.FeetBefore, w.Hunter.Feet), 0);
    }

    /// <summary>On the turntable: "show:mikoshi" as a child, "show:mikoshi-man" and "show:mikoshi-tall".</summary>
    public static void Add()
    {
        foreach (var (name, high, bends) in new[] { ("mikoshi", Mikoshi.Child, 0f), ("mikoshi-man", Man, 0f), ("mikoshi-tall", 9f, 1f) })
        {
            MikoshiPicture? one = null; Show_(name, c => (one ??= new()).Body(c, default, new(0, 0, 1), high, bends, 0, new(0, 0, 5), 0));
        }
        static void Show_(string name, Action<Canvas> draw) => MantisProject.Show.Add(name, draw);
    }
}
