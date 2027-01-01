using Mantis.Game;
using Vector3 = System.Numerics.Vector3;

namespace MantisProject.Blade;

/// <summary>For the tests: hands that fight without knowing the foe. "strikes" goes at it and cuts, whatever comes. "signs" sees what the picture shows: whether a blade turns the blow, the strokes on the ground, the goal and its mark, and answers three of four in time.</summary>
internal sealed class Reader(string does, int seed)
{
    private readonly Mantis.Core.SeededRandom _dice = new(seed, 9); private int _was = -1, _holds, _stuck; private bool _late; private System.Numerics.Vector3 _at;
    public PlayerCommand Press(ProjectGame g, MantisProject.Foe foe)
    {
        var h = g.Hunter; if (h.Act == Act.Held) return g.Tick % 14 == 0 ? new(Held: PlayerButtons.Fire, Pressed: PlayerButtons.Fire) : default; if (h.Act == Act.Thrown) return g.Tick % 40 == 0 ? new(MoveX: 1, Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default;
        bool signs = does == "signs"; var goal = signs ? MantisProject.Tale.Goals.Current(g) : null; string words = goal?.Do ?? "", line = g.LineTicks > 0 ? g.Line : ""; var at = goal?.At ?? foe.Heart; var d = (words.StartsWith("Look at") ? at : foe.Heart) - h.Eyes; float far = Exact.Far(foe.Feet, h.Feet), near = Exact.Far(at, h.Feet);
        if (signs && foe.Soon >= 0 && !words.StartsWith("Look at")) d = MantisProject.Exact.Mix(foe.Heart, foe.Head, Exact.Far(foe.Heart, foe.Head) > 1 ? 1 : .6f) - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; var c = new PlayerCommand(LookX: -Math.Clamp(yaw * .2, -.13, .13), LookY: Math.Clamp(pitch * .15, -.08, .08)); bool faces = Math.Abs(yaw) < .5;
        if (!signs) return Cuts(c, g.Tick % 30 == 0);
        bool Says(string part) => words.Contains(part) || line.Contains(part); bool beat = g.Tick % 30 == 0, open = foe.Open;
        int soon = foe.Seized > 0 ? -1 : foe.Soon; if (soon >= 0 && (_was < 0 || soon > _was)) _late = _dice.Value() > .78f; _was = soon; if (_late) soon = -1; bool turns = foe.CanTurn && !words.StartsWith("[step]") && !words.Contains("opens its arms");
        if (turns && soon is >= 0 and < 7) _holds = (int)g.Tick + 14; if (h.SinceParry < 3) _holds = 0; if (g.Tick < _holds) return c with { Held = PlayerButtons.Aim };
        if (!_late && !turns && foe.Marks is { } lands && lands.In > -lands.Stays && lands.Leave(h.Feet) is { Out: < .35f } leave) { if (lands.Of - lands.In <= 20) return c; var (x, y) = Steers(leave.Way); c = c with { MoveX = x, MoveY = y }; return lands.In is < 9 and > 3 && leave.Out < 0 ? c with { Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump } : c; }
        if (!turns && soon == 6) return c with { MoveX = 1, Held = PlayerButtons.Jump, Pressed = PlayerButtons.Jump };
        if (words.StartsWith("It opens its arms")) return soon is >= 0 and < 24 ? Cuts(c, g.Tick % 12 == 0) : c with { MoveY = far > 2.6f ? 1 : 0 };
        if (words.StartsWith("Its last blow")) return Cuts(c, h.SinceParry < 40 && g.Tick % 8 == 0) with { MoveY = far > 2.8f ? 1 : 0 };
        if (signs && g.Ape.Stones.FirstOrDefault(s => !s.Returned) is { } stone && !_late) { float left = System.Numerics.Vector3.Distance(stone.At, h.Eyes) / MathF.Max(.01f, stone.Speed.Length()); return Faces(stone.At) with { Held = left < 7 ? PlayerButtons.Aim : 0 }; } if (words.Contains("stone back")) return c;
        // The words on top, one kind after the other, as somebody does them who reads them for the first time.
        if (open && words.Contains("[fire]")) return Cuts(c, beat);
        if (words.StartsWith("[look]") && words.Contains("Hold:")) return Goes(at, 1.3f, at) with { Held = near < 1.8f ? PlayerButtons.Interact : 0 };
        if (words.StartsWith("[look] Strike the drum")) { bool beats = g.Offer?.Id == "lid.drum" && g.Tick % 60 == 0; return Goes(at, 1.2f, at) with { Held = beats ? PlayerButtons.Interact : 0, Pressed = beats ? PlayerButtons.Interact : 0 }; }
        if (words.StartsWith("[low] It goes")) { var to = Goes(at, 2, foe.Heart); return to with { Held = to.Held | PlayerButtons.Crouch }; }
        if (words.StartsWith("[low] Kneel") || words.StartsWith("[low] Stay low")) return c with { Held = PlayerButtons.Crouch };
        if (words.StartsWith("[look]")) { bool takes = g.Offer is { } offer && System.Numerics.Vector3.Distance(offer.At, at) < .8f && g.Tick % 24 == 0; return Goes(at, 1.2f, at) with { Held = takes ? PlayerButtons.Interact : 0, Pressed = takes ? PlayerButtons.Interact : 0 }; }
        if (words.StartsWith("[charm]")) return g.Tick % 60 == 0 && faces ? Faces(at) with { Held = PlayerButtons.Use, Pressed = PlayerButtons.Use } : Faces(at) with { MoveY = far > 8 ? 1 : 0 };
        if (words.StartsWith("[dog]")) return Goes(at, 3, at) with { Held = g.Tick % 40 == 0 ? PlayerButtons.Vault : 0, Pressed = g.Tick % 40 == 0 ? PlayerButtons.Vault : 0 };
        if (words.StartsWith("[lamp]")) { if (g.Tick % 60 < 2) return c with { Held = HandLamp.Key, Pressed = g.Tick % 60 == 0 ? HandLamp.Key : 0 }; }
        if (words.Contains("Hold it up [lamp]")) return h.Lamp.Where == LampAt.Hand && g.Tick % 40 == 0 ? Faces(h.Eyes + h.Ahead) with { Held = HandLamp.Key | PlayerButtons.Fire, Pressed = PlayerButtons.Fire } : h.Lamp.Yours ? Faces(h.Eyes + h.Ahead) with { Held = HandLamp.Key } : c;
        if (words.Contains("Turn your back")) return g.Tick % 150 < 60 ? Faces(h.Eyes + h.Eyes - foe.Heart) : c;
        if (words.StartsWith("Look where the dog")) return Cuts(Faces(g.Dog.Eye), beat && foe.Open) with { MoveY = 0 };
        if (words.StartsWith("Keep your eyes on her")) return c with { MoveY = -1 }; if (words.StartsWith("She lifts her hand")) return c;
        if (words.StartsWith("Do not look at her")) return Faces(at);
        if (words.Contains("into the trunk")) { if (near > 1.3f) return Goes(at, 1.2f, foe.Heart); return Faces(foe.Heart) with { MoveX = faces ? .5 : 0, Held = faces && far < 2.9f && beat ? PlayerButtons.Fire : 0, Pressed = faces && far < 2.9f && beat ? PlayerButtons.Fire : 0 }; }
        if (words.StartsWith("Stand behind")) return Goes(at, .5f, foe.Heart); if (words.StartsWith("Sta") || words.StartsWith("Keep") || words.StartsWith("Wait")) return c;
        if (words.Contains("look at the ground")) return Faces(h.Feet + Exact.Scale(h.Ahead, 1.1f)) with { Held = PlayerButtons.Crouch };
        if (words.StartsWith("[low]") || words.StartsWith("When she reaches")) return words[0] == 'W' || g.Tick % 420 > 260 && !words.Contains("stone") ? c with { MoveX = g.Tick % 420 < 300 ? 1 : 0 } : c with { Held = PlayerButtons.Crouch };
        if (words.StartsWith("Look at the root")) return near < 1.7f && faces ? Cuts(c, beat) with { MoveY = 0 } : c;
        if (Says("Keep still")) return c; if (line.Contains("[charm]") && g.Charms > 0 && g.Tick % 60 == 0 && faces) return c with { Held = PlayerButtons.Use, Pressed = PlayerButtons.Use }; if (g.Dog.Ready && far < 6 && foe.Reachable && g.Tick % 240 == 0) return c with { Held = PlayerButtons.Vault, Pressed = PlayerButtons.Vault };
        bool may = foe.Soon < 0 && (open || h.SinceParry < 50 || g.Tick % 150 < 40); return may ? Cuts(c, beat) : c with { MoveY = far > 3.2f ? 1 : 0 };

        PlayerCommand Faces(Vector3 to) { var t = to - h.Eyes; double y = Math.IEEERemainder(Math.Atan2(-t.X, -t.Z) - h.Yaw, Math.Tau), p = Math.Atan2(t.Y, Math.Sqrt(t.X * t.X + t.Z * t.Z)) - h.Pitch; return new(LookX: -Math.Clamp(y * .2, -.13, .13), LookY: Math.Clamp(p * .15, -.08, .08)); }
        PlayerCommand Goes(Vector3 to, float stop, Vector3 eye) { var f = Faces(eye); if (Exact.Far(to, h.Feet) < stop) return f; to = MantisProject.Tale.Goals.Turn(g) ?? to; if (g.Tick % 40 == 0) { _stuck = Exact.Far(_at, h.Feet) < .3f ? 40 : 0; _at = h.Feet; } var on = Exact.Unit(Exact.Flat(to - h.Feet)); if (_stuck-- > 0) on = g.Tick / 160 % 2 == 0 ? Exact.Right(on) : Exact.Scale(Exact.Right(on), -1); var (x, y) = Steers(on); return f with { MoveX = x, MoveY = y }; }
        PlayerCommand Cuts(PlayerCommand to, bool now) => to with { MoveY = far > 1.5f && faces ? 1 : 0, Held = now ? PlayerButtons.Fire : PlayerButtons.None, Pressed = now ? PlayerButtons.Fire : PlayerButtons.None };
        (double X, double Y) Steers(Vector3 to) { double fx = -Math.Sin(h.Yaw), fz = -Math.Cos(h.Yaw); return (Math.Clamp(to.X * -fz + to.Z * fx, -1, 1), Math.Clamp(to.X * fx + to.Z * fz, -1, 1)); }
    }
}
