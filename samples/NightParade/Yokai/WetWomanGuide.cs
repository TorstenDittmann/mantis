using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Blade;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

/// <summary>
/// Somebody who comes down the road in the rain. They run straight on with the child ("runs"), walk in a circle ("circle"), leave the stone and stand on the flat rocks ("stone"), go back in their own prints
/// and step aside ("back"), do not take it ("refuses"), bring it back to the pool ("gives"), put it down at once and fight ("down"), or stand beside the child while they fight ("beside").
/// They know what one sees: the woman, their own prints, the rocks, and how heavy it is.
/// </summary>
internal sealed class WetWomanGuide(string how)
{
    public static Vector3 Start => new(-1222, 0, 597);
    public bool Woke { get; private set; } public bool Crossed { get; private set; } public float Nearest { get; private set; } = 99; public readonly List<string> Moods = [];
    private int _leg, _held; private readonly SeededRandom _dice = new(5);
    private static readonly (float X, float Z)[] Road = [(-1258, 599.5f), (-1272, 600), (-1290, 600), (-1330, 599), (-1380, 598), (-1420, 598)];

    public PlayerCommand Press(ProjectGame w)
    {
        var n = WetWoman.Of(w); var h = w.Hunter; if (Moods.Count == 0 || Moods[^1] != n.Mood.ToString()) Moods.Add(n.Mood.ToString()); Woke |= w.Fact("wet.nights") != ""; Crossed |= n.Knot != null; if (n.Mood is Wets.Reads or Wets.Seeks) Nearest = MathF.Min(Nearest, Far(n.Feet, h.Feet)); if (_held > 0) _held--;
        PlayerButtons held = 0, pressed = 0; Vector3? to = null; var look = n.Feet + new Vector3(0, .9f, 0); double go = 0, side = 0; bool run = false;
        void Use(string id) { if (w.Offer?.Id == id && _held == 0) { pressed |= PlayerButtons.Interact; held |= PlayerButtons.Interact; _held = 40; } }
        void Walk(params (float X, float Z)[] way) { if (_leg >= way.Length) return; var p = new Vector3(way[_leg].X, 0, way[_leg].Z); if (Far(p, h.Feet) < .45f) { _leg++; Walk(way); return; } to = p; }
        if (n.Mood is Wets.Away or Wets.Washes && !n.Carried && w.Fact("wet") == "") { _leg = 0; if (n.Mood == Wets.Washes) { if (Far(h.Feet, n.Feet) > 5) to = n.Feet; } else if (Woke) to = null; else to = new(-1246, 0, 599); }
        else if (n.Mood == Wets.Offers && !n.Carried) { if (how == "refuses") Walk((-1262, 599), (-1290, 600), (-1360, 598), (-1400, 598)); else { if (Far(h.Feet, n.Feet) > 2.4f) to = n.Feet; Use("wet.take"); } }
        else if (n.Mood == Wets.Lies) { if (how == "circle" && n.Carried) { look = n.Feet; if (Far(h.Feet, n.Feet) > 2.3f) to = n.Feet; Use("wet.back"); } else if (how == "beside" && n.Lies_ is { } child) { look = child; if (Far(h.Feet, child) > 1.2f) to = child; Use("wet.child"); } else { look = n.Knot ?? n.Feet; if (Far(h.Feet, look) > 1.6f) to = look; Use("wet.bind"); } }
        else if (n.Mood is Wets.Circles or Wets.Lunges or Wets.Sweeps or Wets.Reels) Fights(w, n, h, ref to, ref look, ref held, ref pressed, ref side);
        else switch (how)
        {
            case "refuses": Walk((-1262, 599), (-1290, 600), (-1360, 598), (-1400, 598)); break;
            case "runs": Walk(Road); run = true; break;
            case "down" or "beside": if (n.Carried) { look = h.Eyes + Scale(h.Ahead, 3); Use("wet.down"); } break;
            case "circle":
                // Out onto the road, and then in a ring of seven steps, over and over.
                if (_leg < 1) Walk((-1258, 596.5f)); else { float a = (_leg - 1) * .5f; var (s, c) = SinCos(a); var p = new Vector3(-1261.2f + 1.45f * c, 0, 596.5f + 1.45f * s); if (Far(p, h.Feet) < .4f && _leg < 27) _leg++; if (_leg < 27) to = p; else if (_leg < 40) Walk([.. Enumerable.Repeat((0f, 0f), 27), (-1268, 598), (-1284, 600), (-1300, 600), (-1330, 599)]); }
                break;
            case "stone":
                if (n.Carried) { if (n.Walked < 60) Walk(Road); else { look = h.Eyes + Scale(h.Ahead, 3); Use("wet.sleeves"); } }
                else if (n.Mood is Wets.Reads or Wets.Seeks or Wets.Under) { _leg = Math.Max(_leg, 20); var p = Ground.On(new(-1262.4f, 0, 593)); if (Far(p, h.Feet) > .5f) to = p; } break;
            case "back":
                // Along the road, back in the same prints, and a long step onto the rocks.
                if (n.Walked < 1) _leg = 0; Walk((-1252, 599), (-1262.6f, 598), (-1271, 598.4f), (-1262.6f, 598), (-1262.4f, 593)); if (_leg >= 5) { look = h.Eyes + new Vector3(0, -.2f, 3); if (n.Mood == Wets.Under && n.Ticks < 900 && Moods.Contains("Seeks")) Use("wet.sleeves"); } break;
            case "gives": Walk((-1258, 599), (-1272, 599.5f), (-1274, 604.5f), (-1264, 606), (WetWoman.Bath.X, WetWoman.Bath.Z - 1.6f)); if (_leg >= 5) { look = WetWoman.Bath; Use("wet.shore"); } break;
        }
        if (to is { } goal) { look = goal with { Y = h.Eyes.Y - .3f }; go = 1; if (n.Mood == Wets.Offers && how != "refuses") look = n.Feet + new Vector3(0, 1.1f, 0); if (run) held |= PlayerButtons.Sprint; }
        var d = look - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; if (Math.Abs(yaw) > .5) go *= .25;
        return new(MoveX: side, MoveY: go, LookX: -Math.Clamp(yaw * .22, -.09, .09), LookY: Math.Clamp(pitch * .14, -.05, .05), Held: held, Pressed: pressed);
    }
    // They look at her head, cut at what comes near, step aside when she rears, and cut the ring before it is shut.
    private bool _ducks;
    private void Fights(ProjectGame w, WetWoman n, Hunter h, ref Vector3? to, ref Vector3 look, ref PlayerButtons held, ref PlayerButtons pressed, ref double side)
    {
        look = n.Head; if (how == "beside" && n.Lies_ is { } child && Far(child, h.Feet) > 1.9f) { to = child; }
        var near = n.Body.Skip(2).Select(b => Mix(b.A, b.B, .5f)).MinBy(p => Far(p, h.Feet)); if (n.Mood == Wets.Lunges) { if (n.Ticks == WetWoman.Rears + 4 && _dice.Range(0f, 1) < .8f) { side = 1; pressed |= PlayerButtons.Jump; held |= PlayerButtons.Jump; } if (n.Ticks > WetWoman.Darts + 6 && w.Tick % 34 == 0) { pressed |= PlayerButtons.Fire; held |= PlayerButtons.Fire; } return; }
        if (n.Mood == Wets.Sweeps) { if (n.Ticks == 1) _ducks = _dice.Range(0f, 1) < .8f; if (_ducks && n.Ticks > 26) held |= PlayerButtons.Crouch; return; }
        if (n.Mood == Wets.Reels) { if (Far(n.Head, h.Feet) > 1.7f) { to = n.Feet; } if (w.Tick % 34 == 0) { pressed |= PlayerButtons.Fire; held |= PlayerButtons.Fire; } return; }
        if (Far(near, h.Feet) < 2.3f) { look = near; if (w.Tick % 40 == 0 && Dot(h.Ahead, Unit(Flat(near - h.Feet))) > .85f && !(how == "beside" && n.Lies_ is { } c && Dot(h.Ahead, Unit(Flat(c - h.Feet))) > .2f)) { pressed |= PlayerButtons.Fire; held |= PlayerButtons.Fire; } }
    }
}
