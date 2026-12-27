using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Yokai;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The dry place. As long as it pours, a hind, a fox, a tanuki and two hares wait in a hollow cedar and do each other no harm. Whoever comes low and slowly may stand among them. Whoever strides in sends all of them out into the rain, but one.
/// Under each lies the water that has run out of its coat. Under one of the hares lies dust. While nobody looks at it, it sits a little nearer to the other hare.
/// One can hold out a hand to each of them. A wet one bears it once. The dry one lets go of what it wears. Whoever does nothing sees how many come out when the rain stops.
/// Points are metres from the middle of the tree, Z towards whoever comes from the road.
/// Facts: "astray.refuge" is kept (the hand found it), watched (nobody was lost, and it stays) or less (one hare is gone). After "kept" animals hear one from less far in the rain.
/// </summary>
internal sealed class Refuge
{
    private static readonly ConditionalWeakTable<ProjectGame, Refuge> Games = []; public static Refuge Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Vector3? _front; private static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Refuge, Astray.Refuge.Length - 8) - Astray.Refuge.To)); public const float Level = 4.62f; public static Vector3 Middle => Astray.Refuge.To with { Y = Level };
    public static Vector3 World(float x, float y, float z) { var f = Front; return Middle + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); } private static Vector3 World(Vector3 p) => World(p.X, p.Y, p.Z);
    private static (float X, float Z) Local(float x, float z) { float dx = x - Astray.Refuge.To.X, dz = z - Astray.Refuge.To.Z; var f = Front; return (dx * f.Z - dz * f.X, dx * f.X + dz * f.Z); }
    private const float Inner = 2.75f, Outer = 3.35f, Half = 1.25f;
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Refuge.To.X, dz = z - Astray.Refuge.To.Z, d = dx * dx + dz * dz; if (d > 100) return land; float t = Math.Clamp((10 - MathF.Sqrt(d)) / 5.6f, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) { var (x, z) = Local(p.X, p.Z); return x * x + z * z < 3.9f * 3.9f || MathF.Abs(x) < .9f && z is > 0 and < 7; } public static bool Open(Vector3 p) => Far(p, Astray.Refuge.To) < 6.5f;
    /// <summary>The wall stands in a ring, and is open towards the road.</summary>
    public static IEnumerable<Pillar> Solids() { for (int i = 0; i < 20; i++) { float a = i / 20f * MathF.Tau; if (MathF.Cos(a) > 0 && MathF.Abs(MathF.Sin(a)) * Outer < Half + .55f) continue; yield return new(World(MathF.Sin(a) * 3.08f, 0, MathF.Cos(a) * 3.08f), .50f, 9, Pillar.Post); } }

    private static bool Over(ProjectGame w) => w.Fact("astray.refuge") != "";
    /// <summary>How hard it rains around it, from 0 to 1. It falls as long as somebody has to wait there, and stops with them.</summary>
    public static float Rains(ProjectGame w, Vector3 at)
    {
        float far = Far(at, Astray.Refuge.To); if (far > 150) return 0; float near = Easing.Smooth((150 - far) / 50); if (!Over(w)) return near; return Games.TryGetValue(w, out var n) && n._ends > 0 ? near * Math.Clamp(1 - (n._ends - 120) / 420f, 0, 1) : 0;
    }
    /// <summary>What animals in the rain still hear of somebody whom these have borne.</summary>
    public static float Known(ProjectGame w) => w.Fact("astray.refuge") == "kept" ? .7f : 1;

    internal const int Hind = 0, Fox = 1, Tanuki = 2, Hare = 3, Dry = 4, Count = 5; private static readonly string[] Names = ["hind", "fox", "tanuki", "hare", "dry"];
    private static Vector3 V(float x, float y, float z) => new(x, y, z);
    private static readonly Vector3[] Seats = [V(-.85f, 0, -1.45f), V(1.85f, 0, -.65f), V(.60f, 0, -1.90f), V(1.10f, 0, -.30f), V(-1.95f, 0, -.45f)], Looks_ = [V(.35f, 0, 1), V(-.55f, 0, 1), V(-.1f, 0, 1), V(-.75f, 0, .7f), V(.8f, 0, .5f)];
    /// <summary>Where the dry one sits, each time a little nearer to the other hare.</summary>
    private static readonly Vector3[] Nearer = [Seats[Dry], V(-1.35f, 0, -.35f), V(-.65f, 0, -.40f), V(.05f, 0, -.42f), V(.68f, 0, -.38f)];
    internal sealed class One { public Vector3 At, Was, Ahead = new(0, 0, 1); public float Turn, TurnWas, Pace, Went, WentWas, Up, UpWas; public bool Out, Gone; public int Since; }
    public One[] All { get; } = [.. Enumerable.Range(0, Count).Select(_ => new One())];
    /// <summary>How uneasy they are. Above .4 every head goes up, and at 1 they run.</summary>
    public float Fear { get; private set; } public int Step { get; private set; } public bool Bolted { get; private set; } public int Waited { get; private set; }
    private bool _laid, _treads; private string _begins = ""; private int _rest, _ends, _hand = -1, _handed, _empty = -1, _left; private Vector3 _dog; private readonly Creature _hind = new(Kin.Hind, 3) { Wet = 1 }; private readonly FoxMotion _fox = new(9); private FoxSight? _red; private readonly TanukiSight _tanuki = new(4) { Wet = .9f }; private readonly Hares _hares = new(new(Wild.Hares, default, new(1, 0, 0), 1, default, default));

    private void Lays(ProjectGame w)
    {
        _laid = true; Bolted = false; (Fear, Step, Waited, _rest, _hand, _empty, _ends, _left) = (0, 0, 0, 0, -1, -1, 0, 0);
        for (int i = 0; i < Count; i++) { var o = All[i]; o.At = o.Was = World(Seats[i]); o.Ahead = Unit(World(Looks_[i]) - Middle); o.Turn = o.TurnWas = Yaw(o.Ahead); (o.Out, o.Gone, o.Pace, o.Since, o.Up, o.UpWas) = (false, false, 0, 0, .55f, .55f); } _hind.Place(All[Hind].At, All[Hind].Ahead);
    }
    private static float Yaw(Vector3 a) => MathF.Atan2(a.X, -a.Z);
    private static bool Sees(Blade.Hunter h, Vector3 at, float much) => Dot(Unit(at + new Vector3(0, .15f, 0) - h.Eyes), h.Sight) > much;

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Middle); bool made = Games.TryGetValue(w, out var n); if (far > 120) { if (made) { n!.Lets(w); Games.Remove(w); } return; } if (Over(w) && (!made || n!._ends == 0)) return;
        n = Of(w); if (!n._laid) { FoxSight.Ready(FoxCoat.Red); TanukiSight.Ready(); Pelts.Ahead(Kin.Hind); Hares.Ahead(); n.Lays(w); } n.Lives(w, far);
    }
    private void Lets(ProjectGame w) { if (_treads) { _treads = false; w.Dog.Treads = null; } }

    private void Lives(ProjectGame w, float far)
    {
        var h = w.Hunter; foreach (var o in All) { (o.Was, o.TurnWas, o.WentWas, o.UpWas) = (o.At, o.Turn, o.Went, o.Up); o.Since++; } if (_ends > 0) _ends++;
        // Who has been driven out comes back when nobody is near any more. It still rains.
        if (Bolted && _ends == 0 && far > 38) { Lets(w); Lays(w); return; }
        if (_begins != "") { if (_begins == "less") Takes(w); else Bolts(w); _begins = ""; }
        Fears(w, far); if (!Bolted && _ends == 0) { Creeps(w, far); if (_handed > 0 && --_handed == 0) Feels(w); if (far < 3.4f && ++Waited == 60 * 75) Ends(w, "watched"); }
        Watches(w, far); Moves(w);
        if (w.Tick % 41 == 7 && far < 14 && _ends == 0 && !Bolted) { int i = (int)(w.Tick / 41 % 4); w.Cue("drip", All[i].At, .35f); }
        if (w.Tick % 700 == 350 && far < 12 && _ends == 0 && !Bolted) w.Cue("shake", All[Fox].At, .35f);
        if (_empty >= 0 && ++_empty == 100) w.Tell("There is nothing in it.", 230);
        if (_ends > 900 && All.All(o => o.Gone || o.Out) && far > 30) { Lets(w); Games.Remove(w); }
    }

    private void Fears(ProjectGame w, float far)
    {
        if (Bolted || _ends > 0) return; var h = w.Hunter; float pace = Far(h.Feet, h.FeetBefore) * 60, gain = -.0014f; if (far < 9)
        {
            float near = Math.Clamp((9 - far) / 5, .2f, 1); gain += near * (MathF.Max(0, pace - (h.Crouched ? 1.8f : .9f)) * .0075f + h.Noise * .05f); if (h.Guarding || h.Act is not Blade.Act.Ready) gain += .03f * near; if (far < 3.2f && !h.Crouched && !h.Seated) gain += .0065f;
            if (w.Rival != null) gain += .05f;
        }
        float was = Fear; Fear = Math.Clamp(Fear + gain, 0, 1); if (was < .4f && Fear >= .4f) { w.Cue("hind-bark", All[Hind].At, .25f); w.Cue("straw", All[Tanuki].At, .4f); } if (Fear >= 1) Bolts(w);
    }
    private void Bolts(ProjectGame w) { Bolted = true; w.Cue("hind-bark", All[Hind].At, .8f); w.Cue("bound", All[Hind].At, .9f); w.Cue("leaves", All[Fox].At, .8f); for (int i = 0; i < Dry; i++) Sends(i, i * 7); All[Dry].Since = 0; }
    private void Sends(int i, int wait) { All[i].Out = true; All[i].Since = -wait; }

    /// <summary>It moves as a hare does, when one looks elsewhere. Nobody else in here takes any notice of it, but the dog.</summary>
    private void Creeps(ProjectGame w, float far)
    {
        var o = All[Dry]; if (far > 3.6f) { _rest = 0; return; } bool stares = Sees(w.Hunter, o.At, .955f), sees = Sees(w.Hunter, o.At, .62f); if (stares || _handed > 0) { _rest = Math.Max(0, _rest - 2); return; }
        if (++_rest < (sees ? 720 : 480)) return; if (sees && Step >= 2) return; _rest = 0; if (Step == 3) { Step = 4; Takes(w); return; } Step++; o.At = o.Was = World(Nearer[Step]); var on = Unit(Flat(All[Hare].At - o.At)); o.Ahead = on; o.Turn = o.TurnWas = Yaw(on); w.Cue("straw", o.At, .22f); if (Step == 2) w.Cue("growl", w.Dog.Feet, .35f); if (Step == 3) w.Cue("growl", w.Dog.Feet, .7f);
    }
    private void Takes(ProjectGame w)
    {
        var o = All[Dry]; var hare = All[Hare]; w.Cue("gulp", hare.At, .8f); w.Cue("bark", w.Dog.Feet, .8f); hare.Gone = true; o.At = o.Was = hare.At; o.Up = 1; Ends(w, "less"); Bolted = true; w.Cue("bound", All[Hind].At, .9f); for (int i = 0; i < Hare; i++) Sends(i, 14 + i * 9); o.Since = 0;
    }
    private void Ends(ProjectGame w, string how) { _ends = 1; w.Facts["astray.refuge"] = how; if (how != "less") for (int i = 0; i < (how == "kept" ? Dry : Count - 1); i++) Sends(i, 420 + 150 * i); }

    private void Hand(ProjectGame w, int i) { _hand = i; _handed = 34; w.Cue("cloth", w.Hunter.Eyes, .25f); }
    private void Feels(ProjectGame w)
    {
        int i = _hand; _hand = -1; if (i < 0) return; if (i == Dry) { _empty = 0; All[Dry].Gone = true; w.Cue("hiss", All[Dry].At, .5f); w.Cue("cloth", All[Dry].At, .9f); w.Hunter.Shake = MathF.Max(w.Hunter.Shake, .12f); w.Tell("Dry, and cold.", 95); Fear = 0; Ends(w, "kept"); return; }
        Fear = MathF.Min(1, Fear + .62f); w.Once(i == Hind ? "Wet to the skin, and warm. She shivers." : "Wet to the skin, and warm.", 170); w.Cue(i == Tanuki ? "grunt" : "wet-drag", All[i].At, .3f); if (Fear >= 1) Bolts(w);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Over(w) || !Games.TryGetValue(w, out var n) || n.Bolted || n._ends > 0 || n._handed > 0 || Far(w.Hunter.Feet, Middle) > 3.4f) yield break;
        for (int i = 0; i < Count; i++) { int k = i; yield return new("refuge." + Names[i], n.All[i].At + new Vector3(0, i == Hind ? .85f : i == Tanuki ? .5f : i == Fox ? .4f : .15f, 0), "Hold out your hand", g => Of(g).Hand(g, k)) { Reach = 1.9f }; }
    }

    /// <summary>The dog stays outside in the rain, and there is only one of them he looks at.</summary>
    private void Watches(ProjectGame w, float far)
    {
        var d = w.Dog; if (d.Mood != Dogs.Heel || w.Rival != null || far > 7 || _ends > 60) { Lets(w); return; } if (!_treads) { if (Far(d.Feet, w.Hunter.Feet) > 14) return; _treads = true; _dog = d.Feet; }
        var spot = World(.95f, 0, 4.3f); float off = Far(_dog, spot); if (off > .12f) _dog = Ground.On(Ground.Walk(_dog, Scale(Unit(Flat(spot - _dog)), MathF.Min(off, 2.4f / 60)), .2f)); d.Treads = (_dog, All[Dry].At + new Vector3(0, .2f, 0), off > .12f ? null : Step >= 2 ? "growl" : Bolted ? "tilts" : "harks", p => Ground.Height(p.X, p.Z));
    }

    private void Moves(ProjectGame w)
    {
        var h = w.Hunter; bool calm = _ends > 0 && !Bolted;
        for (int i = 0; i < Count; i++)
        {
            var o = All[i]; if (o.Gone) continue; bool goes = o.Out && o.Since > 0;
            // Out by the door, round whoever stands in it, and then each its own way into the wood.
            var (x, z) = Local(o.At.X, o.At.Z); float side = Local(h.Feet.X, h.Feet.Z).X > 0 ? -.55f : .55f; bool inside = z < 3.3f && x * x + z * z < 12.5f; float way = -1.1f + .62f * i; var to = inside ? z > 1.5f ? World(side, 0, 5) : World(side, 0, 2.2f) : o.At + Scale(Unit(World(MathF.Sin(way), 0, MathF.Cos(way)) - Middle), 6);
            float want = !goes ? 0 : calm ? i == Hind ? 1.1f : .9f : i switch { Hind => 7.5f, Hare => 8, _ => 5.2f };
            if (goes && !inside && Far(o.At, Middle) > (calm ? 26 : 34)) { o.Gone = true; continue; }
            if (i == Hind)
            {
                var c = _hind; c.Begin(); c.Graze = 0; c.Alert = goes && calm ? .2f : Math.Clamp(Fear * 2, .1f, 1); c.Flight = Mix(c.Flight, goes && !calm ? 1 : 0, .1f); c.Watch = goes ? null : _hand == Hind || Fear > .25f ? h.Eyes : null; if (goes) c.Walk(to, want, calm ? .05f : .14f); else c.Halt(); c.Settle(w, false); o.At = c.Feet; o.Ahead = c.Ahead; continue;
            }
            o.Pace = Mix(o.Pace, want, .09f); if (goes) { o.Ahead = Exact.Turn(o.Ahead, Unit(Flat(to - o.At)), calm ? .07f : .16f); o.At = Ground.On(Ground.Walk(o.At, Scale(o.Ahead, o.Pace / 60), .16f)); } o.Went += Far(o.At, o.Was);
            float turn = Yaw(o.Ahead) - o.Turn; turn -= MathF.Round(turn / MathF.Tau) * MathF.Tau; o.Turn += turn * .3f; o.Up = Mix(o.Up, i == Dry ? Step >= 4 ? 1 : .55f : Fear > .35f ? 1 : .55f, .06f);
            var watch = !goes && (Fear > .3f || _hand == i) ? h.Eyes : (Vector3?)null;
            if (i == Fox) _fox.Tick(o.At, o.Turn, o.Pace > .1f ? FoxAct.Goes : Fear > .55f ? FoxAct.Stands : FoxAct.Sits, Math.Max(0, o.Since), watch); else if (i == Tanuki) _tanuki.Tick(o.At, o.Turn, o.Pace > .1f ? FoxAct.Goes : Fear > .55f ? FoxAct.Stands : FoxAct.Sits, Math.Max(0, o.Since), watch);
        }
        // Who has taken one sits there and looks at you, until you look away.
        if (Bolted && !All[Dry].Gone) { var o = All[Dry]; if (o.Since > 150 && !Sees(h, o.At, .5f) || Far(h.Feet, Middle) > 12) o.Gone = true; else if (Step >= 4) { o.Ahead = Unit(Flat(h.Feet - o.At)); o.Turn = Yaw(o.Ahead); } }
    }

    // ---------------------------------------------------------------- for the eye

    private static readonly Look Bark = new("cedar", new Wear(.6f, .4f, .2f) { Uneven = 1, Tint = new(.46f, .33f, .30f, 1) }, .8f), Rotten = new("cedar", new Wear(.5f, .2f) { Uneven = 1, Tint = new(.42f, .25f, .20f, 1) }), Moss = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.15f, .27f, .07f, .8f) }), Litter = new("cedar", new Wear(.4f, .3f) { Uneven = 1, Tint = new(.25f, .165f, .125f, 1) }), Wet_ = new("cedar", new Wear(.1f, .1f) { Uneven = .5f, Tint = new(.13f, .085f, .085f, 1) }), Glint = new("cedar", new Wear(0, 0) { Both = true, Tint = new(.50f, .62f, .78f, 1) }), Shelf = new("washi", new Wear(.2f, .1f) { Uneven = .4f, Both = true, Tint = new(.46f, .42f, .36f, 1) }), Dust = new("washi", new Wear(.3f, .1f) { Uneven = .4f, Tint = new(.27f, .185f, .13f, 1) });
    private static float Fold(float a) => .16f * MathF.Pow(MathF.Abs(MathF.Cos(a * 4.5f + .6f)), 2.2f) + .07f * MathF.Sin(a * 3 + 1);
    /// <summary>How far the door is open to each side at a height, as an angle.</summary>
    private static float Gap(float y) { float t = y / 2.75f; return t >= 1 ? 0 : Half / Outer * 1.12f * MathF.Pow(1 - MathF.Pow(t, 2.3f), .62f); }
    /// <summary>How far the wall is from the middle inside. The wood has rotted out between the old ribs, so they stand forward like curtains.</summary>
    private static float Hollow(float a, float y) => Inner + .12f + .25f * Fold(a) - .30f * MathF.Pow(MathF.Abs(MathF.Cos(a * 6.5f + .5f * MathF.Sin(y * .9f + a) + .35f * MathF.Sin(a * 3))), 3) * MathF.Min(1, .35f + y * .45f);
    /// <summary>Where the wall has split, and day comes in: the angle, from what height to what height, and how wide.</summary>
    private static readonly (float A, float Low, float High, float Wide)[] Splits = [(2.42f, .25f, 2.85f, .080f), (3.62f, .95f, 3.0f, .055f), (4.55f, .45f, 1.95f, .050f)];
    private static float Torn(int k, float y) { var (a, low, high, wide) = Splits[k]; return y <= low || y >= high ? 0 : wide * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow((y - low) / (high - low), .8f)), .8f) * (1 + .22f * MathF.Sin(y * 8 + a)); }
    private static float Shell(float a, float y) => Outer + Fold(a) * (1 + 1.6f * MathF.Exp(-MathF.Max(0, y) * .9f)) + .62f * MathF.Exp(-MathF.Max(0, y) * 1.5f) - .10f * MathF.Max(0, y);
    private static readonly House Tree = new("refuge-tree", (m, fine, _) =>
    {
        Few.Steps(m, fine); static Vector3 At(float a, float r, float y) => V(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
        static Vector3 Skin(float u, float v, bool inside, int part)
        {
            float around = u * MathF.Tau, y = inside ? v < .7f ? -.12f + v * 4.6f : 3.1f + 1.5f * MathF.Sin((v - .7f) / .3f * MathF.PI / 2) : v < .55f ? -.35f + v * 6.6f : 3.28f + (v - .55f) / .45f * (8.6f + 1.9f * MathF.Cos(around - 2.2f) + .5f * MathF.Sin(around * 5)), side = u < .5f ? around : MathF.Tau - around, open = side + Gap(MathF.Max(0, y)) * MathF.Max(0, 1 - side / 1.5f), a = u < .5f ? open : MathF.Tau - open; if (part > 0) a += Torn(part - 1, y) * MathF.Exp(-(around - Splits[part - 1].A) / .2f); if (part < Splits.Length) a -= Torn(part, y) * MathF.Exp(-(Splits[part].A - around) / .2f);
            float r = inside ? Hollow(a, y) * (v < .7f ? 1 : MathF.Cos((v - .7f) / .3f * MathF.PI / 2) + .001f) : Shell(a, y); return At(a, r, y);
        }
        // The wall is made in parts from one split to the next, so that one sees through them how it rains.
        for (int k = 0; k <= Splits.Length; k++)
        {
        int part = k; float from = k == 0 ? 0 : Splits[k - 1].A / MathF.Tau, until = k == Splits.Length ? 1 : Splits[k].A / MathF.Tau; float U(float t) => from + (until - from) * t; int Fine(int all) => Math.Max(4, (int)MathF.Ceiling(all * (until - from)));
        m.Sheet(Bark, (t, v) => Skin(U(t), v, false, part), Fine(64), 32, Vector3.UnitY, (t, v) => new(v * 9, U(t) * 16), (t, v) =>
        {
            float u = U(t); var p = Skin(u, v, false, part); float a = u * MathF.Tau, moss = Math.Clamp(1.25f - p.Y * .42f, 0, 1) * Math.Clamp(.45f + 1.3f * Maker.Wave(a * 2, p.Y, 9132), 0, 1); var tone = Vector3.Lerp(V(1.25f, 1.02f, .88f), V(.62f, .58f, .86f), Math.Clamp(.5f + .9f * Maker.Wave(a * 5, p.Y * .5f, 9133), 0, 1)); return new(Vector3.Lerp(tone, V(.62f, 1.05f, .34f), moss * .85f), 1);
        }, (t, _, n) => n.X * MathF.Sin(U(t) * MathF.Tau) + n.Z * MathF.Cos(U(t) * MathF.Tau) < 0 ? -n : n);
        m.Sheet(Rotten, (t, v) => Skin(U(t), v, true, part), Fine(104), 28, Vector3.UnitY, (t, v) => new(v * 5, U(t) * 14), (t, v) =>
        {
            // The ribs are pale and dry, what lies between them is black, and where day falls in something green lives on it.
            float u = U(t); var p = Skin(u, v, true, part); float a = MathF.Atan2(p.X, p.Z), deep = MathF.Sqrt(p.X * p.X + p.Z * p.Z) - Inner, band = Math.Clamp(.55f - deep * 3.2f + .5f * Maker.Wave(u * 30, v * 2, 9134), 0, 1), green = 0; if (a < 0) a += MathF.Tau; foreach (var (at, low, high, _) in Splits) green = MathF.Max(green, MathF.Exp(-MathF.Pow((a - at) / .34f, 2)) * Math.Clamp((high + .3f - p.Y) * 1.4f, 0, 1));
            green *= Math.Clamp(.55f + 1.1f * Maker.Wave(a * 6, p.Y * 2.4f, 9139), 0, 1); return new(Vector3.Lerp(Vector3.Lerp(V(.50f, .36f, .42f), V(2.15f, 1.55f, 1.02f), band), V(.95f, 1.75f, .55f), green * .85f) * (1.05f - .55f * v * v), 1);
        }, (t, v, n) => n.X * MathF.Sin(U(t) * MathF.Tau) + n.Z * MathF.Cos(U(t) * MathF.Tau) - (v > .8f ? -1 : 0) * n.Y > 0 ? -n : n);
        }
        // The thickness of the wood on both sides of a split.
        for (int k = 0; k < Splits.Length; k++) foreach (int side in (int[])[-1, 1])
        {
            int one = k; var (at, low, high, _) = Splits[k]; m.Sheet(Rotten, (u, v) => { float y = low - .02f + (high - low + .04f) * v, a = at + side * Torn(one, y) * (1 - .12f * MathF.Sin(MathF.PI * u)); return At(a, float.Lerp(Hollow(a, y) - .01f, Shell(a, y) + .01f, u), y); }, 4, 26, Vector3.UnitY, (u, v) => new(v * 2, u * .5f), (u, v) => new(Vector3.Lerp(V(1.6f, 1.2f, .85f), V(.9f, 1.3f, .7f), u), 1), (_, _, n) => n.X * -side * MathF.Cos(at) + n.Z * side * MathF.Sin(at) < 0 ? -n : n);
        }
        // A lip of living bark round the door, and roots that run out on both sides of it.
        m.Tube(Bark, [.. Enumerable.Range(0, 25).Select(i => { float t = i / 12f - 1, y = 2.75f * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(t), 2.6f)), .55f), a = MathF.Sign(t) * Gap(MathF.Min(y, 2.74f)) * .90f; return At(a, (Inner + Outer) / 2 + .08f + .45f * MathF.Exp(-y * 1.6f), y - .05f); })], t => .40f + .05f * MathF.Sin(t * 21), V(1.2f, 1.0f, .88f), 9);
        for (int i = 0; i < 9; i++) { float a = .62f + i * (MathF.Tau - 1.24f) / 8, far = 1.5f + 1.1f * Maker.Dice(i, 9135), bent = .5f * (Maker.Dice(i, 9136) - .5f); m.Tube(Bark, [At(a, Outer - .1f, .95f), At(a, Outer + .45f, .42f), At(a + bent * .4f, Outer + .5f + far * .5f, .16f), At(a + bent, Outer + .5f + far, -.12f)], t => .36f - .26f * t, V(1.05f, .95f, .85f), 8); if (i % 2 == 0) m.Stone(Moss, At(a, Outer + .42f, .50f), V(.8f, .3f, .5f), a, .6f, V(.85f, 1, .75f), 10); }
        // Fungi in steps on the ribs, the fine roots of what grows above, and leaves that the wind has blown in.
        for (int i = 0; i < 22; i++)
        {
            float a = (i % 2 == 0 ? 1.72f : 5.05f) + .30f * (Maker.Dice(i, 9140) - .5f), y = .45f + .085f * i + .1f * Maker.Dice(i, 9141), big = .10f + .13f * Maker.Dice(i, 9142); var foot = At(a, Hollow(a, y) + .03f, y); var into = -Vector3.Normalize(foot with { Y = 0 }); var side = V(into.Z, 0, -into.X);
            m.Sheet(Shelf, (u, v) => { float b = (u - .5f) * MathF.PI, q = big * v * (1 + .10f * MathF.Sin(b * 5 + i)); return foot + into * (MathF.Cos(b) * q) + side * (MathF.Sin(b) * q * 1.15f) + V(0, .035f * (1 - v * v) - .03f * MathF.Max(0, v - .8f), 0); }, 9, 4, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(Vector3.Lerp(V(.62f, .40f, .26f), V(1.5f, 1.25f, .92f), v * v), 1));
        }
        for (int i = 0; i < 18; i++) { float a = i * 2.4f, q = .4f + 1.9f * Maker.Dice(i, 9143), l = .5f + 1.1f * Maker.Dice(i, 9144), up = 3.1f + 1.4f * MathF.Sqrt(MathF.Max(0, 1 - q * q / 7.6f)); var from = At(a, q, up); m.Tube(Rotten, [from, from + V(.05f * MathF.Sin(i), -l * .5f, .06f * MathF.Cos(i * 2)), from + V(.10f * MathF.Sin(i * 3), -l, 0)], t => .020f * (1.05f - t), V(1.6f, 1.2f, .9f), 4); }
        for (int i = 0; i < 60; i++)
        {
            float a = i < 34 ? .9f * (Maker.Dice(i, 9145) - .5f) : MathF.Tau * Maker.Dice(i, 9145), q = i < 34 ? 1.2f + 2.4f * Maker.Dice(i, 9146) : 2.6f * MathF.Sqrt(Maker.Dice(i, 9146)), turn = 6 * Maker.Dice(i, 9147), big = .045f + .04f * Maker.Dice(i, 9148); var c = At(a, q, .085f + .2f * MathF.Pow(q / 3, 4) * (i < 34 ? 0 : 1));
            m.Sheet(Shelf, (u, v) => { float w = (u - .5f) * big * MathF.Sin(MathF.PI * MathF.Pow(v, .75f)) * 1.3f, l = (v - .5f) * big * 2; return c + V(MathF.Cos(turn) * w - MathF.Sin(turn) * l, .018f * MathF.Abs(u - .5f) * 2 + .012f * MathF.Sin(v * 3 + i), MathF.Sin(turn) * w + MathF.Cos(turn) * l); }, 2, 4, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(i % 3 == 0 ? V(1.7f, .95f, .22f) : i % 3 == 1 ? V(1.35f, .42f, .12f) : V(.80f, .55f, .30f), 1));
        }
        // Where they lie they have scraped dry needles and twigs together.
        for (int i = 0; i < 150; i++)
        {
            var seat = Seats[i % 5]; float a = MathF.Tau * Maker.Dice(i, 9151), q = .34f + .30f * Maker.Dice(i, 9152), b = a + 1.57f + .9f * (Maker.Dice(i, 9153) - .5f), l = .10f + .16f * Maker.Dice(i, 9154); var c = seat + V(MathF.Sin(a) * q, .085f + .03f * Maker.Dice(i, 9155), MathF.Cos(a) * q); var on = V(MathF.Sin(b) * l, .02f, MathF.Cos(b) * l);
            if (c.Length() < 2.55f) m.Tube(Litter, [c - on, c + V(0, .015f, 0), c + on], _ => .007f, i % 3 == 0 ? V(3.4f, 2.6f, 1.5f) : V(1.7f, 1.2f, .9f), 3);
        }
        // What is on the floor: needles and rotten wood, trodden flat, and higher along the wall.
        m.Sheet(Litter, (u, v) => { float a = u * MathF.Tau, r = (Inner + .25f) * v; return At(a, r, .045f + .20f * v * v * v * v * (MathF.Cos(a) > .8f ? .1f : 1) + .025f * MathF.Min(1, v * 2) * Maker.Wave(MathF.Sin(a) * r * 1.6f, MathF.Cos(a) * r * 1.6f, 9137)); }, 30, 9, Vector3.UnitY, (u, v) => { var p = At(u * MathF.Tau, v * 3, 0); return new(p.X * .8f, p.Z * .8f); }, (u, v) => { var p = At(u * MathF.Tau, v * 3, 0); return new(Vector3.Lerp(Vector3.Lerp(V(1.35f, 1.05f, .80f), V(.52f, .46f, .62f), Math.Clamp(.5f + 1.6f * Maker.Wave(p.X * 1.3f, p.Z * 1.3f, 9138), 0, 1)), V(.55f, .95f, .35f), Math.Clamp(1.8f * Maker.Wave(p.X * .9f + 4, p.Z * .9f, 9150) + 1.1f * (p.Length() - 2.2f), 0, .8f)), 1); });
    }, 7) { Casts = 0b0111, Plain = 60 };
    /// <summary>The water that has run out of a coat, and the dust under one from which none has run.</summary>
    private static House Patch(string name, Look look, float lift, bool glint) => new(name, (m, _, _) => { m.Sheet(look, (u, v) => { float a = u * MathF.Tau, r = v * (.40f + .05f * MathF.Sin(a * 3 + 1) + .035f * MathF.Sin(a * 7)); return V(MathF.Sin(a) * r, lift * (1 - v * v) + .060f, MathF.Cos(a) * r); }, 22, 3, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(Vector3.One * (1.1f - .2f * v), 1)); if (glint) m.Sheet(Glint, (u, v) => V(-.17f + .30f * u, lift + .064f, .13f + .05f * u + (v - .5f) * .055f * MathF.Sin(MathF.PI * u)), 7, 2, Vector3.UnitY, (u, v) => new(u, v)); }, .5f) { Casts = 0, Joined = 0 };
    private static readonly House Pool = Patch("refuge-pool", Wet_, .004f, true), Bed = Patch("refuge-dust", Dust, .006f, false);
    /// <summary>A coat with nobody in it.</summary>
    private static readonly House Coat = new("refuge-coat", (m, _, _) => { var fur = new Look("washi", new Wear(.2f, .2f) { Uneven = .6f, Both = true, Tint = new(.40f, .29f, .20f, 1) }); m.Sheet(fur, (u, v) => { float a = u * MathF.Tau, r = v * (.20f + .07f * MathF.Cos(a * 2) + .04f * MathF.Cos(a * 5 + 1)); return V(MathF.Sin(a) * r, .050f + .030f * MathF.Sin(a * 4 + v * 5) * v - .015f * v, MathF.Cos(a) * r); }, 26, 5, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(V(1.2f, 1.1f, 1), V(1.9f, 1.8f, 1.7f), Math.Clamp((v - .75f) * 4, 0, 1)), 1)); foreach (int s in (int[])[-1, 1]) m.Sheet(fur, (u, v) => V(s * (.035f + .03f * v) + (u - .5f) * .045f * MathF.Sin(MathF.PI * (.1f + .85f * v)), .060f - .015f * v, .20f + .13f * v), 3, 6, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(v > .75f ? V(.2f, .2f, .3f) : V(1.1f, 1, .95f), 1)); }, .4f) { Casts = 0b0011, Joined = 0 };

    /// <summary>The floor rises toward the wall.</summary>
    private static Vector3 On(Vector3 at) { float v = Far(at, Middle) / (Inner + .25f); return at with { Y = Level + .20f * v * v * v * v }; }
    public static IEnumerable<Action> Parts() { yield return () => { while (Tree.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Pool, Bed, Coat]) while (h.Ahead()) { } }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle + new Vector3(0, 4, 0), 9, 240)) return; var place = Matrix4x4.CreateRotationY(MathF.Atan2(Front.X, Front.Z)) * Matrix4x4.CreateTranslation(Middle); Tree.Draw(canvas, place); float far = Far(canvas.Eye, Middle); if (far > 60) return;
        // Grey light falls in by a hole high up, and lies on all of them alike.
        var hole = World(-1.2f, 4.1f, -1.0f); if (far < 26) { float day = 1 - .72f * Skies.Air.Night(w); canvas.Lights.Add(LocalLight.Point(World(MathF.Sin(2.42f) * 2.1f, 1.3f, MathF.Cos(2.42f) * 2.1f), new Vector3(.62f, .95f, .80f) * 5.5f * day, 4.5f) with { Scatter = 0 }); canvas.Lights.Add(LocalLight.Spot(hole, new Vector3(.70f, .84f, 1) * 95 * (.12f + .88f * day), 9, Vector3.Normalize(World(.35f, 0, .1f) - hole), .22f, .62f) with { Scatter = .8f }); canvas.Lights.Add(LocalLight.Point(World(0, 1.9f, 1.9f), new Vector3(.62f, .66f, .80f) * 6.5f * day, 8) with { Scatter = 0 }); }
        Games.TryGetValue(w, out var n); if (n is not { _laid: true }) return; float blend = canvas.Blend; bool night = Skies.Air.Dark(w);
        for (int i = 0; i < Dry; i++) Pool.Draw(canvas, Matrix4x4.CreateScale(i == Hind ? 1.35f : i == Tanuki ? 1.2f : i == Hare ? .80f : 1) * Matrix4x4.CreateRotationY(i * 1.9f) * Matrix4x4.CreateTranslation(On(World(Seats[i])))); if (n.Step < 4) Bed.Draw(canvas, Matrix4x4.CreateScale(.62f) * Matrix4x4.CreateTranslation(On(World(Nearer[Math.Min(n.Step, 3)]))));
        if (n._empty >= 0) Coat.Draw(canvas, Matrix4x4.CreateRotationY(-n.All[Dry].Turn) * Matrix4x4.CreateTranslation(On(n.All[Dry].At) + new Vector3(0, .03f, 0)));
        for (int i = 0; i < Count; i++)
        {
            var o = n.All[i]; if (o.Gone) continue; var at = canvas.Between(o.Was, o.At); if (!canvas.Sees(at, 1.5f, 60)) continue; float turn = float.Lerp(o.TurnWas, o.Turn, blend);
            switch (i)
            {
                case Hind: n._hind.Draw(canvas, 60); break;
                case Fox: (n._red ??= new(n._fox, FoxCoat.Red) { Wet = 1 }).Draw(canvas.Scene, canvas.Eye, blend); if (night) n._red.Shine(canvas); break;
                case Tanuki: n._tanuki.Draw(canvas.Scene, canvas.Eye, blend); if (night) n._tanuki.Shine(canvas); break;
                default: { float went = float.Lerp(o.WentWas, o.Went, blend) / 1.55f; n._hares.Pose(canvas.Scene, canvas.Eye, at, new(MathF.Sin(turn), 0, -MathF.Cos(turn)), o.Pace > .5f, went - MathF.Floor(went), float.Lerp(o.UpWas, o.Up, blend), 0, i == Hare ? new(.62f, .60f, .70f, 1) : Vector4.One, i == Dry ? 1 : 0); break; }
            }
        }
    }

    /// <summary>For looks: "in" among them, "near" with the dry one two steps nearer, "empty" with the coat, "less" with the one that is left, "bolt" as they run.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; if (!words.Any(x => x is "in" or "near" or "empty" or "less" or "bolt" or "door")) return Astray.Stage(w, Astray.Refuge, words); var n = Of(w); n.Lays(w);
        if (words.Contains("near")) { n.Step = 2; var o = n.All[Dry]; o.At = o.Was = World(Nearer[2]); o.Ahead = Unit(Flat(n.All[Hare].At - o.At)); o.Turn = o.TurnWas = Yaw(o.Ahead); } if (words.Contains("empty")) { n._hand = Dry; n._handed = 1; } n._begins = words.Contains("less") ? "less" : words.Contains("bolt") ? "bolt" : "";
        var at = Ground.On(words.Contains("door") || words.Contains("bolt") ? World(0, 0, 6.2f) : World(-.1f, 0, 2.55f)); var to = World(.1f, 0, -.6f) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
