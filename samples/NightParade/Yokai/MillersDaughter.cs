using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// The contract at the mill pond. The miller wants a kappa dead that bows to his child. What he does not say: in the dry summer it turned
/// his wheel for him, and he promised it what stands at his door in the evening. By day one looks round and may read what one finds wrongly. In the evening one sees him carry
/// in the broom (see <see cref="MillHouse"/>). Then there are four ways: take her hand, or bow, and fight it. Knock, until the miller stands at his door himself. Or do nothing, and it keeps its word.
/// Halfway through the fight it lets the pond over the banks. In the end one kills it, binds it by its right name, or holds it to its own good manners.
/// </summary>
internal sealed class MillersDaughter : Hunt
{
    public override string Id => "mill";
    public override string Title => "The miller's daughter";
    public override Place Where => Isle.Of("mill");
    public override Step[] Steps { get; } = [new("asked", Asked), new("signs", Signs), new("evening", MillHouse.Evening), new("dusk", Dusk), new("fight", Fight)];

    /// <summary>What one game remembers of a step that runs. It is lost with the step, and the step can do without it.</summary>
    private sealed class Now { public Vector3? Left; public Kappa? Kappa; public bool Thrown, Told, Hand; public int Wait, Way = -1, Pick = -1, Answer = -1; public Verdict Wish; public KappaMood Last; public int Stuck, Aside, Wedge, Slips, Plan = -1, Rests; public Vector3 Was; public List<Vector2>? Trail; public int Leg, Since, Glance, Lost, Had; public string Nosed = ""; public readonly HashSet<string> Saw = [], Led = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    /// <summary>Where the girl stands, while she is at the pond.</summary>
    internal static Vector3? Bride(ProjectGame w) => MillHouse.Of(w).Girl?.Feet;
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    /// <summary>How far the pond stands above its level of a dry day.</summary>
    internal static float Risen(ProjectGame w) => Of(w).Kappa?.Risen ?? 0;
    public override void Clear(ProjectGame w) { base.Clear(w); var n = Of(w); n.Kappa = null; n.Thrown = n.Told = n.Hand = false; n.Last = default; n.Wedge = 0; n.Plan = -1; n.Trail = null; if (n.Nosed != "") w.Dog.Leave(); n.Nosed = ""; n.Lost = n.Had = 0; n.Saw.Clear(); n.Led.Clear(); w.Bound = 0; }

    // ---------------------------------------------------------------- the people

    public static string Miller(ProjectGame w)
    {
        string now = w.Fact("hunt.mill"); if (UnderDam.Has(w)) return "He looks at what you are carrying. “Not into my hand,” he says. “Put them down somewhere.”"; if (w.Fact("mill.paid") != "" && w.Fact("under.end") is { Length: > 0 } sandals && sandals != "stone") return sandals == "kept" ? "“Twenty years I have made flour,” he says. “I cannot sew a sole.”" : "“I leave the door open now,” he says. “One hears the water better.”";
        if (now == "asked") w.Facts["mill.asked"] = "1";
        if (now is "killed" or "bound" or "settled" && w.Fact("mill.paid") == "")
        {
            // For what he got this time he pays the smaller sum, whatever stood on the paper.
            int mon = w.Fact("mill.suzu") == "given" ? 20 : Tale.Town.Owed(w); w.Facts["mill.paid"] = "1"; if (mon > 0) Tale.Town.Pay(w, mon);
            if (w.Fact("mill.suzu") == "given") return w.Fact("mill.terms") == "quiet" ? "“Quiet,” he says. “That is what it said on the paper.”" : "“It is quiet,” he says, and counts out twenty.";
            return mon switch { 0 => "“Dead, it said on the paper.” He turns the paper round, as if there were more on the back.", 40 => "He counts forty mon into your hand, and does not look at the water.", _ => "He counts twenty mon into your hand, slowly, like bags." };
        }
        return now switch
        {
            "killed" => "“It is quiet now. Yes. The wheel? The wheel stands. It will rain some day.”",
            "bound" => "“You carry it about with you? Good. Far away, I hope.”",
            "settled" when w.Fact("mill.suzu") == "given" => "“She is up early,” he says. “She was always up early.”",
            "settled" when w.Fact("mill.suzu") == "free" => "He shows you the soles of his feet. “It counts,” he says. “It does not leave one out.”",
            "settled" => "“It turns. She brings it cucumbers, and I ... I count the bags.”",
            _ when w.Fact("mill.sign.wheel") != "" => "“So you have read my tallies. A dry summer. One says a great deal in a dry summer, to anybody who asks.”",
            _ => "“Something in the pond bows to my girl. Every evening, like to a lady. I will pay, and I do not want to hear what it says.”"
        };
    }
    public static string Suzu(ProjectGame w)
    {
        if (w.Fact("hunt.mill") is "asked" or "signs") w.Facts["mill.manners"] = "1";
        // By her the walker on the road is known. She tells it once the pond is quiet, and only as long as nobody has let it pass.
        if (w.Fact("hunt.mill") is "bound" or "settled" && w.Fact("walker") == "" && w.Fact("suzu.road") != "1") { w.Facts["suzu.road"] = "1"; return "“When it goes clack behind you on the road at night, step aside and say: after you. It is only polite. It will not ask.”"; }
        if (w.Fact("under.end") == "fetched") return "“It holds my foot and writes on a reed,” she says. “It tickles.”";
        return w.Fact("hunt.mill") switch
        {
            "killed" => "She looks at the water and does not answer.",
            "bound" => "“Can it bow in there? There is no room to bow in there.”",
            "settled" when w.Fact("mill.suzu") == "given" => "“It is only in the evenings,” she says. “After a while my feet do not mind.”",
            "settled" when w.Fact("mill.suzu") == "free" => "“He is not good at it yet,” she says. “He forgets to bow.”",
            "settled" => "“It taught me to set a finger! Look. You pull, and then you are sorry, and then it is right again.”",
            _ => "“If you bow, it has to bow too. But you must not be rude while it does. That is the rule.”"
        };
    }

    // ---------------------------------------------------------------- the steps

    internal static Vector3 Bank => MillPond.Middle + Scale(Unit(new(1, 0, .75f)), MillPond.Wide - .2f);
    private static Vector3 Shallow => MillPond.Middle + Scale(Unit(new(1, 0, .75f)), MillPond.Wide - 2.6f);

    private static IEnumerable<Func<bool>> Asked(ProjectGame w) { yield return () => w.Fact("mill.asked") != ""; }

    private static IEnumerable<Func<bool>> Signs(ProjectGame w)
    {
        int waits = 0; yield return () => w.VoiceTicks < 60;
        w.Tell("It comes when the light goes.", 260);
        yield return () => w.Fact("mill.dusk") != "" || w.Fact("mill.ink") != "" && w.LineTicks < 20; if (w.Fact("mill.dusk") == "" && w.Fact("mill.name") == "") w.Tell("[scroll] Write down what it is", 240);
        // Whoever sits down lets the day go. Whoever has written a name has nothing more to look for, and it goes by itself.
        yield return () => w.Fact("mill.dusk") != "" || w.Fact("mill.name") != "" && !w.Reading && Far(w.Hunter.Feet, MillPond.Middle) < 45 && ++waits > 60 * 12;
    }

    private static IEnumerable<Func<bool>> Dusk(ProjectGame w)
    {
        var n = Of(w); w.Hour = Math.Max(w.Hour, 20.05f); MillHouse.Night(w); var home = MillHouse.Of(w); var girl = home.Girl!; var k = n.Kappa = new Kappa(w, 17 + w.Falls * 13); w.Foes.Add(k); k.Eyes = Bank + new Vector3(0, 1, 0); k.Place(MillPond.Middle + Scale(Unit(Shallow - MillPond.Middle), 2.5f), Bank - MillPond.Middle, KappaMood.Lurk); girl.Look = MillPond.Middle;
        // A hand on hers, a bow, a blade, or a step in between: then one is in it. And somebody may come out of the house.
        int t = 0; bool Late() => k.Hostile || k.Bows > 0 || n.Hand || Far(w.Hunter.Feet, k.Feet) < 1.3f; bool Out() => home.Knocks >= 3; bool Now_() => Late() || Out(); Func<bool> Still(int ticks) { int s = 0; return () => ++s > ticks || Now_(); }
        yield return () => Far(w.Hunter.Feet, Bank) < 11 || Now_() || ++t > 60 * 15;
        yield return Still(110); if (!Now_()) w.Speak("“Good evening, sir.”", 130);
        yield return Still(100); if (!Now_()) { k.Beside = Shallow; k.Go(KappaMood.Rise); w.Cue("splash", k.Feet, .5f); }
        yield return Still(190); if (!Now_()) w.Speak("“All summer I turned the wheel,” it says. “Your father gave his word.”", 330);
        yield return Still(340); if (!Now_()) { girl.Look = w.Hunter.Feet; w.Speak("“He said: you may have what stands at my door in the evening.” She laughs. “I thought he meant the broom.”", 360); }
        yield return Still(330); if (!Now_()) girl.Look = k.Feet; yield return Still(60 * 34);
        if (!Late())
        {
            bool free = Out(); foreach (var step in free ? MillHouse.Exchange(w, k) : MillHouse.Given(w, k)) { yield return () => Late() || step(); if (Late()) break; }
            if (!Late()) { Quietly(w, free ? "free" : "given"); yield break; }
        }
        if (n.Hand) w.Speak(Tale.Bride.Waits(w) ? "“You are not in this bargain,” it says. “Go home, hunter.”" : "“You are not in this bargain,” it says. “Go home, bride-hunter.”", 260);
        k.Eyes = null; k.Acts(null); if (!k.Hostile && k.Bows == 0) k.Go(KappaMood.Stalk); yield return () => k.Mood is not (KappaMood.Rise or KappaMood.Lurk); n.Left = k.Feet; n.Pick = k.Bows; if (k.Bows > 0) yield return () => k.Mood is not KappaMood.Bow; n.Left = k.Feet;
    }
    /// <summary>It has what it was promised, or something that also stood there. For everybody on the road this is a pond that has become quiet.</summary>
    private static void Quietly(ProjectGame w, string how)
    {
        var n = Of(w); var home = MillHouse.Of(w); w.Facts["mill.suzu"] = how; w.Friends++; if (how == "free" && n.Kappa is { } k) home.It = new(k.Motion, k.Feet, k.Ahead); w.Finish(Verdict.Settled); if (w.Fresh == "mill") w.FreshTicks = -420; if (how == "given") w.Speak("Two rings on the water, and then one.", 300);
    }

    private static IEnumerable<Func<bool>> Fight(ProjectGame w)
    {
        var n = Of(w); w.Hour = Math.Max(w.Hour, 20.05f); MillHouse.Night(w); var k = n.Kappa = new Kappa(w, 5 + w.Falls * 29); w.Foes.Add(k);
        int tries = (int.TryParse(w.Fact("mill.tries"), out int before) ? before : 0) + 1; w.Facts["mill.tries"] = $"{tries}"; k.Mercy = tries < 3 ? 0 : tries == 3 ? 2 : 3; k.Place(n.Left ?? Shallow, w.Hunter.Feet - (n.Left ?? Shallow), KappaMood.Stalk); if (n.Left != null && n.Pick > 0) { k.Bows = 1; k.Motion.Full = .04f; } n.Left = null;
        if (w.Dog.Mood != Dogs.Hurt) w.Dog.Go(Dogs.Fight); yield return () => k.Mood == KappaMood.Kneel; w.Dog.Go(Dogs.Sit);
        int t = 0; yield return () => ++t > 45; w.Speak(k.Insulted ? "“Do it. You cut a bowed neck once. The second time is easier.”" : "“I kept my word all summer,” it says. “What has he done with his?”", 420); n.Told = true;
        yield return () => false;
    }

    public override void Tick(ProjectGame w)
    {
        Tale.Frogs.Tick(w);
        var n = Of(w); if (w.Fact("hunt.mill") == "signs") Nose(w, n); if (n.Slips > 0) n.Slips--; if (n.Kappa is { } swims) Points(w, n, swims); if (w.Fact("hunt.mill") == "evening" && Far(w.Hunter.Feet, MillPond.Middle) > 75) { w.Facts["mill.dusk"] = ""; MillHouse.Forget(w); w.Open("signs"); return; }
        if (w.Hunter is { Seated: true, Wants: true } || w.Fact("hunt.mill") == "fight" && w.Hunter.Seated) (w.Hunter.Seated, w.Hunter.Low) = (false, 1.02f);
        if (n.Kappa is not { } k || MillHouse.Of(w).Girl is not { } girl) return;
        // As soon as blades are out she runs to the door. It is closed, and she stands there with both hands on it.
        if (!k.Hostile) return; var door = MillHouse.On(MillHouse.Middle, 4.15f); girl.Hurry = 2.5f; girl.Bow = 0; bool there = Far(girl.Feet, door) < .6f; girl.Goal = there ? null : MillHouse.In(girl.Feet).Z > 9 ? MillHouse.Clear is var c && Far(girl.Feet, c) < 1 || Far(girl.Feet, door) < Far(c, door) ? MillHouse.Corner : c : MillHouse.In(girl.Feet) is { Z: > 8.3f } ? MillHouse.Corner : door; girl.Look = there ? MillHouse.On(MillHouse.Middle, 3) : door;
    }

    /// <summary>Whoever has found nothing for a while sees the dog go ahead, sit down somewhere and wait there. It never says what lies before it.</summary>
    private static void Nose(ProjectGame w, Now n)
    {
        int found = Found(w); if (found != n.Had || w.Fact("mill.dusk") != "") { n.Had = found; n.Lost = 0; if (n.Nosed != "") w.Dog.Leave(); n.Nosed = ""; return; }
        if (found >= 4 || Far(w.Hunter.Feet, MillPond.Middle) > 48) return; n.Lost++;
        if (n.Nosed != "") { if (Waits(w, n) && n.Lost % 420 == 0) w.Cue("bark", w.Dog.Feet, .7f); return; }
        if (n.Lost < 60 * (found < 2 ? 45 : 75)) return; var next = Clues.Where(c => w.Fact("mill.sign." + c.Id) == "").MinBy(c => Far(Spot(c.X, c.Z), w.Hunter.Feet)); n.Nosed = next.Id; n.Lost = 0;
        var at = Spot(next.X, next.Z); w.Dog.Visit(at + Scale(Unit(Flat(w.Hunter.Feet - at)), 1.1f), at); w.Cue("whine", w.Dog.Feet, .6f);
    }
    /// <summary>While it swims, the dog follows it along the edge and points at it. So one knows where it will come out, if one minds the dog and not the water.</summary>
    private static void Points(ProjectGame w, Now n, Kappa k)
    {
        bool under = k.Mood == KappaMood.Under && k.Risen > .3f; if (!under || w.Dog.Mood == Dogs.Hurt) { if (n.Nosed == "kappa") { w.Dog.Leave(); w.Dog.Go(Dogs.Fight); n.Nosed = ""; } return; }
        n.Nosed = "kappa"; if (k.Ticks % 45 == 20) { var to = Flat(w.Hunter.Feet - k.Feet); w.Dog.Visit(k.Feet + Scale(Unit(to), Math.Min(2.2f, Length(to) * .7f)) + Scale(Right(Unit(to)), .8f), k.Feet); } if (k.Ticks % 130 == 75) w.Cue("bark", w.Dog.Feet, .8f);
    }
    /// <summary>It has come as near as posts and beams let it.</summary>
    private static bool Waits(ProjectGame w, Now n) { var c = Clues.First(c => c.Id == n.Nosed); return Far(w.Dog.Feet, Spot(c.X, c.Z)) < 3.2f; }
    private static Vector3 Spot(float x, float z) => Ground.On(MillPond.Middle + new Vector3(x, 0, z));
    /// <summary>The nearest sign that one has not looked at yet, and first those that speak of the kappa. The goal on the screen points there.</summary>
    internal static (string Look, Vector3 At)? Sign(ProjectGame w)
    {
        var left = Clues.Where(c => w.Fact("mill.sign." + c.Id) == "").ToArray(); if (left.Length == 0) return null; var c = left.OrderBy(c => c.Id is "slide" or "arrow" ? 1 : 0).ThenBy(c => Far(Spot(c.X, c.Z), w.Hunter.Feet)).First(); return (c.Look, Ground.On(MillPond.Middle + new Vector3(c.X, 0, c.Z), .5f));
    }
    /// <summary>The kappa of this contract, while there is one, and whether its name can still be thrown at it.</summary>
    internal static Kappa? Living(ProjectGame w) => Of(w).Kappa;
    internal static bool Calls(ProjectGame w) => Right_(w) && !Of(w).Thrown;
    /// <summary>Whether one may still ask it what it wants.</summary>
    internal static bool Answers(ProjectGame w) => Right_(w) && Of(w).Kappa is { Insulted: false };

    // ---------------------------------------------------------------- the hands

    /// <summary>From the middle of the pond: the gate through which the water should come, and a small grave under the trees. The spring lies above them, see DryBed.cs. From the prints over the spring to the grave one walks a hundred metres.</summary>
    internal static readonly Vector2 Sluice = new(-12.6f, -14.6f), Mound = new(-21, 15);
    /// <summary>Two things that are also true, and lead elsewhere: where the otter goes into the water, and an arrow that met something hard.</summary>
    internal static readonly Vector2 Slide = new(-8.6f, 5.6f), Arrow = new(9.2f, -9.4f);
    internal static Vector3 Wheel => Ground.On(MillPond.Middle + new Vector3(14.2f, 0, 9.2f), .8f);
    private static int Found(ProjectGame w) => Clues.Count(c => w.Fact("mill.sign." + c.Id) != "");
    private static readonly (string Id, float X, float Z, string Look, string Text)[] Clues =
    [
        ("steps", 9.6f, 3.4f, "Look at the mud", "Four toes."),
        ("wheel", 14.2f, 9.2f, "Look at the tally on the wheel post", "Forty bags in the seventh month."),
        ("sluice", Sluice.X, Sluice.Y, "Look into the channel", "Dry since the summer."),
        ("spring", DryBed.Spring.X, DryBed.Spring.Y, "Look into the hole", "Dug by hand, as deep as an arm."),
        ("slide", Slide.X, Slide.Y, "Look at the bank", "Smooth, and fish scales in it."),
        ("arrow", Arrow.X, Arrow.Y, "Look at the arrow", "The point is bent back."),
        ("gift", Mound.X, Mound.Y, "Look at what lies on the stone", "The cucumbers are bitten, the fish is whole.")
    ];
    // What one sees on the way. It cannot be written down, but it says how the thing wants to be met.
    private static readonly (string Id, Vector2 At, string Look, string Text)[] Seen =
    [
        ("ring", DryBed.Ring, "Look at the ring", "Two wrestled here. One had feet like a child."),
        ("halter", DryBed.Halter, "Look at the halter", "Bitten through. The horse went into the water.")
    ];
    private static readonly (string Id, string Name, string Called, string Book)[] Names =
    [
        ("kappa", "Kappa", "the child of the river", "It carries its strength as water in its head and is very polite."),
        ("kawauso", "Kawauso", "the river otter", "It walks upright under a straw hat, begs at doors and steals fish."),
        ("suiko", "Suiko", "the water tiger", "Arrows break on its scales. It never shows more than its knees, and it greets nobody.")
    ];

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        // At night he only speaks through the shutter.
        if (w.Fact("hunt.mill") == "asked" && !w.Souls.Any(s => s.Id == "miller" && s.Here)) yield return new("mill.knock", Door, "Knock at the shutter", g => { g.Cue("knock", Door, .8f); g.Speak(Miller(g) + " The shutter stays closed.", 330); });
        if (w.Fact("hunt.mill") == "dusk" && MillHouse.Of(w) is { Knocks: < 3 } home && Of(w).Kappa is { Hostile: false })
        {
            if (home.Girl is { } girl && home.Sunk <= 0) yield return new("mill.hand", girl.Feet + new Vector3(0, .80f, 0), "Take her hand", g => { Of(g).Hand = true; g.Cue("cloth", girl.Feet, .5f); }) { Reach = 2.2f };
            if (home.Since > 75 && MillHouse.In(w.Hunter.Feet).Z > 3.6f) yield return new("mill.knock", Door, "Knock at the shutter", g => MillHouse.Knock(g)) { Reach = 2.5f };
            if (home.Miller is { Sits: true } sits) yield return new("mill.shoulder", sits.Feet + new Vector3(0, .75f, 0), "Lay a hand on his shoulder", g => MillHouse.Knock(g, true)) { Reach = 2.4f };
        }
        if (Of(w).Slips <= 0 && Of(w).Kappa is { Second: true, Stopped: false } && w.Fact("hunt.mill") == "fight") yield return new("mill.wedge", Wheel, Of(w).Wedge switch { 0 => "Ram the wedge under the wheel", 1 => "Again", _ => "Once more" }, g =>
        {
            var n = Of(g); n.Slips = 75; g.Cue("wedge", Wheel, .8f + .2f * n.Wedge); g.Quake(Wheel, .3f); if (++n.Wedge >= 3) { n.Kappa?.Stop(); g.Cue("wheel-jam", Wheel, 1); } // Each blow takes a moment, and it does not wait.
        }) { Reach = 2.6f, Fights = true };
        if (w.Fact("hunt.mill") is not ("signs" or "evening")) yield break; var m = MillPond.Middle;
        foreach (var c in Seen) if (w.Fact("mill.saw." + c.Id) == "") yield return new("mill.saw." + c.Id, Spot(c.At.X, c.At.Y) + new Vector3(0, .5f, 0), c.Look, g => { g.Facts["mill.saw." + c.Id] = "1"; g.Tell(c.Text, 260); }) { Reach = 2.8f };
        foreach (var c in Clues) if (w.Fact("mill.sign." + c.Id) == "") yield return new("mill." + c.Id, Ground.On(m + new Vector3(c.X, 0, c.Z), .5f), c.Look, g => { g.Facts["mill.sign." + c.Id] = "1"; g.Tell(c.Text, 260); if (Found(g) == 2) g.Facts["mill.ink"] = "1"; g.Cue("brush", g.Hunter.Eyes, .4f); }) { Reach = 3.0f };
        if (w.Fact("mill.dusk") == "" && w.Fact("hunt.mill") == "signs") yield return new("mill.wait", Seat, "Sit down and wait for the dusk", g => { g.Facts["mill.dusk"] = "1"; var h = g.Hunter; h.Feet = h.FeetBefore = MillHouse.Log; h.Seated = true; h.Low = .84f; h.Face(MillHouse.Front); g.Cue("wood", h.Feet, .4f); }) { Reach = 2.6f };
    }
    private static Vector3 Door => MillHouse.Board;
    private static Vector3 Seat => MillHouse.Log + new Vector3(0, .4f, 0);

    /// <summary>The scroll shows what one has found. Two things make a name, one is only a guess, and one writes it oneself.</summary>
    public override Tale.Riddle? Riddle(ProjectGame w) => w.Fact("hunt.mill") is "asked" or "" ? null : new([.. Clues.Where(c => w.Fact("mill.sign." + c.Id) != "").Select(c => (c.Id, c.Id switch { "steps" => "Four toes", "gift" => "Not the fish", "wheel" => "Forty bags", "spring" => "It dug for water", "slide" => "Smooth, and scales", "arrow" => "Bent back", _ => "Long dry" }))], [.. Names.Select(n => (n.Name, n.Called, n.Book))], Array.FindIndex(Names, n => n.Id == w.Fact("mill.name")), Found(w) < 2 ? "One thing is not yet a name." : Of(w).Thrown ? "The ink is dry." : "", i => { w.Facts["mill.name"] = Names[i].Id; w.Reading = false; w.Cue("brush", w.Hunter.Eyes, .8f); });

    private static bool Right_(ProjectGame w) => w.Fact("mill.name") == "kappa";

    public override bool Hands(ProjectGame w, PlayerCommand input)
    {
        var n = Of(w); if (n.Kappa is not { } k) return false; bool Has(PlayerButtons b) => (input.Pressed & b) != 0;
        if (k.Hostile && Has(Use) && w.Fact("mill.name") != "" && !n.Thrown)
        {
            var to = k.Heart - w.Hunter.Eyes; if (Length(to) > 12 || Dot(Unit(to), w.Hunter.Sight) < .86f) return true; n.Thrown = true; w.Cue("paper", w.Hunter.Eyes, 1); k.Named(Right_(w)); if (!Right_(w)) w.Cue("burn", k.Heart, 1); return true;
        }
        if (k.Mood != KappaMood.Kneel) return false; if (k.Ticks < 90) return true;
        if ((input.Held & (Reload | Inventory)) != 0) { w.Bound += 1 / 75f; if (w.Bound >= 1) { w.Bound = 0; if (Right_(w)) End(w, Verdict.Bound); else w.Tell("The paper stays empty. That is not its name.", 160); } } else w.Bound = 0;
        if (Has(Interact) && Far(w.Hunter.Feet, k.Feet) < 4)
        {
            if (k.Insulted) w.Speak("“No more promises,” it says. “I bowed to you, and you cut.”", 260); else if (!Right_(w)) w.Tell("You ask what it wants. It does not answer to the name that you use.", 200); else End(w, Verdict.Settled);
        }
        return true;
    }
    public override bool Asks(ProjectGame w) => Of(w).Kappa is { Mood: KappaMood.Kneel, Ticks: >= 90 };
    public override bool Met(ProjectGame w, Foe foe, int part, float force, Vector3 at)
    {
        if (foe is not Kappa { Mood: KappaMood.Kneel } k) return false; if (k.Ticks > 90) End(w, Verdict.Killed); return true;
    }

    private static void End(ProjectGame w, Verdict verdict)
    {
        var k = Of(w).Kappa!; if (verdict == Verdict.Killed) { w.Bones++; w.Cue("flesh", k.Heart, 1.3f); } else if (verdict == Verdict.Bound) { w.Pictures++; w.Cue("bound", k.Heart, 1.2f); } else { w.Friends++; w.Cue("splash", k.Head, .8f); }
        w.Facts["mill.insulted"] = k.Insulted ? "1" : "0"; w.Finish(verdict);
        // The last picture stands until one has read it. Only then the scroll opens.
        if (w.Fresh == "mill") w.FreshTicks = -300;
        w.Speak(verdict switch
        {
            Verdict.Killed => "On the pier stand two small sandals, side by side. Behind you the wheel stops.",
            Verdict.Bound => "The ink runs, and in the ink it bows. Behind you the wheel stops.",
            _ => "You fill its head again with both hands. “Then I shall turn the wheel for her,” it says, “and he shall say thank you. Every evening.”"
        }, 480);
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>The pond is always there, with or without a contract. The view asks for it.</summary>
    public static void DrawPond(ProjectGame w, Canvas canvas) { if (canvas.Sees(MillPond.Middle, 26, 260)) PondPicture.Of(w).Draw(canvas, w, Of(w).Kappa); }

    public override void Draw(ProjectGame w, Canvas canvas)
    {
        // The papers, the bench, the gift and the prints are in Homes/Watermill.cs. The people and the door are in MillHousePicture.cs.
    }

    // ---------------------------------------------------------------- the pilot

    /// <summary>The name that this player believes in. The first word of a random row decides it, and skill.</summary>
    public override int Wants(ProjectGame w) => Math.Max(0, Of(w).Pick);
    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Wait > 0) n.Wait--; PlayerCommand Press(PlayerButtons b) { n.Wait = 24; return new(Held: b, Pressed: b); }
        PlayerCommand Look(Vector3 at, PlayerCommand c, double share = .16) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * share, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * share, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to, bool run = true)
        {
            if (++n.Stuck % 30 == 0) { bool still = Far(n.Was, h.Feet) < .30f; n.Was = h.Feet; if (still) n.Aside = (int)((40 + 90 * random.Value()) * (random.Chance(.5f) ? 1 : -1)); } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside); if (Math.Abs(n.Aside) > 40) return new(MoveX: side, MoveY: -.5);
            return Look(to with { Y = h.Eyes.Y - .35f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0, Held: run ? Sprint : None));
        }
        // The wheel, its trough and the hut stand in one line. From the pond one goes round their western end.
        Vector3 Round(string id, Vector3 at) { var clear = Isle.Of("mill").At + new Vector3(.5f, 0, 1.2f); return id == "mill.wheel" ? h.Feet.X < clear.X - .6f && h.Feet.Z < clear.Z - .6f ? clear : at : (id.StartsWith("mill.name", StringComparison.Ordinal) && h.Feet.Z < clear.Z - .5f) || at.X < clear.X && at.Z < clear.Z && h.Feet.X > clear.X + .5f ? clear : at; }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.9f ? Walk(Round(id, at), Far(at, h.Feet) > 4) : Look(at, w.Offer?.Id == id && n.Wait == 0 ? Press(Interact) : default);
        // It knows of nothing that it has not seen. It walks round the pond, looks about, goes to what it sees, and follows a dry bed or prints if it notices where they lead.
        PlayerCommand? Search()
        {
            foreach (var c in Clues)
            {
                if (w.Fact("mill.sign." + c.Id) != "") continue; var at = Ground.On(MillPond.Middle + new Vector3(c.X, 0, c.Z), .5f); float sees = c.Id switch { "gift" => 11, "sluice" or "spring" => 8, "steps" => 5.5f, _ => 5 } * (.6f + .5f * skill);
                if (n.Saw.Contains(c.Id)) return Use_("mill." + c.Id, at); if (Far(at, h.Feet) < sees && Dot(h.Sight, Unit(at - h.Eyes)) > .80f && random.Chance(.02f + .05f * skill)) n.Saw.Add(c.Id);
            }
            foreach (var c in Seen)
            {
                if (w.Fact("mill.saw." + c.Id) != "") continue; var at = Spot(c.At.X, c.At.Y) + new Vector3(0, .5f, 0);
                if (n.Saw.Contains(c.Id)) return Use_("mill.saw." + c.Id, at); if (Far(at, h.Feet) < 5 && Dot(h.Sight, Unit(at - h.Eyes)) > .80f && random.Chance(.02f + .05f * skill)) n.Saw.Add(c.Id);
            }
            // A dog that sits somewhere and barks is a sign too, for whoever minds his dog.
            if (n.Nosed != "" && Waits(w, n) && Far(w.Dog.Feet, h.Feet) < 45 && random.Chance(.002f + .006f * skill)) n.Saw.Add(n.Nosed);
            foreach (string id in (string[])["sluice", "spring"]) if (w.Fact("mill.sign." + id) != "" && n.Led.Add(id) && random.Value() < .35f + .65f * skill) { n.Trail = id == "sluice" ? [.. DryBed.Way.Reverse()] : [.. DryBed.Feet]; n.Leg = n.Since = 0; }
            if (n.Trail == null) { double from = Math.Atan2(h.Feet.Z - MillPond.Middle.Z, h.Feet.X - MillPond.Middle.X), way = random.Chance(.5f) ? 1 : -1; n.Trail = [.. Enumerable.Range(1, skill > .5f ? 8 : 6).Select(i => { var (s, c) = SinCos(from + way * i * Math.Tau / 8); return new Vector2(c * 13.5f, s * 13.5f); })]; n.Leg = n.Since = 0; }
            if (n.Leg >= n.Trail.Count) { if (Found(w) >= 2) return null; n.Trail = null; return default(PlayerCommand); }
            var goal = Ground.On(MillPond.Middle + new Vector3(n.Trail[n.Leg].X, 0, n.Trail[n.Leg].Y)); if (n.Glance > 0) { n.Glance--; return new(LookX: Math.Round(.022 * Math.Cos(n.Glance / 14.0), 5)); }
            if (Far(goal, h.Feet) < 1.6f || ++n.Since > 420) { n.Leg++; n.Since = 0; n.Glance = 70; }
            return Walk(goal, false);
        }
        switch (w.Fact("hunt.mill"))
        {
            case "asked": var miller = w.Souls.First(s => s.Id == "miller"); if (!miller.Here) return Use_("mill.knock", Door); return Use_("soul.miller", miller.Feet + new Vector3(0, 1.45f, 0));
            case "signs":
                if (n.Pick < 0) n.Pick = random.Value() < .3f + skill * .7f ? 0 : random.Chance(.5f) ? 1 : 2;
                if (w.Fact("mill.dusk") == "" && Search() is { } search) return search;
                if (w.Fact("mill.dusk") != "") return Look(MillPond.Middle, default, .03);
                if (w.Fact("mill.name") != Names[Wants(w)].Id) return n.Wait == 0 ? Press(Reload) : default;
                return Use_("mill.wait", Seat);
        }
        if (w.Fact("hunt.mill") == "evening") return Look(MillHouse.Front + new Vector3(0, 1.2f, 0), default, .03);
        if (n.Kappa is not { } k) return default; float far = Far(k.Feet, h.Feet);
        if (w.Fact("hunt.mill") == "dusk" && !k.Hostile && k.Mood is KappaMood.Lurk or KappaMood.Rise)
        {
            // Everybody hears the same three sentences. Some take her hand, some bow, some have seen the broom go in and knock, and some just stand there.
            if (n.Way < 0) n.Way = random.Value() is var v && v < .22f ? 0 : v < .44f ? 1 : v < .52f ? 2 : v < .60f + .30f * skill ? 3 : 4; bool heard = k.Mood == KappaMood.Rise && k.Ticks > 420; var home = MillHouse.Of(w);
            if (heard && home.Knocks < 3) switch (n.Way)
            {
                case 0 when home.Girl is { } girl: return Use_("mill.hand", girl.Feet + new Vector3(0, .80f, 0));
                case 1: bool faces = Dot(h.Ahead, Unit(Flat(k.Feet - h.Feet))) > .9f; return far > 6 ? Walk(k.Feet, false) : Look(faces ? h.Eyes + h.Ahead + new Vector3(0, -1.2f, 0) : k.Head, new(Held: faces ? Crouch : None), .2);
                case 2: return Walk(k.Feet, false);
                case 3: var before = MillHouse.On(MillHouse.Middle, 4.8f); return n.Leg < 100 && Far(h.Feet, MillHouse.Clear) > 1.2f && Far(h.Feet, before) > 6 ? Walk(MillHouse.Clear) : Far(h.Feet, before) > .9f ? Walk(before) : Look(Door, w.Offer?.Id == "mill.knock" && n.Wait == 0 ? Press(Interact) : default);
            }
            return home.Knocks >= 3 ? Look(k.Head, default, .05) : far > 5.5f && Far(h.Feet, Bank) > 3.8f ? Walk(Bank, Far(h.Feet, Bank) > 8) : Look(k.Head, default);
        }
        if (!k.Hostile && k.Mood != KappaMood.Kneel) return far > 5.5f && Far(h.Feet, Bank) > 3.4f ? Walk(Bank, Far(h.Feet, Bank) > 8) : Look(k.Head, default);
        if (k.Mood == KappaMood.Kneel)
        {
            if (n.Wish == Verdict.None) n.Wish = w.Wishes(random); var wish = Right_(w) && !(n.Wish == Verdict.Settled && k.Insulted) ? n.Wish : Verdict.Killed; if (k.Ticks < 240) return Look(k.Head, default, .06);
            if (far > (wish == Verdict.Killed ? 1.25f : 2.6f)) return Walk(k.Feet, false) with { Held = None }; return Look(k.Head, wish == Verdict.Bound ? new(Held: Reload) : n.Wait > 0 ? default : Press(wish == Verdict.Settled ? Interact : Fire));
        }
        if (h.Act == Act.Held) return n.Wait == 0 && random.Chance(.06f + .06f * skill) ? Press(Fire) : default;
        if (k.Mood != n.Last) { n.Last = k.Mood; n.Answer = random.Value() < skill ? 1 : random.Chance(.5f) ? 2 : 0; }
        PlayerCommand Swing(Vector3 at) => far > 1.35f ? Walk(k.Feet, far > 3.5f) with { } : Look(at, h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4 ? new(Held: Fire, Pressed: Fire) : new(MoveY: far > 1.0f ? .4 : 0), .25);
        int t = k.Ticks; bool good = n.Answer == 1;
        switch (k.Mood)
        {
            case KappaMood.Swipe: if (good && t is >= 17 and < 33) return Look(k.Head, new(Held: Aim), .3); return !good && n.Answer == 2 && t < 34 ? Look(k.Head, new(Held: Aim)) : Look(k.Head, default);
            case KappaMood.Reach: return good ? t is >= 28 and < 44 ? Look(k.Head, new(Held: Aim), .3) : Look(k.Head, default, .3) : Look(k.Head, new(MoveY: -.5));
            case KappaMood.Push: return t == 24 && n.Answer > 0 ? Look(k.Head, new(MoveX: 1, Held: Jump, Pressed: Jump)) : Look(k.Head, default);
            case KappaMood.Leap: return t == 38 && n.Answer > 0 ? Look(k.Head, new(MoveX: 1, Held: Jump, Pressed: Jump)) : Look(k.Head, default);
            case KappaMood.Flood: return Look(k.Head, new(MoveY: far < 8 ? -1 : 0));
            // In the water the breath does not come back. Who notices that goes to the knoll, to the bank under the lantern or over the rim, whichever is near, and stands there for a moment.
            case KappaMood.Under or KappaMood.Stalk or KappaMood.Nod when k.Risen > .3f && (n.Rests > 0 || (h.Winded || h.Guard < 25) && n.Answer == 1):
                if (n.Rests == 0) n.Rests = 400; if (--n.Rests == 0 || h.Guard > 75) { n.Rests = 0; break; }
                var middle = MillPond.Middle; var dry = new[] { Ground.On(MillPond.Knoll), Ground.On(middle + new Vector3(15.6f, 0, 12.4f)), Ground.On(middle + Scale(Unit(Flat(h.Feet - middle)), MillPond.Yard + 2.2f)) }.MinBy(p => Far(p, h.Feet)); return Far(dry, h.Feet) > .9f ? Walk(dry) : Look(k.Head, default);
            case KappaMood.Under or KappaMood.Stalk when k.Second && !k.Stopped:
                // The wheel runs backwards, and beside it the ground is dry. Who sees one of the two, uses it. Others stay in the water and wait.
                if (n.Plan < 0) n.Plan = random.Value() < .25f + .6f * skill ? random.Chance(.6f) ? 0 : 1 : 2;
                if (n.Plan == 0) return Use_("mill.wedge", Wheel);
                var rim = MillPond.Middle + Scale(Unit(Flat(h.Feet - MillPond.Middle)), MillPond.Yard + 2.5f); if (n.Plan == 1 && k.Mood == KappaMood.Under) return Far(rim, h.Feet) > .8f ? Walk(rim) : Look(k.Head, default);
                if (k.Mood == KappaMood.Under) return Look(k.Head, default, .10); break;
            case KappaMood.Bow when !k.Insulted && skill > .5f: return Look(k.Head, new(MoveY: far > 1.6f ? .5 : 0));
        }
        if (k.Open || k.Mood is KappaMood.Dip or KappaMood.Fetch or KappaMood.Crawl) return Swing(k.Heart);
        // It stands and watches. Greet it, if one knows its manners. Or call it by its name.
        if ((k.Mood == KappaMood.Stalk || k.Mood == KappaMood.Sumo && t < 45) && k.Bows < 2 && !k.Insulted && skill > .5f && far is > 2.2f and < 7) { bool turned = Dot(h.Ahead, Unit(Flat(k.Feet - h.Feet))) > .9f; var c = Look(turned ? h.Eyes + h.Ahead + new Vector3(0, -1.2f, 0) : k.Head, new(Held: turned ? Crouch : None), .2); return c; }
        if (k.Mood == KappaMood.Stalk && !n.Thrown && k.Bows >= 2 && far < 7 && w.Fact("mill.name") != "" && Dot(Unit(k.Heart - h.Eyes), h.Sight) > .93f) return Press(Use);
        if (w.Dog.Ready && far < 6 && k.Mood == KappaMood.Stalk && random.Chance(.02f)) return Press(Vault);
        if (k.Mood == KappaMood.Stalk && random.Chance(.05f)) n.Aside = 0; return far < 2.4f && k.Mood == KappaMood.Stalk && t % 60 < 30 ? Swing(k.Head) : Look(k.Head, new(MoveY: far > 3.6f ? .7 : far < 1.6f ? -.6 : 0));
    }
}
