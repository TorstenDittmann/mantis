using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Hounds;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Folk;

/// <summary>
/// Those who are on the way by day. Each leaves one place in the morning and is at another in the afternoon, on the real roads and at the pace of a person: an hour is 150 seconds.
/// Where somebody is far away follows from the hour alone and costs nothing. Only close to the hunter do they have feet of their own: they step aside, stop for a word, and make up for it later.
/// See briefs/travellers.md.
/// </summary>
internal static partial class Travellers
{
    /// <summary>From here on they walk by themselves, and how far a word reaches.</summary>
    private const float Meets = 130, Hears = 2.6f, HourTicks = 9000;

    /// <summary>
    /// One of them. Beds are the roads in the order in which they are walked, counted from one, and below zero from their end. From and To are the places between which the way lies. Leaves is the hour, and Pace metres in a second.
    /// Rests are places with the hours that are spent there. Returns says that every second day leads back the same way.
    /// </summary>
    internal sealed record Goer(string Id, string Who, int[] Beds, string From, string To, float Leaves, float Pace, (string Place, float Hours)[] Rests, bool Returns = false)
    {
        /// <summary>One of those who only pass by, see Passing.</summary>
        public bool Plain { get; init; }
        /// <summary>There and back on one day.</summary>
        public bool Round { get; init; }
        public float Late { get; init; } = 1.2f;
        /// <summary>Where the way ends if not in the middle of the place, as before a gate.</summary>
        public Vector3? End { get; init; }
        /// <summary>From this hour on somebody walks faster, because it is getting dark. Zero for never.</summary>
        public float Hurries { get; init; }
        public float PaceAt(float hour) => Hurries > 0 && hour >= Hurries ? Pace * Haste : Pace;
        private const float Haste = 1.4f;
        /// <summary>Whoever carries the most sits down once in every hour, for as long as it takes to breathe again.</summary>
        public bool Breathes(float hour) => Id == "tazu" && hour - MathF.Floor(hour) is > .58f and < .69f && hour > Leaves + .2f && hour < Arrives - .2f;
        /// <summary>Who walks behind somebody else, how far, and on which side.</summary>
        public string? Behind { get; init; }
        private (Vector3[] Points, float[] Along)? _laid;
        private (Vector3[] Points, float[] Along) Laid => _laid ??= Lay(Beds, Isle.Of(From).At, End ?? Isle.Of(To).At);
        public float Length => Laid.Along[^1];
        public Vector3 On(float s)
        {
            var (points, along) = Laid; s = Math.Clamp(s, 0, along[^1]); int i = Array.BinarySearch(along, s); if (i < 0) i = ~i; i = Math.Clamp(i, 1, along.Length - 1);
            float l = along[i] - along[i - 1]; return l < 1e-4f ? points[i] : Mix(points[i - 1], points[i], (s - along[i - 1]) / l);
        }
        /// <summary>Which way the road goes there. Over a few metres, so that nobody turns on the spot at a corner.</summary>
        public Vector3 Way(float s) => Unit(Flat(On(s + 1.6f) - On(s - 1.6f)));
        public float Near(Vector3 p) => Onward.On(Laid.Points, p).S;

        // The hours of a day as a line with corners: when, and how far then.
        private (float Hour, float S)[]? _day;
        private (float Hour, float S)[] Day
        {
            get
            {
                if (_day != null) return _day; var all = new List<(float, float)>(); float hour = Leaves, s = 0, quick = Pace * HourTicks / 60; all.Add((hour, s));
                void Walk(float to)
                {
                    float left = Math.Abs(to - s); if (Hurries > 0 && hour + left / quick > Hurries) { if (hour < Hurries) { float slow = (Hurries - hour) * quick; s += Math.Sign(to - s) * slow; hour = Hurries; all.Add((hour, s)); left -= slow; } left /= Haste; }
                    hour += left / quick; s = to; all.Add((hour, s));
                }
                foreach (var (at, hours) in Rests.Select(r => (Near(Isle.Of(r.Place).At), r.Hours)).OrderBy(r => r.Item1)) { Walk(at); hour += hours; all.Add((hour, s)); }
                Walk(Length); if (Round) { hour += .4f; all.Add((hour, Length)); foreach (var (h, at) in all.Take(all.Count - 1).Reverse().Skip(1).ToArray()) Walk(at); }
                return _day = [.. all];
            }
        }
        public float Arrives => Day[^1].Hour;
        /// <summary>How far along the way at an hour, and whether it leads back just then. Nobody is out before the day begins or long after it has ended.</summary>
        public (float S, bool Back)? At(float hour, bool back)
        {
            var day = Day; if (hour < Leaves - .5f || hour > day[^1].Hour + Late) return null; float s = day[^1].S; bool turned = false;
            for (int i = 0; i + 1 < day.Length; i++) if (hour < day[i + 1].Hour) { float t = Math.Clamp((hour - day[i].Hour) / MathF.Max(1e-4f, day[i + 1].Hour - day[i].Hour), 0, 1); s = Mix(day[i].S, day[i + 1].S, t); turned = day[i + 1].S < day[i].S; break; }
            if (hour > day[^1].Hour) turned = Round; return Returns && back ? (Length - s, true) : (s, turned);
        }

        private static (Vector3[], float[]) Lay(int[] beds, Vector3 from, Vector3 to)
        {
            var all = new List<Vector3>(); var roads = Isle.Beds.ToArray(); foreach (int b in beds)
            {
                // A road may begin in the middle of the one before it, or of the next one: then only the part from there on is walked.
                var bed = roads[Math.Abs(b) - 1]; if (b < 0) bed = [.. bed.Reverse()]; float past = all.Count == 0 ? 0 : Onward.On(bed, all[^1]).S, gone = 0; for (int i = 0; i < bed.Count; i++) { if (i > 0) gone += Far(bed[i - 1], bed[i]); if (gone < past - .1f) continue; var p = bed[i]; if (all.Count == 0 || Far(all[^1], p) > .05f) all.Add(p); }
            }
            float a = Onward.On(all, from).S, z = Onward.On(all, to).S; var kept = new List<Vector3> { Onward.Point(all, a) }; float s = 0; for (int i = 1; i < all.Count; i++) { s += Far(all[i - 1], all[i]); if (s > a + .1f && s < z - .1f) kept.Add(all[i]); } kept.Add(Onward.Point(all, z));
            var along = new float[kept.Count]; for (int i = 1; i < along.Length; i++) along[i] = along[i - 1] + Far(kept[i - 1], kept[i]); return ([.. kept], along);
        }
    }

    /// <summary>Before the gate of the monastery, two steps from the threshold.</summary>
    private static readonly Vector3 Gate = new(-490.8f, 0, -146.2f);

    // The roads of the island, see Isle: 1 den to Momiji, 2 to the monastery, 3 to the mill, 4 Momiji to Amagaura, 5 to the pass, 6 to the drowned temple, 7 Amagaura to Tokowa, 8 to the roots, 9 to Yunomori, 10 to the castle, 11 up the dark mountain.
    internal static readonly Goer[] All =
    [
        new("tazu", "Tazu", [-4], "salt", "momiji", 7, 1.10f, [("foxgate", .5f)], true),
        new("jiro", "Jiro", [-4], "salt", "momiji", 7, 1.10f, [("foxgate", .5f)], true) { Behind = "tazu" },
        new("kinu", "Kinu", [-7], "tokowa", "amagaura", 6.5f, 1.20f, [("tea", .6f), ("umbrellas", .3f)], true),
        new("doan", "Doan", [-4, 2], "amagaura", "monastery", 6, 1.0f, [("fireflies", .3f), ("momiji", .5f)], true) { End = Gate },
        new("ine", "Ine", [-4, 2], "amagaura", "monastery", 6, 1.0f, [("fireflies", .3f), ("momiji", .5f)], true) { Behind = "doan", End = Gate },
        // The hunter walks at 3.3 metres in a second and runs at 5.9, so whoever runs for a living must be faster than a walk.
        new("matahachi", "Matahachi", [4, 7], "momiji", "tokowa", 9, 4.4f, []) { Round = true, Late = .3f },
        new("sakubei", "Sakubei", [-11, 7], "firstgate", "terraces", 14.4f, .82f, []) { Late = .6f },
        new("oyuki", "Oyuki", [-1], "momiji", "den", 13, .95f, [("lanterns", .2f)]) { Round = true, Late = 0, Hurries = 14.4f },
        .. Passing,
    ];
    internal static Goer Of(string id) => Array.Find(All, g => g.Id == id)!;

    /// <summary>Somebody who is close enough to be met.</summary>
    internal sealed class Walker(Goer way)
    {
        public Goer Way { get; } = way;
        public float S, Pace, Aside; public Vector3 Feet, Was, Ahead; public bool Back, There;
        /// <summary>For how long they stand still, and whether they look at the hunter then.</summary>
        public int Stops; public bool Looks, Sits, Shy;
        public string Text = ""; /* Whether somebody has just gone by. */ public bool Passed; public int Since; public int Beside, /* For how many ticks it is that they have noticed the hunter. */ Met; public bool Said; public Walker? With; /* What walks at her side. */ public Creature? Goat; public int Eats; public float Goal = -1;
        public Vector3 Mouth => Feet + new Vector3(0, 1.42f, 0);
    }
    private sealed class Now { public readonly Walker[] Walkers = [.. All.Select(g => new Walker(g))]; public float Hour = -1; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static Walker[] Out(ProjectGame w) => Of(w).Walkers;
    internal static Walker Of(ProjectGame w, string id) => Array.Find(Of(w).Walkers, a => a.Way.Id == id)!;
    public static void Forget(ProjectGame w) => Games.Remove(w);

    private static bool Odd(ProjectGame w) => w.Fact("roads.day") == "odd";
    /// <summary>The roads fill on the first morning after the wake, when the town knows that somebody can walk there again.</summary>
    public static bool Day(ProjectGame w) => w.Chapter == Chapter.Free && w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none" && !Tale.Bride.Waits(w);
    private static bool Goes(ProjectGame w, string id) => id switch
    {
        "jiro" => Home(w), "oyuki" => w.Fact("oyuki.home") is "suma" or "headman" or "den", "matahachi" => !Tale.Letter.Busy(w), _ => true
    };
    /// <summary>Whether the boy out of the ice is with his sister.</summary>
    public static bool Home(ProjectGame w) => w.Fact("castle.jiro") == "home";
    /// <summary>Whether somebody is out just now, whom the town or the village would otherwise have at home.</summary>
    public static bool Away(ProjectGame w, string id) => Day(w) && Goes(w, id) && Of(id) is var g && w.Hour > g.Leaves && w.Hour < g.Arrives;
    /// <summary>Where somebody is by the clock, or nothing if they are at home.</summary>
    public static Vector3? Where(ProjectGame w, string id) => Day(w) && Goes(w, id) && Of(id) is var g && g.At(w.Hour, Odd(w)) is { } at ? g.On(at.S) : null;

    /// <summary>Whom somebody has met last on the road today, by the clock alone, or nobody. The two of a pair count as the first of them.</summary>
    public static string? Met(ProjectGame w, string id)
    {
        var own = Of(id); bool odd = Odd(w); string? last = null; float when = 0; foreach (var g in All) if (g.Id != id && g.Behind == null && !g.Plain && Goes(w, g.Id))
                for (float h = MathF.Max(own.Leaves, g.Leaves) + .05f; h < w.Hour - .05f; h += .04f) if (h > when && h < own.Arrives && h < g.Arrives && own.At(h, odd) is { } a && g.At(h, odd) is { } b && Far(own.On(a.S), g.On(b.S)) < 14) (last, when) = (g.Id, h);
        return last;
    }

    // ---------------------------------------------------------------- the day

    public static void Tick(ProjectGame w)
    {
        var n = Of(w); float before = n.Hour; n.Hour = w.Hour;
        // After every night those who went one way go the other. And whoever has slept beside the boy's fire finds that he has left.
        if (before >= 0 && w.Hour < before - 1) { w.Facts["roads.day"] = Odd(w) ? "even" : "odd"; w.Facts["count.day"] = ""; foreach (string key in w.Facts.Keys.Where(k => k.StartsWith("today.")).ToArray()) w.Facts[key] = ""; if (w.Fact("tazu.knife") != "") w.Facts["tazu.sack"] = "1"; if (w.Fact("castle.end") == "thaw" && w.Fact("castle.spear") != "" && w.Fact("castle.jiro") == "") w.Facts["castle.jiro"] = Exact.Far(w.Hunter.Feet, Isle.Of("castle").At) > 90 ? "home" : ""; }
        Learns(w); bool day = Day(w), jumped = before >= 0 && MathF.Abs(w.Hour - before) > .02f; var h = w.Hunter;
        foreach (var a in n.Walkers)
        {
            var g = a.Way; var at = day && Goes(w, g.Id) ? g.At(w.Hour, Odd(w)) : null; if (g.Behind is { } first && at is { } led) at = led with { S = Math.Clamp(led.S + (led.Back ? 1 : -1) * (g.Id == "jiro" ? 2.6f : .25f), 0, g.Length) };
            if (at is not { } goal) { if (a.There && Far(a.Feet, h.Feet) < Meets && h.Ahead is var see && Dot(see, Flat(a.Feet - h.Feet)) > 0 && Far(a.Feet, h.Feet) < 60 && !jumped) { a.Was = a.Feet; continue; } a.There = false; continue; }
            if (!a.There || jumped) { var spot = g.On(goal.S); if (Far(spot, h.Feet) > Meets) { a.There = false; continue; } Appear(w, a, goal); }
            else if (Far(a.Feet, h.Feet) > Meets + 15) { a.There = false; continue; }
            Live(w, n, a, goal);
        }
    }
    private static bool Rests(ProjectGame w, Walker a, (float S, bool Back) goal) => a.Way.At(w.Hour + .012f, Odd(w)) is not { } soon || MathF.Abs(soon.S - goal.S) < .05f || a.Way.Behind != null && Rests(w, Of(w, a.Way.Behind), a.Way.At(w.Hour, Odd(w)) ?? goal);
    private static float Usual(Goer g) => g.Id switch { "ine" => 1.15f, "doan" => .15f, "jiro" => .9f, "matahachi" => .2f, _ => .75f };
    private static void Appear(ProjectGame w, Walker a, (float S, bool Back) goal)
    {
        (a.There, a.S, a.Back, a.Pace, a.Stops, a.Sits, a.Beside, a.Goal, a.Text) = (true, goal.S, goal.Back, Rests(w, a, goal) ? 0 : a.Way.Pace, 0, false, 0, -1, ""); a.Said = false; a.Met = 0; var way = Scale(a.Way.Way(a.S), a.Back ? -1 : 1); a.Aside = Usual(a.Way); a.Ahead = a.Way.Id == "sakubei" && !Tale.After.Turned(w) ? Scale(way, -1) : way;
        a.Feet = a.Was = Ground.Walk(Ground.On(a.Way.On(a.S) + Scale(Right(way), a.Aside)), default, .3f);
    }

    private static void Live(ProjectGame w, Now n, Walker a, (float S, bool Back) goal)
    {
        var g = a.Way; var h = w.Hunter; a.Was = a.Feet; bool backwards = g.Id == "sakubei" && !Tale.After.Turned(w); float usual = g.PaceAt(w.Hour), sign = a.Back ? -1 : 1, near = Far(a.Feet, h.Feet); var moved = Flat(h.Feet - h.FeetBefore);
        if (w.VoiceTicks <= 0 || w.Voice != a.Text) a.Text = "";
        if (goal.Back != a.Back && MathF.Abs(goal.S - a.S) < 6) { a.Back = goal.Back; sign = -sign; }
        // Whoever has to go back to a stone does that first. Then the day goes on, a little faster until the time is made up.
        float aim = a.Goal >= 0 ? a.Goal : goal.S, behind = (aim - a.S) * sign; if (a.Goal >= 0 && MathF.Abs(a.Goal - a.S) < .5f) { a.Goal = -1; a.Stops = 90; }
        bool returns = a.Goal >= 0; bool breathes = g.Breathes(w.Hour) || g.Behind != null && Of(g.Behind).Breathes(w.Hour); float wants = a.Stops > 0 || breathes ? 0 : returns ? usual : behind > 3 ? usual * 1.18f : behind > .4f ? usual : behind > -.6f ? Math.Clamp(behind + .6f, 0, 1) * usual : 0;
        var way = Scale(g.Way(a.S), sign * (returns ? -1 : 1)); var right = Right(way);
        // Out of the way, to the side on which the hunter is not. Somebody who stands exactly before them is waited for, for a moment.
        var to = Flat(h.Feet - a.Feet); float before = Dot(to, way), beside = Dot(to, right); bool meets = before is > -.6f and < 7 && MathF.Abs(beside) < 1.7f; float side = breathes ? 1.7f : Usual(g); if (meets) side = a.Aside + (beside > 0 ? -1.5f : 1.5f); side = Math.Clamp(side, -1.9f, 1.9f); side += MathF.CopySign(Berth(w, a, near), side);
        a.Aside += Math.Clamp(side - a.Aside, -.016f, .016f); if (meets && before is > 0 and < 1.3f && MathF.Abs(beside) < .7f && g.Id != "matahachi") wants = MathF.Min(wants, .25f);
        a.Pace += Math.Clamp(wants - a.Pace, -.045f, .03f); a.S = Math.Clamp(a.S + a.Pace / 60 * sign * (returns ? -1 : 1), 0, g.Length); if (a.Stops > 0) a.Stops--;
        if (a.Pace > .02f)
        {
            var goes = Flat(g.On(a.S) + Scale(right, a.Aside) - a.Feet); float off = Length(goes); if (off > 5) a.Feet = Ground.On(g.On(a.S) + Scale(right, a.Aside)); else a.Feet = Ground.Walk(a.Feet, off < 1e-3f ? default : Scale(goes, MathF.Min(1, a.Pace * 1.35f / 60 / off)), .28f);
            a.Ahead = Turn(a.Ahead, backwards && !a.Shy ? Scale(way, -1) : way, .07f);
        }
        else { a.Feet = Ground.Walk(a.Feet, default, .28f); if (a.Looks && near < (g.Id == "kinu" ? 16 : 5) && !(backwards && !a.Shy)) a.Ahead = Turn(a.Ahead, Unit(to), .05f); }
        if (a.Stops == 0) a.Looks = a.Shy = false;
        // Where they rest they sit down, and at both ends of the way.
        a.Sits = a.Pace < .02f && (breathes || a.Stops == 0 && Rests(w, a, goal)) && g.Id is not ("matahachi" or "oyuki");
        Own(w, n, a, near, moved);
    }
    private static void Says(ProjectGame w, Walker a, string text, int stands = -1)
    {
        int ticks = 110 + text.Length * 4; w.Speak(text, ticks); (a.Text, a.Since, a.Looks) = (text, w.Tick, true); if (stands != 0) a.Stops = stands > 0 ? stands : ticks + 30;
    }

    // ---------------------------------------------------------------- what is special about each

    private static void Own(ProjectGame w, Now n, Walker a, float near, Vector3 moved)
    {
        var h = w.Hunter; float step = Length(moved) * 60; if (a.Way.Plain) Passes(w, a, near); bool quiet = w.VoiceTicks <= 0 && w.LineTicks <= 0; if (a.Said && near > 40) a.Said = false;
        switch (a.Way.Id)
        {
            case "matahachi":
                // From behind he calls, so that one gets out of the way. Whoever runs beside him hears what he knows.
                if (quiet && a.Beside == 0 && !a.Said && near is < 20 and > 6 && Dot(Unit(Flat(a.Feet - h.Feet)), h.Ahead) < -.2f && Dot(Flat(h.Feet - a.Feet), a.Ahead) > 0) { a.Beside = 1; Says(w, a, Words.Of("matahachi.calls"), 0); }
                if (near < 4 && step > 1.8f && Dot(Unit(moved), a.Ahead) > .7f) a.Beside = Math.Max(a.Beside, 0) + 1; else if (near > 9 && a.Said && a.Beside > 0) { a.Beside = 0; if (quiet && Dot(Flat(h.Feet - a.Feet), a.Ahead) < 0) Says(w, a, Words.Of("matahachi.behind"), 0); }
                if (!a.Said && a.Beside > 80 && quiet) { a.Said = true; Says(w, a, Words.For(w, a.Way.Id), 0); }
                break;
            case "ine":
                // One walks behind them without a word, and at some time one of them says it. Each day one thing.
                var priest = Array.Find(n.Walkers, o => o.Way.Id == "doan")!; a.Goal = priest.Goal; if (a.Goal >= 0 || a.Stops > 0) { a.Beside = 0; break; } if (near < 8 && a.Pace > .5f && quiet) a.Beside++; else if (near > 12) a.Beside = 0;
                if (a.Beside == 60 * 32 && !a.Said) { string text = Words.For(w, "ine"); a.Said = true; w.Facts["ine.told"] = "1"; Says(w, text.Contains("Doan") ? priest : a, text, 0); }
                break;
            case "doan": if (_lost(w, a) is { } next) Says(w, next.Who, next.Text, 0); break;
            case "sakubei":
                if (Tale.After.Turned(w)) { if (near < 5 && quiet && w.Facts.TryAdd("sakubei.home", "1")) Says(w, a, Tale.After.Behind); break; }
                if (near < 5 && step > .3f && Dot(Unit(moved), h.Ahead) < -.5f && Dot(moved, a.Ahead) < 0) { if (++a.Beside == 150 && quiet) { w.Facts["sakubei.laughed"] = "1"; Says(w, a, Words.Next(w, "sakubei.beside"), 0); } } else if (a.Beside > 0 && near > 9) a.Beside = 0;
                break;
            case "kinu":
                // Whoever stands still beside her for a few breaths has a mended sleeve. Whoever walks off has a needle in it.
                // She has seen the sleeve, and once one is past she turns round to see the other one.
                if (near < 3.6f) a.Passed = true; else if (a.Passed && near > 6 && a.Beside == 0) { a.Passed = false; if (near < 16 && a.Stops == 0 && Dot(Flat(h.Feet - a.Feet), a.Ahead) < 0) (a.Stops, a.Looks) = (130, true); }
                if (a.Beside == 0) break; a.Stops = Math.Max(a.Stops, 40); a.Looks = true; bool left = near > 2.4f || step > 1; if (left && a.Beside > 30) { a.Beside = 0; w.Facts["sleeve"] = "needle"; Says(w, a, Words.Of("kinu.leaves"), 200); }
                else if (++a.Beside == 400) { a.Beside = 0; w.Facts["sleeve"] = "red"; w.Cue("cloth", a.Mouth, .4f); Says(w, a, Words.Of("kinu.mended")); } else if (a.Beside % 110 == 60) w.Cue("cloth", a.Mouth, .2f);
                break;
        }
    }
    // When they have lost their number, the widow says hers and then the priest his.
    private static (Walker Who, string Text)? _lost(ProjectGame w, Walker priest) => priest.Goal < 0 || w.VoiceTicks > 0 ? null : priest.Since is var since && priest.Beside == 1 ? (Next(priest, 2), Words.Of("count.2")) : priest.Beside == 2 ? (Next(priest, 0, true), Words.Of("count.3")) : null;
    private static Walker Next(Walker priest, int step, bool self = false) { priest.Beside = step; return self ? priest : priest.With!; }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        foreach (var h in Missed(w)) yield return h;
        foreach (var a in Of(w).Walkers)
        {
            if (!a.There || Far(a.Feet, w.Hunter.Feet) > 5) continue; string id = a.Way.Id; var at = a.Feet + new Vector3(0, a.Sits ? .75f : 1.15f, 0);
            if (id == "matahachi") { if (w.Fact("said.matahachi.ape") != "" && w.Fact("said.matahachi.me") == "" && a.Said && w.VoiceTicks <= 0) yield return new("road.me", at, "“That was me.”", g => { g.Facts["said.matahachi.me"] = "1"; Says(g, Of(g, id), Words.Of("matahachi.no"), 0); }) { Reach = 4.5f }; continue; }
            string name = w.Fact("met." + id) != "" ? id is "doan" ? "the priest" : id is "ine" ? "the widow" : a.Way.Who : id switch { "tazu" => "the woman with the salt", "jiro" => "the boy", "kinu" => "the woman with the drawers", "doan" => "the priest", "ine" => "the widow", "sakubei" => "the man who walks backwards", _ => a.Way.Who };
            if (id == "tazu" && w.Fact("castle.sleeve") != "" && w.Fact("tazu.knife") == "" && Words.Dead(w)) yield return new("road.knife", at - new Vector3(0, .1f, 0), "Give her the small knife", g => { g.Facts["tazu.knife"] = "1"; var one = Of(g, id); one.Said = true; Says(g, one, Words.Of("tazu.takes"), 420); }) { Reach = Hears };
            else if (id == "jiro" && w.Fact("castle.knife") != "" && w.Fact("jiro.knife") == "") yield return new("road.knife", at - new Vector3(0, .1f, 0), "Give him the small knife", g => { g.Facts["jiro.knife"] = "1"; var one = Of(g, id); one.Said = true; Says(g, one, Words.Of("jiro.takes")); Of(g, "tazu").Stops = one.Stops; }) { Reach = Hears };
            else if (!a.Said && (!a.Way.Plain || Words.Has(id))) yield return new("road." + id, at, "Talk to " + name, g => Talk(g, Of(g, id))) { Reach = Hears };
            else if (id == "kinu" && a.Beside == 0 && w.Fact("sleeve") == "") yield return new("road.sleeve", at, "Hold still", g => { var one = Of(g, id); one.Beside = 1; one.Stops = 60; Says(g, one, Words.Of("kinu.sews"), 60); }) { Reach = 2.2f };
            if (id == "sakubei" && !a.Sits && !a.Shy && a.Stops == 0) yield return new("road.turn", a.Feet + new Vector3(0, 1.32f, 0) + Scale(Right(a.Ahead), .22f), "Turn him round", g => { var one = Of(g, id); one.Shy = true; g.Facts["sakubei.met"] = "turned"; g.Cue("cloth", one.Mouth, .4f); Says(g, one, Words.Of("sakubei.turned"), 240); }) { Reach = 1.9f };
        }
    }
    private static void Talk(ProjectGame w, Walker a)
    {
        string id = a.Way.Id; w.Facts["met." + id] = "1"; a.Said = true;
        // Those two lose their number, and with it the way since the last stone.
        if (id is "doan" or "ine")
        {
            var one = Of(w, "doan"); var other = Of(w, "ine"); one.Said = other.Said = true; string today = Odd(w) ? "odd" : "even"; if (one.Pace < .3f || w.Fact("count.day") == today) { Says(w, one, Words.Of("count.again"), 0); return; }
            // The stones stand forty metres apart, counted from where they set out this morning.
            float length = one.Way.Length, gone = one.Back ? length - one.S : one.S; gone = MathF.Max(0, MathF.Floor(gone / 40) * 40); one.Goal = other.Goal = one.Back ? length - gone : gone; w.Facts["count.day"] = today; Says(w, one, Words.Of("count.1"), 420); other.Stops = one.Stops; one.Looks = other.Looks = true; other.Beside = 0; one.Beside = 1; one.With = other; return;
        }
        Says(w, a, Words.For(w, id)); if (id == "tazu" && Home(w)) Of(w, "jiro").Stops = a.Stops; if (id == "jiro") Of(w, "tazu").Stops = a.Stops;
    }
    /// <summary>Where a line comes from that one of them says.</summary>
    public static Vector3? Mouth(ProjectGame w, string text) { foreach (var a in Of(w).Walkers) if (a.There && a.Text != "" && a.Text == text) return a.Mouth; return null; }

    /// <summary>"travellers:tazu@10" stands on the road before her, "travellers:doan:odd@10" on the way back.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        (w.Facts["hunt.ape"], w.Facts["hunt.wake"], w.Facts["hunt.home"], w.Facts["oyuki.home"]) = ("settled", "none", "none", "suma"); if (words.Contains("odd")) w.Facts["roads.day"] = "odd"; if (words.Contains("rain")) Blade.Drill.Rains = true; if (words.Contains("home")) w.Facts["castle.jiro"] = "home"; foreach (string end in (string[])["killed", "bound"]) if (words.Contains(end)) w.Facts["hunt.ape"] = end; if (words.Contains("nobody")) w.Facts["hunt.ape"] = "";
        if (words.Contains("jacket") || words.Contains("hoe")) { var place = words.Contains("hoe") ? Furrow.Value : Line.Value; var stands = Ground.On(Vector3.Transform(new Vector3(.3f, 0, words.Contains("hoe") ? 4.2f : 2.6f), Place(place))); var see = Flat(place.At - stands); return (stands, Math.Atan2(-see.X, -see.Z)); }
        var g = Of(words.Length > 1 ? words[1] : "tazu"); var at = g.At(w.Hour, Odd(w)) ?? (0, false); float sign = at.Back ? -1 : 1; var before = g.On(at.S + sign * 9); var way = Scale(g.Way(at.S + sign * 4), -sign); return (Ground.On(before + Scale(Right(way), 1.2f)), Math.Atan2(-way.X, -way.Z));
    }
}
