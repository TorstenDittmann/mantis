using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A fox in a snare, seventy metres off the road to the coast. Each fright draws the noose tighter, so whoever hurries to help does harm. One comes low and slowly, and stops when it pulls. With a hand over its eyes it holds still, and the
/// knot can be opened. The cord can be cut as well, that is quicker, and then it runs with the noose on its leg. Somebody lives from this snare, too.
/// Facts: "astray.snare" is freed, cut or torn, "snare" down when it was taken away, and "snare.paid" when money hangs there for it.
/// </summary>
internal sealed class Snare
{
    private static readonly ConditionalWeakTable<ProjectGame, Snare> Games = [];
    public static Snare Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Lies, Pulls, Held, Free, Goes, Gone }
    public Does Now { get; private set; } private const float Cord = 1.15f, Works = 210;
    /// <summary>How afraid it is and how deep the noose sits, both from 0 to 1.</summary>
    public float Fear { get; private set; } = .25f; public float Tight { get; private set; } = .40f;
    public Vector3 Feet, Ahead; private FoxAct _act = FoxAct.Stands; private int _acts, _since, _pulls, _steps, _bites; private float _work, _arc, _went; private bool _begun, _laid, _covered; private Vector3 _to; private Vector3? _look;
    /// <summary>Opening the knot or cutting the cord: how far it is, or 0.</summary>
    public float Work => _work / Works; public bool Covered => _covered;
    private readonly FoxMotion _body = new(9); private FoxSight? _sight;

    internal bool Held => Now == Does.Held && _work > 0; public static Vector3 Peg => Ground.On(Astray.Snare.To); private static Vector3 In => Astray.On(Astray.Snare, Astray.Snare.Length - 3);
    private void Do(FoxAct act) { if (_act != act) (_act, _acts) = (act, 0); }
    private void To(Does now) => (Now, _since) = (now, 0);
    private void End(ProjectGame w, string how) { w.Facts["astray.snare"] = how; _covered = false; _work = 0; }

    /// <summary>The knot, on its left hind leg.</summary>
    private Vector3 Knot => Feet + Scale(Ahead, -.17f) - Scale(Right(Ahead), .05f) + new Vector3(0, .10f, 0);

    private void Begin(ProjectGame w)
    {
        _begun = true; (Feet, Ahead) = (Ground.On(Peg + Scale(Right(In), .95f)), Scale(In, -1)); if (Astray.Done(w, "snare")) { To(Does.Gone); return; }
    }
    private static void Round(Prints prints)
    {
        // It has gone round and round, and the leaves lie on a heap at the end of the cord.
        for (int i = 0; i < 26; i++) { var (s, c) = SinCos(6.2831853 * i / 26 + .3 * SeededNoise(i)); var ring = new Vector3((float)s, 0, (float)c); prints.Leave(Prints.Before, Mark.Paw, Peg + Scale(ring, .82f + .4f * SeededNoise(i + 40)), Right(ring), i % 2 == 0, .75f).Lasts = true; }
    }
    private static float SeededNoise(int k) => Mantis.Core.SeededNoise.At(k, 7, 0, 9411);
    /// <summary>One line of single prints from the road on. After the last bend it goes no farther, and a grown man's sandals have been here and gone.</summary>
    private static void Trail(ProjectGame w)
    {
        var l = Astray.Snare; var prints = Prints.Of(w); int k = 0; if (!Astray.Done(w, "snare")) Round(prints); for (float s = 1; s < l.Length - 1.2f; s += FoxMotion.Stride, k++) { var on = Astray.On(l, s); prints.Leave(Prints.Before, Mark.Paw, Astray.Point(l, s) + Scale(Right(on), .9f), on, k % 2 == 0, .62f).Lasts = true; }
        for (float s = l.Length - 1.4f; s > l.Length - 22; s -= .66f, k++) { var on = Scale(Astray.On(l, s), -1); prints.Leave(Prints.Before, Mark.Sandal, Astray.Point(l, s) + Scale(Right(on), 1.5f + (k % 2 == 0 ? -.09f : .09f)), on, k % 2 == 0, .30f).Lasts = true; }
    }

    /// <summary>He knows how a hunter kneels down before something that is afraid. He lies down behind you, so far off that the fox can forget him.</summary>
    private void Dog(ProjectGame w, Blade.Hunter h, float far)
    {
        var d = w.Dog; bool wants = Now is Does.Lies or Does.Held or Does.Pulls && h.Crouched && far < 5; if (wants && !_away && d.Mood is Dogs.Heel or Dogs.Sit && d.Goes == null) { _away = true; d.Lies = true; d.Visit(Ground.On(Feet + Scale(Unit(Flat(h.Feet - Feet)), 5.4f)), Feet); }
        if (_away && (Now is not (Does.Lies or Does.Held or Does.Pulls) || far > 6.5f)) { _away = false; d.Lies = false; d.Leave(); }
    }
    private bool _away;

    public static void Tick(ProjectGame w) { if (w.Chapter == Chapter.Free) Of(w).Goes(w); }
    private void Goes(ProjectGame w)
    {
        var h = w.Hunter; if (!_begun) Begin(w); float off = Far(h.Feet, Peg); if (off > 240) _laid = false; else if (!_laid && off < 200) { _laid = true; Trail(w); } if (off > 130 && Now != Does.Goes) return; _since++; _acts++; _look = null; if (Now == Does.Gone) return; float far = Far(h.Feet, Feet), pace = Far(h.Feet, h.FeetBefore) * 60; var before = Feet; float slope = 0;
        if (Now is Does.Lies or Does.Held)
        {
            // It hears steps, sees who stands high above it, and knows what a blade is.
            float near = Math.Clamp((10 - far) / 7, 0, 1), was = Fear; Fear += h.Noise * near * .020f + (!h.Crouched && far < 3.6f ? .007f : 0) + (h.Crouched && pace > .3f && far < 4.5f ? .0046f : 0) + (Far(w.Dog.Feet, Feet) < 2.6f ? .006f : 0) - (pace < .1f ? .0042f : .0014f) * (_covered ? 1.5f : 1);
            if (far < 9 && (h.Act == Blade.Act.Cut && h.Ticks == 1)) Fear += .8f; Fear = MathF.Max(Fear, .02f); if (was < .55f && Fear >= .55f) w.Cue("growl", Feet, .30f); if (Fear > 1) { Pull(w); }
        }
        Dog(w, h, far);
        switch (Now)
        {
            case Does.Lies:
                _look = far < 14 ? h.Eyes : null; Turns(far < 14 ? Scale(Right(Unit(Flat(h.Feet - Feet))), Dot(Right(Unit(Flat(h.Feet - Feet))), Ahead) < 0 ? -1 : 1) + Scale(Unit(Flat(Feet - h.Feet)), .25f) : Feet - Peg, .03f); Do(Fear > .42f || _since < 50 ? FoxAct.Stands : FoxAct.Sits); if (_since % 500 == 300 && far is > 9 and < 60) w.Cue("whine", Feet, .5f); break;
            case Does.Pulls:
                // Away from you, as far as the cord lets it, and then round.
                float t = _since / 60f; _arc += .055f * (_pulls % 2 == 0 ? 1 : -1); var way = Turn(Unit(Flat(Peg - h.Feet)), Right(Unit(Flat(Peg - h.Feet))), 0); var (sa, ca) = SinCos(_arc); var aim = Peg + Scale(new Vector3(way.X * ca - way.Z * sa, 0, way.X * sa + way.Z * ca), Cord * (.86f + .14f * MathF.Abs(SinCos(t * 14).Sin)));
                var step = Flat(aim - Feet); float most = .075f; Feet = Ground.On(Feet + (Length(step) > most ? Scale(Unit(step), most) : step)); if (Length(step) > .01f) Turns(step, .3f); Do(FoxAct.Goes); if (_since % 13 == 4) w.Cue(_since % 26 == 4 ? "leaves" : "rope", Feet, .55f);
                if (_since > 100) { Fear = .62f; To(Does.Lies); if (Tight >= 1) { Tears(w); } } break;
            case Does.Held:
                Do(FoxAct.Sits); if (far > 2.4f || !h.Crouched && _since > 30) { _covered = false; _work = 0; Fear = MathF.Max(Fear, .7f); To(Does.Lies); break; }
                if (_work > 0) Knots(w, pace); break;
            case Does.Free:
                // It does not understand yet that nothing holds it.
                _look = h.Eyes; if (_since < 95) { Do(FoxAct.Sits); break; } if (_since < 150) { Do(FoxAct.Stands); break; } To(Does.Goes); _to = default; break;
            case Does.Goes: Leaves(w, far); break;
        }
        _went += Far(before, Feet); if (_act == FoxAct.Goes && Now == Does.Goes && _went > FoxMotion.Stride) { _went = 0; bool torn = w.Fact("astray.snare") == "torn"; Prints.Of(w).Leave(this, torn && _steps % 2 == 0 ? Mark.Drops : Mark.Paw, Feet, Ahead, _steps++ % 2 == 0, .5f); }
        slope = MathF.Atan(Ground.Height(Feet.X + Ahead.X * .35f, Feet.Z + Ahead.Z * .35f) / .7f - Ground.Height(Feet.X - Ahead.X * .35f, Feet.Z - Ahead.Z * .35f) / .7f);
        float dark = Math.Clamp((w.Hour < 12 ? 6.6f - w.Hour : w.Hour - 17.4f) / 1.6f, 0, 1); _body.Tick(Feet, MathF.Atan2(Ahead.X, -Ahead.Z), _act, _acts, _covered ? null : _look, dark, slope);
    }
    private void Turns(Vector3 to, float share) { to = Flat(to); if (Length(to) < .02f) return; to = Unit(to); if (Dot(to, Ahead) < -.9f) to = Right(Ahead); Ahead = Unit(Mix(Ahead, to, share)); }

    private void Pull(ProjectGame w) { _covered = false; _work = 0; _pulls++; Tight = MathF.Min(1, Tight + .155f); Fear = 1; To(Does.Pulls); w.Cue("yelp", Feet, .7f); if (_pulls == 1) w.Tell("It pulls, and the noose gets smaller.", 190); }
    private void Tears(ProjectGame w) { End(w, "torn"); w.Cue("yelp", Feet, 1); w.Cue("flesh", Feet, .5f); w.Tell("It is free. Two of its toes are not.", 260); _to = default; To(Does.Goes); }

    /// <summary>Two hands at a knot that is wet and pulled tight. Whoever moves meanwhile has to begin again, and without a hand over its eyes it bites.</summary>
    private void Knots(ProjectGame w, float pace)
    {
        if (pace > .35f) { _work = MathF.Max(1, _work - 5); Fear += .008f; } else _work++;
        if ((int)_work % 46 == 20 && pace <= .35f) w.Cue("rope", Knot, .35f);
        if (!_covered) { Fear += .005f; if (_work > 34) { _bites++; w.Hunter.Struck(5, Feet, false, "fox"); w.Cue("growl", Feet, .8f); Pull(w); return; } }
        if (_work < Works) return; End(w, "freed"); w.Cue("cloth", Knot, .5f); Tight = .1f; To(Does.Free);
    }
    private void Cuts(ProjectGame w)
    {
        w.Cue("rope", Knot, .9f); w.Cue("blade", Knot, .3f); End(w, "cut"); w.Tell("It runs, and takes the noose along.", 220); _to = default; To(Does.Goes);
    }

    /// <summary>Some steps, and one long look. Then it goes the way on which it came, and at the last bend it is gone.</summary>
    private void Leaves(ProjectGame w, float far)
    {
        bool freed = w.Fact("astray.snare") == "freed"; var l = Astray.Snare; if (_to == default) _to = Ground.On(Peg + Scale(In, 9) + Scale(Right(In), 5)); float left = Far(Feet, _to);
        if (freed && left < .4f && _since < 560) { Do(_since < 400 && far > 3.5f ? FoxAct.Sits : FoxAct.Stands); _look = w.Hunter.Eyes; Turns(w.Hunter.Feet - Feet, .1f); if (far < 3.5f) _since = 560; return; }
        if (left < .5f) _to = Ground.On(_to + Scale(In, 12) + Scale(Right(In), 3 * SinCos(_steps).Sin)); float pace = freed ? _since < 560 ? 1.5f : 2.6f : 4.6f; Turns(_to - Feet, .12f);
        // Three good legs: every second step is shorter.
        float limp = freed ? .9f + .1f * SinCos(_since * .21).Sin : .72f + .28f * SinCos(_since * .30).Sin; Do(FoxAct.Goes); Feet = Ground.On(Ground.Walk(Feet, Scale(Ahead, pace * limp / 60), .18f)); if (_since % 30 == 9) w.Cue("leaves", Feet, .25f); if (Far(Feet, Peg) > 44 && far > 24 || _since > 2600) To(Does.Gone);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n._begun) yield break; var h = w.Hunter; float far = Far(h.Feet, n.Feet);
        if (n.Now is Does.Lies or Does.Held && far < 2.1f && n._work <= 0)
        {
            if (!n._covered) yield return new("snare.cover", n.Feet + Scale(n.Ahead, .30f) + new Vector3(0, .36f, 0), "Lay your sleeve over its eyes", g => { if (!g.Hunter.Crouched || n.Fear > .5f) { n.Pull(g); return; } n._covered = true; n.To(Does.Held); g.Cue("cloth", n.Feet, .5f); }) { Reach = 2.7f };
            yield return new("snare.open", n.Knot, "Open the knot", g => { if (!g.Hunter.Crouched) { n.Pull(g); return; } n._work = 1; n.To(Does.Held); g.Cue("rope", n.Knot, .4f); }) { Reach = 2.7f };
            yield return new("snare.cut", Mix(n.Knot, Peg, .6f) + new Vector3(0, .04f, 0), "Cut the cord", n.Cuts) { Reach = 2.7f };
        }
        if (!Astray.Done(w, "snare") || n.Now is Does.Free) yield break; var peg = Peg + new Vector3(0, .30f, 0);
        if (w.Fact("snare") == "") yield return new("snare.down", peg, "Take the snare away", g => { g.Facts["snare"] = "down"; g.Cue("rope", peg, .7f); g.Cue("twig", peg, .6f); g.Tell("Horsehair and hemp, twisted by a hand that does this every evening.", 270); }) { Reach = 2.6f };
        else if (w.Fact("snare.paid") == "" && Town.Mon(w) >= 4) yield return new("snare.pay", peg, "Tie four mon to the peg", g => { g.Facts["snare.paid"] = "1"; Town.Pay(g, -4); g.Tell("That is what a rabbit costs. It was a fox.", 200); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 4101 + row);
    private static readonly Look Dry = new("washi", new Wear(.3f, 0) { Uneven = .4f, Both = true, Tint = new(.20f, .085f, .030f, .2f) });
    private static readonly House Set_ = new("snare", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // A peg as thick as a wrist, hewn with three blows. A young tree that was bent down for it and has sprung up again, and its cord hangs torn.
        m.Log(Looks.Damp, new(0, -.25f, 0), new(.03f, .27f, .02f), .026f, .022f, new(.004f, 0, 0), new(.75f, .62f, .46f), .06f, 10); fine.Lash(Looks.Hemp, new(.02f, .13f, .012f), Vector3.UnitY, .026f, .0042f, 4);
        Vector3 root = new(-.42f, -.1f, -1.15f), top = new(-.12f, 1.75f, -.42f); m.Tube(Looks.Damp, Bent(root, top), t => .020f * (1 - .75f * t), new(.62f, .52f, .40f), 8, null, 3, true); fine.Cord(Looks.Hemp, .0030f, top, top + new Vector3(.05f, -.20f, .02f), top + new Vector3(.02f, -.46f, .05f));
        for (int i = 0; i < 9; i++) { float t = .45f + .06f * i; var at = Along(root, top, t); float a = i * 2.4f; var tip = at + new Vector3(MathF.Cos(a) * .24f, .10f + .08f * Dice(i, 1), MathF.Sin(a) * .24f); fine.Tube(Looks.Damp, [at, Vector3.Lerp(at, tip, .5f) + new Vector3(0, .02f, 0), tip], q => .0045f * (1 - .7f * q), new(.6f, .5f, .4f), 5); for (int j = 0; j < 4; j++) Leaf(fine, Vector3.Lerp(at, tip, .4f + .2f * j) + new Vector3(0, -.015f, 0), a + j * 1.9f, .055f, -.6f, i * 4 + j); }
        // What it has dragged together: a wall of leaves along the end of the cord, and bare earth within.
        for (int i = 0; i < 420; i += m.Coarse ? 4 : 1)
        {
            float a = MathF.Tau * Dice(i, 2), high = Dice(i, 3), r = 1.42f + .42f * (Dice(i, 4) + Dice(i, 5) - 1) * (1.3f - high) + .12f * MathF.Sin(a * 3), heap = .13f * MathF.Exp(-MathF.Pow((r - 1.42f) / .17f, 2)) * (.6f + .4f * MathF.Sin(a * 5 + 1)); var p = new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); p.Y = Ground.Height(Peg.X + p.X, Peg.Z + p.Z) - Peg.Y + heap * high + .008f; Leaf(fine, p, Dice(i, 6) * 6.3f, .056f + .044f * Dice(i, 7), .9f * (Dice(i, 8) - .5f), i);
        }
    }, 1.9f) { Casts = 0b0011, Plain = 14 };
    private static Vector3[] Bent(Vector3 a, Vector3 b) => [.. Enumerable.Range(0, 9).Select(i => Along(a, b, i / 8f))];
    private static Vector3 Along(Vector3 a, Vector3 b, float t) => new(Mix(a.X, b.X, t * t), Mix(a.Y, b.Y, MathF.Sin(t * MathF.PI / 2)), Mix(a.Z, b.Z, t * t));
    /// <summary>A maple leaf that has fallen some days ago, and is no longer flat.</summary>
    private static void Leaf(Maker m, Vector3 at, float turn, float size, float lean, int seed)
    {
        var place = Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); float own = Dice(seed, 9); var tint = Vector3.Lerp(new(1.5f, .55f, .30f), new(.75f, .75f, .55f), own * own);
        m.Sheet(Dry, (u, v) => { float a = (u - .5f) * 5.2f, lobe = .42f + .58f * MathF.Pow(MathF.Abs(MathF.Cos(a * 1.5f)), 1.6f) * (1 - .12f * MathF.Abs(a)); float r = v * size * lobe; return Vector3.Transform(new Vector3(MathF.Sin(a) * r, .30f * r * r / size + .1f * r * MathF.Sin(a * 3 + own * 9), -MathF.Cos(a) * r), place); }, 10, 1, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, v) => new(tint * (.7f + .3f * v), 1));
    }
    private static readonly House Piece = new("snare-cord", (m, _, _) => m.Tube(Looks.Hemp, [default, new(0, 0, -.12f)], _ => .0045f, null, 6), .2f) { Throws = false }, Torn = new("snare-mark", (m, fine, _) =>
    {
        // At the edge of the road: two broken stalks, and some red hair on a thorn.
        for (int i = 0; i < 5; i++) { float a = i * 1.3f; Vector3 foot = new(.10f * MathF.Cos(a), -.05f, .10f * MathF.Sin(a)), knee = foot + new Vector3(.03f * MathF.Cos(a), .42f + .08f * i, .03f * MathF.Sin(a)), tip = i is 1 or 3 ? knee + new Vector3(.20f, -.24f, -.06f * i) : knee + new Vector3(.07f * MathF.Cos(a), .34f, .07f * MathF.Sin(a)); m.Tube(Looks.Damp, [foot, knee], _ => .0055f, new(.55f, .44f, .32f), 6); m.Tube(Looks.Damp, [knee, Vector3.Lerp(knee, tip, .5f) + new Vector3(0, .015f, 0), tip], t => .005f * (1 - .6f * t), new(.55f, .44f, .32f), 6); for (int j = 0; j < 5; j++) Leaf(fine, Vector3.Lerp(knee, tip, .2f + .18f * j), a + j * 2, .05f, -.5f, 700 + i * 9 + j); }
        for (int i = 0; i < 46; i++) { var at = new Vector3(.02f, .33f + .02f * Dice(i, 11), .04f); var out_ = Vector3.Normalize(new Vector3(Dice(i, 12) - .5f, -.35f - .4f * Dice(i, 13), Dice(i, 14) - .2f)); fine.Tube(Looks.Hemp, [at, at + out_ * .02f, at + out_ * .045f + new Vector3(0, -.008f, 0)], t => .0006f * (1.1f - t), new(2.0f, .62f, .22f), 3); }
    }, .7f) { Casts = 0b0001 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Set_.Ahead()) { } }; yield return () => { while (Piece.Ahead()) { } while (Torn.Ahead()) { } }; yield return () => FoxSight.Ready(FoxCoat.Red); }
    
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); var l = Astray.Snare; if (canvas.Sees(l.Way[2], 1, 45)) Torn.Draw(canvas, Matrix4x4.CreateTranslation(Ground.On(l.Way[2] + Scale(Right(Astray.On(l, 2)), 1.3f))));
        if (!canvas.Sees(Peg + new Vector3(0, .8f, 0), 2.2f, 90)) { if (n._begun && n.Now == Does.Goes) Fox(); return; }
        if (w.Fact("snare") == "") Set_.Draw(canvas, Matrix4x4.CreateTranslation(Peg)); if (!n._begun || n.Now == Does.Gone) return; Fox();
        void Fox() { if (canvas.Sees(n.Feet, 1.2f, 80)) (n._sight ??= new(n._body, FoxCoat.Red)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); if (Wary.Dark(w.Hour)) n._sight?.Shine(canvas); }
        if (n.Now is Does.Lies or Does.Pulls or Does.Held && Vector3.Distance(canvas.Eye, Peg) < 25)
        {
            // From the peg over the ground to its leg, and three times round it.
            Vector3 a = Peg + new Vector3(.02f, .13f, .012f), b = Hock(n, canvas.Blend); float slack = MathF.Max(0, Cord - Vector3.Distance(a, b)); Vector3 P(float t) { var p = Vector3.Lerp(a, b, t) + new Vector3(0, -.4f * slack * 4 * t * (1 - t), 0) + Right(Unit(Flat(b - a))) * (slack * .35f * MathF.Sin(t * 5.5f)); p.Y = MathF.Max(p.Y, Ground.Height(p.X, p.Z) + .006f); return p; }
            var was = P(0); for (int i = 1; i <= 14; i++) { var p = P(i / 14f); Line(was, p); was = p; }
            float r = .030f - .012f * n.Tight; for (int q = 0; q < 2; q++) for (int i = 0; i < 6; i++) { Vector3 C(int k) { var (s, c) = MathF.SinCos(MathF.Tau * k / 6); return b + new Vector3(c * r, .006f * q - .003f, s * r); } Line(C(i), C(i + 1)); }
            void Line(Vector3 from, Vector3 to) { var d = to - from; float len = d.Length(); if (len < 1e-4f) return; var f = -d / len; var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(f.Y) > .9f ? Vector3.UnitX : Vector3.UnitY, f)); var up = Vector3.Cross(f, side); float s = len / .12f; Piece.Draw(canvas, new Matrix4x4(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, f.X * s, f.Y * s, f.Z * s, 0, from.X, from.Y, from.Z, 1), RenderPass.Color, true); }
        }
    }
    /// <summary>The hock of its left hind leg, as it is drawn.</summary>
    private static Vector3 Hock(Snare n, float blend)
    {
        var all = n._body.Bones; int bone = FoxBody.Leg + 2; var m = Matrix4x4.Identity; for (int b = bone; b >= 0; b = all[b].Parent) { var q = Mantis.Rendering.Bone.Lerp(n._body.Before[b], all[b], blend); m *= Matrix4x4.CreateScale(q.Scale) * Matrix4x4.CreateFromQuaternion(q.Rotation) * Matrix4x4.CreateTranslation(q.Translation); }
        return Vector3.Transform(default, m * n._body.Set_(blend));
    }
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) { var at = Astray.Stage(w, Astray.Snare, words); if (words.Contains("freed")) { w.Facts["astray.snare"] = "freed"; } return at; }
}
