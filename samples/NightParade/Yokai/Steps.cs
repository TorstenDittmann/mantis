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
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => w.Chapter != Chapter.Free ? null : id switch { "mill" => Mill(w), _ => null };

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
}
