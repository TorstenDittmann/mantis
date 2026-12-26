using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using Joint = Mantis.Rendering.Bone;

namespace MantisProject.Yokai;

/// <summary>Draws a <see cref="LongNeck"/> as pieces of skin that follow each other, each with its own bones.</summary>
internal sealed class LongNeckPicture
{
    private const int Rings = 65, Around = 28; private const float Gap = .05f;
    /// <summary>Half of its width and of its depth where it meets the head.</summary>
    public const float Wide = .049f, Deep = .051f;
    private static readonly Assets Files = Assets.Load(typeof(ProjectGame).Assembly);
    private static ShaderMaterial Skin => field ??= Files.Surface("yokai_neck").CreateMaterial(new PbrMaterial(Vector4.One, 0, .62f) { Scatter = new(.16f, .07f, .045f), ScatterDepth = .0022f }, new MaterialState { Blend = MaterialBlend.Opaque });
    private readonly ShaderMaterial _skin = Skin; public LongNeckPicture() { }
    /// <summary>For somebody with skin of another colour.</summary>
    public LongNeckPicture(Vector3 tone) => _skin = Skin.With("tone", new Vector4(tone, 1));
    private SkinnedModel Piece => field ??= Build(2, false); private SkinnedModel Plain => field ??= Build(1, false);
    // The first piece comes out of the skin of the head, near and far.
    private SkinnedModel Nape => field ??= Build(2, true); private SkinnedModel NapePlain => field ??= Build(1, true);
    /// <summary>What takes a while to make, so that somebody can make it beside the game.</summary>
    public IEnumerable<Action> Parts() => [() => _ = Piece, () => _ = Plain, () => _ = Nape, () => _ = NapePlain];
    private readonly List<SkinPose> _near = [], _far = []; private readonly Joint[] _bones = new Joint[Rings];

    // The throat is in front. Two tendons run from behind the ears down to the pit of the throat, and between them stands the windpipe.
    private static (Vector3 At, float Tendon) Skin_(float a, float y, bool top)
    {
        var (s, c) = SinCos(a); float turn = Tau * y / ((Rings - 1) * Gap), side = Abs(a), at = 1.02f + .34f * Sin(turn) + .10f * Sin(3 * turn);
        // Under the head they start behind the ears and come forward, narrow and hard, as on somebody who holds up something heavy.
        float under = top ? 1 - Smooth(.0f, .22f, y) : 0; at += .62f * under; float tendon = Exp(-Pow((side - at) / (.20f - .055f * under), 2)) * (1 + .9f * under * (1 - under * .5f)), pipe = Exp(-Pow(a / .34f, 2)), pit = Exp(-Pow((side - at + .42f) / .20f, 2)), nape = Exp(-Pow((side - 2.75f) / .30f, 2));
        float r = 1 + .20f * tendon + .16f * pipe - .16f * pit + .10f * nape; var at_ = new Vector3(s * Wide * r, y, c * Deep * r); if (!top) return (at_, tendon);
        // The skin of the head ends in a ring of eight centimetres, two and a half below this point. The neck begins inside it and comes through it.
        float ring = .0395f * (.90f + .125f * Smooth(.004f, .021f, y)), grown = Smooth(.020f, .17f, y), out_ = Smooth(.024f, .075f, y) * (1 - grown); float hard = 1 + out_ * (.20f * Min(1.3f, tendon) + .13f * pipe - .20f * pit); return (Vector3.Lerp(new(s * ring * hard, y, c * ring * hard), at_, grown), Min(1.2f, tendon * MathF.Max(grown, out_)));
    }
    private SkinnedModel Build(int fine, bool top)
    {
        var flesh = new Flesh(); const float all = (Rings - 1) * Gap; float Y(float v) => top ? all * MathF.Pow(v, 1.6f) : all * v;
        flesh.Sheet(Around * fine, (Rings - 1) * fine, (u, v) => Skin_((u - .5f) * Tau, Y(v), top).At, (_, v) => { float t = Y(v) / Gap; int k = Math.Min(Rings - 2, (int)t); float s = t - k; s = s * s * (3 - 2 * s); return new(k, 1 - s, k + 1, s); }, (u, v, _) => new(u - .5f, Y(v), Skin_((u - .5f) * Tau, Y(v), top).Tendon, 1), (u, v) => new(u, v));
        (Vector3 At, Quaternion Turn)[] bind = [.. Enumerable.Range(0, Rings).Select(i => (new Vector3(0, i * Gap, 0), Quaternion.Identity))];
        return new([flesh.Part("neck", _skin, bind)], [.. bind.Select((b, i) => new Joint($"n{i}", -1, b.At, b.Turn, Vector3.One))], []);
    }

    /// <summary>The frame of the end of the neck, for the head: its x to the left ear, y out of the neck, z to where the face looks.</summary>
    public Matrix4x4 Top { get; private set; }

    /// <param name="cold">How cold the skin is, from 0 to 1.</param>
    public void Draw(Canvas canvas, LongNeck neck, float cold = .6f)
    {
        float t = canvas.Blend; var way = new List<Vector3>(); var a = neck.Before; var b = neck.Line; for (int i = 0; i < b.Count; i++) way.Add(i < a.Count ? Vector3.Lerp(a[i], b[i], t) : b[i]);
        var head = Vector3.Lerp(neck.HeadBefore, neck.Head, t); var look = Vector3.Normalize(Vector3.Lerp(neck.AheadBefore, neck.Ahead, t)); way.Add(head);
        // The last hand's breadth stands upright under the skull, however the rest of it comes.
        var crown = Vector3.Normalize(Vector3.UnitY - look * Vector3.Dot(Vector3.UnitY, look) + new Vector3(0, .25f, 0));
        Draw(canvas, way, crown, look, neck.Gulps, cold);
    }
    public void Draw(Canvas canvas, List<Vector3> way, Vector3 crown, Vector3 look, IReadOnlyList<float> gulps, float cold, float slim = 0)
    {
        // A smooth line through all points, from the head to the collar, in equal steps.
        var line = Even(way, crown); int n = line.Count; float total = (n - 1) * Gap, stretch = Math.Clamp((total - .5f) / 6, 0, 1); var turn = new Quaternion[n]; var z = Vector3.Normalize(look - crown * Vector3.Dot(look, crown));
        for (int i = 0; i < n; i++)
        {
            // The throat goes along without a twist of its own.
            var y = Vector3.Normalize(line[Math.Max(0, i - 1)] - line[Math.Min(n - 1, i + 1)]); if (i == 0) y = Vector3.Normalize(Vector3.Lerp(y, crown, .8f)); z = Vector3.Normalize(z - y * Vector3.Dot(z, y)); var x = Vector3.Cross(y, z); turn[i] = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(new(-x.X, -x.Y, -x.Z, 0, -y.X, -y.Y, -y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
            if (i == 0) Top = new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, line[0].X, line[0].Y, line[0].Z, 1);
        }
        int piece = 0;
        for (int from = 0; from < n - 1; from += Rings - 1, piece++)
        {
            var middle = line[Math.Min(n - 1, from + Rings / 2)]; bool near = Vector3.Distance(middle, canvas.Eye) < 5; var poses = near ? _near : _far; while (poses.Count <= piece) poses.Add((poses.Count == 0 ? near ? Nape : NapePlain : near ? Piece : Plain).CreatePose(SkinningMode.Gpu)); if (!canvas.Sees(middle, Rings * Gap * .6f, 120)) continue;
            for (int k = 0; k < Rings; k++)
            {
                int i = Math.Min(n - 1, from + k); float s = i * Gap, end = Math.Min(s, total - s), thin = 1 - .12f * stretch * Smooth(.15f, 1.1f, end); if (slim > 0) thin *= 1 - slim * (.46f - .10f * Smooth(.3f, total, s)) * Smooth(.03f, .60f, s) + slim * .075f * Pow(Abs(Sin(s * PI / .078f)), 3) * Smooth(.10f, .35f, s); foreach (float g in gulps) thin += .40f * Exp(-Pow((s - g) / .055f, 2)); thin += .035f * Sin(s * 5.3f + 1) * Smooth(.2f, 1, end); 
                // Strong where it leaves the shoulders, thin on its way.
                if (total > .6f) thin *= 1 + .62f * Exp(-Pow((total - s) / .30f, 2)) - .12f * Smooth(.25f, .8f, s); if (from + k > n - 1) thin = .01f;
                // Where it bends, the flesh is drawn thin over what is inside: flatter in the plane of the bend, and narrower altogether.
                int far = 4, p = Math.Max(0, i - far), q = Math.Min(n - 1, i + far); var bow = Vector3.Zero; if (p < i && q > i) { var u = Vector3.Normalize(line[i] - line[p]); var o = Vector3.Normalize(line[q] - line[i]); bow = (o - u) / (Vector3.Distance(line[p], line[q]) * .5f); }
                float round = Math.Min(1, bow.Length() * .16f) * Smooth(.03f, .20f, end); var flat = new Vector3(1); if (round > .001f) { var way_ = Vector3.Normalize(bow); float bx = Vector3.Dot(way_, Vector3.Transform(Vector3.UnitX, turn[i])), bz = Vector3.Dot(way_, Vector3.Transform(Vector3.UnitZ, turn[i])); flat = new(1 - round * (.12f + .20f * bx * bx), 1, 1 - round * (.12f + .20f * bz * bz)); }
                _bones[k] = new($"n{k}", -1, line[i], turn[i], new Vector3(thin, 1, thin) * flat);
            }
            poses[piece].SetLocal(_bones); poses[piece].AddTo(canvas.Scene, Matrix4x4.Identity, new(from * Gap, total, stretch, cold + slim));
        }
    }
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    private static List<Vector3> Even(List<Vector3> way, Vector3 crown)
    {
        var p = new List<Vector3>(way); p.Reverse();
        if (p.Count > 8)
        {
            // Flesh does not fold: the last metre comes round in one wide bow until it stands under the skull.
            var a = p[0]; var d = p[6]; var b = a - crown * .42f; var c = d + Vector3.Normalize(p[5] - p[7]) * .34f; p.RemoveRange(1, 5);
            for (int i = 8; i >= 1; i--) { float t = i / 9f, s = 1 - t; p.Insert(1, a * (s * s * s) + b * (3 * s * s * t) + c * (3 * s * t * t) + d * (t * t * t)); }
        }
        else p.Insert(1, p[0] - crown * .10f); if (p.Count > 3 && Vector3.Distance(p[1], p[2]) < .06f) p.RemoveAt(2); var to = new List<Vector3> { p[0] }; float left = Gap; var last = p[0];
        for (int i = 0; i + 1 < p.Count; i++)
        {
            Vector3 a = p[Math.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.Min(p.Count - 1, i + 2)]; if (i == 0) a = b + crown * .1f;
            for (int k = 1; k <= 12; k++) { var q = Curve(a, b, c, d, k / 12f); float far = Vector3.Distance(last, q); while (far >= left && far > 1e-6f) { last = Vector3.Lerp(last, q, left / far); to.Add(last); far = Vector3.Distance(last, q); left = Gap; } left -= far; last = q; }
        }
        return to;
    }
}

/// <summary>On the turntable: "show:neck" comes out of a collar and grows, "show:neck-near" is one piece of it at arm's length.</summary>
internal static class LongNeckShow
{
    private static Folk.Likeness? _warm, _bloodless;
    /// <summary>The head on the end of the neck. Asleep its eyes are open, and look at nothing.</summary>
    public static void Head(Canvas c, Matrix4x4 top, bool asleep = false, bool sees = false, bool stern = false)
    {
        if (!Folk.Likeness.Here("otama")) return; var _she = stern ? _bloodless ??= new("bloodless") : _warm ??= new("otama");
        if (asleep)
        {
            // The eyes are open and wet, and come after whoever stands there, slowly, like the eyes of somebody who is not sure whether this is still the dream.
            float dt = Math.Clamp(c.Time - _then, 0, .1f); _then = c.Time; Matrix4x4.Invert(top, out var back); var to = Vector3.Transform(c.Eye, back) - new Vector3(0, .12f, .06f); bool front = sees && to.Z > .15f;
            var want = front ? new Vector2(Math.Clamp(Atan2(to.X, to.Z), -.42f, .42f), Math.Clamp(Atan2(to.Y, to.Z), -.25f, .25f)) : new(0, -.03f); _gaze = Vector2.Lerp(want, _gaze, Exp(-dt * 1.6f)); _wonder = float.Lerp(front ? 1 : 0, _wonder, Exp(-dt * 1.2f));
            float wink = Exp(-Pow((c.Time % 5.3f - 4.1f) / .13f, 2)); _she["eyeBlinkLeft"] = MathF.Max(.26f - .26f * _wonder, wink * .95f); _she["eyeBlinkRight"] = MathF.Max(.33f - .33f * _wonder, wink * .95f); _she["jawOpen"] = .07f + .06f * _wonder; _she["browInnerUp"] = .15f + .55f * _wonder; _she["eyeWideLeft"] = _she["eyeWideRight"] = .30f * _wonder; _she.Gaze = _gaze;
            // In the row she does not blink, and wonders about nothing.
            _she["mouthFrownLeft"] = _she["mouthFrownRight"] = stern ? .55f : 0; if (stern) { _she["eyeBlinkLeft"] = _she["eyeBlinkRight"] = 0; _she["jawOpen"] = .02f; _she["browInnerUp"] = 0; _she["browDownLeft"] = _she["browDownRight"] = .25f; _she["eyeWideLeft"] = _she["eyeWideRight"] = .55f; } else _she["browDownLeft"] = _she["browDownRight"] = 0;
        }
        var rest = Folk.Likeness.Worlds([.. _she.Full.Bones])[_she.Full.FindBone("neck")].Translation; _she.Alone(c, Matrix4x4.CreateTranslation(-rest - new Vector3(0, .055f, .012f)) * Matrix4x4.CreateScale(stern ? 1.16f : 1.06f) * top);
    }
    private static float _then, _wonder; private static Vector2 _gaze;
    public static void Add()
    {
        LongNeck? neck = null; LongNeckPicture? picture = null; int tick = 0;
        Show.Add("neck", c =>
        {
            picture ??= new(); int now = (int)(c.Time * 60); if (neck == null) { neck = new(); neck.Place(new(-1.3f, 1.0f, -.6f), Vector3.UnitY, new(0, 0, 1)); }
            for (; tick <= now; tick++) { float t = tick / 60f; if (tick % 80 == 60) neck.Gulps.Add(0); neck.Go(t < 2 ? new(-1.1f, 1.7f, .2f) : t < 4 ? new(-.2f, 1.55f, -.5f) : t < 6 ? new(.7f, 1.9f, -.1f) : new(.9f, 1.35f, .7f), 1.6f, new(.4f, 1.4f, 4)); }
            picture.Draw(c, neck); Head(c, picture.Top);
        });
        Show.Add("neck-near", c => { picture ??= new(); picture.Draw(c, [new(-1.2f, .9f, -.2f), new(-.8f, 1.0f, 0), new(-.4f, 1.12f, .1f), new(-.1f, 1.05f, .1f), new(.15f, 1.0f, .05f), new(.2f, 1.2f, .05f)], Vector3.UnitY, new(0, 0, 1), [.62f], .7f); Head(c, picture.Top); });
    }
}
