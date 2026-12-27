using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody who throws the rope at the rim of the gorge, swings until it carries them through the water, and lets go over <see cref="WaterShelf"/>. With "climbs" this one goes up and down the rope instead.</summary>
internal sealed class RopeGuide(bool climbs = false)
{
    private int _ticks, _hung, _off; private bool _was;
    public int Throws { get; private set; } public int Swings { get; private set; } public bool There { get; private set; } public float Fastest { get; private set; } public float Highest { get; private set; } = 99; public float Lowest { get; private set; }

    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; _ticks++; if (h.Hanging && !_was) Swings++; _was = h.Hanging; Fastest = MathF.Max(Fastest, Length(h.Swung) * 60); if (h.Hanging) (Highest, Lowest) = (MathF.Min(Highest, h.Rope_), MathF.Max(Lowest, h.Rope_));
        if (!h.Hanging && !h.Leaping && WaterShelf.On(h.Feet) && !climbs) There = true; if (There) return Turn(h, WaterShelf.Middle + new Vector3(.7f, .5f, -1), default);
        if (!h.Roped) { _hung = 0; if (_off > 0) { _off--; return default; } if (h.Leaping) return default; var to = WaterShelf.Beam.At; bool sees = w.Offer?.Id.StartsWith("rope.") == true; if (sees && _ticks % 20 == 0 && _ticks > 40) { Throws++; return new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact); } return Turn(h, to, default); }
        var goal = WaterShelf.Middle with { Y = h.Eyes.Y - .6f };
        if (!h.Hanging) { var aims = Turn(h, goal, default); bool faces = Math.Abs(aims.LookX) < .004, jump = h.Ties > Hunter.Tight + 20 && faces && _ticks % 10 == 0; return aims with { MoveY = 0, Held = jump ? PlayerButtons.Jump : 0, Pressed = jump ? PlayerButtons.Jump : 0 }; }
        _hung++; if (climbs) { bool up = _hung % 900 < 640; return Turn(h, h.Eyes + Scale(h.Ahead, 1) + new Vector3(0, up ? 1.1f : -1.2f, 0), new(0, 0, 1)); }
        // Along with the swing, and the hands open where the shelf comes up below.
        var flat = Flat(h.Swung); var line = Unit(Flat(goal - h.Feet)); bool forth = Dot(flat, line) > 0; float gone = Far(h.Feet, WaterShelf.Middle); bool lets = forth && gone < 2.6f && Dot(flat, line) > .01f; if (lets) _off = 60;
        return Turn(h, goal, new(0, 0, forth ? 1 : -1)) with { Held = lets ? PlayerButtons.Jump : 0, Pressed = lets ? PlayerButtons.Jump : 0 };
    }
    private static PlayerCommand Turn(Hunter h, Vector3 at, Vector3 move)
    {
        var to = at - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(to.Y, Length(Flat(to))) - h.Pitch; return new(MoveX: move.X, MoveY: move.Z, LookX: -Math.Clamp(yaw * .10, -.05, .05), LookY: Math.Clamp(pitch * .06, -.03, .03));
    }
}
