using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Answer { Miss, Hit, Blocked, Parried }
internal enum Act { Ready, Draw, Cut, Recover, Reel, Held, Down }
internal enum Way { Left, Right, Down, Thrust }

/// <summary>You: two legs, one blade. The blade in the picture is the one that cuts.</summary>
internal sealed class Hunter(ProjectGame game)
{
    public const float Walk = 3.3f, Run = 5.9f, Tall = 1.62f, Edge = 1.12f;
    private const int Window = 11, Draws = 9, Swing = 7, Rest = 14;

    public Vector3 Feet, FeetBefore;
    public double Yaw, Pitch, YawBefore, PitchBefore;
    public float Eye = Tall, EyeBefore = Tall, Health = 100, Guard = 100, Shake;
    public Act Act;
    public Way Way;
    public int Ticks, Streak;
    public bool Heavy, Guarding, Crouched, Seated;
    public Vector3 Hilt = new(.3f, -.3f, .45f), Point = new(-.15f, .75f, .65f), HiltBefore, PointBefore;
    public float Noise;
    public int SinceHurt = 999, SinceParry = 999;

    private int _guard = 999, _dodge, _broken, _still, _stabs, _wantStep;
    private Vector3 _push, _from, _fromPoint, _dash;
    private bool _cut, _next, _wide;
    private float _stride;

    public bool JustSwung => Act is Act.Draw && Ticks == 1;
    public bool Dodging => _dodge > 5;
    public bool Broken => _broken > 0;
    public Vector3 Ahead { get { var (s, c) = SinCos(Yaw); return new(-s, 0, -c); } }
    public Vector3 Sight { get { var (s, c) = SinCos(Yaw); var (u, f) = SinCos(Pitch); return new(-s * f, u, -c * f); } }
    public Vector3 Eyes => Feet + new Vector3(0, Eye, 0);

    public void Place(Vector3 at, Vector3 look)
    {
        Feet = FeetBefore = Ground.On(at);
        Yaw = YawBefore = Math.Round(Math.Atan2(-look.X, -look.Z), 4); Pitch = PitchBefore = 0;
        (Act, Ticks, Health, Guard, _broken, _dodge, _push, _dash) = (Act.Ready, 0, 100, 100, 0, 0, default, default);
        (Guarding, _next, Seated) = (false, false, false);
        (Hilt, Point) = (new(.3f, -.3f, .45f), new(-.15f, .75f, .65f)); (HiltBefore, PointBefore) = (Hilt, Point);
    }

    /// <summary>Turn to a point, for the few moments that take the view.</summary>
    internal void Face(Vector3 at)
    {
        var look = at - Feet;
        Yaw = Math.Round(Math.Atan2(-look.X, -look.Z), 4); Pitch = -.22;
        // The shorter way round, so the view does not spin.
        while (Yaw - YawBefore > Math.PI) YawBefore += 2 * Math.PI;
        while (Yaw - YawBefore < -Math.PI) YawBefore -= 2 * Math.PI;
    }

    private void Go(Act act) => (Act, Ticks) = (act, 0);
    private Vector3 Turned(Vector3 local) { var f = Sight; var r = Right(Ahead); var u = Cross(r, f); return Scale(r, local.X) + Scale(u, local.Y) + Scale(f, local.Z); }
    public (Vector3 Hilt, Vector3 Tip) Blade(Vector3 hilt, Vector3 point) => (Eyes + Turned(hilt), Eyes + Turned(hilt + Scale(Unit(point), Edge)));

    public void Look(double x, double y)
    {
        (YawBefore, PitchBefore) = (Yaw, Pitch);
        if (Act == Act.Down) return;
        double slow = Act == Act.Cut ? .6 : 1;
        Yaw = Math.Round(Yaw - x * slow, 5);
        Pitch = Math.Clamp(Math.Round(Pitch + y * slow, 5), -1.45, 1.45);
    }

    public void Tick(PlayerCommand input)
    {
        (FeetBefore, EyeBefore, HiltBefore, PointBefore) = (Feet, Eye, Hilt, Point);
        Ticks++; SinceHurt++; SinceParry++;
        if (_dodge > 0) _dodge--;
        if (_broken > 0) _broken--;
        if (_wantStep > 0) _wantStep--;
        Shake *= .9f;
        if (Act == Act.Down) { Eye = Mix(Eye, .35f, .08f); Settle(); return; }
        if (Act == Act.Held) { Struggle(input); return; }

        bool fire = (input.Pressed & Fire) != 0, held = (input.Held & Fire) != 0 || fire;
        var move = new Vector3((float)input.MoveX, 0, (float)input.MoveY);
        if (Length(move) > 1) move = Unit(move);

        // The guard. Raised in the last moment it turns the blow away.
        bool guard = (input.Held & Aim) != 0 && _broken == 0 && !Seated && (Act is Act.Ready or Act.Recover);
        if (guard && !Guarding) { _guard = _still > 9 ? 0 : 99; Go(Act.Ready); }
        if (guard) { _guard++; _still = 0; } else _still++;
        Guarding = guard;
        if (!guard) Guard = MathF.Min(100, Guard + (SinceHurt > 40 ? .55f : .2f));

        Swinging(input, fire, held, move);

        if ((input.Pressed & Jump) != 0) _wantStep = 9;
        if (_wantStep > 0 && _dodge == 0 && _broken < 20 && !Seated && (Act is Act.Ready or Act.Draw or Act.Recover))
        {
            var way = Length(move) > .2f ? move : new Vector3(0, 0, -1);
            var r = Right(Ahead);
            _dash = Unit(Scale(r, way.X) + Scale(Ahead, way.Z));
            _dodge = 24; _wantStep = 0;
            if (Act != Act.Ready) Go(Act.Ready);
            game.Cue("step", Feet, 1);
        }

        Moving(input, move);
        Settle();
    }

    private void Swinging(PlayerCommand input, bool fire, bool held, Vector3 move)
    {
        switch (Act)
        {
            case Act.Reel: if (Ticks > 22) Go(Act.Ready); break;
            case Act.Ready:
                if (fire && _broken == 0) Begin(move);
                break;
            case Act.Draw:
                if (Ticks < Draws) break;
                if (held && !Seated && Ticks < Draws + 60) { Heavy = Ticks > Draws + 13; if (Ticks == Draws + 14) game.Cue("ready", Eyes); break; }
                Go(Act.Cut); _cut = false;
                game.Cue(Heavy ? "whoosh-big" : "whoosh", Eyes + Sight, Heavy ? 1.1f : .8f);
                _push += Scale(Ahead, (Way == Way.Thrust ? .055f : .04f) * (Seated ? 0 : 1) * (Heavy ? 1.6f : 1));
                break;
            case Act.Cut:
                if (fire) _next = true;
                if (Ticks >= Swing + (Heavy ? 1 : 0)) { Go(Act.Recover); if (!_cut) Streak = 0; }
                break;
            case Act.Recover:
                if (fire) _next = true;
                if (_next && Ticks >= (Heavy ? 12 : 5)) Begin(move);
                else if (Ticks > (Heavy ? Rest + 10 : Rest)) Go(Act.Ready);
                break;
        }
    }

    /// <summary>The way you move is the way you cut: forward thrusts, a side cuts from there. Standing still, the sides take turns.</summary>
    private void Begin(Vector3 move)
    {
        _next = false; Heavy = false;
        Way = Seated || move.Z > .5f && MathF.Abs(move.X) < .4f ? Way.Thrust : move.Z < -.5f ? Way.Down : move.X > .3f ? Way.Right : move.X < -.3f ? Way.Left : _wide ? Way.Left : Way.Right;
        if (Way is Way.Left or Way.Right) _wide = Way == Way.Right;
        (_from, _fromPoint) = (Hilt, Point);
        Go(Act.Draw);
    }

    private void Moving(PlayerCommand input, Vector3 move)
    {
        if (Seated) { Eye = 1.02f; return; }
        Crouched = (input.Held & Crouch) != 0 && _dodge == 0;
        bool run = (input.Held & Sprint) != 0 && move.Z > .3f && !Crouched && !Guarding && Act == Act.Ready;
        float speed = Crouched ? 1.7f : run ? Run : Guarding ? 2.1f : Act is Act.Ready ? Walk : 2.2f;
        if (_broken > 0) speed = 1.4f;
        if (move.Z < 0) speed *= .8f;
        var by = Scale(Right(Ahead), move.X * speed / 60) + Scale(Ahead, move.Z * speed / 60);
        if (_dodge > 9) by = Scale(_dash, .235f * Easing.OutQuad((_dodge - 9) / 15f));
        by += _push; _push = Scale(_push, .8f);
        var old = Feet;
        Feet = Ground.Walk(Feet, by, .34f);
        float went = Far(old, Feet);
        Noise = Mix(Noise, went * 60 > 4.4f ? 1 : went * 60 > 2 ? .45f : went > .001f ? .12f : 0, .1f);
        _stride += went;
        if (_stride > (run ? 1.35f : .85f) && _dodge < 9) { _stride = 0; game.Cue("foot", Feet, Crouched ? .25f : run ? 1 : .55f); }
        Eye = Mix(Eye, Crouched ? 1.05f : _dodge > 9 ? 1.42f : Tall, .2f);
        Feet.Y = Mix(FeetBefore.Y, Feet.Y, .5f);
        if (MathF.Abs(Feet.Y - Ground.Floor(Feet with { Y = Feet.Y + .3f })) > .35f) Feet.Y = Ground.Floor(Feet with { Y = Feet.Y + .3f });
    }

    // The blade, in metres right of, above and ahead of the eyes.
    private void Settle()
    {
        // Held up against the beast, carried low on the trail and when it is over.
        bool up = game.Rival?.Here == true && game.Chapter is < Chapter.Judge or Chapter.Free;
        Vector3 hilt = up ? new(.34f, -.34f, .47f) : new(.42f, -.5f, .5f), point = up ? new(-.22f, .55f, .82f) : new(-.1f, .16f, 1);
        float quick = up ? .2f : .07f;
        var (a, over, b, from, to) = Way switch
        {
            Way.Right => (new Vector3(1, .32f, .2f), new Vector3(0, .1f, 1.9f), new Vector3(-1, -.12f, .3f), new Vector3(.42f, -.08f, .3f), new Vector3(-.3f, -.22f, .42f)),
            Way.Left => (new(-1, .3f, .2f), new(0, .08f, 1.9f), new(1, -.15f, .35f), new(-.22f, -.1f, .32f), new(.42f, -.22f, .42f)),
            Way.Down => (new(.2f, 1, -.25f), new(.05f, .5f, 1.9f), new(-.15f, -.75f, .7f), new(.16f, .1f, .28f), new(.02f, -.38f, .5f)),
            _ => (new(-.08f, .06f, 1), new(-.04f, .03f, 1), new(-.02f, .02f, 1), new(.27f, -.22f, .12f), new Vector3(.05f, -.12f, .86f))
        };
        if (Act is Act.Draw)
        {
            float t = Easing.OutQuad(Ticks / (float)Draws);
            Hilt = Mix(_from, from, t); Point = Mix(_fromPoint, a, t);
            if (Heavy) { Hilt -= new Vector3(0, 0, .06f); Hilt.X += (Ticks / 2 % 2 - .5f) * .006f; }
            return;
        }
        if (Act is Act.Cut)
        {
            float t = MathF.Min(1, Ticks / (float)Swing); t = t * t * (3 - 2 * t) * .4f + t * .6f;
            Hilt = Mix(from, to, t); Point = Bend(a, over, b, t);
            Bite();
            return;
        }
        if (Act is Act.Recover && Ticks < 5) return;
        if (Guarding) (hilt, point, quick) = (new(.3f, -.14f, .44f), new(-.95f, .42f, .22f), .42f);
        else if (_broken > 0 || Act == Act.Reel) (hilt, point) = (new(.45f, -.45f, .3f), new(.5f, -.2f, .7f));
        else if (Act == Act.Held) (hilt, point) = Ticks < 7 && _stabs > 0 ? (new Vector3(.1f, -.1f, .8f), new Vector3(0, .2f, 1)) : (new Vector3(.35f, -.2f, .3f), new Vector3(-.2f, .5f, .8f));
        else if (Seated) (hilt, point) = (new(.27f, -.32f, .36f), new(-.35f, .3f, .85f));
        else if (Act == Act.Down) (hilt, point) = (new(.5f, -.5f, .4f), new(1, -.1f, .3f));
        Hilt = Mix(Hilt, hilt, quick); Point = Mix(Point, point, quick);
    }

    private void Bite()
    {
        if (_cut) return;
        var (h0, t0) = Blade(HiltBefore, PointBefore);
        var (h1, t1) = Blade(Hilt, Point);
        foreach (var foe in game.Foes)
        {
            if (!foe.Here || foe.Cut(h0, t0, h1, t1) is not { } hit) continue;
            _cut = true;
            Streak++;
            float force = (Heavy ? 11 : Way == Way.Thrust ? 6.6f : 5.6f) * (1 + .12f * game.Bones);
            game.Struck(foe, hit.Part, force, hit.At, Heavy);
            return;
        }
        foreach (var p in Ground.Around(Feet))
            if (p.Radius > .15f && Closest(h1, t1, p.Foot, p.Foot + new Vector3(0, p.Height, 0)).Distance < p.Radius && Far(p.Foot, Feet) - p.Radius < .75f)
            {
                // A trunk stops a wide cut. A thrust goes past it.
                if (Way is Way.Left or Way.Right) { _cut = true; Go(Act.Recover); game.Cue("wood", t1); Shake = .4f; }
                return;
            }
    }

    // ---------------------------------------------------------------- what happens to you

    public Answer Struck(float damage, Vector3 from, bool parry, string how)
    {
        if (Act is Act.Down or Act.Held || Dodging) return Answer.Miss;
        var to = Unit(Flat(from - Feet));
        bool facing = Dot(to, Ahead) > .35f;
        if (Guarding && facing)
        {
            if (parry && _guard <= Window)
            {
                SinceParry = 0; Guard = MathF.Min(100, Guard + 25); _guard = 0; _still = 20;
                game.Cue("parry", Eyes + Scale(Ahead, .8f), 1.2f);
                game.Stop(6); Shake = .5f;
                if (how != "stone") game.Tell("Turned away. Now.", 50);
                return Answer.Parried;
            }
            Guard -= parry ? damage * 1.35f : 100;
            _push += Scale(to, -.07f);
            SinceHurt = 0; Shake = 1;
            if (Guard > 0) { game.Cue("block", Eyes + Scale(Ahead, .7f)); game.Stop(3); return Answer.Blocked; }
            Guard = 0; _broken = 80; Guarding = false; damage *= .6f;
            game.Cue("break", Eyes, 1.2f);
        }
        Wound(damage, to);
        _push = Scale(to, how is "slam" or "leap" ? -.2f : -.12f);
        if (Health > 0) Go(Act.Reel);
        game.Stop(5);
        return Answer.Hit;
    }

    private void Wound(float damage, Vector3 to)
    {
        damage *= game.Rival?.Force ?? 1;
        Health -= damage; SinceHurt = 0; Shake = 2;
        game.Taken += damage;
        game.Cue("hurt", Eyes, 1);
        if (Health > 0) return;
        Health = 0; Go(Act.Down); game.Fallen();
    }

    public void Bitten(float damage, Vector3 from) => Wound(damage, Unit(Flat(from - Feet)));
    public void Seized() { Go(Act.Held); _stabs = 0; Shake = 2; Guarding = false; game.Tell("Stab! [fire]", 90); }
    public void Freed(Vector3 way) { if (Act != Act.Held) return; Go(Act.Reel); _push = Scale(way, .16f); _dodge = 8; }
    public void Shove(Vector3 by) => Feet = Ground.Walk(Feet, by, .34f);

    private void Struggle(PlayerCommand input)
    {
        Eye = Mix(Eye, 2.0f, .1f);
        if ((input.Pressed & Fire) != 0)
        {
            _stabs++; Ticks = 0;
            game.Rival?.Stabbed(_stabs);
        }
        Settle();
    }
}
