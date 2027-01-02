using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>For the tests: what somebody with the whole belt does beside the blade. They shoot while the foe is still far, and when it comes near and nothing is about to land they throw the burning lantern, once in a while, and fetch it again. They say nothing when none of it fits, and then whoever plays goes on with the blade.</summary>
internal sealed class Handy(int seed)
{
    private readonly ToolGuide _bow = new("bow", false), _lamp = new("lamp", false); private int _since = 300 + seed * 37 % 400, _far, _stuck, _leaves; private bool _throws;
    /// <summary>How long they wait between two throws. Nobody sees the dark gladly.</summary>
    private const int Rests = 60 * 14;

    public PlayerCommand? Press(ProjectGame g, Foe? foe)
    {
        var h = g.Hunter; if (foe == null) return h.Bow.Out && h.Bow.Change == 0 && h.Act == Act.Ready && g.Tick % 20 == 0 ? new(Held: Bow.Key, Pressed: Bow.Key) : null; // Nobody is left: both hands for what comes next.
        if (h.Act is Act.Held or Act.Down || g.Reading || h.Seated) { _throws = false; return null; }
        _since++; float far = Far(foe.Feet, h.Feet); _far = far > 6 ? _far + 1 : 0;
        // Under the mill the eyes belong to the roots. There only oil helps, and the other hands know when.
        if (foe is Great.Nurse) return h.Lamp.Yours ? _lamp.Press(g, foe) : Fetches(g, foe);
        // The bow first: it has to be away again before the hands are free.
        if (h.Bow.Out || h.Bow.Change > 0) return _bow.Press(g, foe);
        if (h.Bow.Owned && h.Bow.Arrows > 0 && _far > 20 && far < 18 && foe.Reachable && !_throws) return _bow.Press(g, foe);
        // Whoever lives on fire gets none, and a lantern that somebody else carries cannot be thrown.
        if (foe is Yokai.Spirit || h.Lamp.Taken || h.Lamp.Iced > 0) { _throws = false; return null; }
        if (!h.Lamp.Yours) { _throws = false; return Fetches(g, foe); }
        if (!_throws && _since > Rests && far is > 2.4f and < 5.2f && foe.Soon < 0 && foe.Reachable) (_throws, _since) = (true, 0);
        if (_throws && (_since > 150 || foe.Soon is >= 0 and < 20 || h.Lamp.Winds > 0 && h.Lamp.Where != LampAt.Hand)) _throws = false;
        return _throws || h.Lamp.Winds > 0 ? _lamp.Press(g, foe) : null;
    }

    /// <summary>There may be a rail or a wall before the lantern. Whoever does not get on leaves it lying for a while: the dog brings it.</summary>
    private PlayerCommand? Fetches(ProjectGame g, Foe foe)
    {
        if (_leaves > 0) { _leaves--; return null; } var h = g.Hunter; var fetch = _lamp.Press(g, foe); _stuck = fetch is { MoveY: > 0 } && h.Act == Act.Ready && Far(h.Feet, h.FeetBefore) < .004f ? _stuck + 1 : Math.Max(0, _stuck - 1); if (_stuck > 80) (_stuck, _leaves) = (0, 60 * 20); return fetch;
    }
}
