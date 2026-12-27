using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>Somebody who has seen the light in the bank: wades into the pond, goes under, swims to it and on, gets out in the room, takes the sandals from the bench and swims back with them. It does what a person does with the keys.</summary>
internal sealed class UnderDamGuide
{
    private int _leg, _ticks, _wait; private bool _was;
    /// <summary>How much breath was left at the least, how long the way in took, and what has been done so far.</summary>
    public float Least { get; private set; } = 100; public int In { get; private set; } public int Out { get; private set; } public bool Been { get; private set; } public bool Back { get; private set; }

    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; _ticks++; if (_wait > 0) _wait--; var q = UnderDam.In(h.Eyes); var n = UnderDam.Of(w); PlayerButtons held = 0, pressed = 0; if (h.Under) Least = Math.Min(Least, h.Guard); bool has = UnderDam.Has(w);
        // Whoever has loaded a game in the middle of it looks about first: how far along the way, and are the sandals in the bag?
        if (_ticks == 1 && has) Been = true;
        if (_ticks == 1 && h.Swims && q.X > UnderDam.Way[0].X) for (int i = 1; i < UnderDam.Way.Length; i++) if (Length(UnderDam.Way[i] - q) < Length(UnderDam.Way[_leg] - q)) _leg = i;
        if (n.Dry != _was) { _was = n.Dry; if (n.Dry) (Been, In, _ticks) = (true, _ticks, 0); else (_leg, _ticks) = (UnderDam.Way.Length - 1, 0); }
        if (n.Dry)
        {
            var bench = UnderDam.At(UnderDam.Bench.X, UnderDam.Bench.Z, UnderDam.Floor + .42f); var stands = UnderDam.At(26.85f, -.32f, UnderDam.Floor); var goal = has ? UnderDam.At(UnderDam.PoolU, 0, UnderDam.Floor) : stands; bool near = !has && Far(goal, h.Feet) < .35f;
            if (near && _wait == 0 && (w.Offer?.Id is "under.turn" or "under.take" || UnderDam.Asks(w))) { held = pressed = PlayerButtons.Interact; _wait = 60; }
            return Move(h, near ? bench : goal with { Y = h.Eyes.Y - .3f }, near ? 0 : .8, held, pressed);
        }
        if (h.Swims)
        {
            if (!has && !Been)
            {
                while (_leg < UnderDam.Way.Length && q.X > 4.6f && Length(UnderDam.At(UnderDam.Way[_leg].X, UnderDam.Way[_leg].Z, UnderDam.Way[_leg].Y) - h.Eyes) < .45f) _leg++;
                if (_leg == 0) { var before = UnderDam.At(4.6f, 0, -1.0f); if (Length(before - h.Eyes) > .5f && (q.X < 4.4f || q.Y > -.6f)) return Move(h, before, 1, h.Eyes.Y > MillPond.Level - .8f ? PlayerButtons.Crouch : 0, 0); }
                if (_leg >= UnderDam.Way.Length) return Move(h, UnderDam.At(24.4f, 0, .35f), h.Under ? .1 : 1, PlayerButtons.Jump, 0);
                return Move(h, UnderDam.At(UnderDam.Way[_leg].X, UnderDam.Way[_leg].Z, UnderDam.Way[_leg].Y), 1, 0, 0);
            }
            while (_leg >= 0 && Length(UnderDam.At(UnderDam.Way[_leg].X, UnderDam.Way[_leg].Z, UnderDam.Way[_leg].Y) - h.Eyes) < .45f) _leg--;
            if (_leg < 0) { if (Out == 0) Out = _ticks; return Move(h, MillersDaughter.Bank with { Y = MillPond.Level + .3f }, 1, PlayerButtons.Jump, 0); }
            return Move(h, UnderDam.At(UnderDam.Way[_leg].X, UnderDam.Way[_leg].Z, UnderDam.Way[_leg].Y), 1, _leg == UnderDam.Way.Length - 1 ? PlayerButtons.Crouch : 0, 0);
        }
        if (Been) { Back |= Blade.Deep.Depth(w, h.Feet) < .3f; return Back ? default : Move(h, MillersDaughter.Bank with { Y = h.Eyes.Y }, 1, 0, 0); }
        bool deep = Blade.Deep.Depth(w, h.Feet) > 1.0f; return Move(h, UnderDam.At(3.4f, 0, 0) with { Y = h.Eyes.Y - .4f }, 1, deep ? PlayerButtons.Crouch : 0, 0);
    }
    private static PlayerCommand Move(Blade.Hunter h, Vector3 to, double pace, PlayerButtons held, PlayerButtons pressed)
    {
        var d = to - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch;
        return new(MoveY: Math.Abs(yaw) < .7 ? pace : pace * .1, LookX: -Math.Clamp(yaw * .10, -.05, .05), LookY: Math.Clamp(pitch * .10, -.05, .05), Held: held, Pressed: pressed);
    }
}
