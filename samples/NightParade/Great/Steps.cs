using System.Numerics;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The next step against each of the great beasts, in one plain line and with the point it lies at. Tale asks here and shows it, see <see cref="Tale.Goals"/>. In a fight it says what beats the beast now, and it changes only when that changes.
/// Null means that there is nothing to do there now, or that whoever has built the place answers for this step.
/// </summary>
internal static class Steps
{
    public static readonly string[] All = ["ape", "satori", "sarugami", "tengu", "fan", "lord", "roots", "temple"];
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => id switch
    {
        "ape" => Beast(w), "satori" => Fire(w), "sarugami" => Chest(w), "tengu" => Mats(w), "fan" => Tenth.Next(w), "lord" => w.Running is Enough ? Hall(w) : null, "roots" => w.Running is Promise ? Grave(w) : null, "temple" or "salamander" => w.Running is TheLid ? Bell(w) : null, _ => null
    };

    private const string Ends = "Decide how this ends. The three keys stand below";
    /// <summary>It kneels. The words below show the three endings, and all three want one to stand before it.</summary>
    private static (string, Vector3) Kneels(ProjectGame w, Foe it, float reach) => (Far(w.Hunter.Feet, it.Feet) > reach ? "Go to it, and decide how this ends" : Ends, it.Heart);
    /// <summary>The choice is made, and what comes of it needs no hands.</summary>
    private const string Done = "It is decided. Stay and see what comes of it";
    private const string Cut = "[fire] Cut now, it stands open", Turn = "[guard] Turn its blow away in the last moment";

    // ---------------------------------------------------------------- the giant ape of the first hunt

    /// <summary>Only the fights. The litter, the trail and the camp are Tale's.</summary>
    private static (string, Vector3)? Beast(ProjectGame w)
    {
        var ape = w.Ape; var h = w.Hunter; if (w.Chapter is not (Chapter.Clearing or Chapter.Ambush or Chapter.Den) || ape.Mood is Mood.Rest or Mood.Gone or Mood.Dead or Mood.Kneel or Mood.Washes) return null;
        if (h.Act == Blade.Act.Held) return ("[fire] Stab, again and again, or it crushes you", ape.Heart); if (ape.Mood == Mood.Flee) return ("It runs. Follow it", ape.Heart);
        if (ape.Mood is Mood.Perch or Mood.Climb && ape.Lift > .8f) return w.Chapter == Chapter.Den && !w.Fire && !ape.Dark ? ("[look] Hold it at the embers and blow, until the fire burns", Ground.On(ProjectGame.Embers, .2f)) : ("It is above you. Look where the dog looks", ape.Head);
        if (ape.Open) return (Cut, ape.Heart);
        if (ape.Mood == Mood.Attack && ape.Blow is { } blow && ape.Ticks < ape.Wind(blow) + blow.Strike) return (blow == Blow.Grab ? "[fire] It opens its arms. Thrust into them" : blow == Blow.Throw ? "[guard] Turn the stone back at it" : blow.Parry ? Turn : "[step] Step aside, no blade stops this", ape.Heart);
        return ("Keep near it and wait for its blow. After the blow it stands open", ape.Heart);
    }

    // ---------------------------------------------------------------- the one who hears thoughts

    private static (string, Vector3)? Fire(ProjectGame w)
    {
        var fire = Charcoal.Fire + new Vector3(0, .15f, 0); var h = w.Hunter; var seat = Charcoal.Seat + new Vector3(0, .15f, 0);
        if (w.Running is not Fireside) return Far(h.Feet, Charcoal.Fire) > 14 ? null : w.Fact("hunt.satori") is "killed" or "bound" or "settled" ? null : ("[look] Sit down at the fire", seat);
        var n = Fireside.Of(w); if (n.It is not { } it) return n.T < 0 ? ("[look] Sit down at the fire", seat) : ("Stay seated and listen to it", Charcoal.Other + new Vector3(0, .6f, 0));
        if (it.Mood == Hears.Kneels) return Kneels(w, it, 2.7f); if (it.Open) return (Cut, it.Heart); if (it.Mood == Hears.Strikes) return (Turn, it.Heart); if (it.Mood is Hears.Douses or Hears.Slips) return ("Keep it in sight", it.Heart);
        if (Repairs.Loud(w)) return ("[fire] Cut. The kiln roars, and it cannot hear you think", it.Heart);
        if (!it.Dark) return it.Bamboo is { } laid ? laid.Known ? ("It knows about the bamboo. Wait until it has burst", it.Heart) : ("Stay at the fire and look only at the beast, until the bamboo bursts", it.Heart) : it.Stock > 0 ? ("[look] Push green bamboo into the fire. The bang frightens it", fire) : (Turn, it.Heart);
        if (Repairs.AtKiln(w).FirstOrDefault() is { } kiln) return ("[look] Pull the moss out of the kiln, so that it hears nothing", kiln.At);
        // A cut that goes past it into a tree brings the snow down on it, and nobody has thought of that.
        if (it.Boughs.Where(b => b.Fell < 0 && b.Fuse < 0 && !b.Known).OrderBy(b => Far(b.At, h.Feet)).FirstOrDefault() is { } tree) return Far(tree.At, h.Feet) > 1.8f ? ("Go to a tree with snow on it", tree.At + new Vector3(0, 1.4f, 0)) : ("[fire] Cut so that you hit the tree. The snow falls on it", tree.At + new Vector3(0, 1.4f, 0));
        return (Turn, it.Heart);
    }

    // ---------------------------------------------------------------- the god of the monkeys

    private static (string, Vector3)? Chest(ProjectGame w)
    {
        var h = w.Hunter; var lid = Shrine.Chest + new Vector3(0, .55f, .1f);
        if (w.Running is not Offering)
        {
            if (Far(h.Feet, Shrine.Middle) > 9 || w.Fact("hunt.sarugami") is "killed" or "bound" or "settled") return null;
            if (w.Fact("rest.sarugami") == "fight") return null;
            return w.Fact("orchard.asked") == "" ? ("[look] Read the paper on the chest", lid) : ("[look] Kneel down beside the chest and wait", lid);
        }
        var n = Offering.Of(w); if (n.It is not { } it) return n.T < 0 ? ("[look] Close the lid, your dog is inside", lid) : ("Stay on your knees and watch the lid", lid);
        var low = it.Feet + new Vector3(0, 1.3f, 0); if (it.Mood == Rite.Kneels) return Kneels(w, it, 3.1f); if (it.Mood is Rite.Falls or Rite.Rises) return (Done, low);
        if (h.Act == Blade.Act.Held) return ("[fire] Stab, again and again, until it lets go", it.Heart); if (it.Open) return (Cut, low);
        if (it.Mood is Rite.Spreads or Rite.Palm) return ("[step] Step aside, no blade stops this", low); if (it.Mood == Rite.Sweeps) return ("[low] Go low, the sleeve goes over you", low); if (it.Mood == Rite.Runs) return ("[step] Step out of its way", low);
        if (it.Holds) return it.Gifts.Where(g => g.Fell < 0).OrderBy(g => Far(g.At, h.Feet)).FirstOrDefault() is { } gift ? ("[look] Kick over a basket, then it lets go of your dog", gift.At + new Vector3(0, .4f, 0)) : (Turn, low);
        if (it.Dogward) return ("Turn your back on it. Then it looks at you, and the dog bites", low);
        if (Repairs.AtShrine(w).FirstOrDefault() is { } mirror) return ("[look] Take the cloth off the mirror. It cannot stop looking at itself", mirror.At);
        return ("[low] Bow to it. Its eyes go to the dog and back, until it is dizzy", low);
    }

    // ---------------------------------------------------------------- the abbot of the long wind

    private static (string, Vector3)? Mats(ProjectGame w)
    {
        var h = w.Hunter; var mat = LongWind.Mat(9) + new Vector3(0, .1f, 0); if (w.Running is not Lesson) return null;
        var n = Lesson.Of(w); if (n.It is not { } it) return ("Stay on the mat and look at the roof", n.Hung ? n.At + new Vector3(0, 1.4f, 0) : mat); if (it.Mood == Sermon.Kneels) return Kneels(w, it, 3.1f); if (it.Mood is Sermon.Falls or Sermon.Bows) return (Done, it.Heart);
        if (it.Mood is Sermon.Takes or Sermon.Carries) return ("[fire] He has you. Stab, until he lets go", it.Heart); if (it.Open) return (it.Mood == Sermon.Crashes ? "[fire] Run to him and cut while he lies there" : Cut, it.Heart);
        if (it.Mood == Sermon.Gales) return ("[low] Go low, or the wind takes you off your feet. Creep to him", it.Heart); if (it.Mood == Sermon.Dives) return it.Top ? ("[guard] Turn him away when he comes down", it.Heart) : ("[step] Step aside when he dives", it.Heart);
        if (it.Mood == Sermon.Pecks) return ("[step] Step aside, then his beak sticks in the ground", it.Heart); if (it.Mood == Sermon.Buffets) return ("Step back from his wings", it.Heart); if (it.Top) return ("Wait for him to come down, and keep to the middle of the roof", it.Heart);
        if (!it.Flies) return ("[fire] Cut at him. Or kneel on the tenth mat and say that he is right", it.Heart);
        if (Repairs.AtHall(w).FirstOrDefault() is { } bell) return ("[look] Pull the tongue up into the bell. Its sound throws him down", bell.At);
        // Two of the tall fans against the roof turn the wind round, and he falls out of it.
        int full = -1; for (int i = 2; i >= 0; i--) if (LongWind.Tall(w, i) == 2) full = i; int next = full < 0 ? Enumerable.Range(0, 3).MinBy(i => Far(LongWind.TallAt(i), h.Feet)) : Enumerable.Range(0, 3).Where(i => i != full).MinBy(i => (LongWind.Tall(w, i) is 1 or 2 ? 0 : 9) + Far(LongWind.TallAt(i), h.Feet));
        return LongWind.Tall(w, next) == 2 ? ("Wait between the fans until the wind throws him down", it.Heart) : ("[look] Turn a tall fan until it blows at the roof", LongWind.TallAt(next) with { Y = h.Feet.Y + 1.4f });
    }

    // ---------------------------------------------------------------- the lord of the castle in the ice

    private static (string, Vector3)? Hall(ProjectGame w)
    {
        var h = w.Hunter; var n = Enough.Of(w); if (n.It is not { } it) return null; if (it.Mood is Order.Falls or Order.Remembers) return (Done, it.Heart);
        if (it.Mood == Order.Sits) { int lit = w.Fact("castle.fires").Length; return lit >= 2 ? ("Look at his seat", it.Heart) : (lit == 0 ? "[look] Light two of the fire basins" : "[look] Light one more basin", Basin(w, h.Feet)); }
        if (it.Mood == Order.Rises) return ("Step back. He gets up", it.Heart);
        if (it.Mood == Order.Kneels) return w.Fact("castle.letter") == "" ? ("[look] Read the letter beside his seat before you end it", Castle.LetterAt) : Far(h.Feet, it.Feet) > 3.2f ? ("Go to him and say the word, or end it another way", it.Heart) : (Ends, it.Heart);
        if (it.Open) return ("[fire] Cut now, his ice is broken", it.Heart); if (it.Guard.Soon >= 0) return ("[step] Step out of the way of the spears", it.Heart); if (it.Mood == Order.Commands) return ("Stand still until his men have done what he says", it.Heart); if (it.Mood == Order.Shoves) return ("Step back from him", it.Heart);
        if (it.Ice == 0) return ("[fire] Cut at him, he has no ice left", it.Heart);
        // His strokes stay in the air. He breaks his own ice when he walks into them.
        if (it.Strokes.Where(s => s.Gone < 0).OrderBy(s => Far(s.Middle, it.Feet)).FirstOrDefault() is { } hangs) return ("Go behind his strokes in the air, so that he walks into them", Ground.On(hangs.Middle + Scale(Unit(Flat(hangs.Middle - it.Feet)), 1.9f)) + new Vector3(0, 1, 0));
        return ("Keep near him and let him strike the air. His strokes stay there", it.Heart);
    }
    private static Vector3 Basin(ProjectGame w, Vector3 from) { string fires = w.Fact("castle.fires"); int near = Enumerable.Range(0, 6).Where(i => !fires.Contains((char)('a' + i))).DefaultIfEmpty(0).MinBy(i => Far(Castle.Hall + Castle.Basins[i], from)); return Castle.Hall + Castle.Basins[near] + new Vector3(0, 1.1f, 0); }

    // ---------------------------------------------------------------- the nurse in the hall of roots

    private static (string, Vector3)? Grave(ProjectGame w)
    {
        var h = w.Hunter; if (Promise.Of(w).It is not { } it ) return null; if (it.Mood == Care.Falls) return (Done, it.Heart); if (it.Mood == Care.Lies) return Promise.Next(w) ?? (Promise.Of(w).Strokes >= 8 ? "It is done. Stay with her for a moment" : "Wait until the light comes back", Roots.Grave + new Vector3(0, .3f, 0));
        if (it.Mood == Care.Stops) return it.Ticks <= 60 ? ("Look at her", it.Heart) : w.Fact("roots.took") != "" && w.Fact("roots.paid") == "" ? ("[look] Give the root back what you ate, then it lets go of the spade", Roots.Spade_ + new Vector3(0, -.45f, 0)) : ("[look] Take the spade and bury her. Or end it with your blade", Roots.Spade_);
        if (it.Roots_.FirstOrDefault(r => r.Mood == Creeps.Holds) is { } holds) return ("[fire] Cut the root round your leg", holds.Line[^Math.Min(2, holds.Line.Count)]);
        if (it.Mood == Care.Feeds) return ("Look away from her until you have what she gives you", h.Eyes + Scale(Unit(Flat(h.Feet - it.Feet)), 3)); if (it.Open) return (Cut, it.Heart); if (it.Mood is Care.Sweeps or Care.Reaches) return ("[guard] Turn her arm away", it.Heart);
        if (it.Spent) return ("She only wants to go to her grave. Let her pass", Roots.Grave); if (it.Roots_.Where(r => r.Alive).OrderBy(r => Far(r.Tip, h.Feet)).FirstOrDefault() is { } root) return Far(root.Tip, h.Feet) < 2.6f ? ("[fire] Cut the root that comes to you", root.Tip) : ("Look at the root: what you look at stands still. Let it come, then cut it", root.Tip);
        return ("Look round for roots. They grow where you do not look", it.Heart);
    }

    // ---------------------------------------------------------------- what lies under the bell

    private static (string, Vector3)? Bell(ProjectGame w)
    {
        var h = w.Hunter; var n = TheLid.Of(w); if (n.It is not { } it) return null; if (it.Mood is Deep.Falls or Deep.Turns or Deep.Home) return (Done, it.Heart); var drum = Sunken.On(Sunken.Drum.X, Sunken.Drum.Y + .25f, Sunken.Drum.Z); var seat = Sunken.On(Sunken.Seat.X, Sunken.Floor + .2f, Sunken.Seat.Z);
        if (n.Sits) return ("[look] Strike the drum each time its throat lifts", drum);
        if (it.Mood == Deep.Stops) return it.Ticks <= 60 ? ("Look at it", it.Heart) : ("[look] Sit down in the empty place at the drum. Or go to it and end it with your blade", seat);
        if (it.Mood == Deep.Rises) return ("Stand back from the bell", it.Heart); if (it.Open) return ("[fire] Cut its throat now", it.Heart); if (it.Mood == Deep.Draws) return ("[step] Step aside, it bites", it.Head); if (it.Mood == Deep.Rolls) return ("Run, it rolls over", it.Heart); if (it.Mood == Deep.Waits) return ("Stand still on the dry boards and listen where it is", it.LaneFrom + new Vector3(0, 1, 0));
        return n.Voices < 4 && n.Called < .75f ? ("[look] Strike the drum slowly, so that the water rises and the robes sing", drum) : ("Stand still. It lifts its throat to the singing, then cut it", it.Heart);
    }
}
