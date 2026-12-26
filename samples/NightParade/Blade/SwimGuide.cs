using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody who wades into the pond of the mill, goes under, swims a round close over the ground, and comes up for air when there is little left. With "stays" nobody comes up.</summary>
internal sealed class SwimGuide(bool stays = false)
{
    private int _ticks; private bool _up; private float _turn;
    /// <summary>How often this one went under, and how deep the eyes were.</summary>
    public int Went { get; private set; } public float Deepest { get; private set; } public bool Was { get; private set; }

    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; _ticks++; if (h.Under && !Was) Went++; Was = h.Under; if (h.Under) Deepest = MathF.Max(Deepest, h.Surface - h.Eyes.Y); if (h.Guard < 22 && !stays) _up = true; if (h.Guard > 96) _up = false;
        var m = Yokai.MillPond.Middle; float round = h.Swims ? 3.4f : 0; if (h.Under) _turn += .0045f; var (s, c) = SinCos(_turn); var goal = m + new Vector3(s * round, 0, c * round); var to = goal - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau);
        double pitch = (h.Under ? _up ? .7 : h.Surface - h.Eyes.Y < .55f ? -.38 : -.06 : -.12) - h.Pitch; bool deep = !h.Swims && Deep.Depth(w, h.Feet) > 1.0f, down = !_up && (deep || h.Swims && h.Surface - h.Eyes.Y < .45f);
        return new(MoveY: Math.Abs(yaw) < .9 ? h.Swims || !deep ? 1 : 0 : 0, LookX: -Math.Clamp(yaw * .06, -.03, .03), LookY: Math.Clamp(pitch * .04, -.012, .012), Held: (down ? PlayerButtons.Crouch : 0) | (_up ? PlayerButtons.Jump : 0));
    }
}
