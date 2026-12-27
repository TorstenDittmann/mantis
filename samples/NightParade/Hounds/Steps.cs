using System.Numerics;
using MantisProject.Blade;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// What one can do next in each story of the wood, the snow and the whale: one plain sentence with the key that does it, and the point where it is done. <see cref="Tale"/> asks and shows it.
/// The sentence is never a riddle. A step that cannot be said in one line is one in which a player gets lost. Nothing here changes the game, and nothing is kept: all of it follows from the facts and from who stands where,
/// so that it is right after a saved game has been loaded too.
/// </summary>
internal static partial class Steps
{
    /// <summary>All that have a beginning and an end, in the order in which they matter.</summary>
    public static readonly string[] Ids = ["fox", "nozuchi", "whale", .. Astray.All.Select(l => l.Name)];

    /// <summary>The next step of one of <see cref="Ids"/>, or nothing when there is nothing to do any more.</summary>
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => On(w, id) is { } next ? Pass.ShutGate.Detour(w, next.At) is { } round ? ("The gate is shut. Go round it through the wood, as the tracks do", round) : next : null;
    private static (string Do, Vector3 At)? On(ProjectGame w, string id) => w.Chapter != Chapter.Free ? null : id switch { "fox" => Fox(w), "nozuchi" => Spring(w), "whale" => Bay(w), _ => Array.Find(Astray.All, l => l.Name == id) is { } lead ? Small(w, lead) : null };

    /// <summary>Which of them one is in the middle of, for whoever shows only what is at hand: the fox when she is there, a place when one stands in it or when the dog leads there.</summary>
    public static string? Here(ProjectGame w)
    {
        var h = w.Hunter; if (w.Chapter != Chapter.Free) return null; if (Tarn.Of(w).In >= 0 || Meets(w) && Fox(w) != null) return "fox"; if (Far(h.Feet, Nozuchi.Middle) < 45 && Spring(w) != null) return "nozuchi"; if ((Far(h.Feet, WhaleShrine.Umi) < 26 || Far(h.Feet, WhaleShrine.Rock) < 20 || w.Fact("whale.ear") != "" && w.Fact("whale.end") == "" && Far(h.Feet, WhaleShrine.Rock) < 230) && Bay(w) is { } bay && (w.Fact("whale.ear") != "" || Far(bay.Item2, h.Feet) < 60)) return "whale";
        if (!Astray.Done(w, "knots") && Knots.Off(h.Feet) < 9 && Small(w, Astray.Knots) != null) return "knots"; if (w.Fact("sled.box") != "empty" && Far(h.Feet, Astray.Sled.To) < 45 && Small(w, Astray.Sled) != null) return "sled";
        // Whoever has driven the animals out of the hollow can only go away, and needs no mark for that.
        if (Refuge.Of(w).Bolted && Far(h.Feet, Astray.Refuge.To) < 60) return null; if (w.Dog.Mood == Dogs.Heel && w.Dog.Leads is { } led && Small(w, led) != null) return led.Name; if (Astray.Here(w) is { } l && Small(w, l) != null) return l.Name;
        // The dog leads only for a few seconds. Whoever has followed him into a trail is in the middle of it, until they turn back to the road or walk away through the wood.
        foreach (var way in Astray.All) if (!Astray.Done(w, way.Name) && Far(h.Feet, way.To) < way.Length + 10 && Astray.Along(way, h.Feet) is (> 5, < 9) && Small(w, way) != null) return way.Name; return null;
    }
    private static bool Meets(ProjectGame w) => w.Fact("fox") == "" ? Vixen.Of(w).Now is Vixen.Does.Sees or Vixen.Does.Leads : Kuzuha.Of(w).Now is not (Kuzuha.Does.Away or Kuzuha.Does.Gone) || Coldfire.Of(w).Now is not (Coldfire.Does.Away or Coldfire.Does.Gone) || Whiteout.Of(w).Now is not (Whiteout.Does.Away or Whiteout.Does.Gone);

    /// <summary>The first of these hands that is offered here just now, said plainly.</summary>
    private static (string, Vector3)? Hand(IEnumerable<Handle> all, params (string Id, string Do)[] order) { var here = all.ToArray(); foreach (var (id, text) in order) foreach (var x in here) if (x.Id == id) return (text + " [look]", x.At); return null; }

    // ---------------------------------------------------------------- the white fox

    private const string Silk = "Look into the small silk sling behind the ape's den [look]";
    private static (string, Vector3)? Fox(ProjectGame w)
    {
        var h = w.Hunter; string F(string id) => w.Fact("fox." + id); var up = new Vector3(0, .5f, 0);
        if (Tarn.Of(w).In >= 0) return ("Pull yourself out of the ice [look]", h.Eyes + Scale(h.Sight, .8f)); if (Whiteout.Of(w).Hung) return ("Pull yourself out of the crack [look]", h.Eyes + Scale(h.Sight, .8f));
        // Whoever is nearer to the den than to her road goes there first, and does not walk a kilometre back for it later.
        if (F("sling") == "" && !Meets(w) && F("told") == "" && Far(h.Feet, Sling.Mouth) < Far(h.Feet, Vixen.On(44)) - 60) return (Silk, Sling.Mouth);
        if (w.Fact("fox") == "")
        {
            var v = Vixen.Of(w); bool there = Far(h.Feet, Vixen.On(44)) < 90 && v.Feet != default;
            return v.Now switch { Vixen.Does.Sees => ("Stand still until the white fox trusts you", v.Feet + up), Vixen.Does.Leads => ("Follow the white fox, but not too close", v.Feet + up), Vixen.Does.Flees => ("Let the white fox go", v.Feet + up), _ => there ? ("Walk up to the white fox until she sees you", v.Feet + up) : ("Look for the white fox on the snow road behind the forty men", Vixen.On(44)) };
        }
        if (F("end") != "") return null; var k = Kuzuha.Of(w); var c = Coldfire.Of(w); var s = Whiteout.Of(w);
        if (k.Now is not (Kuzuha.Does.Away or Kuzuha.Does.Gone)) return k.Now switch { Kuzuha.Does.Stands => ("Stand still and listen to the woman in the straw cape", k.Feet + up * 2.8f), Kuzuha.Does.Turns => ("Listen to what she says", k.Feet + up * 2.8f), _ => k.Along > 6 ? ("Ask the woman whom she seeks [look]", k.Feet + up * 2.8f) : ("Walk behind the woman", k.Feet + up * 2.8f) };
        if (c.Now is not (Coldfire.Does.Away or Coldfire.Does.Gone)) return c.Now switch
        {
            Coldfire.Does.Sits when !h.Seated => ("Sit down at the small fire [look]", Coldfire.Seat + up * .4f), Coldfire.Does.Asks when F("sling") != "" => ("Look at the face and tell what you found: the sling of silk [look]", Coldfire.Her + up * 1.72f),
            Coldfire.Does.Asks => ("Look at the face and say that you did not look closely [look]", Coldfire.Her + up * 1.72f), _ => ("Stay seated and listen", Coldfire.Her + up * 1.72f)
        };
        if (s.Now is not (Whiteout.Does.Away or Whiteout.Does.Gone)) return s.Now switch
        {
            Whiteout.Does.Rises => ("Go on up the road, the storm comes", Vixen.On(Vixen.Along(h.Feet) + 10)), Whiteout.Does.Lost => ("Stand still and whistle for your dog [dog]", h.Feet), Whiteout.Does.Comes => ("Wait until your dog is with you", w.Dog.Feet + up),
            Whiteout.Does.Leads => ("Walk exactly where your dog walks, there are cracks", w.Dog.Feet + up * 2.9f), _ => !s.Asks ? ("Stand still before the white fox", s.Fox + up) : F("sling") != "" ? ("Tell the white fox where the small one is [look]", s.Fox + up) : ("Unroll the scroll before the white fox [look]", s.Before_)
        };
        // Between the meetings: first what one needs for the answer, then the hour, then the place.
        bool met = F("first") != "", told = F("told") != ""; if (met && !told && F("sling") == "") return (Silk, Sling.Mouth);
        if (Shelter.Until(w) is { } hour) return (hour is > 5 and < 12 ? "Sleep under the straw roof until it gets light [look]" : w.Hour is > 5 and < 18.6f ? "Sleep under the straw roof until it gets dark [look]" : "Sleep under the straw roof for an hour [look]", Shelter.Mat);
        if (!met) return ("Walk along the snow road in the dark, where the white fox was", Vixen.On(Vixen.Along(h.Feet) < 45 ? 64 : 16));
        if (!told) return Far(h.Feet, Coldfire.Fire) < 23 ? ("Go a little way up the snow road and come back to the fire", Vixen.On(42)) : ("Go to the small fire behind the forty snow men", Coldfire.Seat);
        return w.Dog.Mood is Dogs.Away or Dogs.Hurt or Dogs.Taken ? ("Fetch your dog first, you need it in the storm", w.Dog.Feet + up) : ("Walk up the snow road past the wolves' shrine", Vixen.On(208));
    }

    // ---------------------------------------------------------------- the one without eyes

    private static (string, Vector3)? Spring(ProjectGame w)
    {
        var h = w.Hunter; string end = w.Fact("nozuchi"), spout = w.Fact("nozuchi.spout"); if (end == "bound" || end != "" && w.Fact("nozuchi.bell") != "") return null; if (Far(h.Feet, Nozuchi.Middle) > 40) return ("Go to the broken spout in the wood, where the rain comes in waves", Nozuchi.Spring);
        var n = Nozuchi.Of(w); var hands = NozuchiPlace.Handles(w).ToArray(); if (end != "") return Hand(hands, ("nozuchi.bell", "Pick up what fell out of its mouth")) ?? ("Look at what lies before its mouth", n.Spine[0]);
        float far = n.Spine.Min(p => Far(p, h.Feet)); switch (n.Mood)
        {
            case Blind.Snaps when n.Soon >= 0: return ("It snaps. Turn its mouth away [guard]", n.Spine[0]);
            case Blind.Rolls or Blind.Curls: return ("Step aside, out of the line in which it rolls [step]", n.Spine[4]);
            case Blind.Stunned: return ("Strike its belly while it lies on its back [fire]", n.Spine[5]);
            case Blind.Near or Blind.Snaps or Blind.Listens or Blind.Feels when far < 4.5f && Nozuchi.Roar(w) < .7f: return ("Stand still. It cannot see, it only hears", n.Spine[0]);
            case Blind.Rounds: return ("Stand still until it has lain down round the spring", n.Spine[0]);
        }
        const string quiet = " while the rain is loud [look]"; var axle = Nozuchi.Spring + new Vector3(0, .55f, 0);
        return spout switch { "" => ("Pick up the bamboo pipe in the grass" + quiet, Nozuchi.Tube + new Vector3(0, .1f, 0)), "held" => ("Put the bamboo back on its pin at the spring" + quiet, axle), "runs" => ("Go a few steps away and stand still. The knocking calls it", axle), _ => ("Lift the three stones out of the water" + quiet, axle + new Vector3(-.2f, .35f, -.8f)) };
    }

    // ---------------------------------------------------------------- the bay

    private static (string, Vector3)? Bay(ProjectGame w)
    {
        var h = w.Hunter; string end = w.Fact("whale.end"), ear = w.Fact("whale.ear"); var n = Whale.Of(w); var umi = WhaleShrine.Umi + new Vector3(0, .62f, 0); bool rock = WhaleShrine.OnRock(h.Feet), lit = h.Lamp is { Lit: true, Yours: true };
        (string, Vector3)? Mat() => WhaleShrine.Until(w) is { } until ? (until < 12 ? "Sleep on the mat before the whale's stone until morning [look]" : "Sleep on the mat before the whale's stone until it gets dark [look]", WhaleShrine.Umi + new Vector3(0, .1f, 0)) : null;
        if (end == "sea") return n.Curious ? ("Reach out to the small whale [look]", n.Calf.At with { Y = n.Mother.Sea + .55f } + Scale(n.Calf.Ahead, 1.3f)) : n.Warm ? ("Lay a hand on the big whale [look]", new(n.Mother.At.X - 1.45f, n.Mother.Sea + .35f, Math.Clamp(h.Feet.Z, n.Mother.At.Z - 1, n.Mother.At.Z + 4))) : n.Now == Whale.Does.Meets ? ("Stay on the rock and watch them", n.Mother.At with { Y = n.Mother.Sea + 1 }) : w.Fact("whale.gift") == "" ? ("Pick up what lies on the rock in the bay [look]", WhaleShrine.Back_) : null;
        bool lies = n.Now == Whale.Does.Lies; if (end == "grave") return w.Fact("whale.hand") != "" ? null : Mat() ?? (lies && rock ? ("Lay a hand on the bones beside the rock [look]", new(n.Mother.At.X - 1.45f, n.Mother.Sea + .35f, Math.Clamp(h.Feet.Z, n.Mother.At.Z - 1, n.Mother.At.Z + 4))) : ("Wait on the flat rock in the bay until she lies beside it", WhaleShrine.Rock));
        if (ear == "")
        {
            if (w.Fact("whale.stone") == "") return ("Part the ferns beside the whale's stone [look]", WhaleShrine.Little); if (WhaleShrine.Asks(w)) return ("Tell Umi that it is an ear, and whose [look]", umi); if (WhaleShrine.Speaks(w)) return ("Listen to Umi", umi); return Mat() ?? ("Ask Umi, the smallest child, about her doll [look]", umi);
        }
        if (ear == "back") return ("Pick up the bone on the rock [look]", WhaleShrine.Back_); if (ear == "sinks") return ("Wait on the rock, the next wave brings the bone back", WhaleShrine.Back_);
        if (!rock) return ("Take the bone down to the flat rock in the bay", WhaleShrine.Rock); if (lit) return ("Put out your lantern, she is afraid of fire [lamp]", WhaleShrine.Edge); return lies ? ("Lay the bone into the water beside her [look]", WhaleShrine.Edge) : ("Stand still on the rock until the whale comes to you", WhaleShrine.Edge);
    }
}
