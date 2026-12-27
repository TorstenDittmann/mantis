using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Two old men sit in the teahouse of Momiji, each for himself, and ask for nothing. On a morning after the first hunt both go home, in opposite directions, and one can walk with only one of them.
/// There is no question and no answer: whoever is still beside a man at the last house has chosen him. The dog can go with the other one.
/// Facts: "roads.first" is whom one walked with, "roads.lost" who walked alone, "dog.with" whom the dog goes with.
/// </summary>
internal sealed class Parting : Hunt
{
    public override string Id => "roads";
    public override string Title => "Two roads";
    public override Place Where => Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("street", Street), new("hill", Hill), new("snow", First), new("forty", Forty), new("down", Down), new("rain", Rain), new("marsh", Marsh), new("shed", Home)];

    /// <summary>Not before the bride, the pond and the breakfast after the first night are over.</summary>
    public override bool Ready(ProjectGame w) => w.Fact("hunt.ape") is "killed" or "bound" or "settled" && w.Fact("hunt.wake") == "none" && w.Fact("hunt.home") == "none" && w.Fact("hunt.mill") is "killed" or "bound" or "settled" && w.Fact("rest.otama") == "" && w.Fact("roads.sat") != "" && w.Hour is > 5.4f and < 10.5f && Far(w.Hunter.Feet, Middle) < 34;

    // ---------------------------------------------------------------- the two

    /// <summary>One of them: his road, how far he is on it, and what he does there.</summary>
    internal sealed class Man(string id, int road, float shop, float seat, float back)
    {
        public readonly string Id = id; public readonly Wake.Guest Body = new(id, 0, 0, true) { Holds = true }; public readonly IReadOnlyList<Vector3> Road = Way(road);
        // In Yunomori it goes on along the street that people have trodden, up to the gate of the bath.
        private static readonly Lazy<Vector3[]> Pass_ = new(() => { var lane = Pass.BathYard.Lane.ToArray(); return [.. Pass.ShutGate.Past(Isle.Beds.ElementAt(4)).TakeWhile(p => Far(p, lane[0]) > 9), .. lane]; });
        // In Amagaura he does not go to the houses. He goes to the shed, where a sixth place is swept.
        private static readonly Lazy<Vector3[]> Coast_ = new(() => { float kept = Coast.Shed.Middle(Coast.Shed.Kept), side = Coast.Shed.Half + 1.7f; return [.. Isle.Beds.ElementAt(3), Coast.Amagaura.In(side, 0, -Coast.Shed.Deep - 2), Coast.Amagaura.In(side, 0, 4.7f), Coast.Amagaura.In(kept, 0, 4.7f), Coast.Amagaura.In(kept, 0, 1.6f)]; });
        private static IReadOnlyList<Vector3> Way(int road) => road == 4 ? Pass_.Value : road == 3 ? Coast_.Value : Isle.Beds.ElementAt(road);
        public float Long { get { float s = 0; for (int i = 1; i < Road.Count; i++) s += Far(Road[i - 1], Road[i]); return s; } }
        /// <summary>Metres along his road, how long he has stood and waited, and how long somebody has walked beside him.</summary>
        public float S; public int Waited, Beside, Behind; public bool Goes, Gone, Left; public float Pace = 1.45f, Went, Bends; public Vector3 Faced;
        /// <summary>The cushion in the shop: he looks out into the street.</summary>
        public Vector3 Seat { get { var (h, at) = Homes.Momiji.Tea; return at.On(shop * Townhouse.Ken - h.X + seat, Townhouse.Raised + .05f, h.Z - back); } }
        public Vector3 Along(float s)
        {
            for (int i = 0; i + 1 < Road.Count; i++) { float one = Far(Road[i], Road[i + 1]); if (s <= one) return Ground.On(Mix(Road[i], Road[i + 1], s / one)); s -= one; }
            return Road[^1];
        }
        /// <summary>How far along his road somebody stands, if they are near it at all.</summary>
        public float Of(Vector3 p) { float best = 9, at = -1, s = 0; for (int i = 0; i + 1 < Road.Count && s < 1250; i++) { float far = Far(Road[i], p); if (far < best) (best, at) = (far, s); s += Far(Road[i], Road[i + 1]); } return at; }
    }
    internal sealed class Now
    {
        public readonly Man Tokuji = new("tokuji", 4, 1, .52f, 1.02f), Genpachi = new("genpachi", 3, 2, 1.47f, 1.34f); public bool Sit, Ask, Quiet; public float Hush, Fall; public int Said = -9999; public string With = ""; public float Clock = -1; public int Pick = -1, Stuck, Aside, Ticks; public Vector3 Was;
        public Man[] Men => [Tokuji, Genpachi]; public Man Other(Man m) => m == Tokuji ? Genpachi : Tokuji;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); if (w.Dog is { } dog) dog.Lent = null; }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); if (w.Fact("roads.first") == "") { Games.Remove(w); w.Dog.Lent = null; w.Dog.Leave(); } }

    /// <summary>Under the old maple the roads go apart.</summary>
    internal static Vector3 Middle => Isle.Beds.ElementAt(4)[0];
    private const float Begins = 4.5f, Halt = 34, Turns = 46, Last = 74, Lost = 120;

    /// <summary>By day both sit in the teahouse, as long as neither has gone home.</summary>
    private static bool Sits(ProjectGame w) => w.Chapter == Chapter.Free && w.Hour is > 6.6f and < 19.5f && w.Fact("hunt.roads") == "" && (Bride.Waits(w) || w.Fact("hunt.wake") == "none") && Wake.Leaving(w).Count == 0;

    /// <summary>Whether one of the two is on his road now, or stands at its end where somebody can still see him.</summary>
    internal static bool Walks(ProjectGame w, string id) => Games.TryGetValue(w, out var n) && n.Men.First(m => m.Id == id) is { Gone: false } m && (m.Goes || m.S > 1);
    /// <summary>Tokuji is not at Isaku's fire while he is in Momiji, and never again when he walked alone.</summary>
    internal static bool Abroad(ProjectGame w) => w.Fact("roads.first") == "" || w.Fact("roads.lost") == "tokuji" || w.Fact("roads.first") == "tokuji" && Games.TryGetValue(w, out var n) && n.Tokuji is { Goes: true, Gone: false } or { S: > 1, Gone: false } || Evening.Undresses(w);

    // ---------------------------------------------------------------- the morning

    private static IEnumerable<Func<bool>> Street(ProjectGame w)
    {
        var n = Of(w); var (t, g) = (n.Tokuji, n.Genpachi); int wait = 0; w.Facts.Remove("dog.with");
        foreach (var m in n.Men) { m.S = Begins; m.Body.Feet = m.Body.Before = m.Along(Begins); m.Body.Sits = false; m.Body.Does = Folk.Work.None; m.Body.Ahead = Unit(Flat(Middle - m.Body.Feet)); m.Body.Look = n.Other(m).Along(Begins); }
        yield return () => Far(w.Hunter.Feet, Middle) < 13; w.Dog.Visit(Mix(Middle, w.Hunter.Feet, .35f), t.Body.Feet);
        t.Body.Look = w.Hunter.Feet; w.Speak("“Three dead at home,” says Tokuji. “I go back tonight.”", 280);
        yield return () => { t.Body.Look = w.Hunter.Feet; return ++wait > 300; }; w.Dog.Visit(Mix(Middle, w.Hunter.Feet, .35f), g.Body.Feet);
        wait = 0; w.Speak("“It stops raining tomorrow,” says Genpachi, much too loudly. “Come, or do not.”", 300);
        yield return () => { g.Body.Look = w.Hunter.Feet; return ++wait > 280; }; w.Dog.Leave(); t.Goes = g.Goes = true;
        yield return () => n.With != "" || n.Men.All(m => m.Gone);
        if (n.With == "")
        {
            // Nobody came. They go tomorrow, and nothing is lost by it.
            Games.Remove(w); w.Dog.Lent = null; w.Finish(Verdict.None); w.Facts.Remove("hunt.roads"); w.Facts.Remove("roads.sat"); yield break;
        }
        var with = n.Men.First(m => m.Id == n.With); var other = n.Other(with);
        // The one who said little says something on the way, and the one who hears nothing hears something.
        yield return () => with.S > Turns; wait = 0;
        if (with == t) { w.Speak("“You walk like somebody who gets paid,” says Tokuji, and laughs until he has to stand still.", 330); yield return () => ++wait > 130; yield return Stands(t, () => w.Hunter.Feet, 150); }
        else
        {
            // A bowl breaks far behind both of you. He turns round, and then he sees that you have seen it.
            var town = Wake.On(8, 2); w.Cue("bowl-far", with.Body.Feet + Scale(Unit(Flat(town - with.Body.Feet)), 14) + new Vector3(0, 1, 0), 1); yield return () => ++wait > 22; with.Goes = false; with.Body.Goal = null; with.Body.Look = town;
            yield return () => ++wait > 120; yield return () => { with.Body.Look = w.Hunter.Feet; return ++wait > 330; }; with.Goes = true;
        }
        yield return () => with.S > Last;
        w.Facts["roads.first"] = with.Id; if (w.Dog.Lent != null && w.Fact("dog.with") == other.Id) { } else w.Facts["roads.lost"] = other.Id;
    }

    // ---------------------------------------------------------------- the road over the pass

    /// <summary>Metres along the road to the pass: the smithy, the first snow, the gate, the crest by the wolf shrine, and the first houses.</summary>
    private const float Smithy = 272, Snows = 452, Gate = 640, Crest = 905; private static readonly Lazy<float> Ends = new(() => new Man("tokuji", 4, 1, 0, 0).Long - 4); private static float End => Ends.Value;
    /// <summary>The same on the way to the coast: his bad joke, the first drops, the place where the dog whines, the marsh, and the shed with room for six boats.</summary>
    private const float Loud = 118, Gates = 204, Drops = 352, Whines = 596, Still = 772; private static readonly Lazy<float> Shore = new(() => new Man("genpachi", 3, 2, 0, 0).Long - 1);
    private static float Arrives(Man m) => m.Id == "tokuji" ? End : Shore.Value; private static float Dusk(Man m) => m.Id == "tokuji" ? 17.2f : 19.4f;

    /// <summary>He walks, from here or from where the hunter stands. Whoever loads a game finds him two steps ahead.</summary>
    private static Man Sets(ProjectGame w, float from, float to, bool coast = false)
    {
        var n = Of(w); var m = coast ? n.Genpachi : n.Tokuji; n.With = m.Id; n.Other(m).Gone |= n.Other(m).S == 0;
        if (m.S < from - 20 || Far(m.Body.Feet, w.Hunter.Feet) > 200) { m.S = Math.Clamp(m.Of(w.Hunter.Feet) + 3, from, to); m.Body.Feet = m.Body.Before = m.Along(m.S); m.Body.Ahead = Unit(Flat(m.Along(m.S + 2) - m.Body.Feet)); }
        m.Goes = true; m.Gone = false; m.Pace = 2.9f; m.Body.Sits = false; m.Body.Does = Folk.Work.None; m.Bends = 0; if (coast && m.S > Drops + 40) n.Fall = 1; return m;
    }
    /// <summary>He stands still and looks at something, for so many ticks.</summary>
    private static Func<bool> Stands(Man m, Func<Vector3> at, int ticks) { m.Goes = false; int t = 0; return () => { m.Body.Goal = null; m.Body.Look = at(); if (++t < ticks) return false; m.Goes = true; return true; }; }

    private static IEnumerable<Func<bool>> Hill(ProjectGame w)
    {
        if (w.Fact("roads.first") != "tokuji") yield break; var m = Sets(w, Last, Snows - 60);
        yield return () => m.S > 150; if (m.S < 200) w.Speak("“My wife says that I laugh in my sleep,” says Tokuji. “She sleeps at her sister’s now.”", 330);
        // At the cold smithy he knocks, as one knocks at a friend's, and listens. Then he goes on.
        yield return () => m.S > Smithy; if (m.S < Smithy + 20) { var door = Isle.Of("smithy").At; yield return Stands(m, () => m.Body.Feet + Scale(Right(m.Body.Ahead), 4), 50); w.Cue("wood", m.Body.Feet + Scale(m.Body.Ahead, .6f) + new Vector3(0, 1.2f, 0), .9f); yield return Stands(m, () => m.Body.Feet + Scale(m.Body.Ahead, 4), 170); }
        yield return () => m.S > 385; w.Speak("“Now the hill,” says Tokuji, and laughs at it.", 240);
        yield return () => m.S > Snows;
    }

    private static IEnumerable<Func<bool>> First(ProjectGame w)
    {
        if (w.Fact("roads.first") != "tokuji") yield break;
        var m = Sets(w, Snows, Gate); if (w.VoiceTicks > 0) w.VoiceTicks = 0;
        // The first snow. He stops laughing, and nobody says so.
        yield return Stands(m, () => m.Body.Feet + Scale(m.Body.Ahead, 6) + new Vector3(0, 7, 0), 130); yield return Stands(m, () => w.Hunter.Feet, 80); m.Pace = 2.6f;
        yield return () => m.S > Gate; yield return Stands(m, () => m.Along(m.S - 30), 190); m.Pace = 2.6f;
        yield return () => m.S > Counts - 40;
    }

    /// <summary>Where the newest of the men in the snow stands, and how far along the road that is.</summary>
    private static Vector3 Newest => Pass.Forty.New.Feet; private static readonly Lazy<float> Counted = new(() => new Man("tokuji", 4, 1, 0, 0).Of(Newest)); private static float Counts => Counted.Value;
    internal static (Vector3 At, Vector3 To) At(float s) { var m = new Man("tokuji", 4, 1, 0, 0); return (m.Along(s), m.Along(s + 5)); }
    /// <summary>For the studio: where on the road a step begins.</summary>
    internal static (Vector3 At, Vector3 To) From(string step)
    {
        bool coast = step is "rain" or "marsh" or "shed"; var m = coast ? new Man("genpachi", 3, 2, 0, 0) : new Man("tokuji", 4, 1, 0, 0); float at = step switch { "snow" => Snows - 4, "forty" => Counts - 44, "down" => Crest - 40, "end" => End - 40, "rain" => Drops - 30, "marsh" => Still - 4, "shed" => Shore.Value - 60, _ => Last }; return (m.Along(at), m.Along(at + 5));
    }

    private static IEnumerable<Func<bool>> Forty(ProjectGame w)
    {
        if (w.Fact("roads.first") != "tokuji") yield break;
        var n = Of(w); var m = Sets(w, Counts - 40, Counts - 3); m.Pace = 1.5f; w.Facts.Remove("roads.count"); n.Ask = false; w.Dog.Visit(m.Along(Counts - 6), Newest);
        yield return () => m.S > Counts - 11; w.Speak("“Thirty-eight. Thirty-nine. Forty,” says Tokuji, and does not stop counting.", 270);
        yield return () => m.S > Counts - 2.5f; m.Goes = false; int t = 0;
        // He stands there until somebody has looked, but not for ever.
        yield return () => { m.Body.Goal = null; m.Body.Look = Newest; return ++t > 240 && (w.Fact("forty.off") != "" || t > 1500 || Far(w.Hunter.Feet, Newest) > 14 && t > 600); };
        if (w.Fact("forty.off") != "") { int s = 0; yield return () => ++s > 170; }
        w.Speak("“How many did you count?” says Tokuji, and does not look at you.", 300); n.Ask = true; t = 0;
        yield return () => w.Fact("roads.count") != "" || Far(w.Hunter.Feet, m.Body.Feet) > 16 || ++t > 1500;
        n.Ask = false; string said = w.Fact("roads.count"); if (said == "") w.Facts["roads.count"] = said = "silent"; m.Body.Look = w.Hunter.Feet; t = 0;
        w.Speak(said switch { "forty" => "“Good,” says Tokuji. “Good.”", "more" => "“It was forty in the spring,” says Tokuji.", _ => "He nods, as if you had said it." }, 240); if (said == "silent") m.Bends = .25f;
        yield return () => { m.Body.Look = w.Hunter.Feet; return ++t > 200; }; m.Bends = 0; w.Dog.Leave(); m.Goes = true;
    }

    private static IEnumerable<Func<bool>> Down(ProjectGame w)
    {
        if (w.Fact("roads.first") != "tokuji") yield break;
        w.Dog.Leave(); var m = Sets(w, Counts, End - 12); m.Pace = w.Fact("roads.count") == "forty" ? 3.1f : 2.7f;
        // From the crest one sees as far as the other road. He looks for a long time, and waits until somebody else has looked.
        yield return () => m.S > Crest; if (m.S < Crest + 25) { yield return Stands(m, () => Sign + new Vector3(0, 30, 0), 330); m.Pace = 2.9f; }
        yield return () => m.S > End; m.Goes = false; m.Body.Goal = null; int t = 0; yield return () => { m.Body.Look = w.Hunter.Feet; return Far(w.Hunter.Feet, m.Body.Feet) < 6 && ++t > 40; };
        w.Speak(w.Fact("roads.count") switch
        {
            "forty" => "“Nobody here asks how many,” says Tokuji. “That is why I asked you.”",
            "more" => "“Say it in the bath,” says Tokuji. “They do not believe me.”",
            _ => "He bows to you, lower than one bows to a hunter."
        }, 330); if (w.Fact("roads.count") == "silent") m.Bends = .7f;
        t = 0; yield return () => { m.Body.Look = w.Hunter.Feet; return ++t > 260; }; m.Bends = 0; w.Facts["roads.end"] = "yunomori"; w.Finish(Verdict.None); m.Goes = true;
    }

    // ---------------------------------------------------------------- the road to the coast

    private static IEnumerable<Func<bool>> Rain(ProjectGame w)
    {
        if (w.Fact("roads.first") != "genpachi") yield break; var m = Sets(w, Last, Still - 80, true);
        yield return () => m.S > Loud; if (m.S < Loud + 40) w.Speak("“My wife talks all day,” says Genpachi, much too loudly. “I hear nothing!”", 300);
        // The gates of the foxes. He bows, and shouts at them as he shouts at everybody.
        yield return () => m.S > Gates; if (m.S < Gates + 40) { yield return Stands(m, () => Shrine, 60); m.Bends = .45f; yield return Stands(m, () => Shrine, 110); m.Bends = 0; w.Speak("“They do not hear me either!” says Genpachi.", 220); }
        // He holds out his hand for the first drops, and is glad about them. Why, one learns at the marsh.
        yield return () => m.S > Drops; if (m.S < Drops + 40) { yield return Stands(m, () => m.Body.Feet + Scale(m.Body.Ahead, 5) + new Vector3(0, 8, 0), 150); w.Speak("“There it is,” says Genpachi, and is glad.", 220); }
        // A dog whines behind a deaf man, and he turns his head. Then he looks at the sky for a long time.
        yield return () => m.S > Whines; if (m.S < Whines + 40)
        {
            var from = w.Dog.Mood == Dogs.Away ? m.Along(m.S - 9) + new Vector3(3, .5f, 2) : w.Dog.Feet; int t = 0; w.Cue(w.Dog.Mood == Dogs.Away ? "branch" : "whine", from, .9f); yield return () => ++t > 14;
            yield return Stands(m, () => from, 80); yield return Stands(m, () => w.Hunter.Feet, 70); yield return Stands(m, () => m.Body.Feet + Scale(m.Body.Ahead, 5) + new Vector3(0, 9, 0), 120);
        }
        yield return () => m.S > Still;
    }

    /// <summary>Whoever walks behind a deaf man can find out whether he is one. Nothing comes back at once: the first time his step breaks, the second time he asks what nobody has said.</summary>
    private static void Softly(ProjectGame w, Now n)
    {
        w.Speak("“Genpachi.”", 70); n.Said = n.Ticks; w.Facts["roads.softly"] = w.Fact("roads.softly") == "" ? "1" : "2";
    }
    private static bool Soft(ProjectGame w, Now n) => w.Running is Parting && w.Fact("hunt.roads") == "rain" && n.Genpachi.S is > Drops + 40 and < Still - 30 && n.Genpachi.Goes && n.Ticks > n.Said + 1500 && w.Fact("roads.softly") != "2";
    private static readonly Vector3 Shrine = Isle.Of("foxgate").At;

    /// <summary>How much of the rain has stopped, from 0 to 1. It is quiet for as long as the two of them stand there, and a little longer.</summary>
    internal static float Hushed(ProjectGame w) => Games.TryGetValue(w, out var n) ? Easing.Smooth(n.Hush) : 0;
    /// <summary>With him it begins to rain where he holds out his hand, whatever the day had in mind.</summary>
    internal static float Falls(ProjectGame w) => Games.TryGetValue(w, out var n) ? Easing.Smooth(n.Fall) : 0;
    /// <summary>From where it knocks: out on the water, and nearer each time.</summary>
    private static Vector3 Out(ProjectGame w, float far) => w.Hunter.Feet + Scale(Unit(Flat(Coast.Amagaura.On(0, 0, 60) - w.Hunter.Feet)), far) + new Vector3(0, .5f, 0);

    private static IEnumerable<Func<bool>> Marsh(ProjectGame w)
    {
        if (w.Fact("roads.first") != "genpachi") yield break; var n = Of(w); var m = Sets(w, Still, Still + 4, true); w.Facts.Remove("roads.hears"); n.Ask = false; n.Hush = 0; m.Goes = false; m.Body.Goal = null; int t = 0;
        // The rain stops, and a deaf man stands still because it has become quiet.
        n.Quiet = true; yield return () => { m.Body.Goal = null; m.Body.Look = m.Body.Feet + Scale(m.Body.Ahead, 6); return ++t > 420; };
        for (int k = 0; k < 3; k++) { t = 0; w.Cue("hull-knock", Out(w, 55), 1); if (k == 0) m.Body.Look = Out(w, 55); yield return () => ++t > 41; }
        t = 0; yield return () => { m.Body.Look = Out(w, 55); return ++t > 100; }; t = 0; yield return () => { m.Body.Look = w.Hunter.Feet; return ++t > 90; };
        n.Ask = true; t = 0; yield return () => { m.Body.Look = w.Hunter.Feet; return w.Fact("roads.hears") != "" || Far(w.Hunter.Feet, m.Body.Feet) > 16 || ++t > 1200; };
        n.Ask = false; string how = w.Fact("roads.hears"); if (how == "") w.Facts["roads.hears"] = how = "kept"; t = 0;
        if (how == "called")
        {
            // Out there it stops. Then it knocks once more, and it is no longer out there.
            w.Speak("“Hello?”", 120); yield return () => { m.Body.Look = Out(w, 40); return ++t > 260; }; w.Cue("hull-knock", Out(w, 9), 1.5f); w.Cue("whine", w.Dog.Mood == Dogs.Away ? Out(w, 9) : w.Dog.Feet, w.Dog.Mood == Dogs.Away ? 0 : .9f); t = 0; yield return () => { m.Body.Look = Out(w, 9); return ++t > 80; };
        }
        else { if (how == "said") w.Speak("“What?” says Genpachi, and this time he whispers it.", 240); else m.Bends = .22f; yield return () => { m.Body.Look = w.Hunter.Feet; return ++t > 170; }; m.Bends = 0; }
        m.Goes = true; m.Pace = how == "called" ? 3.6f : 2.9f; yield return () => m.S > Still + 24;
    }

    private static IEnumerable<Func<bool>> Home(ProjectGame w)
    {
        if (w.Fact("roads.first") != "genpachi") yield break; var m = Sets(w, Still + 20, Shore.Value - 14, true); Of(w).Quiet = false; string how = w.Fact("roads.hears"); if (how == "called") m.Pace = 3.6f;
        yield return () => m.S >= Shore.Value - 1; m.Goes = false; m.Body.Goal = null; int t = 0; yield return () => { m.Body.Look = Coast.Amagaura.In(Coast.Shed.Middle(Coast.Shed.Kept), 0, -3); return Far(w.Hunter.Feet, m.Body.Feet) < 7 && ++t > 90; };
        w.Speak(how switch
        {
            "called" => "“Now it knows your voice,” says Genpachi, not loudly at all.",
            "said" => "“What?” says Genpachi, and looks at the empty place.",
            _ when w.Fact("roads.softly") != "" => "“You did ask,” says Genpachi, quite softly. “On the road. I heard you.”",
            _ => "“Nine years,” says Genpachi, quite softly. “You are the first who does not ask.”"
        }, 340);
        t = 0; yield return () => { m.Body.Look = w.Hunter.Feet; return ++t > 280; }; w.Facts["roads.end"] = "amagaura"; w.Finish(Verdict.None);
    }

    /// <summary>One of the lights of the mountain has left its line, and stands over the road of the man who walked alone, just so high that one sees it over the woods from the pass. If the dog is with him it keeps away from the road.</summary>
    internal static Vector3 Sign { get { var road = Isle.Beds.ElementAt(3); float s = 0; int i = 1; while (i < road.Count - 1 && (s += Far(road[i - 1], road[i])) < 118) i++; return Ground.On(road[i]) + new Vector3(0, 172, 0); } }
    internal static bool Strays(ProjectGame w) => w.Fact("roads.first") == "tokuji" && w.Fact("roads.night") == "";

    public override bool Asks(ProjectGame w) => Of(w).Ask;
    private static readonly (PlayerButtons Press, string Key, string Says, string Does)[] Answers = [(Interact, "[look]", "“Forty.”", "forty"), (Reload | Inventory, "[scroll]", "“Forty-one.”", "more"), (Use, "[charm]", "Say nothing.", "silent")];
    private static readonly (PlayerButtons Press, string Key, string Says, string Does)[] Heard = [(Interact, "[look]", "“You hear it too.”", "said"), (Reload | Inventory, "[scroll]", "Call out to it.", "called"), (Use, "[charm]", "Say nothing.", "kept")];
    private static (PlayerButtons Press, string Key, string Says, string Does)[] Sayings(ProjectGame w) => w.Fact("hunt.roads") == "marsh" ? Heard : Answers;
    public override (string Do, string Then)[]? Choices(ProjectGame w) => [.. Sayings(w).Select(s => ($"{s.Key} {s.Says}", ""))];
    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        if (!Of(w).Ask) return false; foreach (var (press, _, _, does) in Sayings(w)) if ((input.Pressed & press) != 0) { w.Facts[w.Fact("hunt.roads") == "marsh" ? "roads.hears" : "roads.count"] = does; return true; }
        return true;
    }

    /// <summary>The dog comes back from the other road by itself when a day has gone by. One hears its bell first, and then it comes round the bend.</summary>
    private static void Returns(ProjectGame w)
    {
        if (w.Fact("dog.with") == "" || w.Fact("roads.first") == "" || w.Running != null || w.Chapter != Chapter.Free || w.Rival != null) return; var n = Of(w); int gone = int.TryParse(w.Fact("dog.gone"), out int was) ? was : 0;
        // Sleep counts too, so it asks the clock and not the ticks.
        if (gone <= Away) { float went = n.Clock < 0 ? 0 : (w.Hour - n.Clock + 24) % 24; if (n.Clock < 0) n.Clock = w.Hour; else if (went > .25f) { n.Clock = w.Hour; w.Facts["dog.gone"] = (gone = Math.Min(Away, gone + (int)(went * 4 + .5f))).ToString(); } }
        if (gone < Away || w.Hour is < 5.5f or > 19) return;
        var h = w.Hunter; var from = Isle.Beds.SelectMany(b => b).Where(p => Far(p, h.Feet) is > 26 and < 48).OrderBy(p => Dot(Unit(Flat(p - h.Feet)), h.Ahead)).Cast<Vector3?>().FirstOrDefault() ?? h.Feet - Scale(h.Ahead, 34); if (gone == Away) { w.Facts["dog.gone"] = (Away + 1).ToString(); w.Facts["dog.rang"] = w.Tick.ToString(); w.Cue("bell", from + new Vector3(0, .6f, 0), .30f); return; }
        if (long.TryParse(w.Fact("dog.rang"), out long rang) && w.Tick >= rang && w.Tick - rang < 100) return; foreach (string f in (string[])["dog.with", "dog.gone", "dog.rang"]) w.Facts.Remove(f);
        w.Dog.Lent = null; w.Dog.Place(Ground.On(from), Dogs.Heel); w.Cue("bell", from + new Vector3(0, .6f, 0), .45f);
    }
    /// <summary>In quarters of an hour: from the evening until the next noon.</summary>
    private const int Away = 72;

    /// <summary>One tick for both, also when nothing runs: they sit in the shop by day, and on the road they go on when the story has ended.</summary>
    internal static void Walk(ProjectGame w)
    {
        Returns(w); if (w.Chapter != Chapter.Free) return; var n = Of(w); n.Ticks++; var h = w.Hunter; n.Hush = Math.Clamp(n.Hush + (n.Quiet && w.Running is Parting ? 1 / 110f : -1 / 300f), 0, 1); if (n.Ticks == n.Said + 330 && w.Fact("roads.softly") == "2") w.Speak("“What?” shouts Genpachi. Nobody has said anything.", 240); n.Fall = Math.Clamp(n.Fall + (w.Running is Parting && w.Fact("roads.first") == "genpachi" && n.Genpachi.S > Drops - 6 ? 1 : -1) / 900f, 0, 1);
        if (w.Fact("roads.sat") == "" && w.Hour > 18.6f && w.Fact("hunt.home") == "none") w.Facts["roads.sat"] = "1";
        bool sits = w.Running is not Parting && Sits(w);
        if (sits) foreach (var m in n.Men) { var b = m.Body; b.Sits = true; b.Feet = b.Before = m.Seat; b.Ahead = Wake.Across; b.Look = m == n.Tokuji ? Far(h.Feet, b.Feet) < 7 ? h.Feet : Wake.On(3, 0) : n.Ticks % 900 > 760 ? b.Feet + Scale(b.Ahead, 9) + new Vector3(0, 9, 0) : default; b.Does = m == n.Genpachi ? Folk.Work.Mends : Folk.Work.None; }
        foreach (var m in n.Men) { m.Faced = m.Body.Ahead; m.Body.Bow += Math.Clamp((m.Bends - m.Body.Bow) * .07f, -.02f, .02f); }
        n.Sit = sits; if (sits || !n.Men.Any(m => m.Goes)) { if (w.Running is Parting) foreach (var m in n.Men) m.Body.Tick(); return; }
        foreach (var m in n.Men)
        {
            var b = m.Body; if (m.Gone) continue; float near = Far(b.Feet, h.Feet); bool alone = n.With != "" && n.With != m.Id;
            if (m.Goes)
            {
                // Alone he stops once, looks back, and then he goes on. With somebody he waits for them.
                bool out_ = w.Fact("roads.first") == m.Id, holds = alone ? false : n.With == m.Id ? near > (out_ ? 13 : 9) && m.Of(h.Feet) < m.S : m.S > Halt && near > 9 && ++m.Waited < 900;
                if (holds) { b.Goal = null; b.Look = h.Feet; }
                else { if (Far(b.Feet, m.Along(m.S)) < 1.4f) {
                        // Together one walks at the pace of whoever is in front. The day goes with the road: whoever sets out in the morning arrives when it gets dark.
                        float pace = out_ && w.Running == null ? 1.45f : out_ && near < 30 && m.Of(h.Feet) > m.S + 2.5f ? MathF.Max(m.Pace, 3.5f) : out_ ? m.Pace : 1.45f, step = pace / 60; m.S = MathF.Min(m.S + step, m.Long); b.Hurry = pace / 1.25f * 1.06f;
                        if (out_ && w.Running is Parting && w.Hour < Dusk(m)) w.Hour += step * (Dusk(m) - w.Hour) / MathF.Max(20, Arrives(m) - m.S);
                    }
                    if (m == n.Genpachi && n.Ticks - n.Said is > 24 and < 100) b.Hurry *= .55f;
                    b.Goal = m.Along(m.S + .8f); b.Look = m.Along(m.S + 6);
                    // While he counts he looks at each of them, once on this side and once on that one.
                    if (out_ && w.Running is Parting && w.Fact("hunt.roads") == "forty" && m.S < Counts - 4) { var here = b.Feet + Scale(b.Ahead, 1.6f); int side = n.Ticks / 50 % 2; b.Look = Pass.Forty.Men.Where((_, i) => i % 4 / 2 == side).MinBy(p => Far(p.Feet, here)).Feet is var next && Far(next, here) < 9 ? next : b.Look; }
                }
                // Whoever is left standing goes home alone. Nothing holds a player to the road.
                m.Behind = holds && out_ ? m.Behind + 1 : 0; if (m.Behind > 60 * 25 && w.Running is Parting) { w.Facts["roads.left"] = m.Id; w.Finish(Verdict.None); }
            }
            b.Tick(); m.Went += Far(b.Before, b.Feet); if (m.Went > .66f) { m.Went = 0; m.Left = !m.Left; Hounds.Snowed.Of(w).Foot(w, b.Feet, b.Ahead, m.Left, 1.04f); }
            // Whoever has arrived stays until nobody looks.
            if (alone ? m.S > Lost || near > 95 : w.Running == null && w.Fact("roads.first") != "" && (near > 60 || m.S >= m.Long - .1f && (near > 25 || near > 3 && Dot(h.Ahead, Unit(Flat(b.Feet - h.Feet))) < .1f))) m.Gone = true; if (n.With == "" && (m.S > Lost || near > 95)) m.Gone = true;
            m.Beside = near < 8 && m.Of(h.Feet) > 20 ? m.Beside + 1 : 0; if (n.With == "" && m.Beside > 100) { n.With = m.Id; if (w.Fact("dog.with") == m.Id) { w.Dog.Lent = null; w.Facts.Remove("dog.with"); w.Dog.Go(Dogs.Heel); } }
        }
    }

    // ---------------------------------------------------------------- the hands

    public static IEnumerable<Handle> Hands(ProjectGame w)
    {
        var n = Of(w); var (t, g) = (n.Tokuji, n.Genpachi);
        if (n.Sit)
        {
            yield return new("men.parcel", Parcel(t), "Look closely", x => x.Tell("Ice on the cord. The mat under it is dry.", 240)) { Reach = 3.2f };
            yield return new("men.tokuji", t.Seat + new Vector3(0, .85f, 0), "Talk to the old man who laughs", x => { bool first = x.Facts.TryAdd("met.tokuji", "1"); x.Speak(first ? "“Is it always this hot here?” he asks, and laughs about it for a long time." : "He laughs before you have said anything.", 280); }) { Reach = 3.4f };
            yield return new("men.genpachi", g.Seat + new Vector3(0, .85f, 0), "Talk to the old man with the net", x => { bool first = x.Facts.TryAdd("met.genpachi", "1"); x.Speak(first ? "“What?” says the old man with the net, and looks at the sky." : "“What?” says the old man with the net.", 240); }) { Reach = 3.4f };
        }
        if (Soft(w, n) && Far(g.Body.Feet, w.Hunter.Feet) < 5 && Dot(g.Body.Ahead, Unit(Flat(w.Hunter.Feet - g.Body.Feet))) < 0) yield return new("roads.softly", g.Body.Feet + new Vector3(0, 1.45f, 0), "Say his name, very softly", x => Softly(x, n)) { Reach = 5 };
        if (w.Running is Parting && w.Fact("hunt.roads") == "forty" && w.Fact("forty.off") == "" && !n.Ask) yield return new("forty.hat", Pass.Forty.Hat, "Wipe the snow from his hat", x => { x.Facts["forty.off"] = "1"; x.Cue("cloth", Pass.Forty.Hat, .8f); }) { Reach = 2.4f };
        else if (w.Running is Parting && w.Fact("roads.first") == "" && t.Goes && w.Dog.Lent == null && n.Men.All(m => !m.Gone)) foreach (var m in n.Men) if (m.S < 60) yield return new("roads.dog." + m.Id, m.Body.Feet + new Vector3(0, 1.25f, 0), "Send the dog with him", x => Lend(x, m)) { Reach = w.Offer?.Id == "roads.dog." + m.Id ? 5 : 3 };
    }

    /// <summary>The dog goes with somebody else. A whistle calls it back as long as it hears one.</summary>
    private static void Lend(ProjectGame w, Man m)
    {
        w.Facts["dog.with"] = m.Id; w.Cue("whine", w.Dog.Feet, .7f); w.Dog.Leave(); w.Dog.Lent = () => m.Gone || Far(m.Body.Feet, w.Hunter.Feet) > 80 ? null : (m.Body.Feet, m.Body.Ahead);
    }

    // ---------------------------------------------------------------- the picture

    private static Vector3 Parcel(Man m) => m.Seat + Scale(Right(Wake.Across), -.66f) + Scale(Wake.Across, .16f) + new Vector3(0, .13f, 0);
    internal static readonly House Box = new("roads-parcel", (m, fine, _) =>
    {
        // A box in an indigo cloth, tied twice across and once along, and on the cord it is winter: a skin of ice, thick where water stood, and drops that froze on their way down.
        const float X = .155f, Y = .125f, Z = .115f, Up = Y + .004f; m.Slab(Looks.Indigo, new(0, Up, 0), new(2 * X, 2 * Y, 2 * Z), 0, null, 11); m.Slab(Looks.Indigo, new(0, 2 * Y + .006f, 0), new(.17f, .022f, .13f), .5f, null, 5); m.Slab(Looks.Indigo, new(.01f, 2 * Y + .010f, .01f), new(.12f, .024f, .17f), .9f, null, 5);
        Vector3 On(float t, float x, bool over, float off) { float a = t * MathF.Tau, c = MathF.Cos(a), s = MathF.Sin(a), k = MathF.Pow(MathF.Pow(MathF.Abs(c), 9) + MathF.Pow(MathF.Abs(s), 9), -1 / 9f); return over ? new(x + .004f * MathF.Sin(a * 2 + x * 40), Up + s * k * (Y + off), c * k * (Z + off)) : new(c * k * (X + off), Up + s * k * (Y + off), x + .003f * MathF.Sin(a * 3)); }
        uint seed = 0; foreach (var (x, over) in ((float, bool)[])[(-.082f, true), (.074f, true), (.006f, false)])
        {
            m.Tube(Looks.Rope, [.. Enumerable.Range(0, 33).Select(i => On(i / 32f, x, over, .005f))], _ => .0068f, null, 6); seed += 100;
            for (int i = 0; i < 5; i++)
            {
                float from = (i + .55f * Maker.Dice(i, seed)) / 5, wide = .030f + .055f * Maker.Dice(i, seed + 1), thick = .0092f + .0044f * Maker.Dice(i, seed + 2);
                fine.Tube(Pass.Snow.Ice, [.. Enumerable.Range(0, 6).Select(k => On(from + wide * k / 5, x, over, .0055f))], t => thick * (.25f + .75f * MathF.Pow(MathF.Sin(MathF.PI * Math.Clamp(t, .02f, .98f)), .6f)) * (1 + .13f * MathF.Sin(t * 27 + i)), new(.10f + .40f * Maker.Dice(i, seed + 3), 1, 1), 6);
            }
        }
        // They hang where the cord turns over the upper edge and runs along the side, never in a row.
        for (int i = 0; i < 11; i++)
        {
            bool front = i < 7; float x = front ? (i % 2 == 0 ? -.082f : .074f) + .016f * (Maker.Dice(i, 5) - .5f) : (Maker.Dice(i, 6) - .5f) * .012f, down = .012f + .036f * Maker.Dice(i, 7) * Maker.Dice(i, 8), y = Up + Y * (.80f - .5f * Maker.Dice(i, 9)); var at = front ? new Vector3(x, y, Z + .009f) : new Vector3((i % 2 == 0 ? 1 : -1) * (X + .009f), y, x);
            fine.Turned(Pass.Snow.Ice, at, [new(0, -down), new(.0011f, -down * .8f), new(.0026f, -down * .35f), new(.0046f, 0), new(.0030f, .006f), new(0, .009f)], new(.25f + .3f * Maker.Dice(i, 10), 1, 1), 7);
        }
    }, .4f);
    internal static House[] Shown => [Box, Bundle];
    private static readonly House Bundle = new("roads-net-carried", (m, _, _) =>
    {
        // Folded in loops and hung over both hands: soaked in persimmon juice, which makes a net brown and lets it last.
        for (int i = 0; i < 22; i++)
        {
            float a = i * 2.39996f, r = .062f * MathF.Sqrt((i + .5f) / 22), long_ = .19f + .05f * Maker.Dice(i, 91), drop = .10f + .07f * Maker.Dice(i, 92); var line = new Vector3[9];
            for (int k = 0; k < 9; k++) { float t = k / 4f - 1, far = MathF.Abs(t); line[k] = new(t * long_ * (1 - .25f * far * far), r * MathF.Sin(a + t * 1.7f) * (1 - .25f * far) - drop * far * far * far + .02f, r * MathF.Cos(a + t * 1.7f) * (1.1f + .2f * far) + .004f * MathF.Sin(t * 19 + i)); }
            m.Tube(Looks.Hemp, line, _ => .0068f, new(.15f + .06f * Maker.Dice(i, 93), .115f, .085f), 5);
        }
        for (int i = 0; i < 7; i++) m.Turned(Looks.Jar, new((i % 2 == 0 ? 1 : -1) * (.13f + .03f * Maker.Dice(i, 94)), -.10f - .03f * Maker.Dice(i, 95), .055f * (Maker.Dice(i, 96) * 2 - 1)), [new(0, -.013f), new(.012f, -.007f), new(.013f, .006f), new(0, .013f)], null, 8);
        m.Lash(Looks.Rope, new(.01f, .02f, 0), Vector3.UnitX, .066f, .005f, 4);
    }, .5f);

    public static void Picture(ProjectGame w, Canvas canvas)
    {
        var n = Of(w); if (!n.Sit && w.Running is not Parting && w.Fact("roads.first") == "") return;
        foreach (var m in n.Men)
        {
            if (m.Gone || !n.Sit && !m.Goes && w.Running is not Parting || !canvas.Sees(m.Body.Feet, 2, 120)) continue; WakePicture.Body(canvas, m.Body, w); var faces = m.Faced == default ? m.Body.Ahead : Unit(Mix(m.Faced, m.Body.Ahead, canvas.Blend)); float turn = MathF.Atan2(faces.X, faces.Z); bool parcel = m == n.Tokuji;
            if (n.Sit) { if (parcel) Box.Draw(canvas, Matrix4x4.CreateRotationY(turn + .25f) * Matrix4x4.CreateTranslation(Parcel(m) - new Vector3(0, .13f, 0))); }
            else { var held = Folk.People.Held(m.Id); (parcel ? Box : Bundle).Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(held.Translation - new Vector3(0, parcel ? .10f : 0, 0) + Scale(faces, .06f)), moves: true); }
        }
    }

    // ---------------------------------------------------------------- the pilot

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = Environment.GetEnvironmentVariable("NIGHT_PICK") is { Length: 1 } own ? own[0] - (char)48 : (int)(random.Value() * 4.999f);
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Go(Vector3 to, float until) { if (Far(to, h.Feet) < until) { n.Stuck = 0; return Look(to + new Vector3(0, 1.2f, 0), default); } n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); return Look(to with { Y = h.Eyes.Y - .2f }, new(MoveX: side, MoveY: 1)); }
        // Zero and one go with a man, two and three send the dog with the other one first, and four stays where it is.
        if (n.Ask) return w.Tick % 40 == 0 ? new(Held: Answers[n.Pick % 3].Press & (Interact | Reload | Use), Pressed: Answers[n.Pick % 3].Press & (Interact | Reload | Use)) : default;
        if (w.Fact("hunt.roads") == "forty" && !n.Tokuji.Goes && n.Pick != 0 && w.Fact("forty.off") == "") return Far(Flat(Pass.Forty.Hat), Flat(h.Eyes)) > 1.9f ? Go(Ground.On(Newest), 1.6f) : Look(Pass.Forty.Hat, w.Offer?.Id == "forty.hat" && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (!n.Tokuji.Goes && n.With == "") return Go(Middle, 5); if (n.Pick == 4 && n.With == "") return default; var with = n.Men.FirstOrDefault(m => m.Id == n.With) ?? n.Men[n.Pick % 2]; var other = n.Other(with);
        if (n.Pick > 1 && n.With == "" && w.Fact("dog.with") == "" && !other.Gone && other.S < 58) return Far(other.Body.Feet, h.Feet) > 2 ? Go(other.Body.Feet, 1.6f) : Look(other.Body.Feet + new Vector3(0, 1.25f, 0), w.Offer?.Id == "roads.dog." + other.Id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (n.Pick == 2 && w.Offer?.Id == "roads.softly" && w.Tick % 24 == 0) return new(Held: Interact, Pressed: Interact);
        return Go(with.Body.Feet, 3);
    }
}
