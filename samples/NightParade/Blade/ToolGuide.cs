using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>For the tests: hands that fight with something else than the blade whenever they can. "bow" shoots from a few metres, "lamp" throws the burning lantern and fetches it again, "hold" only holds it up, "set" sets it down as a bait, "dog" sends the dog as often as it goes, "charm" throws papers with a name.</summary>
/// <param name="only">They use nothing else, and answer every blow. Otherwise they say nothing when it does not fit, and somebody else plays.</param>
internal sealed class ToolGuide(string tool, bool only)
{
    private int _holds, _waits;
    public PlayerCommand? Press(ProjectGame g, MantisProject.Foe foe)
    {
        var h = g.Hunter; if (h.Act == Act.Held) return only ? g.Tick % 14 == 0 ? new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire) : default(PlayerCommand) : null; if (_waits > 0) _waits--;
        var goal = foe.Heart; var to_ = foe.Feet; if (foe.Soon is >= 0 and < 9 && h.Act != Act.Thrown) return !only ? null : foe.CanTurn && !h.Bow.Out ? Aims() with { Held = PlayerButtons.Aim } : new(MoveX: 1, Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump);
        if (tool == "lamp" && foe is Great.Nurse { Spent: false } she)
        {
            // She herself, in the second half, while there is light and nothing creeps near the feet. Then she tears at the fire, and somebody has to be there with the blade.
            if (h.Lamp.Yours && (!she.Late || she.Dark || she.Open || she.Turns < 50) || h.Lamp.Where != LampAt.Hand && she.Roots_.Any(r => r.Alive && Far(r.Tip, h.Feet) < 2.4f)) return null;
        }
        float far = Far(to_, h.Feet); var aim = Aims(); var d = goal - h.Eyes; double pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; bool on = Math.Abs(aim.LookX) < .006 && Math.Abs(pitch) < .03;
        if (h.Lamp.Winds > 0) return aim with { Held = HandLamp.Key }; // The eyes stay there until it has left the hand.
        switch (tool)
        {
            case "bow":
                if (!h.Bow.Owned) { h.Bow.Give(); return only ? aim : null; } if (h.Bow.Arrows == 0) { if (!only) return h.Bow.Out && h.Bow.Change == 0 ? aim with { Held = Bow.Key, Pressed = Bow.Key } : null; h.Bow.Arrows = Bow.Quiver; }
                if (!only && far < 3.2f) return h.Bow.Out && h.Bow.Change == 0 ? aim with { Held = Bow.Key, Pressed = Bow.Key } : null; if (!h.Bow.Out) return h.Bow.Change > 0 || !only && far < 5 ? only ? aim : null : aim with { Held = Bow.Key, Pressed = Bow.Key };
                return aim with { MoveY = far < 5 ? -1 : far > 16 ? 1 : 0, Held = h.Bow.Drawn > 46 && on ? 0 : PlayerButtons.Fire, Pressed = h.Bow.Drawn == 0 ? PlayerButtons.Fire : 0 };
            case "dog":
                if (g.Dog.Ready && far < 7 && g.Tick % 20 == 0) return aim with { Held = PlayerButtons.Vault, Pressed = PlayerButtons.Vault }; return only ? aim with { MoveY = far > 4 ? 1 : far < 2 ? -1 : 0 } : null;
            case "charm": if (only) { g.Charms = Math.Max(g.Charms, 3); if (g.Named < 0) g.Named = 0; } if (g.Charms > 0 && g.Tick % 60 == 0 && on) return aim with { Held = PlayerButtons.Use, Pressed = PlayerButtons.Use }; return only ? aim with { MoveY = far > 6 ? 1 : 0 } : null;
            case "call":
                if (Called.Of(g).Next(g) is { Length: > 0 } && foe.Soon < 0 && (!foe.Open || !foe.Cuttable) && g.Tick % 20 == 0) { if (h.Bow.Out) return null; return aim with { Held = PlayerButtons.Aim | PlayerButtons.Reload, Pressed = PlayerButtons.Reload }; } return only ? aim with { MoveY = far > 4 ? 1 : 0 } : null;
            case "set" when foe.Open || h.Lamp.Taken: return only ? aim : null;
            case "set" when !h.Lamp.Yours && h.Lamp.Lit: return aim with { MoveY = Far(h.Lamp.At, h.Feet) < 2.8f ? -1 : 0, Held = PlayerButtons.Crouch };
            case "set" when h.Lamp.Yours && h.Lamp.Iced > 0: return null;
            case "set" or "lamp" when !only && h.Lamp.Yours && !h.Lamp.Lit: bool taps = g.Tick % 24 == 0; return aim with { Held = taps ? HandLamp.Key : 0, Pressed = taps ? HandLamp.Key : 0 };
            case "set" when h.Lamp.Yours: if (far > 12) return only ? aim with { MoveY = 1 } : null; bool sets = h.Lamp.Where == LampAt.Hand && g.Tick % 20 == 0; return aim with { MoveY = far < 3 ? -1 : 0, Held = HandLamp.Key | (sets ? PlayerButtons.Interact : 0), Pressed = sets ? PlayerButtons.Interact : 0 };
            default:
                if (!h.Lamp.Yours)
                {
                    // It lies somewhere, and is taken up when one comes by.
                    if (only) { if (h.Lamp.Where == LampAt.Ground && h.Lamp.Burns == 0) h.Lamp.Take(); return aim; } if (h.Lamp.Where != LampAt.Ground || h.Lamp.Burns > 0 || foe.Soon >= 0 || Far(h.Lamp.At, h.Feet) > (foe is Great.Nurse ? 14 : 6)) return null;
                    var to = h.Lamp.At - h.Eyes; double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); return new(MoveY: Math.Abs(turn) < .6 ? 1 : 0, LookX: -Math.Clamp(turn * .22, -.13, .13), Held: g.Tick % 20 == 0 && h.Lamp.Near ? PlayerButtons.Interact : 0, Pressed: g.Tick % 20 == 0 && h.Lamp.Near ? PlayerButtons.Interact : 0);
                }
                if (only) h.Lamp.Lit = true; else if (!h.Lamp.Lit || tool == "lamp" && (far > (foe is Great.Nurse { Late: true } ? 12 : 5.5f) || _waits > 0) || tool == "hold" && g.Tick % 400 > 150) return null;
                _holds = h.Lamp.Where == LampAt.Hand ? _holds + 1 : 0; bool throws = tool == "lamp" && _holds > 12 && on && far < 6.1f; if (throws) _waits = 240;
                return aim with { MoveY = far > 3.2f ? 1 : far < 2 ? -1 : 0, Held = HandLamp.Key | (throws ? PlayerButtons.Fire : 0), Pressed = throws ? PlayerButtons.Fire : 0 };
        }
        PlayerCommand Aims() { var t = goal - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-t.X, -t.Z) - h.Yaw, Math.Tau), up = Math.Atan2(t.Y, Math.Sqrt(t.X * t.X + t.Z * t.Z)) - h.Pitch; return new(LookX: -Math.Clamp(yaw * .22, -.13, .13), LookY: Math.Clamp(up * .2, -.05, .05)); }
    }
}
