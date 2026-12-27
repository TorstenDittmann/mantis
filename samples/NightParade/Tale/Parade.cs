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
/// The second row is wet. Their arms hang down to the road, and one of them lays itself across the way with an open hand. It opens and closes, as slowly as somebody asleep breathes. A fist holds nothing:
/// then one goes past. Whoever walks into the open hand is held for a while. Who gives it a ladle without a bottom has peace, because it has something to do until the morning.
/// The third row makes no sound at all. All of them wear baskets, and none of them breathes. While they walk, straw rubs on straw and nobody notices a breath. While they stand, it hangs in the light, and they turn to it.
/// The fourth row reaches to one's knee. All of them are dolls, and what they would like to have is the dog. It runs along outside in the dark, and one hears its bell. While they stand, somebody among them whistles, exactly as one whistles oneself. Then it comes, unless it hears the right one.
/// Who has the small coat puts it on the dog, and then it is one of theirs.
/// Nothing in it needs fast fingers. Facts: "parade.asked" is what one answered: board, name or nobody. "parade.row", "parade.wet" and "parade.breath" are passed, or late when they were further down before one was at their front. "parade.held" is how often a hand held one, "parade.gave" the ladle that it got. "parade.dolls" is the fourth row, and "parade.lured" how often the dog came to the wrong whistle.
/// </summary>
internal sealed partial class Parade : Hunt
{
    public override string Id => "parade";
    public override string Title => "The last night";
    public override Place Where => Isle.Of("hermit");
    public override Step[] Steps { get; } = [new("row", w => Row(w, 0)), new("wet", w => Row(w, 1)), new("breath", w => Row(w, 2)), new("dolls", w => Row(w, 3)), new("gate", Reading.Step), new("front", Front.Step), new("street", Doors.Step), new("dark", Round.Step)];
    /// <summary>It begins with the last stroke on the post in the hut. See <see cref="Eve"/>.</summary>
    public override bool Ready(ProjectGame w) => Eve.Comes(w) || After.Comes(w);
    /// <summary>Somebody plays this night from its beginning to its end. In the studio each row ends by itself.</summary>
    internal static bool Whole(ProjectGame w) => Eve.Cut(w);

    // ---------------------------------------------------------------- who walks

    internal enum Kind { Lamp, Kasa, Kappa, Armour, Neck, Person, Wet, Doll }
    internal sealed class Walker(Kind kind, float side, float back, int seed, string id = "")
    {
        public readonly Kind Kind = kind; public readonly float Side = side, Back = back; public readonly int Seed = seed; public readonly string Id = id;
        /// <summary>Went is how far this one has walked, for the legs. Looks is how far the head has turned to whoever does not belong here, from 0 to 1. Lifts is how high a lantern is held, or how high somebody with one leg is in the air.</summary>
        public Vector3 Feet, Before, Ahead = new(0, 0, 1); public float Went, WentBefore, Looks, LooksBefore, Lifts, LiftsBefore, Bows, BowsBefore; public bool Stares;
        /// <summary>The last of them has no place of its own. It walks at your sleeve, wherever you are.</summary>
        public bool Beside => Seed == 15; public Vector3? Takes; public float Took; /* only in the dark: what a lantern or somebody from the pond does and since when, and how far one has fallen apart */ public string Act = ""; public int Since, Nods; public float Fell, FellBefore, Wide; public float Back_ = back, Side_ = side;
    }

    internal sealed class Now
    {
        /// <summary>Which row this is, from the end of the parade: 0 is the last.</summary>
        public int Row; public float Fore, ForeBefore; public float From = First; public Walker[] All = Last();
        /// <summary>They go so many ticks and stand so many. Each row has its own beat.</summary>
        public int Goes => Row switch { 0 => 250, 1 => 210, 2 => 230, _ => 200 }; public int Stands => Row switch { 0 => 130, 1 => 170, 2 => 270, _ => 250 };
        public static Walker[] Last() =>
        [
            new(Kind.Lamp, -.80f, 0, 1), new(Kind.Armour, 1.15f, .5f, 12), new(Kind.Kasa, -.85f, 1.5f, 5), new(Kind.Person, 1.10f, 1.9f, 4, "umeno/row"), new(Kind.Lamp, 1.12f, 3.1f, 7), new(Kind.Kappa, -.85f, 3.0f, 6), new(Kind.Person, -.80f, 4.5f, 8, "monk/row"), new(Kind.Neck, 1.12f, 4.7f, 9, "otama/row"),
            new(Kind.Lamp, -.86f, 5.9f, 11), new(Kind.Armour, 1.20f, 6.2f, 2), new(Kind.Kasa, -.88f, 7.3f, 10), new(Kind.Person, 1.10f, 7.6f, 13, "suma/row"), new(Kind.Lamp, -.82f, 8.7f, 14), new(Kind.Person, .55f, 9.6f, 15, "aged/row"),
        ];
        /// <summary>The wet ones. Whoever stands at one of the three hands is on the left.</summary>
        public static Walker[] Wet() =>
        [
            new(Kind.Lamp, .95f, 0, 1), new(Kind.Wet, -1.02f, 1.1f, 21, "drowned/wet1"), new(Kind.Kappa, 1.05f, 1.6f, 6), new(Kind.Wet, 1.10f, 2.9f, 22, "drowned/wet2"), new(Kind.Lamp, -.98f, 3.0f, 11), new(Kind.Wet, -1.02f, 4.1f, 23, "drowned/wet3"),
            new(Kind.Lamp, 1.02f, 5.2f, 7), new(Kind.Wet, 1.08f, 6.3f, 24, "drowned/wet4"), new(Kind.Wet, -1.02f, 7.0f, 25, "drowned/wet5"), new(Kind.Lamp, -.95f, 8.6f, 14), new(Kind.Wet, 1.05f, 8.9f, 26, "drowned/wet6"), new(Kind.Wet, .55f, 9.6f, 15, "drowned/wet7"),
        ];
        /// <summary>The quiet ones. Two lanterns, and the rest are baskets.</summary>
        public static Walker[] Quiet() =>
        [
            new(Kind.Person, -.86f, 0, 31, "monk/quiet1"), new(Kind.Person, .92f, .7f, 32, "umeno/quiet2"), new(Kind.Lamp, -.95f, 1.7f, 1), new(Kind.Person, .90f, 2.4f, 33, "monk/quiet3"), new(Kind.Person, -.88f, 3.2f, 34, "suma/quiet4"), new(Kind.Person, .94f, 4.2f, 35, "monk/quiet5"),
            new(Kind.Person, -.86f, 5.0f, 36, "monk/quiet6"), new(Kind.Lamp, .98f, 5.9f, 7), new(Kind.Person, -.90f, 6.6f, 37, "umeno/quiet7"), new(Kind.Person, .90f, 7.5f, 38, "monk/quiet8"), new(Kind.Person, -.85f, 8.4f, 39, "aged/quiet9"), new(Kind.Person, .55f, 9.6f, 15, "monk/quiet10"),
        ];
        /// <summary>The small ones: two files of ten, a lantern that is held no higher than their heads, and one that walks at your sleeve.</summary>
        public static Walker[] Small() => [new(Kind.Lamp, -.98f, 1.6f, 1), new(Kind.Lamp, 1.0f, 3.9f, 11), new(Kind.Lamp, -1.0f, 6.4f, 7), new(Kind.Lamp, 1.0f, 8.7f, 14), .. Enumerable.Range(0, 22).Select(i => new Walker(Kind.Doll, (i % 2 == 0 ? -1 : 1) * (.62f + .10f * (i * 5 % 4)), .42f * i + .12f * (i * 7 % 3), 41 + i)), new(Kind.Doll, .45f, 9.6f, 15)];
        /// <summary>The dog out in the dark: where it is, and how far it has come in to the wrong whistle, from 0 to 1. Calls counts since that whistle, Answered since yours. Lured is while it sits in the middle of them, Dressed when it wears the small coat.</summary>
        public Vector3 Dog; public float Pull, DogS; public int Calls, Answered = 999, Whistles, Lures; public bool Lured, Dressed;
        /// <summary>How many breaths they have seen, how many of them while they stood, and where the last one hangs, for as long as they look at it.</summary>
        public int Breaths, Seen, Looking; public Vector3 Cloud; public bool Towel;
        /// <summary>The arm across the way: which of the three, how far it is out, how far it is closed, where in its breath it is, how long it still holds you, and how long you have pushed against it. Gave is what it got instead of you.</summary>
        public int Hand = 2, Breath, Holds, Pushes, Caught; public float Out, OutBefore, Fist, FistBefore, Level = .98f, LevelBefore = .98f; public string Gave = "";
        /// <summary>How far the first of them is along the road, how fast, and where they are in their step. Lift is how high the lanterns are held.</summary>
        public float S, V; public int Clock, Ticks, Honours; public bool Greeted; public float Lift, Doubt, DoubtBefore; public bool In, Asks, Held; public int Heard, Left, Off, Tall, Alone, Lost, Shown, Glance = -1, Since; public string Said = ""; public readonly HashSet<string> Used = [];
        /// <summary>Where the head on the long neck is, and where it wants to be.</summary>
        public Vector3 Head, HeadBefore, Sees; public float Lid, LidBefore; public bool Shuts; public int Pick = -1;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>How dark it is around them, from 0 to 1.</summary>
    internal static float Dark(ProjectGame w) => w.Running is Parade ? Math.Clamp(Of(w).Ticks / 90f, 0, 1) * (Of(w).Row switch { 5 => 1 - Front.Dawn(Of(w)), 6 => .45f, 7 => .62f, _ => 1 }) : 0;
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
    internal const int Tells = 46; internal const float Pace = 1.05f, Long = 9.6f;
    /// <summary>A step of theirs, in ticks. All of them put their feet down together.</summary>
    internal const int Beat = 42;

    private static void Walks(ProjectGame w, Now n)
    {
        foreach (var a in n.All) (a.Before, a.WentBefore, a.LooksBefore, a.LiftsBefore, a.BowsBefore) = (a.Feet, a.Went, a.Looks, a.Lifts, a.Bows);
        Greets(w, n); if (!n.Held) n.Clock++; int k = n.Clock % (n.Goes + n.Stands); bool goes = k < n.Goes && !n.Held; n.V += Math.Clamp((goes ? Pace : 0) - n.V, -.035f, .035f); n.S += n.V / 60;
        bool up = k > n.Goes - Tells && k < n.Goes + n.Stands - Tells; if (!n.Held && k == n.Goes - Tells && n.Row != 2) w.Cue("paper", n.All[0].Feet + new Vector3(0, 1.4f, 0), .5f); n.Lift += ((n.Asks ? -1.9f : up || n.Honours > 0 ? 1 : 0) - n.Lift) * .07f; // for the question they hold the lanterns low, and she is lit from below
        bool falls = goes && k % Beat == Beat / 2 && n.V > .4f; float air = goes ? (k + Beat / 2) % Beat / (float)Beat : 0;
        foreach (var a in n.All)
        {
            if (a.Beside)
            {
                // It takes its time, and never comes nearer than a hand.
                var (at, off) = Find(w.Hunter.Feet); if (n.In && !n.Held) { a.Back_ -= Math.Clamp(at + .46f - (n.S - a.Back_), -.6f, .6f) / 60 * (n.V / Pace) * 1.6f; a.Side_ += (Math.Clamp(off + .64f, .36f, .72f) - a.Side_) * .02f; }
            }
            float s = n.S - a.Back_; var (_, ahead) = Along(s); bool bows = n.Honours is > 30 and < Honour - 40 && Known(w, a); a.Nods = bows ? a.Nods + 1 : 0; if (n.Honours > 0 && Known(w, a)) ahead = Unit(Flat(Isle.Of("hermit").At - a.Feet)); a.Ahead = a.Went == 0 ? ahead : Turn(a.Ahead, ahead, .03f); a.Feet = On(s, a.Side_); a.Went += n.V / 60;
            a.Lifts = a.Kind == Kind.Lamp ? n.Lift : a.Kind == Kind.Kasa ? .30f * 4 * air * (1 - air) * Math.Min(1, n.V / Pace) : 0;
            float to = a.Stares ? 1 : 0; a.Looks += (to - a.Looks) * .045f; a.Bows += ((n.Glance > 0 && a.Kind != Kind.Neck && Far(a.Feet, n.Head) < 4.6f || bows ? 1 : 0) - a.Bows) * .06f;
        }
        // One hears the row as one foot: iron on this side, wood on that, and something wet.
        if (falls && n.Row != 2 || n.Row == 3 && goes && n.V > .4f && k % 14 == 0) foreach (var a in n.All) if ((a.Seed + k / Beat) % 3 == 0) w.Cue(a.Kind switch { Kind.Kasa => "geta", Kind.Kappa => "kappa-step", Kind.Wet => "wade", Kind.Doll => "cloth", Kind.Armour => "bar-knock", Kind.Lamp => "paper", _ => "sandal" }, a.Feet, a.Kind == Kind.Lamp ? .15f : .45f);
    }

    /// <summary>Whoever has mended the hut sees them stop before it for the length of a breath, with the lanterns up. Those with whom one has settled turn to the house and bow. They do not bow to anybody who stands there. Fact "own.done" comes from the house.</summary>
    private const int Honour = 210;
    private static void Greets(ProjectGame w, Now n)
    {
        if (n.Honours > 0) { if (n.Honours == Honour - 34) foreach (var a in n.All) if (Known(w, a)) w.Cue("cloth", a.Feet + new Vector3(0, 1, 0), .5f); if (--n.Honours == 0) n.Held = false; return; }
        if (n.Row != 0 || n.Greeted || n.Ticks < 75) return; n.Greeted = true; if (w.Fact("own.done") == "" || n.In && w.Fact("own.done") != "studio" || n.Held) return; n.Honours = Honour; n.Held = true; w.Cue("paper", n.All[0].Feet + new Vector3(0, 1.4f, 0), .7f);
    }
    private static bool Known(ProjectGame w, Walker a) => a.Kind switch { Kind.Kappa => w.Fact("hunt.mill") == "settled", Kind.Lamp => w.Fact("hunt.lantern") == "settled" || a.Seed == 1, Kind.Kasa => w.Fact("kasa") == "home", Kind.Person => a.Id.StartsWith("umeno") || a.Id.StartsWith("otama") && w.Fact("otama") is "told" or "quiet", _ => false };

    /// <summary>The head on the long neck goes along with the row. Now and then it comes back over all of them, and looks.</summary>
    private static void Looks(ProjectGame w, Now n)
    {
        if (n.All.FirstOrDefault(a => a.Kind == Kind.Neck) is not { } her) return; n.HeadBefore = n.Head; var h = w.Hunter; float s = n.S - her.Back;
        var home = her.Feet + new Vector3(0, 1.475f, 0) + Scale(her.Ahead, .035f); if (n.S < n.From + Long + Shows && !n.Asks) { n.Head = n.HeadBefore = home; n.Sees = home + Scale(her.Ahead, 5); n.Glance = -1; return; } if (n.Shown == 0) n.Shown = n.Ticks; var goal = home; var sees = home + Scale(her.Ahead, 5);
        int k = (n.Ticks - n.Shown + 500) % 1020; n.Glance = -1; if (n.Asks || n.Said != "" && n.Since < 200) { goal = h.Eyes + Scale(Flat(h.Ahead), .95f) + new Vector3(0, .02f, 0); sees = h.Eyes; }
        else if (k > 560 && k < 1010) { float t = (k - 560) / 460f; n.Glance = k - 560; goal = On(n.S - her.Back - (Long - her.Back) * (.5f - .5f * SinCos(t * Math.Tau).Cos), .25f) + new Vector3(0, 1.95f + .35f * SinCos(t * Math.PI).Sin, 0); sees = n.In && Far(goal, h.Feet) < 6 ? h.Eyes : goal + Scale(her.Ahead, -4) - new Vector3(0, 1.6f, 0); }
        if (n.Head == default) n.Head = n.HeadBefore = home; var way = goal - n.Head; float far = Length(way), most = n.Asks ? 3.6f : 2.6f; n.Head += Scale(way, Math.Min(.05f, most / 60 / Math.Max(.01f, far))) + Scale(her.Ahead, n.V / 60 * .8f); n.Sees = n.Sees == default ? sees : Mix(n.Sees, sees, .06f);
    }
    /// <summary>How far every light around one has gone out.</summary>
    /// <summary>How loud the drums of the row are. They come nearer with the gate, and where everybody stands they have stopped.</summary>
    internal static float Drums(ProjectGame w) => w.Running is Parade && Of(w) is { Row: 4 } n && Reading.File(n) > 0 ? .25f + .75f * Math.Clamp(1 - (Far(w.Hunter.Feet, Mountain.Gate.On(0, 0, 0)) - 25) / 190, 0, 1) : 0;
    /// <summary>Each row brings its own colour along: the wet ones green like a pond, those with the baskets the violet of frost, the small ones the red of an old cloth.</summary>
    internal static Vector3 Hue(int row) => row switch { 1 => new(.10f, .72f, .62f), 2 => new(.44f, .38f, 1), 3 => new(.80f, .24f, .62f), _ => new(.16f, .34f, 1) };
    /// <summary>The same for the moon.</summary>
    internal static Vector3 Moon(ProjectGame w) => w.Running is Parade ? Of(w).Row switch { 1 => new(-.40f, .10f, -.18f), 2 => new(.16f, -.06f, .22f), 3 => new(.50f, -.16f, .02f), _ => default } : default;
    /// <summary>How high the fog lies in the rows on the road down from the hut: never higher than the road some steps ahead.</summary>
    internal static float? Low(ProjectGame w, Vector3 eye) { if (w.Running is not Parade || Of(w) is not { Row: < 4 }) return null; float s = Find(eye).S; return MathF.Min(eye.Y - 1.45f, (On(s + 14).Y + On(s + 24).Y + On(s + 34).Y) / 3 + .2f); }
    /// <summary>How clear the night is: on the way down to the first gate one has to see the lanterns that go ahead, and behind it the whole road.</summary>
    internal static float Wide(ProjectGame w) => w.Running is Parade ? Of(w) switch { { Row: 4 } n when Reading.File(n) > 0 => Math.Clamp(Far(w.Hunter.Feet, Mountain.Gate.On(0, 0, 0)) / 25 - .6f, 0, 1), { Row: 5 } => 1, _ => 0 } : 0;
    /// <summary>The same for the mist. At the gate some of it stays away too, or the last steps before the light would be the darkest of the way.</summary>
    internal static float Thin(ProjectGame w) => w.Running is Parade && Of(w).Row == 4 ? MathF.Max(.55f, Wide(w)) : Wide(w);
    internal static float Lid(ProjectGame w, float blend) => w.Running is Parade ? Easing.Smooth(float.Lerp(Of(w).LidBefore, Of(w).Lid, blend)) : 0;
    /// <summary>Between two files one makes small steps, and whoever runs only runs into a back. While they stand there is no way through: one pushes against sleeves. And where they have begun to stare they close up.</summary>
    internal static float Close(ProjectGame w, bool run) => w.Running is not Parade || Of(w) is not { In: true } n ? 1 : n.V < Pace * .5f ? .05f : (run ? .26f : w.Hunter.Crouched ? .62f : n.Row > 0 ? .52f : .43f) * (n.Doubt > .26f ? .8f : 1);
    /// <summary>Whether her head is not where a head belongs.</summary>
    internal static bool Out(Now n) => n.All.FirstOrDefault(a => a.Kind == Kind.Neck) is { } her && Length(n.Head - her.Feet - new Vector3(0, 1.475f, 0)) > .09f;
    /// <summary>Whether that head sees the hunter just now. Then all of them bow, and whoever does not is seen.</summary>
    internal static bool Watched(ProjectGame w, Now n) => n.Glance > 40 && Length(n.Head - w.Hunter.Eyes) < 5.5f;

    // ---------------------------------------------------------------- the one rule

    private static void Judges(ProjectGame w, Now n)
    {
        var h = w.Hunter; n.DoubtBefore = n.Doubt; var (s, side) = Find(h.Feet); n.In = s < n.S + .8f && s > n.S - Long - 1.2f && MathF.Abs(side) < 2.6f; if (n.Said != "" && n.Since++ < 260) return;
        float speed = Far(h.Feet, h.FeetBefore) * 60, near = n.All.Min(a => Far(a.Feet, h.Feet)); float gain = n.Row == 2 ? -.0006f : -.0014f;
        if (n.In)
        {
            bool stand = n.V < .12f, go = n.V > Pace * .8f; bool off = stand && speed > .12f || go && speed < .2f; n.Off = off ? n.Off + 1 : Math.Max(0, n.Off - 3);
            // The first moments of it cost nothing. Everybody is late once.
            if (stand && speed > .12f && n.Off > 46) gain = .0085f; else if (go && speed < .2f && n.Off > 80) gain = .0032f;
            n.Tall = Watched(w, n) && !h.Crouched ? n.Tall + 1 : 0; if (n.Tall > 50) gain = MathF.Max(gain, .0060f); if (h.Guarding || h.Act is Act.Draw or Act.Cut || h.Bow.Drawn > 0) gain = .03f; if (n.Lured) gain = MathF.Max(gain, .0012f);
            // One's own feet, alone.
            if (stand && speed > .12f && ++n.Alone % 24 == 1 && n.Off > 8) { w.Cue("sandal", h.Feet, 1); w.Cue("cloth", h.Eyes + Scale(Right(h.Ahead), n.Alone % 48 == 1 ? .4f : -.4f) - new Vector3(0, .4f, 0), .8f); }
        }
        else if (near < 4 && s > n.S - Long - 1) gain = .0030f; else gain = -.004f;
        n.Doubt = Math.Clamp(n.Doubt + gain, 0, 1);
        // First those who are nearest turn round, and later everybody.
        foreach (var a in n.All) { float far = Far(a.Feet, h.Feet); a.Stares = n.Doubt > .62f || n.Doubt > .26f && far < 3.1f || n.Looking > 0 && Far(a.Feet, n.Cloud) < 2.6f; }
        if (n.Doubt > .26f && n.DoubtBefore <= .26f) w.Cue("silk-tightens", n.All.MinBy(a => Far(a.Feet, h.Feet))!.Feet + new Vector3(0, 1.3f, 0), .5f); if (n.Doubt > .62f && n.DoubtBefore <= .62f) w.Cue("bar-knock", h.Feet + Scale(h.Ahead, -2), .7f);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; if (n.Row > 3) { if (n.Row == 4) Reading.Tick(w, n); else if (n.Row == 6) Doors.Tick(w, n); else if (n.Row == 7) Round.Tick(w, n); else Front.Tick(w, n); n.LidBefore = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts ? 1 : -1) / 26f, 0, 1); return; } if (n.S == 0) return; Beacons.Tick(w, n); n.Left = Math.Abs(Find(w.Hunter.Feet).Side) > 60 ? n.Left + 1 : 0; Walks(w, n); Reaches(w, n); Strays(w, n); if (!n.Asks) Judges(w, n); Breathes(w, n); Looks(w, n); n.LidBefore = n.Lid; n.Lid = Math.Clamp(n.Lid + (n.Shuts ? 1 : -1) / 26f, 0, 1);
    }

    // ---------------------------------------------------------------- the hand

    /// <summary>Where the three hands wait, in metres behind the first of the row, and how long one of them is open and how long it is a fist.</summary>
    internal static readonly float[] Waits = [1.1f, 4.1f, 7.0f]; private const int Opens = 140, Shut = 190, Curls = 34, Kept = 190;
    /// <summary>Whether the hand lies across the way of the hunter now.</summary>
    internal static bool Bars(Now n) => n.Row == 1 && n.Hand >= 0 && n.Gave != "open" && n.Out > .8f;
    /// <summary>A fist holds nothing. There is time enough to see it and to go.</summary>
    internal static bool Fists(Now n) => n.Fist > .85f;
    private static void Reaches(ProjectGame w, Now n)
    {
        (n.OutBefore, n.FistBefore, n.LevelBefore) = (n.Out, n.Fist, n.Level); if (n.Row != 1) return; var h = w.Hunter; var (s, side) = Find(h.Feet); float at = n.Hand < 0 ? 0 : n.S - Waits[n.Hand];
        bool near = n.Hand >= 0 && n.In && !n.Shuts && n.Gave != "open" && s > at - 3.4f && s < at + .5f; n.Out = Math.Clamp(n.Out + (near ? 1 / 70f : -1 / 80f), 0, 1);
        // Whoever goes low finds it lower.
        n.Level += Math.Clamp((h.Crouched ? .55f : .98f) - n.Level, -.012f, .012f);
        if (n.Out < .05f && n.Hand >= 0 && s > at + .5f) { n.Hand--; n.Breath = 0; }
        // While they stand, it waits as well.
        if (n.V > Pace * .3f || n.Out < .9f && !Fists(n)) n.Breath = (n.Breath + 1) % (Opens + Shut); bool shut = n.Breath >= Opens || n.Holds > 0; n.Fist = Math.Clamp(n.Fist + (shut ? 1f : -1f) / Curls, 0, 1);
        // The street behind you has something to do: it scoops, and the road does not become any drier.
        if (n.Gave == "open" && n.Ticks % 170 == 0) w.Cue("wade", On(n.S - Waits[1], -.7f), .5f);
        if (!Bars(n)) { n.Pushes = 0; n.Holds = 0; return; }
        if (n.Holds > 0)
        {
            // It takes you along, exactly as fast as they go. Nobody is in a hurry.
            n.Holds--; h.Feet = On(at - .30f, Math.Clamp(side, -.35f, .35f)); if (n.Holds == 0) { n.Breath = Opens - 1; n.Fist = 1; w.Cue("cloth", h.Eyes - new Vector3(0, .5f, 0), .5f); } return;
        }
        float ahead = s - (at - .34f); if (ahead <= 0 || ahead > .3f || Fists(n) && n.Breath < Opens + Shut - 12) { if (ahead <= 0) n.Pushes = Math.Max(0, n.Pushes - 1); return; }
        // Up to the open hand and no further. Who only bumps into it feels wet fingers. Who pushes is taken by the wrist.
        if (n.Pushes == 0) w.Cue("drip", h.Eyes - new Vector3(0, .5f, 0), 1); bool pushes = Dot(h.Feet - h.FeetBefore, Along(s).Ahead) > .004f; h.Feet = On(at - .34f, side); if (!pushes || ++n.Pushes < 40) return;
        n.Pushes = 0; n.Holds = Kept; n.Caught++; n.Doubt = Math.Min(1, n.Doubt + .34f); h.Shake = MathF.Max(h.Shake, 1.4f); w.Cue("wade", h.Eyes - new Vector3(0, .5f, 0), .9f); w.Facts["parade.held"] = n.Caught.ToString();
    }
    /// <summary>Where the palm of that hand is.</summary>
    internal static Vector3 Palm(Now n) => n.Hand < 0 ? default : On(n.S - Waits[n.Hand], .02f) + new Vector3(0, n.Level, 0);

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Row == 2 && n.In && !n.Towel && w.Fact("water.towel") == "mine") yield return new("parade.towel", w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f), "Hold the frozen towel to your mouth", g => { n.Towel = true; n.Looking = 0; n.Doubt = 0; g.Cue("cloth", g.Hunter.Eyes, .7f); g.Tell("It is as cold as on the first day. What you breathe out stays in it.", 280); }) { Reach = 2 };
        if (n.Row == 7) yield break; if (n.Row > 4) { foreach (var one in n.Row == 6 ? Doors.Handles(w, n) : Front.Handles(w, n)) yield return one; yield break; }
        if (n.Row == 3 && !n.Dressed && !n.Held && n.Pull > .8f && w.Dog.Mood == Hounds.Dogs.Sit && Far(w.Dog.Feet, w.Hunter.Feet) < 2.4f)
        {
            bool coat = w.Fact("dolls.coat") == "hand"; yield return new("parade.dog", w.Dog.Feet + new Vector3(0, .45f, 0), coat ? "Put the small coat on your dog" : "Turn its head back to the dark", g =>
            {
                n.Lured = false; n.Calls = 0; g.Cue("cloth", g.Dog.Feet, .7f); if (!coat) { n.Answered = 0; return; }
                g.Facts["dolls.coat"] = "dog"; n.Dressed = true; n.Doubt = 0; g.Tell("The sleeves hang down over its paws. They move up for it.", 260);
            }) { Reach = 2.6f };
        }
        string has = w.Fact("coast.ladle"); if (!Bars(n) || n.Holds > 0 || has is not ("open" or "whole") || Fists(n)) yield break;
        yield return new("parade.ladle", Palm(n), "Lay the ladle into the hand", g =>
        {
            n.Gave = has; w.Facts["parade.gave"] = has; w.Cue("wood", Palm(n), .7f);
            if (has == "open") { w.Facts.Remove("coast.ladle"); n.Doubt = 0; w.Tell("The fingers close. The hand goes down to the road with it, and begins to scoop.", 300); return; }
            // One that holds water is full at once, and they all know what to do with it.
            n.Doubt = Math.Min(1, n.Doubt + .45f); w.Facts["coast.ladle"] = "wet"; w.Cue("splash", h_(w), 1); w.Hunter.Shake = MathF.Max(w.Hunter.Shake, 1.2f); w.Tell("It is full at once. It is poured out over your feet, and it is full again.", 300);
        }) { Reach = 2.4f };
        static Vector3 h_(ProjectGame w) => w.Hunter.Feet;
    }

    // ---------------------------------------------------------------- the breath

    /// <summary>Whether it is so cold here, and so quiet, that a breath is something one does. Then whoever goes low holds it, as in Yunomori.</summary>
    internal static bool Cold(ProjectGame w) => w.Running is Parade && Of(w) is { Row: 2, Towel: false };
    private static void Breathes(ProjectGame w, Now n)
    {
        if (n.Row != 2) return; if (n.Looking > 0) n.Looking--; int out_ = Pass.Breath.Count(w); if (out_ == n.Breaths) return; bool first = n.Breaths == 0; n.Breaths = out_; if (first || !n.In || n.Shuts || Pass.Breath.Last(w) is not { } cloud) return;
        // While they walk they notice only what somebody lets go who has held it for too long.
        float much = Pass.Breath.Much(w); bool stand = n.V < Pace * .4f; if (!stand && much < 2.9f) return;
        n.Cloud = cloud; n.Looking = 150; n.Doubt = Math.Min(1, n.Doubt + (stand ? .40f : .20f) * MathF.Min(1.6f, much)); if (stand && ++n.Seen == 2 && Pass.Breath.Held(w) == 0) w.Once("[low] Hold your breath", 260);
    }

    // ---------------------------------------------------------------- the wrong whistle

    /// <summary>The dog hears a whistle from the row so many ticks later, and needs so many to come in. That is five seconds and a half for whoever wants to say something against it.</summary>
    private const int Hears = 50, Comes = 280; internal const float Outside = 6.4f;
    /// <summary>Your own whistle. In the night parade it is never free, except as an answer.</summary>
    public static bool Called(ProjectGame w)
    {
        if (w.Running is not Parade) return false; var n = Of(w); w.Cue("whistle", w.Hunter.Eyes, .8f); if (n.Row == 5) { Front.Whistled(w, n); return true; } if (n.Row == 7) return true; if (n.Row != 3) { if (n.In) n.Doubt = Math.Min(1, n.Doubt + .30f); return true; } if (n.Dressed || n.Lured) return true;
        if (n.Calls > 0) { n.Calls = 0; n.Answered = 0; w.Cue("bell", n.Dog, .35f); foreach (var a in n.All) a.Stares = false; return true; }
        // Nobody else has whistled. While they walk it is one sound among many.
        if (n.In) n.Doubt = Math.Min(1, n.Doubt + (n.V < Pace * .4f ? .45f : .12f)); return true;
    }
    private static void Strays(ProjectGame w, Now n)
    {
        if (n.Row != 3) return; var h = w.Hunter; var (s, side) = Find(h.Feet); int cycle = n.Goes + n.Stands, k = n.Clock % cycle, turn = n.Clock / cycle; n.Answered++; float into = Math.Max(n.S - Long + 1.2f, Math.Min(n.S - .8f, s + 1.1f));
        if (n.Dressed) { n.Pull = Math.Max(0, n.Pull - 1 / 90f); n.Dog = On(Math.Min(n.S - .2f, s + .9f), Math.Clamp(side + .55f, -.4f, .6f)); w.Dog.Visit(n.Dog, On(s + 6, side)); return; }
        if (!n.Lured && n.In && !n.Held && k == n.Goes + 55 && turn % 2 == 1 && n.Calls == 0 && n.Pull < .1f)
        {
            // First from the front, then from behind, and then from right beside you.
            var from = n.Whistles switch { 0 => n.All[2].Feet, 1 => On(MathF.Max(n.S - Long, s - 2.5f)), _ => n.All.First(a => a.Beside).Feet } + new Vector3(0, .5f, 0); n.Whistles++; n.Calls = 1; w.Cue("whistle", from, .8f);
        }
        if (n.Calls > 0 && !n.Lured && !n.Held) { n.Calls++; if (n.Calls > Hears) n.Pull = Math.Min(1, n.Pull + 1f / Comes); if (n.Calls == Hears + 60 && n.Lures > 0) w.Once("[dog] Whistle", 200); }
        else if (!n.Lured) n.Pull = Math.Max(0, n.Pull - 1 / 110f);
        if (n.Pull >= 1 && !n.Lured) { n.Lured = true; n.Lures++; n.Calls = 0; n.DogS = n.S - into; w.Facts["parade.lured"] = n.Lures.ToString(); w.Cue("cloth", n.Dog, .8f); }
        n.Dog = n.Lured ? On(n.S - n.DogS, .05f) : On(s + 1.4f + .6f * n.Pull, float.Lerp(Outside, .05f, n.Pull)); if (n.V > .4f && n.Ticks % 96 == 0) w.Cue("bell", w.Dog.Feet + new Vector3(0, .5f, 0), .20f);
        w.Dog.Visit(n.Dog, n.Calls > 0 ? On(n.S) : h.Feet);
    }

    // ---------------------------------------------------------------- the row

    private static Func<bool> For(int ticks) { int t = 0; return () => ++t > ticks; }
    private const float First = 27, Down = 96, Shows = 13;

    private static readonly string[] Rows = ["row", "wet", "breath", "dolls"];

    private static IEnumerable<Func<bool>> Row(ProjectGame w, int row)
    {
        var n = Of(w); string name = Rows[row]; if (row == 0) w.Facts.Remove("parade.behind"); w.Facts.Remove("parade.asked"); w.Facts.Remove("parade." + name); if (row <= 1 || n.Row != row) { Games.Remove(w); n = Of(w); (n.Row, n.All) = (row, Beheld.Left(w, row switch { 0 => Now.Last(), 1 => Now.Wet(), 2 => Now.Quiet(), _ => Now.Small() })); } n.From = row == 0 || w.Fact("parade." + Rows[row - 1]) != "passed" && !Whole(w) ? First : Math.Max(First, Find(w.Hunter.Feet).S + 13); if (row > 0) n.Lid = n.LidBefore = 1; if (w.Hour is > 4.5f and < 20) w.Hour = 23.4f; w.Hunter.Lamp.Lit = false; n.S = n.From + Long; w.Dog.Visit(Isle.Of("hermit").At, On(First + 20)); if (row == 3) { var from = On(Find(w.Hunter.Feet).S - 7, Outside + 3); w.Dog.Place(from, Hounds.Dogs.Sit); w.Dog.Visit(from, w.Hunter.Feet); }
        foreach (var a in n.All) { a.Feet = a.Before = On(n.S - a.Back, a.Side); (a.Back_, a.Side_) = (a.Back, a.Side); a.Ahead = Along(n.S - a.Back).Ahead; }
        while (true)
        {
            if (n.Lost > 2) break; yield return () => n.Doubt >= 1 || n.S > n.From + Long + Down || Passed(w, n) || n.Left > 900; if (n.Doubt < 1) break;
            // The others ask nothing, and it is dark.
            if (n.Row > 0) { foreach (var x in Dims(w, n)) yield return x; continue; }
            // Everybody stands. The head comes down to where yours is.
            n.Held = n.Asks = true; n.Said = ""; n.Heard = 0; foreach (var a in n.All) a.Stares = true; w.Cue("bar-knock", w.Hunter.Feet, .8f); yield return For(70); w.Speak("“What do they call you?”", 100000);
            int t = 0; yield return () => n.Said != "" || ++t > 900; string said = n.Said == "" ? "nobody" : n.Said; w.Facts["parade.asked"] = said; n.Asks = false; n.Said = said; n.Since = 0;
            if (!n.Used.Add(said))
            {
                // The same answer is good once. Then every light goes out, and they walk past on both sides, and not one of them touches you. When one sees again they are far down the road, and nearer to the town.
                w.Speak("“We have had that one,” she says.", 170); yield return For(150); foreach (var x in Dims(w, n)) yield return x; continue;
            }
            w.Speak(said == "board" ? "“Buried,” she says to the others." : said == "name" ? "“That one is here,” she says." : "“Nobody,” she says, and looks for him.", 210);
            // Whoever is nobody is looked for once more, and sooner.
            n.Doubt = said == "nobody" ? .50f : 0; yield return For(150); foreach (var a in n.All) a.Stares = false; n.Held = false; yield return For(120); n.Said = "";
        }
        // Whoever comes out at the front has only the dark before them, and the next lights further down.
        bool passed = n.Lost < 3 && Passed(w, n); w.Facts["parade." + name] = passed ? "passed" : "late"; if (n.Left > 900) { Goes(w); yield break; } // whoever has gone away hears them again on another night
        // Whoever has fallen behind three times sees the lights go out, and the next ones come. They are nearer to the town then.
        if (!passed) Falls(w); if (Whole(w) || passed && row + 1 < Rows.Length) { w.Hunter.Lamp.Lit = false; n.Shuts = true; w.Cue("lamp-out", w.Hunter.Eyes, .8f); yield return For(40); yield break; }
        w.Finish(Verdict.None); w.Facts.Remove("hunt.parade");
    }
    internal static void Falls(ProjectGame w) => w.Facts["parade.behind"] = (Behind(w) + 1).ToString();
    /// <summary>They go on without whoever is no longer there. It is not over, and the next night has them again.</summary>
    internal static void Goes(ProjectGame w) { w.Finish(Verdict.None); w.Facts.Remove("hunt.parade"); }
    /// <summary>In how many rows one has fallen behind.</summary>
    internal static int Behind(ProjectGame w) => int.TryParse(w.Fact("parade.behind"), out int k) ? k : 0;
    /// <summary>Every light goes out, they walk past on both sides, and one stands further behind.</summary>
    private static IEnumerable<Func<bool>> Dims(ProjectGame w, Now n)
    {
        n.Held = true; n.Shuts = true; w.Cue("lamp-out", w.Hunter.Eyes, 1); foreach (var a in n.All) a.Stares = false; yield return For(40);
        for (int k = 0; k < 9; k++) { var at = w.Hunter.Feet + Scale(Right(w.Hunter.Ahead), k % 2 == 0 ? .8f : -.8f) + Scale(w.Hunter.Ahead, -2 + k * .5f); w.Cue(k % 3 == 0 ? "geta" : k % 3 == 1 ? "cloth" : "kappa-step", at, .9f); yield return For(17); }
        n.S = Math.Min(n.From + Long + Down - 8, MathF.Max(n.S, Find(w.Hunter.Feet).S + Long + 17)); n.Clock = 0; n.V = 0; n.Doubt = 0; foreach (var a in n.All) { a.Feet = a.Before = On(n.S - a.Back, a.Side); (a.Back_, a.Side_) = (a.Back, a.Side); a.Ahead = Along(n.S - a.Back).Ahead; a.Looks = a.LooksBefore = 0; } n.Head = default; n.Sees = default; n.Shown = 0; n.Used.Clear(); n.Lost++; (n.Hand, n.Out, n.OutBefore, n.Holds, n.Pushes) = (2, 0, 0, 0, 0); (n.Pull, n.Calls, n.Lured) = (0, 0, false);
        n.Held = false; n.Shuts = false; n.Said = "";
    }
    private static bool Passed(ProjectGame w, Now n) => !n.Lured && n.S > n.From + Long + 1 && Find(w.Hunter.Feet) is var at && at.S > n.S + 1.8f && Math.Abs(at.Side) < 16;

    // ---------------------------------------------------------------- the answer

    private static IEnumerable<(PlayerButtons Press, string Text, string Does)> Sayings(ProjectGame w)
    {
        if (Wake.Name(w) != "") yield return (Interact, "[look] Show the board from your grave", "board");
        if (w.Fact("roads.lost") is { Length: > 0 } lost) yield return (Reload | Inventory, lost == "tokuji" ? "[scroll] “Tokuji.”" : "[scroll] “Genpachi.”", "name");
        yield return (Use, "[charm] “Nobody.”", "nobody");
    }
    public override bool Asks(ProjectGame w) => Of(w).Row == 4 ? Of(w).Asks && Of(w).Heard > 30 : Of(w) is { Asks: true, Heard: > 70 } || Of(w).Asks && Of(w).Heard > 0 && w.VoiceTicks > 0;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => Of(w).Row == 4 ? [("[look] Give it on", ""), ("[charm] Keep it in your sleeve", "")] : [.. Sayings(w).Select(s => (s.Text, ""))];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Row == 5) { Front.Hands(w, n, input); return false; } if (n.Row == 6) { Doors.Hands(w, n, input); return false; } if (n.Row == 7) return false; if (!n.Asks) { n.Heard = 0; return false; } if (n.Row == 4) { if (++n.Heard > 40 && n.Said == "") n.Said = (input.Pressed & Interact) != 0 ? "gives" : (input.Pressed & Use) != 0 ? "keeps" : ""; return true; } if (++n.Heard < 100 || n.Said != "") return true;
        foreach (var (press, _, does) in Sayings(w)) if ((input.Pressed & press) != 0) { n.Said = does; if (does == "board") w.Cue("wood", w.Hunter.Eyes, .5f); break; }
        return true;
    }

    public override void Draw(ProjectGame w, Canvas canvas) => ParadePicture.Draw(w, Of(w), canvas);

    // ---------------------------------------------------------------- the pilot

    /// <summary>For the studio: behind the last of them, and where one looks.</summary>
    internal static (Vector3 At, Vector3 To) From(string step) => step is "lead" or "dark" ? Front.From(step) : step == "street" ? Doors.Begins : step == "gate" ? (On(388), Mountain.Gate.On(0, 2.3f, 0)) : step == "place" ? (Mountain.Gate.On(0, 0, Reading.Yours - 1.2f), Mountain.Gate.On(0, 1, 0)) : step == "side" ? (On(First + Long + 3, 5.5f), On(First + Long - 4)) : step == "front" ? (On(First + Long + 9), On(First + Long)) : step == "in" ? (On(First + 5.2f), On(First + 14)) : (On(First - 3.5f), On(First + 10));

    /// <summary>A good player goes when they go and stands when they stand, and is quicker than they are while nobody looks. A bad one sees it late. Without any skill one walks through as if nobody were there.</summary>
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 2.999f);
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .10, -.05, .05), LookY = Math.Clamp((pitch - h.Pitch) * .10, -.05, .05) }; }
        if (n.Row == 4) return Reading.Guide(w, n, Look, skill); if (n.Row == 5) return Front.Guide(w, n, Look, skill); if (n.Row == 6) return Doors.Guide(w, n, Look, skill); if (n.Row == 7) return Round.Guide(w, n, random, skill); if (n.S == 0) return default; if (n.Asks) { var press = Sayings(w).ElementAt(n.Pick % Sayings(w).Count()).Press & (Interact | Reload | Use); return Look(n.Head, n.Heard > 130 && n.Ticks % 30 == 0 ? new(Held: press, Pressed: press) : default); }
        var (s, _) = Find(h.Feet); int late = (int)(8 + 60 * (1 - skill)), k = (n.Clock - late + n.Goes + n.Stands) % (n.Goes + n.Stands); bool goes = k < n.Goes - 6 && n.Clock > late, first = s < n.S - Long - 1.5f; var to = On(s + 2.6f); bool low = false;
        if (skill < .1f) goes = true; else if (!first) { low = Watched(w, n) && skill > .5f || n.Glance > 0 && skill > .9f && Far(n.Head, h.Feet) < 6.5f; }
        // At the hand one waits for the fist, and stands as near as a good step behind it. Who has the ladle gives it.
        if (n.Row == 1 && Bars(n) && skill >= .1f)
        {
            float gap = n.S - Waits[n.Hand] - s; if (w.Offer?.Id == "parade.ladle" && gap < 1.6f) return new(Held: Interact, Pressed: Interact); if (gap is > 0 and < 2.2f && w.Fact("coast.ladle") == "open") return Look(Palm(n), new(MoveY: goes ? 1 : 0));
            bool safe = n.Fist > (skill > .5f ? .86f : .6f) && n.Breath < Opens + Shut - (skill > .7f ? 60 : 30); if (gap is > -.1f and < .75f && !safe) goes = goes && gap > .62f;
        }
        // Where nobody breathes one goes low while they stand. Whoever is no good at it does it too late.
        if (n.Row == 2 && n.In && skill >= .1f) { if (w.Offer?.Id == "parade.towel" && n.Ticks % 20 == 0) return new(Held: Interact, Pressed: Interact); if (!n.Towel && (k >= n.Goes - (skill > .7f ? 30 : 0) || n.V < Pace * .6f)) low = true; }
        // Where somebody whistles one whistles as well. Whoever is late fetches the dog out of the row.
        if (n.Row == 3 && skill >= .1f)
        {
            if (w.Offer?.Id == "parade.dog" && n.Ticks % 20 == 0) return new(Held: Interact, Pressed: Interact); if (w.Fact("dolls.coat") != "hand" && n.Calls == 25 + (int)(220 * (1 - skill)) + (skill < .5f ? 200 : 0)) return new(Held: Vault, Pressed: Vault);
            if (n.Lured) { bool there = Far(w.Dog.Feet, h.Feet) < 1.5f; return Look(w.Dog.Feet + new Vector3(0, .45f, 0), new(MoveY: goes && !there ? 1 : 0)); }
        }
        if (n.Row == 3) to = n.V < .2f && n.Ticks % 500 < 260 && (n.Dressed || n.Pull > .3f) ? w.Dog.Feet + new Vector3(0, .5f, 0) : to with { Y = h.Eyes.Y - .75f }; return Look(n.Row == 3 ? to : to with { Y = h.Eyes.Y - .1f }, new(MoveY: goes || first ? 1 : 0, Held: low ? Crouch : default));
    }
}
