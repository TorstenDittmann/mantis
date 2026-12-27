using System.Numerics;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>
/// The next step at each of the great beasts, in one plain line and with the point it lies at. Tale asks here and shows it, see <see cref="Tale.Goals"/>. What beats it in the fight stands with the beast itself, in <see cref="Foe.Helps"/>; here is everything before, between and after.
/// Null means that there is nothing to do there now, or that whoever has built the place answers for this step.
/// </summary>
internal static class Steps
{
    public static readonly string[] All = ["satori", "sarugami", "tengu", "fan", "lord", "roots", "temple"];
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => id switch
    {
        "satori" => Fire(w), "sarugami" => Chest(w), "tengu" => Mats(w), "fan" => Tenth.Next(w), "lord" => w.Running is Enough ? Hall(w) : null, "roots" => w.Running is Promise ? Grave(w) : null, "temple" or "salamander" => w.Running is TheLid ? Bell(w) : null, _ => null
    };

    private const string Ends = "Decide how this ends. The three keys stand below";
    /// <summary>It kneels. The words below show the three endings, and all three want one to stand before it.</summary>
    private static (string, Vector3) Kneels(ProjectGame w, Foe it, float reach) => (Far(w.Hunter.Feet, it.Feet) > reach ? "Go to it, and decide how this ends" : Ends, it.Heart);
    /// <summary>The choice is made, and what comes of it needs no hands.</summary>
    private const string Done = "It is decided. Stay and see what comes of it";
    private const string Cut = "[fire] Cut now, it stands open", Turn = "[guard] Turn its blow away in the last moment";

    // ---------------------------------------------------------------- the one who hears thoughts

    private static (string, Vector3)? Fire(ProjectGame w)
    {
        var fire = Charcoal.Fire + new Vector3(0, .15f, 0); var h = w.Hunter; var seat = Charcoal.Seat + new Vector3(0, .15f, 0);
        if (w.Running is not Fireside) return Far(h.Feet, Charcoal.Fire) > 14 ? null : w.Fact("hunt.satori") is "killed" or "bound" or "settled" ? null : ("[look] Sit down at the fire", seat);
        var n = Fireside.Of(w); if (n.It is not { } it) return n.T < 0 ? ("[look] Sit down at the fire", seat) : ("Stay seated and listen to it", Charcoal.Other + new Vector3(0, .6f, 0));
        if (it.Mood == Hears.Kneels) return Kneels(w, it, 2.7f); return it.Helps ?? (Turn, it.Heart);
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
        return it.Helps;
    }

    // ---------------------------------------------------------------- the abbot of the long wind

    private static (string, Vector3)? Mats(ProjectGame w)
    {
        var h = w.Hunter; var mat = LongWind.Mat(9) + new Vector3(0, .1f, 0); if (w.Running is not Lesson) return null;
        var n = Lesson.Of(w); if (n.It is not { } it) return ("Stay on the mat and look at the roof", n.Hung ? n.At + new Vector3(0, 1.4f, 0) : mat); if (it.Mood == Sermon.Kneels) return Kneels(w, it, 3.1f); if (it.Mood is Sermon.Falls or Sermon.Bows) return (Done, it.Heart);
        if (it.Mood is Sermon.Takes or Sermon.Carries) return ("[fire] He has you. Stab, until he lets go", it.Heart); if (it.Open) return (it.Mood == Sermon.Crashes ? "[fire] Run to him and cut while he lies there" : Cut, it.Heart);
        if (it.Mood == Sermon.Gales) return ("[low] Go low, or the wind takes you off your feet. Creep to him", it.Heart); if (it.Mood == Sermon.Dives) return it.Top ? ("[guard] Turn him away when he comes down", it.Heart) : ("[step] Step aside when he dives", it.Heart);
        if (it.Mood == Sermon.Pecks) return ("[step] Step aside, then his beak sticks in the ground", it.Heart); if (it.Mood == Sermon.Buffets) return ("Step back from his wings", it.Heart); if (it.Top) return ("Wait for him to come down, and keep to the middle of the roof", it.Heart);
        return it.Helps;
    }

    // ---------------------------------------------------------------- the lord of the castle in the ice

    private static (string, Vector3)? Hall(ProjectGame w)
    {
        var h = w.Hunter; var n = Enough.Of(w); if (n.It is not { } it) return null; if (it.Mood is Order.Falls or Order.Remembers) return (Done, it.Heart);
        if (it.Mood == Order.Sits) { int lit = w.Fact("castle.fires").Length; return lit >= 2 ? ("Look at his seat", it.Heart) : (lit == 0 ? "[look] Light two of the fire basins" : "[look] Light one more basin", Basin(w, h.Feet)); }
        if (it.Mood == Order.Rises) return ("Step back. He gets up", it.Heart);
        if (it.Mood == Order.Kneels) return w.Fact("castle.letter") == "" ? ("[look] Read the letter beside his seat before you end it", Castle.LetterAt) : Far(h.Feet, it.Feet) > 3.2f ? ("Go to him and say the word, or end it another way", it.Heart) : (Ends, it.Heart);
        return it.Helps;
    }
    private static Vector3 Basin(ProjectGame w, Vector3 from) { string fires = w.Fact("castle.fires"); int near = Enumerable.Range(0, 6).Where(i => !fires.Contains((char)('a' + i))).DefaultIfEmpty(0).MinBy(i => Far(Castle.Hall + Castle.Basins[i], from)); return Castle.Hall + Castle.Basins[near] + new Vector3(0, 1.1f, 0); }

    // ---------------------------------------------------------------- the nurse in the hall of roots

    private static (string, Vector3)? Grave(ProjectGame w)
    {
        var h = w.Hunter; if (Promise.Of(w).It is not { } it ) return null; if (it.Mood == Care.Falls) return (Done, it.Heart); if (it.Mood == Care.Lies) return Promise.Next(w) ?? (Promise.Of(w).Strokes >= 8 ? "It is done. Stay with her for a moment" : "Wait until the light comes back", Roots.Grave + new Vector3(0, .3f, 0));
        if (it.Mood == Care.Stops) return it.Ticks <= 60 ? ("Look at her", it.Heart) : w.Fact("roots.took") != "" && w.Fact("roots.paid") == "" ? ("[look] Give the root back what you ate, then it lets go of the spade", Roots.Spade_ + new Vector3(0, -.45f, 0)) : ("[look] Take the spade and bury her. Or end it with your blade", Roots.Spade_);
        return it.Helps;
    }

    // ---------------------------------------------------------------- what lies under the bell

    private static (string, Vector3)? Bell(ProjectGame w)
    {
        var h = w.Hunter; var n = TheLid.Of(w); if (n.It is not { } it) return null; if (it.Mood is Deep.Falls or Deep.Turns or Deep.Home) return (Done, it.Heart); var drum = Sunken.On(Sunken.Drum.X, Sunken.Drum.Y + .25f, Sunken.Drum.Z); var seat = Sunken.On(Sunken.Seat.X, Sunken.Floor + .2f, Sunken.Seat.Z);
        if (n.Sits) return ("[look] Strike the drum each time its throat lifts", drum);
        if (it.Mood == Deep.Stops) return it.Ticks <= 60 ? ("Look at it", it.Heart) : ("[look] Sit down in the empty place at the drum. Or go to it and end it with your blade", seat);
        return it.Helps ?? ("Stand back from the bell", it.Heart);
    }
}
