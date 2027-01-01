using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>
/// The next step of the stories that lie in this folder, for the goal on the screen: what to do, with the key in brackets, and where. Null when there is nothing to do here now.
/// "marsh" is the marsh with the two armies, "sister" the ice in the rock, "stones" the four papers on the rock of the wind, "saddle" the man with the shield. "road" is whoever has stopped you on a road by night.
/// </summary>
internal static class Steps
{
    public static readonly string[] All = ["marsh", "sister", "stones", "saddle", "road"];
    public static (string Do, Vector3 At)? Next(ProjectGame w, string id) => id switch { "marsh" => InMarsh(w), "sister" => AtIce(w), "stones" => OnStones(w), "saddle" => InSaddle(w), "road" => OnRoad(w), _ => null };

    private static (string, Vector3)? InMarsh(ProjectGame w)
    {
        if (w.Fact("marsh.end") != "") return null; var t = Truce.Of(w); var h = w.Hunter; bool dark = Air.Dark(w);
        if (t.Hosts.FirstOrDefault(o => o.Fights) is { } host) { var near = host.Up.MinBy(m => Far(m.Feet, h.Feet)); return ("[guard] Turn the spears away, then cut whoever stands open", near?.Heart ?? host.Middle); }
        if (w.Fact("marsh.read") == "") return dark && !h.Lamp.Lit ? ("[lamp] Light your lantern to read the stone", Ground.On(Marsh.Mound, 1)) : ("[look] Read the stone at the end of the dike", Ground.On(Marsh.Mound, 1));
        (string, Vector3)? Nearest(string what, Func<int, bool> is_, Func<int, Vector3> at) { Vector3? best = null; foreach (int s in (int[])[-1, 1]) if (t.End(s) == "" && is_(s) && (best is not { } b || Far(at(s), h.Feet) < Far(b, h.Feet))) best = at(s); return best is { } p ? (what, p) : null; }
        bool Hung(int s) => w.Fact("marsh.frame." + Truce.Name(s)) != ""; bool held = t.Gong(-1) == "held" || t.Gong(1) == "held";
        if (dark && Nearest("[look] Strike the gong, and they go home. Walk, and keep your blade in its sheath", Hung, Truce.Bell) is { } strikes) return strikes;
        if (held && Nearest("[look] Hang the gong up in its frame", s => !Hung(s), Truce.Bell) is { } hangs) return hangs;
        if (Nearest("[look] Reach into the mud for the gong. Walk slowly", s => !Hung(s) && t.Gong(s) == "", s => Ground.On(Marsh.Hole(s), .1f)) is { } lifts) return lifts;
        // One can have carried the gong of the one side to the frame of the other.
        if (Nearest("[look] Reach into the mud for the other gong. Walk slowly", s => t.Gong(s) == "", s => Ground.On(Marsh.Hole(s), .1f)) is { } other) return other;
        return ("Wait for the night. By day nobody is here to hear the gong", Truce.Bell(t.End(-1) == "" ? -1 : 1));
    }

    private static (string, Vector3)? AtIce(ProjectGame w)
    {
        string comb = w.Fact("sister.comb"); if (!Sister.Open(w)) return w.Fact("sister.cord") == "" ? ("[look] Look at the red cord in the ice", Sister.Door) : WarmBreath.Has(w) ? ("[look] Breathe on the ice until it is open", Sister.Door) : null;
        if (comb == "laid" || comb == "" && w.Fact("harp.end") == "heard" && w.Fact("sister.empty") != "") return null; var next = Sister.Handles(w).FirstOrDefault(); if (w.Fact("harp.end") != "heard" && comb == "taken") return null;
        return ("[look] " + (next != null ? next.Text : "Go in to her through the ice"), next?.At ?? Sister.Door);
    }

    private static (string, Vector3)? OnStones(ProjectGame w)
    {
        if (!Hands.Has(w, "leap") || w.Fact("windstones.all") != "") return null; var next = WindStones.Handles(w).FirstOrDefault(x => w.Fact(x.Id) == ""); return next != null ? ("[look] " + next.Text, next.At) : WindStones.Onward(w.Hunter.Feet);
    }

    private static (string, Vector3)? InSaddle(ProjectGame w) => !Hands.Has(w, "guard") ? null : !Saddle.Held(w) ? ("[guard] Go past the man with the shield, stand close in front of him with your face to the wind, and hold three gusts", Saddle.Front) : w.Fact("saddle.hat") == "" && Saddle.Handles(w).FirstOrDefault(x => x.Id == "saddle.hat") is { } hat ? ("[look] Look at the hat he has left", hat.At) : null;

    private static (string, Vector3)? OnRoad(ProjectGame w)
    {
        var n = Nights.Of(w);
        if (n.Three.Mood is Asks.Asks or Asks.Waits && Far(n.Three.Men[0].Feet, w.Hunter.Feet) < 26) return ("They want your sword. [look] Share your rice, [guard] refuse, or walk past them", n.Three.Men[0].Heart); if (n.Three.Mood is Asks.Ready or Asks.Fights) return ("[guard] Beat his blade aside twice, and it is over", n.Three.Men[0].Heart);
        if (n.Three.Mood == Asks.Shares && w.Fact("road.fourth") == "") return ("[look] Take the fourth part", n.Three.Cloth);
        return n.Lost.Mood switch
        {
            Alone.Drills => ("[guard] Turn away all three strokes, and do not strike back", n.Lost.Heart), Alone.Listens => ("It waits for an order. Walk away, and it follows. [guard] Hold the blade up before it, and it stays", n.Lost.Heart), Alone.Fights or Alone.Reels => ("[guard] Turn its spear away, then cut", n.Lost.Heart), _ => OnWheel(n.Wheel)
        };
    }
    private static (string, Vector3)? OnWheel(Wheel r) => r.Mood switch { Rolls.Comes or Rolls.Turns or Rolls.Passes => ("[guard] Turn the wheel away until it falls over, or step off the road", r.Heart), Rolls.Lies => ("[look] Put the wheel up again, or leave it", r.Heart), _ => null };
}
