using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A hare in its winter coat, white but for the tips of its ears. It lies in the snow and trusts that nobody sees it, until one is almost on it. Then it goes off in bounds, with a sharp turn here and there, and sits up far away.
/// Its tracks tell where it went. They also tell where it was going before anybody came.
/// </summary>
internal sealed class Hares : Wary.Band
{
    internal enum Does { Lie, Sit, Run }
    public Does Now { get; private set; } private Vector3 _at, _was, _ahead, _aheadWas, _way; private int _since, _runs; private float _went, _wentWas, _pace, _up, _upWas; private Vector3 _what;
    public Hares(Wary.Ground_ home) : base(home) { _at = _was = home.Spot; _ahead = _aheadWas = Unit(Flat(home.Side) + Scale(Right(home.Side), 1.2f)); }
    /// <summary>Only where snow lies it wears white.</summary>
    public bool Brown => Isle.At(Home.Spot) != Region.Shut; /// <summary>By night it sits upright beside the road and eats.</summary>
    public void Sits() { _told = true; To(Does.Sit); _up = _upWas = 1; }
    public override Vector3 Middle => _at;
    private void To(Does now) => (Now, _since) = (now, 0);
    public override void Tick(ProjectGame w, Wary all)
    {
        (_was, _aheadWas, _wentWas, _upWas) = (_at, _ahead, _went, _up); if (_since == 0 && _runs == 0 && Now == Does.Lie && !_told) { _told = true; Old(w); } _since++; var worst = all.Most(_at, Now == Does.Lie ? .36f : .9f);
        switch (Now)
        {
            case Does.Lie: _up = Mix(_up, worst.Much > .7f ? .25f : 0, .05f); if (worst.Much > 1) Off(w, worst.At); break;
            case Does.Sit: _up = Mix(_up, 1, .08f); _pace = 0; if (_since > 30 && worst.Much > .4f) _ahead = Exact.Turn(_ahead, Unit(Flat(_at - worst.At)), .02f); if (worst.Much > 1 && _since > 20) Off(w, worst.At); else if (_since > 900) To(Does.Lie); break;
            case Does.Run:
                _up = Mix(_up, 0, .2f); _pace = Mix(_pace, 11.5f, .07f); if (_since % 52 == 0) { float side = SeededNoise.At(Home.Seed, _runs * 9 + _since / 52, 0, 9401) < .5f ? -1 : 1; _way = Unit(Unit(Flat(_at - _what)) + Scale(Right(Unit(Flat(_at - _what))), side * .9f)); }
                _ahead = Exact.Turn(_ahead, _way, .16f); var to = Ground.On(Ground.Walk(_at, Scale(_ahead, _pace / 60), .16f)); if (Far(to, _at) < _pace / 60 * .4f) _way = Unit(_way + Scale(Right(_ahead), .8f)); int bound = (int)(_went / Stride); _went += Far(to, _at); _at = to;
                if ((int)(_went / Stride) != bound) { Marks(w, _at, _ahead); w.Cue("foot-dirt", _at, .35f); }
                if (_since > 230 && Far(_at, _what) > (_runs < 3 ? 38 : 85) || _since > 700) { To(Does.Sit); if (_runs > 2 && Far(_at, w.Hunter.Feet) > 60) Over = true; } break;
        }
    }
    private const float Stride = 1.55f; private bool _told;
    private void Off(ProjectGame w, Vector3 from) { _what = from; _runs++; _way = Unit(Flat(_at - from)); To(Does.Run); w.Cue("leaves", _at, .5f); }
    /// <summary>Two small ones behind each other, and before them two long ones side by side: only a hare writes like that.</summary>
    private static void Marks(ProjectGame w, Vector3 at, Vector3 ahead)
    {
        var s = Snowed.Of(w); var side = Right(ahead); s.Paw(w, at - Scale(ahead, .30f), ahead, .045f, .55f); s.Paw(w, at - Scale(ahead, .12f) + Scale(side, .02f), ahead, .045f, .55f); foreach (float to in (float[])[-.075f, .075f]) s.Paw(w, at + Scale(ahead, .22f) + Scale(side, to), ahead, .075f, .75f);
    }
    /// <summary>It came from the road this morning. Whoever follows that line comes to where it lies.</summary>
    private void Old(ProjectGame w) { var from = Home.View; float far = Far(from, _at); for (float t = 1.2f; t < far - .6f; t += .95f) { var way = Unit(Flat(_at - from)); Marks(w, Ground.On(from + Scale(way, t) + Scale(Right(way), .9f * MathF.Sin(t * .7f))), way); } }

    // ---- For the eye alone

    private const int Lies = 0, Laid = 1, Raised = 2, Front = 3, Rear = 4, Hinds = 5, Fores = 6, Sat = 7, Kinds = 8; private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[Kinds * 6];
    public static void Ahead() { for (int i = 0; i < Shapes.Length; i++) Of(i); }
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Make(i % Kinds, i / Kinds % 2 == 1 ? Stuff.Brown : Stuff.Fluff, i / (Kinds * 2)), later: true); }
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 Neck = V(0, .175f, -.140f), Nape = V(0, .300f, -.092f), Hip = V(0, .15f, .13f), Breast = V(0, .13f, -.12f);
    private static Mesh Make(int i, Stuff fur, int step)
    {
        var c = step switch { 2 => new Craft { Detail = .2f, Broad = 1.3f, Least = .08f }, 1 => new Craft { Detail = .34f, Least = .02f }, _ => new Craft { Detail = .6f } }; (Stuff, float, float) White(Vector3 p, Vector3 n) => (step < 2 && n.Y < -.35f ? Stuff.Fluff : fur, n.Y > .72f ? .42f : .86f, 1);
        float leg = step == 0 ? .012f : .0062f; // From afar the legs are thinner than what the hand cuts, and would fall apart.
        switch (i)
        {
            case Lies:
            {
                var clay = new Clay().Egg(0, V(0, .105f, .070f), V(.084f, .100f, .118f), .04f).Egg(0, V(0, .092f, -.075f), V(.064f, .078f, .098f), .06f).Rod(0, V(0, .12f, -.10f), Neck, .056f, .046f, 1, .05f);
                foreach (float s in (float[])[-1, 1]) clay.Egg(0, V(s * .066f, .076f, .072f), V(.032f, .068f, .080f), .012f).Rod(0, V(s * .070f, .018f, .095f), V(s * .064f, .015f, -.050f), .019f, .015f, 1.2f, .008f).Rod(0, V(s * .034f, .045f, -.12f), V(s * .032f, .012f, -.170f), .018f, .014f, 1, .015f);
                c.Carve(clay, .017f, White); Coat(c, fur, clay, V(0, .09f, .02f), 220, .030f, 1); Scut(c, V(0, .100f, .192f)); break;
            }
            // It sits on its long hind feet, and the forelegs hold the breast up.
            case Sat:
            {
                var clay = new Clay().Egg(0, V(0, .108f, .070f), V(.084f, .100f, .108f), .04f).Rod(0, V(0, .140f, .030f), V(0, .225f, -.070f), .076f, .056f, 1, .05f).Rod(0, V(0, .225f, -.070f), Nape, .054f, .042f, 1, .04f);
                foreach (float s in (float[])[-1, 1]) clay.Egg(0, V(s * .064f, .082f, .060f), V(.034f, .072f, .078f), .012f).Rod(0, V(s * .070f, .018f, .095f), V(s * .066f, .015f, -.060f), .019f, .015f, 1.2f, .008f).Rod(0, V(s * .036f, .180f, -.090f), V(s * .031f, .090f, -.112f), .025f, .017f, 1, .02f).Rod(0, V(s * .031f, .090f, -.112f), V(s * .029f, .014f, -.118f), .0155f, .0135f, 1, .008f).Egg(0, V(s * .029f, .012f, -.128f), V(.015f, .012f, .023f), .006f);
                c.Carve(clay, .017f, (p, n) => step < 2 && (n.Y < -.35f || n.Z < -.80f && p.Y > .13f && p.Y < .24f) ? (Stuff.Fluff, .9f, 1) : White(p, n)); Coat(c, fur, clay, V(0, .11f, .05f), 160, .028f, 1); Scut(c, V(0, .085f, .180f)); break;
            }
            // What makes it a hare: a round head with a blunt nose, an eye at its side as large as a berry in a pale ring, and ears longer than the whole head.
            case Laid or Raised:
            {
                var clay = new Clay().Egg(0, V(0, .026f, -.036f), V(.037f, .045f, .054f), .02f).Rod(0, V(0, .016f, -.060f), V(0, .006f, -.094f), .031f, .024f, 1, .02f).Rod(0, V(0, 0, .02f), V(0, .01f, -.02f), .038f, .034f, 1, .02f);
                foreach (float s in (float[])[-1, 1]) clay.Egg(0, V(s * .013f, .002f, -.090f), V(.016f, .015f, .020f), .008f);
                c.Carve(clay, .0085f, (p, n) => (fur, n.Y > .72f ? .5f : n.Y < -.5f ? 1 : .86f, 1)); Coat(c, fur, clay, V(0, .012f, -.02f), 50, .014f, .4f);
                foreach (float s in (float[])[-1, 1])
                {
                    bool laid = i == Laid; var root = V(s * .017f, .056f, -.014f); var way = Vector3.Normalize(laid ? V(s * .17f, .03f, 1) : V(s * .20f, 1, .16f)); var open = Vector3.Normalize(laid ? V(s * .75f, .70f, 0) : V(s * .72f, 0, -.70f));
                    c.Leaf(fur, root, way, open, .0300f, .172f, .55f, .62f); c.Leaf(step < 2 ? Stuff.Down : fur, root + way * .012f + open * .0035f, way, open, .0170f, .135f, .55f, .55f); c.Leaf(Stuff.Feather, root + way * .122f + open * .0150f, way + open * .30f, open, .0225f, .062f, .4f, 0); c.Leaf(Stuff.Feather, root + way * .122f + open * .0025f, way + open * .09f, open, .0225f, .062f, .4f, 0);
                    c.Place = Matrix4x4.CreateTranslation(s * .0325f, .0300f, -.0560f); c.Carve(new Clay().Egg(0, default, V(.0050f, .0150f, .0165f), .001f), .0050f, (_, _) => (Stuff.Fluff, 1, 1)); c.Carve(new Clay().Egg(0, V(s * .0028f, 0, 0), V(.0070f, .0105f, .0110f), .001f), .0036f, (_, _) => (Stuff.Black, 1, 1)); if (step == 0) c.Carve(new Clay().Egg(0, V(s * .0088f, .0042f, -.0030f), V(.0018f, .0027f, .0027f), .0005f), .0016f, (_, _) => (Stuff.Down, 1, 1));
                    c.Place = Matrix4x4.Identity; for (int k = 0; k < 3; k++) c.Stalk(Stuff.Down, V(s * .018f, .004f, -.104f), V(s * (.056f + .004f * k), .012f - .006f * k, -.096f + .006f * k), .0012f, .0004f, 3);
                }
                c.Carve(new Clay().Egg(0, V(0, .011f, -.1165f), V(.0068f, .0048f, .0040f), .001f), .0020f, (_, _) => (Stuff.Black, .4f, 1)); break;
            }
            case Front: { var clay = new Clay().Egg(0, default, V(.056f, .066f, .115f), .05f).Rod(0, V(0, .02f, -.06f), V(0, .045f, -.115f), .050f, .043f, 1, .04f).Rod(0, V(0, .005f, .04f), V(0, .01f, .13f), .056f, .062f, 1, .05f); c.Carve(clay, .018f, White); Coat(c, fur, clay, default, 100, .026f, 1); break; }
            case Rear: { var clay = new Clay().Egg(0, V(0, 0, .01f), V(.074f, .080f, .115f), .05f).Rod(0, V(0, 0, -.12f), V(0, 0, 0), .058f, .066f, 1, .05f); c.Carve(clay, .018f, White); Coat(c, fur, clay, V(0, 0, .01f), 110, .028f, 1); Scut(c, V(0, .040f, .122f)); break; }
            // Legs as they are stretched back from the joint (0, 0, 0): they swing round it.
            case Hinds: foreach (float s in (float[])[-1, 1]) c.Carve(new Clay().Egg(0, V(s * .052f, -.03f, .0f), V(.032f, .068f, .055f), .03f).Rod(0, V(s * .056f, -.08f, .02f), V(s * .052f, -.125f, .055f), .024f, .016f, 1, .02f).Rod(0, V(s * .052f, -.125f, .055f), V(s * .050f, -.180f, -.060f), .0155f, .0140f, 1.15f, .012f), leg, White); break;
            default: foreach (float s in (float[])[-1, 1]) c.Carve(new Clay().Rod(0, V(s * .036f, 0, 0), V(s * .034f, -.07f, .015f), .026f, .018f, 1, .02f).Rod(0, V(s * .034f, -.07f, .015f), V(s * .030f, -.165f, -.005f), .0145f, .0125f, 1, .012f), leg, White); break;
        }
        return c.Done();
    }
    /// <summary>The tail: dark above and white below, and that white is what one sees of it when it runs.</summary>
    private static void Scut(Craft c, Vector3 at) => c.Carve(new Clay().Egg(0, at, V(.027f, .034f, .029f), .01f), .012f, (_, n) => n.Y > .55f ? (Stuff.Feather, .2f, 1) : (Stuff.Fluff, 1, 1));
    /// <summary>A few broad locks that lie to the back, thicker over the hips. The outline does the rest.</summary>
    private static void Coat(Craft c, Stuff fur, Clay clay, Vector3 middle, int many, float tall, float low)
    {
        if (c.Least > 0) return; many /= 7; for (int i = 0; i < many; i++) { float y = 1 - 2 * (i + .5f) / many, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; var way = new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); if (way.Y < -.75f * low - .1f) continue; var p = middle + way * .4f; for (int k = 0; k < 24; k++) p -= way * clay.Distance(p) * .85f; c.Leaf(way.Y < -.4f ? Stuff.Fluff : fur, p - way * .003f, new Vector3(way.X * .40f + .3f * (Craft.Roll(i, 3) - .5f), way.Y * .40f - .1f + .3f * (Craft.Roll(i, 4) - .5f), 1), way, tall * .42f, tall * (1.3f + .8f * Craft.Roll(i, 1)), -.35f, .5f + .5f * Craft.Roll(i, 2)); }
    }
    private readonly List<Instance>[] _lists = [.. Enumerable.Range(0, Kinds).Select(_ => new List<Instance>())];
    public override void Draw(Canvas canvas)
    {
        var at = Vector3.Lerp(_was, _at, canvas.Blend); if (!canvas.Sees(at + V(0, .2f, 0), .6f, 110)) return; Pose(canvas.Scene, canvas.Eye, at, Vector3.Lerp(_aheadWas, _ahead, canvas.Blend), Now == Does.Run, float.Lerp(_wentWas, _went, canvas.Blend) / Stride, float.Lerp(_upWas, _up, canvas.Blend), MathF.Sin(canvas.Time * .7f + Home.Seed));
    }
    /// <param name="own">Tells hares apart that are drawn with one body.</param>
    internal void Pose(Scene scene, Vector3 eye, Vector3 at, Vector3 ahead, bool runs, float phase, float up, float look, Vector4? tint = null, int own = 0, float size = 1)
    {
        foreach (var l in _lists) l.Clear(); var body = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(-MathF.Atan2(ahead.X, -ahead.Z)) * Matrix4x4.CreateTranslation(at); void Put(int i, Matrix4x4 m) => _lists[i].Add(new(m, tint ?? Vector4.One));
        if (!runs)
        {
            // It rises on its forelegs, and the ears go up.
            bool sat = up > .5f; var rise = sat ? Matrix4x4.CreateTranslation(0, 0, -.08f) * Matrix4x4.CreateRotationX(.5f * (up - 1)) * Matrix4x4.CreateTranslation(0, 0, .08f) * body : Matrix4x4.CreateTranslation(0, 0, -.10f) * Matrix4x4.CreateRotationX(.45f * up) * Matrix4x4.CreateTranslation(0, .012f * up, .10f) * body; Put(sat ? Sat : Lies, rise);
            Put(up > .35f ? Raised : Laid, Matrix4x4.CreateRotationX(sat ? .5f * (1 - up) : -.42f * up) * Matrix4x4.CreateRotationY(look * .8f * up) * Matrix4x4.CreateTranslation(sat ? Nape : Neck + V(0, -.012f * (1 - up), 0)) * rise);
        }
        else
        {
            // One bound: stretched out in the air, then the hind feet land before the forefeet, and the back is a bow.
            float turn = phase * MathF.Tau, fold = .5f - .5f * MathF.Cos(turn), leap = MathF.Max(0, MathF.Cos(turn - .5f)); var whole = Matrix4x4.CreateRotationX(.22f * MathF.Sin(turn)) * Matrix4x4.CreateTranslation(0, .165f + .15f * leap, 0) * body;
            var front = Matrix4x4.CreateRotationX(-.40f * fold + .08f) * Matrix4x4.CreateTranslation(0, .025f * fold, -.120f + .045f * fold) * whole; var rear = Matrix4x4.CreateRotationX(.75f * fold - .10f) * Matrix4x4.CreateTranslation(0, .030f * fold, .120f - .045f * fold) * whole;
            Put(Front, front); Put(Rear, rear); Put(Laid, Matrix4x4.CreateRotationX(.30f * fold - .05f) * Matrix4x4.CreateTranslation(0, .050f, -.112f) * front); Put(Hinds, Matrix4x4.CreateRotationX(1.05f - 2.15f * fold) * Matrix4x4.CreateTranslation(0, -.01f, .035f) * rear); Put(Fores, Matrix4x4.CreateRotationX(-1.15f + 2.0f * fold) * Matrix4x4.CreateTranslation(0, -.03f, -.055f) * front);
        }
        float far = Vector3.Distance(eye, at); for (int i = 0; i < Kinds; i++) if (_lists[i].Count > 0) { var made = Of((Brown ? i + Kinds : i) + Kinds * (far > 28 ? 4 : far > 7 ? 2 : 0)); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); if (made.IsCompleted) scene.Batches.Add(new(made.Result, [.. _lists[i]]) { Id = (Brown ? "hare-brown" : "hare") + (i + Kinds * own), ShadowCascades = 1, Passes = far < 16 ? RenderPass.Both : RenderPass.Color }); }
    }
    public static void Shows()
    {
        Show.Add("hare", c => { var all = new[] { (V(-1.0f, 0, 0), false, 0f, 0f), (V(-.35f, 0, 0), false, 0, 1), (V(.4f, 0, 0), true, 0, 0), (V(1.1f, 0, 0), true, .25f, 0), (V(1.8f, 0, 0), true, .5f, 0), (V(2.5f, 0, 0), true, .75f, 0) }; foreach (var (at, runs, phase, up) in all) new Hares(new(Wild.Hares, default, V(1, 0, 0), 1, default, default)).Pose(c.Scene, c.Eye, at, V(-.85f, 0, -.5f), runs, phase, up, .3f); });
    }
}
