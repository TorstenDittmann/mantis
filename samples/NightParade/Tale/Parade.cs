using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The last row of the night parade. One walks in the middle of it, between two files, down the road before the teacher's hut. There is one rule, and nobody says it: walk as those beside you walk.
/// They go some steps and stand, and before they stand every lantern is lifted. Whoever moves while they stand hears first only their own feet. Then a head turns, then all of them, and then one is asked.
/// Nothing in it needs fast fingers. Facts: "parade.asked" is what one answered: board, name or nobody. "parade.row" is passed, or late when they were further down before one was at their front.
/// </summary>
internal sealed class Parade : Hunt
{
    public override string Id => "parade";
    public override string Title => "The last night";
    public override Place Where => Isle.Of("hermit");
    public override Step[] Steps { get; } = [new("row", Row)];
    /// <summary>Only from the studio, until there is more of it than one row.</summary>
    public override bool Ready(ProjectGame w) => false;

    // ---------------------------------------------------------------- who walks

    internal enum Kind { Lamp, Kasa, Kappa, Armour, Neck, Person }
    internal sealed class Walker(Kind kind, float side, float back, int seed, string id = "")
    {
        public readonly Kind Kind = kind; public readonly float Side = side, Back = back; public readonly int Seed = seed; public readonly string Id = id;
        /// <summary>Went is how far this one has walked, for the legs. Looks is how far the head has turned to whoever does not belong here, from 0 to 1. Lifts is how high a lantern is held, or how high somebody with one leg is in the air.</summary>
        public Vector3 Feet, Before, Ahead = new(0, 0, 1); public float Went, WentBefore, Looks, LooksBefore, Lifts, LiftsBefore, Bows, BowsBefore; public bool Stares;
        /// <summary>The last of them has no place of its own. It walks at your sleeve, wherever you are.</summary>
        public bool Beside => Seed == 15; public float Back_ = back, Side_ = side;
    }

    internal sealed class Now
    {
        public readonly Walker[] All =
        [
            new(Kind.Lamp, -.80f, 0, 1), new(Kind.Armour, 1.15f, .5f, 12), new(Kind.Kasa, -.85f, 1.5f, 5), new(Kind.Person, 1.10f, 1.9f, 4, "umeno/row"), new(Kind.Lamp, 1.12f, 3.1f, 7), new(Kind.Kappa, -.85f, 3.0f, 6), new(Kind.Person, -.80f, 4.5f, 8, "monk/row"), new(Kind.Neck, 1.12f, 4.7f, 9, "otama/row"),
            new(Kind.Lamp, -.86f, 5.9f, 11), new(Kind.Armour, 1.20f, 6.2f, 2), new(Kind.Kasa, -.88f, 7.3f, 10), new(Kind.Person, 1.10f, 7.6f, 13, "suma/row"), new(Kind.Lamp, -.82f, 8.7f, 14), new(Kind.Person, .55f, 9.6f, 15, "aged/row"),
        ];
        /// <summary>How far the first of them is along the road, how fast, and where they are in their step. Lift is how high the lanterns are held.</summary>
        public float S, V; public int Clock, Ticks; public float Lift, Doubt, DoubtBefore; public bool In, Asks, Held; public int Heard, Off, Tall, Alone, Lost, Shown, Glance = -1, Since; public string Said = ""; public readonly HashSet<string> Used = [];
        /// <summary>Where the head on the long neck is, and where it wants to be.</summary>
        public Vector3 Head, HeadBefore, Sees; public float Lid, LidBefore; public bool Shuts; public int Pick = -1;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>How dark it is around them, from 0 to 1.</summary>
    internal static float Dark(ProjectGame w) => w.Running is Parade ? Math.Clamp(Of(w).Ticks / 90f, 0, 1) : 0;
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Dog.Leave(); }

    // ---------------------------------------------------------------- the road

    /// <summary>The road down from the hut, a point for each nine metres, the hut first.</summary>
    private static readonly Lazy<Vector3[]> Road = new(() =>
    {
        var hut = Isle.Of("hermit").At; var gate = Isle.Of("firstgate").At; var bed = Isle.Beds.First(b => b.Any(p => Far(p, hut) < 20) && b.Any(p => Far(p, gate) < 20)).ToList();
        int a = bed.IndexOf(bed.MinBy(p => Far(p, hut))), b = bed.IndexOf(bed.MinBy(p => Far(p, gate))); if (a > b) { bed.Reverse(); (a, b) = (bed.Count - 1 - a, bed.Count - 1 - b); } return [.. bed.Skip(Math.Max(0, a - 3)).Take(b - Math.Max(0, a - 3) + 1)];
    });
    /// <summary>A place on it: so many metres from its beginning, and so many to the right of its middle.</summary>
    internal static Vector3 On(float s, float side = 0) { var (at, ahead) = Along(s); return Ground.On(at + Scale(Right(ahead), side)); }
    internal static (Vector3 At, Vector3 Ahead) Along(float s)
    {
        var r = Road.Value; for (int i = 0; i + 1 < r.Length; i++)
        {
            float one = Far(r[i], r[i + 1]); if (s > one && i + 2 < r.Length) { s -= one; continue; }
            var here = Unit(Flat(r[i + 1] - r[i])); float t = Math.Clamp(s / one, -2, 1); var next = i + 2 < r.Length ? Unit(Flat(r[i + 2] - r[i + 1])) : here; var last = i > 0 ? Unit(Flat(r[i] - r[i - 1])) : here;
            return (Mix(r[i], r[i + 1], t), Unit(t > .5f ? Mix(here, Unit(here + next), (t - .5f) * 2) : Mix(Unit(here + last), here, Math.Max(0, t) * 2)));
        }
        return (r[^1], new(0, 0, 1));
    }
    /// <summary>How far along the road somebody is, and how far beside it.</summary>
    internal static (float S, float Side) Find(Vector3 p)
    {
        var r = Road.Value; float s = 0, best = 1e9f, at = 0, side = 0; for (int i = 0; i + 1 < r.Length; i++)
        {
            float one = Far(r[i], r[i + 1]); var way = Unit(Flat(r[i + 1] - r[i])); var off = Flat(p - r[i]); float t = Math.Clamp(Dot(off, way), 0, one), far = Length(off - Scale(way, t)); if (far < best) (best, at, side) = (far, s + t, Dot(off, Right(way))); s += one;
        }
        return (at, side);
    }

    // ---------------------------------------------------------------- how they go

    /// <summary>They go so many ticks and stand so many. The lanterns rise so long before they stand, and sink so long before they go.</summary>
    internal const int Goes = 250, Stands = 130, Tells = 46; internal const float Pace = 1.05f, Long = 9.6f;
    /// <summary>A step of theirs, in ticks. All of them put their feet down together.</summary>
    internal const int Beat = 42;

    private static void Walks(ProjectGame w, Now n)
    {
        foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows);
        if (!n.Held) n.Clock++; int k = n.Clock % (Goes + Stands); bool goes = k < Goes && !n.Held; n.V += Math.Clamp((goes ? Pace : 0) - n.V, -.035f, .035f); n.S += n.V / 60;
        bool up = k > Goes - Tells && k < Goes + Stands - Tells; if (!n.Held && k == Goes - Tells) w.Cue("paper", n.All[0].Feet + new Vector3(0, 1.4f, 0), .5f); n.Lift += ((up ? 1 : 0) - n.Lift) * .07f;
        bool falls = goes && k % Beat == Beat / 2 && n.V > .4f; float air = goes ? (k + Beat / 2) % Beat / (float)Beat : 0;
        foreach (var a in n.All)
        {
            if (a.Beside)
            {
                // It takes its time, and never comes nearer than a hand.
                var (at, off) = Find(w.Hunter.Feet); if (n.In && !n.Held) { a.Back_ -= Math.Clamp(at + .46f - (n.S - a.Back_), -.6f, .6f) / 60 * (n.V / Pace) * 1.6f; a.Side_ += (Math.Clamp(off + .64f, .36f, .72f) - a.Side_) * .02f; }
            }
            float s = n.S - a.Back_; var (_, ahead) = Along(s); a.Ahead = a.Went == 0 ? ahead : Turn(a.Ahead, ahead, .03f); a.Feet = On(s, a.Side_); a.Went += n.V / 60;
            a.Lifts = a.Kind == Kind.Lamp ? n.Lift : a.Kind == Kind.Kasa ? .30f * 4 * air * (1 - air) * Math.Min(1, n.V / Pace) : 0;
            float to = a.Stares ? 1 : 0; a.Looks += (to - a.Looks) * .045f; a.Bows += ((n.Glance > 0 && a.Kind != Kind.Neck && Far(a.Feet, n.Head) < 4.6f ? 1 : 0) - a.Bows) * .06f;
        }
        // One hears the row as one foot: iron on this side, wood on that, and something wet.
        if (falls) foreach (var a in n.All) if ((a.Seed + k / Beat) % 3 == 0) w.Cue(a.Kind switch { Kind.Kasa => "geta", Kind.Kappa => "kappa-step", Kind.Armour => "bar-knock", Kind.Lamp => "paper", _ => "sandal" }, a.Feet, a.Kind == Kind.Lamp ? .15f : .45f);
    }

    /// <summary>The head on the long neck goes along with the row. Now and then it comes back over all of them, and looks.</summary>
    private static void Looks(ProjectGame w, Now n)
    {
        var her = n.All.First(a => a.Kind == Kind.Neck); n.HeadBefore = n.Head; var h = w.Hunter; float s = n.S - her.Back;
        var home = her.Feet + new Vector3(0, 1.475f, 0) + Scale(her.Ahead, .035f); if (n.S < First + Long + Shows && !n.Asks) { n.Head = n.HeadBefore = home; n.Sees = home + Scale(her.Ahead, 5); n.Glance = -1; return; } if (n.Shown == 0) n.Shown = n.Ticks; var goal = home; var sees = home + Scale(her.Ahead, 5);
        int k = (n.Ticks - n.Shown + 500) % 1020; n.Glance = -1; if (n.Asks || n.Said != "" && n.Since < 200) { goal = h.Eyes + Scale(Flat(h.Ahead), .95f) + new Vector3(0, .02f, 0); sees = h.Eyes; }
        else if (k > 560 && k < 1010) { float t = (k - 560) / 460f; n.Glance = k - 560; goal = On(n.S - her.Back - (Long - her.Back) * (.5f - .5f * SinCos(t * Math.Tau).Cos), .25f) + new Vector3(0, 1.95f + .35f * SinCos(t * Math.PI).Sin, 0); sees = n.In && Far(goal, h.Feet) < 6 ? h.Eyes : goal + Scale(her.Ahead, -4) - new Vector3(0, 1.6f, 0); }
        if (n.Head == default) n.Head = n.HeadBefore = home; var way = goal - n.Head; float far = Length(way), most = n.Asks ? 3.6f : 2.6f; n.Head += Scale(way, Math.Min(.05f, most / 60 / Math.Max(.01f, far))) + Scale(her.Ahead, n.V / 60 * .8f); n.Sees = n.Sees == default ? sees : Mix(n.Sees, sees, .06f);
    }
    /// <summary>How far every light around one has gone out.</summary>
    internal static float Lid(ProjectGame w, float blend) => w.Running is Parade ? Easing.Smooth(float.Lerp(Of(w).LidBefore, Of(w).Lid, blend)) : 0;
    /// <summary>Between two files one makes small steps, and whoever runs only runs into a back. While they stand there is no way through: one pushes against sleeves. And where they have begun to stare they close up.</summary>
    internal static float Close(ProjectGame w, bool run) => w.Running is not Parade || Of(w) is not { In: true } n ? 1 : n.V < Pace * .5f ? .05f : (run ? .26f : w.Hunter.Crouched ? .62f : .43f) * (n.Doubt > .26f ? .8f : 1);
    /// <summary>Whether her head is not where a head belongs.</summary>
    internal static bool Out(Now n) => Length(n.Head - n.All.First(a => a.Kind == Kind.Neck).Feet - new Vector3(0, 1.475f, 0)) > .09f;
    /// <summary>Whether that head sees the hunter just now. Then all of them bow, and whoever does not is seen.</summary>
    internal static bool Watched(ProjectGame w, Now n) => n.Glance > 40 && Length(n.Head - w.Hunter.Eyes) < 5.5f;

    // ---------------------------------------------------------------- the one rule

    private static void Judges(ProjectGame w, Now n)
    {
        var h = w.Hunter; n.DoubtBefore = n.Doubt; var (s, side) = Find(h.Feet); n.In = s < n.S + .8f && s > n.S - Long - 1.2f && MathF.Abs(side) < 2.6f; if (n.Said != "" && n.Since++ < 260) return;
        float speed = Far(h.Feet, h.FeetBefore) * 60, near = n.All.Min(a => Far(a.Feet, h.Feet)); float gain = -.0014f;
        if (n.In)
        {
            bool stand = n.V < .12f, go = n.V > Pace * .8f; bool off = stand && speed > .12f || go && speed < .2f; n.Off = off ? n.Off + 1 : Math.Max(0, n.Off - 3);
            // The first moments of it cost nothing. Everybody is late once.
            if (stand && speed > .12f && n.Off > 46) gain = .0085f; else if (go && speed < .2f && n.Off > 80) gain = .0032f;
            n.Tall = Watched(w, n) && !h.Crouched ? n.Tall + 1 : 0; if (n.Tall > 50) gain = MathF.Max(gain, .0060f); if (h.Guarding || h.Act is Act.Draw or Act.Cut || h.Bow.Drawn > 0) gain = .03f;
            // One's own feet, alone.
            if (stand && speed > .12f && ++n.Alone % 24 == 1 && n.Off > 8) { w.Cue("sandal", h.Feet, 1); w.Cue("cloth", h.Eyes + Scale(Right(h.Ahead), n.Alone % 48 == 1 ? .4f : -.4f) - new Vector3(0, .4f, 0), .8f); }
        }
        else if (near < 4 && s > n.S - Long - 1) gain = .0030f; else gain = -.004f;
        n.Doubt = Math.Clamp(n.Doubt + gain, 0, 1);
        // First those who are nearest turn round, and later everybody.
        foreach (var a in n.All) { float far = Far(a.Feet, h.Feet); a.Stares = n.Doubt > .62f || n.Doubt > .26f && far < 3.1f; }
        if (n.Doubt > .26f && n.DoubtBefore <= .26f) w.Cue("silk-tightens", n.All.MinBy(a => Far(a.Feet, h.Feet))!.Feet + new Vector3(0, 1.3f, 0), .5f); if (n.Doubt > .62f && n.DoubtBefore <= .62f) w.Cue("bar-knock", h.Feet + Scale(h.Ahead, -2), .7f);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; if (n.S == 0) return; Walks(w, n); if (!n.Asks) Judges(w, n); Looks(w, n); n.LidBefore = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts ? 1 : -1) / 26f, 0, 1);
    }

    // ---------------------------------------------------------------- the row

    private static Func<bool> For(int ticks) { int t = 0; return () => ++t > ticks; }
    private const float First = 27, Down = 96, Shows = 13;

    private static IEnumerable<Func<bool>> Row(ProjectGame w)
    {
        var n = Of(w); w.Facts.Remove("parade.asked"); w.Facts.Remove("parade.row"); if (w.Hour is > 4.5f and < 20) w.Hour = 23.4f; w.Hunter.Lamp.Lit = false; n.S = First + Long; w.Dog.Visit(Isle.Of("hermit").At, On(First + 20));
        foreach (var a in n.All) { a.Feet = a.Before = On(n.S - a.Back, a.Side); (a.Back_, a.Side_) = (a.Back, a.Side); a.Ahead = Along(n.S - a.Back).Ahead; }
        while (true)
        {
            yield return () => n.Doubt >= 1 || n.S > First + Long + Down || Passed(w, n); if (n.Doubt < 1) break;
            // Everybody stands. The head comes down to where yours is.
            n.Held = n.Asks = true; n.Said = ""; n.Heard = 0; foreach (var a in n.All) a.Stares = true; w.Cue("bar-knock", w.Hunter.Feet, .8f); yield return For(70); w.Speak("“What do they call you?”", 100000);
            int t = 0; yield return () => n.Said != "" || ++t > 900; string said = n.Said == "" ? "nobody" : n.Said; w.Facts["parade.asked"] = said; n.Asks = false; n.Said = said; n.Since = 0;
            if (!n.Used.Add(said))
            {
                // The same answer is good once. Then every light goes out, and they walk past on both sides, and not one of them touches you. When one sees again they are far down the road, and nearer to the town.
                w.Speak("“We have had that one,” she says.", 170); yield return For(150); n.Shuts = true; w.Cue("lamp-out", w.Hunter.Eyes, 1); foreach (var a in n.All) a.Stares = false; yield return For(40);
                for (int k = 0; k < 9; k++) { var at = w.Hunter.Feet + Scale(Right(w.Hunter.Ahead), k % 2 == 0 ? .8f : -.8f) + Scale(w.Hunter.Ahead, -2 + k * .5f); w.Cue(k % 3 == 0 ? "geta" : k % 3 == 1 ? "cloth" : "kappa-step", at, .9f); yield return For(17); }
                n.S = Math.Min(First + Long + Down - 8, MathF.Max(n.S, Find(w.Hunter.Feet).S + Long + 17)); n.Clock = 0; n.V = 0; n.Doubt = 0; foreach (var a in n.All) { a.Feet = a.Before = On(n.S - a.Back, a.Side); (a.Back_, a.Side_) = (a.Back, a.Side); a.Ahead = Along(n.S - a.Back).Ahead; a.Looks = a.LooksBefore = 0; } n.Head = default; n.Sees = default; n.Shown = 0; n.Used.Clear(); n.Lost++;
                n.Held = false; n.Shuts = false; n.Said = ""; continue;
            }
            w.Speak(said == "board" ? "“Buried,” she says to the others." : said == "name" ? "“That one is here,” she says." : "“Nobody,” she says, and looks for him.", 210);
            // Whoever is nobody is looked for once more, and sooner.
            n.Doubt = said == "nobody" ? .50f : 0; yield return For(150); foreach (var a in n.All) a.Stares = false; n.Held = false; yield return For(120); n.Said = "";
        }
        // Whoever comes out at the front has only the dark before them, and the next lights further down.
        w.Facts["parade.row"] = Passed(w, n) ? "passed" : "late"; w.Finish(Verdict.None); w.Facts.Remove("hunt.parade");
    }
    private static bool Passed(ProjectGame w, Now n) => n.S > First + Long + 1 && Find(w.Hunter.Feet).S > n.S + 3.5f;

    // ---------------------------------------------------------------- the answer

    private static IEnumerable<(PlayerButtons Press, string Text, string Does)> Sayings(ProjectGame w)
    {
        if (Wake.Name(w) != "") yield return (Interact, "[look] Show the board from your grave", "board");
        if (w.Fact("roads.lost") is { Length: > 0 } lost) yield return (Reload | Inventory, lost == "tokuji" ? "[scroll] “Tokuji.”" : "[scroll] “Genpachi.”", "name");
        yield return (Use, "[charm] “Nobody.”", "nobody");
    }
    public override bool Asks(ProjectGame w) => Of(w) is { Asks: true, Heard: > 70 } || Of(w).Asks && Of(w).Heard > 0 && w.VoiceTicks > 0;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Sayings(w).Select(s => (s.Text, ""))];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (!n.Asks) { n.Heard = 0; return false; } if (++n.Heard < 100 || n.Said != "") return true;
        foreach (var (press, _, does) in Sayings(w)) if ((input.Pressed & press) != 0) { n.Said = does; if (does == "board") w.Cue("wood", w.Hunter.Eyes, .5f); break; }
        return true;
    }

    public override void Draw(ProjectGame w, Canvas canvas) => ParadePicture.Draw(w, Of(w), canvas);

    // ---------------------------------------------------------------- the pilot

    /// <summary>For the studio: behind the last of them, and where one looks.</summary>
    internal static (Vector3 At, Vector3 To) From(string step) => step == "side" ? (On(First + Long + 3, 5.5f), On(First + Long - 4)) : step == "front" ? (On(First + Long + 9), On(First + Long)) : step == "in" ? (On(First + 5.2f), On(First + 14)) : (On(First - 3.5f), On(First + 10));

    /// <summary>A good player goes when they go and stands when they stand, and is quicker than they are while nobody looks. A bad one sees it late. Without any skill one walks through as if nobody were there.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 2.999f);
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .10, -.05, .05), LookY = Math.Clamp((pitch - h.Pitch) * .10, -.05, .05) }; }
        if (n.S == 0) return default; if (n.Asks) { var press = Sayings(w).ElementAt(n.Pick % Sayings(w).Count()).Press & (Interact | Reload | Use); return Look(n.Head, n.Heard > 130 && n.Ticks % 30 == 0 ? new(Held: press, Pressed: press) : default); }
        var (s, _) = Find(h.Feet); int late = (int)(8 + 60 * (1 - skill)), k = (n.Clock - late + Goes + Stands) % (Goes + Stands); bool goes = k < Goes - 6 && n.Clock > late, first = s < n.S - Long - 1.5f; var to = On(s + 2.6f); bool low = false;
        if (skill < .1f) goes = true; else if (!first) { low = Watched(w, n) && skill > .5f || n.Glance > 0 && skill > .9f && Far(n.Head, h.Feet) < 6.5f; }
        return Look(to with { Y = h.Eyes.Y - .1f }, new(MoveY: goes || first ? 1 : 0, Held: low ? Crouch : default));
    }
}
