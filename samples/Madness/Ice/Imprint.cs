using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// Three pieces of slate on a tray. Wipe the dust off with the glove, push the third piece to the others until the stripes run through, and tilt the tray until the sun
/// goes flat over it. Seen from above it is a ripple. In flat light it is a foot. Then somebody has to lay his own hand into it.
/// </summary>
internal sealed class Imprint(Slates slates) : Handwork(slates.At + new Vector3(0, .02f, .02f), "Wipe the slate")
{
    public enum Step { Wipe, Fit, Light, Hand }
    public Step Now { get; private set; }
    /// <summary>Radians between the sun and the stone that show it best, from and to.</summary>
    private const float Flat = .03f, Steep = .135f;
    /// <summary>How flat the sun goes over the stone: 0 is along it.</summary>
    public float Graze { get; private set; } = 1;
    private Vector2 _glove = new(-.08f, .10f), _pace; private int _since, _seen; private float _spin, _rub, _down;
    protected override Vector3? Over => slates.At + new Vector3(0, .60f, .40f); protected override float Reach => .16f;

    private void Go(Step to) { Now = to; _since = 0; }
    protected override void Work(World world, in PlayerCommand command)
    {
        // The look moves the glove, not the head.
        var hero = world.Hero; float x = command.AbsoluteLook ? 0 : (float)command.LookX, y = command.AbsoluteLook ? 0 : (float)command.LookY; hero.Yaw -= x * .86; hero.Pitch -= y * .86; _since++; if (Age < 24) return; bool press = Held(command, PlayerButtons.Fire) || Held(command, PlayerButtons.Interact); var moves = new Vector2(x, -y);
        switch (Now)
        {
            case Step.Wipe:
                var go = moves * .62f + new Vector2((float)command.MoveX, -(float)command.MoveY) * .007f; float far = MathF.Sqrt(go.X * go.X + go.Y * go.Y); if (far > .035f) go *= .035f / far; _pace += (go - _pace) * .45f; _glove += _pace; _glove = new(Math.Clamp(_glove.X, -.32f, .36f), Math.Clamp(_glove.Y, -.22f, .24f)); _down += ((press ? 1 : 0) - _down) * .3f;
                float speed = MathF.Min(1, MathF.Sqrt(_pace.X * _pace.X + _pace.Y * _pace.Y) / .010f); if (press && speed > .08f) { _rub += slates.Wipe(_glove, speed) * .05f + speed * .035f; if (_rub > 1) { _rub = 0; world.Say("rub", slates.On(_glove), Vector3.UnitY, .35f + .4f * speed, "hero", "stone"); } }
                float left = slates.Left().Much; Share = .4f * Math.Clamp((1 - left) / .78f, 0, 1); if (left < .22f) Go(Step.Fit); break;
            case Step.Fit:
                var push = moves * .34f + new Vector2(0, -(float)command.MoveY) * .0016f; float size = MathF.Sqrt(push.X * push.X + push.Y * push.Y); if (size > .012f) push *= .012f / size; _spin += ((float)command.MoveX * .022f - _spin) * .2f; float gap = Rest(), turn = MathF.Abs(slates.Spin);
                // Close to its place the stone finds its own way: the broken edges take hold of each other.
                if (gap < .022f && turn < .20f) { push -= slates.Off * .07f; _spin += slates.Spin * .012f; } var next = slates.Off + push; float room = turn > .20f ? .046f : 0; if (Length_(next) < room && Length_(next) < gap) { next = slates.Off; if (size > .002f && _since > 20) { _since = 0; world.Say("grind", slates.On(slates.Lies(new(.03f, .02f))), Vector3.UnitY, .25f, "hero", "stone"); } }
                slates.Off = new(Math.Clamp(next.X, -.06f, .22f), Math.Clamp(next.Y, -.12f, .16f)); slates.Spin -= _spin; if (size + MathF.Abs(_spin) * .1f > .0016f && Age % 24 == 0) world.Say("rub", slates.On(Heart()), Vector3.UnitY, .3f, "hero", "stone"); Share = .4f + .25f * Math.Clamp(1 - gap / .16f, 0, 1);
                if (gap < .0035f && turn < .045f) { (slates.Off, slates.Spin) = (default, 0); world.Say("chip", slates.On(default), Vector3.UnitY, .5f, "hero", "stone"); Go(Step.Light); } break;
            case Step.Light:
                if (_since < 20) break; var want = new Vector2(-(float)command.MoveY, -(float)command.MoveX) * .0062f + new Vector2(-y, -x) * .30f; var lean = slates.Lean + new Vector2(Math.Clamp(want.X, -.012f, .012f), Math.Clamp(want.Y, -.012f, .012f)); slates.Lean = new(Math.Clamp(lean.X, -.36f, .36f), Math.Clamp(lean.Y, -.36f, .36f));
                Graze = Dot(slates.Up, Firmament.ToSun(world.Air)); if (Graze is > Flat and < Steep) _seen++; else _seen = Math.Max(0, _seen - 2); Share = .65f + .2f * MathF.Min(1, _seen / 80f); if (_seen > 80) Go(Step.Hand); break;
            default: if (_down < .5f) { if (_since > 40 && press) _down = 1; _since = Math.Min(_since, 400); if (_down >= 1) { _since = 0; world.Say("rub", slates.On(default), Vector3.UnitY, .3f, "hero", "stone"); } } else if (_since > 150) Share = 1; break;
        }
        if (Now != Step.Wipe && Now != Step.Hand) _down = 0;
    }
    private float Rest() => Length_(slates.Off); private static float Length_(Vector2 v) => MathF.Sqrt(v.X * v.X + v.Y * v.Y);
    private Vector2 Heart() => Slates.Heart + slates.Off;
    protected override void Arms(World world, Limbs limbs)
    {
        // At the end the hands let go, and he looks up at the man beside him.
        if (Share >= 1) { var hero = world.Hero; hero.Pitch += (-.16 - hero.Pitch) * .14; hero.Yaw += (-.42 - hero.Yaw) * .09; return; }
        if (Age < 12) return; var up = slates.Up; Vector3 L(float x, float z, float h = Slates.Thick) => slates.On(new(x, z), h);
        switch (Now)
        {
            case Step.Wipe: limbs.Hold(world, false, slates.On(_glove, Slates.Thick + .020f + .05f * (1 - _down)), new(-.35f, -.05f - .15f * (1 - _down), -.9f), up, "flat", 5); limbs.GripWorld(world, true, L(-.505f, .10f, .012f), new(0, .15f, -1), new(-.55f, .8f, .1f), "stick", 2); break;
            case Step.Fit: var (s, c) = SinCos(slates.Spin); var on = Heart(); limbs.Hold(world, false, slates.On(on + new Vector2((float)c * .02f, .02f), Slates.Thick + .020f), new(-.35f + .3f * (float)s, -.05f, -.9f), up, "flat", 5); limbs.Hold(world, true, L(-.13f, .06f, Slates.Thick + .020f), new(.30f, -.05f, -.9f), up, "flat", 2); break;
            default:
                limbs.GripWorld(world, true, L(-.505f, .12f, .012f), new(0, .15f, -1), new(-.60f, .75f, .15f), "stick", 3); if (Now == Step.Hand && _down >= 1) limbs.Hold(world, false, slates.On(new(.012f, .035f), Slates.Thick + .012f), new(-.10f, -.02f, -1), up, "flat", 1.1f); else limbs.GripWorld(world, false, L(.505f, .12f, .012f), new(0, .15f, -1), new(.60f, .75f, .15f), "stick", 3); break;
        }
    }
    public override IEnumerable<(string, string)> Prompts(World world)
    {
        if (Share >= 1 || Age < 30) yield break; switch (Now) { case Step.Wipe: if (Share < .12f) { yield return ("fire", "Wipe"); yield return ("look", "Move the glove"); } break; case Step.Fit: if (Rest() > .03f || MathF.Abs(slates.Spin) > .2f) { yield return ("move", "Turn it"); yield return ("look", "Push it to the others"); } break; case Step.Light: if (_seen < 20) yield return ("move", "Tilt it against the sun"); break; default: if (_down < 1 && _since > 40) yield return ("interact", "Lay your hand into it"); break; }
    }
    public override PlayerCommand Guide(World world)
    {
        if (Age < 26) return default; switch (Now)
        {
            case Step.Wipe: var to = slates.Left().Where - _glove; float t = Age * .35f; to += new Vector2(MathF.Cos(t), MathF.Sin(t * .7f)) * .05f; return new(MoveX: Math.Clamp(to.X * 30, -1, 1), MoveY: Math.Clamp(-to.Y * 30, -1, 1), Held: PlayerButtons.Fire);
            case Step.Fit: float turn = slates.Spin; if (MathF.Abs(turn) > .06f) return new(MoveX: Math.Clamp(turn * 4, -1, 1)); return new(LookX: Math.Clamp(-slates.Off.X * .5, -.008, .008), LookY: Math.Clamp(slates.Off.Y * .5, -.008, .008));
            // Away from the sun, until its light goes flat over the stone.
            case Step.Light: var sun = Firmament.ToSun(world.Air); float off = Graze - .085f; if (MathF.Abs(off) < .03f && Graze < 1) return default; float s = off > 0 ? 1 : -1; return new(MoveX: Math.Clamp(-sun.X * s, -1, 1), MoveY: Math.Clamp(sun.Z * s, -1, 1)); default: return new(Held: _since > 60 ? PlayerButtons.Interact : 0);
        }
    }
}
