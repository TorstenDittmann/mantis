using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// What he has stolen. Five places where the ground was opened, in a ring before a hollow stump in the fog, and the dog sits down on one of them and looks at the sky. Where there is nothing to find he lets you dig in peace. Go towards one that
/// has something and he lies down on it before you do. So one reads him, draws him off to the wrong side and is quicker, or whistles, which works once. After the second thing he stops pretending and digs up the last one himself.
/// Facts: "loot.0" to "loot.4" are open, "loot.glove", "loot.spoon" and "loot.brush" are has (the spoon also back, the brush also left), "astray.loot" how it ended.
/// </summary>
internal sealed class Loot
{
    private static readonly ConditionalWeakTable<ProjectGame, Loot> Games = [];
    public static Loot Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    public const int Heaps = 5; private const int Digs = 110, Slow = 24;
    public static Vector3 Middle => Ground.On(Astray.Loot.To);
    private static readonly float[] Turns = [.35f, 1.75f, 2.80f, 4.05f, 5.30f], Out = [2.7f, 3.3f, 2.5f, 3.2f, 2.8f];
    public static Vector3 Heap(int i) { var (s, c) = SinCos(Turns[i]); var m = Astray.Loot.To; return Ground.On(new(m.X + s * Out[i], 0, m.Z + c * Out[i])); }
    /// <summary>There is something in the first, the third and the fourth. The other two are full of what a dog finds worth keeping.</summary>
    public static bool Full(int i) => i is 0 or 2 or 3;
    public static bool Opened(ProjectGame w, int i) => w.Fact("loot." + i) != "";
    private static int Found(ProjectGame w) { int n = 0; for (int i = 0; i < Heaps; i++) if (Full(i) && Opened(w, i)) n++; return n; }
    private static int Left(ProjectGame w) { for (int i = 0; i < Heaps; i++) if (Full(i) && !Opened(w, i)) return i; return -1; }

    internal enum Does { Off, Sits, Runs, Comes, Digs, Gives, Buries }
    public Does Now { get; private set; } private int _since, _digs = -1, _far, _slow, _runs, _whistles, _nudged = -999; private Vector3 _from, _at; private bool _laid;
    /// <summary>On which of the heaps he is, or goes to.</summary>
    public int On { get; private set; }
    /// <summary>How far your hands are, from 0 to 1, and in which of them.</summary>
    public float Work => _digs < 0 ? 0 : _far / (float)Digs; public int Hole => _digs;

    private void Do(ProjectGame w, Does now, Vector3 to) { (Now, _since, _from, _at) = (now, 0, w.Dog.Feet, to); }
    private bool Walks(float speed) { float far = Far(_from, _at); return _since * speed / 60 >= far; }
    private Vector3 Way(float speed) => Ground.On(Mix(_from, _at, MathF.Min(1, _since * speed / 60 / MathF.Max(.05f, Far(_from, _at)))));

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); float far = Far(w.Hunter.Feet, Middle); if (far > 220) { n._laid = false; return; } if (!n._laid) { n._laid = true; Trail(w); }
        if (far > 26 || w.Rival != null || w.Fact("astray.loot") != "" && n.Now == Does.Off) { if (n.Now != Does.Off) n.Lets(w); return; }
        if (Far(w.Hunter.Feet, Home) < 3.1f && n.Now is Does.Off or Does.Sits && Dot(Unit(Flat(Home - w.Hunter.Feet)), w.Hunter.Ahead) > .6f) w.Once("Nine sandals, and all of them for the left foot.", 260);
        n.Goes(w);
    }
    private void Lets(ProjectGame w) { Now = Does.Off; _digs = -1; w.Dog.Treads = null; }

    private void Goes(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter; _since++;
        if (Now == Does.Off)
        {
            if (d.Showing != Astray.Loot || d.Notices != "there" || d.Mood != Dogs.Heel || Far(h.Feet, Middle) > 13) return;
            if (Found(w) >= 2) { Last(w); return; } On = Left(w); Do(w, Does.Runs, Heap(On)); w.Cue("sniff", d.Feet, .7f); return;
        }
        Hands(w); var eyes = h.Eyes; var away = Ground.On(Scale(d.Feet, 2) - h.Feet) + new Vector3(0, 3.2f, 0); float near = Far(h.Feet, d.Feet);
        void Is(Vector3 at, Vector3 face, string? act) => d.Treads = (at, face, act, p => Ground.Height(p.X, p.Z));
        // What is open needs no guard any more.
        if (Now is Does.Sits or Does.Comes && Opened(w, On) && Found(w) < 2 && Left(w) is >= 0 and var other) { On = other; if (Now == Does.Sits) Do(w, Does.Runs, Heap(On)); }
        switch (Now)
        {
            case Does.Sits:
                Is(_at, away, near < 1.7f ? "lie" : _since % 700 > 560 ? "tilts" : "sit"); if (near < 1.7f && _since - _nudged > 400) { _nudged = _since; w.Cue("breath", d.Feet, .6f); }
                // He sees where you go, and he takes his time to be sure of it. Who has only just lain down has to get up first.
                int wants = Closest(h.Feet); if (wants >= 0 && wants != On && Full(wants) && !Opened(w, wants)) { if (++_slow > Slow + (_since < 260 && _runs > 1 ? 55 : 0)) { On = wants; Do(w, Does.Runs, Heap(On)); w.Cue("pant", d.Feet, .6f); } } else _slow = 0;
                break;
            case Does.Runs:
                float quick = MathF.Max(2.6f, 5 - .5f * _runs); bool there = Walks(quick); Is(Way(quick), there ? away : _at, null); if (!there) break; _slow = 0; _runs++; Do(w, Does.Sits, _at); _nudged = -300;
                // He lies down on your hands, if need be.
                if (_digs == On) { _digs = -1; w.Cue("cloth", d.Feet, .6f); w.Cue("grunt", d.Feet, .4f); }
                break;
            case Does.Comes:
                bool here = Walks(4.4f); Is(Way(4.4f), here ? _since % 260 > 130 ? Heap(On) : eyes : _at, here ? "glum" : null); if (_since > 420) { Do(w, Does.Runs, Heap(On)); } break;
            case Does.Digs:
                bool at = Walks(1.7f); int own = _since - (int)(Far(_from, _at) / 1.7f * 60); Is(Way(1.7f), at ? Heap(On) : _at, at ? "dig" : "glum"); if (!at) break; if (own % 22 == 5) w.Cue("paws", Heap(On), .55f); if (own < 190) break;
                w.Facts["loot." + On] = "1"; w.Facts["loot.last"] = On.ToString(); w.Cue("sniff", d.Feet, .7f); Do(w, Does.Gives, Ground.On(d.Feet + Scale(Unit(Flat(d.Feet - Heap(On))), .45f))); break;
            case Does.Gives:
                float creeps = Far(_from, _at) < .6f ? .22f : 1.4f; bool back = Walks(creeps); Is(Way(creeps), back ? _since % 400 > 250 ? Lies : eyes : eyes, back ? "holds" : "glum"); break;
            case Does.Buries:
                bool over = Walks(1.6f); int then = _since - (int)(Far(_from, _at) / 1.6f * 60); Is(Way(1.6f), over ? Heap(On) : _at, over ? "dig" : null); if (over && then % 26 == 5) w.Cue("paws", Heap(On), .45f); if (then == 170) w.Facts.Remove("loot." + On);
                if (then > 200) { Lets(w); w.Cue("shake", d.Feet, .5f); } break;
        }
    }
    private void Last(ProjectGame w) { On = Left(w); if (On < 0) { On = int.TryParse(w.Fact("loot.last"), out int last) ? last : 3; Do(w, Does.Gives, Beyond(w, 1.1f)); return; } Do(w, Does.Digs, Beyond(w, .66f)); }
    private Vector3 Beyond(ProjectGame w, float far) { var heap = Heap(On); return Ground.On(heap + Scale(Unit(Flat(heap - w.Hunter.Feet)), far)); }
    private static int Closest(Vector3 p) { for (int i = 0; i < Heaps; i++) if (Far(p, Heap(i)) < 1.9f) return i; return -1; }

    /// <summary>Both hands in the earth. Whoever goes away meanwhile has to begin again.</summary>
    private void Hands(ProjectGame w)
    {
        if (_digs < 0) return; var at = Heap(_digs); if (Far(w.Hunter.Feet, at) > 1.9f) { _digs = -1; return; } if (_far % 19 == 3) { w.Cue("paws", at, .7f); w.Hunter.Shake = MathF.Max(w.Hunter.Shake, .05f); } if (++_far < Digs) return;
        int i = _digs; _digs = -1; w.Facts["loot." + i] = "1"; if (!Full(i)) { w.Cue("block", at, .25f); return; }
        w.Facts["loot.last"] = i.ToString(); w.Cue("sniff", w.Dog.Feet, .8f); if (i == On && Now is Does.Sits or Does.Runs && Left(w) is >= 0 and var next && Found(w) < 2) { On = next; Do(w, Does.Runs, Heap(On)); }
    }
    /// <summary>What lies in an open one: the glove first, then the spoon, whichever of them it was.</summary>
    private static string Thing(ProjectGame w) => w.Fact("loot.glove") == "" ? "glove" : w.Fact("loot.spoon") == "" ? "spoon" : "brush";
    /// <summary>Which of the open ones still has something in it.</summary>
    private static int Holds(ProjectGame w) { int taken = (w.Fact("loot.glove") != "" ? 1 : 0) + (w.Fact("loot.spoon") != "" ? 1 : 0) + (w.Fact("loot.brush") != "" ? 1 : 0); if (Found(w) <= taken) return -1; return int.TryParse(w.Fact("loot.last"), out int last) ? last : -1; }
    private Vector3 Lies => Heap(On) + new Vector3(0, .05f, 0);

    /// <summary>A whistle. The first time he comes, and one sees what it costs him. After that he has not heard it.</summary>
    public static bool Called(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n) || n.Now == Does.Off) return false; w.Cue("whistle", w.Hunter.Eyes, .8f); if (n.Now is not (Does.Sits or Does.Runs)) return true;
        if (n._whistles++ > 0) { n._since = 561; return true; } var h = w.Hunter; n.Do(w, Does.Comes, Ground.On(h.Feet + Scale(Unit(Flat(w.Dog.Feet - h.Feet)), 1.15f))); w.Cue("whine", w.Dog.Feet, .7f); return true;
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, Middle) > 7) yield break; var n = Of(w); int holds = Holds(w); if (n.Now == Does.Buries) yield break;
        for (int i = 0; i < Heaps; i++)
        {
            int k = i; var at = Heap(k); if (Far(h.Feet, at) > 2.3f) continue; bool under = n.Now is Does.Sits or Does.Runs && n.On == k && Far(w.Dog.Feet, at) < .6f;
            if (under) yield return new("loot.push", w.Dog.Feet + new Vector3(0, .35f, 0), "Push him aside", g => { g.Cue(Of(g)._since % 2 == 0 ? "whine" : "breath", g.Dog.Feet, .7f); g.Cue("cloth", g.Dog.Feet, .5f); g.Once("He makes himself heavy.", 170); }) { Reach = 2.3f };
            else if (!Opened(w, k) && n._digs < 0 && n.Now is not (Does.Digs or Does.Gives)) yield return new("loot.dig", at + new Vector3(0, .12f, 0), "Dig here", g => { var t = Of(g); (t._digs, t._far) = (k, 0); }) { Reach = 2.3f };
        }
        if (n.Now == Does.Gives)
        {
            if (w.Fact("loot.brush") != "") yield break; var lies = n.Lies + new Vector3(0, .06f, 0);
            yield return new("loot.brush", lies, "Take the brush", g => { g.Facts["loot.brush"] = "has"; g.Facts["astray.loot"] = "took"; g.Cue("cloth", lies, .4f); var t = Of(g); t.Lets(g); g.Cue("bark", g.Dog.Feet, .7f); }) { Reach = 2.4f };
            yield return new("loot.leave", lies + new Vector3(0, -.05f, 0) + Scale(Unit(Flat(w.Dog.Feet - lies)), .5f), "Push it back to him", g => { g.Facts["astray.loot"] = g.Facts["loot.brush"] = "left"; g.Cue("sniff", g.Dog.Feet, .8f); var t = Of(g); t.Do(g, Does.Buries, t.Beyond(g, .66f)); }) { Reach = 2.6f };
            yield break;
        }
        if (holds < 0 || Far(h.Feet, Heap(holds)) > 2.4f) yield break; string what = Thing(w); if (what == "brush") yield break; var there = Heap(holds) + new Vector3(0, .06f, 0);
        yield return new("loot." + what, there, what == "glove" ? "Take your glove" : "Take the spoon", g =>
        {
            g.Facts["loot." + what] = "has"; g.Cue(what == "glove" ? "cloth" : "wood", there, .5f); g.Tell(what == "glove" ? "Your left one. You bought new ones in spring." : "It has a mark on the handle, burned in: the tea house in Momiji.", 260); var t = Of(g); if (Found(g) >= 2 && t.Now is Does.Sits or Does.Runs or Does.Comes) t.Last(g);
        }) { Reach = 2.4f };
    }

    /// <summary>His prints come and go on the same line, small ones under the large ones: he has done this since he was as long as a hand.</summary>
    private static void Trail(ProjectGame w)
    {
        var l = Astray.Loot; var prints = Prints.Of(w); int k = 0; for (float s = 1; s < l.Length - 3; s += .42f, k++) { var on = Astray.On(l, s); bool back = k / 9 % 3 == 1; var at = Astray.Point(l, s) + Scale(Right(on), .35f * SinCos(s * .4).Sin); prints.Leave(Prints.Before, Mark.Paw, at, back ? Scale(on, -1) : on, k % 2 == 0, .6f, k / 7 % 4 == 2 ? .55f : 1).Lasts = true; }
        for (int i = 0; i < 44; i++) { float a = i * 2.4f; var (s, c) = SinCos(a); var at = Heap(i % Heaps) + Scale(new Vector3(s, 0, c), .55f + .5f * Dice(i, 1)); prints.Leave(Prints.Before, Mark.Paw, Ground.On(at), new(-s, 0, -c), i % 2 == 0, .7f, i % 5 == 0 ? .55f : 1).Lasts = true; }
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 7100 + row);
    private static readonly Look Earth = new("loam", new Wear(.6f, 0) { Uneven = 1, Relief = 1.4f, Tint = new(.62f, .48f, .36f, .7f) }), Glove = new("canvas", new Wear(.3f, .5f) { Uneven = .6f, Tint = new(.20f, .19f, .20f, .75f), Both = true }), Hair = new("lacquer", default) { Plain = new(new(.030f, .026f, .024f, 1), 0, .7f) };
    /// <summary>Opened and closed again: a low heap with the crumbs that rolled off it, wider on the side where hind legs have thrown.</summary>
    private static readonly House Shut = new("loot-shut", (m, _, _) => Ground_(m, false), 1.2f) { Throws = false }, Open = new("loot-open", (m, _, _) => Ground_(m, true), 1.4f) { Throws = false };
    private static void Ground_(Maker m, bool open)
    {
        Few.Steps(m);
        float High(float x, float z) { float r = MathF.Sqrt(x * x + z * z), lump = .035f * Maker.Wave(x * 6, z * 6, 7120) + .014f * Maker.Wave(x * 19, z * 19, 7121); return open ? .24f * MathF.Exp(-MathF.Pow((r - .46f) / .13f, 2)) * (.75f + .5f * MathF.Max(0, z / MathF.Max(.1f, r))) + .012f + lump * (r < .25f ? .25f : .7f) : .25f * MathF.Exp(-r * r / .13f) + lump; }
        m.Sheet(Earth, (u, v) => { float a = u * MathF.Tau, r = v * (.74f + .09f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 7122) + .85f * MathF.Pow(MathF.Max(0, MathF.Sin(a)), 3) * (.90f + .10f * MathF.Cos(a * 13 + 1) + .08f * MathF.Sin(a * 29))), x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; return new(x, .012f + High(x, z) * MathF.Min(1, (1 - v) * 5) + .05f * MathF.Exp(-MathF.Pow((z - .95f) / .35f, 2)) * MathF.Min(1, (1 - v) * 4) - .05f * MathF.Pow(v, 8), z); }, 72, 24, Vector3.UnitY, (u, v) => new(MathF.Cos(u * MathF.Tau) * v, MathF.Sin(u * MathF.Tau) * v), (u, v) =>
        {
            // Wet and dark where it was opened last, dry and pale on the ridge and where it was thrown, with the furrows of five claws in between.
            float a = u * MathF.Tau, far = v * MathF.Max(0, MathF.Sin(a)), rake = far is > .3f and < .92f && MathF.Cos(a * 22) < -.2f ? .62f : 1; var c = Vector3.Lerp(new(.62f, .50f, .46f), new(1.45f, 1.22f, .95f), v < .3f ? 0 : v < .55f ? 1 : v < .8f ? .55f : .25f); return new(c * rake, 1);
        });
        for (int i = 0; i < (open ? 22 : 12); i++) { float a = Dice(i, 2) * MathF.Tau, r = .35f + .75f * Dice(i, 3), s = .020f + .038f * Dice(i, 4) * Dice(i, 5); if (open) a = MathF.PI / 2 + (a - MathF.PI) * .45f; m.Stone(Earth, new(MathF.Cos(a) * r, .008f + s * .3f + (r < .6f ? .03f : 0), MathF.Sin(a) * r), new(s * 1.2f, s, s), a, .5f, null, 9); }
    }
    /// <summary>What he thought worth keeping: a stick, chewed at both ends, and half a straw sandal.</summary>
    private static readonly House Stick = new("loot-stick", (m, _, _) => { m.Tube(Looks.Damp, [new(-.17f, .03f, .02f), new(-.05f, .05f, -.01f), new(.08f, .045f, .012f), new(.19f, .06f, -.01f)], t => .013f * (1 + .25f * MathF.Sin(t * 9)) * (t is < .06f or > .94f ? .6f : 1), new(.8f, .66f, .5f), 9, null, 2, true); }, .4f), Shoe = new("loot-shoe", (m, _, _) => Things.Put(m, new(0, .05f, 0), 1.1f, q => Things.Sandal(q, .17f), .2f), .4f);
    private static readonly House Mitt = new("loot-glove", (m, _, _) =>
    {
        // Flat and stiff with old mud, the thumb to one side, chewed at two fingers.
        void Finger(Vector3 a, Vector3 b, float r) => m.Tube(Glove, [.. Enumerable.Range(0, 11).Select(i => Vector3.Lerp(a, b, i / 10f) + new Vector3(0, .006f * MathF.Sin(i * .31f), 0))], t => r * MathF.Sqrt(MathF.Max(.10f, 1 - MathF.Pow(t, 9))), null, 10, (a_, _) => 1 - .42f * MathF.Abs(MathF.Sin(a_ * MathF.Tau)), 0, true);
        m.Tube(Glove, [new(0, .035f, .095f), new(0, .038f, .05f), new(0, .040f, 0), new(.002f, .036f, -.045f)], t => .042f + .006f * MathF.Sin(t * 3), null, 14, (a, _) => 1 - .56f * MathF.Abs(MathF.Sin(a * MathF.Tau)), 3, true);
        for (int i = 0; i < 4; i++) Finger(new(-.030f + .020f * i, .036f, -.040f), new(-.040f + .026f * i, .030f + .010f * Dice(i, 8), i is 1 or 2 ? -.082f : -.108f + .012f * MathF.Abs(i - 1.5f)), .0125f); Finger(new(.034f, .036f, .015f), new(.078f, .030f, -.030f), .014f);
        m.Cord(Looks.Hemp, .003f, new(-.04f, .045f, .075f), new(0, .062f, .078f), new(.042f, .045f, .075f), new(.09f, .02f, .11f));
    }, .3f), Spoon = new("loot-spoon", (m, _, _) =>
    {
        m.Sheet(Looks.Clean, (u, v) => { float a = u * MathF.Tau, r = v < .5f ? v * 2 : 2 - v * 2, x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; return new(x * .023f, .045f - (v < .5f ? .012f : .0155f) * (1 - r * r), -.085f + z * .034f); }, 24, 12, Vector3.UnitY, (u, v) => new(u, v));
        m.Tube(Looks.Clean, [new(0, .045f, -.055f), new(0, .050f, -.02f), new(.002f, .056f, .05f), new(.003f, .058f, .105f)], t => .0052f + .0016f * t, null, 10, (a, _) => 1 - .35f * MathF.Abs(MathF.Sin(a * MathF.Tau)), 0, true); m.Box(Hair, new(.006f, .0012f, .006f), new Vector3(.003f, .0632f, .092f), null, .0002f);
    }, .3f) { Casts = 0b0001 };
    /// <summary>A long brush in a bamboo handle as dark as tea, a loop of red cord at its end, the hair black for good. Above the middle four small teeth have been.</summary>
    internal static readonly House Brush = new("loot-brush", (m, fine, _) =>
    {
        float Bite(float t) { float b = 0; foreach (float at in (float[])[.60f, .635f, .672f, .705f]) b = MathF.Max(b, MathF.Exp(-MathF.Pow((t - at) / .010f, 2))); return b; }
        Vector3[] path = [.. Enumerable.Range(0, 61).Select(i => new Vector3(0, .020f, -.06f + .20f * i / 60f))]; m.Tube(Looks.Bamboo, path, t => .0068f * (1 + .06f * MathF.Exp(-MathF.Pow((t - .33f) / .012f, 2))) * (1 - .26f * Bite(t)), new(.62f, .42f, .26f), 14, null, 0, true);
        m.Tube(Hair, [new(0, .020f, -.058f), new(0, .020f, -.075f), new(.001f, .019f, -.098f), new(.004f, .017f, -.118f)], t => .0074f * MathF.Pow(MathF.Max(.02f, 1 - t), .6f) * (1 + .25f * MathF.Sin(t * 3.1f)), null, 12, null, 0, true); fine.Lash(Looks.Red, new(0, .020f, -.054f), Vector3.UnitZ, .0072f, .0014f, 3); fine.Cord(Looks.Red, .0013f, new(0, .022f, .138f), new(.012f, .012f, .158f), new(.004f, .010f, .176f), new(-.010f, .012f, .160f), new(0, .022f, .138f));
    }, .3f) { Casts = 0b0001 };

    /// <summary>The hollow stump of a cedar that broke before anybody walked here. Its open side is towards the holes. In it lies old straw with a hollow as large as two hands, and a red cord that has been bitten through, much too short for him now.</summary>
    public static Vector3 Home { get { var (s, c) = SinCos(3.42); var m = Astray.Loot.To; return Ground.On(new(m.X + s * 5.9f, 0, m.Z + c * 5.9f)); } }
    public static IEnumerable<Pillar> Solids() { yield return new(Home, 1.12f, 4.5f, Pillar.Post); for (int i = 0; i < 7; i++) yield return new(World(Lay(.10f + .14f * i)), .62f, 1.1f, Pillar.Post); }
    private static readonly Look Outside = new("cedar", new Wear(.7f, .4f, .30f) { Uneven = 1, Relief = 1.6f, Tint = new(.40f, .34f, .30f, 1) }), Rotten = new("cedar", new Wear(.6f, .2f) { Uneven = 1, Relief = 1.4f, Tint = new(.24f, .17f, .12f, 1) });
    private static Matrix4x4 Stands { get { var home = Home; var out_ = Unit(Flat(Middle - home)) + Scale(Unit(Flat(Astray.Point(Astray.Loot, Astray.Loot.Length - 9) - home)), 1.3f); return Matrix4x4.CreateRotationY(MathF.Atan2(out_.X, out_.Z)) * Matrix4x4.CreateTranslation(home); } }
    private static Vector3 World(Vector3 p) => Vector3.Transform(p, Stands);
    /// <summary>The ground beside the stump, as it lies.</summary>
    private static Vector3 Low(float x, float z, float up = 0) { var p = World(new(x, 0, z)); return new(x, Ground.Height(p.X, p.Z) - Home.Y + up, z); }
    private const float Door = .60f, Arch = 1.22f;
    private static float Torn(float a) => 2.5f + 2.7f * MathF.Pow(MathF.Max(0, MathF.Cos((a - 3.5f) * .5f)), 5) + .34f * Maker.Wave(a * 2.2f, 3, 7130) + .42f * MathF.Abs(MathF.Sin(a * 9.5f + 2 * Maker.Wave(a * 2, 5, 7131))) + .10f * Maker.Wave(a * 17, 5, 7135);
    private static float Bark(float a, float y) => .98f - .035f * y + .07f * Maker.Wave(a * 1.6f, y * .5f, 7132) + .035f * MathF.Cos(a * 13 + y * .5f) + 1.05f * MathF.Exp(-y * 2.4f) * MathF.Pow(MathF.Abs(MathF.Cos(a * 2.5f)), 3) * Math.Clamp((MathF.Abs(MathF.IEEERemainder(a, MathF.Tau)) - Door) / .30f, 0, 1);
    /// <summary>How high the door is at this side of the trunk: a pointed arch a grown person has to stoop for.</summary>
    private static float Over(float a) { float t = MathF.Abs(MathF.IEEERemainder(a, MathF.Tau)) / Door; return t >= 1 ? 0 : Arch * MathF.Pow(1 - t * t, .62f); }
    private static Vector3 Round(float a, float r, float y) => new(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
    private static Vector3 Beside(float u, Vector3 n, int side) { float a = u * MathF.Tau; return (n.X * MathF.Sin(a) + n.Z * MathF.Cos(a)) * side < 0 ? -n : n; }
    private static readonly House Den = new("loot-den", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // Round it once: up the bark, over the torn edge, and down again into the dark.
        Vector4 Paint(float a, float y) { float fold = MathF.Cos(a * 13 + y * .5f), moss = MathF.Max(0, 1 - y / (1.1f + .6f * Maker.Wave(a * 2, 1, 7136))) * (MathF.Cos(a - 2.2f) > -.2f ? 1 : .35f); var c = Vector3.Lerp(new(.55f, .50f, .52f), new(1.55f, 1.30f, 1.10f), fold > .35f ? 1 : fold > -.4f ? .5f : 0); return new(Vector3.Lerp(c, new(.75f, 1.35f, .50f), moss > .45f ? .85f : moss > .2f ? .4f : 0), 1); }
        m.Sheet(Outside, (u, v) => { float a = u * MathF.Tau, low = Over(a), y = low + v * v * .35f * (Torn(a) - low) + v * .65f * (Torn(a) - low); return Round(a, Bark(a, y), y - .10f); }, 132, 26, Vector3.UnitY, (u, v) => new(v * 4, u * 6), (u, v) => { float a = u * MathF.Tau, low = Over(a); return Paint(a, low + v * (Torn(a) - low)); }, (u, _, n) => Beside(u, n, 1));
        m.Sheet(Rotten, (u, v) => { float a = u * MathF.Tau, high = Torn(a), y = Mix(high, 1.55f, v), r = Mix(Bark(a, high), .62f + .05f * Maker.Wave(a * 4, y * 3, 7133), MathF.Min(1, v * 4)); return Round(a, r, y - .10f); }, 132, 10, Vector3.UnitY, (u, v) => new(v * 3, u * 4), (u, v) => new(v < .22f ? new Vector3(5.2f, 4.2f, 3.0f) : new Vector3(1.6f, 1.3f, 1.1f), 1), (u, _, n) => Beside(u, n, -1));
        // The room below: a round wall with a low roof, open at the door.
        m.Sheet(Rotten, (u, v) => { float a = Door + u * (MathF.Tau - 2 * Door), y = 1.45f * v, r = .74f * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(v, 4))) + .03f * Maker.Wave(a * 4, y * 5, 7137); return Round(a, r, y - .10f); }, 40, 10, Vector3.UnitY, (u, v) => new(v * 1.6f, u * 4), (u, v) => new(Vector3.Lerp(new(.62f, .46f, .40f), new(.16f, .13f, .15f), MathF.Min(1, v * 1.5f)), 1), (u, _, n) => { float a = Door + u * (MathF.Tau - 2 * Door); return n.X * MathF.Sin(a) + n.Z * MathF.Cos(a) > 0 ? -n : n; });
        m.Sheet(Rotten, (u, v) => { float a = (u * 2 - 1) * Door, y = Over(a); return Round(a, Mix(Bark(a, y), .70f, v), y * (1 - .12f * v) - .10f); }, 26, 4, -Vector3.UnitY, (u, v) => new(v * .5f, u * 2), (u, v) => new(v < .3f ? new Vector3(4.6f, 3.6f, 2.5f) : new Vector3(1.4f, 1.1f, .95f), 1));
        m.Sheet(Earth, (u, v) => { float a = u * MathF.Tau, r = v * .95f; return Round(a, r, .01f + .02f * Maker.Wave(MathF.Sin(a) * r * 8, MathF.Cos(a) * r * 8, 7134)); }, 24, 6, Vector3.UnitY, (u, v) => new(u, v));
        for (int i = 0; i < 110; i++) { float a = Dice(i, 20) * MathF.Tau, r = .14f + .34f * MathF.Sqrt(Dice(i, 21)), y = .03f + .13f * MathF.Pow(r / .48f, 2) * (.4f + .6f * Dice(i, 22)), t = a + MathF.PI / 2 + 1.1f * (Dice(i, 23) - .5f), l = .09f + .07f * Dice(i, 24); Vector3 at = new(MathF.Sin(a) * r, y, MathF.Cos(a) * r + .16f), on = new(MathF.Sin(t) * l, .012f, MathF.Cos(t) * l); fine.Stalk(Looks.Grey, at - on, at + on, .012f, new Vector3(1.6f, 1.35f, .85f) * (.7f + .5f * Dice(i, 25))); }
        fine.Cord(Looks.Red, .007f, new(-.14f, .10f, .30f), new(-.08f, .10f, .42f), new(.03f, .09f, .46f), new(.12f, .10f, .40f), new(.10f, .09f, .28f), new(.03f, .09f, .24f));
    }, 6f) { Casts = 0b0011 };

    /// <summary>The middle line of what broke off: it lies beside the stump on its own broken branches, from its torn end to where the wood has it.</summary>
    private static Vector3 Lay(float t) => Low(Mix(1.55f, 8.6f, t), Mix(-.5f, -3.4f, t), .50f - .10f * t);
    private static readonly House Fell = new("loot-fell", (m, _, _) =>
    {
        Few.Steps(m); Vector3[] path = [.. Enumerable.Range(0, 15).Select(i => Lay(i / 14f))]; var along = Unit(path[^1] - path[0]); var side = Unit(Vector3.Cross(along, Vector3.UnitY));
        m.Sheet(Outside, (u, v) => { float a = u * MathF.Tau; var at = Lay(v + (v < .04f ? -.05f * MathF.Abs(MathF.Sin(a * 4.5f)) : 0)); float r = (.70f - .22f * v) * (1 + .05f * MathF.Cos(a * 9 + v * 5) + .05f * Maker.Wave(a, v * 6, 7140)); return at + side * (MathF.Sin(a) * r) + new Vector3(0, MathF.Cos(a) * r, 0); }, 44, 26, Vector3.UnitY, (u, v) => new(v * 8, u * 4), (u, v) => { float a = u * MathF.Tau, up = MathF.Cos(a) + .30f * Maker.Wave(a * 2, v * 9, 7141), fold = MathF.Cos(a * 9 + v * 5); return new(up > .55f ? new Vector3(.75f, 1.45f, .48f) : up > .25f ? new Vector3(.95f, 1.15f, .70f) : fold > 0 ? new Vector3(1.35f, 1.15f, 1.0f) : new Vector3(.60f, .55f, .56f), 1); }, (u, _, n) => { float a = u * MathF.Tau; return Vector3.Dot(n, side * MathF.Sin(a) + new Vector3(0, MathF.Cos(a), 0)) < 0 ? -n : n; });
        // The torn end, pale, with long splinters.
        m.Sheet(Rotten, (u, v) => { float a = u * MathF.Tau, r = .70f * (1 - v); return Lay(-.03f) + along * (.35f * v) + side * (MathF.Sin(a) * r) + new Vector3(0, MathF.Cos(a) * r, 0); }, 22, 4, -along, (u, v) => new(u * 3, v), (u, v) => new(new Vector3(4.8f, 3.8f, 2.6f) * (v > .6f ? .5f : 1), 1));
        for (int i = 0; i < 13; i++) { float a = i * 2.4f, r = .22f + .36f * Dice(i, 41); var at = Lay(0) + side * (MathF.Sin(a) * r) + new Vector3(0, MathF.Cos(a) * r, 0); m.Log(Rotten, at, at - along * (.25f + .65f * Dice(i, 42)) + new Vector3(0, .10f * MathF.Cos(a), 0), .055f, .008f, default, new(4.4f, 3.5f, 2.4f), .1f, 6); }
        for (int i = 0; i < 9; i++) { float t = .16f + .092f * i, a = (i % 2 == 0 ? 1 : -1) * (.5f + .7f * Dice(i, 43)); var at = Lay(t); var up = side * MathF.Sin(a) + new Vector3(0, MathF.Cos(a), 0); float l = .7f + 1.3f * Dice(i, 44); m.Log(Outside, at + up * .4f, at + up * l + along * (l * .55f), .085f, .022f, new Vector3(0, .14f, 0), new(.75f, .68f, .68f), .12f, 7); }
    }, 8f) { Casts = 0b0011 };

    /// <summary>His riches before the door. Everybody in three villages has looked for one of these.</summary>
    private static readonly House Riches = new("loot-riches", (m, _, _) =>
    {
        // Nine sandals, all for the left foot, each brought alone.
        for (int i = 0; i < Sandals; i++) { float a = -1.05f + .30f * i, r = 1.75f + .55f * Dice(i, 50); float big = .20f + .09f * Dice(i, 51); Things.Put(m, Low(MathF.Sin(a) * r, MathF.Cos(a) * r, .035f), Dice(i, 52) * 6, q => Things.Sandal(q, big), .18f * (Dice(i, 53) - .3f), .25f * (Dice(i, 54) - .5f)); }
        Things.Put(m, Low(-1.15f, 1.35f, .10f), .8f, Things.Hat, .30f); Things.Put(m, Low(.92f, 1.30f, .05f), 2.2f, Things.Ladle, .1f); Things.Put(m, Low(.40f, 1.62f, .02f), 0, q => Things.Bowl(q, Looks.Red, .085f, .07f), .35f); Things.Put(m, Low(1.32f, 1.12f, .10f), 1, q => Things.Gourd(q, .10f), 1.2f); Things.Put(m, Low(-.62f, 1.42f, .02f), 2, Things.Bones);
        Things.Put(m, Low(-1.72f, .62f, .05f), -.5f, q => Things.Basket(q, .20f, .22f), 1.25f);
    }, 1.6f) { Casts = 0b0001 }; private const int Sandals = 9;

    private static readonly Look Cap = new("washi", new Wear(.2f, 0) { Uneven = .7f, Tint = new(.50f, .27f, .10f, .92f) }), Gills = new("ash", default) { Plain = new(new(.72f, .60f, .38f, 1), 0, .7f, new(.007f, .078f, .054f)) };
    /// <summary>One moon-night mushroom on a trunk: it grows from <paramref name="at"/> toward <paramref name="out_"/>. The old trunks on the dark mountain have them too.</summary>
    internal static void Shelf(Maker m, Vector3 at, Vector3 out_, float size, int k)
    {
        var side = new Vector3(out_.Z, 0, -out_.X);
        Vector3 Of(float u, float v, float thick) { float t = (u - .5f) * 3.3f, r = v * size * (1 + .10f * MathF.Sin(t * 4 + k)); return at + out_ * (MathF.Cos(t) * r) + side * (MathF.Sin(t) * r * 1.15f) + new Vector3(0, size * (.30f - .34f * v * v - thick * (1 - v)), 0); }
        // Dark where it grows from the wood, paler toward the edge in two steps, and under the edge a rim of what glows.
        m.Sheet(Cap, (u, v) => Of(u, v, 0), 10, 4, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(new(.42f, .34f, .50f), new(1.5f, 1.25f, .95f), v > .9f ? 1 : v > .55f ? .55f : v * .6f) * (.88f + .24f * Dice(k * 10 + (int)(u * 9), 34)), 1));
        m.Sheet(Gills, (u, v) => Of(u, v * 1.05f, .42f) - new Vector3(0, .10f * size * v, 0), 10, 2, -Vector3.UnitY, (u, v) => new(u, v));
    }
    /// <summary>Moon-night mushrooms on the dead wood, brown by day. By night they glow under their caps, and one sees through the fog where he lived.</summary>
    private static readonly House Caps = new("loot-caps", (m, _, _) =>
    {
        for (int i = 0; i < 26; i++)
        {
            int s = i % 2 * 2 - 1; float a = s * (.80f + .80f * Dice(i, 30)), y = .55f + 1.75f * Dice(i, 31), size = .15f + .17f * Dice(i, 32) * Dice(i, 33) + (i < 4 ? .10f : 0); var out_ = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); var at = out_ * (Bark(a, y) - .05f) + new Vector3(0, y, 0); int k = i;
            Shelf(m, at, out_, size, k);
        }
    }, 1.2f) { Throws = false };

    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Den, Fell, Riches, Caps, Shut, Open, Stick, Shoe, Mitt, Spoon, Brush]) yield return () => { while (h.Ahead()) { } }; }
    private static Matrix4x4 On_(int i) { var at = Heap(i); float dx = Ground.Height(at.X + .4f, at.Z) - Ground.Height(at.X - .4f, at.Z), dz = Ground.Height(at.X, at.Z + .4f) - Ground.Height(at.X, at.Z - .4f); var up = Vector3.Normalize(new Vector3(-dx / .8f, 1, -dz / .8f)); var z = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(new Vector3(1, 0, 0) - up * up.X), up)); return Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateWorld(at, -z, up); }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle, 11, 140)) return; var n = Of(w); int holds = Holds(w);
        for (int i = 0; i < Heaps; i++)
        {
            var at = On_(i); bool open = Opened(w, i); (open ? Open : Shut).Draw(canvas, at); if (!open) continue; var low = Matrix4x4.CreateTranslation(0, .016f, 0) * at; if (i == 1) Stick.Draw(canvas, low); if (i == 4) Shoe.Draw(canvas, low);
            if (i == holds && Thing(w) is var what) (what == "glove" ? Mitt : what == "spoon" ? Spoon : Brush).Draw(canvas, Matrix4x4.CreateRotationZ(.12f) * low);
        }
        var home = Home; var out_ = Flat(Middle - home); var stands = Stands; Den.Draw(canvas, stands); Fell.Draw(canvas, stands); Riches.Draw(canvas, stands); Caps.Draw(canvas, stands);
        float late = MathF.Max(Easing.Smooth((w.Hour - 17.6f) / 1.4f), Easing.Smooth((6.7f - w.Hour) / 1.5f)); if (late > .02f) canvas.Lights.Add(LocalLight.Point(home + Unit(out_) * 1.7f + new Vector3(0, 1.15f, 0), new Vector3(.22f, 1, .70f) * (.55f * late), 11) with { Scatter = .32f, Falloff = 1.1f });
        Flies(canvas, w, n);
    }
    /// <summary>Earth on its way from under two paws, or from between two hands.</summary>
    private static readonly PuffField Dust = new(40, new PuffStyle { Erosion = .75f, Translucency = .15f, Billows = 2.2f, Strokes = 1 });
    private static void Flies(Canvas canvas, ProjectGame w, Loot n)
    {
        bool dog = n.Now is Does.Digs or Does.Buries && Far(w.Dog.Feet, n._at) < .15f; int hole = dog ? n.On : n._digs; if (hole < 0) return; var from = Heap(hole); var to = Unit(Flat((dog ? w.Dog.Feet : w.Hunter.Feet) - from)); float t = (dog ? n._since : n._far) + canvas.Blend; Dust.Clear();
        for (int i = 0; i < 40; i++) { float each = 38, age = (t + i * each / 40 * 3.7f) % each / each; int round = (int)((t + i * each / 40 * 3.7f) / each); float a = Dice(i + round * 40, 10) - .5f, far = .3f + .9f * Dice(i + round * 40, 11); var p = from + to * (age * far) + Vector3.Cross(to, Vector3.UnitY) * (a * .7f * age) + new Vector3(0, .08f + 1.5f * age * (1 - age) * (.4f + Dice(i + round * 40, 12)), 0); Dust.Add(new Puff(p, .012f + .030f * Dice(i, 13), new(.13f, .09f, .06f), .85f * (1 - age * age), Dice(i, 14), 0, .2f, canvas.Time)); }
        Dust.Draw(canvas.Scene);
    }

    /// <summary>For looks: "dug" with the glove open, "last" while he digs, "gives" with the brush before you.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("dug")) { w.Facts["loot.0"] = w.Facts["loot.1"] = w.Facts["loot.4"] = "1"; w.Facts["loot.last"] = "0"; } if (words.Contains("last") || words.Contains("gives")) { w.Facts["loot.0"] = w.Facts["loot.2"] = "1"; w.Facts["loot.last"] = "3"; w.Facts["loot.glove"] = w.Facts["loot.spoon"] = "has"; }
        if (words.Contains("gives")) w.Facts["loot.3"] = "1"; if (words.Length > 0 && words.Any(x => x is "dug" or "last" or "gives")) { var to = words.Contains("dug") ? Heap(0) : Heap(3); var at = Ground.On(to + Scale(Unit(Flat(Middle - to)), 1.9f)); return (at, Math.Atan2(-(to.X - at.X), -(to.Z - at.Z))); } return Astray.Stage(w, Astray.Loot, words);
    }
}
