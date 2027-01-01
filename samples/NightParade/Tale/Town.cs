using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>What one can do in the street of Momiji on any day: the board with contracts, the smith's stone, a bed until evening, and money.</summary>
internal static class Town
{
    /// <summary>Points of the street, in the measures of <see cref="Wake.On"/>: along it into the town, and to the right.</summary>
    public static Vector3 Board(float along = 0, float up = 1.45f) => Wake.On(13.3f + along, 4.295f, up);
    public static Vector3 Suma => Wake.On(2.6f, -4.1f);
    public static Vector3 Head => Wake.On(38.4f, -1.6f);
    public static Vector3 Tea => Wake.On(9.6f, 4.0f);
    public static Vector3 Smith => Wake.On(-27, -3.6f);
    /// <summary>Where one knocks.</summary>
    public static Vector3 Knock(bool suma) => Ground.On((suma ? Suma : Head) - Scale(Out(suma), .6f), 1.3f);
    /// <summary>The way out of the door of Granny Suma, or of the headman, whose house closes the street.</summary>
    public static Vector3 Out(bool suma) => suma ? Right(Wake.Along) : Scale(Wake.Along, -1);

    public static int Mon(ProjectGame w) => int.TryParse(w.Fact("mon"), out int m) ? m : 0;
    /// <summary>Coins come or go. One can owe, and somebody writes it under a table.</summary>
    public static void Pay(ProjectGame w, int mon) { w.Facts["mon"] = (Mon(w) + mon).ToString(); w.Cue("bell", w.Hunter.Eyes, .12f); }

    /// <summary>The strips on the board. Some are contracts, and some only wait.</summary>
    private static readonly (float X, float Up, string Text)[] Strips =
    [
        (-.62f, 1.62f, "“Is anybody left?” Rain has taken the rest, and most of the paper."),
        (-.36f, 1.30f, "“For the thing on the mountain, one hundred mon.” Somebody has drawn a neat line through it."),
        (.40f, 1.58f, "“Lost on the mountain road: one sandal, left. Jinbei.”"),
        (.66f, 1.28f, "“Who walks behind me on the mill road at night? I do not want to know. I want it to walk in front.”")
    ];

    private static bool Ended(ProjectGame w, string id) => w.Fact("hunt." + id) is "killed" or "bound" or "settled";
    /// <summary>Papers from the other side of the island. Each hangs on the nail that another one has left free, since the board is small and the miller nails deep.</summary>
    internal sealed record Paper(string Id, string Place, string Signs, float X, float Up, float Lean, string Text, string Says, string Note, Func<ProjectGame, bool> Free) { public bool Hangs(ProjectGame w) => !Quiet.Here(w) && w.Fact("paper." + Id) == "" && !Bride.Waits(w) && w.Fact("hunt.home") == "none" && Free(w); /* A contract of its own begins with the fact of its name. */ public bool Asks { get; init; } }
    /// <summary>A paper of the headman that hangs there and that nobody on the road has spoken of yet.</summary>
    internal static string? New(ProjectGame w) => Array.Find(Papers, p => p.Asks && p.Hangs(w) && w.Fact("told.board") != p.Id)?.Id;
    internal static readonly Paper[] Papers =
    [
        new("yunomori", "yunomori", "湯森", .02f, 1.36f, .02f, "Take it: “Yunomori, over the pass. Sixty mon, and no questions.”", "Below it stands, in the same careful hand: “Ask in the bath, by day. Shino.”", "“Sixty mon, and no questions. Ask in the bath, by day.”\nShino, on a paper", w => w.Fact("hunt.mill") is "killed" or "bound" or "settled" && w.Fact("hunt.water") == ""),
        new("orchard", "orchard", "常世", .15f, 1.21f, -.04f, "Take it: “Tokowa. One guard for the orchard, one night. Payment in fruit.”", "Somebody has written below it, much smaller: “It has not borne fruit for forty years.”", "“One guard for the orchard, one night. Payment in fruit.”\nA paper from Tokowa", w => w.Fact("otama") != "" && w.Fact("hunt.sarugami") == ""),
        new("amagaura", "amagaura", "海女浦", -.115f, 1.24f, .05f, "Take it: “Amagaura. Somebody to sit on the pier on a still night. Forty mon.”", "There is salt in the paper, and it crackles. Below the price stands: “Better somebody who hears badly.”", "“Somebody to sit on the pier on a still night. Better somebody who hears badly.”\nA paper from Amagaura", w => w.Fact("hunt.seat") == ""),
        // The small ones, which the headman writes himself. They share one nail.
        new("let", "", "空宿", .32f, 1.10f, -.02f, "Take it: “House to let. Dry, quiet, well situated. Somebody looks out of it. Twenty mon.”", "The seal is the headman's. Below it stands the way: behind the gardens, the last house.", "", w => w.Fact("let") == "" && Echo.Ended(w) >= 3 && w.Fact("parade.end") == "") { Asks = true },
        new("leaves", "", "木葉", .32f, 1.10f, .03f, "Take it: “Somebody buys charcoal and pays with leaves. Thirty mon.”", "It is signed with a thumb, black from coal. Below it stands: “At the stall on the road into the wood. I am always there.”", "", w => w.Fact("leaves") == "" && Ended(w, "let") && w.Fact("parade.end") == "") { Asks = true },
        // Whoever has not been in the silk house yet is sent there first, by the man who has bought it.
        new("reel", "silk", "絹", .32f, 1.10f, .02f, "Take it: “My new house is not empty. By night somebody reels silk in it. What hangs in the loft, you may keep.”", "It is written with a new brush on very good paper. Below it stands: “The silk house in the white valley. Mohei.”", "“By night somebody reels silk in it. What hangs in the loft, you may keep.”\nMohei, on a paper", w => w.Fact("silk") == "" && Ended(w, "leaves") && w.Fact("parade.end") == "") { Asks = true },
        new("count", "", "獣", .32f, 1.10f, -.03f, "Take it: “A rat in the loft. It has to stay in the back room. Sixty mon, half of it now.”", "It is written with a new brush on very good paper. Below it stands: “At the silk house in the white valley. It is mine now. Mohei.”", "", w => w.Fact("count") == "" && Ended(w, "leaves") && w.Fact("silk") != "" && w.Fact("silk.walked") != "" && w.Fact("parade.end") == "") { Asks = true },
    ];

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Running is Wake || Far(w.Hunter.Feet, Wake.On(5, 0)) > 50) yield break;
        foreach (var (x, up, text) in Strips) if (!Bride.Waits(w) || !text.Contains("Jinbei")) yield return new("board." + text.Length, Board(x, up), "Read", g => { g.Tell(text, 230); g.Cue("paper", Board(), .3f); }) { Reach = 2.2f };
        if (Again.Paper(w)) yield return new("again.paper", Board(-.16f, 1.62f), "Read", g => { g.Tell(Again.Text, 260); g.Cue("paper", Board(), .3f); }) { Reach = 2.2f };
        if (!Quiet.Here(w) && w.Fact("hunt.mill") is "" or "asked" && w.Fact("mill.terms") == "")
        {
            // The same paper, and two ways to take it. The price hangs on one word.
            yield return new("board.mill", Board(0, 1.50f), "Take it: “The mill pond. Dead, forty mon.”", g => { g.Facts["mill.terms"] = "dead"; g.Cue("paper", Board(), .9f); g.Tell("The same nail as in all the others.", 240); }) { Reach = 2.2f };
            yield return new("board.word", Board(.02f, 1.12f), "Strike out “dead”, write “quiet”", g => { g.Facts["mill.terms"] = "quiet"; g.Cue("brush", Board(), .9f); g.Tell("Behind you somebody reads along. “For quiet he pays twenty,” says the woman with the jug.", 260); }) { Reach = 2.2f };
        }
        // It hangs there as soon as the contract with the id "otama" can be played.
        if (!Quiet.Here(w) && w.Fact("otama") == "" && Hunt.Of("otama") != null) yield return new("board.face", Board(-.10f, 1.80f), "Take it: “A face at the windows. Thirty mon for a name.”", g => { g.Facts["otama"] = "asked"; g.Cue("paper", Board(), .9f); }) { Reach = 2.2f };
        foreach (var p in Papers) if (!Quiet.Here(w) && p.Hangs(w)) yield return new("board." + p.Id, Board(p.X, p.Up), p.Text, g => { g.Facts["paper." + p.Id] = "1"; if (p.Id == "orchard") g.Facts["orchard.asked"] = "1"; if (p.Asks) g.Facts[p.Id] = "asked"; g.Cue("paper", Board(), .9f); g.Tell(p.Says, 320); if (p.Place != "") Heard.Tell(g, p.Place, p.Note); }) { Reach = 2.2f };
        if (w.Fact("ground") == "" && w.Hour is > 5.5f and < 20) yield return new("smith.grind", Ground.On(Smith, .7f), Mon(w) >= 30 ? "Have the blade ground, thirty mon" : "The stone is wet. It costs thirty mon", g =>
        {
            if (Mon(g) < 30) { g.Speak("“Steel can wait,” says the smith. “It is better at it than we are.”", 220); return; }
            Pay(g, -30); g.Facts["ground"] = "1"; g.Hour += .5f; g.Cue("block", Smith, .5f); g.Speak("He holds it to his ear afterwards, and nods. “Now it says one thing at a time.”", 260);
        }) { Reach = 2.4f };
        if (w.Running == null && w.Hour is > 5.5f and < 18) yield return new("tea.bed", Homes.Loft.Pillow, "Sleep until the evening, five mon", g =>
        {
            bool owes = Mon(g) < 5; Pay(g, -5); g.Hour = 18.6f; g.Hunter.Health = 100; g.Facts["slept"] = "1"; g.Speak(owes ? "She writes it under the table, with chalk." : "A bowl for the dog was already there.", 260);
        }) { Reach = 2.4f };
    }

    /// <summary>What the miller pays when it is over. He pays for the word on the paper, and not for what one did.</summary>
    public static int Owed(ProjectGame w) => (w.Fact("mill.terms"), w.Fact("hunt.mill")) switch { ("quiet", _) => 20, (_, "killed") => 40, (_, "bound") => 20, _ => 0 };

    public static void Draw(ProjectGame w, Canvas canvas) { Lights.Draw(w, canvas); Lights.Stray(w, canvas); Bride.Draw(w, canvas); Parting.Picture(w, canvas); Evening.Stays(w, canvas); Remains.Draw(w, canvas); Tablet.Draw(w, canvas); Offering.Draw(w, canvas); Byway.Draw(w, canvas); Upstairs.Hang(w, canvas); if (w.Chapter == Chapter.Free) foreach (var g in Wake.Leaving(w)) WakePicture.Body(canvas, g, w); TownPicture.Draw(w, canvas); canvas.Late(); }
}

/// <summary>
/// The first bride comes home after forty-nine years, and nobody knows her face. She walks with the hunter as long as the hunter walks with her.
/// One can bring her to the comb maker, to the headman, or back up the road, or leave her standing in the street.
/// </summary>
internal sealed class Homecoming : Hunt
{
    public override string Id => "home";
    public override string Title => "Page one";
    public override Place Where => Isle.Of("momiji");
    public override Step[] Steps { get; } = [new("street", Street)];
    public override bool Ready(ProjectGame w) => w.Fact("hunt.wake") == "none" && w.Hour is > 5.4f and < 19.5f && Far(w.Hunter.Feet, Wake.On(14, 0)) < 26;

    internal sealed class Now { public Wake.Guest? Old, Other; public bool With, Shut, Arm, Open; public int Sits = -1, Knocks; public int Well, Wait, House, Pick = -1, Stuck, Aside, Ticks; public string Door = "", Asks = ""; public readonly HashSet<int> Shuts = []; public Vector3 Was; public readonly List<Vector3> Trail = []; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    internal static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public override void Clear(ProjectGame w) { base.Clear(w); Games.Remove(w); w.Facts.Remove("door.23"); w.Facts.Remove("door.31"); }

    private static IEnumerable<Func<bool>> Street(ProjectGame w)
    {
        var n = Of(w); var old = n.Old = new("oyuki", 0, 0, false); old.Feet = old.Before = Wake.Leaving(w).FirstOrDefault(g => g.Id == "oyuki")?.Feet ?? Wake.Alone; Wake.Leaving(w).RemoveAll(g => g.Id == "oyuki"); if (Far(old.Feet, Wake.Alone) > .6f) old.Goal = Wake.Alone; old.Look = Wake.On(0, 0); old.Ahead = Unit(Flat(old.Look - old.Feet)); int t = 0;
        yield return () => n.With; n.Trail.Clear(); w.Facts["met.oyuki"] = "1"; w.Speak("“They paid me with a comb,” she says. “Where does one go with a comb?”", 280);
        // On the way she says one thing. It depends on how the night ended.
        yield return () => n.Door != "" || ++t > 420 && Far(old.Feet, w.Hunter.Feet) < 5;
        if (n.Door == "") w.Speak(w.Fact("hunt.ape") switch { "killed" => "“It never understood the one with the two monks,” she says. “It laughed all the same.”", "bound" => "“Is it warm in there?” she asks. “It was always cold in the mornings.”", _ => "“Tonight it sits at the edge of the wood,” she says, “and pretends that it does not wait.”" }, 320);
        yield return () => n.Door != "" || Wake.Along is var u && Dot(w.Hunter.Feet - Wake.On(0, 0), u) < -20 && Dot(old.Feet - Wake.On(0, 0), u) < -16 || Far(old.Feet, w.Hunter.Feet) > 30;
        if (n.Door == "")
        {
            bool road = Far(old.Feet, w.Hunter.Feet) <= 30; n.With = false; w.Facts["oyuki.home"] = road ? "den" : "street";
            if (road) { old.Goal = null; old.Look = w.Hunter.Feet; w.Speak("“Yes,” she says. “I thought so too.” She walks on alone, and not slowly.", 330); old.Goal = Wake.Lantern; t = 0; yield return () => ++t > 900 || Far(old.Feet, w.Hunter.Feet) > 25; }
            w.Finish(Verdict.None); yield break;
        }
        n.With = false; bool friend = n.Door == "suma"; var door = friend ? Town.Suma : Town.Head; var street = Town.Out(friend); old.Goal = Ground.On(door + Scale(street, 1.3f)); old.Look = door;
        t = 0; yield return () => ++t > 130; var o = n.Other = new(friend ? "suma" : "tadasuke", 0, 0, false); o.Feet = o.Before = door; o.Ahead = street; o.Look = old.Feet; string leaf = friend ? "door.23" : "door.31"; w.Facts[leaf] = "open"; w.Cue("door", door, .7f);
        if (friend)
        {
            // Two old women look at each other. Then the door closes, and what comes after that needs its time.
            t = 0; yield return () => { o.Look = old.Feet; return ++t > 180; }; n.Other = null; n.Shut = true; w.Facts.Remove(leaf); w.Cue("door", door, 1); t = 0; int late = 0; yield return () => { if (++t == 150) w.Cue("drawer", door, 1); if (n.Knocks == 2) late++; return t > 480 || late > 50; };
            n.Shut = false; w.Facts[leaf] = "open"; n.Other = o; w.Cue("door", door, .6f); t = 0; yield return () => ++t > 80; n.Open = true; w.Speak("“You are late,” says Granny Suma.", 260); t = 0; yield return () => ++t > 240 || n.Arm && t > 110; n.Arm = true; old.Goal = door; t = 0; yield return () => ++t > 120; n.Old = n.Other = null; w.Facts.Remove(leaf); w.Cue("door", door, .6f);
            w.Facts["oyuki.home"] = "suma"; t = 0; yield return () => ++t > 300; if (Far(w.Hunter.Feet, door) < 9) w.Cue("old-laugh", door, .8f);
        }
        else
        {
            t = 0; yield return () => ++t > 60; w.Speak("“And who is this?” asks the headman.", 200); t = 0; yield return () => ++t > 250; w.Speak("“Page one,” says Oyuki.", 220);
            t = 0; yield return () => ++t > 260; n.Other = null; t = 0; yield return () => { if (++t is 60 or 135 or 235) w.Cue("page", door, t == 60 ? 1 : t == 135 ? .9f : .8f); return t > 360; }; n.Other = o; t = 0; yield return () => ++t > 70;
            w.Speak("He steps aside. It takes him a while.", 330); t = 0; yield return () => ++t > 300; old.Goal = door; t = 0; yield return () => ++t > 130; n.Old = n.Other = null; w.Facts.Remove(leaf); w.Cue("door", door, .5f); w.Facts["oyuki.home"] = "headman";
        }
        if (n.Sits >= 0) w.Dog.Leave(); t = 0; yield return () => ++t > 120; w.Finish(Verdict.None);
    }

    public override void Tick(ProjectGame w)
    {
        var n = Of(w); n.Ticks++; Answer(w, n); if (n.Old is not { } old) return;
        // Between two doors she looks at a place where nothing is.
        if (n.With && n.Door == "" && n.Shuts.Count > 0 && n.Wait == 0 && w.VoiceTicks == 0 && Far(old.Feet, w.Hunter.Feet) < 14 && ++n.Well == 240) w.Speak("“There was a well here,” she says.", 230);
        if (n.With)
        {
            // She walks where the hunter walked. So no corner of a house can come between them.
            var trail = n.Trail; if (trail.Count == 0 || Far(trail[^1], w.Hunter.Feet) > .7f) trail.Add(w.Hunter.Feet);
            while (trail.Count > 1 && Far(trail[0], old.Feet) < .6f) trail.RemoveAt(0);
            old.Look = w.Hunter.Feet; old.Goal = Far(old.Feet, w.Hunter.Feet) > 2.3f ? trail[0] : null;
        }
        // The dog sits down against her, and she bends to it until the door is open.
        if (n.Sits >= 0 && !n.Arm) { var side = old.Feet + Scale(Right(old.Ahead), .62f); w.Dog.Visit(side, old.Feet, n.Sits > 50); if (w.Dog.Visits) n.Sits++; old.Bow += ((n.Sits > 40 && !n.Open ? .42f : 0) - old.Bow) * .05f; if (n.Sits > 40 && !n.Open) old.Look = w.Dog.Feet; } else if (n.Sits >= 0) { old.Bow *= .94f; w.Dog.Leave(); }
        old.Tick(); if (n.With && Far(old.Feet, w.Hunter.Feet) > 4) old.Feet = Ground.Walk(old.Feet, Scale(old.Ahead, .8f / 60), .22f); n.Other?.Tick();
    }

    public override IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (n.Old is not { } old) yield break;
        // At the door the hands have something to do, and whoever does it need not wait as long.
        if (n.Door != "")
        {
            if (n.Sits < 0 && !n.Open && w.Dog.Mood is not Hounds.Dogs.Away && Far(w.Dog.Feet, w.Hunter.Feet) < 14) yield return new("home.dog", old.Feet + new Vector3(0, 1.0f, 0), "Send the dog to her side", g => { Of(g).Sits = 0; g.Cue("pant", g.Dog.Feet, .5f); }) { Reach = 3.2f };
            else if (n.Shut && n.Knocks < 2) yield return new("home.again", Town.Knock(true), n.Knocks == 0 ? "Knock once more" : "Knock again, and louder", g => { Of(g).Knocks++; g.Cue("knock", Town.Suma, Of(g).Knocks == 1 ? .8f : 1.3f); }) { Reach = 3.0f };
            else if (n.Open && !n.Arm) yield return new("home.arm", old.Feet + new Vector3(0, 1.0f, 0), "Hold out your arm to her for the step", g => { Of(g).Arm = true; g.Cue("cloth", g.Hunter.Eyes, .6f); g.Cue("arm-out", old.Feet + new Vector3(0, 1, 0), .8f); }) { Reach = 3.0f };
            yield break;
        }
        if (!n.With) { yield return new("home.with", old.Feet + new Vector3(0, 1.35f, 0), "Walk with her", g => Of(g).With = true) { Reach = 2.8f }; yield break; }
        if (n.Wait > 0) yield break;
        foreach (var (house, _) in Voices) if (!n.Shuts.Contains(house) && Homes.Momiji.Doors.FirstOrDefault(d => d.House == house) is { House: > 0 } d && Far(old.Feet, d.At) < 6) yield return new("home.door." + house, d.At + new Vector3(0, 1.3f, 0) - Scale(d.Out, .2f), "Knock for her", g => { var m = Of(g); m.Shuts.Add(house); m.House = house; m.Wait = 300; g.Cue("knock", d.At + new Vector3(0, 1.3f, 0), .9f); }) { Reach = 2.6f };
        if (Far(old.Feet, Town.Suma) < 5) yield return new("home.suma", Town.Knock(true), "Knock for her", g => Knock(g, "suma")) { Reach = 2.6f };
        if (Far(old.Feet, Town.Head) < 5) yield return new("home.head", Town.Knock(false), "Knock for her", g => Knock(g, "head")) { Reach = 2.6f };
    }
    /// <summary>What comes through a gap as wide as a hand. Behind the last of these doors nobody says anything.</summary>
    private static readonly (int House, string Text)[] Voices =
    [
        (15, "“Upstairs is let,” says the woman with the jug. “To the hunter.”"), (14, "“The soup is finished.”"), (24, "“Mother says that we are not at home.”"),
        (22, "“My grandfather may have known you,” says the dyer. “He would have shut the door as well.”"), (13, "“We gave the paper. Nobody gives the paper and a bed.”"), (11, "“Is the hunter with you? ... Then no.”"), (25, "")
    ];
    /// <summary>The gap in the door from which this is said, for whoever wants to hear it from there.</summary>
    internal static Vector3? Behind(ProjectGame w, string text) => Voices.FirstOrDefault(v => v.Text == text) is { House: > 0, Text.Length: > 0 } v && Homes.Momiji.Doors.FirstOrDefault(d => d.House == v.House) is { House: > 0 } d ? d.At + new Vector3(0, 1.2f, 0) - Scale(d.Out, .3f) : null;

    private static void Answer(ProjectGame w, Now n)
    {
        if (n.Door == "" && n.Shuts.Count >= 3 && n.Wait == 0 && n.With && n.Old is { } old && Far(old.Feet, Town.Suma) < 14) { n.Door = "suma"; return; }
        if (n.Wait == 0) return; n.Wait--; int house = n.House; if (Homes.Momiji.Doors.FirstOrDefault(d => d.House == house) is not { House: > 0 } door) return; string text = Voices.First(v => v.House == house).Text;
        if (n.Wait == 240) { if (text == "") { w.Cue("wood", door.At, .9f); n.Wait = 90; } else { w.Cue("door", door.At, .5f); w.Facts["door." + house] = "ajar"; } } if (n.Wait == 215) w.Speak(text, 200); if (n.Wait == 20 && text != "") { w.Cue("door", door.At, .9f); w.Facts.Remove("door." + house); }
    }
    private static void Knock(ProjectGame w, string door) { Of(w).Door = door; w.Cue("knock", door == "suma" ? Town.Suma : Town.Head, .9f); }

    public override void Draw(ProjectGame w, Canvas canvas) { var n = Of(w);  if (n.Old is { } a) WakePicture.Body(canvas, a, w); if (n.Other is { } b) WakePicture.Body(canvas, b, w); }

    public override PlayerCommand Guide(ProjectGame w, SeededRandom random, float skill)
    {
        var n = Of(w); var h = w.Hunter; if (n.Pick < 0) n.Pick = random.Value() is var v && v < .45f ? 0 : v < .8f ? 1 : 2;
        PlayerCommand Look(Vector3 at, PlayerCommand c) { var to = at - h.Eyes; double yaw = Math.Atan2(-to.X, -to.Z), pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); return c with { LookX = -Math.Clamp(Math.IEEERemainder(yaw - h.Yaw, Math.Tau) * .16, -.12, .12), LookY = Math.Clamp((pitch - h.Pitch) * .16, -.12, .12) }; }
        PlayerCommand Walk(Vector3 to)
        {
            n.Stuck = Far(n.Was, h.Feet) < .012f ? n.Stuck + 1 : Math.Max(0, n.Stuck - 1); n.Was = h.Feet; if (n.Stuck > 25) { n.Stuck = 0; n.Aside = random.Chance(.5f) ? 40 : -40; } double side = Math.Sign(n.Aside); n.Aside -= Math.Sign(n.Aside);
            return Look(to with { Y = h.Eyes.Y - .3f }, new(MoveX: side, MoveY: Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f ? 1 : 0));
        }
        PlayerCommand Use_(string id, Vector3 at) => Far(at, h.Feet) > 1.9f ? Walk(at) : Look(at, w.Offer?.Id == id && w.Tick % 24 == 0 ? new(Held: Interact, Pressed: Interact) : default);
        if (n.Old is not { } old || n.Door != "") return default; if (!n.With) return Use_("home.with", old.Feet + new Vector3(0, 1.35f, 0));
        if (Far(old.Feet, h.Feet) > 6) return default; if (n.Wait > 0) return default; if (n.Pick < 2 && n.Shuts.Count < (skill < .5f ? 3 : 2) && Homes.Momiji.Doors.Where(d => !n.Shuts.Contains(d.House) && Voices.Any(v => v.House == d.House)).OrderBy(d => Far(d.At, h.Feet)).FirstOrDefault() is { House: > 0 } near && Far(near.At, Wake.On(6, 0)) < 24) return Use_("home.door." + near.House, near.At + new Vector3(0, 1.3f, 0) - Scale(near.Out, .2f)); return n.Pick switch { 0 => Use_("home.suma", Town.Knock(true)), 1 => Use_("home.head", Town.Knock(false)), _ => Walk(Wake.On(-26, 0)) };
    }
}

/// <summary>Homes builds the board under the eave of the teahouse and the old strips on it. The papers that somebody can take away hang in the gap between them.</summary>
internal static class TownPicture
{
    private static Mesh Sign(char c) => _ink.TryGetValue(c, out var made) ? made : _ink[c] = Solid.Text(c.ToString(), Assets.Load(typeof(ProjectGame).Assembly).Font("brush"), .078f, .0006f, true, 1).With(new PbrMaterial(new(.012f, .010f, .009f, 1), 0, .8f));
    private static Mesh? _paper, _nail; private static readonly Dictionary<char, Mesh> _ink = [];
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (w.Chapter != Chapter.Free || !canvas.Sees(Town.Board(), 2, 90)) return;
        if (Bride.Waits(w) && w.Fact("ape.terms") == "" || Again.Paper(w)) Hang(-.16f, 1.62f, .04f, "水車"); if (Quiet.Here(w)) return; if (w.Fact("mill.terms") == "" && w.Fact("hunt.mill") is "" or "asked") Hang(.02f, 1.36f, .03f, "水車"); if (w.Fact("otama") == "" && Hunt.Of("otama") != null) Hang(.22f, 1.40f, -.05f, "");
        foreach (var p in Town.Papers) if (p.Hangs(w)) Hang(p.X, p.Up, p.Lean, p.Signs);
        void Hang(float x, float up, float lean, string signs)
        {
            _paper ??= Matter.Dress(Solid.RoundedBox(new(.150f, .34f, .0016f), .0005f, 1).Mesh, Matter.Of("washi", new Wear(.15f, .3f) { Tint = new(.95f, .88f, .70f, .9f) })); _nail ??= Matter.Dress(Solid.Sphere(.006f, 10, 8).Mesh, Matter.Of("castiron", new Wear(.6f, .5f)));
            var u = Wake.Along; float turn = MathF.Atan2(-u.Z, u.X), sway = lean + .010f * MathF.Sin(canvas.Time * 1.9f + x * 20); var at = Matrix4x4.CreateRotationZ(sway) * Matrix4x4.CreateTranslation(0, 0, -.010f) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(Town.Board(x, up)); void Put(Mesh mesh, Matrix4x4 local) => canvas.Scene.Batches.Add(new(mesh, [new(local * at, Vector4.One)]));
            Put(_paper, Matrix4x4.Identity); Put(_nail, Matrix4x4.CreateTranslation(0, .155f, -.003f)); /* From further away than this the writing is smaller than a stroke of the brush. */ if (!canvas.Sees(Town.Board(), 2, 24)) return; for (int i = 0; i < signs.Length; i++) Put(Sign(signs[i]), Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateTranslation(0, .065f - .076f * i, -.0014f));
            // The headman has put his seal on what is his. What comes from outside hangs there without one.
            if (signs is "水車" or "空宿" or "") foreach (var part in Mountain.Gate.Stamp) Put(part, Matrix4x4.CreateTranslation(-.042f, -.132f, -.0014f));
        }
    }
}
