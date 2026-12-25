using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// What a shoggoth sheds: a lump the size of a dog that crawls by itself and calls with voices that it has heard. It pulls itself along with two arms that end
/// in hands, because it has seen hands. When it calls, it raises something that is meant to be a head, with two eyes and a jaw that moves. Fire kills it, light holds it off.
/// Acts: "call", "still", or null.
/// </summary>
internal sealed class Shed(string id, Vector3 feet, float yaw = 0) : Being(id, feet, yaw)
{
    public override float Tall => .8f; public override Style Style => Style.Shed; protected override (float, Vector3) Grey => (.9f, new(.02f, .03f, .02f));
    private static int Seed(string id) { int h = 7; foreach (char c in id) h = (h * 31 + c) % 9973; return h; }
    private readonly ShedMotion _motion = new(Seed(id));

    // ---- Walls. In a fight one of them at a time goes up a wall, crawls along it until it is over the player, turns its head down and jumps.
    private enum Climb { None, Goes, Up, Along, Aims, Leaps, Falls }
    private Climb _climb; private Slope? _slope; private float _up, _across, _out, _heading; private int _clock, _rest = 70; private Vector3 _from, _to; private bool _hit; private Func<Vector3, Matrix4x4>? _fold; private float _tilt, _tiltWas;
    /// <summary>It hangs on a wall or is on its way down from one.</summary>
    public bool Aloft => _climb >= Climb.Up;
    /// <summary>It is on the stone, where one can shoot it down.</summary>
    public bool Hangs => _climb is Climb.Up or Climb.Along or Climb.Aims;
    private const int Aim = 40, Jump = 30, Drop = 24;

    protected override void Hunt(World world)
    {
        if (Aloft) return; if (_climb == Climb.Goes) { base.Hunt(world); if (!Foe || Dead) return; float left = Exact.Length((_slope!.Foot - Feet) with { Y = 0 }); if (left < .85f) Mount(world); else if (!Fight.Sent) (_climb, _rest) = (Climb.None, 200); return; }
        base.Hunt(world); if (--_rest > 0 || !Foe || Dead || !Fight.Idle) return; _rest = 45; float far = Exact.Length(world.Hero.Feet - Feet); if (far is < 2.5f or > 13 || world.Beings.Any(b => b is Shed { _climb: not Climb.None } other && other != this)) return;
        if (Slope.Near(world, Feet, 4.5f) is not { } slope || Exact.Length((slope.Foot - world.Hero.Feet) with { Y = 0 }) is < 1.2f or > 9) return; (_slope, _climb) = (slope, Climb.Goes); Fight.Send(world, [slope.Foot - Exact.Scale(slope.In, .5f)], 3.2f);
    }
    /// <summary>Puts it on the wall, as if it had climbed up there before anybody came.</summary>
    /// <returns>False where there is no wall that it can hold on to.</returns>
    public bool Perch(World world, float far = 6) { if (Slope.Near(world, Feet, far) is not { } slope) return false; _slope = slope; Mount(world); (_up, _climb) = (slope.High * .9f, Climb.Along); Feet = slope.At(_up, 0); return true; }
    private void Mount(World world) { var slope = _slope!; _climb = Climb.Up; _clock = 0; _up = Exact.Dot(Feet - slope.Foot, slope.In); _across = Exact.Dot(Feet - slope.Foot, slope.Across); _out = 0; _heading = Yaw; world.Say("scrape", Feet, Vector3.UnitY, .7f, Id); }
    private void Crawl(World world)
    {
        var slope = _slope; if (slope == null) return; _clock++; _tiltWas = _tilt; var hero = world.Hero.Feet; float dt = World.Dt;
        if (Hangs)
        {
            float want = Math.Clamp(Exact.Dot(hero - slope.Foot, slope.Across), -3.5f, 3.5f), side = want - _across, along = 0, up = 0; Vector3 way = slope.In; bool over = MathF.Abs(side) < .5f;
            if (Dead) { Fall(world); return; }
            if (_climb == Climb.Up) { up = 1.35f; if (_up >= slope.High || _clock > 240 || _up > .6f && slope.Stone(world, _up + .45f, _across) is null or > .42f or < -.42f) (_climb, _clock) = (Climb.Along, 0); }
            else if (_climb == Climb.Along)
            {
                if (!Foe) { _clock = 0; over = true; way = Doing == "call" ? -slope.In : way; } if (!over) { along = MathF.Sign(side) * 1.25f; way = Exact.Scale(slope.Across, MathF.Sign(side)); if (slope.Stone(world, _up, _across + MathF.Sign(side) * .5f) is null or > .42f or < -.42f) { along = 0; over = true; } }
                float far = Exact.Length((hero - Feet) with { Y = 0 }); if (Foe && (over && _clock > 50 && far < 6.5f && world.Level.Sees(Feet + Exact.Scale(slope.Out, .5f), world.Hero.Eye) && world.Fray.Ask(Fight) || _clock > 60 * 5)) { (_climb, _clock) = (Climb.Aims, 0); world.Say("windup", Head, default, 1, Id, "leap"); }
            }
            else { way = -slope.In; if (_clock >= Aim) { Leap(world, hero); return; } }
            _up = MathF.Max(_up + up * dt, -.8f); _across += along * dt; if (_up > .3f && slope.Stone(world, _up, _across) is { } stone) _out += (Math.Clamp(stone, -.4f, .4f) - _out) * .12f;
            _heading += (float)Math.Round(Fray.Turns(_heading, way) * (_climb == Climb.Aims ? .14 : .10), 5); var at = _up > 0 ? slope.At(_up, _across) + Exact.Scale(slope.Out, _out) : slope.Flat(_up, _across); Step(at, MathF.Abs(along) + up); if ((_clock & 31) == 0 && Speed > 0) world.Say("scrape", at, slope.Out, .5f, Id); return;
        }
        if (_climb is not (Climb.Leaps or Climb.Falls)) return; int all = _climb == Climb.Leaps ? Jump : Drop; float u = MathF.Min(1, _clock / (float)all); _tilt = MathF.Max(0, 1 - u * 1.4f); var now = Exact.Lerp(_from, _to, u); now.Y = _from.Y + (_to.Y - _from.Y) * u * u + (_climb == Climb.Leaps ? .8f * u * (1 - u) : 0); Step(now, 5);
        if (_climb == Climb.Leaps && !_hit && u > .5f && Exact.Length((hero - now) with { Y = 0 }) < 1.1f && MathF.Abs(hero.Y - now.Y) < 1.6f) Strike(world);
        if (u < 1) return; Feet = world.Level.Floor(_to, 1, 3); world.Say("land", Feet, Vector3.UnitY, .8f, Id, "stone"); if (!Dead) world.Fray.Done(Fight, 1.1f); (_climb, _slope, _rest, _tilt, _tiltWas) = (Climb.None, null, 420, 0, 0);
    }
    private void Strike(World world)
    {
        _hit = true; var way = world.Hero.Feet - _from; way.Y = 0; if (world.Arms.Slips) { world.Say("whiff", world.Hero.Eye, way, 1, Id, "leap"); return; } int guard = world.Arms.Guards(world, Head); if (guard > 0) world.Say("parry", world.Hero.Eye + Exact.Scale(world.Hero.Forward, .5f), way, guard, Id); world.Wound((guard > 0 ? .03f : .13f) * world.Fray.Harm, Head, guard > 0 ? 1 : 3); if (guard == 0) world.Fray.Breathe(1.3f * world.Fray.Patience);
    }
    // From here on it is in the world of everybody else again, and turned by as much as the wall was.
    private void Off(Climb what, Vector3 to) { _motion.Shift(Feet - Flat); (_from, _to, _climb, _clock, _hit, _tilt, _tiltWas) = (Feet, to, what, 0, false, 1, 1); }
    private Vector3 Flat => _slope!.Flat(_up, _across) + new Vector3(0, _up > .3f ? _out : 0, 0);
    private void Leap(World world, Vector3 hero) { var way = (hero - Feet) with { Y = 0 }; float far = Exact.Length(way); var to = Feet + Exact.Scale(way, MathF.Min(6.5f, far) / MathF.Max(.1f, far)); to.Y = hero.Y; Off(Climb.Leaps, world.Level.Floor(to, 1, 3)); Yaw = _heading; world.Say("claw", Head, way, .5f, Id, "leap"); }
    private void Fall(World world) { var to = _slope!.Foot + Exact.Scale(_slope.Across, _across) - Exact.Scale(_slope.In, 1.0f); Off(Climb.Falls, world.Level.Floor(to, 1, 3)); Yaw = _heading; world.Fray.Done(Fight, .6f); world.Say("falls", Feet, Vector3.UnitY, 1, Id); }

    public override void Tick(World world)
    {
        base.Tick(world); Crawl(world); bool fights = Foe && !Dead; string phase = fights ? Fight.Phase : "none", move = Dead ? "dead" : fights ? Fight.Move : Doing ?? ""; float share = fights ? Fight.Share : 0; var look = world.Hero.Eye; var at = Feet; var slope = _slope; Func<Vector3, Vector3> floor = p => world.Level.Floor(p, .6f, 1); Func<Vector3, Vector3>? stone = null;
        if (Aloft && slope != null)
        {
            if (_climb is Climb.Leaps or Climb.Falls) { float high = Feet.Y; floor = p => p with { Y = high }; if (!Dead) (move, phase, share) = ("leap", "strike", MathF.Min(1, _clock / (float)Jump)); if (_climb == Climb.Leaps) Look(_to - Feet, .2); }
            else { at = Flat; float high = at.Y; floor = p => p with { Y = high }; stone = p => { float up = Vector3.Dot(p - slope.Foot, slope.In), off = up < .08f ? 0 : slope.Stone(world, up, Vector3.Dot(p - slope.Foot, slope.Across)) ?? _out; return p with { Y = slope.Foot.Y + Math.Clamp(off, -.6f, .6f) }; }; Matrix4x4.Invert(slope.Turn(slope.Foot, 1), out var back); look = Vector3.Transform(look, back); (move, phase, share) = _climb == Climb.Aims ? ("leap", "windup", _clock / (float)Aim) : (!Foe && Doing == "call" ? "call" : "stalk", "none", 0); }
        }
        _motion.Tick(new(at, Hangs ? _heading : Yaw, move == "" ? null : move, Since, phase, share, phase != "none" && !Aloft ? Fight.Reach : look, look, Burning > 0, Shone(world)), floor, stone);
    }
    // Whether the beam of the player's torch lies on it.
    private bool Shone(World world) { var to = Feet + new Vector3(0, .3f, 0) - world.Hero.Eye; float far = Exact.Length(to); return world.Hero.Lit && far < 13 && Vector3.Dot(to, world.Hero.Forward) > far * .93f; }
    public override float Hurt(World world, in Hit hit) { float felt = base.Hurt(world, hit); if (Hangs && _up > .3f && (Dead || hit.Kind != "burn" && felt > .02f)) Fall(world); _motion.Jolt(Exact.Length(hit.Way) > 0 ? hit.Way : Vector3.UnitY); return felt; }
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Vector3.Distance(sight.Eye, Feet) > 90) return; if (_slope is not { } slope || !Aloft) _fold = null; else if (Hangs) _fold = slope.Fold; else { var turned = slope.Turn(At(sight.Blend), float.Lerp(_tiltWas, _tilt, sight.Blend)); _fold = _ => turned; } _motion.Fold = _fold; _motion.Eye = sight.Eye; if (_motion.Draw(scene, Id, sight.Seconds, sight.Blend, MathF.Max(0, 1 - Vector3.Distance(sight.Eye, Feet) / 14) > 0) is { } light) sight.Lights.Add(light); if (!Dead && Vector3.Distance(sight.Eye, Feet) < 12) sight.Lights.Add(_motion.Edge(sight.Eye, Hangs && _slope is { } wall ? wall.Up * .6f + wall.Out * .7f : null));
    }
}

internal readonly record struct ShedIntent(Vector3 Feet, float Yaw, string? Doing, int Since, string Phase, float Share, Vector3 Reach, Vector3 Look, bool Burns, bool Beam = false);

/// <summary>Moves one lump and says where its flesh lies. It is only the picture, no rule reads it.</summary>
internal sealed class ShedMotion(int seed)
{
    private const int Links = 5; private struct Shape { public Vector3 A, B, C, D, E, HandL, HandR, Crown; public float Turn, Wide, Rise, Sink, Grip, HoldL, HoldR; public Vector3 AimL, AimR; }
    private readonly ShoggothFlesh _flesh = new() { Shape = new(1, 1, 2, 0) }; private readonly Vector3[] _spine = new Vector3[Links]; private readonly Vector3[] _hand = new Vector3[2], _from = new Vector3[2], _to = new Vector3[2]; private readonly float[] _swing = [1, 1], _hold = [0, 0]; private readonly Vector3[] _aim = new Vector3[2], _tips = new Vector3[10];
    // How far each finger is turned to the side, and how long it is. The last one is the thumb.
    private static readonly (float Turn, float Long)[] Fingers = [(.62f, .105f), (.24f, .150f), (-.10f, .140f), (-.46f, .110f), (1.25f, .080f)];
    private Vector3 Finger(int s, int f, Vector3 aim) { var (fs, fc) = MathF.SinCos(Fingers[f].Turn * (s == 0 ? 1 : -1)); return aim * fc + new Vector3(-aim.Z, 0, aim.X) * fs; }
    private float Long(int f) => Fingers[f].Long * (1 + .4f * _own);
    private Shape _was, _is; private bool _started; private Vector3 _speed, _jolt, _look, _lookWas; private float _open, _lidWas, _rise, _wide = 1, _hop, _pain, _dead, _burn, _grip = 1; private int _tick = seed * 77; private readonly float _own = seed * .37f % 1;
    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>Where a point of its flat world lies in the picture, while it is on a wall or falls from one.</summary>
    public Func<Vector3, Matrix4x4>? Fold { get => _flesh.Fold; set => _flesh.Fold = value; }
    /// <summary>Where the player's eye really is.</summary>
    public Vector3 Eye { get; set; }
    private Vector3 Seen(Vector3 at) => Fold is { } fold ? Vector3.Transform(at, fold(at)) : at;
    /// <summary>Moves everything that it remembers.</summary>
    public void Shift(Vector3 by)
    {
        for (int i = 0; i < Links; i++) _spine[i] += by; for (int s = 0; s < 2; s++) { _hand[s] += by; _from[s] += by; _to[s] += by; } for (int i = 0; i < 10; i++) _tips[i] += by; _look += by; _lookWas += by; _was = Moved(_was); _is = Moved(_is);
        Shape Moved(Shape a) { a.A += by; a.B += by; a.C += by; a.D += by; a.E += by; a.HandL += by; a.HandR += by; a.Crown += by; return a; }
    }
    public void Jolt(Vector3 way) { _jolt += Vector3.Normalize(way) * .16f; _pain = 1; }

    /// <param name="floor">Where the ground is under a point, for the body.</param>
    /// <param name="stone">The same for the hands, where they have to look closer: a wall has edges and hollows.</param>
    public void Tick(in ShedIntent it, Func<Vector3, Vector3> floor, Func<Vector3, Vector3>? stone = null)
    {
        bool searches = stone != null; stone ??= floor;
        _tick++; float t = _tick / 60f; _lidWas = _open; _open += ((it.Beam && it.Doing != "dead" ? 1 : 0) - _open) * (it.Beam ? .10f : .05f); var ahead = new Vector3(MathF.Sin(it.Yaw), 0, -MathF.Cos(it.Yaw)); var right = new Vector3(-ahead.Z, 0, ahead.X); _was = _is;
        if (!_started || Vector3.Distance(_spine[1], it.Feet) > 3) { for (int i = 0; i < Links; i++) _spine[i] = it.Feet + ahead * (.34f - i * .27f); for (int s = 0; s < 2; s++) { _hand[s] = _from[s] = _to[s] = stone(it.Feet + ahead * .75f + right * (s == 0 ? -.32f : .32f)); Close(s); } _look = it.Look; _lookWas = _look; }
        bool dead = it.Doing == "dead", leaps = it.Doing == "leap", clings = it.Doing == "cling", calls = it.Doing == "call"; float share = it.Share;
        // How it holds itself: it shrinks before a leap, stretches in the air, and spreads out where it lands.
        float wide = 1 + .05f * MathF.Sin(t * 2.3f + _own * 9), hop = 0, reach = .62f, grip = .9f, rise = calls ? Soft(0, 60, it.Since) : it.Doing == "watch" ? .28f : 0; if (dead) rise = 0;
        if (leaps) { if (it.Phase == "windup") { wide = 1 + .22f * share; reach = .62f - .22f * share; rise = .1f; } else if (it.Phase == "strike") { wide = .78f; hop = MathF.Sin(MathF.PI * share) * .75f; reach = 1.0f; grip = 0; } else { wide = 1.28f - .28f * share; reach = .8f; } }
        if (clings) { rise = it.Phase == "windup" ? .5f * share : it.Phase == "strike" ? .6f : .4f * (1 - share); grip = it.Phase == "strike" ? 1 : 0; }
        if (it.Doing is "stagger" or "flee") { wide = .9f; _pain = MathF.Max(_pain, .5f); }
        float quick = it.Phase == "strike" ? .45f : .16f; _wide += (wide - _wide) * quick; _hop += (hop - _hop) * .5f; _rise += (rise - _rise) * (calls ? .07f : .13f); _grip += (grip - _grip) * .25f; _dead += ((dead ? 1 : 0) - _dead) * .045f; _burn += ((it.Burns ? 1 : 0) - _burn) * .08f; _pain = MathF.Max(_burn * .8f, _pain * .955f); _jolt *= .86f; _lookWas = _look; _look = Vector3.Lerp(_look, it.Look, .07f);
        // Whoever is pulled by two arms goes in jerks: the body follows when a hand has got hold.
        var head = it.Feet + ahead * (.34f + .05f * MathF.Sin(t * 5.2f)); _speed = Vector3.Lerp(_speed, (head - _spine[0]) * 60, .1f); _spine[0] = head;
        for (int i = 1; i < Links; i++) { var way = _spine[i] - _spine[i - 1]; way.Y = 0; float far = way.Length(), link = .27f * (leaps && it.Phase == "strike" ? 1.25f : 1); var at = _spine[i - 1] + (far > 1e-4f ? way * (link / far) : -ahead * link); at.Y = floor(at).Y; _spine[i] = Vector3.Lerp(_spine[i], at, .8f); }
        float pace = new Vector2(_speed.X, _speed.Z).Length();
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; var home = it.Feet + ahead * (reach + .30f) + right * side * (.27f + .05f * _own);
            if (dead) { _hand[s] = Vector3.Lerp(_hand[s], floor(_hand[s]) + new Vector3(0, .02f, 0), .1f); continue; }
            if (clings && it.Phase is "strike" or "windup" && clings) { var point = Vector3.Lerp(home + new Vector3(0, .5f, 0), it.Phase == "strike" ? it.Reach + right * side * .14f : home + new Vector3(0, .8f, 0) - ahead * .25f, it.Phase == "strike" ? 1 : share); var arm = point - it.Feet; if (arm.Length() > 1.5f) point = it.Feet + arm * (1.5f / arm.Length()); _hand[s] = Vector3.Lerp(_hand[s], point, .3f); _swing[s] = 1; _to[s] = _hand[s]; continue; }
            if (leaps && it.Phase == "strike") { _hand[s] = Vector3.Lerp(_hand[s], it.Feet + ahead * 1.15f + right * side * .3f + new Vector3(0, .5f + _hop, 0), .35f); _to[s] = _hand[s]; _swing[s] = 1; continue; }
            // A hand stays where it has got hold until the body has passed it. Never both at once.
            if (_swing[s] >= 1) { _hand[s] = _to[s]; var off = (_to[s] - home) with { Y = 0 }; if ((Vector3.Dot(off, ahead) < -.42f || off.Length() > .62f || _hand[s].Y > stone(_hand[s]).Y + .12f) && _swing[1 - s] > .55f) { _from[s] = _hand[s]; _to[s] = Holds(home + ahead * MathF.Min(.34f, pace * .12f)); _swing[s] = 0; } }
            if (_swing[s] < 1) { _swing[s] = MathF.Min(1, _swing[s] + (.045f + .035f * MathF.Min(3, pace))); float w = Soft(0, 1, _swing[s]); _hand[s] = Vector3.Lerp(_from[s], _to[s], w) + new Vector3(0, .26f * MathF.Sin(MathF.PI * w), 0); if (_swing[s] >= 1) Close(s); }
        }
        // While a hand holds, it keeps its direction, and its fingers keep their places, however the body turns.
        for (int s = 0; s < 2; s++)
        {
            bool holds = _swing[s] >= 1 && !(leaps && it.Phase == "strike") && !(clings && it.Phase is "strike" or "windup" && clings); _hold[s] = Math.Clamp(_hold[s] + (holds ? .17f : -.34f), 0, 1); if (_hold[s] <= 0) _aim[s] = ahead;
        }
        // On a wall it feels for what stands out, and takes that.
        Vector3 Holds(Vector3 at) { var best = stone(at); if (!searches) return best; float most = best.Y + .05f; foreach (var (x, z) in ((float, float)[])[(-.14f, 0), (.14f, 0), (0, .14f), (0, -.14f)]) { var other = stone(at + right * x + ahead * z); if (other.Y > most) (best, most) = (other, other.Y); } return best; }
        void Close(int s) { _aim[s] = ahead; for (int f = 0; f < 5; f++) { var way = Finger(s, f, ahead); var tip = stone(_hand[s] + ahead * .03f + way * Long(f)); float deep = Math.Clamp(tip.Y - _hand[s].Y, -.10f, .06f); _tips[s * 5 + f] = tip with { Y = _hand[s].Y + deep }; } }
        float R = .27f * _wide * (1 + .12f * _dead), low = (R * .82f + _hop) - _dead * .24f; Vector3 Up(float y) => new(0, y, 0); float beat = MathF.Sin(t * 3.1f + _own * 6) * .025f * (1 - _dead);
        _is = new() { A = _spine[0] + Up(low + .05f + _rise * .26f) + _jolt, B = _spine[1] + Up(low + .05f + beat + _rise * .08f) + _jolt * .7f, C = _spine[2] + Up(low - .01f - beat), D = _spine[3] + Up(low - .08f + _hop * .1f), E = _spine[4] + Up(low - R * .38f), HandL = _hand[0], HandR = _hand[1], Turn = it.Yaw, Wide = R, Rise = _rise, Sink = _dead, Grip = _grip, HoldL = _hold[0], HoldR = _hold[1], AimL = _aim[0], AimR = _aim[1],
            Crown = _spine[0] + Up(low + .20f + .50f * _rise) + ahead * (.10f + .05f * MathF.Sin(t * 1.3f)) + right * (.09f * MathF.Sin(t * .9f + _own * 5)) + _jolt }; if (!_started) _was = _is; _started = true;
    }

    /// <summary>Puts the flesh into the picture and returns the faint light that its eyes throw, or null when it is dead.</summary>
    public LocalLight? Draw(Scene scene, string id, float seconds, float blend, bool near)
    {
        Vector3 L(Vector3 a, Vector3 b) => Vector3.Lerp(a, b, blend); var look = L(_lookWas, _look); float F(float a, float b) => a + (b - a) * blend; float turn = _is.Turn - _was.Turn; turn = _was.Turn + (turn - MathF.Round(turn / MathF.Tau) * MathF.Tau) * blend; var (sin, cos) = MathF.SinCos(turn); Vector3 ahead = new(sin, 0, -cos), right = new(cos, 0, sin);
        Vector3 a = L(_was.A, _is.A), b = L(_was.B, _is.B), c = L(_was.C, _is.C), d = L(_was.D, _is.D), e = L(_was.E, _is.E), crown = L(_was.Crown, _is.Crown); float r = F(_was.Wide, _is.Wide), rise = F(_was.Rise, _is.Rise), dead = F(_was.Sink, _is.Sink), grip = F(_was.Grip, _is.Grip);
        _flesh.Flow = seconds * .45f + _own * 7; _flesh.Look = new(.38f * (1 - dead), .9f * (1 - .93f * dead)); _flesh.Pain = new(Math.Clamp(_pain, 0, 1) * (1 - dead), 0); _flesh.Gaze = new(Fold == null ? look : Eye, .9f); _flesh.Slip = Seen(c); _flesh.Begin();
        // The lump is round pieces that grow into each other. No tube is ever seen from its open end.
        const float Bubble = .25f; void Round(Vector3 at, Vector3 way, float wide, float half, float bubbles) { way = Vector3.Normalize(way); _flesh.Limb(new(at - way * half * .18f, way, default, half * 1.18f, wide, wide), true, bubbles); _flesh.Limb(new(at + way * half * .18f, -way, default, half * 1.18f, wide, wide), true, bubbles); }
        Vector3 way; Round(a + ahead * r * .15f, ahead - new Vector3(0, .9f, 0), r * .88f, r * 1.0f, Bubble * .55f); Round((b + c) * .5f, b - c, r * 1.04f, r * 1.45f, Bubble * 1.1f); Round(d, c - d, r * .80f, r * 1.25f, Bubble); Round(e, d - e, r * .48f, r * .95f, Bubble * .8f);
        // An eye as large as a fist that sleeps in the flesh, and opens when a torch finds it.
        if (near)
        {
            float side = _own < .5f ? -1 : 1, lid = F(_lidWas, _open), awake = Soft(.15f, .85f, lid) * (1 - dead); var out_ = Vector3.Normalize(ahead + right * side * .42f + new Vector3(0, .62f, 0)); var at = a + ahead * r * .15f + out_ * r * 1.0f; var to = Vector3.Normalize(Vector3.Lerp(out_, Vector3.Normalize(look - at), .6f));
            _flesh.Eye(at + to * .020f * awake, to, .088f, .02f + .98f * awake); var up = Vector3.Normalize(Vector3.UnitY - to * to.Y); var beside = Vector3.Cross(to, up);
            for (int l = 0; l < 5; l++)
            {
                float turned = l * 1.257f + .4f * MathF.Sin(l * 4.7f + _own * 9), wide = .078f + .018f * awake, thick = .026f + .012f * MathF.Abs(MathF.Sin(l * 2.9f + _own * 5)); var (ls, lc) = MathF.SinCos(turned); var (ls2, lc2) = MathF.SinCos(turned + 1.6f);
                _flesh.Limb(ShoggothFlesh.Arc(at + (up * lc + beside * ls) * wide + to * .01f, beside * lc - up * ls + to * .4f, at + (up * lc2 + beside * ls2) * wide + to * .004f, thick, thick * .8f, out _), false, .03f, l * 5);
            }
        }
        // What is meant to be a head, on what is meant to be a neck.
        if (rise > .12f) { float k = Soft(.12f, .8f, rise); var foot = a + ahead * r * .1f + new Vector3(0, r * .05f, 0); var chin = Vector3.Lerp(foot, crown, .72f); _flesh.Limb(ShoggothFlesh.Arc(foot, Vector3.Normalize(new Vector3(0, 1, 0) - ahead * .25f), chin, .115f * k + .02f, .060f * k + .01f, out way), false, .13f); 
            // A skull, a jaw that hangs from it and moves as if it spoke, a brow, and two eyes about where it has seen eyes. The cheeks do not match.
            var face = Vector3.Normalize(ahead * 1.0f + new Vector3(0, .12f, 0) + right * (.10f * MathF.Sin(seconds * .9f + _own * 5))); var beside = Vector3.Normalize(Vector3.Cross(face, Vector3.UnitY)); var over = Vector3.Cross(beside, face); float speaks = MathF.Max(0, rise - .55f) / .45f * (.45f + .30f * MathF.Sin(seconds * 9.7f) + .25f * MathF.Sin(seconds * 5.3f + 1)); var skull = chin + (over * .150f + face * .060f) * k;
            Round(skull, over + face * .25f, .098f * k, .135f * k, .055f); Round(skull + (over * .035f + face * .055f) * k, beside, .040f * k, .100f * k, .030f); Round(skull + (over * -.045f + face * .040f - beside * .050f) * k, over, .038f * k, .060f * k, .030f); Round(skull + (over * (-.110f - .055f * speaks) + face * (.078f - .020f * speaks)) * k, face - over * (.15f + .7f * speaks), .050f * k, .085f * k, .035f);
            for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; _flesh.Eye(skull + (over * (s == 0 ? .004f : -.012f) + face * .088f + beside * side * .043f) * k, Vector3.Normalize(face + beside * side * .30f), (s == 0 ? .026f : .019f) * k, (1 - dead) * k * (.62f + .38f * F(_lidWas, _open))); } }
        for (int s = 0; s < 2; s++)
        {
            float side = s == 0 ? -1 : 1; var hand = s == 0 ? L(_was.HandL, _is.HandL) : L(_was.HandR, _is.HandR); var shoulder = a + right * side * r * .72f - new Vector3(0, .02f, 0); var span = hand - shoulder; float far = span.Length(); var aim = Vector3.Normalize(s == 0 ? L(_was.AimL, _is.AimL) : L(_was.AimR, _is.AimR)); float hold = s == 0 ? F(_was.HoldL, _is.HoldL) : F(_was.HoldR, _is.HoldR); var wrist = hand + new Vector3(0, .055f, 0) - aim * .05f;
            var elbow = (shoulder + wrist) * .5f + (new Vector3(0, 1, 0) + right * side * .55f) * MathF.Sqrt(MathF.Max(.004f, .115f - far * far * .13f)) * (1 - .8f * dead); _flesh.Limb(ShoggothFlesh.Arc(shoulder - right * side * .06f, Vector3.Normalize(right * side * .8f + new Vector3(0, .6f, 0) + ahead * .3f), elbow, .105f, .066f, out way), false, .11f); _flesh.Limb(ShoggothFlesh.Arc(elbow, way, wrist, .066f, .040f, out var down), false, .08f); if (near) { Round(elbow, way, .072f, .11f, .10f); Round(wrist, down, .046f, .07f, .06f); }
            // The hand: a palm and five fingers. It has counted them. In the air they hang, and where the hand has got hold each one bends over its knuckle and presses its tip into the stone.
            var point = Vector3.Normalize(aim + new Vector3(0, -.18f, 0)); Round(wrist + point * .045f, point, .046f, .075f, .06f); if (!near) continue;
            for (int f = 0; f < 5; f++)
            {
                var out_ = Finger(s, f, aim); float length = Long(f), curl = .35f + .5f * grip; var root = wrist + out_ * (f == 4 ? .03f : .072f) - new Vector3(0, .008f, 0); var loose = root + (out_ + new Vector3(0, .10f - .7f * curl, 0)) * length * .8f; var tip = Vector3.Lerp(loose, _tips[s * 5 + f] - new Vector3(0, .004f, 0), hold);
                var bone = tip - root; float left = MathF.Max(0, length * 1.12f - bone.Length()); var joint = root + bone * .52f + new Vector3(0, .018f + .030f * hold + left * .35f, 0); _flesh.Limb(ShoggothFlesh.Arc(root, Vector3.Normalize(out_ + new Vector3(0, .7f, 0)), joint, .0185f, .0150f, out var bent), false, .026f); _flesh.Limb(ShoggothFlesh.Arc(joint, Vector3.Normalize(bent + new Vector3(0, -.5f * hold, 0)), tip, .0155f, .0085f, out _), true, .022f);
            }
        }
        _flesh.Draw(scene, id); Matrix4x4 Lump(Vector3 at, float wide, float high) => Matrix4x4.CreateScale(wide, high, wide) * Matrix4x4.CreateTranslation(Seen(at));
        scene.Batches.Add(new(Shade, [new(Lump(a, r * .95f, r * .9f), Vector4.One), new(Lump((b + c) * .5f, r, r * .9f), Vector4.One), new(Lump(d, r * .75f, r * .7f), Vector4.One)]) { Passes = RenderPass.Shadow, Id = id + "-shade" });
        return dead > .8f ? null : LocalLight.Point(Seen(a + ahead * .3f + new Vector3(0, .25f, 0)), new Vector3(.25f, .8f, .22f) * .34f * (1 - dead) * (.8f + .2f * MathF.Sin(seconds * 3 + _own * 8)), 3) with { Specular = .4f };
    }
    /// <summary>A little light from behind it, seen from the player, that lies on the wet rim of its back and on nothing else that one would notice.</summary>
    public LocalLight Edge(Vector3 eye, Vector3? over = null) { var back = Seen(_is.B); var away = back - eye; away.Y = 0; away = Vector3.Normalize(away); return LocalLight.Point(back + (over ?? away * .75f + new Vector3(0, .75f, 0)), new Vector3(.42f, .62f, .50f) * .55f, 1.9f) with { Specular = 2.2f, Scatter = 0 }; }
    internal static readonly Mesh Shade = Ball();
    private static Mesh Ball() { const int n = 10, m = 6; var v = new Vertex[(n + 1) * (m + 1)]; var o = new List<uint>(); for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / n); var (b, a) = MathF.SinCos(j * MathF.PI / m); var p = new Vector3(b * c, a, b * s); v[j * (n + 1) + i] = new(p, p, Vector4.One, default); if (i < n && j < m) { uint k = (uint)(j * (n + 1) + i); o.AddRange([k, k + 1, k + n + 1, k + 1, k + n + 2, k + n + 1]); } } return new(v, [.. o]) { Material = new PbrMaterial(Vector4.One, 0, 1) }; }

    [ModuleInitializer]
    internal static void Turntable()
    {
        foreach (var (name, act, pace) in ((string, string?, float)[])[("shed", null, 0), ("shed-crawl", "stalk", 1.6f), ("shed-run", "stalk", 3.4f), ("shed-call", "call", 0), ("shed-leap", "leap", 0), ("shed-cling", "cling", 0), ("shed-dead", "dead", 0)])
        {
            ShedMotion? motion = null; int done = 0; Show.Add(name, (scene, tick) =>
            {
                motion ??= new(5); while (done <= tick)
                {
                    int t = done % 104; var (phase, share) = act is not ("leap" or "cling") ? ("none", 0f) : t < 34 ? ("windup", t / 34f) : t < 60 ? ("strike", (t - 34) / 26f) : ("recover", (t - 60) / 44f);
                    motion.Tick(new(new(0, 0, -pace * done / 60f + (act == "leap" ? -1.6f * Math.Clamp((t - 34) / 26f, 0, 1) : 0)), 0, act, done, phase, share, new(0, 1.2f, -1.2f), new(1.5f, 1.4f, -3), false, act is null or "call"), at => at with { Y = 0 }); done++;
                }
                motion.Draw(scene, name, tick / 60f, 1, true);
            }, 1.2f);
        }
    }
}
