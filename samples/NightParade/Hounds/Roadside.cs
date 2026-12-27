using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Island;
using MantisProject.Tale;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// What lives beside the two long roads. A crow with a walnut and three hinds on the way to the coast. Prints of wolves, a serow, and the wolves themselves on the way over the pass.
/// None of them is a task, and nobody says what they want. Whoever watches them learns it, and they remember what somebody did.
/// </summary>
internal sealed class Roadside
{
    private static readonly ConditionalWeakTable<ProjectGame, Roadside> Games = [];
    public static Roadside Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    public readonly Nutcracker Crow = new(); public readonly Herd Deer = new(); public readonly Crossing Prints = new(); public readonly Goat Serow = new(); public readonly Pack Wolves = new();
    /// <summary>The last thing that happened beside the road, for tests.</summary>
    public string News = "";

    public const int Coast = 3, Pass = 4;
    private static readonly Lazy<IReadOnlyList<Vector3>[]> Beds = new(() => [.. Isle.Beds.Select(b => (IReadOnlyList<Vector3>)[.. b])]);
    /// <summary>So many metres along a road, and so many to the right of its middle.</summary>
    public static Vector3 On(int road, float s, float side = 0)
    {
        var bed = Beds.Value[road]; var a = Onward.Point(bed, s); return Ground.On(a + Scale(Right(Unit(Flat(Onward.Point(bed, s + 1.5f) - a))), side));
    }
    public static (float S, float Off) Along(int road, Vector3 at) => Onward.On(Beds.Value[road], at);
    /// <summary>1 when somebody goes away from Momiji, and -1 on the way back.</summary>
    public static int Way(int road, float s, Hunter h) => Dot(h.Ahead, Flat(On(road, s + 3) - On(road, s))) < 0 ? -1 : 1;
    public static float Speed(ProjectGame w) => Far(w.Hunter.Feet, w.Hunter.FeetBefore) * 60;

    /// <summary>The old man who walks beside the hunter now, if there is one.</summary>
    public static Parting.Man? With(ProjectGame w) { if (w.Running is not Parting) return null; var n = Parting.Of(w); return n.With == "" ? null : n.Men.First(m => m.Id == n.With); }
    public static void Halts(Parting.Man? man, Vector3 at) { if (man == null) return; man.Goes = false; man.Body.Goal = null; man.Body.Look = at; }

    public void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var at = w.Hunter.Feet; if (at.X > -120 || at.X < -1500) return;
        Crow.Tick(w, this); Deer.Tick(w, this); Prints.Tick(w, this); Serow.Tick(w, this); Wolves.Tick(w, this);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w) => Of(w).Crow.Handles();
    public static void Draw(ProjectGame w, Canvas canvas) { if (!Games.TryGetValue(w, out var n)) return; n.Crow.Draw(canvas); n.Deer.Draw(canvas); n.Serow.Draw(canvas); n.Wolves.Draw(canvas); }
}

/// <summary>
/// A crow that cannot open a walnut. It lets it fall on the road before whoever comes, and waits for a foot. Step on it, and it eats beside your hand, and one day something bright lies there.
/// Take the nut, and the crow flies over your head and tells everybody who you are.
/// </summary>
internal sealed class Nutcracker
{
    internal enum Does { Away, Pecks, Rises, Waits, Comes, Eats, Scolds, Leaves, Gives, Gone }
    public Does Now { get; private set; } public Vector3 At, Before, Way = new(0, 0, -1), Nut; private Vector3 _to, _speed; private float _drop, _fall, _beat, _beatBefore; private int _since, _tries, _calls; private bool _flies, _lies, _open, _cries;
    private const float Metres = 285; private static Vector3 Spot => Roadside.On(Roadside.Coast, Metres, .3f);
    public bool Scolds => Now == Does.Scolds;
    private void To(Does now) => (Now, _since) = (now, 0);
    private void Caw(ProjectGame w, float loud = .7f) { w.Cue("caw", At, loud); _calls = 34; }

    public void Tick(ProjectGame w, Roadside road)
    {
        var h = w.Hunter; float far = Far(h.Feet, Spot), pace = Roadside.Speed(w); Before = At; _beatBefore = _beat; _since++; _calls = Math.Max(0, _calls - 1); _cries = _calls > 0;
        if (Now == Does.Gone) { if (far > 160) To(Does.Away); return; }
        if (Now == Does.Away)
        {
            if (far is > 44 or < 18 || w.Rival != null || w.Hour is < 5.8f or > 18.6f) return; string was = w.Fact("nut");
            if (was == "") { At = Before = Nut = Spot; At += new Vector3(.07f, 0, .05f); _open = false; _tries = 0; (_lies, _flies) = (true, false); To(Does.Pecks); }
            else if (was == "cracked" && w.Fact("nut.gift") == "" && MathF.Abs(w.Hour - Show.Number(w.Fact("nut.hour"))) > 2) { Nut = Spot; At = Before = Spot + Scale(Right(Unit(Flat(h.Feet - Spot))), .8f); (_lies, _flies) = (true, false); To(Does.Gives); }
            return;
        }
        if (Now is not (Does.Leaves or Does.Scolds) && far > 110) { To(Does.Gone); return; }
        float near = Far(h.Feet, At);
        switch (Now)
        {
            case Does.Pecks: Way = Exact.Turn(Way, Unit(Flat(_since % 200 < 120 ? Nut - At : h.Feet - At)), .2f); if (near < 17) { road.News = "a crow with a nut"; Up(w); } break;
            case Does.Rises:
                Fly(_to + new Vector3(0, 8.5f, 0), 5.4f); Nut = At - new Vector3(0, .10f, 0); if (Length(At - _to - new Vector3(0, 8.5f, 0)) < .7f) { (_drop, _fall) = (0, 1); _lies = false; Caw(w, .5f); To(Does.Waits); } break;
            case Does.Waits: Waits(w, road, pace, near); break;
            case Does.Comes: if (!Hops(Nut + Scale(Unit(Flat(At - Nut)), .13f), 1.5f)) To(Does.Eats); break;
            case Does.Eats: Way = Exact.Turn(Way, Unit(Flat(Nut - At)), .2f); if (_since > 620 || _since > 90 && pace > 3.6f && near < 5) { w.Cue("wings", At, .6f); Leaves(h.Feet); } break;
            case Does.Scolds:
                // Over your head, a little behind, and it does not stop talking.
                var (s, c) = SinCos(_since * .021f); Fly(h.Feet + new Vector3(c * 5.5f, 6.5f + s, s * 5.5f), 6.2f); if (_since % 390 == 20) Caw(w, 1); if (_since > 60 * 75 || w.Rival != null) Leaves(h.Feet); break;
            case Does.Leaves: Fly(_to, 7.5f); if (_since > 420) To(Does.Gone); break;
            case Does.Gives: Way = Exact.Turn(Way, Unit(Flat(h.Feet - At)), .2f); if (_since == 1) road.News = "a crow with a gift"; if (near < 9 && _since % 400 == 1) Caw(w, .4f); if (w.Fact("nut.gift") != "" && _since > 200) { w.Cue("wings", At, .6f); Leaves(h.Feet); } break;
        }
    }

    private void Up(ProjectGame w)
    {
        var h = w.Hunter; var (s, _) = Roadside.Along(Roadside.Coast, h.Feet); int way = Roadside.Way(Roadside.Coast, s, h); _to = Roadside.On(Roadside.Coast, s + way * 13, .85f * way); _flies = true; _speed = new(0, 1.6f, 0); w.Cue("wings", At, .7f); Caw(w, .5f); _tries++; To(Does.Rises);
    }
    private void Leaves(Vector3 from) { _flies = true; if (_speed.Y < .5f) _speed = new(0, 1.5f, 0); _to = At + Scale(Unit(Flat(At - from)), 60) + new Vector3(0, 24, 0); To(Does.Leaves); }

    private void Waits(ProjectGame w, Roadside road, float pace, float near)
    {
        var h = w.Hunter;
        if (!_lies)
        {
            // It falls, hits the road, and jumps once.
            _drop -= 9.8f / 60; Nut.Y += _drop / 60; float floor = Ground.Height(Nut.X, Nut.Z) + .02f;
            if (Nut.Y <= floor) { Nut.Y = floor; if (_fall > .5f) { w.Cue("acorn", Nut, 1); w.Cue("stone", Nut, .35f); (_drop, _fall) = (1.7f, 0); } else { _lies = true; } }
        }
        // It comes down at the edge of the road and looks from the nut to your feet.
        var beside = Ground.On(Nut + Scale(Right(Unit(Flat(h.Feet - Nut))), 2.1f));
        if (_flies) { Fly(beside + new Vector3(0, Length(Flat(At - beside)) * .35f, 0), 5); if (Length(At - beside) < .3f) { At = beside; _flies = false; _speed = default; } }
        else if (near < 1.4f) Hops(Ground.On(At + Scale(Unit(Flat(At - h.Feet)), 1.2f)), 2.4f);
        else Way = Exact.Turn(Way, Unit(Flat(_since % 130 < 60 ? Nut - At : h.Feet - At)), .3f);
        if (!_flies && _since % 420 == 300) Caw(w, .45f);
        if (_lies && Far(h.Feet, Nut) < .46f && pace > .4f)
        {
            _open = true; w.Cue("twig", Nut, 1); w.Cue("acorn", Nut, .8f); w.Facts["nut"] = "cracked"; w.Facts["nut.hour"] = w.Hour.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); road.News = "the nut is open"; if (_flies) { At = beside; _flies = false; } To(Does.Comes); return;
        }
        // Nobody understands it. It fetches the nut and tries once more in front of your feet.
        if (_lies && !_flies && _since > 560) { if (_tries >= 3 || Far(h.Feet, Nut) > 34) { w.Cue("wings", At, .6f); Leaves(h.Feet); } else if (Far(h.Feet, Nut) > 2.2f && !Hops(Nut + new Vector3(.06f, 0, 0), 2.2f)) Up(w); }
    }

    private void Fly(Vector3 to, float pace) { var way = to - At; _speed = Mix(_speed, Scale(Unit(way), pace), .055f); At += Scale(_speed, 1 / 60f); float floor = Ground.Height(At.X, At.Z); if (At.Y < floor) At.Y = floor; if (Length(Flat(_speed)) > .3f) Way = Unit(Flat(_speed)); _beat += _speed.Y > -.6f ? 5.2f / 60 : 2.6f / 60; }
    private bool Hops(Vector3 to, float pace)
    {
        var way = Flat(to - At); float far = Length(way); if (far < .04f) { At = Ground.On(to); return false; } Way = Exact.Turn(Way, Unit(way), .3f); int beat = _since % 20; if (beat < 11) At += Scale(Unit(way), MathF.Min(far, pace / 60 * 20 / 11)); float u = beat / 11f; At = Ground.On(At, beat < 11 ? .24f * u * (1 - u) : 0); return true;
    }

    public IEnumerable<Handle> Handles()
    {
        if (Now == Does.Waits && _lies && !_open) yield return new("nut", Nut, "Pick up the walnut", w =>
        {
            w.Facts["nut"] = "taken"; w.Cue("rub", Nut, .4f); w.Tell("A walnut, too hard for a beak. The crow has seen your face.", 260); _open = true; _lies = false; Nut.Y -= 50; _flies = true; _speed = new(0, 2, 0); w.Cue("wings", At, .9f); Caw(w, 1); To(Does.Scolds); Roadside.Of(w).News = "the nut is taken";
        }) { Reach = 2.4f };
        if (Now == Does.Gives) yield return new("nut.gift", Nut, "Pick up what shines", w => { w.Facts["nut.gift"] = "1"; Town.Pay(w, 8); w.Tell("Eight mon on a rotten string. They have been polished with a beak.", 280); _since = 0; }) { Reach = 2.4f, When = w => w.Fact("nut.gift") == "" };
    }

    // ---- For the eye alone

    private static Mesh Shell(bool half) => new Craft().Net(20, 12, true, (u, v) =>
    {
        var (s, c) = MathF.SinCos(u * MathF.Tau); var (b, a) = MathF.SinCos(v * MathF.PI * (half ? .5f : 1)); float rough = 1 + .07f * MathF.Sin(u * 38 + 5 * MathF.Sin(v * 9)) * b + (half ? 0 : .05f * MathF.Exp(-40 * c * c)); return new Vector3(s * b * .024f, a * .028f, c * b * .024f) * rough;
    }, (_, _) => new((int)Stuff.Wood / 20f, .55f, .4f, .8f), (u, v) => new(u * .15f, v * .08f), true, half).Done();
    private static readonly Lazy<(Mesh Whole, Mesh Half, Mesh Meat, Mesh Coins)> Meshes = new(() => (Shell(false), Shell(true),
        new Craft().Net(12, 8, true, (u, v) => { var (s, c) = MathF.SinCos(u * MathF.Tau); var (b, a) = MathF.SinCos(v * MathF.PI); return new Vector3(s * b, a * .7f, c * b) * (.010f * (1 + .22f * MathF.Sin(u * 25) * b)); }, (_, _) => new((int)Stuff.Rice / 20f, .4f, .5f, 1), (u, v) => new(u, v), true).Done(), Coins()));
    /// <summary>Eight coins with a square hole, half fallen from their string.</summary>
    private static Mesh Coins()
    {
        var c = new Craft(); for (int i = 0; i < 8; i++) { c.Place = Matrix4x4.CreateRotationX(.10f + .16f * Craft.Roll(i, 2)) * Matrix4x4.CreateRotationY(i * 1.9f) * Matrix4x4.CreateTranslation(.050f * MathF.Cos(i * .85f) * (1 + .3f * Craft.Roll(i, 3)), .004f + .0016f * (i % 3), .050f * MathF.Sin(i * .85f)); c.Turn(Stuff.Bronze, [new(0, .0036f), new(0, .0120f), new(.0014f, .0122f), new(.0013f, .0100f), new(.0009f, .0095f), new(.0009f, .0050f), new(.0014f, .0040f), new(0, .0036f)], _ => .25f, 24, 0); }
        c.Place = Matrix4x4.Identity; return c.Rope([new(-.07f, .004f, .02f), new(-.03f, .007f, .05f), new(.02f, .006f, .055f), new(.06f, .005f, .01f), new(.05f, .004f, -.05f)], .0016f, .3f).Done();
    }
    private readonly Crow.Many _many = new();
    public void Draw(Canvas canvas)
    {
        if (Now is Does.Away or Does.Gone || !canvas.Sees(At, 1, 110) && !canvas.Sees(Nut, .3f, 40)) return; var at = canvas.Between(Before, At); float turn = MathF.Atan2(Way.X, -Way.Z), time = canvas.Time; _many.Eye = canvas.Eye;
        if (_flies) _many.Fly(at, Vector3.Normalize(_speed + Way * .4f), 0, float.Lerp(_beatBefore, _beat, canvas.Blend), _speed.Y > 0 ? 1 : .55f, _cries);
        else { bool eats = Now is Does.Eats || Now == Does.Pecks && _since % 200 < 120; float peck = eats ? .75f * MathF.Pow(MathF.Abs(MathF.Sin(time * 5.2f)), 3) + .12f : .04f * MathF.Sin(time * 1.3f); int look = (int)MathF.Floor(time * 1.4f); _many.Sit(at, turn, peck + (_cries ? .25f : 0), eats ? default : new((Craft.Roll(look, 3) - .5f) * 1.1f, (Craft.Roll(look, 4) - .3f) * .4f), _cries); }
        _many.Draw(canvas.Scene); var (whole, half, meat, coins) = Meshes.Value;
        void Put(Mesh mesh, Matrix4x4 m, string id) => canvas.Scene.Batches.Add(new(mesh, [new(m, Vector4.One)]) { Id = id });
        if (Now == Does.Gives) { Put(coins, Matrix4x4.CreateTranslation(Ground.On(Nut, .002f)), "crow-coins"); return; }
        if (Now is Does.Scolds or Does.Leaves && !_open) return; var nut = Now == Does.Rises ? at - new Vector3(0, .10f, 0) : Nut;
        if (!_open) { Put(whole, Matrix4x4.CreateRotationX(1.2f) * Matrix4x4.CreateRotationY(_lies ? 1 : time * 9) * Matrix4x4.CreateTranslation(nut + new Vector3(0, .012f, 0)), "nut"); return; }
        if (Nut.Y < Ground.Height(Nut.X, Nut.Z) - 5) return; for (int i = 0; i < 4; i++) { float a = i * 1.8f + .4f, r = .03f + .035f * Craft.Roll(i, 5); var on = Ground.On(Nut + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r), .008f); if (i < 2) Put(half, Matrix4x4.CreateRotationX(i == 0 ? 2.6f : .5f) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(on), "nut-half" + i); else if (Now != Does.Eats || _since < 300 * (i - 1)) Put(meat, Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(on), "nut-meat" + i); }
    }
}

/// <summary>
/// Three hinds that cross the road to the coast. Two are over before one has seen them. The third is late and stands at the edge, because you are there. Stand still, and she follows them.
/// Go on, and she runs back, and then two voices look for each other in the wood. With a crow over your head there is nothing to see but tails.
/// </summary>
internal sealed class Herd
{
    internal enum Does { Away, Cross, Late, Over, Apart, Graze, Gone }
    public Does Now { get; private set; } public readonly Creature[] All = [new(Kin.Hind, 1), new(Kin.Hind, 3), new(Kin.Hind, 4)]; private int _since, _calm, _count = 3; private bool _warned; private float _hour;
    private const float Metres = 470; private static Vector3 Spot => Roadside.On(Roadside.Coast, Metres);
    private void To(Does now) => (Now, _since) = (now, 0);
    private static Vector3 On(float s, float side) => Roadside.On(Roadside.Coast, Metres + s, side);

    public void Tick(ProjectGame w, Roadside road)
    {
        var h = w.Hunter; float far = Far(h.Feet, Spot), pace = Roadside.Speed(w); if (Now == Does.Gone) { if (far > 150) To(Does.Away); return; }
        if (Now == Does.Away)
        {
            if (far < 160) Pelts.Ahead(Kin.Hind); _warned = road.Crow.Scolds; if (far > (_warned ? 62 : 30) || far < 15 || w.Rival != null || w.Hour is < 5 or > 20) return; string was = w.Fact("deer"); if (was != "" && MathF.Abs(w.Hour - _hour) < 1) return; _calm = 0;
            if (was is "joined" or "alone") { _count = was == "joined" ? 3 : 2; for (int i = 0; i < _count; i++) All[i].Place(On(i * 4 - 3, 9 + i * 3.4f), new(i - 1, 0, .6f)); To(Does.Graze); road.News = "the hinds graze"; }
            else { _count = 3; for (int i = 0; i < 3; i++) All[i].Place(On(-i * 2.5f, -19 - i * 3), On(0, 1) - On(0, 0)); To(Does.Cross); road.News = _warned ? "tails" : "hinds cross"; w.Cue("leaves", All[0].Feet, .9f); }
        }
        _since++; _calm = pace < .5f ? _calm + 1 : Math.Max(0, _calm - 5); var man = Roadside.With(w); var late = All[2]; for (int i = 0; i < _count; i++) { All[i].Begin(); All[i].Watch = null; All[i].Alert = All[i].Graze = 0; }
        bool Rush(Creature c, float least) { float to = Far(c.Feet, h.Feet); return to < least || pace > 3.4f && to < least + 12 || man != null && Far(man.Body.Feet, c.Feet) < least; }
        switch (Now)
        {
            case Does.Cross:
                for (int i = 0; i < 3; i++) if (_since > i * (_warned ? 24 : 46)) Runs(All[i], i == 2 && !_warned ? On(-3, -2.4f) : On(i * 3 - 2, _warned ? 60 : 21), _warned ? 7.6f : i == 2 ? 4.6f : 6.4f);
                if (_since == 60) w.Cue("leaves", All[1].Feet, .8f); if (!_warned) Roadside.Halts(man, late.Feet);
                if (_warned) { if (_since > 720) Ends(w, "warned"); } else if (Far(late.Feet, On(-3, -2.4f)) < .8f) { To(Does.Late); w.Cue("twig", late.Feet, .5f); } else if (_since > 900) Ends(w, "gone"); break;
            case Does.Late:
                late.Halt(); late.Alert = 1; late.Watch = h.Eyes; for (int i = 0; i < 2; i++) Looks(All[i], late.Feet); if (_since < 660) Roadside.Halts(man, late.Feet);
                if (_calm > 170 && _since > 100) { road.News = "the third is over"; if (man != null) man.Goes = true; To(Does.Over); } else if (Rush(late, 8) || _since > 2400) { road.News = "the third runs back"; if (man != null) man.Goes = true; w.Cue("leaves", late.Feet, 1); To(Does.Apart); } break;
            case Does.Over:
                Runs(late, On(6, 40), _since < 50 ? 1.8f : 6); if (Far(late.Feet, All[1].Feet) < 7 || _since > 240) for (int i = 0; i < 2; i++) Runs(All[i], On(6 + i * 4, 60), 4.6f); else for (int i = 0; i < 2; i++) Looks(All[i], late.Feet); if (_since > 900) Ends(w, "joined"); break;
            case Does.Apart:
                Runs(late, On(-14, -60), 7.2f); if (_since > 150) for (int i = 0; i < 2; i++) Runs(All[i], On(10 + i * 4, 62), 6.8f); else for (int i = 0; i < 2; i++) Looks(All[i], h.Feet);
                // For a while they call, on this side and on that one.
                if (_since is 420 or 1100) w.Cue("stag", On(10, 75) + new Vector3(0, 1, 0), .7f); if (_since is 690 or 1450) w.Cue("stag", On(-14, -80) + new Vector3(0, 1, 0), .55f); if (_since > 1500) Ends(w, "alone"); break;
            case Does.Graze:
                for (int i = 0; i < _count; i++) { bool lifts = (_since + i * 230) % 700 < 190; All[i].Halt(); if (lifts) { All[i].Alert = 1; All[i].Watch = h.Eyes; } else All[i].Graze = 1; if (Rush(All[i], 9)) { To(Does.Apart); w.Cue("leaves", All[i].Feet, 1); _since = 1501 - 1200; break; } }
                if (_count == 2 && _since % 1500 == 600) w.Cue("stag", On(-14, -80), .5f); if (far > 90) To(Does.Gone); break;
        }
        for (int i = 0; i < _count; i++) All[i].Settle(w);
        void Ends(ProjectGame w, string how) { if (w.Fact("deer") is "" or "warned" && how is "joined" or "alone" or "warned") w.Facts["deer"] = how; _hour = w.Hour; if (man != null && !man.Goes && w.Running is Parting) man.Goes = true; To(Does.Gone); }
    }
    private static void Runs(Creature c, Vector3 to, float pace) { c.Walk(to, pace, .07f); c.Flight = pace > 4 ? 1 : 0; }
    private static void Looks(Creature c, Vector3 at) { c.Halt(); c.Flight = 0; if (c.Pace < .3f) c.Face(at); c.Alert = 1; c.Watch = at + new Vector3(0, 1, 0); }
    public void Draw(Canvas canvas) { if (Now is Does.Away or Does.Gone) return; for (int i = 0; i < _count; i++) All[i].Draw(canvas, 110); }
}

/// <summary>Below the gate on the pass a line of large prints crosses the road, and another beside it. While somebody looks at them, one hears who made them, far away, and the dog answers.</summary>
internal sealed class Crossing
{
    private const float Metres = 690; private bool _made, _heard; private int _since;
    public void Tick(ProjectGame w, Roadside road)
    {
        var h = w.Hunter; var spot = Roadside.On(Roadside.Pass, Metres); float far = Far(h.Feet, spot); if (far > 130) { if (far > 260) _heard = false; _made = false; _since = 0; return; }
        if (!_made && far < 62)
        {
            _made = true; var tracks = Snowed.Of(w);
            for (int k = 0; k < 2; k++) { Vector3 a = Roadside.On(Roadside.Pass, Metres - 5 + k * 1.3f, -15), b = Roadside.On(Roadside.Pass, Metres + 5 + k * 1.9f, 15); var way = Unit(Flat(b - a)); float all = Far(a, b); int i = 0; for (float s = 0; s < all; s += .56f, i++) { var (sin, _) = SinCos(s * .4f + k); tracks.Paw(w, a + Scale(way, s) + Scale(Right(way), .16f * sin + (i % 2 == 0 ? -.03f : .03f)), way, .115f, .85f); } }
        }
        if (_heard && _since == 0 || w.Rival != null) return;
        if (_since == 0) { if (far > 6.5f) return; _heard = true; road.News = "prints of wolves"; }
        _since++; var man = Roadside.With(w); var there = Isle.Of("wolves").At + new Vector3(30, 40, -60); if (_since is > 30 and < 330) Roadside.Halts(man, there); if (_since == 330 && man != null) man.Goes = true;
        if (_since == 60) { w.Cue("howl", there, 1); road.News = "a wolf far away"; } if (_since == 300) w.Cue("howl-answer", there + new Vector3(90, 10, -130), .9f); if (_since == 250) w.Dog.Sing(230); if (_since > 700) _since = 0;
    }
}

/// <summary>
/// A serow in the middle of the road in the snow. It is neither goat nor deer, and it wants to know who you are: it stands like a stone and looks. Stop, and after a while it comes nearer, until it
/// smells you. Walk on, and it steps up the bank and looks after you from there. Hurry, and it blows through its nose and is over the rocks in three leaps.
/// </summary>
internal sealed class Goat
{
    internal enum Does { Away, Stands, Comes, Smells, Aside, Flees, Gone }
    public Does Now { get; private set; } public readonly Creature Body = new(Kin.Serow, 2); private int _since, _calm; private const float Metres = 1015;
    private void To(Does now) => (Now, _since) = (now, 0);
    private static Vector3 On(float s, float side) => Roadside.On(Roadside.Pass, Metres + s, side);
    public void Tick(ProjectGame w, Roadside road)
    {
        var h = w.Hunter; float far = Far(h.Feet, On(0, 0)), pace = Roadside.Speed(w); if (Now == Does.Gone) { if (far > 170) To(Does.Away); return; }
        if (Now == Does.Away) { if (far < 140) Pelts.Ahead(Kin.Serow); if (far is > 70 or < 24 || w.Hour is < 5.4f or > 18.6f || w.Rival != null) return; Body.Place(On(0, .5f), Right(On(3, 0) - On(0, 0))); _calm = 0; To(Does.Stands); }
        _since++; var b = Body; b.Begin(); b.Alert = b.Graze = b.Flight = 0; b.Watch = h.Eyes; float near = Far(h.Feet, b.Feet); _calm = pace < .5f && near < 42 ? _calm + 1 : Math.Max(0, _calm - 3);
        var man = Roadside.With(w); if (man != null) near = MathF.Min(near, Far(man.Body.Feet, b.Feet)); bool rush = near < 4 || pace > 3.7f && near < 22; float turn = near < 30 ? .012f : 0;
        if (rush && Now != Does.Flees) { road.News = "the serow flees"; w.Cue("sniff", b.Head, .95f); w.Cue("leaves", b.Feet, .9f); if (w.Fact("serow") == "") w.Facts["serow"] = "scared"; To(Does.Flees); }
        switch (Now)
        {
            case Does.Stands:
                b.Halt(); b.Alert = 1; b.Face(h.Feet, turn); if (near < 40 && _since > 0 && road.News != "a serow looks") road.News = "a serow looks"; if (_calm > 240 && near < 34) { road.News = "the serow comes nearer"; To(Does.Comes); } else if (near < 14) { road.News = "the serow steps aside"; To(Does.Aside); } else if (far > 95) To(Does.Gone); break;
            case Does.Comes:
                // Some steps, and it stops, and some steps. It is not afraid, it only takes its time.
                if (near < 6.5f || _since > 2600) { w.Cue("sniff", b.Head, .8f); To(Does.Smells); } else if (_calm == 0) To(near < 14 ? Does.Aside : Does.Stands); else if (_since % 260 < 150) b.Walk(h.Feet, 1.5f); else { b.Halt(); b.Alert = 1; } break;
            case Does.Smells: b.Halt(); b.Face(h.Feet); b.Alert = _since % 200 < 120 ? 0 : 1; if (_since == 170) w.Cue("sniff", b.Head, .6f); if (_since > 380 || _calm == 0) { w.Facts["serow"] = "met"; road.News = "the serow goes"; To(Does.Aside); } break;
            case Does.Aside: bool up = !b.Walk(On(4, 8.5f), 1.7f) || _since > 420; if (up) { b.Alert = 1; b.Face(h.Feet); } if (far > 60 && _since > 600 || _since > 60 * 60) To(Does.Gone); break;
            case Does.Flees: b.Watch = null; b.Walk(On(12, 46), 6.8f, .07f); if (_since == 20) w.Cue("snow-gives", b.Feet, .7f); if (_since > 420) To(Does.Gone); break;
        }
        b.Settle(w);
    }
    public void Draw(Canvas canvas) { if (Now is not (Does.Away or Does.Gone)) Body.Draw(canvas, 120); }
}

/// <summary>
/// The wolves of the pass. By night three of them go with whoever walks there: one behind on the road, one far ahead, and one in the wood, as far away as the light of a lantern reaches, and nobody is bitten. Walk, and they walk.
/// Stop, and they sit. Run, and they run too, and are nearer. Whoever has fed them is led by one of them. At the end of their ground they stay behind.
/// </summary>
internal sealed class Pack
{
    public readonly Creature[] All = [new(Kin.Wolf, 1), new(Kin.Wolf, 2), new(Kin.Wolf, 4)]; public bool Here { get; private set; } private int _since, _still, _howl, _sings = -1, _way = 1, _turns; private float _reach = 34, _run; private bool _left;
    /// <summary>Their ground begins behind the woman with the lantern and ends at the frozen fall.</summary>
    private const float From = 892, To = 1086;
    private static readonly (float Ahead, float Side)[] Seats = [(-25, .5f), (30, 2.2f), (9, -23)];

    public void Tick(ProjectGame w, Roadside road)
    {
        var h = w.Hunter; if (h.Feet.X is > -1080 or < -1450) { Here = false; return; } if (w.Hour is < 5 or > 18.4f) Pelts.Ahead(Kin.Wolf);
        var (s, off) = Roadside.Along(Roadside.Pass, h.Feet); bool dark = w.Hour is > 18.9f or < 5.1f, ground = s is > From and < To && off < 26 && dark && w.Rival == null && (w.Running == null || w.Running is Parting) && Whiteout.Of(w).Now is Whiteout.Does.Away or Whiteout.Does.Gone;
        if (!Here) { if (!ground) return; Here = true; _since = 0; _howl = 420; _left = false; _way = Roadside.Way(Roadside.Pass, s, h); _turns = 0; for (int i = 0; i < 3; i++) All[i].Place(Seat(i, 46 + i * 5), h.Feet - All[i].Feet); road.News = "wolves"; if (w.Dog.Mood != Dogs.Away) w.Cue("whine", w.Dog.Feet, .4f); }
        _since++; float pace = Roadside.Speed(w); _still = pace < .3f ? _still + 1 : 0; if (pace > .8f && _since % 20 == 0) _turns = Roadside.Way(Roadside.Pass, s, h) == _way ? 0 : _turns + 1; if (_turns > 4) (_way, _turns) = (-_way, 0); _run = Mix(_run, pace > 3.6f ? 1 : 0, .02f); _reach = Mix(_reach, _run > .5f ? 17 : _still > 200 ? 27 : 32, .01f); bool fed = w.Fact("wolves.thanks") != "";
        for (int i = 0; i < 3; i++)
        {
            var c = All[i]; c.Begin(); c.Watch = h.Eyes; float near = Far(c.Feet, h.Feet); if (!ground) { if (near < 25) { c.Do("wolf"); c.Walk(Seat(i, 44), 4.2f, .08f); } else { c.Halt(); c.Do("wolf-sits"); } c.Settle(w, false); continue; }
            bool leads = fed && i == 1; var to = leads ? Roadside.On(Roadside.Pass, s + Roadside.Way(Roadside.Pass, s, h) * 20, .3f) : Seat(i, _reach); float far = Far(c.Feet, to);
            if (_sings == i && c.Since < 350) { c.Halt(); c.Watch = null; }
            else if (near < _reach * .5f && near < 13) { c.Do("wolf"); c.Walk(c.Feet + Scale(Unit(Flat(c.Feet - h.Feet)), 12), 5, .10f); }
            else if (far > (c.Pace > .2f ? 1.4f : 5)) { c.Do("wolf"); c.Walk(to, Math.Clamp(pace * 1.1f + (far - 3) * .16f, 1.25f, 7.4f), .06f); }
            else { c.Halt(); if (c.Pace < .1f) c.Face(h.Feet); c.Do(_still > 150 + i * 40 && c.Pace < .1f ? "wolf-sits" : "wolf"); }
            c.Settle(w, false);
        }
        Howls(w, ground); if (!ground && All.All(c => Far(c.Feet, h.Feet) > 85)) Here = false;
        if (!ground && !_left && _since > 1500) { _left = true; w.Facts["wolves.walked"] = "1"; road.News = "the wolves stay behind"; }
        Vector3 Seat(int i, float side) => Roadside.On(Roadside.Pass, s + _way * Seats[i].Ahead * (side / 32), Seats[i].Side * (side / 32) + (side > 40 ? i == 2 ? -14 : 15 : 0));
    }
    /// <summary>One begins far up on the ridge, and one of the three answers. Then it is quiet for minutes.</summary>
    private void Howls(ProjectGame w, bool ground)
    {
        _howl--; if (_sings >= 0 && All[_sings].Since > 350) _sings = -1; if (!ground) return; if (_howl == 0) { w.Cue("howl", Isle.Of("wolves").At + new Vector3(120, 70, -190), 1); }
        if (_howl == -260) { _sings = All[0].Pace < 1 ? 0 : 2; var c = All[_sings]; c.Act = null; c.Do("howl"); w.Cue("howl-answer", c.Head, 1); } if (_howl < -300) _howl = 60 * 170;
    }
    public void Draw(Canvas canvas) { if (!Here) return; foreach (var c in All)
        {
            c.Draw(canvas, 80, true);
            // The snow throws the moon back at them, or they would be holes in the wood.
            var at = canvas.Between(c.Before, c.Feet); if (canvas.Sees(at, 1, 60)) canvas.Lights.Add(LocalLight.Point(at + Vector3.Normalize(Flat(canvas.Eye - at) + new Vector3(.01f, 0, 0)) * 1.3f + new Vector3(.6f, 1.5f, 0), new Vector3(.50f, .66f, 1) * .30f, 4) with { Scatter = 0, Layers = DogSight.Own });
        }
    }
}
