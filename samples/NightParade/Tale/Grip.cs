using Mantis.Game;
using static Mantis.Game.PlayerButtons;

namespace MantisProject.Tale;

/// <summary>
/// What hands on a controller can not do at the same time, and what a tired finger does not want to: a tap on the key for running or for going low
/// stays until the next tap, and the cross takes out the bow and the lantern. It works the same on the keys.
/// </summary>
internal sealed class Grip
{
    private const int Tap = 15;
    private Latch _run, _low; private int _lean;

    public PlayerCommand Take(PlayerCommand input, bool reading)
    {
        // In a menu and on the scroll the cross goes left and right.
        if (reading)
        {
            double Way(PlayerButtons back, PlayerButtons on, double stick) => (input.Held & back) != 0 ? 1 : (input.Held & on) != 0 ? -1 : stick;
            input = input with { MoveX = input.Lean != 0 ? Math.Sign(input.Lean) : input.MoveX, MoveY = Way(Vault, Use, input.MoveY), Pressed = input.Pressed & ~Use };
        }
        int lean = reading ? 0 : Math.Sign(input.Lean); var cross = lean > 0 ? Inventory : lean < 0 ? Prone : None;
        input = input with { Lean = 0, Held = input.Held | cross, Pressed = input.Pressed | (lean != _lean ? cross : None) }; _lean = lean;
        // Who stands still has stopped running, and nobody runs or leaps on his knees.
        bool run = _run.Take(input, Sprint), low = _low.Take(input, Crouch); if (input.MoveY < .3 || reading) _run.On = false; if (reading || (input.Pressed & (Jump | Sprint)) != 0) _low.On = false; if ((input.Pressed & Crouch) != 0) _run.On = false;
        return input with { Held = input.Held | (run && _run.On ? Sprint : None) | (low && _low.On ? Crouch : None) };
    }
    public void Loose() => (_run, _low, _lean) = (default, default, 0);

    private struct Latch
    {
        public bool On; private bool _was, _down; private int _for;
        public bool Take(PlayerCommand input, PlayerButtons key)
        {
            bool held = (input.Held & key) != 0, pressed = (input.Pressed & key) != 0;
            if (pressed) (_was, On, _down, _for) = (On, false, true, 0);
            if (_down) { _for++; if (!held) { On = !_was && _for <= Tap; _down = false; } }
            return On;
        }
    }
}
