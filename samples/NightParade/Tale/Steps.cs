using System.Numerics;
using MantisProject.Coast;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>The steps of the stories that belong to this folder, and of those whose owner has not written theirs yet: what one does next, and where. See <see cref="Goals"/>.</summary>
internal static class Steps
{
    internal static Vector3 Bench => Homes.Momiji.On(13.4f, -2.35f, .5f);

    internal static Goal? Next(ProjectGame w, string id) => id switch
    {
        "ape" => Ape(w), "wake" => Wakes(w), "home" => Street(w), "suzu" => Basket_(w), "night" => Bed(w), "roads" => Roads(w), "bath" => Bath(w), "seat" => Seats(w), "parade" => Row(w), "hermit" => Hut(w), "board" => Board(w),
        "satori" => Fire(w), "tengu" => Mats(w), "sarugami" => Chest(w), "helm" or "broom" or "pail" => (w.Running as Morning)?.Next(w), "temple" => Temple(w), "ladle" => Ladle(w), _ => null
    };

    // ---------------------------------------------------------------- helpers

    private static Goal? Hand(ProjectGame w, IEnumerable<Handle> all, string id, string? say = null, string person = "", string plain = "") =>
        all.FirstOrDefault(x => x.Id == id && x.When?.Invoke(w) != false) is { } h ? new(id, "[look] " + (say ?? h.Text), h.At) { Near = true, Person = person, Plain = plain } : null;
    private static Goal At(string id, string say, Vector3? at, string plain = "") => new(id, say, at) { Near = true, Plain = plain };

    // ---------------------------------------------------------------- the first hunt

    private static Goal? Ape(ProjectGame w)
    {
        var ape = w.Ape; var h = w.Hunter;
        switch (w.Chapter)
        {
            case Chapter.Litter: return w.MayStab ? At("ape.stab", "[fire] Stab it below the jaw, now", ape.Head - new Vector3(0, .27f, 0)) : At("ape.still", "Sit still and look at it through the slats", null, "Do nothing. It comes to the front and looks in. When it holds still, press [fire]");
            case Chapter.Clearing or Chapter.Ambush: return Fight(w, "Drive it off");
            case Chapter.Trail:
                if (w.Camped && w.Named < 0) return At("ape.name", "[scroll] Open the scroll and write down what it is", null, "[scroll] opens the scroll. Go to the name that fits what you have found and press [look]");
                var next = w.Trail.Signs.FirstOrDefault(s => !s.Read && s.Spoken && s != w.Trail.Trick && Valley.Near(s.From ?? s.At).Along > w.Trail.Reached - 14);
                if (next == null) return new("ape.den", "Follow the trail to its den", Far(h.Feet, Valley.Den) < 30 ? Valley.Den : w.Trail.Toward(h.Feet, Valley.Den)) { Near = true };
                bool close = Far(next.At, h.Feet) < 9; return new("ape.sign" + w.Trail.Signs.IndexOf(next), close ? next == w.Trail.Camp ? "[look] Search the camp" : "[look] Look at what it left here" : "Follow its trail, the dog runs ahead", close ? next.At + new Vector3(0, .4f, 0) : w.Trail.Step(h.Feet, next)) { Near = true, Plain = "[dog] sends the dog on the trail. Go where the mark is" };
            case Chapter.Den:
                if (ape.Mood == Mood.Rest) return w.Carried > 0 && w.Ropes.Count == 0 && Far(h.Feet, ape.Feet) < 16 ? At("ape.rope", "[rope] Lay the bell rope on the ground before it wakes", ape.Feet) : At("ape.creep", "[low] Creep up to it and strike while it sleeps [fire]", ape.Heart);
                return Fight(w, "Fight it until it goes down");
            case Chapter.Judge: return Far(h.Feet, ape.Feet) > 3.6f ? At("ape.judge", "Go to it and decide how this ends", ape.Heart) : null;
        }
        return null;
    }
    private static readonly string[] Often = ["", "", "", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine"];
    private static Goal Fight(ProjectGame w, string before)
    {
        var ape = w.Ape; bool up = ape.Mood is Mood.Perch or Mood.Climb && ape.Lift > .8f;
        // In its den it can go up into the dark, and then neither blade nor guard helps. On the ground one turns the one arm, goes out of the way of two, and cuts what stands open.
        if (w.Chapter == Chapter.Den && w.Hunter.Act != Act.Held)
        {
            if (up && !w.Fire) return At("ape.fight", "[look] It is up in the dark. Hold: light the fire", Ground.On(ProjectGame.Embers, .3f));
            if (up && w.Dog.Mood == Hounds.Dogs.Taken && ape.Prey is { } dog) return At("ape.fight", "[dog] It has your dog. Go below it and call", dog);
            bool paper = w.Charms > 0 && w.Named >= 0 && w.Paper is null or { Gone: true };
            if (up) return At("ape.fight", paper ? "[charm] Throw the paper with its name, that brings it down" : "[guard] Turn its stone back, that brings it down", ape.Head);
            // Said until the first one has flown. After that somebody knows it, and a line that changes with every blow is read by nobody.
            if (paper && w.Charms >= 3 && !ape.Calmed) return At("ape.fight", "[charm] Throw the paper with its name at it", ape.Heart);
        }
        // Cornered it asks for the three tricks one after the other, and nothing else brings it down.
        if (!up && ape.Calmed && !ape.Finished && w.Hunter.Act != Act.Held) return At("ape.fight" + ape.Asked, ape.Asked switch { 0 => "It asks with one arm. [guard] Turn it away", 1 => "It asks with both arms. [step] Step aside", 2 => "It opens its arms. [thrust] Thrust into them, before they close", _ => "Its last blow. [guard] Turn it away, and [fire] strike at once" }, ape.Heart, "Cuts between its questions hurt it, and do not end it");
        if (!up && w.Hunter.Act != Act.Held) return At("ape.fight", "[guard] One arm: turn it away. [step] Both arms: step aside. [fire] Then cut", ape.Heart, "[fire] Cut it when it has missed you. [dog] The dog holds it for you");
        // Up in the trees between the false trail and the den: the dog listens, sooner when you stand still, and only what it has found has a mark (GoalMark shows this one in the middle of the picture too).
        if (up && w.Chapter == Chapter.Ambush) 
        {
            // It is the same twice over until it comes down, so the line says how far one is with it.
            int left = Great.Ape.Finds - ape.Found; string more = left switch { <= 1 => "Once more and it comes down", 2 => "Twice more and it comes down", _ => $"{Often[Math.Min(left, 9)]} more times and it comes down" };
            return w.Dog.Knows ? At("ape.above", left <= 1 ? "The dog has found it. Keep your eyes on it. Now it comes down: [step] step aside" : ape.Found == 0 ? "The dog has found it. Keep your eyes on it until it runs" : $"Keep your eyes on it until it runs. {more}", ape.Head, "Seen, it runs to another tree. When the branch breaks it comes down: [step] step aside")
                : At("ape.above", ape.Found == 0 ? "It is above you. Stand still, so that the dog can hear it" : $"It has run on. Stand still again. {more}", null, "While you walk, the dog hears your steps and not the tree");
        }
        return At("ape.fight", up ? "It is above you. Look where the dog looks" : w.Hunter.Act == Act.Held ? "[fire] Stab, again and again, or it crushes you" : before, up ? ape.Head : ape.Heart, "[step] Step aside when both arms come down. [dog] The dog holds it for you");
    }

    // ---------------------------------------------------------------- the first day in Momiji

    private static Goal? Wakes(ProjectGame w)
    {
        var n = Wake.Of(w); var all = Hunt.Of("wake")!.Handles(w).ToArray(); var town = Wake.On(0, 0);
        if (w.Fact("hunt.wake") == "road") return n.Answer == "" && w.Fact("wake.told") == "" && n.Chiyo is { } girl ? At("wake.chiyo", n.Asked ? "Give the girl an answer" : "Go to the girl with the lantern", girl.Feet + new Vector3(0, 1.3f, 0)) : new("wake.down", "Go on down to Momiji", town) { Place = "momiji" };
        if (Far(w.Hunter.Feet, town) > 22) return new("wake.town", "Go to the tables in the street of Momiji", town) { Place = "momiji" };
        if (n.Asking >= 0 && n.Left > 0) { if (all.Where(x => x.Id.StartsWith("wake.ask.")).MinBy(x => Far(x.At, w.Hunter.Feet)) is { } ask) return new("wake.ask", "[look] " + ask.Text, ask.At) { Near = true, Person = ask.Id[9..], Plain = "Ask as many of them as you like. Then walk away down the street" }; }
        if (n.Asking >= 0) return new("wake.leave", "Go on down the street", Wake.On(20, 0)) { Near = true };
        if (n.Quiet >= 0) return At("wake.hear", "Listen to them", n.Guests.FirstOrDefault(g => g.Id == "tadasuke")?.Feet + new Vector3(0, 1.4f, 0));
        return n.Ate < 0 && Hand(w, all, "wake.eat") is { } eat ? eat : Hand(w, all, "wake.name", "Write your name on the board of the dead", plain: "[look] at the board, then choose your name and press [look] again") ?? Hand(w, all, "wake.headman", person: "tadasuke") ?? Hand(w, all, "wake.board") ?? At("wake.hear", "Listen to them", town);
    }

    private static Goal? Street(ProjectGame w)
    {
        var all = Hunt.Of("home")!.Handles(w).ToArray(); var n = Homecoming.Of(w); if (Hand(w, all, "home.with", "Walk with the old woman", "oyuki") is { } with) return with;
        if (n.Door != "") foreach (string hand in (string[])["home.dog", "home.again", "home.arm"]) if (Hand(w, all, hand, person: hand == "home.again" ? "" : "oyuki") is { } does) return does;
        if (n.Door != "" || n.Old == null) return At("home.wait", "Stay with her at the door", (n.Door == "head" ? Town.Head : Town.Suma) + new Vector3(0, 1.3f, 0));
        return Hand(w, all, "home.suma", "Knock for her at Granny Suma’s door") ?? new("home.suma", "Lead her to Granny Suma’s door and knock [look]", Town.Knock(true)) { Near = true, Plain = "She walks behind you. Wait for her at the door" };
    }

    private static Goal? Basket_(ProjectGame w)
    {
        var n = Basket.Of(w); if (n.Girl is not { } girl) return null; var all = Hunt.Of("suzu")!.Handles(w).ToArray();
        if (!n.Mine && !n.Hers) return Far(girl.Feet, w.Hunter.Feet) > 40 ? null : Hand(w, all, "suzu.carry", "Carry the basket for the girl", "suzu");
        if (n.Hers) return null; if (all.FirstOrDefault(x => x.Id.StartsWith("suzu.lost.")) is { } lost && Far(lost.At, w.Hunter.Feet) < 12) return new(lost.Id, "[look] Pick up what fell out of the basket", lost.At) { Near = true };
        return Hand(w, all, "suzu.give", "Give the basket back to her", "suzu") ?? new("suzu.walk", "Walk with the girl to the mill", Far(girl.Feet, w.Hunter.Feet) > 7 || girl.Goal is not { } on ? girl.Feet : on) { Near = true };
    }

    /// <summary>Up the stair of the Maple Rest, into the room, and to sleep. By day one can sleep there too, until the evening.</summary>
    internal static Goal? Bed(ProjectGame w)
    {
        var h = w.Hunter; string step = w.Fact("hunt.night"); var loft = Homes.Loft.Pillow; bool up = h.Feet.Y > Homes.Loft.Middle.Y - .5f && Far(h.Feet, Homes.Loft.Middle) < 4, stair = h.Feet.Y > Homes.Loft.Foot.Y + .4f && Far(h.Feet, Homes.Loft.Foot) < 7;
        if (step is "stair" or "room" or "night" && w.Running is Upstairs && up)
        {
            var all = Hunt.Of("night")!.Handles(w).ToArray(); if (step == "night") return Hand(w, all, "night.open", "Open the door to who knocks") ?? Hand(w, all, "night.bed", "Lie down again") ?? (h.Seated ? At("night.still", "Lie still and listen", null) : null);
            return Hand(w, all, "night.water", "Give the dog water") ?? Hand(w, all, "night.scroll") ?? Hand(w, all, "night.bed", "Lie down and sleep") ?? At("night.in", "Go into the room", loft);
        }
        bool day = w.Hour is > 5.5f and < 18; string say = day ? "Go up to your room above the teahouse in Momiji and sleep until the evening" : "Go up to your room above the teahouse in Momiji and sleep";
        // The room begins behind its door. On the landing the line is still the one from below, so that it does not change with every step.
        if (up && Homes.Loft.Way(h.Feet, true) is { } next) return new("night.up", say, next) { Near = true, Corner = true, Place = "momiji" };
        if (up) return new("night.sleep", day ? "[look] Sleep until the evening" : "Lie down and sleep", loft) { Near = true };
        return stair ? new("night.up", say, Homes.Loft.Landing) { Near = true, Place = "momiji" } : new("night.up", say, Far(h.Feet, Homes.Loft.Foot) < 1.3f || Far(h.Feet, Homes.Loft.Foot) < 3 && Far(h.Feet, Homes.Loft.Landing) < Far(Homes.Loft.Foot, Homes.Loft.Landing) ? Homes.Loft.Landing : Homes.Loft.Foot) { Place = "momiji", Near = Far(h.Feet, Homes.Loft.Foot) < 45, Plain = "The stair is outside, beside the teahouse with the maple" };
    }

    // ---------------------------------------------------------------- two old men, and where they lead

    private static Goal? Roads(ProjectGame w)
    {
        var n = Parting.Of(w); if (n.With == "") return n.Ask ? At("roads.ask", "Give them an answer", Parting.Middle) : null;
        return n.Men.FirstOrDefault(m => m.Id == n.With) is { Gone: false } man ? new("roads.walk", "Walk with " + (man.Id == "tokuji" ? "Tokuji" : "Genpachi"), man.Body.Feet + new Vector3(0, 1.4f, 0)) { Near = true, Person = man.Id } : null;
    }

    private static Goal? Bath(ProjectGame w)
    {
        if (w.Running is not Evening) return Evening.Next(w) is { } to ? At("bath.go", "Go into the bath with him", to) : null; Handle[] all = [.. w.Running.Handles(w), .. Evening.Left(w)]; // The cup of ice stays for whoever comes back, and so it is offered there.
        return w.Fact("hunt.bath") switch
        {
            "yard" => Hand(w, all, "bath.in", "Lay down the blade and get into the water"), "pool" => At("bath.hear", "Stay in the water and listen", null),
            "knock" => Hand(w, all, "water.give") ?? Hand(w, all, "bath.out") ?? At("bath.gate", "Listen to who stands at the gate", null),
            "fire" => Hand(w, all, "bath.bed", "Lie down and sleep") ?? null, _ => Hand(w, all, "ice.cup", "Look at the cup of ice at the gate") ?? Hand(w, all, "ice.door", "Look at the door of ice")
        };
    }
    private static Goal? Seats(ProjectGame w)
    {
        if (w.Running is not Seat) return Seat.Next(w) is { } to ? new("seat.go", "Go to the first house in Amagaura", to) { Place = "amagaura" } : null; var all = w.Running.Handles(w).ToArray(); bool sits = w.Hunter.Seated;
        return w.Fact("hunt.seat") switch
        {
            "rain" => sits ? At("seat.hear", "Listen to them", null) : Hand(w, all, "seat.sit", "Sit down by the fire") ?? At("seat.in", "Go into the house and sit down by the fire", Seat.Hearth),
            "calm" => sits ? w.Fact("coast.clap") != "" ? Hand(w, all, "seat.up") : At("seat.clap", "[look] Clap with them, or sit still", null) : null,
            "night" => sits ? null : Hand(w, all, "seat.bed", "Lie down and sleep") ?? At("seat.bed", "Go back into the house and lie down", Seat.Hearth), _ => Hand(w, all, "seat.look")
        };
    }

    private static Goal? Board(ProjectGame w)
    {
        if (Far(w.Hunter.Feet, Town.Board()) < 40) foreach (var x in Town.Handles(w)) if (x.Id.StartsWith("board.") && (x.Id == "board.face" || Town.Papers.Any(p => "board." + p.Id == x.Id))) return new(x.Id, "[look] Take the new paper from the board", x.At) { Near = true, Place = "momiji" };
        return null;
    }

    // ---------------------------------------------------------------- the great ones, until their owner says it better

    private static Goal? Fire(ProjectGame w)
    {
        if (w.Running != null) return null; return Far(w.Hunter.Feet, Great.Charcoal.Fire) < 30 ? w.Everything().FirstOrDefault(x => x.Id == "satori.sit") is { } sit ? new("satori.sit", "[look] Sit down at his fire", sit.At) { Near = true } : null : null;
    }
    private static Goal? Mats(ProjectGame w)
    {
        var home = Isle.Of("monastery"); if (w.Running != null || Far(w.Hunter.Feet, home.At) > 60) return null; var all = w.Everything().ToArray(); var mat = LongWindMat;
        if (Hand(w, all, "fan.back") is { } fan) return fan; if (Hand(w, all, "wind.sit") is { } sit) return sit; if (Hand(w, all, "wind.wait") is { } wait) return wait; if (Hand(w, all, "wind.mat") is { } feel) return feel; if (Hand(w, all, "wind.late") is { } late) return late;
        return w.Hunter.Seated ? At("tengu.hear", "Listen, and answer the voice on the roof", null) : new("tengu.mat", "Come to the tenth mat in the yard", mat) { Near = true, Hours = (Homes.LongWind.Dawn + .1f, Homes.LongWind.Night) };
    }
    private static Vector3 LongWindMat => Homes.LongWind.Mat(9) + new Vector3(0, .1f, 0);
    private static Goal? Chest(ProjectGame w)
    {
        if (w.Running != null || Far(w.Hunter.Feet, Great.Shrine.Middle) > 9) return null; var all = w.Everything().ToArray(); return Hand(w, all, "sarugami.paper") ?? Hand(w, all, "sarugami.kneel", "Kneel down beside the chest and wait");
    }

    private const string LooksFor = "Look for traces on the pier, at the umbrella maker’s and above the drowned temple";
    private static Goal? Ladle(ProjectGame w)
    {
        if (w.Fact("hunt.ladle") != "signs" || w.Running is not Lend) return null; var all = w.Everything().ToArray();
        if (Lend.Goal(w) is not { } stands || Far(w.Hunter.Feet, Lend.Bench) < 2.4f && all.Any(x => x.Id == "ladle.wait") && w.Fact("ladle.name") != "") return w.Fact("ladle.name") == "" ? At("ladle.write", "[scroll] Open the scroll and write down who they are", null) : Hand(w, all, "ladle.wait"); string looks = Coast.Steps.Next(w, "ladle") is { } now ? Goals.Bare(Goals.Front(now.Do)) : LooksFor;
        // The pier is reached over its boards and not through the water.
        var feet = w.Hunter.Feet; bool there = Lend.Out(stands), here = Lend.Stands(feet); if (there != here) { var (from, on) = there ? (Lend.Shore, Lend.Boards) : (Lend.Boards, Lend.Shore); return new("ladle.look", looks, Far(feet, from) < 2.2f || Lend.Beside(feet) < 1.6f && Far(feet, on) < Far(from, on) - 1 ? on : from) { Place = "amagaura" }; }
        return all.Where(x => x.Id.StartsWith("ladle.") && x.Id != "ladle.lend" && (x.Id != "ladle.wait" || w.Fact("ladle.name") != "" && Lend.Goal(w) == Lend.Bench) && Far(x.At, stands) < 4).MinBy(x => Far(x.At, stands)) is { } sign && (Far(feet, stands) < 1.6f || Vector3.Distance(sign.At, w.Hunter.Eyes) < sign.Reach) ? Hand(w, all, sign.Id) : new("ladle.look", looks, stands) { Place = "amagaura" };
    }
    private static Goal? Temple(ProjectGame w)
    {
        if (w.Running != null || Far(w.Hunter.Feet, Isle.Of("temple").At) > 70) return null; var all = w.Everything().ToArray(); bool awake = w.Fact("temple") == "awake"; Vector3 deep = Sunken.On(0, Sunken.Floor + .1f, 6);
        if (Hand(w, all, "temple.strike", "Strike the drum when the bell lifts, twelve times") is { } drum) return drum; if (Hand(w, all, "temple.pull") is { } pull) return pull; if (awake) return At("temple.bell", "Go down the stair to the bell", deep);
        return Coast.Choir.Of(w).Now switch
        {
            Coast.Choir.Tide.Out => (w.Fact("temple.heard") == "" ? Hand(w, all, "temple.listen") : Hand(w, all, "temple.sit", plain: "You can also untie the rope of the bell. Then what holds it comes")) ?? At("temple.down", "Go down the stair to the bell", deep),
            Coast.Choir.Tide.Falls => At("temple.down", "Go down the stair. The water runs out", deep), _ => At("temple.up", "Go up the stair, the water comes back", Sunken.On(0, Sunken.Brim + .1f, 38.8f))
        };
    }

    // ---------------------------------------------------------------- the hut and the last night

    private static Goal? Hut(ProjectGame w)
    {
        var hut = Isle.Of("hermit"); if (Far(w.Hunter.Feet, hut.At) > 30) return new("hermit.go", "Go up to your teacher’s hut", Ground.On(hut.At + new Vector3(0, 0, 0))) { Place = "hermit" };
        if (w.Fact("parade.end") != "") return null; if (Eve.Cut(w)) return new("hermit.night", "Wait before the hut until they come", Mountain.Hermit.Home.On(1.6f, 0, 6)) { Near = true, Hours = (19.1f, 3) };
        var all = hut.Plan.Handles.Where(x => x.When?.Invoke(w) != false).ToArray();
        if (Hand(w, all, "hermit.last") is { } last) return last; if (Hand(w, all, "hermit.wait") is { } wait) return wait; if (Hand(w, all, "hermit.stroke") is { } stroke) return stroke;
        if (w.Fact("hermit.tidy") == "") return Hand(w, all, "hermit.tea") ?? At("hermit.yard", "Go out into the yard for a moment", Mountain.Hermit.Home.On(1.6f, 0, 14), "Go out of the hut and look away from it");
        if (Eve.Called(w) && w.Hour is < 6 or > 23) return At("hermit.morning", Far(w.Hunter.Feet, Mountain.Hermit.Home.On(1.6f, 0, 6)) < 8 ? "[look] Sit down and wait until the morning" : "Wait before the hut until the morning", Mountain.Hermit.Home.On(1.6f, .3f, 6)) with { Hours = (6.02f, 23) };
        return null;
    }

    private static Goal? Row(ProjectGame w)
    {
        var n = Parade.Of(w); if (n.Row == 7) return w.Foes.Where(f => f.Here).MinBy(f => Far(f.Feet, w.Hunter.Feet) + (f.Hostile ? 0 : 50)) is { } one ? one.Hostile ? At("parade.dark", "Turn away whoever comes [guard], then cut [fire]", null, "One hears each of them before it strikes. Turn to where the sound is") : At("parade.last", "[fire] Go to each one that still stands there", one.Heart) : At("parade.dark", "Stay on your feet", null);
        if (n.Row > 3) { var (what, to) = n.Row == 4 ? Reading.Next(w, n) : n.Row == 5 ? Front.Next(w, n) : Doors.Next(w, n); return At("parade.row" + n.Row, what, to); }
        var (s, _) = Parade.Find(w.Hunter.Feet); bool stands = n.V < .3f; string say = n.Row switch { 1 when Parade.Bars(n) => Parade.Fists(n) ? "Go past the hand while it is a fist" : "Wait until the hand is a fist", 2 when stands => "[low] Hold your breath while they stand", 3 when n.Lured => "Fetch your dog out of the row", 3 when n.Calls > 0 => "[dog] Whistle for your dog", _ => stands ? "Stand still while they stand" : "Walk in step with them, to the front" };
        return new("parade.row" + n.Row, say, n.Row == 3 && n.Lured ? w.Dog.Feet + new Vector3(0, .5f, 0) : Parade.On(s + 7) + new Vector3(0, 1.2f, 0)) { Near = true, Plain = "Go when they go, and stand still when the lanterns go up" };
    }
}
