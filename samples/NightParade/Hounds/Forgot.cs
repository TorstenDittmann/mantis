using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The umbrella that nobody forgot. It stands a hundred metres off the road among the trees, and whoever looks at it sees an umbrella. Whoever looks away hears one wooden sandal, and it stands nearer. It wants to stand behind you.
/// So one turns one's back on it and reads what one has: the sandal, its shadow beside one's own, the rain that stops, and the eyes of the dog, who sits in front of you and looks past you. Reach too early and there is only air, too late and it licks
/// your neck. The first good reach brings a sandal and nothing else. After that it hops barefoot, and one no longer hears it.
/// Facts: "forgot.geta" its sandal is in your hand, "astray.forgot" is "you" or "dog", over whom it holds itself, "forgot.left" how many metres it still comes along, "gone" after that.
/// </summary>
internal sealed class Forgot
{
    private static readonly ConditionalWeakTable<ProjectGame, Forgot> Games = [];
    public static Forgot Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private const float Wide = 1.0f, Follows = 45; private const int Road = 450;
    public static Vector3 Middle => Ground.On(Astray.Forgot.To);

    internal enum Does { Stands, Plays, Flees, Caught, Dog, Goes }
    public Does Now { get; private set; }
    /// <summary>Where it stands, and whether you see it. As long as you do it is an umbrella.</summary>
    public Vector3 At => _at; public bool Seen { get; private set; } public bool Hops => _hop > 0;
    /// <summary>How long it has stood behind you, in ticks.</summary>
    public int Behind { get; private set; }
    private Vector3 _at, _was, _from, _to, _ahead = new(0, 0, 1), _dog; private float _lift, _liftWas, _over, _overWas, _gone; private int _hop, _of, _rest, _unseen, _flees, _hops; private bool _laid, _follows, _trots;
    private readonly List<(Vector3 At, float Turn)> _marks = [];

    private static bool Barefoot(ProjectGame w) => w.Fact("forgot.geta") != "" && w.Fact("astray.forgot") == "";
    private static bool With(ProjectGame w, string whom) => w.Fact("astray.forgot") == whom && w.Fact("forgot.left") is not ("" or "gone");
    /// <summary>It is over your head and goes where you go.</summary>
    public static bool Over(ProjectGame w) => With(w, "you");
    /// <summary>It stands over the dog at this moment.</summary>
    public static bool Holds(ProjectGame w) => With(w, "dog") && !Rests(w) && Games.TryGetValue(w, out var n) && Far(n._at, w.Dog.Feet) < .8f;
    /// <summary>How far it covers you while it stands behind you.</summary>
    public static float Covers(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Now == Does.Plays ? n._over : 0;

    private static bool Sees(Blade.Hunter h, Vector3 at) { var to = at + new Vector3(0, .55f, 0) - h.Eyes; return Dot(Unit(to), h.Sight) > .44f || Length(to) < 1.7f && Dot(Unit(Flat(to)), h.Ahead) > .35f; }
    private void Puts(Vector3 at) { _at = _was = Ground.On(at); _hop = 0; _lift = _liftWas = 0; }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; if (w.Fact("astray.forgot") != "") { if (w.Fact("forgot.left") is not ("" or "gone") || Games.TryGetValue(w, out var goes) && goes.Now == Does.Goes) Of(w).Comes(w); return; }
        float far = Far(w.Hunter.Feet, Middle); if (far > 170) { if (Games.TryGetValue(w, out var old) && old._laid) { old.Lets(w); Games.Remove(w); } return; } var n = Of(w); if (!n._laid) { n._laid = true; n.Puts(Middle); }
        n.Plays_(w, far);
    }
    private void Lets(ProjectGame w) { if (_follows) { _follows = false; w.Dog.Treads = null; } }

    private void Plays_(ProjectGame w, float far)
    {
        var h = w.Hunter; _was = _at; _liftWas = _lift; _overWas = _over; Seen = Sees(h, _at); _unseen = Seen ? 0 : _unseen + 1;
        if (Now == Does.Stands) { if (Seen && far < 8 && !Tale.Quiet.Here(w)) Now = Does.Plays; return; }
        if (w.Rival != null || far > Follows && Now != Does.Caught) { Lets(w); (Behind, _over) = (0, 0); if (_unseen > 60 && far > Follows) { Puts(Middle); Now = Does.Stands; } else if (_hop > 0) Puts(_at); return; }
        Watches(w);
        if (Now == Does.Caught) { _ahead = Unit(Flat(h.Feet - _at)); if (_hop > 0) Hop(w); else if (Far(_at, h.Feet) > 1.9f && ++_rest > 12) To(w, h.Feet + Scale(Unit(Flat(_at - h.Feet)), 1.45f), 1.5f, 24); return; }
        // Looked at in the middle of a jump it comes down at once, and has always stood there.
        if (Seen) { if (_hop > 0) { Puts(_at); w.Cue("paper", _at, .35f); } (Behind, _over, _rest) = (0, MathF.Max(0, _over - .1f), 0); if (Now == Does.Flees) Now = Does.Plays; return; }
        if (_hop > 0) { Hop(w); return; }
        var back = Scale(h.Ahead, -1); var off = Flat(_at - h.Feet); float r = Length(off), a = MathF.IEEERemainder(MathF.Atan2(off.X, off.Z) - MathF.Atan2(back.X, back.Z), MathF.Tau);
        if (Now == Does.Flees)
        {
            if (_flees-- <= 0) { Now = Does.Plays; _rest = -70; return; } var on = r < .2f ? back : Unit(off); To(w, _at + Scale(on, 1.9f) + Scale(Right(on), .8f * (Dice(_hops, 1) - .5f)), 1.9f, 17); return;
        }
        if (r < Wide + .28f && MathF.Abs(a) < .55f)
        {
            Behind++; _over = Math.Clamp(_over + 1 / 26f, 0, 1); if (Behind == 8) w.Cue("cloth", _at + new Vector3(0, 1.3f, 0), .22f); if (Behind > (Barefoot(w) ? 105 : 160)) Licks(w); return;
        }
        (Behind, _over) = (0, MathF.Max(0, _over - .1f)); float pace = Far(h.Feet, h.FeetBefore) * 60; if (_unseen < 40 || ++_rest < (pace > .5f ? 3 : Barefoot(w) ? 12 : 17)) return;
        // Round you, never through where you look: each jump brings it nearer, and farther round to your back.
        float reach = pace > 2.4f ? 2.1f : pace > .5f ? 1.5f : 1.05f, near = MathF.Max(Wide, r - reach * .8f), turn = Math.Clamp(a, -reach * .7f / near, reach * .7f / near), to = MathF.Atan2(back.X, back.Z) + a - turn; var (s, c) = SinCos(to); To(w, h.Feet + Scale(new Vector3(s, 0, c), near), reach * 1.2f, pace > 2.4f ? 19 : 25);
    }

    /// <summary>One jump. A trunk on the way is gone round, or jumped over if there is no way round it.</summary>
    private void To(ProjectGame w, Vector3 to, float most, int ticks)
    {
        var step = Flat(to - _at); float far = Length(step); if (far < .04f) return; if (far > most) step = Scale(step, most / far); var there = Ground.On(Ground.Walk(_at, step, .2f)); if (Far(there, _at) < MathF.Min(far, most) * .4f) there = Ground.On(_at + step);
        (_from, _to, _hop, _of, _rest) = (_at, there, 1, ticks, 0); _ahead = Unit(step); _hops++; if (Barefoot(w)) w.Cue("paper", _at, .10f);
    }
    private void Hop(ProjectGame w)
    {
        float u = Math.Clamp(++_hop / (float)_of, 0, 1), air = Math.Clamp((u - .2f) / .8f, 0, 1); _at = Mix(_from, _to, air); _lift = 4 * air * (1 - air) * (.16f + .16f * Far(_from, _to)); if (u < 1) return; _hop = 0; _lift = 0; _at = _to; float near = Far(_at, w.Hunter.Feet);
        if (Barefoot(w)) w.Cue("patter-earth", _at, near < 2 ? .10f : .06f); else { w.Cue("geta", _at, near < 3 ? .75f : .55f); _marks.Add((_at, MathF.Atan2(_ahead.X, _ahead.Z))); if (_marks.Count > 90) _marks.RemoveAt(0); }
    }
    private void Flees(int hops) { (Now, _flees, Behind, _rest) = (Does.Flees, hops, 0, 0); }
    private void Licks(ProjectGame w) { var h = w.Hunter; w.Cue("lick", h.Eyes - Scale(h.Ahead, .2f), 1); w.Cue("cloth", _at, .6f); h.Shake = MathF.Max(h.Shake, .45f); w.Once("Something long and warm goes over your neck.", 200); w.Cue("bark", w.Dog.Feet, .6f); Flees(3); }

    /// <summary>A hand goes back without the eyes.</summary>
    private void Reach(ProjectGame w)
    {
        var h = w.Hunter; w.Cue("cloth", h.Eyes, .3f); if (Behind < 6) { h.Shake = MathF.Max(h.Shake, .08f); w.Once("Air.", 90); if (!Seen && Far(_at, h.Feet) < 4) { w.Cue("paper", _at, .6f); if (_hop > 0) Puts(_at); Flees(3); } return; }
        h.Shake = MathF.Max(h.Shake, .22f); w.Cue("wood", _at, .7f); w.Cue("paper", _at, .8f); _over = 0;
        if (!Barefoot(w)) { w.Facts["forgot.geta"] = "1"; w.Tell("A wooden sandal. The rest of it got away.", 230); Flees(4); return; }
        Now = Does.Caught; Behind = 0; Puts(h.Feet + Scale(h.Ahead, 1.45f)); _ahead = Scale(h.Ahead, -1); w.Cue("cloth", _at, .8f); w.Cue("bark", w.Dog.Feet, .8f);
    }

    /// <summary>The dog sits where you look, and looks past you. He is no good at keeping a secret.</summary>
    private void Watches(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter; if (!_follows) { if (d.Mood != Dogs.Heel || Far(d.Feet, h.Feet) > 14 || Now == Does.Stands) return; _follows = true; _dog = d.Feet; } if (d.Mood != Dogs.Heel) { Lets(w); return; }
        var spot = h.Feet + Scale(h.Ahead, 3.5f) + Scale(Right(h.Ahead), .7f); float off = Far(_dog, spot); if (off > 1.7f) _trots = true; else if (off < .25f) _trots = false;
        // Round your feet and not through them.
        if (_trots) { var on = Unit(Flat(spot - _dog)); var by = Flat(_dog - h.Feet); if (Length(by) < 1.3f) on = Unit(on + Scale(Unit(by), 1.1f)); _dog = Ground.On(Ground.Walk(_dog, Scale(on, MathF.Min(off, (off > 5 ? 5 : 3.2f) / 60)), .2f)); }
        float near = Far(_at, h.Feet); string? act = _trots ? null : Now == Does.Caught ? "come" : Now == Does.Flees ? "tilts" : Behind > 0 ? "come" : near < 3.2f ? "tilts" : "harks"; d.Treads = (_dog, _at + new Vector3(0, 1.1f, 0), act, p => Ground.Height(p.X, p.Z));
    }

    private void Goes_(ProjectGame w, string over)
    {
        Lets(w); w.Facts["astray.forgot"] = over; w.Facts["forgot.left"] = Road.ToString(); w.Facts.Remove("forgot.geta"); w.Cue("wood", _at, .5f); w.Cue("geta", _at, .8f); (Now, _hop, _rest, _gone) = (Does.Dog, 0, 0, 0); if (over == "you") { w.Cue("cloth", w.Hunter.Eyes, .7f); w.Dog.Go(Dogs.Heel); }
    }

    /// <summary>For one road. Over you it does as you do. Over the dog it does what it can.</summary>
    private void Comes(ProjectGame w)
    {
        var h = w.Hunter; var d = w.Dog; _was = _at; _liftWas = _lift; if (!_laid) { _laid = true; Puts(d.Feet); if (Now != Does.Goes) Now = Does.Dog; } Seen = Sees(h, _at); _unseen = Seen ? 0 : _unseen + 1;
        if (Now == Does.Goes)
        {
            // It has got off somewhere behind you, and is an umbrella on a road.
            if (Seen) { if (_hop > 0) Puts(_at); return; } if (_hop > 0) { Hop(w); return; } if (++_rest < 10) return; if (_flees-- <= 0 || Far(_at, h.Feet) > 60) { Games.Remove(w); return; } var away = Unit(Flat(_at - h.Feet)); To(w, _at + Scale(away, 1.6f), 1.6f, 24); return;
        }
        _gone += Far(h.Feet, h.FeetBefore); if (_gone > 10) { _gone = 0; int left = int.TryParse(w.Fact("forgot.left"), out int l) ? l - 10 : 0; if (left > 0) w.Facts["forgot.left"] = left.ToString(); }
        bool ends = w.Fact("forgot.left") == "10" && w.Rival == null, you = Over(w);
        if (you) { if (ends && _gone > 9) { w.Facts["forgot.left"] = "gone"; w.Cue("cloth", h.Eyes, .7f); (Now, _flees, _rest) = (Does.Goes, 14, 0); Puts(h.Feet - Scale(h.Ahead, 1.2f)); w.Cue("geta", _at, .8f); } return; }
        if (ends && _gone > 9 && !Seen) { w.Facts["forgot.left"] = "gone"; (Now, _flees, _rest) = (Does.Goes, 14, 0); return; }
        // In a fight, in a house and on the water it is an umbrella.
        if (Rests(w)) { if (_hop > 0) Puts(_at); return; } if (_hop > 0) { Hop(w); return; }
        float far = Far(_at, d.Feet); if (far > 14 && !Seen) { var by = h.Feet - Scale(h.Ahead, 6); Puts(by); return; } float quick = Far(d.Feet, d.Before) * 60; if (++_rest < (quick > .6f || far > 2 ? 2 : 10)) { return; }
        var beside = d.Feet + Scale(Right(d.Ahead), .30f) + Scale(d.Ahead, MathF.Min(1.6f, quick * .45f)); if (Far(_at, beside) < .30f) { _ahead = Turned(_ahead, d.Ahead); if (w.Tick % 900 == 300 && Air.Over(w, d.Feet).Rain < .1f) w.Cue("shake", d.Feet, .4f); return; }
        To(w, beside, far > 4 ? 3 : 1.9f, far > 4 ? 23 : 20);
    }
    private static bool Rests(ProjectGame w) => w.Rival != null || w.Dog.Mood is not (Dogs.Heel or Dogs.Sit or Dogs.Point or Dogs.Lead) || w.Hunter.Deck != null || w.Hunter.Seated || Blade.Slick.Covered(w, w.Dog.Feet);
    private static Vector3 Turned(Vector3 from, Vector3 to) { double a = Math.Atan2(from.X, from.Z), d = Math.IEEERemainder(Math.Atan2(to.X, to.Z) - a, 2 * Math.PI); var (s, c) = SinCos(a + Math.Clamp(d, -.1, .1)); return new((float)s, 0, (float)c); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || w.Fact("astray.forgot") != "" || Far(w.Hunter.Feet, Middle) > Follows + 5 || !Games.TryGetValue(w, out var n)) yield break; var h = w.Hunter; float far = Far(h.Feet, n._at);
        if (n.Now == Does.Caught)
        {
            yield return new("forgot.you", n._at + new Vector3(0, 1.45f, 0), "Hold it over yourself", g => Of(g).Goes_(g, "you")) { Reach = 2.8f }; yield return new("forgot.dog", n._at + new Vector3(0, .55f, 0), "Hold it over the dog", g => Of(g).Goes_(g, "dog")) { Reach = 2.8f }; yield break;
        }
        if (n.Seen) { if (far < 2.6f) yield return new("forgot.look", n._at + new Vector3(0, .45f, 0), "Take the umbrella", g => { var t = Of(g); g.Cue("cloth", t._at, .4f); g.Tell("It is an umbrella.", 130); if (Tale.Quiet.Here(g)) { g.Facts["astray.forgot"] = "only"; t.Lets(g); } }) { Reach = 2.6f }; yield break; }
        if (n.Now is Does.Plays or Does.Flees && n._unseen > 50 && far < 9) yield return new("forgot.reach", h.Eyes + Scale(h.Sight, .8f), "Reach behind you", g => Of(g).Reach(g)) { Reach = 2 };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 7300 + row);
    /// <summary>Oiled paper as dark as the evening, with a pale ring.</summary>
    internal static readonly Vector4 Tint = new(.075f, .125f, .215f, 1); private static readonly float Leans = MathF.Atan2(Workshop.Long - .214f, Workshop.Wide);
    private static readonly Lazy<Instance[]> Trail = new(() => { var l = Astray.Forgot; var all = new List<Instance>(); for (float s = 1; s < l.Length - 1.5f; s += 1.15f) { var on = Astray.On(l, s); all.Add(Mark_(Astray.Point(l, s) + Scale(Right(on), .12f * SinCos(s * 1.7).Sin), MathF.Atan2(on.X, on.Z) + .25f * (Dice((int)(s * 10), 2) - .5f))); } return [.. all]; });
    private static Instance Mark_(Vector3 at, float turn) { var p = Ground.On(at); return new(Matrix4x4.CreateRotationY(turn) * Island.Wayside.Tilt(p) * Matrix4x4.CreateTranslation(p), Vector4.One); }

    private static bool _asked; private static void Come() { if (_asked) return; _asked = true; Backstage.Run(() => { while (Workshop.Open[1].Ahead()) { } while (Workshop.Under.Ahead()) { } _ = Trail.Value; Tale.ParadePicture.MakeBlue(); }); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        string end = w.Fact("astray.forgot"); bool made = Games.TryGetValue(w, out var n), along = made && (n!.Now == Does.Goes || With(w, "dog")); if (end != "" && !along) { if (end == "only" && canvas.Sees(Middle, 2, 90)) Plain(canvas, Middle, 1.1f); return; }
        if (along || Far(canvas.Eye, Middle) < 190) Come(); else return;
        if (!along && Trail.IsValueCreated | Show.Stage != null && canvas.Sees(Mix(Astray.Forgot.From, Middle, .5f), Astray.Forgot.Length * .6f, 120)) foreach (var mesh in Island.Wayside.Print.Value) { canvas.Scene.Batches.Add(new(mesh, Trail.Value) { StaticTransforms = true, Passes = RenderPass.Color, Id = "forgot-trail" }); if (made && n!._marks.Count > 0) canvas.Scene.Batches.Add(new(mesh, [.. n._marks.Select(m => Mark_(m.At, m.Turn))]) { Passes = RenderPass.Color, Id = "forgot-marks" }); }
        if (!made || !n!._laid) { if (canvas.Sees(Middle, 2, 90)) Plain(canvas, Middle, 1.1f); return; }
        var at = canvas.Between(n._was, n._at); if (Vector3.Distance(at, canvas.Eye) > 90) return; float lift = float.Lerp(n._liftWas, n._lift, canvas.Blend), turn = MathF.Atan2(n._ahead.X, n._ahead.Z);
        bool shows = n.Now == Does.Caught || n.Now == Does.Dog && !Rests(w) || !n.Seen && n.Now is Does.Plays or Does.Flees or Does.Goes && !n.Seen; if (!shows) { Plain(canvas, at, turn + 1.1f); return; }
        Tale.ParadePicture.Alone(canvas, at, n._ahead, n._hop > 0 ? 0 : n.Now == Does.Caught ? 1 : .6f, lift, n.Now == Does.Plays && n.Behind > 0 ? Math.Clamp(n.Behind / 150f, 0, 1) * .5f : n.Now == Does.Caught ? .12f + .10f * MathF.Sin(canvas.Time * 2.3f) : 0, !Barefoot(w));
    }
    private static void Plain(Canvas canvas, Vector3 at, float turn)
    {
        if (Workshop.Open[1].Beside() | Workshop.Under.Beside() && Show.Stage == null) return; var place = Matrix4x4.CreateRotationX(Leans) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at + new Vector3(0, .012f, 0)); Workshop.Open[1].Many(canvas, [new(place, Tint)], "forgot", RenderPass.Both); Workshop.Under.Many(canvas, [new(place, Vector4.One)], "forgot");
    }

    /// <summary>For looks: "behind" with it behind you, "caught" with it before you, "dog" on the road with it over the dog, "you" with it over you.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        var n = Of(w); if (words.Any(x => x is "dog" or "you")) { Astray.Eager = false; w.Facts["astray.forgot"] = words.Contains("dog") ? "dog" : "you"; w.Facts["forgot.left"] = words.Contains("ends") ? "20" : Road.ToString(); var a = Roadside.On(Astray.Forgot.Road, Astray.Forgot.S); var b = Roadside.On(Astray.Forgot.Road, Astray.Forgot.S + 6) - a; return (a, Math.Atan2(-b.X, -b.Z)); }
        if (!words.Any(x => x is "behind" or "caught")) return Astray.Stage(w, Astray.Forgot, words); var at = Ground.On(Middle + new Vector3(0, 0, 2)); n._laid = true; n.Now = Does.Plays; w.Facts["forgot.geta"] = "1"; if (words.Contains("behind")) { w.Facts.Remove("forgot.geta"); n.Puts(at + new Vector3(-.2f, 0, -1.05f)); n._ahead = new(0, 0, 1); return (at, Math.PI); } else { n.Now = Does.Caught; n.Puts(at + new Vector3(0, 0, -1.45f)); } return (at, 0);
    }
}
