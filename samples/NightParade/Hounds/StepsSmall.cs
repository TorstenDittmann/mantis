using System.Numerics;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>The small places off the roads, to which the dog leads: first where the way leaves the road, then along the way, and then what the hands do there.</summary>
internal static partial class Steps
{
    private static (string, Vector3)? Small(ProjectGame w, Astray.Lead l)
    {
        var h = w.Hunter; if (l.Name == "sled") { if (Letters(w) is { } letter) return Slot.Within(h.Feet) || Slot.In(h.Feet.X, h.Feet.Z) is (> 0 and < 44, > -5 and < 5) && h.Feet.Y < Slot.Base + 3 ? ("Walk out of the crack at its open end", Slot.In(h.Feet.X, h.Feet.Z).L < 37 ? Slot.At(40, .5f, Slot.Mid(31)) : Slot.At(41, .5f, Slot.In(letter.Item2.X, letter.Item2.Z).Z > 0 ? 9 : -9)) : letter; if (w.Fact("sled.box") == "empty") return null; } if (l.Name == "child" && Sandal(w) is { } sandal) return sandal; bool done = Astray.Done(w, l.Name); float far = Far(h.Feet, l.To);
        if (l.Name == "slats" && w.Fact("astray.slats") == "open") return w.Fact("slats.hung") == "1" ? null : ("Hang your half of the paper beside the other one in the monastery [look]", Slats.Half);
        if (done && l.Name is not ("snare" or "grave" or "fort" or "five" or "loot" or "sled" or "monkeys") || done && far > l.Room + 30 || l == Astray.Grave && (Grave.Rested(w) || done && !Grave.Taken(w)) || l == Astray.Fort && !Fort.Open(w)) return null;
        if (l == Astray.Refuge && Refuge.Of(w).Bolted && far < 44) return Hut_(w);
        // The road, the way and the place.
        if (l.Name == "knots" ? Knots.Off(h.Feet) > 8 : far > (l.Name == "sled" ? Thin.Whole(w) && Astray.Along(l, h.Feet).Off < 6 ? 16 : 45 : l.Room + 7))
        {
            var (s, off) = Astray.Along(l, h.Feet); return off > 14 ? ("Go to where a trail leaves the road. Your dog knows it", l.Way[0]) : ("Follow the trail away from the road", Astray.Point(l, s + 12));
        }
        return l.Name switch
        {
            "snare" => Fox_(w), "child" => ("Pull the small sandal out of the mud, twice [look]", Lost.Lies + new Vector3(0, .05f, 0)), "paper" => Hunter_(w), "grave" => Grave.Of(w).Sits ? ("Stay beside your dog for a while", Grave.At + new Vector3(0, .4f, 0)) : Hand(Grave.Handles(w), ("grave.back", "Put the paper back into the cord"), ("grave.read", "Read the board"), ("grave.sit", "Sit down beside your dog")) ?? (far > 3 ? ("Go to the small grave", Grave.At + new Vector3(0, .4f, 0)) : /* A dog that has stayed behind does not come, and then there is nothing to wait for. */ Far(w.Dog.Feet, Grave.At) < 16 ? ("Wait until your dog has lain down here", Grave.At + new Vector3(0, .4f, 0)) : null),
            "monkeys" => Pool(w),
            "sled" => Sledge(w), "loot" => Loot_(w), "forgot" => Umbrella(w), "fort" => Court(w), "well" => Well_(w), "bees" => Tree(w), "refuge" => Hut_(w),
            "knots" => Hand(Knots.Handles(w), ("knots.last", "Untie the last knot of the old rope")) ?? ("Follow the old, hard rope, and keep left where the new one begins", Knots.On_(h.Feet, 14)),
            "five" => Hand(Five.Handles(w), ("five.sixth", "Drink the sixth cup with them"), ("five.pour", "Pour the fifth cup")) ?? (w.Fact("astray.five") is "" or "left" ? ("Go to the five cushions", Five.World(0, .4f, 0)) : null), "slats" => Slats.Next(w) is { } slat ? ("Push the slat that is most worn [look]", slat) : ("Wait until the box is still again", Slats.World(0, 1.2f, .7f)), _ => ((string, Vector3)?)null
        };
    }

    private static (string, Vector3)? Fox_(ProjectGame w)
    {
        var n = Snare.Of(w); var h = w.Hunter; var at = n.Feet + new Vector3(0, .3f, 0); if (Astray.Done(w, "snare")) return n.Now == Snare.Does.Free ? ("Let the fox go", at) : Hand(Snare.Handles(w), ("snare.down", "Take the snare away"), ("snare.pay", "Tie four mon to the peg for the hunter"));
        if (n.Held) return ("Stay low and still until the knot is open [low]", at);
        // One line for all of the way: whoever reads two in turn while the fear goes up and down reads neither.
        float far = Far(h.Feet, n.Feet); if (!h.Crouched && far < 3.6f) return ("Crouch down before the fox [low]", at); if (far > 1.9f) return (far > 3.6f ? "Go slowly to the fox in the snare" : "Go nearer slowly and stay low. Keep still whenever it growls [low]", at); if (n.Fear > .35f) return ("Stay low and still until the fox is calm [low]", at);
        return Hand(Snare.Handles(w), ("snare.cover", "Stay low and lay your sleeve over its eyes"), ("snare.open", "Stay low and open the knot")) ?? ("Stay low and still until the fox is calm [low]", at);
    }
    private static (string, Vector3)? Pool(ProjectGame w)
    {
        var n = Monkeys.Of(w); var all = Monkeys.Handles(w).ToArray(); if (Monkeys.Has(w)) return n.Sits ? ("Get up out of the water, a monkey has your purse", Monkeys.Stone) : Hand(all, ("monkeys.purse", "Stay low and take your purse back")) ?? (w.Hunter.Crouched || Far(w.Hunter.Feet, Monkeys.Stone) > 4.2f ? "Go slowly to the monkey with your purse, and stay low. It does what you do [low]" : "Crouch down, the monkey does what you do [low]", Monkeys.Stone);
        if (Hand(all, ("monkeys.coins0", "Take your coins out of the water")) is { } coins) return coins; if (Astray.Done(w, "monkeys")) return null;
        return n.Sits ? (n.Frightened ? "You have frightened the monkeys. Stay in the water until they come back" : "Stay in the water and look at the hills, not at the monkeys", w.Hunter.Eyes + Scale(Unit(Monkeys.Beyond - w.Hunter.Eyes), 2.4f)) : Hand(all, ("monkeys.sit", "Sit down in the warm water")) ?? ("Go slowly to the warm water, do not frighten the monkeys", Monkeys.Pool);
    }
    private static (string, Vector3)? Sledge(ProjectGame w)
    {
        var h = w.Hunter; if (Hand([.. Mail.Below(w), .. Thin.Handles(w)], ("sled.dog", "Keep hold of your dog until he stands"), ("sled.open", "Open the post box on the sledge"), ("sled.take", "Take the four letters"), ("sled.rope", "Pull on the rope until the snow roof falls")) is { } hand) return hand;
        // One gets down where the crack opens to the hillside.
        var (at, side) = Slot.In(h.Feet.X, h.Feet.Z); return Slot.Within(h.Feet) || at >= 31 && MathF.Abs(side) < 3 ? ("Go into the crack to the sledge", Slot.At(1, .66f, Slot.Mid(1))) : ("Walk round to the lower end of the crack, there one can go in", Slot.At(33, .5f, Slot.Mid(31)));
    }
    private static (string, Vector3)? Hunter_(ProjectGame w) => Hand(Kihachi.Handles(w), ("kihachi.snow", "Brush the snow off the man, three times"), ("kihachi.hat", "Look into his hat"), ("kihachi.hand", "Take his hand, and stand still until it opens"), ("kihachi.side", "Finish the sign in his hand with one stroke")) ?? (w.Fact("kihachi") == "hat" ? ("Take his hand, and stand still until it opens", Kihachi.Hands) : ("Go close to the man in the snow", Kihachi.Hands));
    private static (string, Vector3)? Loot_(ProjectGame w)
    {
        var n = Loot.Of(w); var h = w.Hunter; if (w.Fact("loot.brush") != "") return null; if (Hand(Loot.Handles(w), ("loot.glove", "Take your glove"), ("loot.spoon", "Take the spoon"), ("loot.brush", "Take the brush, or push it back to your dog")) is { } takes) return takes; if (n.Now is Loot.Does.Digs or Loot.Does.Gives) return ("Watch what your dog digs up", w.Dog.Feet + new Vector3(0, .3f, 0));
        int next = -1; for (int i = 0; i < Loot.Heaps; i++) if (!Loot.Opened(w, i) && Far(w.Dog.Feet, Loot.Heap(i)) > .7f && (next < 0 || Far(Loot.Heap(i), h.Feet) < Far(Loot.Heap(next), h.Feet))) next = i; return next < 0 ? null : ("Dig in the heaps on which your dog does not sit [look]", Loot.Heap(next) + new Vector3(0, .12f, 0));
    }
    private static (string, Vector3)? Umbrella(ProjectGame w)
    {
        var n = Forgot.Of(w); var h = w.Hunter; var at = n.At + new Vector3(0, .6f, 0); if (n.Now == Forgot.Does.Caught) return ("Take the umbrella over yourself, or over your dog [look]", n.At + new Vector3(0, 1.45f, 0)); if (n.Now is not (Forgot.Does.Stands or Forgot.Does.Plays or Forgot.Does.Flees)) return null;
        if (n.Now == Forgot.Does.Stands && Far(h.Feet, n.At) > 5) return ("Go to the umbrella that somebody forgot", at); return n.Seen ? ("Turn your back to the umbrella. It only moves when nobody looks", h.Eyes - Scale(Unit(Flat(n.At - h.Eyes)), .7f)) : n.Behind > 25 ? ("Reach behind you, quickly [look]", h.Eyes + Scale(h.Sight, .8f)) : ("Wait with your back to it until you hear it behind you", h.Eyes + Scale(h.Sight, .8f));
    }
    private static (string, Vector3)? Court(ProjectGame w)
    {
        var n = Fort.Of(w); if (Hand(Fort.Handles(w), ("fort.charm", "Take what Mei holds out to you")) is { } charm) return charm; if (Astray.Done(w, "fort")) return n.Now == Fort.Does.Over && w.Fact("fort.charm") == "" ? ("Wait for Mei, she has something for you", n.Mei.Feet + new Vector3(0, .8f, 0)) : null;
        return n.Ask == "word" ? ("Say the word: fish, moon, snail [scroll]", Fort.Gate_) : n.Ask == "plea" ? ("Answer the judge: guilty [look], not guilty [scroll], or the dog [charm]", n.Kichi.Feet + new Vector3(0, 1.1f, 0)) : n.Now switch { Fort.Does.Shoots => ("Ward off the acorns [guard], then ask at the gate again", Fort.Gate_), Fort.Does.Lets => ("Crouch and go in through the low gate [low]", Fort.Inner), Fort.Does.Court => ("Stand beside the straw man and listen", Fort.Straw), _ => ("Go to the gate of the fort and wait for the question", Fort.Gate_) };
    }
    private static (string, Vector3)? Well_(ProjectGame w)
    {
        var n = Backchat.Of(w); return Backchat.Asks(w) ? ("Call something down the well [look]", Backchat.Edge) : n.Now switch { Backchat.Does.Quiet => Hand(Backchat.Handles(w), ("well.call", "Call down the well, three times")) ?? ("Go to the edge of the well", Backchat.Edge), Backchat.Does.Holds => Hand(Backchat.Handles(w), ("well.take", "Take the hand, or strike at its fingers")) ?? ("Wait at the edge", Backchat.Edge), Backchat.Does.Pulls => ("Walk backwards, and stand fast behind your blade when the arm goes taut [guard]", Backchat.Edge), Backchat.Does.Out or Backchat.Does.Over => null, _ => ("Listen to what comes back", Backchat.Edge) };
    }
    private static (string, Vector3)? Tree(ProjectGame w)
    {
        var n = Bees.Of(w); var smoke = Bees.Beside; if (n.Now == Bees.Does.Angry) return ("Step into the smoke, there they cannot find you", smoke); if (n.Now == Bees.Does.Holds) return ("Keep still while your arm is in the tree", Bees.World(0, 1.28f, 1.1f)); if (n.Now != Bees.Does.Hums) return ("Stay in the smoke until they are back in the tree", smoke);
        return !n.Smokes ? Hand(Bees.Handles(w), ("bees.light", "Light the wet leaves below the tree")) ?? ("Go to the heap of wet leaves below the tree", smoke) : n.Calm < .72f ? ("Wait beside the smoke until the humming is low", smoke) : ("Reach into the tree [look]", Bees.World(0, 1.28f, 1.1f));
    }
    private static (string, Vector3)? Hut_(ProjectGame w)
    {
        var n = Refuge.Of(w); var h = w.Hunter; var door = Refuge.World(0, .5f, 2.4f); var dry = n.All[Refuge.Dry]; if (n.Bolted) return ("Go far away, and they come back into the hut", Astray.Point(Astray.Refuge, Astray.Refuge.Length - 45)); if (!h.Crouched) return ("Crouch, and go into the hut slowly [low]", door);
        return (Far(h.Feet, dry.At) > 1.8f ? "Stay low and go slowly to the hare that is dry in all this rain. Keep still whenever they look up [low]" : "Stay low and reach out to the dry hare [look]", dry.At + new Vector3(0, .15f, 0));
    }
    private static (string, Vector3)? Sandal(ProjectGame w)
    {
        if (!Lost.Has(w)) return null; var umi = Neighbours.Of(w)["umi"]; bool there = umi is { Settled: true }; bool asked = w.Fact("child.asked") != ""; return (there ? asked ? "Give Umi her sandal [look]" : "Ask Umi in Amagaura whose sandal it is [look]" : "Take the small sandal to Amagaura. The smallest child is at home from noon on", there ? umi!.Feet + new Vector3(0, .62f, 0) : Amagaura.In(0, 0, 0));
    }
    /// <summary>The nearest of the four to whom one still owes a letter.</summary>
    private static (string, Vector3)? Letters(ProjectGame w)
    {
        if (w.Fact("sled.box") != "empty") return null; var all = new List<(string, Vector3)>(); bool Has(string who) => w.Fact("letter." + who) == "has"; var up = new Vector3(0, 1.05f, 0);
        foreach (var (who, name) in ((string, string)[])[("otama", "Give Otama in Momiji her letter"), ("genzo", "Give Genzo, the smith in Momiji, his letter")]) if (Has(who)) { if (w.Souls.FirstOrDefault(s => s.Id == who) is { Here: true } soul) all.Add((name + " [look]", soul.Feet + up)); else if (w.Hour is > 6 and < 18) all.Add((name + " by day", Isle.Of("momiji").At)); } // By night they sleep, and a mark at a shut door leads nowhere.
        if (Has("tazu") && Travellers.Of(w, "tazu") is { There: true } tazu) all.Add(("Give Tazu, the salt carrier on the road, her letter [look]", tazu.Feet + up)); if (Has("kihachi")) all.Add(w.Fact("kihachi.seen") == "" && Far(Kihachi.Feet, w.Hunter.Feet) < 5 && Hunter_(w) is { } him ? him : w.Fact("kihachi.seen") != "" ? ("Lay the last letter into Kihachi's hat [look]", Kihachi.Hat) : ("Look for Kihachi, the hunter who sits in the snow", Kihachi.Feet));
        return all.Count == 0 ? null : all.MinBy(x => Far(x.Item2, w.Hunter.Feet));
    }
}
