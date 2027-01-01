using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using static System.MathF;
using static Mantis.Game.PlayerButtons;

namespace MantisProject.Homes;

/// <summary>
/// The monastery of the long wind. Nine monks whisper here, because every loud word is an answer, and somebody on the roof likes answers. The wind goes where most of the fans at the gate point,
/// and without a hand on them that is the roof. By day they sweep, in the evening they eat on the veranda of the kitchen, and at night they sit before the hall, and a voice from the ridge asks.
/// X and Z are metres from the middle of the yard: the gate is at +Z, the hall at -Z with its back to the mountain.
/// Facts: wind.loud counts the loud words of a day, wind.fans is where most fans point (s is the roof, then w, n, e), wind.ate is the evening meal, wind.lesson is "answered", "unknown" or "silent".
/// </summary>
internal static class LongWind
{
    /// <summary>The road from the town comes in a little beside the place on the map, and the gate stands on the road.</summary>
    private static readonly Vector3 Middle = Isle.Of("monastery").At + new Vector3(-1.53f, 0, -1.53f);
    public static readonly Homestead Home = new() { House = null!, At = Middle, Turn = PI * .75f };
    /// <summary>The kitchen stands on the left of whoever comes in, and looks at the yard.</summary>
    public static readonly Homestead Kitchen = new() { House = null!, At = new(Middle.X + (-15.2f * -.70711f + 5.5f * .70711f), 0, Middle.Z + (-15.2f * -.70711f + 5.5f * -.70711f)), Turn = PI * 1.25f };
    private static float Dice(int k) => Maker.Dice(k, 2810);
    private static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0;
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // ---------------------------------------------------------------- what is only for now

    private sealed class Now { public bool Sits, Asks; public int T, Turn, Heard, Since = -1; public string Said = ""; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = new(); private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);

    // ---------------------------------------------------------------- the wind

    /// <summary>Where the wind goes in the yard, in the frame of the yard: 0 is the roof, and then a quarter further each time.</summary>
    private static readonly Vector3[] Quarters = [new(0, 0, -1), new(1, 0, 0), new(0, 0, 1), new(-1, 0, 0)]; private static readonly string[] Names = ["s", "w", "n", "e"];
    private static int Fan(ProjectGame w, int i) => Number(w, "wind.fan." + i) & 3;
    /// <summary>While somebody fights here, only the three tall ones count. Whoever runs that fight sets wind.fight and takes it away again.</summary>
    private static int Most(ProjectGame w) { Span<int> many = stackalloc int[4]; if (w.Fact("wind.fight") == "") for (int i = 0; i < 9; i++) many[Fan(w, i)]++; for (int i = 0; i < 3; i++) many[Tall(w, i)]++; int best = 0; for (int q = 1; q < 4; q++) if (many[q] > many[best]) best = q; return best; }
    /// <summary>Which quarter one of the three tall fans in the yard points to, and how to turn it: by hand, or by the beat of a wing.</summary>
    public static int Tall(ProjectGame w, int i) => Number(w, "wind.tall." + i) & 3;
    public static void Turn(ProjectGame w, int i, int quarter) { quarter &= 3; if (quarter == 0) w.Facts.Remove("wind.tall." + i); else w.Facts["wind.tall." + i] = quarter.ToString(); w.Facts["wind.fans"] = Names[Most(w)]; w.Cue("tall-fan", TallAt(i), 1); }
    public static Vector3 TallAt(int i) { var p = LongYard.Tall[i]; return Home.On(p.X, LongYard.TallY, p.Z); }
    /// <summary>The height of the roof under a place in the world, for feet that slide. Null beside the hall.</summary>
    public static float? Roof(float x, float z) { var o = new Vector3(x - Home.At.X, 0, z - Home.At.Z); var (s, c) = MathF.SinCos(Home.Turn); return LongHall.Over(o.X * c - o.Z * s, o.X * s + o.Z * c) is { } up ? Home.On(0, up, 0).Y : null; }
    /// <summary>The way back up: where the ladder stands behind the hall, where it ends at the eaves, and where one steps onto the ridge.</summary>
    public static (Vector3 Foot, Vector3 Eaves, Vector3 Top) Ladder { get { var p = LongHall.Up; return (Home.On(p.X, 0, p.Z - .3f), Home.On(p.X, LongHall.Over(p.X, LongHall.M - 7.3f) ?? 5, LongHall.M - 7.3f), Home.On(p.X, LongHall.Ridge, LongHall.M)); } }
    private static Vector3 Way(Vector3 local) => Home.On(local.X, 0, local.Z) - Home.On(0, 0, 0);
    /// <summary>Where the wind goes, in the world. For whoever flies here.</summary>
    /// <summary>Where the wind goes when most of the fans stand in a quarter.</summary>
    public static Vector3 Toward(int quarter) => Way(Quarters[quarter & 3]);
    public static Vector3 Blows(ProjectGame w) => Way(Quarters[Most(w)]);
    /// <summary>The ridge of the hall, from its left end to its right one, for whoever sits or fights there.</summary>
    public static (Vector3 From, Vector3 To) Ridge => (Home.On(-LongHall.Along, LongHall.Ridge, LongHall.M), Home.On(LongHall.Along, LongHall.Ridge, LongHall.M));
    /// <summary>The places of the ten mats in the world. The last one is free.</summary>
    public static Vector3 Mat(int i) => Home.On(LongYard.Mats[i].X, .05f, LongYard.Mats[i].Z);
    /// <summary>How strong it is: 1 on any day, nothing while a question hangs over the yard.</summary>
    private static float Strength(ProjectGame w) { var n = Of(w); return n.Since >= 0 ? n.Said == "answered" ? 3.2f : n.Said == "unknown" && n.Since < 480 ? 0 : 1 : n.Sits ? 0 : w.Fact("wind.lesson") == "answered" && Lesson(w) ? 2 : 1; }

    // ---------------------------------------------------------------- the nine

    private enum Hours { Away, Day, Meal, Lesson }
    internal const float Dawn = 5.6f, Meal = 17.6f, Night = 19.4f, Late = 23.6f;
    private static Hours Of(float hour) => hour < Dawn || hour > Late ? Hours.Away : hour < Meal ? Hours.Day : hour < Night ? Hours.Meal : Hours.Lesson;
    private static bool Lesson(ProjectGame w) => Of(w.Hour) == Hours.Lesson;
    private static readonly string[] Bodies = ["monk-broom", "monk-cook", "monk-old", "monk-boy", "monk-1", "monk-2", "monk-3", "monk-4", "monk-5"];
    private const int Broom = 0, Cook = 1, Old = 2, Boy = 3;
    private const int Quiet = 330;
    /// <summary>For some seconds after a loud word nobody moves, and everybody looks at the roof.</summary>
    private static bool Hushed(ProjectGame w) => w.Fact("wind.hush") != "" && w.Tick - Number(w, "wind.hush") is >= 0 and < Quiet;
    /// <summary>The clock of the brooms. It stands still while they do.</summary>
    private static long Clock(ProjectGame w) { int lost = Number(w, "wind.lost"); return Hushed(w) ? Number(w, "wind.hush") - lost + Quiet : w.Tick - lost; }

    private static readonly Vector3 Door = new(0, LongHall.F, LongHall.Front - 1.2f), Foot = new(0, 0, LongHall.Front + LongHall.Out + 2.1f);
    private static Vector3 InYard(Vector3 kitchen) => new(-15.2f + kitchen.Z, kitchen.Y, 5.5f - kitchen.X);
    // Five lanes beside the mats, and the one at the gate. They sweep down to the hall and walk back.
    private static readonly (float X, float From, float To)[] Lanes = [(1.75f, 19.0f, 9.5f), (-6.2f, 13.5f, -8.6f), (-8.8f, 11, -8.4f), (6.2f, 14.5f, -8.6f), (8.3f, 5.2f, -8.8f), (12.6f, 4.6f, -8.2f)];
    /// <summary>Somebody at one moment: feet and front in the frame of the yard.</summary>
    private readonly record struct One(Vector3 Feet, Vector3 Ahead, bool Sits, Work Work, bool Walks = false);

    private static One Lane(int lane, long clock)
    {
        var (x, from, to) = Lanes[lane]; float l = from - to; const float slow = .27f, back = 1.05f; float sweeps = l / slow, walks = l / back, round = sweeps + walks + 5; float t = (float)((clock / 60.0 + lane * 23.7) % round);
        if (t < sweeps) return new(new(x + .10f * Sin(t * .5f), 0, from - t * slow), new(0, 0, -1), false, Work.Broom); t -= sweeps; if (t < 2.5f) return new(new(x, 0, to), Vector3.Normalize(new(Sin(Smooth(.8f, 2.5f, t) * PI) + .001f, 0, -Cos(Smooth(.8f, 2.5f, t) * PI))), false, Work.None); t -= 2.5f;
        if (t < walks) return new(new(x + .4f * Sin(t / walks * PI), 0, to + t * back), new(0, 0, 1), false, Work.None, true); t -= walks; return new(new(x, 0, from), Vector3.Normalize(new(-Sin(Smooth(0, 1.8f, t) * PI) + .001f, 0, Cos(Smooth(0, 1.8f, t) * PI))), false, Work.None);
    }
    /// <summary>Where somebody belongs at this time of the day.</summary>
    private static One? At(ProjectGame w, int who, Hours when, long clock) => when switch
    {
        // What became of the one on the roof is seen in the yard by day: Folk.Argued.
        Hours.Day when Argued.Where(w, who) is { } other => new(other.Feet, other.Ahead, other.Sits, other.Work),
        Hours.Meal => new(InYard(LongYard.Place(who) + new Vector3(0, 0, .28f)), new(1, 0, 0), true, Work.Edge),
        Hours.Lesson => new(LongYard.Mats[who] with { Y = .05f }, Vector3.Normalize(new Vector3(0, 0, LongHall.M) - LongYard.Mats[who]), true, Work.Heels),
        Hours.Day => who switch { Cook => new(InYard(LongYard.Fire + new Vector3(0, -.17f, 1.05f)), new(-1, 0, 0), false, Work.Stirs), Old => new(new(3.3f, LongHall.F, LongHall.Front + LongHall.Out), new(0, 0, 1), true, Work.Edge), Boy => new(new(12.4f, 0, 21.6f), Vector3.Normalize(new(-.25f, 0, 1)), false, Work.Beads), _ => Lane(who == Broom ? 0 : who - 3, clock) },
        _ => null
    };
    /// <summary>Where somebody sweeps by day, or nothing while he walks back, turns round or has no broom. Sound asks for it.</summary>
    internal static Vector3? Sweeps(ProjectGame w, int who) => At(w, who, Hours.Day, Clock(w)) is { Work: Work.Broom } one ? Home.On(one.Feet.X, .1f, one.Feet.Z) : null;
    /// <summary>The floor under somebody who goes from the hall into the yard.</summary>
    private static float Floor(Vector3 p) => p.Z < LongHall.Front + LongHall.Out ? LongHall.F : p.Z < Foot.Z - .5f && Abs(p.X) < 1.5f ? LongHall.F * Math.Clamp((LongHall.Front + LongHall.Out + 1.35f - p.Z) / 1.35f, 0, 1) : .02f;
    /// <summary>Which of the tall fans somebody stands at while they watch, or -1. The first is the youngest.</summary>
    public static int Turns(int who) => who switch { Boy => 0, Broom => 1, Cook => 2, _ => -1 };
    public static Vector3 Stands(int who) { var p = LongYard.Tall[Turns(who)]; return new(p.X + (p.X > 0 ? -.62f : .62f), .02f, p.Z - .30f); }
    private static One Watches(ProjectGame w, int who)
    {
        var roof = new Vector3(0, 0, LongHall.M); if (Turns(who) < 0) return At(w, who, Hours.Lesson, 0)!.Value; var at = Stands(who); return new(at, Vector3.Normalize((roof - at) with { Y = 0 }), false, Work.None);
    }
    /// <summary>Where somebody is now. When the time of the day changes, they get up one after another and walk over.</summary>
    private static One? Who(ProjectGame w, int who)
    {
        // While somebody fights on their roof they come out again: three stand at the tall fans, the others sit on their mats and look up. Afterwards they stay, until the night is late.
        if (w.Fact("wind.fight") == "ridge" || w.Fact("wind.fight") == "" && w.Fact("wind.tonight") != "" && Of(w.Hour) == Hours.Lesson && w.Fact("hunt.tengu") is "killed" or "bound" or "settled") return Watches(w, who);
        var when = Of(w.Hour); long clock = Clock(w); if (when == Hours.Lesson && w.Fact("wind.tonight") != "" && Of(w) is { Sits: false, Since: < 0 }) return null; if (At(w, who, when, clock) is not { } to) return null;
        float since = (w.Hour - when switch { Hours.Day => Dawn, Hours.Meal => Meal, _ => Night }) * 150 - who * 1.6f; if (since > 60) return to; Vector3 from = when == Hours.Day ? Door : At(w, who, when - 1, clock)!.Value.Feet;
        Span<Vector3> path = when == Hours.Day ? [from, Foot, to.Feet] : when == Hours.Meal && who == Old ? [from, Foot with { X = 2.2f }, to.Feet] : [from, to.Feet]; float gone = MathF.Max(0, since) * 1.0f;
        if (since < 0) return when == Hours.Day ? null : At(w, who, when - 1, clock);
        for (int i = 0; i + 1 < path.Length; i++) { var flat = (path[i + 1] - path[i]) with { Y = 0 }; float l = flat.Length(); if (gone < l) { var p = path[i] + flat * (gone / l); return new(p with { Y = Floor(p) }, flat / l, false, Work.None, true); } gone -= l; } return to;
    }

    // ---------------------------------------------------------------- what one can do

    private static bool Whispers(ProjectGame w) => w.Hunter.Eye < 1.25f;
    private static Vector3 Rack(int i) { var p = LongYard.PegAt(i); return Home.On(p.X, p.Y + .04f, p.Z); }
    private static Vector3 Tenth { get { var p = LongYard.BowlAt(9); return Kitchen.On(p.X, p.Y, p.Z); } }

    /// <summary>A loud word. The brooms stop, the fans turn a little, and on the roof something shifts its weight.</summary>
    private static void Loud(ProjectGame w)
    {
        int now = (int)w.Tick, more = Hushed(w) ? now - Number(w, "wind.hush") : Quiet; w.Facts["wind.lost"] = (Number(w, "wind.lost") + more).ToString(); w.Facts["wind.hush"] = now.ToString(); int loud = Number(w, "wind.loud") + 1; w.Facts["wind.loud"] = loud.ToString();
        var up = Home.On(0, LongHall.Ridge, LongHall.M); w.Cue("litter-creak", up, 1); w.Cue("paper", Rack(4), .7f); if (loud == 3) w.Tell("Up on the roof something gets up, and sits down again.", 280); else if (loud == 1) w.Tell("The brooms stop. On the roof something shifts its weight.", 260);
    }
    private static readonly (string Text, string Again)[] Words = [("“Quietly,” whispers the monk with the broom. “He likes a good answer.”", "“You may say what you like,” he whispers. “Only do not be right.”"), ("“There is rice,” whispers the cook. “Nobody says whether it is good.”", "“There is rice,” whispers the cook. “Nobody says whether it is good.”"),
        ("“We agreed on everything,” whispers the old monk. “That was the mistake.”", "“He asked for one who would say no,” he whispers. “I said yes.”"), ("“Four hundred and eleven,” whispers the youngest, and moves a bead.", "“I do not pray with it,” he whispers. “I am ashamed of that.”")];

    // Whoever killed him, or carries him in the scroll, hears other words. They whisper all the same, because they have never learned anything else.
    private static readonly (string Text, string Again)[] Dead = [("“You may speak up now,” whispers the monk with the broom.", "“I have swept up there,” he whispers. “It is only moss.”"), ("“I still cook for ten,” whispers the cook. “I cannot count down.”", "“The crows get it,” he whispers. “They are very loud about it.”"),
        ("“Nobody contradicts us any more,” whispers the old monk. “Listen to it.”", "“You did not ask us,” he whispers. “We would have said yes.”"), ("“It stays at four hundred and eleven,” whispers the youngest. He does not move a bead.", "“It was the flag,” he whispers, and waits. “You see? Nothing.”")];
    private static readonly (string Text, string Again)[] Bound = [("“Is he angry in there?” whispers the monk with the broom, and looks at your scroll.", "“Do not shake it,” he whispers."), ("“Does he eat, in there?” whispers the cook.", "“There is rice,” he whispers. “In case you open it.”"),
        ("“Read to him now and then,” whispers the old monk. “And read it wrong.”", "“He would have liked to be asked,” he whispers. “So would we.”"), ("“It stays at four hundred and eleven,” whispers the youngest. He does not move a bead.", "“Ask him for me whether it was the flag,” he whispers.")];
    // Whoever has settled it with him hears them aloud, and no two of them agree.
    private static readonly (string Text, string Again)[] Settled = [("“He was wrong about the flag,” says the monk with the broom. “I told him so. Loudly!”", "“You are standing in my leaves,” he says. “Stay there. It annoys him.”"), ("“Too much salt,” says the cook. “The youngest told me. To my face!”", "“I think it is good,” he says. “We are still talking about it.”"),
        ("“I said no this morning,” says the old monk. “It was only about the tea.”", "“I take it back,” he says. “No. I do not.”"), ("“Four hundred and twelve,” says the youngest, and moves a bead. “The old one says eleven.”", "“It was the wind,” he says. “Tomorrow I say it was the flag.”")];
    /// <summary>How it ended with the one on the roof, if it has.</summary>
    private static string Gone(ProjectGame w) => w.Fact("hunt.tengu") is "killed" or "bound" or "settled" ? w.Fact("hunt.tengu") : "";
    private static (string Text, string Again)[] Says(ProjectGame w) => Gone(w) switch { "killed" => Dead, "bound" => Bound, "settled" => Settled, _ => Words };

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Exact.Far(w.Hunter.Feet, Home.At) > 40) yield break; var n = Of(w); if (n.Asks || n.Sits && n.Since < 0) yield break;
        if (n.Sits) { if (n.Since > 420) yield return new("wind.up", w.Hunter.Eyes + Exact.Scale(w.Hunter.Sight, 1), "Get up", g => Rises(g)) { Reach = 3 }; yield break; }
        bool low = Whispers(w), aloud = Gone(w) == "settled"; string how = aloud ? "Speak to " : w.Fact("wind.whispered") == "" ? low ? "Whisper to " : "Speak aloud to " : low ? "Whisper to " : "Speak aloud to ", hint = low || aloud || w.Fact("wind.whispered") != "" ? "" : ". Crouch to whisper"; if (Lesson(w)) goto mat;
        for (int i = 0; i < 9; i++)
        {
            if (Who(w, i) is not { } one || Body(i) == null) continue; int me = i; var at = Home.On(one.Feet.X, one.Feet.Y + (one.Sits ? .75f : 1.38f), one.Feet.Z); if (Exact.Far(at, w.Hunter.Eyes) > 4) continue;
            yield return new("wind.monk." + i, at, how + (i switch { Broom => "the monk with the broom", Cook => "the cook", Old => "the old monk", Boy => "the youngest", _ => "the monk" }) + hint, g =>
            {
                string gone = Gone(g); bool quiet = Whispers(g); if (quiet) g.Facts["wind.whispered"] = "1"; else if (gone == "") Loud(g); if (me > Boy) { g.Tell(gone == "settled" ? "He shakes his head before you have said anything, and looks pleased." : quiet ? "He nods, and goes on." : gone == "" ? "He lays a finger on his lips, and looks at the roof." : "He lays a finger on his lips, looks at the roof, and takes the finger down again.", 240); return; }
                string met = (gone == "" ? "wind.met." : "wind.met.after.") + me; bool again = g.Fact(met) != ""; g.Facts[met] = "1"; var words = Says(g)[me]; g.Speak(again ? words.Again : words.Text, 330);
            }) { Reach = 2.7f };
        }
        // By day the tenth mat says when somebody sits down here: the other nine are worn.
        if (Of(w.Hour) is Hours.Day or Hours.Meal && w.Fact("wind.lesson") == "" && w.Fact("wind.mat") == "") yield return new("wind.mat", Mat(9) + new Vector3(0, .1f, 0), "Feel the tenth mat", g => { g.Facts["wind.mat"] = "1"; g.Cue("rub", Mat(9), .4f); g.Tell("Nine mats are worn hollow by knees. On this one there is only lamp soot, from many evenings.", 340); }) { Reach = 2.4f };
        // Late at night nobody is here. The lamp says when somebody was, and whoever has seen that can wait for the next evening.
        if (Of(w.Hour) == Hours.Away && w.Fact("wind.lesson") == "" && Gone(w) == "" && w.Fact("wind.late") == "") yield return new("wind.late", Mat(9) + new Vector3(0, .1f, 0), "Feel the tenth mat", g => { g.Facts["wind.late"] = g.Facts["wind.mat"] = "1"; g.Cue("rub", Mat(9), .4f); g.Tell("Nine mats are cold and worn. Beside the tenth stands a lamp, and most of its oil has burnt away this evening.", 380); Tale.Heard.Mind(g, "monastery", "In the evening a lamp burns beside the tenth mat.\nMost of its oil was gone"); }) { Reach = 2.5f };
        // Whoever knows that somebody sits here in the evening can be the one, and wait for it on the mat: Great.Tenth.
        if (Of(w.Hour) == Hours.Meal && w.Fact("wind.bowl") == "") yield return new("wind.bowl", Tenth, "Turn the tenth bowl over", g => { g.Facts["wind.bowl"] = g.Facts["wind.ate"] = "1"; g.Cue("cup", Tenth, .5f); g.Tell("Rice, and a slice of radish. Nobody looks up. One of them moves a little to the side.", 340); }) { Reach = 2.4f };
        yield break;
        mat: if (w.Fact("wind.tonight") == "") yield return new("wind.sit", Mat(9) + new Vector3(0, .1f, 0), "Sit down on the tenth mat", g => Sits(g)) { Reach = 2.7f };
    }

    internal static void Sits(ProjectGame w)
    {
        // Whom one has killed or bound does not ask any more.
        if (w.Fact("hunt.tengu") is "killed" or "bound") { w.Facts["wind.tonight"] = "1"; w.Cue("cloth", Mat(9), .5f); w.Tell("You wait until the lamp burns low. The roof does not creak.", 320); return; }
        var n = Of(w); var h = w.Hunter; (n.Sits, n.Asks, n.T, n.Turn, n.Heard, n.Since, n.Said) = (true, false, 0, 0, 0, -1, ""); h.Seated = true; h.Low = .82f; h.Feet = h.FeetBefore = Mat(9); var to = Home.On(0, LongHall.Ridge - 2.2f, LongHall.M) - h.Eyes; h.Yaw = h.YawBefore = Math.Atan2(-to.X, -to.Z); h.Pitch = h.PitchBefore = .16; w.Cue("cloth", h.Feet, .5f);
    }
    private static void Rises(ProjectGame w) { var n = Of(w); var h = w.Hunter; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Home.On(0, .03f, 1.7f); n.Sits = n.Asks = false; n.Since = -1; w.Facts["wind.tonight"] = "1"; }

    // What one can say to the roof.
    private static readonly (Mantis.Game.PlayerButtons Press, string Text, string Does)[] Sayings = [(Interact, "[look] “The wind.”", "answered"), (Reload | Inventory, "[scroll] “I do not know.”", "unknown"), (Use, "[charm] Say nothing", "silent")];
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Asks;
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. Sayings.Select(s => (s.Text, ""))] : null;
    public static bool Hands(ProjectGame w, Mantis.Game.PlayerCommand input)
    {
        if (!Asks(w)) return false; var n = Of(w); if (++n.Heard < 45) return true; foreach (var (press, _, does) in Sayings) if ((input.Pressed & press) != 0) { n.Said = does; break; } return true;
    }
    private static readonly string[] Questions = ["“What moves, the flag or the wind?” asks somebody on the roof.", "“The flag,” asks the voice again, and it is nearer now, “or the wind?”", "“Or you?” asks somebody right behind your mat."];
    private static Vector3 Mouth(int turn) => turn switch { 0 => Home.On(0, LongHall.Ridge + 1.1f, LongHall.M), 1 => Home.On(1.5f, 5.2f, LongHall.Front + 3), _ => Home.On(.2f, 1.3f, LongYard.Mats[9].Z + .9f) };

    private static void Asked(ProjectGame w, Now n)
    {
        var h = w.Hunter; if (w.Rival != null) { h.Seated = false; h.Low = 1.02f; n.Sits = n.Asks = false; n.Since = -1; w.Facts["wind.tonight"] = "1"; return; }
        n.T++; if (n.Since >= 0) { n.Since++; if (n.Said == "answered" && n.Since == 60) w.Cue("whoosh-big", Mouth(0), 1); if (n.Said == "unknown" && n.Since == 200) { w.Cue("leaves", h.Feet, 1); w.Tell("For as long as one breath there is no wind, and every leaf in the yard comes down.", 320); } return; }
        if (!n.Asks && n.Said == "" && n.T >= (n.Turn == 0 ? 330 : 260)) { n.Asks = true; n.Heard = 0; n.T = 0; w.Speak(Questions[n.Turn], 100000); return; }
        if (n.Asks && n.Said == "" && n.T > 1500) n.Said = "silent"; if (n.Said == "") return; n.Asks = false; n.T = 0; w.Speak("", 0);
        if (n.Said == "silent" && n.Turn < 2) { n.Turn++; n.Said = ""; return; }
        w.Facts["wind.lesson"] = n.Said; w.Facts["wind.tonight"] = "1"; n.Since = 0; if (n.Said == "answered") w.Speak("“No,” says the voice on the roof, and it is glad.", 320);
    }

    public static void Step(ProjectGame w)
    {
        // For pictures: "sits", or "answered" and "unknown" for what follows.
        if (w.Facts.Remove("wind.stage", out string? stage)) { Sits(w); if (stage != "sits") { var s = Of(w); (s.T, s.Asks) = (1000, true); s.Said = stage; } }
        if (Games.TryGetValue(w, out var n) && n.Sits) Asked(w, n); if (w.Tick % 20 != 0) return; var when = Of(w.Hour);
        // A new day forgets the loud words. In the evening the fans are turned back, but for the one that the youngest has seen you turn.
        if (when == Hours.Day && w.Fact("wind.evening") != "") foreach (string f in (string[])["wind.evening", "wind.loud", "wind.tonight", "wind.bowl"]) w.Facts.Remove(f);
        if (when is Hours.Meal or Hours.Lesson && w.Fact("wind.evening") == "") { w.Facts["wind.evening"] = "1"; int kept = w.Fact("wind.kept") == "" ? -1 : Number(w, "wind.kept"); for (int i = 0; i < 9; i++) if (i != kept) w.Facts.Remove("wind.fan." + i); if (w.Fact("wind.fight") == "") for (int i = 0; i < 3; i++) w.Facts.Remove("wind.tall." + i); w.Facts["wind.fans"] = Names[Most(w)]; if (Exact.Far(w.Hunter.Feet, Home.At) < 60) w.Cue("wood", Kitchen.On(LongYard.Clapper.X, LongYard.Clapper.Y, LongYard.Clapper.Z), .35f); }
        if (when != Hours.Day || Hushed(w) || w.Tick % 160 != 0 || Exact.Far(w.Hunter.Feet, Home.At) > 50) return; int one = (int)(w.Tick / 160 % 6); if (one > 0) one += 3; if (Argued.Sweeps(w, one) && At(w, one, Hours.Day, Clock(w)) is { Work: Work.Broom } sweeps) w.Cue("broom", Home.On(sweeps.Feet.X, 0, sweeps.Feet.Z), .5f);
    }

    /// <summary>Where a line comes from that somebody says here.</summary>
    public static Vector3? Voice(ProjectGame w, string text)
    {
        if (Exact.Far(w.Hunter.Feet, Home.At) > 45) return null; if (Asks(w) || text.Contains("voice on the roof")) return Mouth(Asks(w) ? Of(w).Turn : 0);
        var words = Says(w); for (int i = 0; i < words.Length; i++) if ((text == words[i].Text || text == words[i].Again) && Who(w, i) is { } one) return Home.On(one.Feet.X, one.Feet.Y + (one.Sits ? .72f : 1.42f), one.Feet.Z); return null;
    }

    // ---------------------------------------------------------------- the place

    public static bool Tended(Vector3 p) { var o = p - Home.At; if (Abs(o.X) > 44 || Abs(o.Z) > 44) return false; var (s, c) = MathF.SinCos(Home.Turn); float x = o.X * c - o.Z * s, z = o.X * s + o.Z * c; return Abs(x) < LongYard.Side + 1.2f && z < LongYard.Gate + 1.6f && z > LongHall.Back - 4.4f || Abs(x) < 2.6f && z is > 0 and < 32; }
    /// <summary>The trees on the slope around it all lean toward the roof, the more the closer they stand.</summary>
    public static Quaternion? Leans(float x, float z, float turn)
    {
        var roof = Home.On(0, 0, LongHall.M); float dx = roof.X - x, dz = roof.Z - z, far = Sqrt(dx * dx + dz * dz); if (far is > 130 or < 1) return null; float lean = .30f * (1 - Smooth(35, 130, far)) * (.7f + .5f * Dice((int)(x * 7) + (int)(z * 13))); return Quaternion.CreateFromAxisAngle(new(dz / far, 0, -dx / far), lean) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn * Tau);
    }

    public static void Solids(Plan plan)
    {
        LongHall.Solids(Home, plan); LongYard.Solids(Home, Kitchen, plan);
        for (int i = 0; i < 9; i++) { int me = i; plan.Handles.Add(new("wind.fan." + i, Rack(i), "Turn the fan", g => { int q = Fan(g, me) + 1 & 3; if (q == 0) g.Facts.Remove("wind.fan." + me); else g.Facts["wind.fan." + me] = q.ToString(); g.Facts["wind.fans"] = Names[Most(g)]; if (Of(g.Hour) == Hours.Day) g.Facts["wind.kept"] = me.ToString(); g.Cue("paper", Rack(me), .6f); if (g.Fact("wind.turned") == "") { g.Facts["wind.turned"] = "1"; g.Tell("It stays as you leave it.", 200); } }) { Reach = 2.1f }); }
        for (int i = 0; i < 3; i++) { int me = i; var p = LongYard.Tall[i]; plan.Handles.Add(new("wind.tall." + i, Home.On(p.X, 1.75f, p.Z), "Turn the tall fan", g => Turn(g, me, Tall(g, me) + 1)) { Reach = 2.4f, Fights = true }); }
        void Look(string id, Vector3 at, string text, string what, float reach = 2.4f, bool kitchen = false) { var p = (kitchen ? Kitchen : Home).On(at.X, at.Y, at.Z); plan.Handles.Add(new("wind." + id, p, text, g => { g.Facts["wind." + id] = "1"; g.Cue("rub", p, .35f); g.Tell(what, 340); }) { Reach = reach, When = g => g.Fact("wind." + id) == "" }); }
        Look("peg", LongYard.PegAt(9) + new Vector3(0, .06f, 0), "Touch the tenth peg", "No fan. The wood is warm from being polished. A red cord is tied to it, twice.", 2.0f); Look("sandals", new(10.5f, .1f, LongYard.Gate + .72f), "Look at the sandals", $"{LongYard.Sandals} sandals in a row, set straight. All of them are for the left foot.", 3.2f);
        Look("words", LongHall.Words + new Vector3(0, .2f, .1f), "Look at the paper", "One sign, as tall as a child: Right. The brush did not hesitate anywhere.", 4.2f); Look("fish", LongHall.Fish + new Vector3(0, .2f, 0), "Look at the bundle", "The wooden fish that gives the beat, wrapped into a blanket like somebody who sleeps.");
        Look("bed", LongHall.Bed + new Vector3(0, .1f, 0), "Look at the empty place", "Nine beds, and a gap. The boards there have been wiped this morning."); Look("clapper", LongYard.Clapper, "Knock on the clapper", "It is wrapped in cloth. It says as much as a hand on a sleeve.", 2.5f, true);
    }

    // ---------------------------------------------------------------- the picture

    private static readonly House Leaf = new("long-leaf", (m, _, _) => Ruin.Leaf(m, default, 0, .085f, 5), 1);
    private static readonly float[] _turned = new float[9], _tall = new float[3]; private static Vector3 _drift, _blows = new(0, 0, -1); private static float _strength = 1, _time = -1, _jolt; private static ParticleEmitter[]? _smoke, _fire; private static bool _coming;
    private static string? Body(int i) => People.Has(Bodies[i]) ? Bodies[i] : Show.Stage != null && People.Has("isaku") ? "isaku/" + i : null;
    private static Matrix4x4 Moved(float x, float y, float z, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(x, y, z);

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = Home.On(0, 3, 0); float far = Vector3.Distance(canvas.Eye, middle); if (far > 460) return;
        if (Show.Stage == null && !w.Wetted && (LongHall.Made.Beside() | LongYard.Kitchen.Beside() | LongYard.Front.Beside() | LongYard.Walls.Beside() | LongYard.Ground.Beside() | LongYard.Heap.Beside() | LongYard.Worn.Beside() | LongYard.Lefts.Beside() | LongYard.Stones.Count(s => s.Made.Beside()) > 0 | LongYard.Dries.Beside() | LongYard.Fan.Beside() | LongYard.Great.Beside() | LongHall.Cushion.Beside() | LongHall.Panes.Beside() | LongYard.Panes.Beside())) return;
        var place = Home.Place; float hour = w.Hour, t = canvas.Time, glow = Homestead.Glow(canvas); var n = Games.TryGetValue(w, out var now) ? now : null; bool dark = hour is > 16.6f or < 6.6f;
        LongHall.Made.Draw(canvas, At(place, LongHall.M)); LongYard.Kitchen.Draw(canvas, Kitchen.Place); LongYard.Front.Draw(canvas, At(place, LongYard.Gate)); LongYard.Walls.Draw(canvas, place); LongYard.Ground.Draw(canvas, place, RenderPass.Color); foreach (var (piece, at) in LongYard.Stones) if (canvas.Sees(Home.On(at.X, .4f, at.Z), 6, 220)) piece.Draw(canvas, Moved(at.X, 0, at.Z, 0) * place);
        if (far < 90) { LongYard.Worn.Draw(canvas, Moved(LongYard.CornerAt.X, 0, LongYard.CornerAt.Z, 0) * place); LongYard.Heap.Draw(canvas, Moved(LongYard.SweptAt.X, 0, LongYard.SweptAt.Z, 0) * place, RenderPass.Color); if (canvas.Sees(Home.On(LongYard.LeftAt.X, 0, LongYard.LeftAt.Z), 7, 60)) LongYard.Lefts.Draw(canvas, Moved(LongYard.LeftAt.X, 0, LongYard.LeftAt.Z, 0) * place); }
        if (dark) { LongHall.Panes.Draw(canvas, At(place, LongHall.M), RenderPass.Color, light: glow * .8f); LongYard.Panes.Draw(canvas, Kitchen.Place, RenderPass.Color, light: glow * .6f); }
        // By day a cushion lies on the ridge. About noon the sun looks along the ridge, and the shadow of the roof lies on the grass at the right of the hall. It has one shape more than the roof.
        if (far < 160) { bool there = hour is > 5 and < 19.5f; if (there) LongHall.Cushion.Draw(canvas, Moved(0, LongHall.Ridge, LongHall.M, .06f) * place); if (hour is > 10.6f and < 14.2f) LongHall.Shadow.Draw(canvas, Moved(6.3f, LongHall.Ridge, LongHall.M, .3f) * place, RenderPass.Shadow); }
        if (far > 130) return;
        // The wind turns slowly, and all that hangs or lies loose turns with it.
        float dt = _time < 0 || t < _time ? 0 : Math.Min(t - _time, .1f); _time = t; var to = Quarters[Most(w)]; if (dt == 0) (_blows, _strength) = (to, Strength(w)); _blows = Vector3.Lerp(_blows, to, 1 - Exp(-dt * 1.4f)); _strength = float.Lerp(_strength, Strength(w), 1 - Exp(-dt * 1.8f)); _drift += _blows * (_strength * .42f * dt); if (Hushed(w) && w.Tick - Number(w, "wind.hush") < 12) _jolt = 1; _jolt *= Exp(-dt * .9f);
        if (far < 60)
        {
            var fans = new Instance[9]; for (int i = 0; i < 9; i++) { var q = Quarters[Fan(w, i)]; float want = Atan2(q.X, q.Z), gust = _strength * (.05f * Sin(t * 1.3f + i * .7f) + .03f * Sin(t * 3.7f + i * 1.9f)), off = IEEERemainder(want - _turned[i], Tau); _turned[i] = dt == 0 ? want : _turned[i] + off * (1 - Exp(-dt * 5)); var p = LongYard.PegAt(i); fans[i] = new(Matrix4x4.CreateRotationX(.05f * _strength * Sin(t * 2.3f + i)) * Moved(p.X, p.Y + .012f, p.Z, _turned[i] + gust + Number(w, "wind.loud") * .13f * (i % 2 == 0 ? 1 : -.7f) + _jolt * .5f * Sin(t * 9 + i * 2)) * place, Vector4.One); } LongYard.Fan.Many(canvas, fans, "row");
            var bowl = LongYard.BowlAt(9); LongYard.Tenth.Draw(canvas, (w.Fact("wind.bowl") == "" ? Matrix4x4.CreateRotationX(PI) * Matrix4x4.CreateTranslation(0, .058f, 0) : Matrix4x4.Identity) * Matrix4x4.CreateTranslation(bowl) * Kitchen.Place, RenderPass.Color);
        }
        for (int i = 0; i < 3; i++) { var q = Quarters[Tall(w, i)]; float want = Atan2(q.X, q.Z), off = IEEERemainder(want - _tall[i], Tau); _tall[i] = dt == 0 ? want : _tall[i] + off * (1 - Exp(-dt * 5)); var p = LongYard.Tall[i]; LongYard.Great.Draw(canvas, Moved(p.X, LongYard.TallY, p.Z, _tall[i] + _strength * .04f * Sin(t * 1.1f + i) + _jolt * .4f * Sin(t * 7 + i * 2)) * place, moves: true, copy: i); }
        // Nine habits dry on the line. On a day without wind they hang aslant.
        var dry = new Instance[9]; for (int i = 0; i < 9; i++) { float x = LongYard.LineA + .55f + i * .92f, sway = .10f * Sin(t * 1.1f + i * .6f) + .05f * Sin(t * 2.7f + i * 1.7f), lean = -_blows.Z * (.24f + .10f * Math.Min(_strength, 2.5f) + sway) * Smooth(-.1f, .6f, _strength), side = _blows.X * .30f * Math.Min(_strength, 1.6f) + .03f * Sin(t * .9f + i); dry[i] = new(Matrix4x4.CreateRotationZ(side) * Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationY(.10f * (Dice(i) - .5f)) * Matrix4x4.CreateTranslation(x, LongYard.LineY, LongYard.Line) * place, new(Vector3.One * (.80f + .35f * Dice(i + 20)), 1)); } LongYard.Dries.Many(canvas, dry, "line");
        // Leaves creep over the yard to the hall, one at a time.
        if (far < 70)
        {
            const int many = 90; float wide = 36, deep = 30; var leaves = new Instance[many]; for (int i = 0; i < many; i++) { float own = .6f + .8f * Dice(i + 100), x = (Dice(i + 200) * wide + _drift.X * own) % wide, z = (Dice(i + 300) * deep + _drift.Z * own) % deep; if (x < 0) x += wide; if (z < 0) z += deep; float edge = Smooth(0, 1.5f, Math.Min(Math.Min(x, wide - x), Math.Min(z, deep - z))), gone = (_drift.X + _drift.Z) * own, hop = Max(0, Sin(gone * 2.1f + i * 2.4f)); hop *= hop * Math.Min(_strength, 3) * .16f * Dice(i + 400); float roll = gone * 5.5f * (Dice(i + 500) > .5f ? 1 : .35f) + i; leaves[i] = new(Matrix4x4.CreateScale(edge + .001f) * Matrix4x4.CreateRotationY(i * 1.7f) * Matrix4x4.CreateRotationX(roll * Math.Min(1, hop * 30)) * Matrix4x4.CreateTranslation(x - wide / 2, .055f + hop, z - 10.5f) * place, Vector4.One); } Leaf.Many(canvas, leaves, "drift");
            // After the right answer to the wrong question everything that was in the air comes down.
            if (n is { Said: "unknown", Since: > 170 and < 620 }) { float fell = (n.Since - 170 + canvas.Blend) / 60f; var down = new Instance[220]; for (int i = 0; i < down.Length; i++) { float y = 3 + 7 * Dice(i + 700) - fell * (1.6f + .8f * Dice(i + 1000)), a = i * 2.4f; y = Max(.05f, y); float spin = y > .06f ? fell * (2 + 2 * Dice(i + 1300)) : 0; down[i] = new(Matrix4x4.CreateRotationX(spin) * Matrix4x4.CreateRotationZ(.6f * Sin(spin)) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation((Dice(i + 1600) - .5f) * 24 + .25f * Sin(spin + i), y, -9 + 20 * Dice(i + 1900)) * place, Vector4.One); } Leaf.Many(canvas, down, "down"); }
        }
        if (far < 90) { Answers.Monastery(canvas, w, place); Argued.Draw(canvas, w, place); }
        // The smoke of the kitchen leans as the trees do.
        var fire = Kitchen.On(LongYard.Fire.X, LongYard.Fire.Y, LongYard.Fire.Z); bool cooks = hour is > 5.8f and < 20.5f;
        if (cooks) { int q = Most(w); var wind = Way(Quarters[q]); var vent = Kitchen.On(-3.35f, 5.9f, 0); _smoke ??= [.. Enumerable.Range(0, 4).Select(k => { var way = Way(Quarters[k]); return new ParticleEmitter(EffectLibrary.Smoke(.60f, .42f).Layers[0].Effect with { Gravity = way * 1.15f + new Vector3(0, .22f, 0), Speed = new(.5f, .8f), Direction = Vector3.Normalize(way * .8f + Vector3.UnitY) }, 71 + (uint)k, vent, 0); })]; _smoke[q].Advance(t); _smoke[q].Draw(canvas.Scene); }
        if (cooks && far < 60) { float flicker = 1 + .16f * (.5f * Sin(t * 8.3f) + .3f * Sin(t * 21.7f) + .4f * Sin(t * 2.9f)); float near = Vector3.Distance(canvas.Eye, fire); canvas.Lights.Add(LocalLight.Point(fire + new Vector3(0, .30f, .0f) + (Kitchen.On(0, 0, 1) - Kitchen.On(0, 0, 0)) * .35f, new Vector3(1, .43f, .14f) * .42f * Math.Clamp(glow * 1.6f, .38f, 1) * flicker, 7, near < 12) with { Scatter = .3f, Falloff = 1.6f }); if (near < 26) foreach (var f in _fire ??= [new(EffectLibrary.Flames(.13f), 75, fire, 0), new(EffectLibrary.Embers(.14f), 76, fire, 0)]) { f.Advance(t); f.Draw(canvas.Scene); } }
        // Two candles in the hall, from the afternoon on.
        if (dark && hour is > 16.6f or < 1) foreach (int s in (int[])[-1, 1]) { var flame = Home.On(s * 1.45f, LongHall.F + 1.16f + .05f * s, LongHall.Back + 1.25f); float flicker = 1 + .07f * Sin(t * 7.1f + s * 2) + .05f * Sin(t * 13.3f + s); canvas.Lights.Add(LocalLight.Point(flame + new Vector3(0, .06f, 0), new Vector3(1, .60f, .28f) * .30f * Math.Clamp(glow * 1.6f, .3f, 1) * flicker, 9, false) with { Falloff = 1.5f }); }
        // Nine faces and white paper in the light of one's own lantern: the eyes close a little.
        if (dark && w.Hunter.Lamp.Lit && canvas.Scene.HdrExposure is { } stops) { float white = 1 - Smooth(2.5f, 9, Vector3.Distance(canvas.Eye, Kitchen.On(0, 1.5f, LongYard.KZ + 1))); canvas.Scene.HdrExposure = stops - 2.2f * white * Math.Clamp((stops - 1) / 2, 0, 1);
            // Whoever comes close to somebody who eats holds a hand before the flame.
            if (Of(hour) == Hours.Meal) { var o = canvas.Eye - Kitchen.At; var (sn, cs) = SinCos(Kitchen.Turn); float x = o.X * cs - o.Z * sn, z = o.X * sn + o.Z * cs, off = Vector2.Distance(new(x, z), new(Math.Clamp(x, -2, LongYard.KX), LongYard.KZ + .8f)); Yokai.LampPicture.Broad = off < 8 ? .035f * Pow(Math.Clamp(off / 4.2f, .05f, 1), 1.6f) : 0; Yokai.LampPicture.Shy = .62f * (1 - Smooth(.8f, 3.2f, off)); } }
        if (far > 75) return; if (!_coming && !OperatingSystem.IsBrowser()) { _coming = true; Backstage.Run(() => { foreach (var piece in People.Ahead([.. Bodies.Select(b => (b, Likeness.Kind.Out, false)), .. Bodies.Select(b => (b, Likeness.Kind.Out, true))])) piece(); }); }
        bool hush = Hushed(w); Argued.Moves(canvas, w, p => Home.On(p.X, p.Y, p.Z)); var roof = Home.On(0, LongHall.Ridge + .5f, LongHall.M);
        for (int i = 0; i < 9; i++)
        {
            if (Body(i) is not { } body || Who(w, i) is not { } one) continue; var feet = Home.On(one.Feet.X, one.Feet.Y, one.Feet.Z); if (!canvas.Sees(feet, 2, 75)) continue; bool talks = Vector3.Distance(canvas.Eye, feet) < 3.2f && !hush; var work = hush && i != Cook && !one.Sits ? Work.Hush : one.Work; bool edge = one.Work == Work.Edge; var does = Of(hour) == Hours.Day && !hush && !one.Walks ? Argued.How(canvas, w, i, one.Feet, one.Ahead) : null;
            People.Draw(canvas, new(body, feet, Way(does?.Ahead ?? one.Ahead), hush || Lesson(w) && !one.Walks ? roof : talks && does is not { Own: true } ? canvas.Eye : does?.Look is { } sees ? Home.On(sees.X, sees.Y, sees.Z) : null, one.Sits && !edge, i < Words.Length && (w.Voice == Says(w)[i].Text || w.Voice == Says(w)[i].Again) ? w.Voice : does?.Says, Since: does?.Since ?? 0, Bow: n is { Since: > 0 } && one.Sits && !edge ? .5f : does?.Bow ?? 0, Stance: does?.Stance, Does: work, Beat: does?.Beat is { } beat ? beat : work == Work.Broom ? hush ? 0 : (Clock(w) + canvas.Turns) / 60f * .30f + i * .37f : null));
        }
    }
    /// <summary>What stands at the edge of the yard is seen from its own middle.</summary>
    private static Matrix4x4 At(Matrix4x4 place, float z) => Matrix4x4.CreateTranslation(0, 0, z) * place;
}
