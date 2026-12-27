using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Mountain;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

using Now = Parade.Now;
using Kind = Parade.Kind;
using Walker = Parade.Walker;

/// <summary>
/// At the first gate the parade stops. It stands in two lines that look at each other, from the rope to the last of them, and there one place is free. What people have hung up goes from hand to hand,
/// and everybody reads it, one after the other. Then it comes to the free place. Whoever stands there reads as well, and gives it on, or keeps it in the sleeve, and then the next one stands there with empty hands.
/// At the end of the line somebody sits on the stone before the cords, with the back to everybody, and has a brush. What is heard gets a stroke of red. The dog sits down beside whoever that is.
/// Over the tablet from Momiji the brush waits for a long time. The one about the hunter goes under all the others.
/// Facts: "parade.gate" is passed or late, "parade.kept" the numbers of the tablets in one's sleeve, "parade.heard" those that went on, "parade.rope" is off when it lies on the ground.
/// </summary>
internal static class Reading
{
    /// <summary>Where the free place is, in metres along the road from the gate.</summary>
    internal const float Yours = -7.1f; private const int Reads = 58, Moves = 24, Lines = 4;
    private static Vector3 At(float x, float z) => Ground.On(Gate.On(x, 0, z));
    private static Vector3 Way(float x, float z) => Unit(Flat(Gate.On(x, 0, z) - Gate.On(0, 0, 0)));

    /// <summary>Who has it, and how long already. The first four are on the right, then comes the hunter, then three on the left, and the last is whoever sits there.</summary>
    private sealed class Line
    {
        public readonly List<int> Wishes = []; public int One = -1, Holder = -1, T, Waits, Leaves = -1; public bool Hidden, Red, Came; public int Tucks; public Vector3 Is, Was; public float File, Shine, ShineBefore, Turn, TurnBefore; public Walker Last = new(Kind.Person, 0, 0, 90, "front/one");
        public int Which => One >= 0 && One < Wishes.Count ? Wishes[One] : -1;
    }
    private static readonly ConditionalWeakTable<Now, Line> All = [];
    /// <summary>The number of the lantern that belongs to the one with the brush. By the stone it stands low, and later it is carried.</summary>
    internal const int His = 3;
    internal static IEnumerable<Walker> Members(ProjectGame w) => Beheld.Left(w, Everybody());
    /// <summary>Those too who are dead.</summary>
    internal static Walker[] Everybody() => [.. Crowd.Select(c => new Walker(c.Kind, c.X, c.Z, c.Seed, c.Id)), new(Kind.Lamp, 0, 0, His)];
    /// <summary>One lantern stands behind the two lines and is stronger than the others, so that everybody before it is known by the outline.</summary>
    /// <summary>How much of the light behind the gate is there. The lanterns go down before it.</summary>
    internal static float Shines(Now n) => All.TryGetValue(n, out var l) ? l.Shine : 0;
    internal static float Bright(Walker a) => a.Seed switch { 14 => 13f, 11 => 1.0f, His => 3.4f, _ => 3.6f };
    private static void Lights(Now n, Line l) { var a = n.All[^1]; var p = l.Last; var side = Right(p.Ahead); if (l.Leaves < 0 && Dot(side, At(0, Yours) - Gate.Seat) < 0) side = Scale(side, -1); a.Ahead = p.Ahead; bool sits = l.Leaves < 0; var to = p.Feet + Scale(side, sits ? .62f : .40f) + Scale(p.Ahead, sits ? .62f : .34f); a.Feet = a.Feet == default || sits ? Ground.On(to) : Ground.On(Mix(a.Feet, to, .12f)); if (sits) a.Before = a.Feet; float high = sits ? -1.95f : -1.0f; a.Lifts = a.Lifts == 0 ? high : a.Lifts + (high - a.Lifts) * .05f; }
    private static readonly (Kind Kind, float X, float Z, int Seed, string Id)[] Crowd =
    [
        (Kind.Wet, 1.30f, -2.3f, 23, "drowned/wet3"), (Kind.Person, 1.25f, -3.5f, 4, "umeno/row"), (Kind.Person, 1.30f, -4.7f, 33, "monk/quiet3"), (Kind.Person, 1.20f, -5.9f, 13, "suma/row"),
        (Kind.Person, -1.20f, -5.9f, 8, "monk/row"), (Kind.Person, -1.30f, -4.7f, 16, "aged/row"), (Kind.Person, -1.25f, -3.5f, 32, "umeno/quiet2"),
        (Kind.Lamp, 1.95f, -4.1f, 1, ""), (Kind.Lamp, -1.95f, -5.3f, 7, ""), (Kind.Lamp, 1.75f, -7.5f, 11, ""), (Kind.Lamp, 1.55f, -1.5f, 14, ""), (Kind.Kasa, 2.25f, -5.4f, 5, ""), (Kind.Kasa, 2.35f, -2.9f, 10, ""), (Kind.Kappa, -2.05f, -6.4f, 6, ""), (Kind.Armour, .95f, -1.1f, 12, ""), (Kind.Armour, -.95f, -1.1f, 2, ""),
        (Kind.Doll, .72f, -6.6f, 41, ""), (Kind.Doll, .80f, -5.3f, 44, ""), (Kind.Doll, -.78f, -4.1f, 47, ""), (Kind.Doll, -.74f, -5.4f, 52, ""), (Kind.Doll, .82f, -3.0f, 55, ""),
    ];

    /// <summary>Whether a tablet is no longer where people hung it.</summary>
    internal static bool Away(ProjectGame w, int i) { if (w.Fact("parade.gate") != "" && w.Fact("parade.heard") is { } all && (all + w.Fact("parade.kept")).Contains((char)(48 + i))) return true; return w.Running is Parade && Parade.Of(w) is { Row: 4 } n && All.TryGetValue(n, out var l) && l.One >= 0 && l.Wishes.IndexOf(i) is >= 0 and var k && (k < l.One || k == l.One && (l.Holder > 0 || l.T > Moves)); }

    // ---------------------------------------------------------------- what happens

    internal static IEnumerable<Func<bool>> Step(ProjectGame w)
    {
        var n = Parade.Of(w); if (n.Row != 4) { Parade.Forget(w); n = Parade.Of(w); n.Row = 4; n.Lid = n.LidBefore = w.Fact("parade.dolls") == "passed" ? 1 : 0; n.Ticks = 90; }
        if (w.Hour is > 4.5f and < 20) w.Hour = 23.4f; w.Hunter.Lamp.Lit = false; foreach (string f in (string[])["parade.gate", "parade.kept", "parade.heard", "parade.rope"]) w.Facts.Remove(f);
        n.All = [.. Members(w)]; foreach (var a in n.All[..^1]) { a.Feet = a.Before = At(a.Side, a.Back); a.Ahead = a.Back > -1.4f ? Unit(Flat(At(0, -6) - a.Feet)) : Unit(Flat(At(0, a.Back - .5f) - a.Feet)); }
        n.Lift = -.35f; n.Doubt = .08f * Parade.Behind(w); var l = new Line(); All.AddOrUpdate(n, l); for (int i = 0; i < Lines; i++) if (!(i == 2 && w.Fact("gate.seal") == "taken") && !(i == 2 && w.Fact("seal.given") != "") && !(i == 3 && w.Fact("hunt.ape") == "")) l.Wishes.Add(i);
        l.Last.Feet = l.Last.Before = Ground.On(Gate.Seat); l.Last.Ahead = Unit(Flat(Gate.Cord - Gate.Seat)); w.Dog.Visit(Gate.Seat + Scale(Right(l.Last.Ahead), .95f), Gate.Cord);
        if (Parade.Find(w.Hunter.Feet).S is var from && from < Stands.Value - 45) { l.File = from + Before; foreach (var a in n.All[..^1]) { (a.Feet, a.Ahead) = Walks(l, a); a.Before = a.Feet; } }
        while (n.Doubt < 1 && l.One < l.Wishes.Count - 1)
        {
            l.One++; (l.Holder, l.T, l.Hidden, l.Red, l.Tucks) = (0, 0, false, false, 0); l.Is = l.Was = Gate.Hung(l.Which); int which = l.Which;
            yield return () => n.Doubt >= 1 || l.Holder == Lines; if (n.Doubt >= 1) break;
            n.Said = ""; n.Heard = 0; n.Asks = true; w.Speak(Gate.Says(which), 100000); yield return () => n.Said != ""; n.Asks = false; w.Hush();
            if (n.Said == "keeps")
            {
                // The one on your left holds out both hands, and nothing comes.
                int tucks = 0; w.Cue("cloth", w.Hunter.Eyes, .6f); yield return () => (l.Tucks = ++tucks) > 26; l.Hidden = true; w.Facts["parade.kept"] = w.Fact("parade.kept") + which; n.Doubt = Math.Min(1, n.Doubt + .47f); int t = 0; yield return () => n.Doubt >= 1 || ++t > 170; continue;
            }
            w.Facts["parade.heard"] = w.Fact("parade.heard") + which; w.Cue("wood", w.Hunter.Eyes, .35f); (l.Holder, l.T) = (5, 0); yield return () => n.Doubt >= 1 || l.Holder == 8 && l.T > Moves + 40; if (n.Doubt >= 1) break;
            // The brush.
            if (which < 2) { w.Cue("brush", Gate.Dish, .8f); l.Red = true; } int k = 0; yield return () => ++k > (which == 2 ? 260 : 100); w.Cue("wood", Gate.Cord, .4f); l.Hidden = true;
        }
        if (n.Doubt >= 1) { w.Facts["parade.gate"] = "late"; foreach (var a in n.All) a.Stares = true; int t = 0; yield return () => ++t > 110; n.Shuts = true; w.Cue("lamp-out", w.Hunter.Eyes, 1); yield return () => ++t > 170; Parade.Falls(w); if (Parade.Whole(w) && Far(w.Hunter.Feet, Gate.Seat) < 260) yield break; }
        else
        {
            w.Facts["parade.gate"] = "passed"; int t = 0; yield return () => ++t > 90; w.Cue("cloth", Gate.On(-3, 3, -1), 1); w.Facts["parade.rope"] = "off"; yield return () => ++t > 170; l.Leaves = 0; w.Cue("bell", w.Dog.Feet, .3f); yield return () => l.Leaves > 700; n.Shuts = true; yield return () => l.Leaves > 740; yield break;
        }
        Parade.Goes(w);
    }

    /// <summary>Where a tablet is held by each of them, and which way its writing looks.</summary>
    private static (Vector3 At, Vector3 To) Held(ProjectGame w, Now n, Line l, int holder)
    {
        if (holder == 4) { var h = w.Hunter; return (h.Eyes + Scale(Flat(h.Ahead), .42f) + new Vector3(0, -.015f, 0), Scale(Flat(h.Ahead), -1)); }
        if (holder >= 8) { var side = Right(l.Last.Ahead); if (Dot(side, At(0, Yours) - Gate.Seat) < 0) side = Scale(side, -1); return (Gate.Seat + Scale(l.Last.Ahead, .34f) + Scale(side, .46f) + new Vector3(0, .66f, 0), Unit(Flat(At(0, Yours) - Gate.Seat))); } var a = n.All[holder > 4 ? holder - 1 : holder]; return (a.Feet + Scale(a.Ahead, .40f) + new Vector3(0, a.Kind == Kind.Wet ? 1.15f : 1.12f, 0), Scale(a.Ahead, -1));
    }

    internal static void Tick(ProjectGame w, Now n)
    {
        if (!All.TryGetValue(n, out var l)) return; var h = w.Hunter; n.DoubtBefore = n.Doubt; l.Was = l.Is; l.TurnBefore = l.Turn; l.ShineBefore = l.Shine; l.Shine += ((l.Holder == 4 && l.Leaves < 0 ? 1 : l.Leaves >= 0 ? .7f : .4f) - l.Shine) * .02f; foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows);
        var place = At(0, Yours); bool there = Far(h.Feet, place) < 1.15f; if (Far(h.Feet, place) < 24) l.Came = true; int which = l.Which;
        if (l.File > 0) Comes(w, n, l);
        else if (which >= 0 && !l.Hidden && l.Leaves < 0)
        {
            var (at, to) = Held(w, n, l, l.Holder); float turn = MathF.Atan2(to.X, to.Z); if (l.T <= Moves) { float u = 1f / Math.Max(1, Moves - l.T + 1); l.Is = Mix(l.Is, at, u); l.Turn += (float)Math.IEEERemainder(turn - l.Turn, Math.Tau) * u; } else (l.Is, l.Turn) = (at, l.Turn + (float)Math.IEEERemainder(turn - l.Turn, Math.Tau));
            if (++l.T == Moves + 6 && l.Holder is < 4 or > 4 and < 8) w.Cue("wood", at, .18f);
            // The one before you waits until somebody stands there.
            bool on = l.T > Moves + Reads && l.Holder is < 4 or > 4 and < 8 && l.T > Moves + Reads; if (on && (l.Holder != 3 || there)) { if (which == 3 && l.Holder > 4) n.Doubt = Math.Min(1, n.Doubt + .17f); l.Holder++; l.T = 0; l.Waits = 0; } else if (on && ++l.Waits > (l.Came ? 420 : 5400)) n.Doubt = Math.Min(1, n.Doubt + .0011f);
        }
        if (l.Leaves >= 0) { l.Leaves++; Goes(w, n, l); }
        else
        {
            // Between the two lines nobody walks, and nobody touches a sleeve. Whoever wants to see the face of the one who writes sees nothing more.
            var off = Flat(h.Feet - Gate.On(0, 0, 0)); float z = Dot(off, Way(0, 1)), x = Dot(off, Way(1, 0)); float gain = -.0002f; if (MathF.Abs(x) < 1.1f && z > Yours + 1.5f && z < 1) gain = .011f; else if (n.All.Min(a => Far(a.Feet, h.Feet)) < .75f && !there) gain = .006f; else if (l.Holder == 4 && !there) gain = .004f;
            if (Far(h.Feet, Gate.Seat) < 2.6f) gain = .03f; if (h.Guarding || h.Act is Act.Draw or Act.Cut || h.Bow.Drawn > 0) gain = .02f; if (l.One >= 0 && n.Doubt < 1) n.Doubt = Math.Clamp(n.Doubt + gain, 0, 1);
        }
        Lights(n, l); for (int i = 0; i < n.All.Length - 1; i++)
        {
            var a = n.All[i]; int mine = i < 4 ? i : i < 7 ? i + 1 : -1; bool has = mine >= 0 && !l.Hidden && l.Holder == mine && l.Leaves < 0 && which >= 0, next = mine >= 0 && !l.Hidden && l.Holder == mine - 1 && l.T > 20 && mine != 5 || i == 4 && which >= 0 && l.Leaves < 0 && (l.Holder == 4 && n.Asks || l.Hidden && n.Doubt < 1 && n.Said == "keeps" && l.Holder == 4);
            a.Takes = has ? l.Is - new Vector3(0, .10f, 0) : next ? a.Feet + Scale(a.Ahead, .36f) + new Vector3(0, 1.02f, 0) : a.Takes; a.Took = Math.Clamp(a.Took + (has || next ? 1 / 22f : -1 / 40f), 0, 1); a.Bows += ((has && l.T > Moves ? .35f : 0) - a.Bows) * .07f;
            float far = Far(a.Feet, h.Feet); a.Stares = n.Doubt > .70f || n.Doubt > .28f && far < 3.4f || which == 3 && l.Holder > mine && mine > 4 && !l.Hidden || l.Waits > 60 && far < 6; if (l.Leaves >= 0) a.Stares = false; a.Looks += ((a.Stares ? 1 : 0) - a.Looks) * .05f;
            if (a.Kind == Kind.Lamp) { n.Lift += ((l.Leaves >= 0 ? 0 : l.File > 0 ? .60f : -.35f) - n.Lift) * .02f; a.Lifts = n.Lift; }
        }
        if (n.Doubt > .28f && n.DoubtBefore <= .28f) w.Cue("silk-tightens", h.Eyes + Scale(h.Ahead, 1.5f), .5f);
    }
    private static readonly Lazy<float> Stands = new(() => Parade.Find(Gate.On(0, 0, 0)).S);
    private const float Before = 17;
    /// <summary>Where on the road the first of them is while they still come down to the gate, or 0 as soon as they stand there.</summary>
    internal static float File(Now n) => All.TryGetValue(n, out var l) ? l.File : 0;
    private static (Vector3 Feet, Vector3 Ahead) Walks(Line l, Walker a) { float s = l.File + (a.Back + 1.1f) * 1.45f; return s < Stands.Value - 9 ? (Parade.On(s, Math.Clamp(a.Side, -1.15f, 1.15f)), Parade.Along(s).Ahead) : (At(a.Side, a.Back), a.Back > -1.4f ? Unit(Flat(At(0, -6) - At(a.Side, a.Back))) : Unit(Flat(At(0, a.Back - .5f) - At(a.Side, a.Back)))); }
    /// <summary>They go down to the gate before you, always some twenty steps ahead, however fast you walk. There each of them finds its place.</summary>
    private static void Comes(ProjectGame w, Now n, Line l)
    {
        float you = Parade.Find(w.Hunter.Feet).S, end = Stands.Value + 4; l.File = Math.Min(end, Math.Max(l.File + Parade.Pace * .5f / 60, Math.Min(you + Before, l.File + 6f / 60))); bool all = l.File >= end;
        for (int i = 0; i < n.All.Length - 1; i++)
        {
            var a = n.All[i]; var (to, ahead) = Walks(l, a); float far = Far(a.Feet, to), step = Math.Min(far, (far > 3 ? 7f : 2.6f) / 60); if (step > .002f) { a.Feet = Ground.On(a.Feet + Scale(Unit(Flat(to - a.Feet)), step)); a.Went += step; }
            a.Ahead = Turn(a.Ahead, far > 1 ? Unit(Flat(to - a.Feet)) : ahead, .07f); if (far > .06f) all = false; if (a.Kind == Kind.Kasa) a.Lifts = far > .06f ? .30f * MathF.Abs(MathF.Sin(a.Went * 2.4f)) : 0;
        }
        if (n.Ticks % 42 == 0) foreach (var a in n.All) if ((a.Seed + n.Ticks / 42) % 4 == 0) w.Cue(a.Kind switch { Kind.Kasa => "comes-kasa", Kind.Kappa => "comes-kappa", Kind.Wet => "comes-wet", Kind.Armour => "comes-iron", Kind.Doll => "comes-doll", Kind.Lamp => "comes-lamp", _ => "comes-straw" }, a.Feet, .4f);
        if (all) l.File = 0;
    }
    /// <summary>They go out under the trees, two and two, and the one who sat there goes first.</summary>
    private static void Goes(ProjectGame w, Now n, Line l)
    {
        l.Last.Before = l.Last.Feet; float t = l.Leaves / 60f; var first = At(-.2f, -1.5f); if (l.Leaves < 260) Steps(l.Last, l.Leaves < 90 ? At(-2.2f, -1.9f) : first); else Steps(l.Last, At(0, 30));
        for (int i = 0; i < n.All.Length - 1; i++) { var a = n.All[i]; float wait = 2.6f + (a.Back + 1f) * -1.15f + (a.Side > 0 ? 0 : .5f); if (t < wait) continue; var (x, z) = Local(a.Feet); Steps(a, z < -.6f && MathF.Abs(x) > .95f ? At(MathF.Sign(x) * .8f, Math.Min(0, z + .9f)) : At(MathF.Sign(a.Side) * .8f, z + 3)); }
        w.Dog.Visit(Ground.On(l.Last.Feet + Scale(Right(l.Last.Ahead), .8f)), l.Last.Feet + Scale(l.Last.Ahead, 5)); if (l.Leaves % 42 == 0) foreach (var a in n.All) if ((a.Seed + l.Leaves / 42) % 3 == 0) w.Cue(a.Kind switch { Kind.Kasa => "comes-kasa", Kind.Kappa => "comes-kappa", Kind.Wet => "comes-wet", Kind.Armour => "comes-iron", Kind.Doll => "comes-doll", Kind.Lamp => "comes-lamp", _ => "comes-straw" }, a.Feet, .4f);
    }
    private static (float X, float Z) Local(Vector3 p) { var off = Flat(p - Gate.On(0, 0, 0)); return (Dot(off, Way(1, 0)), Dot(off, Way(0, 1))); }
    private static void Steps(Walker a, Vector3 to) { var way = Flat(to - a.Feet); if (Length(way) < .1f) return; way = Unit(way); a.Ahead = Turn(a.Ahead, way, .07f); a.Feet = Ground.On(a.Feet + Scale(way, Parade.Pace / 60)); a.Went += Parade.Pace / 60; }

    // ---------------------------------------------------------------- the picture

    private static readonly Homes.House Hat = new("parade-hat", (m, _, _) =>
    {
        foreach (int s in (int[])[1, -1]) m.Sheet(Homes.Looks.Straw, (u, v) => { float a = u * MathF.Tau * s, r = .30f * v; return new(MathF.Sin(a) * r, .165f - .165f * MathF.Pow(v, 1.15f) - (s < 0 ? .004f : 0) + .003f * MathF.Sin(a * 9), MathF.Cos(a) * r); }, 48, 8, new Vector3(0, s, 0), (u, v) => new(u * 1.8f, v * .3f), (u, v) => new(new Vector3(.62f, .52f, .36f) * (.8f + .2f * MathF.Sin(u * MathF.Tau * 24)) * (s > 0 ? 1 : .5f), 1));
        for (int k = 1; k < 7; k++) { float v = k / 6f; m.Tube(Homes.Looks.Straw, [.. Enumerable.Range(0, 33).Select(i => { float a = i / 32f * MathF.Tau; return new Vector3(MathF.Sin(a) * .30f * v, .168f - .165f * MathF.Pow(v, 1.15f), MathF.Cos(a) * .30f * v); })], _ => .003f, new(.5f, .42f, .3f), 4); }
    }, .5f);
    private static readonly Homes.House Stroke = new("parade-stroke", (m, _, _) => m.Box(Homes.Looks.Clean, new(.012f, .085f, .002f), Matrix4x4.CreateRotationZ(.12f) * Matrix4x4.CreateTranslation(.018f, -.155f, 0), new Vector3(.62f, .02f, .02f), .001f), .3f);
    private static readonly Blade.Limbs Hand = new();

    internal static void Draw(ProjectGame w, Now n, Canvas canvas)
    {
        if (!All.TryGetValue(n, out var l)) return; int which = l.Which;
        // The moon comes over the ridge from one side and lies blue on hats and shoulders.
        float shine = float.Lerp(l.ShineBefore, l.Shine, canvas.Blend);
        canvas.Lights.Add(LocalLight.Point(Gate.On(-6.5f, 5.2f, -6.5f), new Vector3(.36f, .56f, 1) * (64 - 52 * shine), 18) with { Scatter = 0 });
        // Behind the gate the fog is blue and bright, so that the gate and the warm hats stand before it, also for somebody who still comes down the road.
        // When the choice comes it is brighter than anything else in this night. It throws the shadows of all of them over the road towards you, and falls in stripes through the paper.
        Throng.Draw(canvas, l.File, l.Leaves < 0 ? 0 : l.Leaves / 60f);
        canvas.Lights.Add(LocalLight.Point(Gate.On(0, 3.7f, 15), new Vector3(.20f, .42f, 1) * (110 + 900 * shine), 46, shadows: true) with { Scatter = .55f });
        canvas.Lights.Add(LocalLight.Point(Gate.On(0, 15, 6), new Vector3(.16f, .34f, 1) * 260, 32) with { Scatter = .25f });
        if (which >= 0 && !l.Hidden && l.Leaves < 0 && l.Holder != 4)
        {
            var at = canvas.Between(l.Was, l.Is); float turn = float.Lerp(l.TurnBefore, l.Turn, canvas.Blend); var place = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Gate.Wish(which).Draw(canvas, (which < 3 ? Matrix4x4.CreateRotationY(MathF.PI) : Matrix4x4.Identity) * place, moves: true);
            if (l.Red) Stroke.Draw(canvas, Matrix4x4.CreateTranslation(0, 0, .0085f) * place, moves: true);
        }
        // The one with the brush. The back is turned to everybody, and only what the small light reaches is to be seen.
        One(canvas, l.Last, l.Leaves < 0);
    }
    internal static void One(Canvas canvas, Walker last, bool sits, bool light = true, float sleeps = 0, float bows = 0)
    {
        var feet = canvas.Between(last.Before, last.Feet); float yaw = MathF.Atan2(last.Ahead.X, last.Ahead.Z); Folk.People.Draw(canvas, new(last.Id, feet, last.Ahead, null, Sits: sits, Bow: sits ? .22f + .25f * sleeps : .10f + .55f * bows, Idles: false));
        float high = sits ? .755f : 1.405f - .20f * bows;
        // Whoever comes round to see the face sees the brim. It goes down on that side.
        var you = Flat(canvas.Eye - feet); float ahead = Dot(Unit(you), last.Ahead), side = Dot(Unit(you), Right(last.Ahead)), near = Math.Clamp((14 - Length(you)) / 5, 0, 1), hides = near * Math.Clamp((ahead + .55f) * 1.6f, 0, 1) * .62f; Hat.Draw(canvas, Matrix4x4.CreateRotationX((sits ? .30f + .30f * sleeps : .14f + .60f * bows) + hides * Math.Max(.35f, ahead)) * Matrix4x4.CreateRotationZ(hides * side) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(feet + new Vector3(0, high - .04f * hides, 0) + Scale(last.Ahead, sits ? .14f : .08f + .30f * bows) + Scale(you, hides * .10f / Math.Max(1, Length(you)))), moves: true);
        if (!light) return; var lamp = sits ? Gate.Dish + new Vector3(0, .22f, 0) : feet + Scale(last.Ahead, .55f) + new Vector3(0, .85f, 0); float beat = 1 + .06f * MathF.Sin(canvas.Time * 9) + .04f * MathF.Sin(canvas.Time * 21); canvas.Glow(Matrix4x4.CreateScale(.007f, .020f, .007f) * Matrix4x4.CreateTranslation(lamp)); canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .57f, .25f) * .5f * beat, 5) with { Scatter = .3f });
    }

    /// <summary>The hat alone, on the ground, with its brim on one side.</summary>
    internal static void Lies(Canvas canvas, Vector3 at) => Hat.Draw(canvas, Matrix4x4.CreateRotationX(.42f) * Matrix4x4.CreateRotationY(1.1f) * Matrix4x4.CreateTranslation(Ground.On(at) + new Vector3(0, .06f, 0)));

    /// <summary>It lies in both hands, a little turned to the light, with the thumbs over its edges. Whoever keeps it lets it go down into the sleeve.</summary>
    internal static bool Hands(Canvas canvas, ProjectGame w, Blade.Limbs limbs, in Matrix4x4 eyes)
    {
        if (w.Running is not Parade || Parade.Of(w) is not { Row: 4 } n || !All.TryGetValue(n, out var l) || l.Holder != 4 || l.Hidden || l.Which < 0 || l.Leaves >= 0) return false;
        float t = Mantis.Core.Easing.Smooth(Math.Clamp((l.T - 1 + canvas.Blend) / Moves, 0, 1)), down = Mantis.Core.Easing.Smooth(Math.Clamp((l.Tucks - 1 + canvas.Blend) / 26f, 0, 1)); Matrix4x4.Invert(eyes, out var back); var from = Vector3.Transform(canvas.Between(l.Was, l.Is), back); float time = canvas.Time;
        var at = Vector3.Lerp(from, new Vector3(-.015f, -.030f + .002f * MathF.Sin(time * 1.6f), -.43f), t) + new Vector3(.10f, -.34f, .10f) * down; var turn = Matrix4x4.CreateRotationZ(.075f - .5f * down) * Matrix4x4.CreateRotationX(-.52f) * Matrix4x4.CreateRotationY(.40f + .01f * MathF.Sin(time * .9f)); var held = turn * Matrix4x4.CreateTranslation(at);
        int k = 0; foreach (var mesh in Gate.Wish(l.Which).Near) canvas.Scene.Batches.Add(new(mesh, [new((l.Which < 3 ? Matrix4x4.CreateRotationY(MathF.PI) : Matrix4x4.Identity) * held * eyes, Vector4.One)]) { FirstPerson = true, Layers = 1 | Blade.Limbs.Layer, Id = "parade-wish" + k++ });
        // The hands take hold of its two sides, the right one lower than the left.
        Vector3 On(float x, float y) => Vector3.Transform(new Vector3(x, y, 0), held) + new Vector3(0, -.40f, .10f) * (1 - t); static Vector3 Flip(Vector3 v) => new(-v.X, v.Y, v.Z); var up = Vector3.TransformNormal(Vector3.UnitY, turn); var out_ = Vector3.TransformNormal(Vector3.UnitX, turn); var behind = Vector3.TransformNormal(-Vector3.UnitZ, turn);
        { var (a, q, c) = Blade.Limbs.Around(On(Half, -.205f), up, Vector3.Normalize(out_ * .8f + behind * .6f), .0085f); limbs.Right = (a, q, c, 1); } { var (a, q, c) = Blade.Limbs.Around(Flip(On(-Half, -.165f)), Flip(up), Vector3.Normalize(Flip(-out_ * .8f + behind * .6f)), .0085f); limbs.Hand = (a, q, c, 1); }
        limbs.Bare = true; limbs.Twist = 0; limbs.Shoulders = new(0, -.30f, .06f); limbs.Wide = .06f; limbs.Wring = limbs.Off = limbs.Over = limbs.Falls = 0; limbs.Inside = limbs.Sticks = false; limbs.Draw(canvas.Scene, Blade.Strokes.Low, eyes); (limbs.Right, limbs.Hand, limbs.Bare, limbs.Wide) = (null, null, false, 0); return true;
    }
    private const float Half = Gate.Broad / 2 - .004f;

    // ---------------------------------------------------------------- the pilot

    /// <summary>A good player goes to the free place and stands, gives on what others have wished, and keeps what is written about the hunter. A bad one keeps everything.</summary>
    /// <summary>What one does here, for <see cref="Goals"/>.</summary>
    internal static (string Do, Vector3 At) Next(ProjectGame w, Now n) => All.TryGetValue(n, out var l) && l.Leaves >= 0 ? ("Listen to what is read out", Gate.On(-.4f, 2.2f, -2)) : ("Stand in the row before the gate, where the light waits", At(0, Yours) + new Vector3(0, .1f, 0));
    internal static PlayerCommand Guide(ProjectGame w, Now n, Func<Vector3, PlayerCommand, PlayerCommand> look, float skill)
    {
        if (!All.TryGetValue(n, out var l)) return default; var h = w.Hunter; var place = At(0, Yours); if (n.Asks) { var press = skill < .1f || l.Which == 3 && skill > .5f ? Use : Interact; return n.Heard > 160 && n.Ticks % 20 == 0 ? new(Held: press, Pressed: press) : default; }
        var (s, _) = Parade.Find(h.Feet); float far = Far(h.Feet, place); if (far > .35f && l.Leaves < 0) return look((far > 9 ? Parade.On(s + 2.6f) : place) with { Y = h.Eyes.Y - .3f }, new(MoveY: far > 1 ? 1 : .4f)); return look(Gate.On(-.4f, 3.0f, -2), default);
    }
}
