using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Pass;

/// <summary>
/// The guest who asks for cold water. Three are dead in Yunomori, and Shino pays for a dead woman of the snow and wants no questions. Nobody says that she lived here, and that the whole village carried her singing into the
/// hot bath, eight winters ago, because she was always so cold. By day one looks: a towel of ice, a comb in the drain, bare feet that come and do not go, a bar on a gate that never had one.
/// At night somebody knocks. She sees nothing but warmth, see <see cref="Guest"/>. In the end one kills her, binds her by her right name, or somebody brings her the cup and says aloud what they did.
/// </summary>
internal sealed class ColdWater : Hunt
{
    public override string Id => "water";
    public override string Title => "A cup of cold water";
    public override Place Where => Isle.Of("yunomori");
    public override Step[] Steps { get; } = [new("signs", Signs), new("knock", Knock), new("fight", Fight), new("after", After)];
    public override bool Ready(ProjectGame w) => w.Fact("water.asked") != "" && Far(w.Hunter.Feet, Where.At) < 70;

    /// <summary>The ticks at which things happen in the first ten seconds, counted from the first gutter that stops.</summary>
    internal const int Before = 150, Drops = 0, Sinks = 180, Knocks = 300, Begs = 372, Hums = 420, Breathes = 440, Turns = 486, Enters = 590;
    /// <summary>For how long a stone from the stove is warm, in the hand and on the ground.</summary>
    private const int Warm = 2400;

    /// <summary>What one game remembers of a step that runs. It is lost with the step, and the step can do without it.</summary>
    internal sealed class Now
    {
        public int T = -Before, Step, Since, Left; public bool Visits; public Guest? Guest; public Vector3? Came, Stone; public int Lies, Carries, Held, Pushed = -1, Breathed = -600; public bool Thrown, Told, Shown; public float Frost, Frosts; public string Nosed = "";
        public readonly List<(Vector3 At, float Size, int Tick, int Seed)> Flowers = []; public readonly List<(Vector3 At, bool Ice, int Tick)> Chips = []; public int Clock;
        /// <summary>Ice comes out of the ground.</summary>
        public void Grow(Vector3 at, float round, int many) { for (int i = 0; i < many; i++) { float a = i * 2.399f + Clock, r = many == 1 ? 0 : round * (many > 4 ? .8f + .2f * ((i * 7) % 3) : MathF.Sqrt((i + .5f) / many)); if (Flowers.Count >= 34) Flowers.RemoveAt(0); Flowers.Add((Guest.Floor(at + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r)), many > 4 ? 1.25f : many == 1 ? .8f : .95f, Clock + i % 4, Clock * 3 + i)); } }
        public void Chip(Vector3 at, bool ice) { if (Chips.Count > 10) Chips.RemoveAt(0); Chips.Add((at, ice, Clock)); }
        // Yasu with the cup, and the child.
        public Vector3 Yasu, YasuBefore, YasuAhead = new(0, 0, 1), Child, ChildBefore, ChildAhead = new(0, 0, 1); public int Walks, Cup; public bool Goes;
        // What a tested player keeps in mind.
        public int Slow; public GuestMood Last; public int Wait, Stuck, Aside, Pick = -1, Hold; public Vector3 Was; public Verdict Wish; public Vector3? Spot;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    public override void Clear(ProjectGame w) { base.Clear(w); var came = Of(w).Came; var last = Of(w); Games.Remove(w); var n = Of(w); n.Came = came; (n.Wish, n.Pick) = (last.Wish, last.Pick); w.Dog.Leave(); w.Bound = 0; }

    private static float Rise(float t, float from, float over) => Easing.Smooth(Math.Clamp((t - from) / over, 0, 1));
    private static string Step_(ProjectGame w) => w.Running is ColdWater ? w.Fact("hunt.water") : Of(w).Visits ? "knock" : "";
    /// <summary>
    /// The first ten seconds for another contract: she knocks, asks, and waits for an answer. Call it in every tick. True from the moment in which she has asked.
    /// It moves nobody and draws nobody but her. With <paramref name="answered"/> she turns round and goes up the street into the snow, and it is false when she is gone.
    /// </summary>
    public static bool Visit(ProjectGame w, bool answered = false)
    {
        var n = Of(w); if (!n.Visits) { if (answered) return false; n.T = -Before; n.Left = 0; n.Visits = true; } n.Clock++; if (n.T < Hums - 2) Sounds_(w, ++n.T); else if (answered && ++n.Left > Leaves) { n.Visits = false; n.T = -Before; return false; }
        if (n.Left > 0 && n.Left % 34 == 0) { var at = Away(n.Left); w.Cue("run-bare", at, .3f); Hounds.Snowed.Of(w).Foot(w, at, Unit(Flat(Away(n.Left + 1) - at)), n.Left % 68 == 0, .85f); } return n.T > Begs + 40;
    }
    internal const int Leaves = 1100;
    /// <summary>Where she is after so many ticks on her way back.</summary>
    internal static Vector3 Away(float ticks) => Guest.Floor(Her + Scale(Unit(new Vector3(5, 0, 9)), MathF.Max(0, ticks - 50) * 1.1f / 60));
    private static void Sounds_(ProjectGame w, int t) { var gate = BathYard.Stand(Gate.X, Gate.Y) + new Vector3(0, 1.3f, 0); if (t == Knocks) w.Cue("knock-gate", gate, 1); if (t == Begs - 190 && w.Fact("kihachi.seen") != "") w.Speak("“Kihachi?”", 150); if (t == Begs) w.Speak("“Forgive me. A cup of cold water.”", 260); if (t == Hums) w.Hush(); if (t == Breathes) Breath.Out(w, 1.6f); }
    /// <summary>From the first gutter that stops until it is over nobody is in the street who does not belong to it.</summary>
    public static bool Night(ProjectGame w) => Step_(w) is "knock" or "fight" or "after";
    /// <summary>She is near and looks for what is warm.</summary>
    public static bool Hunts(ProjectGame w) => Step_(w) == "fight" && Of(w).Guest is { Hostile: true } || Step_(w) == "knock" && Of(w).T > Turns;
    /// <summary>How still the air is around her: at 1 breath stays where it is.</summary>
    public static float Calm(ProjectGame w) => Step_(w) switch { "knock" => Rise(Of(w).T, Sinks, 150) - Rise(Of(w).Left, 500, 400), "fight" => 1, "after" => 1 - Rise(Of(w).Since, 200, 200), _ => 0 };
    /// <summary>How far the sky has opened: at 1 nothing falls, and the steam lies on the ground.</summary>
    public static float Still(ProjectGame w) => Step_(w) switch { "knock" => Rise(Of(w).T, Sinks, 150) - Rise(Of(w).Left, 500, 500), "fight" => Of(w).Guest is { Second: true } ? 1 : .72f, "after" => .72f + .28f * Of(w).Frost - .72f * Rise(Of(w).Since, 240, 500), _ => 0 };
    /// <summary>How far the spring has frozen, from the end of the street to the pool.</summary>
    public static float Iced(ProjectGame w) => w.Running is ColdWater ? Of(w).Frost : 0;
    /// <summary>Whether the lamps still burn.</summary>
    public static bool Dark(ProjectGame w) => Iced(w) > .55f;

    /// <summary>Where she stands when she asks: some steps beyond the gate, in the snow that nobody has trodden.</summary>
    public static Vector3 Her => BathYard.Stand(.95f, 2.6f);
    /// <summary>Where a mouth is, for whoever hears it say this.</summary>
    public static Vector3? Voice(ProjectGame w, string text)
    {
        if (Neighbours.Mouth(w, text) is { } known) return known; if (!Night(w)) return null; var n = Of(w); if (text.Contains("says Yasu") || text.Contains("sang")) return n.Yasu + new Vector3(0, 1.45f, 0); if (text.Contains("Koyuki")) return n.Child + new Vector3(0, 1.05f, 0);
        if (!text.Contains('“')) return null;
        // She does not raise her voice, and yet it is always as if she stood five steps away.
        var her = (n.Guest?.Head ?? Her + new Vector3(0, 1.5f, 0)) - w.Hunter.Eyes; return w.Hunter.Eyes + Scale(her, MathF.Min(1, 4.5f / MathF.Max(1, Length(her))));
    }
    internal static readonly Vector2 Seat = new(-6.05f, -8.3f), Gate = new(-1.7f, -1.45f);

    // ---------------------------------------------------------------- what one finds by day

    private static readonly Vector2 Print = new(-11.35f, -7.0f);
    internal static readonly Vector2 Drain = new(-9.42f, -8.22f);
    private static readonly (string Id, Func<Vector3> At, string Look, string Text, string Noted, float Reach)[] Clues =
    [
        ("towel", () => BathYard.Steams(BathYard.Frozen), "Touch the eleventh towel", "Ten of them steam. This one is a board of ice, and it has been one for years.", "Ice for years", 2.6f),
        ("comb", () => BathYard.On(Drain.X, Drain.Y, .25f), "Take what lies in the drain", "A comb, and long black hair in it. The hot water has washed it for eight winters.", "A comb in the drain", 2.8f),
        ("feet", () => BathYard.On(Print.X, Print.Y, .3f), "Look at the prints", "Bare feet, two of them. They come to the water. None go away.", "Two bare feet", 3.2f),
        ("bar", () => BathYard.On(-3.3f, -1.31f, 1.3f), "Look at the bar", "The gate is three hundred years old. The bar is from this winter.", "A new bar", 2.6f)
    ];
    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("yukionna", "Yuki-onna", "the woman of the snow", "She comes with the storm and breathes on those who sleep. What she fears is fire, and people bring it."),
        ("tsurara", "Tsurara-onna", "the wife of ice", "An icicle that somebody found beautiful. She comes with nothing, stays the winter, and never wants to bathe."),
        ("yukinba", "Yukinba", "the old one of the snow", "She hops on one leg and looks for children. She leaves one print where others leave two.")
    ];
    private static int Found(ProjectGame w) => Clues.Count(c => w.Fact("water.sign." + c.Id) != "") + (Hunter(w) ? 1 : 0);
    /// <summary>Somebody was on the way to her before you and froze above the road. Whoever finished his sign knows one thing more.</summary>
    private static bool Hunter(ProjectGame w) => w.Fact("water.hunter") != "";
    private static bool Right_(ProjectGame w) => w.Fact("water.name") == "tsurara";
    public override Tale.Riddle? Riddle(ProjectGame w) => w.Fact("hunt.water") is "" or "after" ? null : new([.. Clues.Where(c => w.Fact("water.sign." + c.Id) != "").Select(c => ("water_" + c.Id, c.Noted)), .. Hunter(w) ? ((string, string)[])[("water_hunter", "He wrote: ice")] : []], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("water.name")), Found(w) < 2 ? "One thing is not yet a name." : Of(w).Thrown ? "The ink is dry." : "", i => { w.Facts["water.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });

    private static IEnumerable<Func<bool>> Signs(ProjectGame w)
    {
        yield return () => w.VoiceTicks < 60 || Found(w) > 0; if (Found(w) == 0) w.Tell("She comes at night, says the notice. Until then one can look.", 260);
        yield return () => w.Fact("water.night") != "" || Found(w) >= 2 && w.LineTicks < 20; if (w.Fact("water.night") == "" && w.Fact("water.name") == "") w.Tell("[scroll] Write down what it is", 240);
        float from = -1; int sat = 0;
        yield return () =>
        {
            if (w.Fact("water.night") == "") return false; if (Far(w.Hunter.Feet, Bench) > 5) { w.Facts["water.night"] = ""; from = -1; return false; }
            // Whoever sits sees the evening go in six seconds. At night it is night at once.
            if (from < 0) (from, sat) = (w.Hour, 0); if (from is > 21.2f or < 4) return true; w.Hour = Math.Max(w.Hour, Mix(from, 21.2f, Easing.Smooth(++sat / 360f))); return sat >= 360;
        };
    }
    internal static Vector3 Bench => BathYard.Stand(Seat.X, Seat.Y) + new Vector3(0, .4f, 0);

    // ---------------------------------------------------------------- the night

    private static IEnumerable<Func<bool>> Knock(ProjectGame w)
    {
        var n = Of(w); if (w.Hour is > 4 and < 21.05f) w.Hour = 21.05f; var from = BathYard.Stand(Seat.X, Seat.Y); if (Far(w.Hunter.Feet, from) > 5) w.Hunter.Place(from, Flat(BathYard.Stand(Gate.X, Gate.Y) - from)); w.Hunter.Lamp.Lit = false; w.Dog.Place(BathYard.Stand(Seat.X - 1.1f, Seat.Y + .5f), Hounds.Dogs.Heel); w.Facts["water.night"] = "";
        w.Cue("bar-grip", BathYard.On(-3.3f, -1.31f, 1.3f), .7f);
        // Whoever has written the name that brings fire is not asked for anything.
        if (w.Fact("water.name") == "yukionna") n.T = -40;
        yield return () => n.T >= Turns; var g = n.Guest = new Guest(w, n, 11 + w.Falls * 7); w.Foes.Add(g); g.Place(Her, new(-.80f, 0, -.60f), GuestMood.Comes);
        int t = 0; yield return () => ++t > Enters - Turns || g.Hostile; if (!g.Hostile) w.Speak(w.Fact("water.name") == "yukionna" ? "“You wrote about fire,” she says. “They also came with fire.”" : w.Fact("evening.cup") switch { "cup" => "“You put a cup out for me,” she says. “It was still warm.”", "away" => "“There was none here, you said,” she says. “I asked next door.”", "silent" => "“You sat in the water,” she says. “I heard you breathe.”", _ => "“How warm it is where you are,” she says." }, 260);
        // She comes in and walks to where a breath hangs in the air. It is not you that she sees.
        var gate = BathYard.Stand(Gate.X, Gate.Y); bool in_ = false; t = 0;
        yield return () =>
        {
            if (g.Hostile) return true; if (!in_ && Far(Flat(g.Feet), Flat(gate)) < .8f) in_ = true; var goal = in_ ? Breath.Last(w) ?? w.Hunter.Eyes : gate; var way = Flat(goal - g.Feet); g.Ahead = Turn(g.Ahead, Unit(way), .06f); g.To = goal; if (++t % 34 == 0) { w.Cue("run-bare", g.Feet, .35f); Hounds.Snowed.Of(w).Foot(w, g.Feet, g.Ahead, t % 68 == 0, .85f); }
            g.Feet = Guest.Floor(g.Feet + Scale(Unit(way), 1.15f / 60)); return in_ && Length(way) < 1.5f || t > 1500;
        };
        n.Came = g.Feet;
    }

    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        var n = Of(w); if (w.Hour is > 4 and < 21.05f) w.Hour = 21.1f; var g = n.Guest = new Guest(w, n, 5 + w.Falls * 29); w.Foes.Add(g); int tries = (int.TryParse(w.Fact("water.tries"), out int before) ? before : 0) + 1; w.Facts["water.tries"] = $"{tries}"; g.Mercy = tries < 3 ? 0 : tries == 3 ? 2 : 3; g.Health = MathF.Max(12, w.Kept(100));
        if (w.Fact("water.name") == "yukionna") g.Fury = 1.25f; var from = n.Came ?? BathYard.Stand(Gate.X, Gate.Y); bool first = n.Came != null; n.Came = null; if (Far(from, w.Hunter.Feet) > 25 || !first && Far(from, w.Hunter.Feet) < 6) from = BathYard.Stand(Gate.X, Gate.Y);
        g.Place(from, w.Hunter.Feet - from, GuestMood.Seeks); g.Wait(first ? 1 : 110); if (w.Dog.Mood != Hounds.Dogs.Hurt) w.Dog.Go(Hounds.Dogs.Fight); if (!first) w.Hunter.Lamp.Lit = false;
        yield return () => g.Mood == GuestMood.Kneels; w.Dog.Go(Hounds.Dogs.Sit); w.Hunter.Crouched = false;
        int t = 0; yield return () => ++t > 60; w.Speak(w.Fact("evening.cup") == "cup" ? "“Forgive me,” she says. “You had already given me one.”" : "“Forgive me,” she says. “A cup of cold water. That was all.”", 420); n.Told = true; yield return () => false;
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Clock++; n.Since++; n.Frosts = n.Frost; string step = w.Fact("hunt.water"); (n.YasuBefore, n.ChildBefore) = (n.Yasu, n.Child);
        if (step == "signs") { Round(w, n); if (Far(w.Hunter.Feet, Where.At) > 170) { w.Rest("signs"); return; } }
        if (step == "knock")
        {
            Sounds_(w, ++n.T);
        }
        if (n.Guest is { } g)
        {
            if (g.Second && g.Mood is not GuestMood.Drinks && step == "fight") { if (n.Frost < 1 && n.Clock % 44 == 0) w.Cue("freeze-run", BathYard.Stream(1 - n.Frost), .7f + .3f * n.Frost); n.Frost = MathF.Min(1, n.Frost + 1 / 420f); }
            if (n.Frost > .3f && (n.Stone != null || n.Carries > 0)) { n.Stone = null; n.Carries = 0; w.Tell("The stone is cold. Everything is cold.", 200); }
            if (n.Carries > 0 && --n.Carries == 0) w.Tell("The stone has gone cold.", 160); if (n.Stone != null && --n.Lies <= 0) n.Stone = null;
            if (step == "fight") Lessons(w, n, g);
            // And when nothing is warm any more they breathe out, all of them at once, through the gap of the shutter.
            if (step == "fight" && w.Lost >= 2 && g is { Second: true, Mood: GuestMood.Seeks } && n.Frost > .9f && g.Age - n.Breathed > 840 && Breath.Held(w) == 0)
            {
                n.Breathed = g.Age; var from = BathYard.Fire; var to = Unit(Flat(BathYard.Stand(-4.5f, -13.6f) - from)); var at = Guest.Floor(from + Scale(to, 2.4f)) + new Vector3(0, 1.45f, 0); Breath.Others(w, at, to, 2.6f); w.Cue("wood", from, .8f); w.Cue("breath", at, 1);
                w.Once("Behind the shutter they all breathe out at once.", 230);
            }
            // They all sit behind their shutters and count. After the second time somebody opens one, and pushes a stone out of the fire into the yard.
            if (step == "fight" && w.Lost >= 2 && g is { Second: false, Mood: GuestMood.Seeks } && n.Stone == null && n.Carries == 0 && g.Age - n.Pushed > (n.Pushed < 0 ? 0 : 900) && g.Age > 240)
            {
                n.Pushed = g.Age; var from = BathYard.Fire; var to = Unit(Flat(BathYard.Stand(-4.5f, -13.6f) - from)); var at = Guest.Floor(from + Scale(to, 1.2f)); for (int i = 0; i < 24; i++) at = Ground.Walk(at, Scale(to, .13f), .12f); n.Stone = Guest.Floor(at) + new Vector3(0, .06f, 0); n.Lies = Warm;
                w.Cue("wood", from, .8f); w.Cue("stone", at, .7f); w.Once("A shutter opens a hand wide, and somebody pushes a hot stone out into the snow.", 260);
            }
        }
        if (step == "after") Closing(w, n);
    }

    /// <summary>Nobody reads while he fights. Each of these comes once, at the moment in which one has just seen what it speaks of.</summary>
    private static void Lessons(ProjectGame w, Now n, Guest g)
    {
        if (w.LineTicks > 0 || !g.Hostile) return;
        if (g.Reached >= 1) w.Once("She sees only what is warm. [low] Hold your breath", 260); if (w.LineTicks > 0) return;
        if (g.Passed >= 2 && g.Found == 0) w.Once("Steel goes through her as through snow.", 170); if (w.LineTicks > 0) return;
        if (!g.Second && g.Reached >= 3 && n.Held == 0 && n.Stone == null && n.Carries == 0) w.Once("In the stove lie hot stones.", 200); if (w.LineTicks > 0) return;
        if (g.Mood == GuestMood.Holds) w.Once("While she holds something warm, she is a body.", 170); if (w.LineTicks > 0) return;
        if (g.Second && g.Mood != GuestMood.Freezes && n.Frost > .9f) w.Once("Nothing is warm here any more but your breath.", 220); if (w.LineTicks > 0) return;
        if (g.Second && g.Reached > 0 && Breath.Held(w) > 60) w.Once("The longer you hold it, the larger is the cloud.", 220);
    }

    // The dog goes to everybody. Round the child it walks in a wide curve, and nobody tells you why.
    private static void Round(ProjectGame w, Now n)
    {
        if (!Yunomori.Outside(w) || Footbath.Isaku(w) || w.Dog.Mood == Hounds.Dogs.Away) return; var child = Yunomori.Koyuki; float far = Far(w.Dog.Feet, child);
        if (n.Nosed == "" && far < 5 && Far(w.Hunter.Feet, child) < 7) { n.Nosed = "child"; n.Walks = 0; var side = Unit(Flat(w.Dog.Feet - child)); w.Dog.Visit(child + Scale(side, 3.4f), child); w.Cue("whine", w.Dog.Feet, .7f); }
        else if (n.Nosed == "child" && ++n.Walks is 200 or 400) { var side = Unit(Flat(w.Dog.Feet - child)); w.Dog.Visit(child + Scale(Unit(side + Scale(Right(side), .9f)), 3.4f), child); }
        else if (n.Nosed == "child" && (n.Walks > 640 || Far(w.Hunter.Feet, child) > 11)) { n.Nosed = "done"; w.Dog.Leave(); }
    }

    /// <summary>What to do here now, in one plain line, and where. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Tale.Quiet.Here(w)) return null; var n = Of(w); string step = w.Fact("hunt.water"); var shino = Rooms.Shino + new Vector3(0, .85f, 0); var comb = Clues.First(c => c.Id == "comb");
        if (step is "killed" or "bound" or "settled") return w.Fact("water.paid") != "" ? null : Rooms.Counts(w) ? ("[look] Talk to Shino about your pay", shino) : ("[look] Sit down on the bench and wait for the morning", Bench);
        if (w.Fact("water.asked") == "" && step is "" or "signs") return Rooms.Counts(w) ? ("[look] Talk to Shino, the woman who counts, in the bath hall", shino) : ("[look] Sit down on the bench and wait for the morning", Bench);
        // While another evening runs here nothing can be found in the yard.
        if (step == "" && w.Running != null) return null;
        if (step is "" or "signs")
        {
            var open = Clues.Where(c => w.Fact("water.sign." + c.Id) == "").ToArray();
            // The comb first of all: without it she cannot be helped, only ended or bound.
            if (w.Fact("water.sign.comb") == "") return ("[look] Take what lies in the drain of the bath", comb.At());
            if (Found(w) < 2 && open.Length > 0) { var next = open.MinBy(c => Far(c.At(), w.Hunter.Feet)); return ("[look] " + next.Look, next.At()); }
            return w.Fact("water.name") == "" ? ("[scroll] Write down what she is", w.Hunter.Feet) : ("[look] Sit down on the bench and wait for the night", Bench);
        }
        if (step == "knock") return ("Stay on the bench and be quiet", Bench); if (step != "fight" || n.Guest is not { } g) return null;
        if (g.Mood == GuestMood.Kneels) return w.Fact("water.sign.comb") == "" ? ("[look] Take what lies in the drain of the bath", comb.At()) : Right_(w) ? ("Decide what happens to her", g.Heart) : ("[scroll] Hold: cross out the name and write another", g.Heart);
        // Two lines for each half of the fight and no more: whoever is hunted cannot read a new one every second.
        bool holds = g.Mood is GuestMood.Holds or GuestMood.Bitten; if (holds && g.Has == "lamp") return ("[fire] Strike while she holds your light", g.Heart);
        // Only a light that stands near her on the ground calls her. One that hangs, or was left on another road, is no help here.
        if (w.Hunter.Lamp is { Yours: false, Lit: true, Hung: false, Where: LampAt.Ground } light && Far(light.At, g.Feet) < 14 && n.Stone == null && !holds && g.Mood != GuestMood.Freezes) return ("[low] Hold your breath, and she goes to your light", g.Heart);
        if (g.Second)
        {
            // Nothing is warm any more but a breath: the longer it was held, the longer she reaches into it.
            if (g.Mood == GuestMood.Freezes) return ("Wait until she comes back from the water", g.Heart);
            return holds || Breath.Much(w) > 1.5f && Breath.Held(w) == 0 ? ("When she reaches into your breath, [fire] strike", g.Heart) : ("[low] Hold your breath for a while, then breathe out and step aside", g.Heart);
        }
        if (holds || n.Stone != null && n.Carries <= 0) return ("[low] Hold your breath until she takes the stone, then [fire] strike", g.Heart);
        return ("[look] Take a hot stone from the stove, and roll it to her", n.Carries > 0 ? w.Hunter.Eyes + Scale(w.Hunter.Sight, 2) : BathYard.Fire + new Vector3(0, .25f, 0));
    }

    // ---------------------------------------------------------------- the hands

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        string step = w.Fact("hunt.water"); var n = Of(w);
        if (step == "signs" || step == "fight" && n.Guest is { Mood: GuestMood.Kneels })
        {
            foreach (var c in Clues) if ((step == "signs" || c.Id == "comb") && w.Fact("water.sign." + c.Id) == "") yield return new("water." + c.Id, c.At(), c.Look, x => { x.Facts["water.sign." + c.Id] = "1"; x.Tell(c.Text, 280); x.Cue(c.Id switch { "comb" => "splash", "towel" => "ice-crack", _ => "brush" }, c.At(), .5f); }) { Reach = c.Reach, Fights = step == "fight" };
            if (step == "signs" && w.Fact("water.night") == "") yield return new("water.wait", Bench - new Vector3(0, .1f, 0), w.Hour is > 21.2f or < 4 ? "Sit down and listen" : "Sit down and wait for the night", x => { x.Facts["water.night"] = "1"; x.Cue("wood", x.Hunter.Feet, .4f); }) { Reach = 2.6f };
        }
        if (step != "fight" || n.Guest is not { Hostile: true, Second: false }) yield break;
        if (n.Carries > 0) yield return new("water.set", w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f), "Roll the stone away from you", x =>
        {
            var now = Of(x); var h = x.Hunter; var way = Unit(Flat(h.Sight)); var at = h.Feet; for (int i = 0; i < 22; i++) at = Ground.Walk(at, Scale(way, .13f), .12f); now.Stone = Guest.Floor(at) + new Vector3(0, .06f, 0); (now.Lies, now.Carries) = (now.Carries, 0); x.Cue("stone", at, .7f);
        }) { Reach = 2, Fights = true };
        else if (n.Stone == null) yield return new("water.stone", BathYard.Fire + new Vector3(0, .25f, 0), "Take a hot stone and wrap it in cloth", x => { Of(x).Carries = Warm; x.Cue("cloth", x.Hunter.Eyes, .8f); x.Cue("hiss", BathYard.Fire, .6f); }) { Reach = 2.9f, Fights = true };
    }

    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Guest is not { } g || w.Fact("hunt.water") != "fight") return false; bool Has(PlayerButtons b) => (input.Pressed & b) != 0;
        if (g.Hostile && Has(Use) && w.Fact("water.name") is { Length: > 0 } name && !n.Thrown)
        {
            var to = g.Heart - w.Hunter.Eyes; if (Length(to) > 14 || Dot(Unit(to), w.Hunter.Sight) < .84f) return true; n.Thrown = true; w.Cue("paper", w.Hunter.Eyes, 1); g.Named(Right_(w)); if (Right_(w)) w.Speak("“That is what he called me,” she says, and stands still.", 260); else { w.Cue("burn", g.Heart, 1); w.Tell($"The paper burns. She is no {Names.First(x => x.Id == name).Name}.", 220); } return true;
        }
        if (g.Mood != GuestMood.Kneels) return false; if (g.Ticks < 90) return true; if (Has(Interact) && w.Offer?.Id == "water.comb") return false;
        if ((input.Held & (Reload | Inventory)) != 0) { w.Bound += 1 / 75f; if (w.Bound >= 1) { w.Bound = 0; if (Right_(w)) End(w, "bound"); else
            {
                // Whoever has written the wrong name is not left with the sword alone. The book has three, and one crosses them out one after the other.
                string crossed = w.Fact("water.crossed") + w.Fact("water.name") + ","; w.Facts["water.crossed"] = crossed; var next = Names.FirstOrDefault(x => !crossed.Contains(x.Id + ",")); if (next.Id != null) w.Facts["water.name"] = next.Id; w.Cue("paper", w.Hunter.Eyes, .8f);
                w.Tell($"The paper stays empty. You cross the name out and write another: {next.Name}.", 300);
            } } } else w.Bound = 0;
        if (Has(Interact) && Far(w.Hunter.Feet, g.Feet) < 4)
        {
            // Who only knows what she is does not yet know what was done. The comb says it, and he who heated the water.
            if (!Right_(w)) w.Tell("You ask what she wants. She does not answer to the name that you use.", 200); else if (w.Fact("water.sign.comb") == "") w.Tell("“My comb lies where the water runs out,” she says.", 260); else End(w, "settled");
        }
        return true;
    }
    public override bool Asks(ProjectGame w) => Of(w).Guest is { Mood: GuestMood.Kneels, Ticks: >= 90 };
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [("[fire] End it", "Its bone goes into your blade."), ("[scroll] Hold: bind it", "It will fight for you once."), (w.Fact("water.sign.comb") != "" ? "[look] Hold up the comb" : "[look] Ask what it wants", "It will remember you.")];
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at) { if (foe is not Guest { Mood: GuestMood.Kneels } g) return false; if (g.Ticks > 90) End(w, "killed"); return true; }

    private static void End(ProjectGame w, string how)
    {
        var g = Of(w).Guest!; w.Facts["water.end"] = how; w.Facts["water.at"] = FormattableString.Invariant($"{g.Feet.X:0.00},{g.Feet.Z:0.00}"); if (how == "killed") { w.Bones++; w.Cue("ice-burst", g.Heart, 1.2f); } else if (how == "bound") { w.Pictures++; w.Cue("bound", g.Heart, 1.2f); } else w.Friends++;
        w.Hush(); w.Open("after");
    }

    // ---------------------------------------------------------------- what comes after

    /// <summary>Before the door of the bath, under its porch.</summary>
    internal static Vector3 Door => Yunomori.Hall_.At.On(-.75f, .30f, 4.55f);
    private static Vector3 Knelt(ProjectGame w) { string[] p = w.Fact("water.at").Split(','); return p.Length == 2 ? Guest.Floor(new(Show.Number(p[0]), 0, Show.Number(p[1]))) : BathYard.Stand(-5, -6); }

    private static IEnumerable<Func<bool>> After(ProjectGame w)
    {
        var n = Of(w); string how = w.Fact("water.end"); var at = Knelt(w); if (w.Hour is > 4 and < 21.05f) w.Hour = 21.1f; n.Frost = n.Frosts = 1; n.Child = n.ChildBefore = Door; n.ChildAhead = Unit(Flat(at - Door)); var beside = at + Scale(Unit(Flat(Door - at)), 1.05f); int t = 0; w.Dog.Go(Hounds.Dogs.Heel);
        if (how == "settled")
        {
            var g = n.Guest = new Guest(w, n, 3); w.Foes.Add(g); g.Place(at, w.Hunter.Feet - at, GuestMood.Drinks); n.Yasu = n.YasuBefore = Door + new Vector3(.9f, 0, 0); n.Cup = 1; yield return () => ++t > 70; w.Cue("door", Door, .7f);
            // He brings the cup himself. It is the first time in eight winters that he does not look at the towel.
            n.Goes = true; t = 0; yield return () => Go(ref n.Yasu, ref n.YasuAhead, beside, 1.35f) || ++t > 1500; n.YasuAhead = Unit(Flat(at - n.Yasu)); g.Ahead = Unit(Flat(n.Yasu - at)); n.Goes = false;
            t = 0; yield return () => ++t > 50; w.Speak("“You were always so cold,” says Yasu. “We carried you in, all of us. We sang.”", 380); t = 0; yield return () => ++t > 390; w.Speak("“We sang so loud. We only wanted you to be warm.”", 330); t = 0; yield return () => ++t > 300;
            n.Cup = 2; w.Cue("cup", g.Heart, .5f); t = 0; yield return () => ++t > 170; w.Cue("gulp", g.Head, .5f); t = 0; yield return () => ++t > 120; n.Cup = 3; if (w.Fact("evening.cup") == "cup") { t = 0; yield return () => ++t > 60; w.Speak("“Two cups,” she says, and looks at you. “In eight winters.”", 300); t = 0; yield return () => ++t > 240; }
            // She looks over his shoulder at the child in the door, for a long time. Nobody says what she sees.
            t = 0; yield return () => ++t > 200; w.Speak("“She is not cold,” she says. “At night leave a window open for her.”", 380); t = 0; yield return () => ++t > 390; g.Go(GuestMood.Comes); n.Cup = 4;
            var out_ = BathYard.Stand(Gate.X, Gate.Y); bool through = false; t = 0; yield return () => { if (!through) through = Go(ref g.Feet, ref g.Ahead, out_, 1.1f); else Go(ref g.Feet, ref g.Ahead, Her + new Vector3(5, 0, 9), 1.1f); g.Feet = Guest.Floor(g.Feet); if (++t % 34 == 0) { w.Cue("run-bare", g.Feet, .25f); Hounds.Snowed.Of(w).Foot(w, g.Feet, g.Ahead, t % 68 == 0, .85f); } if (t == 300) w.Speak("“Where do you go?” says Yasu. “Up,” she says. “Somebody up there does not know how to send me home.”", 400); return t > 760; };
            End_(w, Verdict.Settled, "In the morning water runs under the street again. There are ten towels on the rail."); yield break;
        }
        if (how == "bound")
        {
            t = 0; yield return () => ++t > 60; w.Speak("The ink on the paper is white, and it does not dry.", 300); t = 0; yield return () => ++t > 330; n.Goes = true; n.Yasu = n.YasuBefore = Door + new Vector3(.9f, 0, 0); yield return () => Go(ref n.Yasu, ref n.YasuAhead, beside, 1.1f) || ++t > 1300; n.Goes = false; t = 0; yield return () => ++t > 60;
            w.Speak("“Is she cold in there?” says Yasu.", 260); t = 0; yield return () => ++t > 300; End_(w, Verdict.Bound, "The spring comes back lukewarm. In half of the houses nobody lights a lamp."); yield break;
        }
        t = 0; yield return () => ++t > 80; w.Speak(w.Fact("evening.cup") == "cup" ? "Where she knelt the snow is wet. In it lies a cup that you know." : "Where she knelt the snow is wet. It steams.", 300); t = 0; yield return () => ++t > 200; w.Cue("splash", BathYard.Stream(0), .8f);
        n.Goes = true; t = 0; yield return () => Go(ref n.Child, ref n.ChildAhead, at + Scale(Unit(Flat(Door - at)), .8f), 1.0f) || ++t > 1500; n.Goes = false; t = 0; yield return () => ++t > 70; w.Speak("“Who was it?” asks Koyuki.", 260); t = 0; yield return () => ++t > 330;
        End_(w, Verdict.Killed, "The spring runs hotter than anybody remembers. The eleventh towel is dry.");
    }
    private static bool Go(ref Vector3 feet, ref Vector3 ahead, Vector3 to, float speed) { var way = Flat(to - feet); if (Length(way) < .12f) return true; ahead = Turn(ahead, Unit(way), .10f); feet = Guest.Floor(feet + Scale(Unit(way), speed / 60)); return false; }
    private static void Closing(ProjectGame w, Now n) { if (n.Since > 260) n.Frost = MathF.Max(0, n.Frost - 1 / 700f); }
    private static void End_(ProjectGame w, Verdict verdict, string last) { w.Finish(verdict); Blade.Hands.Learns(w, "warm", Blade.Hands.How(verdict)); if (w.Fresh == "water") w.FreshTicks = -300; w.Speak(last, 480); }

    // ---------------------------------------------------------------- what one hears

    /// <summary>What one hears in the village: water under the street, drops from three gutters, each at its own pace, and somebody who hums behind a wall.</summary>
    public static void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        var ear = w.Hunter.Feet; if (Far(ear, Isle.Of("yunomori").At) > 130) return; string step = Step_(w); int t = step == "knock" ? Of(w).T : step is "fight" or "after" ? 9999 : -Before; float ice = Iced(w), still = Calm(w);
        var near = BathYard.Stream(0); for (int i = 1; i <= 24; i++) { var p = BathYard.Stream(i / 24f); if (Far(p, ear) < Far(near, ear)) near = p; } at("stream", near, .55f * (1 - (step == "fight" ? .35f : .8f) * still) * (1 - ice), 2, 26);
        // While it freezes one hears the edge of the ice come up the street.
        if (step == "fight" && ice is > 0 and < 1) at("bed_freeze", BathYard.Stream(1 - ice), 1, 4, 45);
        Vector3[] gutters = [Yunomori.On(-3.4f, -18.2f), Yunomori.On(-12.6f, -18.2f), Yunomori.On(1.8f, -21.5f)];
        for (int i = 0; i < gutters.Length; i++) at("bed_drops_" + i, gutters[i] + new Vector3(0, .4f, 0), .7f * (t < Drops + i * 55 ? 1 : 0), 2, 22);
        if (w.Hour is > 15 or < 1) at("bed_hum", Yunomori.On(-10.5f, -20.5f) + new Vector3(0, 1.4f, 0), .5f * (t < Hums ? 1 : 0), 3, 30);
    }

    public override void Draw(ProjectGame w, Canvas canvas) => Frost.Draw(w, canvas, Of(w));
    public override int Wants(ProjectGame w) => Math.Max(0, Of(w).Pick);
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill) => ColdWaterGuide.Think(w, Of(w), random, skill);

    // ---------------------------------------------------------------- the player who tests it

    /// <summary>Three kinds of players: below a third nobody holds his breath, below two thirds somebody only holds it, and above that it is bait.</summary>
    private static class ColdWaterGuide
    {
        public static PlayerCommand Think(ProjectGame w, Now n, SeededRandom random, float skill)
        {
            var h = w.Hunter; if (n.Wait > 0) n.Wait--; PlayerCommand Press(PlayerButtons b) { n.Wait = 24; return new(Held: b, Pressed: b); }
            PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .16) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
            PlayerCommand Walk(Vector3 to, bool run = true) { if (++n.Stuck % 30 == 0) { bool still = Far(n.Was, h.Feet) < .30f; n.Was = h.Feet; if (still) n.Aside = (int)((40 + 60 * random.Value()) * (random.Chance(.5f) ? 1 : -1)); } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); if (Math.Abs(n.Aside) > 40) return new(MoveX: side, MoveY: -.4); return Look(to with { Y = h.Eyes.Y - .2f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None)); }
            // Moves toward a place while the eyes stay on something else.
            PlayerCommand Strafe(Vector3 to, Vector3 eyes, PlayerButtons held = None) { var way = Unit(Flat(to - h.Feet)); var r = Right(h.Ahead); return Look(eyes, new(MoveX: Math.Clamp(Dot(way, r), -1, 1), MoveY: Math.Clamp(Dot(way, h.Ahead), -1, 1), Held: held)); }
            PlayerCommand Use_(string id, Vector3 at, float near = 1.7f) => Far(Flat(at), Flat(h.Feet)) > near ? Walk(at) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
            // The rail and the pool are in the way, so one goes round by the trodden path.
            Vector3 Round(Vector3 to) { var o = BathYard.On(0, 0); Vector2 a = new(h.Feet.X - o.X, h.Feet.Z - o.Z), b = new(to.X - o.X, to.Z - o.Z); if (a.Y > -10.6f == b.Y > -10.6f || a.X > -.6f && a.X < 2 && b.X > -3) return to; var gap = BathYard.On(-6.4f, -10.6f); return Far(Flat(gap), Flat(h.Feet)) < .9f ? to : gap; }
            string step = w.Fact("hunt.water");
            if (step == "signs")
            {
                foreach (var c in Clues) if (w.Fact("water.sign." + c.Id) == "") return Use_("water." + c.Id, Round(c.At()) is var go && Far(go, c.At()) > .1f ? go : c.At(), c.Reach - .9f);
                if (n.Pick < 0) n.Pick = random.Value() < .3f + skill * .7f ? 1 : random.Chance(.5f) ? 0 : 2; if (w.Fact("water.name") != Names[n.Pick].Id) return w.Reading || n.Wait > 0 ? default : Press(Reload); return Use_("water.wait", Bench);
            }
            if (n.Guest is not { } g || step != "fight") return step == "knock" ? n.Guest is { } comes ? Look(comes.Head, default, .06) : Look(BathYard.Stand(Gate.X, Gate.Y) + new Vector3(0, 1.3f, 0), default, .06) : default;
            float far = Far(Flat(g.Feet), Flat(h.Feet));
            if (g.Mood == GuestMood.Kneels)
            {
                if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); var wish = Right_(w) || n.Wish == Verdict.Killed ? n.Wish : Verdict.Bound; if (wish == Verdict.Settled && w.Fact("water.sign.comb") == "") wish = Verdict.Bound; if (g.Ticks < 240) return Look(g.Head, default, .06); if (far > (wish == Verdict.Killed ? 1.25f : 2.6f)) return Walk(g.Feet, false) with { Held = None };
                return Look(g.Head, wish == Verdict.Bound ? new(Held: Reload) : n.Wait > 0 ? default : Press(wish == Verdict.Settled ? Interact : Fire));
            }
            bool bait = skill > .66f, holds = skill > .33f; var away = h.Feet + Scale(Unit(Flat(h.Feet - g.Feet)), 3);
            // Nobody backs away from her through the whole wood: far from the water one goes round her and back. And whoever has met her three times has seen that she stands still while her hands are full.
            if (Far(Flat(BathYard.On(0, 0)), Flat(h.Feet)) > 30) { var home = Unit(Flat(BathYard.On(0, 0) - h.Feet)); var off = Unit(Flat(h.Feet - g.Feet)); away = h.Feet + Scale(Unit(home + Scale(off, .6f) + Scale(Right(off), .3f)), 3); }
            bool knows = int.TryParse(w.Fact("water.tries"), out int met) && met > 3;
            PlayerCommand Swing() => far > 1.45f ? Walk(g.Feet, far > 3.5f) : Look(g.Heart, h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? new(Held: Fire, Pressed: Fire) : new(MoveY: far > 1.0f ? .4 : 0), .25);
            // Everybody needs a moment to see what she does now.
            if (g.Mood != n.Last) { n.Last = g.Mood; n.Slow = (int)((8 + 46 * (1 - skill)) * random.Value()) + (random.Chance(.35f * (1.1f - skill)) ? 40 : 0); } if (n.Slow > 0) { n.Slow--; return Look(g.Head, default); }
            if (g.Mood == GuestMood.Bursts) return n.Wait == 0 && g.Ticks < 40 && far < 1.8f ? Strafe(away, g.Head, Jump) with { Pressed = Jump } : Strafe(away, g.Head);
            if (g.Open) return holds && !bait && !knows && g.Has != "stone" ? Look(g.Head, new(Held: Crouch)) : Swing();
            if (g.Mood == GuestMood.Freezes) return far < 4 ? Strafe(away, g.Head) : Look(g.Head, default);
            if (g.Mood == GuestMood.Blows) { var side = Right(Unit(Flat(h.Feet - g.Feet))); return Strafe(h.Feet + Scale(side, 3), g.Head, g.Ticks is > 40 and < 44 ? Jump : None) with { Pressed = g.Ticks == 42 ? Jump : None }; }
            // Never holds it: hacks at her whenever she is near.
            if (!holds) return far < 2.2f ? Swing() : Look(g.Head, new(MoveY: far > 3 ? .8 : 0));
            // Only holds it, and goes away from her.
            if (!bait) return far < 5 ? Strafe(away, g.Head, Crouch) : Look(g.Head, new(Held: Crouch));
            // Step aside in the last moment, if it was meant for him.
            if (g.Mood == GuestMood.Goes && far < 3 && Far(Flat(g.To), Flat(h.Feet)) < 1.3f && n.Wait == 0) { n.Wait = 30; return Look(g.Head, new(MoveX: 1, Held: Jump, Pressed: Jump)); }
            if (g.Mood == GuestMood.Shuts) return Far(Flat(g.To), Flat(h.Feet)) < 1.7f ? Strafe(h.Feet + Scale(Unit(Flat(h.Feet - g.To)), 2), g.Head, Crouch) : Look(g.Head, new(Held: Crouch));
            if (!g.Second)
            {
                if (n.Carries > 0) { if (w.Offer?.Id != "water.set") return Look(h.Eyes + Scale(h.Ahead, 3), default); var open = BathYard.Stand(-4.5f, -13.6f); return Far(Flat(h.Feet), Flat(open)) > 1.6f && far > 4 ? Walk(open) : n.Wait == 0 ? Press(Interact) : default; }
                if (n.Stone is { } stone) { float near = Far(Flat(stone), Flat(h.Feet)); return near < 2.2f ? Strafe(h.Feet + Scale(Unit(Flat(h.Feet - stone)), 2), stone, Crouch) : Look(stone, new(Held: Crouch)); }
                if (n.Hold == 0) return Use_("water.stone", Round(BathYard.Fire) is var way && Far(way, BathYard.Fire) > .1f ? way : BathYard.Fire + new Vector3(0, .25f, 0), 2.0f);
            }
            // The bait: hold it as long as it goes, let it out, and be somewhere else when she comes.
            if (Breath.Held(w) > 0 && Breath.Held(w) < 300) return far < 3.4f ? Strafe(away, g.Head, Crouch) : Look(g.Head, new(Held: Crouch)); if (Breath.Held(w) >= 300) return Look(g.Head, default);
            if (Breath.Last(w) is { } cloud && Breath.Hanging(w).Any(c => c.Of.Much > 1.8f)) { float near = Far(Flat(cloud), Flat(h.Feet)); return near < 2.3f ? Strafe(h.Feet + Scale(Unit(Flat(h.Feet - cloud)), 2) + Scale(Right(Unit(Flat(h.Feet - cloud))), .8f), g.Head) : Look(g.Head, default); }
            return Look(g.Head, new(Held: Crouch));
        }
    }
}
