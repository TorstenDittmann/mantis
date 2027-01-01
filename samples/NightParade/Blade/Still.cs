using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Stills { Waits, Strikes, Goes, Shown, Leaves }

/// <summary>
/// The one who stands still in the bamboo that listens (briefs/hands.md). In the grove a stem repeats a young voice: "Go on ahead. I am only resting." This is the one who went on ahead, and has waited there since the last parade.
/// Whoever comes into his clearing is struck from where they do not look, without a sound. Whoever has the half second knows it, turns round and beats it aside. After the third time he stands there, and one sees who it is.
/// He never kills: he lets go of whoever can hardly stand. Without the half second one can only guess.
/// Facts: "still.met" counts what was beaten aside, "still.hurt" = he has struck once, "still.end" = told or cut, "still.cord" = taken.
/// </summary>
internal sealed class Stander : Foe
{
    public const int Winds = 44, Lands = Winds + 5, Falls = 9; private const float Tall = 1.16f;
    private static readonly Carry Down = Asker.Down, Back = new(new(.04f, 1.44f, .06f), new(.05f, .62f, -.78f), new(0, .78f, .62f)), Over = new(new(.02f, 1.28f, .40f), new(0, .62f, .78f), new(0, -.78f, .62f)), End = new(new(0, .82f, .46f), new(-.05f, -.22f, .97f), new(0, -.97f, -.22f));
    private readonly ProjectGame _w; private readonly SeededRandom _dice; private Carry _steel = Down; private float _bow, _low; private int _wait = 210; private bool _hit;
    public Stander(ProjectGame w) : base(6) { _w = w; _dice = new((int)(w.Tick % 9973) + 1, 3801); Feet = Still.Spot; Bones(); Array.Copy(Body, Before, Body.Length); Was = Pose; }
    public Stills Mood { get; private set; } public int Ticks { get; private set; } public ManPose Pose, Was; public int Turned { get; private set; } public int Struck_ { get; private set; }
    public void Go(Stills mood) => (Mood, Ticks, _hit) = (mood, 0, false);
    public override bool Here => Mood is Stills.Strikes or Stills.Goes or Stills.Shown; public override bool Hostile => false; public override bool Reachable => false; public override bool Dry => true; public override bool Treads => false;
    public override Vector3? Lurks => Mood == Stills.Waits && _w.Fact("still.end") == "" ? Still.Spot : null;
    public override Vector3 Striker => Body[4].A;
    public override int Soon => Mood == Stills.Strikes && !_hit && Ticks <= Lands ? Lands - Ticks : -1;
    public override Vector3 Head => Body[0].A; public override Vector3 Heart => Body[1].A;
    /// <summary>How much of him is there to be seen, from 0 to 1.</summary>
    public float Seen => Mood switch { Stills.Strikes => Math.Clamp((Ticks - 8) / 14f, 0, 1), Stills.Goes => 1 - Math.Clamp((Ticks - 14) / 14f, 0, 1), Stills.Shown => 1, Stills.Leaves => 1 - Math.Clamp((Ticks - 250) / 60f, 0, 1), _ => 0 };
    public static int Met(ProjectGame w) => int.TryParse(w.Fact("still.met"), out int n) ? n : 0;

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Was = Pose; Ticks++; var h = _w.Hunter; var to = Flat(h.Feet - Feet); float far = Length(to); var toward = far > .05f ? Unit(to) : Ahead; var want = Down; float quick = .10f, bow = 0, low = 0;
        switch (Mood)
        {
            case Stills.Waits:
                if (!Still.Within(h.Feet) || h.Act is Act.Down or Act.Thrown || _w.Reading || _w.Rival != null) { _wait = Math.Max(_wait, 90); break; }
                if (--_wait > 0) break;
                // He is where one does not look, a step and a half away.
                float side = (_dice.Next(0, 2) == 0 ? -1 : 1) * _dice.Next(95, 150) * MathF.PI / 180; Ahead = Scale(Turned_(h.Ahead, side), -1); Feet = Ground.On(h.Feet - Scale(Ahead, 1.62f)); _steel = Back; Go(Stills.Strikes); if (Met(_w) > 0 || Struck_ > 0) _w.Cue("still-comes", Feet, .3f); break;
            case Stills.Strikes:
            {
                want = Ticks < Winds ? Back : End; quick = Ticks < Winds ? .3f : 1; low = .14f; if (Ticks < Winds - 6) { Ahead = Turn(Ahead, toward, .10f); if (far > 1.55f) Feet = Ground.On(Feet + Scale(toward, MathF.Min(.055f, far - 1.55f))); }
                if (Ticks >= Winds && Ticks < Winds + Falls) { float u = (Ticks - Winds + 1) / (float)Falls; _steel = want = u < .5f ? Carry.Between(Back, Over, u * 2) : Carry.Between(Over, End, u * 2 - 1); bow = .26f * u; if (Ticks < Winds + 5 && far > 1.15f) Feet = Ground.On(Feet + Scale(Ahead, .06f)); }
                if (Ticks == Winds) _w.Cue("whoosh", Feet + new Vector3(0, 1.1f, 0), .7f); if (Ticks > Winds + Falls + 10) Leaves(); break;
            }
            case Stills.Goes: want = Ticks < 14 ? new(new(.40f, 1.02f, .16f), new(.92f, .25f, .10f), new(.1f, -.6f, .8f)) : Down; quick = .3f; Feet = Ground.On(Feet - Scale(Ahead, Ticks < 12 ? .05f : .02f)); if (Ticks > 30) { if (Met(_w) >= 3) Shows(); else { _wait = _dice.Next(170, 330) + (h.Health < 35 ? 1500 : 0); Go(Stills.Waits); } } break;
            case Stills.Shown: Ahead = Turn(Ahead, toward, .05f); break;
            case Stills.Leaves: { var way = Unit(Flat(Still.Out - Feet)); if (Ticks > 90) { Ahead = Turn(Ahead, way, .06f); Feet = Ground.On(Feet + Scale(Ahead, 1.05f / 60)); if (Ticks % 34 == 0) _w.Cue("still-comes", Feet, .5f); } else bow = .5f * MathF.Sin(MathF.PI * Math.Clamp((Ticks - 10) / 76f, 0, 1)); if (Ticks > 320) Go(Stills.Waits); break; }
        }
        _steel = Carry.Between(_steel, want, quick); _bow = Mix(_bow, bow, .12f); _low = Mix(_low, low, .1f); Bones();
    }
    private void Leaves() { _w.Cue("still-goes", Feet, .8f); Go(Stills.Goes); }
    /// <summary>He stands in the middle of his clearing, and lets the blade hang.</summary>
    private void Shows()
    {
        var h = _w.Hunter; Feet = Ground.On(h.Feet + Scale(Unit(Flat(Still.Spot - h.Feet) + Scale(h.Ahead, .5f)), 2.3f)); Ahead = Unit(Flat(h.Feet - Feet)); _steel = Down; Go(Stills.Shown); _w.Cue("still-goes", Feet, .6f); _w.Tell("He is as young as you are, and he stands there with bare feet, like somebody who waits before a door.", 420);
    }
    public void Stands() { Feet = Ground.On(Still.Spot + new Vector3(0, 0, 2.2f)); Ahead = new(0, 0, -1); Go(Stills.Shown); Bones(); Array.Copy(Body, Before, Body.Length); Was = Pose; }
    private static Vector3 Turned_(Vector3 v, float by) { var (s, c) = SinCos(by); return new(v.X * c + v.Z * s, 0, -v.X * s + v.Z * c); }
    private void Bones()
    {
        Pose = new(Feet, Ahead, _steel, _bow, 0, _low, 0, 0, Tall); float up = Tall * (1 - .42f * _low); Vector3 At(float y) => Feet + new Vector3(0, y * up, 0);
        Body[0] = new(At(1.36f), At(1.44f), .115f); Body[1] = new(At(1.02f), At(1.20f), .165f); Body[2] = new(At(.76f), At(.92f), .165f); Body[3] = new(At(.12f), At(.62f), .15f); var hilt = Pose.World(_steel.Hilt); var way = Unit(Scale(Right(Ahead), _steel.Point.X) + new Vector3(0, _steel.Point.Y, 0) + Scale(Ahead, _steel.Point.Z)); Body[4] = Body[5] = new(hilt + Scale(way, .1f), hilt + Scale(way, .72f), .02f);
    }

    public override void Touch()
    {
        var h = _w.Hunter; if (Mood != Stills.Strikes || _hit || h.Act is Act.Down or Act.Held || Ticks < Lands || Ticks > Winds + Falls) return; var to = Flat(h.Feet - Feet); if (Length(to) > 1.95f || Dot(Unit(to), Ahead) < .45f) return;
        var answer = h.Struck(13, Feet, true, "still"); if (answer == Answer.Miss) return; _hit = true;
        if (answer == Answer.Parried) { Turned++; int met = Met(_w) + 1; _w.Facts["still.met"] = $"{met}"; _w.Cue("clash", h.Eyes + Scale(Ahead, -.7f), 1); if (met == 1) _w.Tell("Nobody stands there. A stem is still shaking.", 240); Leaves(); return; }
        Struck_++; if (answer == Answer.Hit) _w.Cue("flesh", h.Feet, .7f); if (_w.Fact("still.hurt") == "") { _w.Facts["still.hurt"] = "1"; _w.Tell("Somebody has struck you, and there are only stems.", 300); }
    }
    public override Blade.Coat Wears(int part) => Blade.Coat.Wood;
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        // A blade that finds him before he has shown himself finds bamboo.
        if (Mood != Stills.Shown) { _w.Cue("wood", at, .6f); if (Mood == Stills.Strikes && Ticks < Winds) Leaves(); return 0; }
        _w.Facts["still.end"] = "cut"; _w.Cue("cut", at, .7f); _w.Cue("still-goes", Feet, 1.2f); Go(Stills.Waits); _w.Tell("A coat falls down, and a hat. Bamboo has grown through both of them.", 360); return force;
    }

    // ---------------------------------------------------------------- the picture

    private static readonly PuffField Shed = new(60, new PuffStyle { Erosion = .7f, Translucency = .5f, Billows = 2, Strokes = 1 });
    public override void Draw(Canvas canvas)
    {
        float seen = Seen; if (seen <= .02f) return; var p = ManPose.Between(Was, Pose, canvas.Blend); static Vector3 Own(Vector3 v) => new(-v.X, v.Y, v.Z); var steel = p.Steel with { Hilt = Own(p.Steel.Hilt), Point = Vector3.Normalize(Own(p.Steel.Point)) }; float k = Mood is Stills.Shown or Stills.Leaves ? .35f : 1;
        // What comes between the stems comes out of the dusk between them, and goes back into it.
        if (seen < 1) { Shed.Clear(); for (int i = 0; i < 26; i++) { float up = i / 25f; Shed.Add(new Puff(p.Feet + new Vector3(.30f * (Maker.Dice(i, 3811) - .5f), .1f + 1.6f * up, .30f * (Maker.Dice(i, 3812) - .5f)), .22f, new(.055f, .075f, .035f), .8f * MathF.Sin(MathF.PI * Math.Clamp(seen, 0, 1)), Maker.Dice(i, 3813), 0, .3f + .5f * (1 - seen), canvas.Time)); } Shed.Draw(canvas.Scene); if (seen < .5f) return; }
        void Stands(Stance s)
        {
            s = s.Hips(new Vector3(0, -.055f - .30f * MathF.Max(0, p.Low - .1f), 0) * k, -.30f * k).Bend("spine", .10f * k, p.Bow * .45f).Bend("chest", .14f * k, p.Bow * .5f); if (k > .5f) foreach (bool left in (bool[])[true, false]) s = s.Leg(left, left ? new(.12f, .06f, -.20f) : new(-.10f, .06f, .21f), Vector3.Normalize(new(left ? .28f : -.12f, 0, 1)), Vector3.Normalize(new(left ? .45f : -.10f, 0, 1)));
            s = s.Hold(false, steel.Hilt, steel.Point, new(.55f, -.45f, .5f), 1, new(-.55f, -1, -.25f)); if (k > .5f) s = s.Hold(true, steel.Hilt - steel.Point * .135f, steel.Point, new(-.55f, -.45f, .5f), 1, new(.55f, -1, -.20f));
        }
        People.Draw(canvas, new(Still.Face, p.Feet, p.Ahead, canvas.Eye, Holds: true, Barefoot: true, Within: true, Stance: Stands, Treads: 0, Speed: Mood == Stills.Leaves && Ticks > 90 ? 1.05f : 0)); Vector3 Way(Vector3 own) => Right(p.Ahead) * own.X + new Vector3(0, own.Y, 0) + p.Ahead * own.Z; AskersShape.Steel(canvas, AskersShape.Grip(p.World(p.Steel.Hilt), Way(p.Steel.Point), Way(p.Steel.Edge)), "still-blade");
    }
}

/// <summary>His clearing, and what has been left in it.</summary>
internal static class Still
{
    public const float X = -1111, Z = 599.5f, Round = 3.3f; public const string Face = "rintaro/still";
    public static Vector3 Spot => Ground.On(new(X, 0, Z));
    /// <summary>Where the small way to it leaves the road, and where he goes in the end: further along the road.</summary>
    private static readonly Vector3 From = new(-1114.5f, 0, 590.6f); public static readonly Vector3 Out = new(-1101, 0, 596);
    internal static Vector3 Entry => From;
    /// <summary>Where no stem has come up. Asked while the grove is planted.</summary>
    public static bool Clear(Vector3 p) => Far(p, new(X, 0, Z)) < Round || Ground.SegmentFar(p, From, new(X, 0, Z)) < .95f || Hounds.Wary.Shown(p);
    public static bool Within(Vector3 p) => Far(p, new(X, 0, Z)) < Round + .4f;

    private sealed class Now { public Stander? He; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new()); public static void Forget(ProjectGame w) { if (Games.TryGetValue(w, out var n) && n.He is { } he) w.Foes.Remove(he); Games.Remove(w); }
    public static Stander? He(ProjectGame w) => Games.TryGetValue(w, out var n) ? n.He : null;
    public static void Tick(ProjectGame w)
    {
        var n = Of(w); bool over = w.Fact("still.end") != ""; bool near = Far(w.Hunter.Feet, new(X, 0, Z)) < 50;
        if (n.He == null) { if (near && !over && w.Chapter == Chapter.Free) { n.He = new(w); w.Foes.Add(n.He); if (Stander.Met(w) >= 3) n.He.Stands(); } }
        else if (!near || over && n.He.Mood == Stills.Waits) { w.Foes.Remove(n.He); n.He = null; }
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, new(X, 0, Z)) > 6) yield break; string end = w.Fact("still.end");
        if (He(w) is { Mood: Stills.Shown } he) yield return new("still.tell", he.Heart, "“Nobody else is coming.”", g =>
        {
            if (He(g) is not { } him) return; g.Facts["still.end"] = "told"; him.Go(Stills.Leaves); g.Speak("“Then it was a long rest,” he says.", 260); g.Charms++;
        }) { Reach = 3.4f };
        if (end == "told" && w.Fact("still.cord") == "") yield return new("still.cord", Spot + Stone_ + new Vector3(0, .30f, 0), "Look at the cord", g => { g.Facts["still.cord"] = "1"; g.Cue("cloth", g.Hunter.Eyes, .5f); g.Tell("A cord with a knot for every winter. There are fifty-nine, and the last one is not pulled tight.", 420); }) { Reach = 2.4f };
        else if (end == "") yield return new("still.stone", Spot + Stone_ + new Vector3(0, .25f, 0), "Look at the sandals", g => g.Tell("Two pairs of sandals, side by side. One is worn. The other has never been walked in.", 340)) { Reach = 2.2f };
    }

    // ---------------------------------------------------------------- what stands there

    private static readonly Vector3 Stone_ = new(1.55f, 0, 1.75f), Stem_ = new(-2.4f, 0, 2.3f);
    public static void Solids(Plan plan) => plan.Post(Ground.On(Spot + Stem_), .07f, 9);
    /// <summary>He had hung his hat on a shoot. In that one summer it grew up and took the hat along.</summary>
    private static readonly House Hat = new("still-hat", (m, _, _) => { m.At = Matrix4x4.CreateScale(1.15f) * Matrix4x4.CreateRotationX(-MathF.PI / 2 + .22f); Things.Hat(m); m.At = Matrix4x4.Identity; }, 1);
    private static readonly House Stem = new("still-stem", (m, _, _) => { for (int i = 0; i < 24; i++) { float a = i * .38f, b = a + .372f; m.Tube(Looks.Green, [Bends(a), Bends(a + .02f), Bends(b - .02f), Bends(b)], t => (.050f - .0030f * i * .5f) * (t is < .03f or > .97f ? 1.14f : 1), new(.55f + .1f * Maker.Dice(i, 3821), .62f, .40f), 10); } }, 9);
    private static Vector3 Bends(float y) => new(.012f * y * y, y, .004f * y * y);
    private static readonly House Stone = new("still-stone", (m, fine, _) =>
    {
        m.Slab(Looks.Field, new(0, .09f, 0), new(.92f, .22f, .54f), .2f, new(.72f, .78f, .66f), 5, null, 20);
        for (int pair = 0; pair < 2; pair++) foreach (int s in (int[])[-1, 1])
        {
            var at = new Vector3(-.22f + .44f * pair + s * .065f, .215f, .02f * s); var tint = pair == 0 ? new Vector3(.45f, .42f, .36f) : new(1.0f, .92f, .72f); fine.Sheet(Looks.Straw, (u, v) => { float a = u * MathF.Tau, r = v; return at + new Vector3(MathF.Cos(a) * .046f * r, .010f * (1 - r * r) + (pair == 0 ? .006f * Maker.Wave(u * 6 + s, v * 3, 3822) : 0), MathF.Sin(a) * .115f * r); }, 22, 6, Vector3.UnitY, (u, v) => new(u * .6f, v * .3f), (_, _) => new(tint, 1));
            foreach (int k in (int[])[-1, 1]) fine.Cord(Looks.Hemp, .0045f, at + new Vector3(0, .012f, -.075f), at + new Vector3(k * .026f, .040f, -.02f), at + new Vector3(k * .042f, .010f, .045f));
        }
    }, 1);
    private static readonly House Cord = new("still-cord", (m, _, _) => { Vector3 At(float t) => new(-.30f + .60f * t, .222f, .20f + .035f * MathF.Sin(t * 19)); m.Tube(Looks.Red, [.. Enumerable.Range(0, 60).Select(i => At(i / 59f))], t => .0042f * (MathF.Abs(MathF.Sin(t * 59 * MathF.PI / 2)) > .8f ? 1.9f : 1), null, 6); }, 1);
    public static IEnumerable<Action> Parts() { yield return () => { foreach (var h in (House[])[Hat, Stem, Stone, Cord]) while (h.Ahead()) { } }; foreach (var part in People.Ahead(("rintaro", Likeness.Kind.Within, false))) yield return part; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Spot); if (far > 110) return; var foot = Matrix4x4.CreateTranslation(Ground.On(Spot + Stem_)); Stem.Draw(canvas, foot); string end = w.Fact("still.end"); if (far > 60) return;
        var hat = end == "" ? Matrix4x4.CreateRotationZ(.20f) * Matrix4x4.CreateRotationX(.012f * MathF.Sin(canvas.Time * 1.1f)) * Matrix4x4.CreateTranslation(Bends(4.55f)) * foot : Matrix4x4.CreateRotationZ(.10f) * Matrix4x4.CreateTranslation(Ground.On(Spot + (end == "cut" ? new Vector3(0, 0, .9f) : Stem_ + new Vector3(.5f, 0, -.35f)), .10f)); Hat.Draw(canvas, hat);
        if (far > 40) return; var stone = Matrix4x4.CreateRotationY(.5f) * Matrix4x4.CreateTranslation(Ground.On(Spot + Stone_)); Stone.Draw(canvas, stone); if (end == "told") Cord.Draw(canvas, stone);
    }

    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Contains("taken") ? "taken" : words.Contains("bound") ? "bound" : words.Contains("none") ? "" : "given"; if (how != "") { w.Facts["hands.half"] = how; w.Facts["hunt.satori"] = how == "given" ? "settled" : how == "taken" ? "killed" : "bound"; }
        if (words.Contains("shown")) w.Facts["still.met"] = "3"; if (words.Contains("told")) w.Facts["still.end"] = "told"; var at = words.Contains("road") ? Ground.On(From + new Vector3(-3, 0, 0)) : Spot; var to = words.Contains("road") ? Spot - at : new Vector3(0, 0, 1); return (at, Math.Atan2(-to.X, -to.Z));
    }
}

/// <summary>Somebody who stands in the clearing, turns to a blow as soon as it is known, and meets it with the guard. With "tell" this one speaks to him in the end. Without the half second this one looks ahead.</summary>
internal sealed class StillGuide(bool tells = true)
{
    private int _t;
    public PlayerCommand Press(ProjectGame w)
    {
        _t++; var h = w.Hunter; var knows = HalfSecond.Knows(w); var shown = Still.He(w) is { Mood: Stills.Shown } he ? he : null; var at = knows?.Heart ?? shown?.Heart; if (at is not { } goal) return Length(Flat(Still.Spot - h.Feet)) > 1.2f ? Walk(h) : default;
        var way = goal - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-way.X, -way.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z)) - h.Pitch; bool guards = knows != null && knows.Soon <= 7;
        return new(LookX: -Math.Clamp(yaw * .3, -.17, .17), LookY: Math.Clamp(pitch * .1, -.04, .04), Held: guards ? PlayerButtons.Aim : 0, Pressed: shown != null && tells && Math.Abs(yaw) < .08 && _t % 60 == 0 ? PlayerButtons.Interact : 0);
    }
    private static PlayerCommand Walk(Hunter h) { var d = Unit(Flat(Still.Spot - h.Feet)); return new(MoveX: Dot(d, Right(h.Ahead)), MoveY: Dot(d, h.Ahead)); }
}
