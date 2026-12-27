using System.Linq;
using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// What there is to do now in a contract of this folder, as one plain sentence with its key, and the point in the world where it is done. Null only when there is nothing to do there now.
/// It decides nothing and draws nothing: which contract is the goal, the marker and the line belong to Tale.
/// In a fight the line says what beats the foe now. It changes only when the foe is open, runs away or has to be met in another way, and not with every blow.
/// </summary>
internal static class Steps
{
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id)
    {
        // Whoever has slept above the teahouse first has to come down again: the door, the head of the stair, its foot.
        if (Now(w, id) is not { } step) return null; var p = w.Hunter.Feet; var up = Homes.Loft.Middle; if (p.Y < Homes.Loft.Foot.Y + .5f || p.Y > up.Y + 2 || Far(p, up) > 6 || Far(step.At, up) < 6) return step;
        return Homes.Loft.Way(p, false) is { } down ? step with { At = down + new Vector3(0, 1, 0) } : step;
    }

    private static (string Do, Vector3 At)? Now(ProjectGame w, string id) => w.Chapter != Chapter.Free ? null : id switch
    {
        "mill" => Mill(w), "otama" => Otama_(w), "lantern" => Lantern(w), "let" => Let(w), "leaves" => Leaves(w), "count" => Count(w), "silk" => Silk_(w), "wet" => Wet(w), _ => null
    };

    private static bool Over(string end) => end is "killed" or "bound" or "settled";
    private static (string, Vector3)? Soul(ProjectGame w, string id, string says) => w.Souls.FirstOrDefault(s => s.Id == id && s.Here) is { } soul ? (says, soul.Feet + new Vector3(0, 1.45f, 0)) : null;

    private static (string, Vector3)? Mill(ProjectGame w)
    {
        string now = w.Fact("hunt.mill"); var log = MillHouse.Log + new Vector3(0, .4f, 0); var pond = MillPond.Middle;
        // At night he has gone in. The money waits until the morning, and nothing else has to wait for it.
        if (Over(now)) return w.Fact("mill.paid") == "" ? Soul(w, "miller", "Tell the miller that the pond is quiet, and take your pay [look]") : null;
        switch (now)
        {
            case "": return w.Fact("mill.terms") == "" ? ("Take the paper of the mill pond from the board [look]", Town.Board(0, 1.50f)) : ("Walk to the mill", Isle.Of("mill").At);
            case "asked": return Soul(w, "miller", "Talk to the miller [look]") ?? ("Knock at the miller's shutter [look]", MillHouse.Board);
            case "signs":
                if (w.Fact("mill.dusk") == "1") return ("Wait on the log until it gets dark", pond);
                if (w.Fact("mill.ink") == "" && MillersDaughter.Sign(w) is { } sign) return ($"Look for traces round the pond. {sign.Look} [look]", sign.At);
                return w.Fact("mill.name") == "" ? ("Open the scroll and write down who lives in the pond [scroll]", log) : ("Sit down on the log and wait for the dusk [look]", log);
            case "evening": return Far(w.Hunter.Feet, MillHouse.Log) > 25 ? ("Go back to the log by the pond and wait there for the night", log) : ("Stay here until it is dark, and watch the miller's door", MillHouse.Front + new Vector3(0, 1.2f, 0));
        }
        if (MillersDaughter.Living(w) is not { } k) return ("Go to the pond", MillersDaughter.Bank); var head = k.Head;
        if (now == "dusk" && !k.Hostile && k.Bows == 0)
        {
            var home = MillHouse.Of(w); var girl = home.Girl is { } stands ? stands.Feet + new Vector3(0, .8f, 0) : MillersDaughter.Bank;
            if (Far(w.Hunter.Feet, MillersDaughter.Bank) > 11) return ("Go to the girl at the water", girl); if (k.Mood == KappaMood.Lurk || k.Ticks < 520 && home.Knocks == 0) return ("Stand by the girl and listen to what comes out of the pond", head);
            return home.Knocks switch { 0 => ("Take the girl's hand, or knock three times at her father's shutter [look]", home.Sunk <= 0 ? girl : MillHouse.Board), < 3 => ("Knock at the shutter again until her father comes out [look]", MillHouse.Board), _ => ("Stay and see what her father does", MillHouse.Front + new Vector3(0, 1.2f, 0)) };
        }
        if (w.Hunter.Act == Act.Held) return ("It pulls you into the water. Stab it, again and again [fire]", head);
        if (k.Mood == KappaMood.Kneel) return (MillersDaughter.Answers(w) ? "Decide: end it [fire], hold to bind it [scroll], or ask what it wants [look]" : k.Insulted && w.Fact("mill.name") == "kappa" ? "Decide: end it [fire], or hold to bind it [scroll]" : "End it [fire]", head);
        if (k.Mood is KappaMood.Bow) return (k.Insulted ? "The water runs out of its head. Strike now [fire]" : "It bows, and the water runs out of its head. Let it finish, then strike", head);
        if (k.Second && !k.Stopped && k.Risen > .3f) return ("The wheel floods the yard. Ram the wedge under it, three times [look]", MillersDaughter.Wheel);
        if (k.Mood is KappaMood.Dry or KappaMood.Crawl or KappaMood.Fetch or KappaMood.Dip) return ("Its head is empty. Strike before it reaches the water [fire]", head);
        if (k.Bows == 0 && !k.Insulted) return ("Crouch before it and look at the ground. Then it has to bow too [low]", head);
        if (MillersDaughter.Calls(w)) return ("Look at it and call it by its name [charm]", head);
        return ("Turn its claws away [guard], step out of its leap [step], and strike at its head [fire]", head);
    }

    // ---------------------------------------------------------------- hours

    private static bool Night(ProjectGame w) => w.Hour is > 18.3f or < 5;
    /// <summary>By day, for what begins only in the evening. In the night nobody has to wait for the next one: then there is nothing to do here.</summary>
    private static (string, Vector3)? Evening(ProjectGame w) => w.Hour is > 5.5f and < 18 && Tale.Steps.Bed(w) is { At: { } bed } sleep ? (sleep.Do, bed) : ("Wait in Momiji until it is dark", Ground.On(Tale.Town.Tea));
    private static (string, Vector3) Paper(string which, float along, float up) => ($"Take the paper {which} from the board [look]", Tale.Town.Board(along, up));

    // ---------------------------------------------------------------- a face at the windows

    private static (string, Vector3)? Otama_(ProjectGame w)
    {
        string now = w.Fact("hunt.otama"); if (now == "none") return null; var bench = Yokai.Otama.Bench; if (now == "" && w.Fact("otama") == "") return Paper("about a face at the windows", -.10f, 1.80f); var n = Yokai.Otama.Of(w); var h = w.Hunter;
        if (now == "") { if (w.Fact("rest.otama") != "") return w.Hour is > 5.7f and < 18 ? ("Go back to the teahouse in Momiji and talk to Otama", Yokai.Otama.Gap) : null; return Night(w) ? ("Go to the bench opposite the teahouse in Momiji", bench) : Evening(w); }
        if (now == "night")
        {
            if (n.Neck is not { } neck) return n.Waits ? ("Stay seated until the lamps are out", Yokai.Otama.Gap) : ("Sit down on the bench and wait until the lamps are out [look]", bench);
            if (Yokai.Otama.Knows(w)) return ("Wait until the head has gone home through this door", Yokai.Otama.Gap);
            return h.Lamp is { Lit: true, Yours: true } ? ("Put out your lantern, or you frighten it [lamp]", neck.Head) : ("Follow the head along the street and look it in the face", neck.Head);
        }
        if (n.She is not { } she) return n.Waits ? ("Stay seated until it gets light", Yokai.Otama.Gap) : ("Sit down on the bench and wait for the morning [look]", bench);
        var face = she.Feet + new Vector3(0, 1.62f, 0); if (n.Choice >= 0) return ("Listen to what follows", face); if (n.Said == 0) return ("Go to Otama before the teahouse in Momiji and listen to her", face); bool knows = Yokai.Otama.Knows(w);
        if (n.Meal is { Sat: true } meal && meal.Ends is not { } && meal.Next(0) is { } bite) return bite.Id == "" ? ("Eat with her", bite.At) : ("Eat with her [look]", bite.At);
        if (n.Meal is { Sat: true, Ends: { } ends }) return knows ? ("Tell her what you saw, or drink your tea and say nothing [look]", ends.Tell) : ("Drink your tea and say nothing [look]", ends.Quiet);
        return knows ? ("Tell Otama what you saw, or write her name on the headman's strip [look]", face) : ("Say nothing to Otama, or write “the wind” on the headman's strip [look]", face - new Vector3(0, .52f, 0));
    }

    // ---------------------------------------------------------------- the light that keeps its distance

    private static (string, Vector3)? Lantern(ProjectGame w)
    {
        string now = w.Fact("hunt.lantern"); if (Over(now) || now == "" && !Over(w.Fact("hunt.mill"))) return null; var h = w.Hunter; bool lit = h.Lamp is { Lit: true, Yours: true };
        if (now == "")
        {
            bool dark = Air.Dark(w); (string, Vector3)? Asks(string says, params string[] who) => w.Souls.Where(s => s.Here && who.Contains(s.Id)).OrderBy(s => Far(s.Feet, h.Feet)).FirstOrDefault() is { } soul ? (says, soul.Feet + new Vector3(0, 1.45f, 0)) : null;
            if (w.Fact("lantern.word") == "") return dark || w.Fact("mill.night") == "" ? null : Asks("Walk past the people in Momiji and listen to what they say about a light", "shichi", "otama", "jinbei") ?? ("Go to Momiji and listen to what people say about a light", Ground.On(Tale.Town.Tea));
            if (h.Lamp.Where == LampAt.Lost) return Soul(w, "shichi", "Ask the tea seller for a lantern [look]"); if (!dark) return w.Fact("lantern.led") != "" && w.Fact("lantern.home") == "" && Asks("Ask in Momiji where the light goes home to. Walk up to them and listen", "otama", "jinbei", "kichi") is { } asks ? asks : Evening(w);
            if (w.Fact("lantern.tonight") is "2" || w.Fact("lantern.tonight") == "1" && w.Fact("lantern.led") == "") return null;
            float s0 = Walker.On(h.Feet).S;
            if (w.Walker is { Here: true, Mood: WalkerMood.Behind } behind) return behind.Room ? ("Say “After you” and let it pass [look]", h.Eyes + h.Sight) : ("Somebody walks behind you. Step off the road and stand still", Walker.At(s0) + Scale(Right(Unit(Flat(Walker.At(s0 + 1) - Walker.At(s0 - 1)))), 4));
            float mill = Walker.On(Isle.Of("mill").At).S, door = Walker.On(Teahouse.Door).S; var (s, off) = Walker.On(h.Feet); if (off > 25) s = 0; return ("Walk along the mill road in the dark until you see a light", Walker.At(Math.Clamp(s + 9 * (door > s ? 1 : -1), 9, mill - 22)));
        }
        if (Teahouse.Now_(w) is not { } light) return ("Look for the light on the road", Teahouse.Door); var heart = light.Heart;
        if (light.Mood == SpiritMood.Plead) return (light.Ticks < LastFlame.Over ? "It is out. Wait what becomes of the flame" : Teahouse.Right_(w) ? "Decide: end it [fire], hold to bind it [scroll], or tell it that the last guest is home [look]" : "End it [fire]", heart);
        if (light.Mood is SpiritMood.Lead or SpiritMood.Wait)
        {
            if (lit) return ("Put out your lantern, then the light lets you come near [lamp]", heart); if (light.Mood == SpiritMood.Lead) return ("Follow the light", heart); if (!Teahouse.Homeward(w)) return ("Stay by the light and see what it does", heart);
            return Teahouse.Right_(w) ? ("Say to the light: the last guest is home [look]", heart) : ("Take the small burnt board with the name Rin from the ash [look]", Teahouse.Board(1));
        }
        if (light.Mood == SpiritMood.Out) return ("Step back. It is looking for another light", heart);
        if (light.Mood == SpiritMood.Lodge) return h.Lamp.Yours ? ("It is in your own lantern. Hold it up [lamp] and throw it [fire]", heart) : ("Step back from it", heart);
        if (light.Mood is SpiritMood.Gutter or SpiritMood.Fallen) return ("It is nearly out. Strike now [fire]", heart); if (lit && !light.Lodged) return ("It lives on your light. Put out your lantern [lamp]", heart);
        return light.Open ? ("Cut now, it is weak [fire]", heart) : ("Turn its bite away [guard], step out of its fire [step]. Then it hangs open", heart);
    }

    // ---------------------------------------------------------------- house to let

    private static (string, Vector3)? Let(ProjectGame w)
    {
        if (w.Fact("let") == "" && w.Fact("hunt.let") == "") return Tale.Town.Papers.First(p => p.Id == "let").Hangs(w) ? Paper("“House to let”", .32f, 1.10f) : null;
        if (Over(w.Fact("hunt.let"))) return w.Fact("let.paid") == "" ? Soul(w, "tadasuke", "Tell the headman that the house is quiet, and take your pay [look]") : null;
        static Vector3 On(Vector3 p) => PaperHouse.On(p); var n = PaperEyes.Of(w); var h = w.Hunter; var p = PaperHouse.In(h.Feet); bool inside = PaperHouse.Within(p); var board = On(PaperHouse.Point(9, 9)); bool late = w.Hour is > 18 or < 5.2f;
        if (n.Mood == Eyes_.Offended) return null; if (Far(h.Feet, PaperHouse.Home.At) > 15) return ("Go to the empty house behind the gardens, the last one", On(PaperEyes.Leaf_)); if (n.Mood == Eyes_.Dark) return ("Wait until you wake", board);
        if (!inside) return PaperEyes.Slid(w) ? ("Go in", On(new(-1.3f, 1, 2.5f))) : ("Slide the door open [look]", On(PaperEyes.Leaf_));
        if (n.Mood == Eyes_.Rests) return ("The game is over. Stay until the eyes close", board);
        if (!PaperEyes.Burns(w)) return ("Light the lamp beside the board [look]", On(PaperHouse.Lamp + new Vector3(0, .35f, 0)));
        // Whoever has done something to one door has given another answer, and has to finish it.
        string doors = PaperEyes.Doors(w); if (doors != "......" && doors.IndexOf('.') is >= 0 and var next) return w.Fact("let.paste") == "" ? ("Cut the other paper doors as well [fire], or paste them over with the paper that lies there [look]", On(PaperEyes.Middle(next))) : ("Paste new paper over the other doors as well [look]", On(PaperEyes.Middle(next)));
        if (!h.Seated) return ("Sit down at the board [look]", On(PaperHouse.Mine + new Vector3(0, .05f, 0))); if (n.Mood == Eyes_.Shut && !late) return ("Look at the board and wait for the evening [look]", board);
        // The point is where the eyes look to. Their gaze itself takes a moment to get there, and whoever lays a stone in that moment lays it wrong.
        var gaze = On(PaperEyes.Looked(w)); return n.Mood switch
        {
            Eyes_.Seeks => h.Lamp is { Lit: true, Yours: true } ? ("Put out the lantern at your belt, it blinds the eyes [lamp]", board) : ("Lay a black stone where the eyes look. They open wider when you are near [look]", gaze),
            Eyes_.Stares => n.Holds ? ("Lay the white stone back where the eyes look now [look]", gaze) : ("One white stone was moved. Take up the one that the eyes stare at [look]", gaze),
            Eyes_.Shut or Eyes_.Wakes => ("Stay seated. Eyes open in the paper", On(new(0, 1.42f, PaperHouse.Wall))), Eyes_.Rushes => ("Watch how the game ends", board), _ => ("Wait for the other side to lay its stone", board)
        };
    }

    // ---------------------------------------------------------------- paid in leaves

    private static (string, Vector3)? Leaves(ProjectGame w)
    {
        if (w.Fact("leaves") == "" && w.Fact("hunt.leaves") == "") return Tale.Town.Papers.First(p => p.Id == "leaves").Hangs(w) ? Paper("about the leaves", .32f, 1.10f) : null;
        var seller = PaidInLeaves.Seller + new Vector3(0, 1.38f, 0); string end = w.Fact("hunt.leaves"); if (Over(end)) return end != "settled" && w.Fact("leaves.paid") == "" ? ("Tell the charcoal seller, and take your pay [look]", seller) : null;
        var n = PaidInLeaves.Of(w); var h = w.Hunter; var stall = Homes.Stall.Middle; bool late = w.Hour is > 18.2f or < 5; if (w.Running is not PaidInLeaves) return ("Go to the charcoal seller on the road into the wood", seller);
        if (w.Fact("leaves.told") == "") return ("Talk to the charcoal seller [look]", seller); var thing = PaidInLeaves.Thing(n);
        return n.Mood switch
        {
            Trick.Day => late ? ("Wait at the stall for the man who pays with leaves", SixStones.On(353, 1.5f)) : ("Sit down behind the sacks until dusk [look]", stall + new Vector3(0, .5f, 0)),
            Trick.Comes or Trick.Pays => ("Stand aside and watch the man who comes to pay", thing + new Vector3(0, 1.2f, 0)), Trick.Goes => ("Go after him, but not too near", thing + new Vector3(0, 1.2f, 0)),
            Trick.Stone => ("By day six stone figures stood there, now there are seven. Knock on this one [look]", thing + new Vector3(0, .74f, 0)), Trick.Runs => ("Run after it", thing + new Vector3(0, .4f, 0)),
            Trick.Post => ("This signpost was not there before. Read it [look]", thing + new Vector3(.1f, 1.4f, 0)), Trick.Kettle => ("A kettle in the middle of the road. Lift it [look]", thing + new Vector3(0, .4f, 0)), Trick.Stump => ("This stump breathes. Sit down on it [look]", thing + new Vector3(0, .42f, 0)),
            Trick.Kappa => ("It only plays the kappa. Crouch before it and look at the ground [low]", thing + new Vector3(0, .9f, 0)),
            Trick.Tired => ("It has given up. Look at it", thing + new Vector3(0, .5f, 0)), Trick.Shown => (w.Fact("leaves.name") == "tanuki" ? "Decide: let him work it off [look], hold to bind him [scroll], or end it [fire]" : "Decide: let him work it off [look], or end it [fire]", thing + new Vector3(0, .5f, 0)),
            Trick.Follows => Far(h.Feet, stall) > 5 ? ("Lead him back to the stall", PaidInLeaves.Front + new Vector3(0, 1, 0)) : w.Fact("leaves.two") == "" ? ("Knock on the post of the stall, twice, and listen who answers [look]", PaidInLeaves.Beam) : ("Wait until he stands beside the seller", PaidInLeaves.Front + new Vector3(0, 1, 0)),
            Trick.Both => ("Watch the two of them", seller), _ => null
        };
    }

    // ---------------------------------------------------------------- the house in the white valley, first with the lady and then with the child

    private const float F = SilkHouse.F, Up = SilkHouse.Loft;
    /// <summary>The next point on the way through this house, or the goal itself where nothing lies between.</summary>
    private static Vector3 Through(Vector3 p, Vector3 to)
    {
        var floor = to with { Y = to.Y > 2 ? Up : .2f }; if (to.Y > 2 && p.Y < 2 && p.X < -1.05f && p.Z < -2.3f) return new(-4.75f, Up + 1, -2.9f);
        var next = CountToTen.Next(p, floor); for (int i = 0; i < 3 && next != floor && Far(p, next) < .65f; i++) next = CountToTen.Next(next, floor); return next == floor ? to : next + new Vector3(0, 1, 0);
    }

    private static (string, Vector3)? Silk_(ProjectGame w)
    {
        if (w.Fact("silk") != "" || CountToTen.Owned(w)) return null; var n = Silk.Of(w); var h = w.Hunter; var p = Silk.In(h.Feet); (string, Vector3) At(string says, Vector3 to) => (says, Silk.To(to));
        if (w.Fact("paper.reel") == "" && w.Fact("silk.met") == "" && Tale.Town.Papers.First(q => q.Id == "reel").Hangs(w)) return Paper("about the house in which somebody reels silk", .32f, 1.10f);
        if (Far(h.Feet, Silk.To(Silk.Step)) > 24) return At("Go to the silk house in the white valley", Silk.Step + new Vector3(0, .8f, 0)); bool inside = Silk.Within(p); var yard = new Vector3(3.9f, .9f, 9.4f);
        if (n.Mood == Reeling.Comes || n.Mood is Reeling.Busy && inside && n.Left < 60 * 6) return At("She is coming. Get out of the house", Through(p, new(.9f, .9f, 9.4f)));
        if (n.Torn && n.Mood == Reeling.Busy && (inside || n.Left > 60 * 15))
        {
            string left = Silk.State(w); int next = Enumerable.Range(0, 9).Where(i => Silk.Breathes(i) && left[i] == 'w').DefaultIfEmpty(-1).First(); if (next < 0) return null; var b = new Vector3(Silk.Bundles[next].X, Up + 1.25f, Silk.Bundles[next].Y);
            return At(!inside ? "She is busy next door. Go in through the torn paper" : p.Y < Up - .4f ? "Go up the stair into the loft" : !Silk.Aloft(p) || Far(h.Feet, Silk.To(b)) > 1.45f ? "One of the bundles up here breathes. Go to it" : n.Works >= 0 ? "Stand still until it is open" : "This one breathes. Open it along the thread [look]", Through(p, b));
        }
        if (n.On >= 0 || n.Mood == Reeling.Pulls) return At("Step aside. She pulls in what the threads lie on", yard); if (n.Held > 0) return At("Lay the threads over the post of the well [look]", Silk.Weights[1].At + new Vector3(0, Silk.Weights[1].High, 0));
        if (inside) return At("Go out again and wait before the house until she lights her lamp", Through(p, new(.9f, .9f, 9.4f))); if (n.Mood is Reeling.Dark or Reeling.Busy) return At("Wait out here until she lights her lamp again", yard);
        // Three of them pull the post out of the ground. With six on the boot one is hers.
        if (n.Threads >= 3) return ("Take the threads off your boot, before there are six [look]", h.Feet + Scale(h.Ahead, .42f) + new Vector3(0, .08f, 0)); return h.Seated || Far(p, Silk.Step) < 1.2f && n.Threads > 0 ? At($"Rest until three threads lie on your boot. Now there {(n.Threads == 1 ? "is one" : $"are {n.Threads}")}", Silk.Mouth) : At("Sit down on the step and rest [look]", new(1.75f, .52f, 4.15f));
    }

    private static (string, Vector3)? Count(ProjectGame w)
    {
        if (w.Fact("count") == "" && w.Fact("hunt.count") == "") return Tale.Town.Papers.First(p => p.Id == "count").Hangs(w) ? Paper("about a rat in the loft", .32f, 1.10f) : null;
        var n = CountToTen.Of(w); var h = w.Hunter; var p = CountToTen.In(h.Feet); (string, Vector3) At(string says, Vector3 to) => (says, CountToTen.To(Through(p, to))); var head = CountToTen.Mohei(w) is { } man ? man + new Vector3(0, 1.45f, 0) : CountToTen.Gate; string end = w.Fact("hunt.count");
        if (Over(end)) return end != "settled" && w.Fact("count.paid") == "" ? At("Tell Mohei, and take the other half of your pay [look]", head) : null; if (w.Fact("count.told") == "") return Far(h.Feet, CountToTen.To(CountToTen.Gate)) > 30 ? ("Go to Mohei at the silk house in the white valley", CountToTen.To(head)) : At("Talk to Mohei at the gate [look]", head);
        if (w.Running is not CountToTen) return ("Go back to Mohei's house in the white valley", CountToTen.To(head)); bool late = w.Hour is > 18.2f or < 5; var post = new Vector3(-.86f, F + .95f, -.33f); int round = CountToTen.Round(w); var child = n.At + new Vector3(0, .8f, 0);
        switch (n.Mood)
        {
            case Game_.Waits: return !late ? At("Sit beside the old woman until it is dark [look]", CountToTen.Mother + new Vector3(-1.1f, .05f, .2f)) : w.Fact("count.cheat") != "" && Far(p, post) < 2.5f ? null : Far(p, post) > 2.2f ? At("Go into the house, to the post at the stair", post) : At("Wait by the post at the stair", post);
            case Game_.Ball: return n.Up || n.Ball is not { } ball ? At("Wait by the post", post) : n.BallTicks > 235 ? At("Roll the ball back to the stair [look]", ball.At) : At("Watch what comes down the stair", ball.At);
            case Game_.Asks: return round == 1 ? At("Now the child will count. Let it come to the post", child) : At("Lay your forehead on the post and count to ten [look]", post);
            case Game_.Counts: return ("Do not look. Keep your eyes shut until ten", CountToTen.To(post));
            case Game_.Seeks:
                // First every place where a child fits in, one after the other. Whoever has looked into three of them without luck is shown the right one.
                var left = Enumerable.Range(0, 6).Where(i => (i < 4 || n.Hard || i == n.Spot) && !n.Tried.Contains(i)).OrderBy(i => Far(CountToTen.Hand(i), p) + (MathF.Abs(CountToTen.Hand(i).Y - p.Y) > 2 ? 20 : 0)).ToArray(); int look = n.Tried.Count >= 3 || n.Ticks > 60 * 45 || left.Length == 0 ? n.Spot : left[0];
                return At($"Look for the child. {CountToTen.Spots[look]} [look]", CountToTen.Hand(look));
            case Game_.Found: return ("You have found each other. Listen to it", CountToTen.To(child));
            case Game_.Its:
                if (h.Seated) return ("Keep quite still", h.Eyes + h.Ahead); if (CountToTen.Lit(w)) return At("Put out your lantern, or it sees you [lamp]", post); var nook = CountToTen.Yours.Take(3).Select(i => CountToTen.Ways[i][^1]).MinBy(q => Far(q, p)); return At("It counts. Hide here, before it comes to ten [look]", nook + new Vector3(0, .5f, 0));
            case Game_.Looks: return ("Do not move and do not look round", h.Eyes + h.Ahead);
            case Game_.Ajar: return n.Said || n.Door > .5f ? At("Go in to it", new(3.6f, F + 1, .56f)) : At("Decide: push this door open and go in to it, or shut it and lay the bar [look]", CountToTen.Door_ + new Vector3(-.05f, 1.35f, -.32f));
            case Game_.Room: return n.Ticks < 440 ? ("Listen to it", CountToTen.To(child)) : At("Leave the room. It will come after you", new(1.4f, F + 1, .56f));
            case Game_.Follows: return At("Take it along to Mohei at the gate, and tell him to count [look]. Or hold the gate open for it", head);
            case Game_.Mohei: return ("Watch how Mohei counts", CountToTen.To(post)); case Game_.Leaves: return ("Let it go", CountToTen.To(child)); case Game_.Barred or Game_.Quiet: return ("Listen at the door", CountToTen.To(CountToTen.Door_ + new Vector3(0, 1, 0)));
            default: return null;
        }
    }

    // ---------------------------------------------------------------- the woman at the rain pool

    private static (string, Vector3)? Wet(ProjectGame w)
    {
        var n = WetWoman.Of(w); var h = w.Hunter; if (w.Fact("wet") != "" || n.Mood is Wets.Away or Wets.Gone or Wets.Sits or Wets.Takes || Far(h.Feet, WetWoman.Middle) > 175) return null; var head = n.Head;
        if (n.Mood == Wets.Lies) return n.Carried ? ("Lay the child back into her arms [look]", n.Feet + new Vector3(0, .3f, 0)) : ("Tie her with her own hair [look]", (n.Knot ?? n.Feet) + new Vector3(0, .25f, 0));
        if (n.Mood is Wets.Circles or Wets.Lunges or Wets.Reels) return n.Mood == Wets.Reels ? ("She has missed you. Strike at her head [fire]", head) : ("Step aside when she rears [step], and cut what comes round you before the ring shuts [fire]", head);
        if (n.Carried)
        {
            // She goes exactly where one has gone. In a ring she crosses herself.
            var middle = new Vector3(-1261.2f, 0, 596.5f); var from = Flat(h.Feet - middle); int trodden = Prints.Of(w).All.Where(q => ReferenceEquals(q.Who, h) && Far(q.At, middle) is > .6f and < 2.4f).Sum(q => 1 + q.Again);
            // Whoever stays in the ring stands in her way. Two rounds are enough.
            if (trodden >= 24) return ("The circle lies there. Walk on along the road now, and do not stop", Ground.On(new(MathF.Min(h.Feet.X, -1261) - 8, 0, 599.5f), 1)); if (Length(from) > 2.6f) return ("She will follow your footprints. Carry the child to this open ground", Ground.On(middle, 1));
            var (s, c) = SinCos(Math.Atan2(from.Z, from.X) + .75); return ("Walk round and round in a small circle, until she ties herself into a knot", Ground.On(middle + new Vector3(1.5f * c, 0, 1.5f * s), 1));
        }
        if (n.Mood is Wets.Reads or Wets.Seeks or Wets.Under && n.Lies_ != null) { var slab = WetWoman.Slabs.MinBy(q => Far(h.Feet, new(q.X, 0, q.Z))); return ("She reads your footprints. Stand still on a flat stone, it takes none", Ground.On(new(slab.X, 0, slab.Z), slab.High)); }
        return n.Mood switch { Wets.Washes => ("Go to the woman who washes her hair at the pool", head), Wets.Offers => ("Take the child from her [look], or walk on", n.Feet + new Vector3(0, 1.15f, 0) + Scale(n.Ahead, .5f)), Wets.Follows => ("She follows you. Wait for her, or walk on", head), _ => null };
    }
}
