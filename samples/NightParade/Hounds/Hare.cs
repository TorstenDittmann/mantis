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

    private const int Lies = 0, Laid = 1, Raised = 2, Front = 3, Rear = 4, Hinds = 5, Fores = 6; private static readonly Task<Mesh>?[] Shapes = new Task<Mesh>?[42];
    public static void Ahead() { for (int i = 0; i < Shapes.Length; i++) Of(i); }
    private static Task<Mesh> Of(int i) { lock (Shapes) return Shapes[i] ??= Backstage.Run(() => Make(i % 7, i / 7 % 2 == 1 ? Stuff.Brown : Stuff.Fluff, i / 14), later: true); }
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3 Neck = V(0, .175f, -.150f), Hip = V(0, .15f, .13f), Breast = V(0, .13f, -.12f);
    private static Mesh Make(int i, Stuff fur, int step)
    {
        var c = step switch { 2 => new Craft { Detail = .2f, Broad = 1.3f, Least = .08f }, 1 => new Craft { Detail = .34f, Least = .02f }, _ => new Craft { Detail = .6f } }; (Stuff, float, float) White(Vector3 p, Vector3 n) => (step < 2 && n.Y < -.35f ? Stuff.Fluff : fur, .6f + .3f * n.Y, 1);
        switch (i)
        {
            case Lies: { var clay = new Clay().Egg(0, V(0, .100f, .060f), V(.082f, .092f, .135f), .05f).Egg(0, V(0, .092f, -.075f), V(.062f, .076f, .110f), .06f).Rod(0, V(0, .12f, -.10f), Neck, .056f, .042f, 1, .05f); foreach (float s in (float[])[-1, 1]) clay.Egg(0, V(s * .062f, .068f, .070f), V(.034f, .060f, .080f), .03f).Rod(0, V(s * .066f, .018f, .085f), V(s * .060f, .014f, -.045f), .017f, .013f, 1.2f, .01f).Rod(0, V(s * .034f, .045f, -.12f), V(s * .032f, .012f, -.170f), .018f, .013f, 1, .015f); clay.Egg(0, V(0, .100f, .195f), V(.026f, .030f, .028f), .01f); c.Carve(clay, .017f, White); Coat(c, fur, clay, V(0, .09f, .02f), 420, .030f, 1); break; }
            case Laid or Raised: { var clay = new Clay().Egg(0, V(0, .018f, -.040f), V(.033f, .037f, .050f), .02f).Rod(0, V(0, .014f, -.065f), V(0, .004f, -.102f), .026f, .019f, 1, .02f).Rod(0, V(0, 0, .02f), V(0, .01f, -.02f), .036f, .032f, 1, .02f); c.Carve(clay, .0085f, White); Coat(c, fur, clay, V(0, .012f, -.035f), 150, .014f, .4f);
                foreach (float s in (float[])[-1, 1])
                {
                    var root = V(s * .014f, .046f, -.020f); var way = i == Laid ? V(s * .16f, .20f, 1) : V(s * .22f, 1, .10f); var up = i == Laid ? Vector3.UnitY : V(s * .35f, .1f, 1); way = Vector3.Normalize(way); c.Leaf(fur, root, way, up, .0230f, .142f, -.8f, .8f); c.Leaf(Stuff.Feather, root + way * .104f, way, up, .0175f, .042f, -.8f, 0);
                    c.Place = Matrix4x4.CreateTranslation(s * .0290f, .0240f, -.0560f); c.Carve(new Clay().Egg(0, default, V(.0055f, .0075f, .0075f), .001f), .0036f, (_, _) => (Stuff.Black, 1, 1)); c.Place = Matrix4x4.Identity; for (int k = 0; k < 3; k++) c.Stalk(Stuff.Down, V(s * .012f, .004f, -.108f), V(s * (.050f + .004f * k), .012f - .006f * k, -.100f + .006f * k), .0012f, .0004f, 3);
                }
                c.Carve(new Clay().Egg(0, V(0, .008f, -.1205f), V(.0050f, .0038f, .0030f), .001f), .0016f, (_, _) => (Stuff.Black, .4f, 1)); break; }
            case Front: { var clay = new Clay().Egg(0, default, V(.056f, .066f, .115f), .05f).Rod(0, V(0, .02f, -.07f), V(0, .045f, -.13f), .048f, .038f, 1, .04f).Rod(0, V(0, .005f, .04f), V(0, .01f, .13f), .056f, .062f, 1, .05f); c.Carve(clay, .018f, White); Coat(c, fur, clay, default, 200, .026f, 1); break; }
            case Rear: { var clay = new Clay().Egg(0, V(0, 0, .01f), V(.074f, .080f, .115f), .05f).Rod(0, V(0, 0, -.12f), V(0, 0, 0), .058f, .066f, 1, .05f); c.Carve(clay, .018f, White); Coat(c, fur, clay, V(0, 0, .01f), 220, .028f, 1); c.Carve(new Clay().Egg(0, V(0, .035f, .125f), V(.024f, .032f, .026f), .01f), .013f, White); break; }
            // Legs as they are stretched back from the joint (0, 0, 0): they swing round it.
            case Hinds: foreach (float s in (float[])[-1, 1]) c.Carve(new Clay().Egg(0, V(s * .052f, -.03f, .0f), V(.032f, .068f, .055f), .03f).Rod(0, V(s * .056f, -.08f, .02f), V(s * .052f, -.125f, .055f), .024f, .016f, 1, .02f).Rod(0, V(s * .052f, -.125f, .055f), V(s * .050f, -.180f, -.060f), .0155f, .0140f, 1.15f, .012f), .012f, White); break;
            default: foreach (float s in (float[])[-1, 1]) c.Carve(new Clay().Rod(0, V(s * .036f, 0, 0), V(s * .034f, -.07f, .015f), .026f, .018f, 1, .02f).Rod(0, V(s * .034f, -.07f, .015f), V(s * .030f, -.165f, -.005f), .0145f, .0125f, 1, .012f), .012f, White); break;
        }
        return c.Done();
    }
    /// <summary>A few broad locks that lie to the back, thicker over the hips. The outline does the rest.</summary>
    private static void Coat(Craft c, Stuff fur, Clay clay, Vector3 middle, int many, float tall, float low)
    {
        many /= 7; for (int i = 0; i < many; i++) { float y = 1 - 2 * (i + .5f) / many, r = MathF.Sqrt(1 - y * y), a = i * 2.39996f; var way = new Vector3(MathF.Cos(a) * r, y, MathF.Sin(a) * r); if (way.Y < -.75f * low - .1f) continue; var p = middle + way * .4f; for (int k = 0; k < 24; k++) p -= way * clay.Distance(p) * .85f; c.Leaf(way.Y < -.4f ? Stuff.Fluff : fur, p - way * .003f, new Vector3(way.X * .40f + .3f * (Craft.Roll(i, 3) - .5f), way.Y * .40f - .1f + .3f * (Craft.Roll(i, 4) - .5f), 1), way, tall * .42f, tall * (1.3f + .8f * Craft.Roll(i, 1)), -.35f, .5f + .5f * Craft.Roll(i, 2)); }
    }
    private readonly List<Instance>[] _lists = [.. Enumerable.Range(0, 7).Select(_ => new List<Instance>())];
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
            var rise = Matrix4x4.CreateTranslation(0, 0, -.10f) * Matrix4x4.CreateRotationX(.45f * up) * Matrix4x4.CreateTranslation(0, .012f * up, .10f) * body; Put(Lies, rise); Put(up > .35f ? Raised : Laid, Matrix4x4.CreateRotationX(-.42f * up) * Matrix4x4.CreateRotationY(look * .8f * up) * Matrix4x4.CreateTranslation(Neck + V(0, -.012f * (1 - up), 0)) * rise);
        }
        else
        {
            // One bound: stretched out in the air, then the hind feet land before the forefeet, and the back is a bow.
            float turn = phase * MathF.Tau, fold = .5f - .5f * MathF.Cos(turn), leap = MathF.Max(0, MathF.Cos(turn - .5f)); var whole = Matrix4x4.CreateRotationX(.22f * MathF.Sin(turn)) * Matrix4x4.CreateTranslation(0, .165f + .15f * leap, 0) * body;
            var front = Matrix4x4.CreateRotationX(-.40f * fold + .08f) * Matrix4x4.CreateTranslation(0, .025f * fold, -.120f + .045f * fold) * whole; var rear = Matrix4x4.CreateRotationX(.75f * fold - .10f) * Matrix4x4.CreateTranslation(0, .030f * fold, .120f - .045f * fold) * whole;
            Put(Front, front); Put(Rear, rear); Put(Laid, Matrix4x4.CreateRotationX(.30f * fold - .05f) * Matrix4x4.CreateTranslation(0, .050f, -.135f) * front); Put(Hinds, Matrix4x4.CreateRotationX(1.05f - 2.15f * fold) * Matrix4x4.CreateTranslation(0, -.01f, .035f) * rear); Put(Fores, Matrix4x4.CreateRotationX(-1.15f + 2.0f * fold) * Matrix4x4.CreateTranslation(0, -.03f, -.055f) * front);
        }
        float far = Vector3.Distance(eye, at); for (int i = 0; i < 7; i++) if (_lists[i].Count > 0) { var made = Of((Brown ? i + 7 : i) + (far > 28 ? 28 : far > 7 ? 14 : 0)); if (Show.Stage != null || made.IsFaulted) made.GetAwaiter().GetResult(); if (made.IsCompleted) scene.Batches.Add(new(made.Result, [.. _lists[i]]) { Id = (Brown ? "hare-brown" : "hare") + (i + 7 * own), ShadowCascades = 1, Passes = far < 16 ? RenderPass.Both : RenderPass.Color }); }
    }
    public static void Shows()
    {
        Show.Add("hare", c => { var all = new[] { (V(-1.0f, 0, 0), false, 0f, 0f), (V(-.35f, 0, 0), false, 0, 1), (V(.4f, 0, 0), true, 0, 0), (V(1.1f, 0, 0), true, .25f, 0), (V(1.8f, 0, 0), true, .5f, 0), (V(2.5f, 0, 0), true, .75f, 0) }; foreach (var (at, runs, phase, up) in all) new Hares(new(Wild.Hares, default, V(1, 0, 0), 1, default, default)).Pose(c.Scene, c.Eye, at, V(-.85f, 0, -.5f), runs, phase, up, .3f); });
    }
}
