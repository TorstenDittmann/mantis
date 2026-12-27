using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// What there is to do next on the rain coast, for the marker: one plain sentence with its key, and where. It is worked out from the facts alone each time somebody asks, so it is right after a saved game too.
/// The list with the facts is in the notes of the project (goals/Coast.md). Ids: ladle is the contract; temple, umbrellas, salt, rock, net, cave and ferry are places. The last three on the water need the boat that Isa gives away.
/// </summary>
internal static class Steps
{
    public static readonly string[] All = ["ladle", "temple", "umbrellas", "salt", "rock", "net", "cave", "ferry"];
    /// <summary>Null when there is nothing to do there now.</summary>
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id)
    {
        if (Asks(w, id) is not { } step || Mine.Of(w).Aboard || Skiff.Of(w).Aboard || Ferry.Of(w).Aboard) return Asks(w, id);
        // The pier is reached over its boards and not through the water, and left the same way.
        var feet = w.Hunter.Feet; var from = Amagaura.On(0, 0, 0); var ahead = Unit(Flat(from - Lend.Shore)); float Along(Vector3 p) => Dot(Flat(p - from), ahead); Vector3 Boards(Vector3 p) => from + Scale(ahead, Math.Clamp(Along(p), 4 - Pier.Long, -.6f));
        var on = Boards(step.At); bool there = Far(step.At, on) < 5 && step.At.Y < from.Y + 1.5f, here = Along(feet) > -Pier.Long - 1.5f && Far(feet, Boards(feet)) < 5.2f && Far(feet, from + Scale(ahead, Along(feet))) < (Along(feet) > -Pier.Head ? Pier.Wide : Pier.Half) + .4f;
        if (!there) return here && Far(step.At, feet) > 4 ? ("Go back along the pier", Lend.Shore) : step; if (!here) return ("Go out onto the pier", Far(feet, Lend.Shore) < 2.2f ? Lend.Boards : Lend.Shore);
        // What lies beside the boards is reached from the boards.
        return Far(step.At, on) > 1.3f && Far(feet, on) > 1.6f && Far(feet, step.At) > 2.6f ? ("Go out onto the pier", on) : step;
    }
    private static (string Do, Vector3 At)? Asks(ProjectGame w, string id) => w.Chapter != Chapter.Free ? null : Waits(w, id) is { } wait ? (wait.Say + " [look]", Tarry.At(w, wait.Seat)) : id switch
    {
        "ladle" => Ladle(w), "temple" => Temple(w), "umbrellas" => Umbrella(w), "salt" => Pans(w), "rock" => Rock(w), "net" => Net(w), "cave" => Hall(w), "ferry" => Reeds(w), "skiff" => Gift(w), _ => null
    };

    /// <summary>In one's own boat, or on the rock that only the boat leaves.</summary>
    internal static bool Afloat(ProjectGame w) => Mine.Owned(w) && (Mine.Of(w).Aboard || Far(w.Hunter.Feet, DryStep.Middle) < 24);
    /// <summary>What is the goal because of where one is. In one's own boat it is the nearest place on the water, however far. On land it is what one has begun and what lies within sight, and with "looks", for whoever has come to look round, also what one has not begun. The one that is already asked for stays until another is much nearer.</summary>
    internal static (string Id, string Do, Vector3 At)? Beside(ProjectGame w, bool looks, Func<string, bool> not)
    {
        bool sails = Afloat(w); (string, string, Vector3)? best = null; float near = sails ? 9999 : 60; string now = Tale.Goals.Current(w)?.Id ?? "";
        foreach (string id in sails ? Water : Land)
            if ((!not(id) || Inside(w)) && (sails ? Inside(w) ? id == "cave" : Waits(w, id) == null : looks && !Water.Contains(id) || Begun(w, id)) && Next(w, id) is { } n && Far(sails && !Inside(w) ? id switch { "rock" => DryStep.Middle, "net" => Caught.Middle, _ => Cave.On(0, 0, 0) } : n.At, w.Hunter.Feet) is var far && (!sails && far >= 60 ? 9999 : (now.StartsWith(id + ".") ? far * .6f : far) + (sails && Errand(w, id) ? 999 : 0)) is var counts && counts < near) (best, near) = ((id, n.Do, n.At), counts);
        // Whoever has nothing more to do out there now is told where one gets out. What waits for low water waits on the pier too.
        var back = sails ? Mine.Of(w).Aboard ? Outs(w) : (Do: "Step into your boat [look]", At: Mine.Of(w).Waits(w)) : default; if (sails) best ??= ("ashore", back.Do, back.At);
        // Under sail nobody stops beside a net or a stair.
        if (sails && Mine.Of(w) is { Aboard: true, Rig.Up: true } boat && !Inside(w) && best is { } goes && Far(goes.Item3, w.Hunter.Feet) < 30 && Ends(w, goes.Item1) < 34) return (goes.Item1, "Take the sail down, you are nearly there [look]", boat.To(Rig.Cleat));
        if (sails && Mine.Of(w) is { Aboard: true } held && best is { } off && DryStep.Lane(held.To(default), Leaves(w)) && Far(off.Item3, DryStep.On(0, 0, DryStep.Gate + 20)) < .5f && Dot(Flat(held.To(new(0, 0, 1)) - held.To(default)), Flat(off.Item3 - held.To(default))) < 0) return (off.Item1, Astern, off.Item3);
        return best;
    }
    /// <summary>How far it still is to the place itself, and not only to the next stretch of open water.</summary>
    private static float Ends(ProjectGame w, string id) => Far(w.Hunter.Feet, id == "ashore" || Errand(w, id) ? Amagaura.On(1.2f, 0, -9.5f) : id switch { "rock" => DryStep.Middle, "net" => Caught.Middle, _ => Cave.On(0, 0, 0) });
    /// <summary>What goes on with somebody on land waits until there is nothing more to row to.</summary>
    private static bool Errand(ProjectGame w, string id) => id == "net" && Has(w, "net.end") || id == "cave" && !Inside(w) && Tells(w);
    /// <summary>The way out of the boat at the pier, and once it lies there the very place that the hands find.</summary>
    private static (string Do, Vector3 At) Outs(ProjectGame w) { var pier = Amagaura.On(1.2f, .3f, -9.5f); return Far(pier, Mine.Of(w).To(default)) < 14 && Mine.Of(w).Lands(w, pier) is { } land && land.Y > Island.Isle.Sea + .9f ? ("Row back to the pier and climb out [look]", Up(land, .3f)) : ("Row back to the pier and climb out [look]", Course(w, pier)); }

    /// <summary>Points of the open bay: before the hole in the west bank, before the red gate, and off the pier.</summary>
    private static readonly Vector3[] Bay_ = [Cave.On(0, .5f, -24), DryStep.On(0, .5f, DryStep.Gate + 20), DryStep.On(16, .5f, 8), DryStep.On(-16, .5f, 8), Amagaura.On(0, .5f, 22), Amagaura.On(9, .5f, -9.5f)];
    private const string Astern = "Go back out through the gate, stern first [look]";
    private static bool Leaves(ProjectGame w) => Tale.Goals.Current(w)?.Do.Contains("stern first") == true;
    /// <summary>Where the bow has to look on the way there. Behind a hill or a rock it is the open water beside it first, so nobody rows against a bank because the marker shines through it.</summary>
    private static Vector3 Course(ProjectGame w, Vector3 to)
    {
        var from = Mine.Of(w).To(default); var gate = DryStep.On(0, .5f, DryStep.Gate + 20);
        // Between the stair and the red gate a boat cannot turn, so it goes out backwards the way it came.
        var lies = DryStep.In(from); bool lane = DryStep.Lane(from, Leaves(w)), rock = Far(to, DryStep.Middle) < 14;
        // Straight on only where the bow comes through between the two posts.
        if (rock && lies.Z < 60 && (lane && lies.Z < 15 || lies.Z >= 15 && MathF.Abs(lies.X) * (DryStep.Gate - DryStep.Wet) / (lies.Z - DryStep.Wet) < 1.3f)) return to; if (lane) return gate with { Y = to.Y };
        // Beside the rock the bow points at stone, so it is open water first, straight away from it.
        if (!lane && Far(from, DryStep.Middle) < 11) return DryStep.On(lies.X < 0 ? -18 : 18, .5f, lies.Z) with { Y = to.Y };
        if (rock) { if (Open(from, gate)) return gate with { Y = to.Y }; } else if (Far(from, to) < 14 || Open(from, to)) return to; var by = Bay_.Where(p => Far(p, from) > 7 && Open(from, p)).ToArray(); if (by.Length == 0) return Bay_.MinBy(p => Far(p, from)) with { Y = to.Y };
        return by.MinBy(p => Far(from, p) + Far(p, to) + (Open(p, rock ? gate : to) ? 0 : 200)) with { Y = to.Y };
    }
    private static bool Open(Vector3 a, Vector3 b)
    {
        float far = Far(a, b); var side = Scale(Right(Unit(Flat(b - a))), 1.3f);
        for (float s = 5; s < far - 8; s += 2) foreach (int k in (int[])[-1, 1]) { var p = Mix(a, b, s / far) + Scale(side, k); if (Ground.Floor(p with { Y = Island.Isle.Sea + 2 }) > Island.Isle.Sea - 1.4f) return false; }
        return true;
    }
    private static readonly string[] Water = ["rock", "net", "cave"], Land = ["temple", "umbrellas", "salt", "ferry", .. Water];
    private static bool Begun(ProjectGame w, string id) => id switch
    {
        "temple" => Has(w, "temple.heard") || Choir.Of(w).Sits, "umbrellas" => Has(w, "umbrellas") || Umbrellas.Of(w).Helps > 0, "salt" => Has(w, "salt.word") || Has(w, "salt.back") || Has(w, "salt.bowl"), "ferry" => Ferry.Of(w).Aboard || Has(w, "ferry.at"),
        "rock" => Has(w, "rock.bowl") || Has(w, "rock.saw") || Far(w.Hunter.Feet, DryStep.Middle) < 24, "net" => Has(w, "net.end"), "cave" => Has(w, "cave.cloths") || Has(w, "cave.open"), _ => false
    };
    /// <summary>After the night in the boat Isa has one to give away. It leads to three places on the water, so it is a goal until one has stood in it once.</summary>
    internal static bool Gives(ProjectGame w) => Mine.Owned(w) ? w.Fact("boat.at") == "" : Lend.Done(w) != "";
    private static (string, Vector3)? Gift(ProjectGame w) => !Gives(w) ? null : Mine.Owned(w) ? ("Step into your boat [look]", Mine.Of(w).Waits(w)) : ("Ask Isa whose boat lies at the pier [look]", One(w, "isa"));
    private static bool Has(ProjectGame w, string fact) => w.Fact(fact) != "";
    private static Vector3 Up(Vector3 p, float by) => p + new Vector3(0, by, 0);
    /// <summary>Where somebody of the village is, or their place by day as long as the village is far away.</summary>
    private static Vector3 One(ProjectGame w, string id) => Neighbours.Of(w)[id] is { Here: true } one ? Up(one.Feet, 1) : id == "isa" ? Isa.Home.On(-2.35f, Isa.Floor + .8f, 1.10f) : Up(Ground.On(Amagaura.On(0, 0, -34)), 1);

    // ---------------------------------------------------------------- what comes with an hour

    /// <summary>What one has to wait for before the next step, where one sits down for it, and whether it has come.</summary>
    internal static (string Say, Tarry.Seat Seat, Func<bool> Comes)? Waits(ProjectGame w, string id)
    {
        bool boat = Mine.Owned(w); const string Low = "Sit down and wait for low water";
        switch (id)
        {
            case "ladle" when !Has(w, "ladle.asked") && !Heard(w) && w.Fact("hunt.ladle") == "" && w.Hour is not (> 15.5f and < 21): return ("Sit down and wait for the evening", Tarry.Seat.Pier, () => w.Hour is > 17 and < 21);
            case "umbrellas" when w.Fact("umbrellas") == "" && Umbrellas.Of(w).Helps == 0 && !Dry(w): return ("Sit down under the roof and wait for a dry day", Tarry.Seat.Umbrellas, () => Dry(w) && w.Hour < 17);
            case "umbrellas" when w.Fact("umbrellas") == "free" && !Has(w, "umbrellas.home") && !Has(w, "umbrella"): return ("Sit down under the roof and wait for the rain", Tarry.Seat.Umbrellas, () => Has(w, "umbrellas.home"));
            case "salt" when !Has(w, "salt") && !Has(w, "salt.back") && !Has(w, "salt.bowl") && (w.Hour is < 4.8f or >= 21.4f): return ("Sit down and wait until the sisters work", Tarry.Seat.Salt, () => w.Hour is > 6.2f and < 18);
            case "salt" when !Has(w, "salt") && Has(w, "salt.back") && !Has(w, "salt.bowl") && !Asleep(w): return ("Sit down and wait until both sisters sleep", Tarry.Seat.Salt, () => Asleep(w));
            case "salt" when !Has(w, "salt") && Has(w, "salt.bowl"): return ("Sit down and wait for the morning", Tarry.Seat.Salt, () => Has(w, "salt") && w.Hour is > 6.2f and < 18);
            case "rock" when boat && w.Fact("rock.bowl") is ("" or "two") && !DryStep.Dry(w): return (Low, Tarry.Seat.Pier, () => Tides.Ebb(w.Hour - .4f) > .62f && DryStep.Dry(w));
            case "rock" when boat && w.Fact("rock.bowl") == "up": return ("Sit down until the tide has come and gone", Tarry.Seat.Pier, () => w.Fact("rock.bowl") == "two" && Tides.Ebb(w.Hour - .4f) > .62f && DryStep.Dry(w));
            case "rock" when boat && w.Fact("rock.bowl") == "ate": return ("Sit down until the tide has come", Tarry.Seat.Pier, () => w.Fact("rock.bowl") == "top");
            case "cave" when boat && Wants(w) && !Inside(w) && !Cave.Of(w).Lies && !Cave.Passes(w.Hour): return (Low, Tarry.Seat.Pier, () => Cave.Passes(w.Hour) && Cave.Passes(w.Hour + .8f));
            case "cave" when boat && Meets(w) && Inside(w) && !Cave.Of(w).Lies && Cave.Passes(w.Hour): return ("Sit down and wait until the sea is full", Tarry.Seat.Pier, () => !Cave.Passes(w.Hour));
            case "ferry" when !Has(w, "ferry") && !Ferry.Of(w).Aboard && !Ferry.Dark(w) && !East(w): return ("Sit down and wait until it is dark", Tarry.Seat.Reeds, () => w.Hour is > 18.2f or < 1);
            default: return null;
        }
    }
    private static bool Heard(ProjectGame w) => Has(w, "coast.clap") || Has(w, "coast.knocks");
    private static bool Dry(ProjectGame w) => w.Hour is > 5.5f and < 20 && !Umbrellas.Wet(w);
    /// <summary>Both bowls stand on the stone, and nobody stands beside it any more.</summary>
    private static bool Asleep(ProjectGame w) => w.Hour is > 22.1f or < 3.3f;

    // ---------------------------------------------------------------- the contract

    private static (string, Vector3)? Ladle(ProjectGame w)
    {
        if (Lend.Done(w) != "") return Mine.Owned(w) ? null : ("Ask Isa whose boat lies at the pier [look]", One(w, "isa"));
        if (w.Running is Tale.Seat) return null; string step = w.Running is Lend ? w.Fact("hunt.ladle") : ""; var boat = Skiff.Of(w); if (step is "fight" or "after" && !boat.Aboard) return null;
        if (step == "after") return w.Fact("ladle.end") == "settled" && !Lend.Of(w).Landed ? ("Throw out the water with them [look]", boat.To(new(0, .4f, 1))) : null;
        if (step == "fight" && Lend.Of(w).Bout is { } b)
        {
            var theirs = boat.To(new(2.35f, .5f, .2f)); if (w.Running!.Asks(w)) return ("Decide what becomes of them", theirs); if (Lend.Of(w).Kneels >= 0) return ("Look to the side. They come up", theirs);
            // The other side is quiet for a few breaths, and in these one throws out the water. Nami's side is no place for the lantern.
            int her = b.Comes <= 420 ? 0 : b.Round < MathF.PI / 2 ? 1 : -1; var over = boat.To(Skiff.Pegs(-b.Peg)); if (her == b.Peg) return ("Hang the lantern on the side away from Nami’s boat [look]", over);
            // Whoever moves the light again at once fools nobody, so between two times one takes ladles away. Only a boat that is half full cannot wait.
            if (b.Moved < 330 && boat.Full > .05f || boat.Full > .55f && (b.Moved < 600 || her == -b.Peg)) return ("Throw out the water, again and again [look]", w.Hunter.Feet + new Vector3(0, .35f, 0));
            if (boat.Full > .30f && b.Moved >= 600 && her != -b.Peg) return ("Hang the lantern on the other side. They follow the light [look]", over);
            return w.Hunter.Hook.Out ? ("Pull each ladle that comes over the rail out of its hand [guard]", boat.To(new(b.Peg * 1.0f, .7f, .2f))) : ("Take the boat hook [look]", boat.To(Skiff.Beam));
        }
        if (!Has(w, "ladle.asked")) return Heard(w) ? ("Ask Isa what knocks [look]", One(w, "isa")) : ("Sit down with Isa at her fire", Isa.Home.On(.9f, Isa.Floor + .3f, 2.3f));
        if (!Has(w, "ladle.sign.rail")) return ("Look at the boat that is full of water, beside the pier [look]", Amagaura.On(Pier.Moored.X + .85f, .2f, Pier.Moored.Z + .4f));
        if (!Has(w, "ladle.sign.nail")) return ("Look at the nail at the end of the pier [look]", Amagaura.On(Pier.Ladle.X + .1f, 1.42f, Pier.Ladle.Z));
        var sixth = Workshop.On(Lend.Sixth.X, 1.65f, Lend.Sixth.Z); if (!Has(w, "ladle.sign.sixth")) return ("Look at the umbrella with the paper tag, at the umbrella maker’s [look]", sixth);
        if (!Has(w, "ladle.kasa")) return ("Ask the umbrella maker for that umbrella [look]", sixth);
        if (!Has(w, "ladle.sign.open")) return ("Look at the ladles on the frame above the drowned temple [look]", Sunken.On(Lend.Row.X, Lend.Row.Y - .3f, Lend.Row.Z));
        var bench = Amagaura.On(.9f, .3f, -.55f); return Has(w, "ladle.name") ? ("Sit down at the end of the pier and wait for the night [look]", bench) : ("Open the scroll and write down who knocks [scroll]", bench);
    }

    // ---------------------------------------------------------------- the places on the land

    private static (string, Vector3)? Temple(ProjectGame w)
    {
        var n = Choir.Of(w); var bell = Sunken.On(0, Sunken.Floor + 1.1f, 1.1f); if (w.Fact("temple") == "sung" || Has(w, "temple.end") || w.Running is Great.TheLid) return null; if (Choir.Awake(w)) return ("Go down to the bell. What lay below it is awake", bell);
        if (n.Sits) return ("Strike the drum each time the bell lifts [look]", Sunken.On(Sunken.Drum.X, Sunken.Drum.Y + .25f, Sunken.Drum.Z)); var stair = Sunken.On(0, Sunken.Brim, Sunken.StairTop + 1.2f);
        return n.Now switch
        {
            Choir.Tide.Full => ("Turn the beam and let the water out [look]", Sunken.On(Sunken.Board.X, Sunken.Board.Y + 1.05f, Sunken.Board.Z)),
            Choir.Tide.Falls => ("Wait on the stair until the water is out", stair), Choir.Tide.Rises => ("Go up the stair, the water comes back", stair),
            _ => Has(w, "temple.heard") ? ("Sit down in the empty place, or untie the rope of the bell [look]", Sunken.On(Sunken.Seat.X, Sunken.Floor + .3f, Sunken.Seat.Z)) : ("Go down and lay your ear against the bell [look]", bell)
        };
    }

    private static (string, Vector3)? Umbrella(ProjectGame w)
    {
        var n = Umbrellas.Of(w); var tub = Workshop.On(Workshop.Tub.X, Workshop.Tub.Y, Workshop.Tub.Z); if (Has(w, "umbrella")) return null;
        if (n.Helps > 0) return ("Give water to each umbrella that shakes [look]", n.Thirsty ?? tub);
        return Has(w, "umbrellas") ? ("Talk to the umbrella maker [look]", n.Keeper) : ("Take the ladle from the tub [look]", tub);
    }

    private static (string, Vector3)? Pans(ProjectGame w)
    {
        if (Has(w, "salt")) return null; var n = Salt.Of(w); string word = w.Fact("salt.word"); Vector3 Of(Salt.Sister s, int side) { if (s.Here) return Up(s.Feet, 1.2f); var p = SaltYard.Hut(side, new(SaltYard.Beside, 0, 0)); return Up(SaltYard.Feet(p.X, p.Z), 1.2f); }
        if (Has(w, "salt.back")) return ("Do something about the bowls on the flat stone [look]", SaltYard.On(0, SaltYard.Stone.Y + .1f, SaltYard.Stone.Z));
        return word switch { "" => ("Talk to Suga at the salt pans [look]", Of(n.Suga, -1)), "suga" => ("Tell Masa what her sister said [look]", Of(n.Masa, 1)), _ => ("Go back to Suga with the answer [look]", Of(n.Suga, -1)) };
    }

    private static bool East(ProjectGame w) => Far(w.Hunter.Feet, Ferry.Landing(true)) < Far(w.Hunter.Feet, Ferry.Landing(false));
    private static (string, Vector3)? Reeds(ProjectGame w)
    {
        if (Has(w, "ferry")) return null; var n = Ferry.Of(w); bool east = East(w);
        if (n.Aboard) return n.Heavy ? (Tale.Town.Mon(w) < 3 ? ("Tell the ferryman that somebody sits there [look]", n.Pole) : ("Lay three mon on the wet seat, or tell the ferryman that somebody sits there [look]", n.To(Punt.Seat))) : n.Crosses ? ("Stay in the boat until it is across", n.To(new(0, .4f, 0))) : (n.East ? "Ask the ferryman to take you back [look]" : "Ask the ferryman to take you over [look]", n.Pole);
        var at = Ferry.Landing(east); if (east && !Ferry.Dark(w)) return ("Wait on this shore until it is dark, then go back with the boat", at);
        return n.East == east ? ("Step into the boat [look]", Up(at, .3f)) : ("Knock for the boat [look]", (east ? Landings.East : Landings.West).On(Landings.Knock.X, Landings.Knock.Y, Landings.Knock.Z));
    }

    // ---------------------------------------------------------------- the places on the water

    /// <summary>In the boat the marker shows the place, and on land the boat first.</summary>
    private static (string, Vector3)? Sails(ProjectGame w, string goes, Vector3 at) => Mine.Of(w).Aboard ? (goes, Course(w, at)) : ("Step into your boat [look]", Mine.Of(w).Waits(w));
    /// <summary>The other way round: what is to be done on land begins at the pier for whoever is still in the boat.</summary>
    private static (string, Vector3)? Ashore(ProjectGame w, string goes, Vector3 at) => Mine.Of(w).Aboard ? Outs(w) : Afloat(w) ? ("Step into your boat [look]", Mine.Of(w).Waits(w)) : (goes, at);
    private static (string, Vector3)? Rock(ProjectGame w)
    {
        if (!Mine.Owned(w)) return null; string bowl = w.Fact("rock.bowl"); bool there = Far(w.Hunter.Feet, DryStep.Middle) < 24 && !Mine.Of(w).Aboard; if (bowl == "top") return null;
        if (!there) { string goes = bowl == "hand" ? "Row back to the red gate with the bowl and step ashore [look]" : "Row through the red gate in the bay and step ashore on the stair [look]"; var foot = DryStep.On(0, .1f, DryStep.Wet); return Mine.Of(w).Aboard && Far(foot, Mine.Of(w).To(default)) < 9 && Mine.Of(w).Lands(w, foot) is { } land && DryStep.In(land) is { X: > -1.3f and < 1.3f, Z: > 1.7f } ? (goes, Up(land, .3f)) : Sails(w, goes, foot); }
        return bowl switch { "hand" => ("Set the bowl down before the door [look]", DryStep.On(DryStep.Laid.X, DryStep.Laid.Y, DryStep.Laid.Z)), "two" => ("Eat from the second bowl [look]", DryStep.Bowl(1)), _ => (Has(w, "rock.saw") ? "Carry the bowl up [look]" : "Look at the bowl on the lowest step [look]", DryStep.Bowl(0)) };
    }

    private static (string, Vector3)? Net(ProjectGame w)
    {
        if (!Mine.Owned(w) || Has(w, "net.told")) return null; if (Has(w, "net.end")) return Ashore(w, "Show Genpachi the cord [look]", One(w, "genpachi")); var n = Caught.Of(w); var at = Caught.Middle with { Y = Tides.Level(w) + .3f };
        if (n.Held) return n.Ripe ? ("Cut the cord [look]", n.Knife(w)) : ("Hold and pull while the cord is slack, let go when it pulls back [look]", at); if (Has(w, "net.fish")) return null;
        return Mine.Of(w).Aboard && Far(w.Hunter.Feet, Caught.Middle) < 26 ? ("Let the boat lie still beside the floats and take hold of the net [look]", Caught.Reaches(w)) : Sails(w, "Row to the floats that go under [look]", at);
    }

    /// <summary>Whether one still has to go into the cave, and whether only for the one that comes when the sea is full.</summary>
    private static bool Wants(ProjectGame w) => !Has(w, "cave.whole") && (!Has(w, "cave.cloths") || !Has(w, "cave.open") || w.Fact("cave.shell") == "star" || Meets(w)); private static bool Meets(ProjectGame w) => Has(w, "cave.cloths") && Has(w, "cave.open") && Has(w, "cave.told") && w.Fact("cave.twin") != "star";
    private static bool Inside(ProjectGame w) => Cave.Of(w).Lies || Mine.Of(w) is { Aboard: true } boat && Cave.Within(boat.To(default));
    private static bool Tells(ProjectGame w) => Has(w, "cave.cloths") && Has(w, "cave.open") && !Has(w, "cave.told") || w.Fact("cave.twin") == "star" && w.Fact("cave.shell") != "star";
    private static (string, Vector3)? Hall(ProjectGame w)
    {
        bool whole = Has(w, "cave.whole"); var n = Cave.Of(w); if (!Mine.Owned(w) || whole && !Inside(w) && !n.Lies) return null; var eighth = Cave.On(Cave.Shelf.X + 1.75f, Cave.Shelf.Y + 1.2f, Cave.Shelf.Z); var mouth = Cave.On(0, .5f, -1); var deep = Cave.On(Cave.Middle(18), .15f, 17.5f); if (n.Lies) return ("Pull yourself along the rope [move]", w.Hunter.Eyes); bool low = Cave.Passes(w.Hour);
        if (n.Asks) return ("Point at one of the seven stars that close [look]", Mine.Of(w).To(n.Beside + new Vector3(0, .60f, .75f)));
        // What Isa has to say comes between the first way in and the second. Whoever has given the wrong answer shows her that shell too, or goes back at once.
        bool ask = Tells(w);
        if (!Inside(w)) return ask ? Ashore(w, Has(w, "cave.told") ? "Show Isa the shell [look]" : "Ask Isa about the eighth cloth [look]", One(w, "isa")) : Sails(w, "Row to the low hole in the west bank and lie back [look]", mouth);
        if (ask || whole) return low ? ("Lie back and pull yourself out [look]", deep) : ("Wait in the boat until the sea falls [look]", deep);
        if (!Has(w, "cave.cloths")) return ("Look at the seven cloths [look]", Cave.On(Cave.Shelf.X - .9f, Cave.Shelf.Y + 1.1f, Cave.Shelf.Z)); if (!Has(w, "cave.open")) return ("Look at the eighth cloth [look]", eighth);
        return w.Fact("cave.shell") == "star" ? ("Make the last stitch [look]", eighth) : ("Wait in the boat until the sea falls [look]", deep);
    }
}
