using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Three cats of Momiji. One sleeps on the lid of the well. One sits before the teahouse, and at night it watches a door that is open a hand wide. The third lives beside the cart, and it knows
/// at once who has an eel in the sleeve: it comes along, sits down before you and asks. Hold it out and you have a friend. Look away for too long and you have neither.
/// They all turn to what goes through the street at night, long before you see it. Nobody tells you.
/// </summary>
internal sealed class Cats
{
    private static readonly ConditionalWeakTable<ProjectGame, Cats> Games = [];
    public static Cats Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal sealed class Cat(CatCoat coat, float tail)
    {
        public readonly CatCoat Coat = coat; public Vector3 Feet, Home, Out; public Vector3 Ahead = new(0, 0, -1); public float Pace; public CatAct Act = CatAct.Sits; public int Ticks, Strokes, Rubbed = 9999, Hissed = 9999, Aside, Turns; public Vector3? Look; public readonly CatMotion Body = new(tail, (int)coat); public CatSight? Sight;
        public void Do(CatAct act) { if (Act != act) (Act, Ticks) = (act, 0); }
        /// <summary>The head, for a hand and for an eye.</summary>
        public Vector3 Head => Feet + Scale(Ahead, .10f) + new Vector3(0, Act is CatAct.Sleeps or CatAct.Rests ? .16f : .32f, 0);
        public void Turn(Vector3 to, float share) { var way = Flat(to - Feet); if (Length(way) < .05f) return; way = Unit(way); if (Dot(way, Ahead) < -.9f) way = Right(Ahead); Ahead = Unit(Mix(Ahead, way, share)); }
    }
    /// <summary>The one on the well, the one at the teahouse, and the one that likes eel.</summary>
    public readonly Cat Sleeper = new(CatCoat.Three, .2f), Watcher = new(CatCoat.Black, 1), Thief = new(CatCoat.Tabby, .2f);
    private Cat[] All => [Sleeper, Watcher, Thief];
    private Vector3 _off; private int _sent; private bool _begun; private int _asks, _eats = -1, _still, _far;

    private static Vector3 Step => Momiji.On(14.66f, -2.12f, .15f);
    private static bool Has(ProjectGame w) => w.Fact("trap.eel") == "mine" || Shoal.Mine(w);
    /// <summary>The eel first, because it smells more.</summary>
    private void Takes(ProjectGame w, string how) { _trout = w.Fact("trap.eel") != "mine"; if (_trout) w.Facts["trout"] = ""; else w.Facts["trap.eel"] = "cat"; w.Facts["cat"] = how; } private bool _trout;
    /// <summary>Whether the third one has had an eel out of your hand.</summary>
    public static bool Friend(ProjectGame w) => w.Fact("cat") == "friend";

    // ---------------------------------------------------------------- the rules

    public void Tick(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Momiji.On(0, 0)) > 110) { _begun = false; return; }
        if (!_begun)
        {
            _begun = true; _asks = 0; if (_eats >= 0) _eats = -1;
            Begin(Sleeper, Square.Lid, Momiji.On(6, -4)); Begin(Watcher, Step, Momiji.On(14.4f, 3)); Begin(Thief, Square.ByCart, Momiji.On(3, 2)); Sleeper.Do(CatAct.Sleeps);
        }
        var h = w.Hunter; _still = Far(h.Feet, h.FeetBefore) < .004f ? _still + 1 : 0; float dark = Math.Clamp((w.Hour < 12 ? 6.6f - w.Hour : w.Hour - 17.4f) / 1.6f, 0, 1);
        foreach (var c in All) { c.Ticks++; c.Rubbed++; c.Hissed++; c.Look = null; }
        // What goes about in the street at night.
        var neck = w.Running is Yokai.Otama ? Yokai.Otama.Of(w) : null; Vector3? face = neck is { Neck: { } n, Goes: not (Yokai.Otama.Goes.In or Yokai.Otama.Goes.Done) } ? n.Head : null;
        if (_sent > 0) { bool long_ = ++_sent > 900 || Far(h.Feet, _off) > 5 || w.Rival != null || w.Dog.Goes is { } goes && Far(goes, _off) > .1f; if (long_) { if (w.Dog.Goes is { } at && Far(at, _off) < .1f) w.Dog.Leave(); _sent = 0; } else w.Dog.Visit(_off, h.Feet); }
        Sleeps(w, face); Watches(w, face, dark); Follows(w, face, dark);
        foreach (var c in All) c.Body.Tick(c.Feet, MathF.Atan2(c.Ahead.X, -c.Ahead.Z), c.Act, c.Ticks, c.Look, dark);
        static void Begin(Cat c, Vector3 at, Vector3 to) { c.Feet = c.Home = at; c.Out = to; c.Ahead = Unit(Flat(to - at)); }
    }

    /// <summary>A dog that comes too near. It hisses, and the dog, which knows cats, goes and sits a little further off. True as long as it minds.</summary>
    private bool Minds(ProjectGame w, Cat c, float near)
    {
        var dog = w.Dog; if (dog.Mood == Dogs.Away || Far(dog.Feet, c.Feet) > near + (c.Act == CatAct.Arches ? .7f : 0) || Friend(w) && c.Coat == CatCoat.Tabby) return false;
        if (c.Hissed > 1500) { c.Hissed = 0; w.Cue("hiss", c.Head, .7f); if (dog.Goes == null && dog.Mood is Dogs.Heel or Dogs.Sit) { _off = Ground.Walk(dog.Feet, Scale(Unit(Flat(dog.Feet - c.Feet)), 1.9f), .3f); _sent = 1; w.Cue("whine", dog.Feet, .4f); } }
        if (c.Hissed > 110) return false; c.Do(CatAct.Arches); c.Turn(dog.Feet, .12f); c.Look = dog.Feet + new Vector3(0, .5f, 0); return true;
    }
    private static bool Stares(Cat c, Vector3? face, float far)
    {
        if (face is not { } f || Length(f - c.Feet) > far) return false; if (c.Act is not (CatAct.Rests or CatAct.Stares)) c.Do(CatAct.Stares); c.Turn(f, .05f); c.Look = f; return true;
    }

    private void Sleeps(ProjectGame w, Vector3? face)
    {
        var c = Sleeper; var h = w.Hunter; float far = Far(h.Feet, c.Feet); if (face != null && Stares(c, face, 18)) return;
        bool stirs = c.Rubbed < 200 || far < 3.2f && h.Noise > .55f || far < 1.9f && c.Act == CatAct.Rests || Far(w.Dog.Feet, c.Feet) < 1.6f && w.Dog.Mood != Dogs.Away;
        if (stirs) { c.Do(CatAct.Rests); c.Look = h.Eyes; } else if (c.Act != CatAct.Rests || c.Ticks > 240) c.Do(CatAct.Sleeps);
        if (far < 2.4f && c.Hissed > 600) w.Cue("purr", c.Head, c.Rubbed < 300 ? .9f : .5f);
    }

    private void Watches(ProjectGame w, Vector3? face, float dark)
    {
        var c = Watcher; var h = w.Hunter; if (Minds(w, c, 1.5f)) return; float far = Far(h.Feet, c.Feet);
        if (w.Running is Yokai.Otama && dark > .5f) { c.Do(CatAct.Stares); var to = face is { } f && Length(f - c.Feet) < 16 ? f : Yokai.Otama.Gap; c.Turn(to, .04f); c.Look = to; return; }
        if (c.Act is CatAct.Stares or CatAct.Arches && c.Ticks > 120) c.Do(CatAct.Sits);
        if (c.Rubbed < 160) { c.Do(CatAct.Sits); c.Look = h.Eyes; w.Cue("purr", c.Head, .8f); }
        else if (c.Act == CatAct.Sits && c.Ticks > 540 && far > 2.2f) c.Do(CatAct.Washes); else if (c.Act == CatAct.Washes && (c.Ticks > 1400 || far < 1.6f)) c.Do(CatAct.Sits);
        c.Turn(c.Out, .03f); if (c.Act == CatAct.Sits && far < 6) c.Look = h.Eyes;
    }

    private void Follows(ProjectGame w, Vector3? face, float dark)
    {
        var c = Thief; var h = w.Hunter; float far = Far(h.Feet, c.Feet); bool inside = Tale.Upstairs.Inside(w), here = Far(h.Feet, Momiji.On(0, 0)) < 52;
        if (_eats >= 0)
        {
            // What it has taken it carries home. What it was given it eats at once, and lets you come near.
            if (w.Fact("cat") == "thief" && _eats == 0) { if (!Goes(c, c.Home, 5.2f) || ++_far > 600) { _eats = 1; _far = 0; } return; }
            c.Do(CatAct.Eats); if (_eats % 46 == 12) w.Cue("chew", c.Head, .35f); if (Friend(w)) w.Cue("purr", c.Head, .8f); if (++_eats > 620) { _eats = -1; c.Do(CatAct.Washes); } return;
        }
        if (Minds(w, c, 1.1f)) return; if (c.Act == CatAct.Washes && c.Ticks < 420 && !Has(w)) return;
        // It has smelled it from the other end of the square.
        bool wants = Has(w) && here && w.Rival == null && (c.Act == CatAct.Begs || far < 34), with = wants || Friend(w) && here && far < 40;
        if (!with) { if (Stares(c, face, 14)) return; _asks = 0; if (Goes(c, c.Home, 1.4f)) return; c.Turn(c.Out, .03f); c.Do(far < 5 || dark > .5f ? CatAct.Sits : CatAct.Rests); if (far < 7) c.Look = h.Eyes; return; }
        if (!wants && Stares(c, face, 14)) return;
        var to = inside ? Loft.Foot : _still > 40 || h.Seated ? h.Feet + Scale(h.Ahead, 1.9f) + Scale(Right(h.Ahead), .4f) : h.Feet - Scale(h.Ahead, 1.5f) + Scale(Right(h.Ahead), .7f);
        var past = Flat(c.Feet - h.Feet); if (Length(past) is > .01f and < .5f) c.Feet = Ground.Walk(c.Feet, Scale(Unit(past), .02f), .14f);
        // It does not get up for every step of yours.
        bool sits = c.Act is CatAct.Begs or CatAct.Sits; float gap = Far(c.Feet, to); c.Look = h.Eyes;
        if (gap > (sits ? wants ? 1.3f : 2.4f : .22f) && Goes(c, to, Math.Clamp(gap * 1.6f, .9f, 5.4f))) { c.Look = h.Eyes; if (wants && far < 6 && w.Tick % 210 == 0) w.Cue("meow", c.Head, .6f); return; }
        c.Turn(h.Feet, .08f); c.Do(wants && !inside ? CatAct.Begs : CatAct.Sits); if (!wants || inside) return;
        if (c.Ticks % 260 == 22) w.Cue("meow", c.Head, .8f);
        // It asks for a while. Then it helps itself, when nobody looks.
        _asks++; bool seen = Dot(Unit(c.Head - h.Eyes), h.Sight) > .55f; if (_asks > 1100 && !seen && !h.Seated && far < 2.7f) { Takes(w, "thief"); _eats = 0; w.Cue("cloth", h.Feet + new Vector3(0, .9f, 0), .8f); }
    }
    /// <summary>One step on the way there. False when it is there.</summary>
    private static bool Goes(Cat c, Vector3 to, float pace)
    {
        var way = Flat(to - c.Feet); float far = Length(way); if (far < .12f) { c.Pace = c.Turns = c.Aside = 0; return false; }
        c.Do(CatAct.Goes); var on = Unit(way); if (c.Aside > 0) { c.Aside--; var side = Scale(Right(on), c.Turns % 2 == 0 ? 1 : -1); on = Unit(Mix(on, side, .85f)); } c.Turn(c.Feet + on, .13f); c.Pace = Mix(c.Pace, Math.Min(pace, .5f + far * 3), .09f); var before = c.Feet; float step = Math.Min(far, c.Pace / 60); c.Feet = Ground.Walk(c.Feet, Scale(on, step), .14f);
        // Where something stands in its way it goes along it, and when that leads nowhere, along the other side, a little further each time.
        if (Far(before, c.Feet) < step * .4f && c.Aside < 4) { c.Turns++; c.Aside = 24 + 14 * Math.Min(8, c.Turns % 16); } return true;
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n._begun || w.Rival != null) yield break;
        if (Has(w) && n._eats < 0 && n.Thief.Act == CatAct.Begs) yield return new("cat.eel", n.Thief.Head, "Hold it out", g => Of(g).Give(g)) { Reach = 3.2f };
        else foreach (var c in n.All) if (c.Act is CatAct.Sleeps or CatAct.Rests or CatAct.Sits or CatAct.Washes && c.Rubbed > 50) yield return new("cat.stroke", c.Head, "Stroke it", g => Stroke(g, c)) { Reach = 2.0f };
    }
    private void Give(ProjectGame w) { Takes(w, "friend"); _eats = 1; w.Hush(); w.Cue("cloth", w.Hunter.Eyes, .5f); }
    /// <summary>Three times is too often. The ears say so before the claws do.</summary>
    private static void Stroke(ProjectGame w, Cat c)
    {
        c.Strokes = c.Rubbed > 900 ? 1 : c.Strokes + 1; int most = c.Coat == CatCoat.Tabby && Friend(w) ? 99 : 2; if (c.Strokes <= most) { c.Rubbed = 0; w.Cue("cloth", c.Head, .25f); return; }
        c.Strokes = 0; c.Hissed = 0; c.Rubbed = 9999; c.Do(CatAct.Arches); w.Cue("hiss", c.Head, 1); w.Hunter.Health = MathF.Max(1, w.Hunter.Health - 3);
    }

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (!n._begun) return;
        foreach (var c in n.All) if (canvas.Sees(c.Feet, .6f, 70)) (c.Sight ??= new(c.Body, c.Coat)).Draw(canvas.Scene, canvas.Eye, canvas.Blend);
        // What lies before it, or hangs out of its mouth.
        if (n._eats is >= 0 and < 560) { var c = n.Thief; var place = c.Body.Set_(canvas.Blend);
            if (n._trout) TroutBody.Draw(canvas.Scene, [new((n._eats == 0 ? Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, .235f, -.26f) : Matrix4x4.CreateScale(1, 1, 1 - n._eats / 700f) * Matrix4x4.CreateRotationZ(1.5f) * Matrix4x4.CreateRotationY(1.2f) * Matrix4x4.CreateTranslation(.02f, .018f, -.24f)) * place, new(0, .1f, .6f, .3f))], []);
            else Tale.Trap.Rest.Draw(canvas, n._eats == 0 ? Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(0, .235f, -.26f) * place : Matrix4x4.CreateScale(1, 1, 1 - n._eats / 700f) * Matrix4x4.CreateRotationZ(1.4f) * Matrix4x4.CreateTranslation(.02f, .018f, -.24f) * place); }
    }
}
