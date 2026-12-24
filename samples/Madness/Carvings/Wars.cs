using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The wars. What comes from outside is made of other matter, and it closes again behind a single shot. Five of the disturbers at once undo it, so you lead
/// four others: sing, and they fly to the points of a star. The star takes two seconds to close, and those who stand in it can be struck. In the sea it
/// closes around the spawn, in the air around yourself, and there it makes the winged ones solid. The war is won, and what it cost is the way to the stars.
/// </summary>
internal sealed class Wars(Vector3 origin) : History(origin)
{
    protected override int Stages => 4;

    private sealed class Wing { public Vector3 At, Before; public int Point; public float Lit; public bool Dead, Taken; public int Daze; }
    private enum Reach { Rest, Curl, Strike, Cut }
    private struct Arm { public Reach Now; public int Age; public Wing? At; public Vector3 Way; }
    private sealed class Spawn { public Vector3 At, Before; public float Life = Whole, Full = Whole; public readonly Arm[] Arms = new Arm[6]; public int Hit = -9999, Next; public bool Dead; }
    private enum Flight { Circle, Dive, Carry, Flee }
    private sealed class Winged { public Vector3 At, Before, Way; public Flight Now; public int Age, Solid, Seed; public Wing? Prey; public bool Dead; }
    private struct Slab { public Vector3 At, Size; public float Fall; public bool Hit; }

    private const float Whole = 25, Long = 11.5f, Top = 176, Heaven = 150; private const int Curl = 64, Strike = 16;
    private static readonly Vector3 City = new(0, 0, -20);
    private readonly List<Wing> _wings = []; private readonly List<Spawn> _spawn = []; private readonly List<Winged> _winged = []; private readonly List<Slab> _slabs = [];
    private Spawn? _mark; private int _rest, _wave, _pause, _seed, _flash = -999, _fail = -1; private float _city = 1, _below, _fallen; private int _left = 4;

    private float Chance() { _seed = (_seed * 1103 + 12345) & 0x7fff; return _seed / 32768f; }
    private int Points => 1 + _wings.Count(w => !w.Dead && !w.Taken && w.Lit >= 1);
    private int Living => _wings.Count(w => !w.Dead);

    protected override void Set(World world, int stage)
    {
        _spawn.Clear(); _winged.Clear(); _slabs.Clear(); (_rest, _mark, _wave, _pause, _seed, _city, _flash, _fail, _below, _fallen) = (0, null, 0, 0, 31 + stage, 1, -999, -1, -14, 0); int many = stage switch { 0 => 4, 2 => Math.Max(3, _left), _ => Math.Max(2, _left) };
        Hang(world, stage switch { 0 => new(0, 14, 16), 1 => new(0, 4, 0), 2 => new(0, 30, 20), _ => new(0, 12, 0) }, 0, stage == 1 ? 1.1 : stage == 3 ? 1 : 0); _wings.Clear(); for (int i = 0; i < many; i++) _wings.Add(new() { Point = i + 1, At = world.Hero.Eye - O + new Vector3((i - 1.5f) * 3, 0, 4), Before = world.Hero.Eye - O });
        switch (stage)
        {
            case 0: world.Aim("They come down on the city. Sing, and the others close the star"); break;
            case 1: for (int i = 0; i < 52; i++) _slabs.Add(new() { At = new((Chance() - .5f) * 24, 16 + i * 5.4f, (Chance() - .5f) * 24), Size = new(4 + Chance() * 5, 2 + Chance() * 3, 4 + Chance() * 5), Fall = 3 + Chance() * 4 }); world.Aim("The new land sinks, and takes them with it. Up, out of the water", O + new Vector3(0, Top, 0)); break;
            case 2: world.Aim("Others come out of the sky. A shot goes through them, unless they strike"); break;
            case 3: _winged.Add(new() { At = new(0, 34, -14), Before = new(0, 34, -14), Now = Flight.Flee, Solid = 9999 }); world.Aim("It flees to the stars. After it"); break;
        }
    }

    private float Thin(float height) => Math.Clamp(1 - height / Heaven, 0, 1);
    protected override void Move(World world, in PlayerCommand command)
    {
        float high = world.Hero.Eye.Y - O.Y;
        if (Stage == 3 && _fail >= 0) { _fallen = MathF.Min(46, _fallen + 13 * World.Dt); Swim(world, command, 3, .03f, at => new(Math.Clamp(at.X, -50, 50), MathF.Max(9, at.Y - _fallen * World.Dt), Math.Clamp(at.Z, -50, 50))); world.Hero.Roll = SinCos(Since * .031).Sin * .5f * MathF.Min(1, _fallen / 20); return; }
        // In the last stage the air gets thin, and the wings find nothing to beat against.
        if (Stage == 3) { Swim(world, command, .4f + 14 * MathF.Sqrt(Thin(high)), .035f, at => new(Math.Clamp(at.X, -50, 50), Math.Clamp(at.Y, 9, Heaven), Math.Clamp(at.Z, -50, 50))); return; }
        if (Stage == 2) Swim(world, command, 14, .035f, at => new(Math.Clamp(at.X, -65, 65), Math.Clamp(at.Y, 12, 78), Math.Clamp(at.Z, -65, 65))); else Swim(world, command, 8.4f, .06f, at => Stage == 1 ? new(Math.Clamp(at.X, -14, 14), MathF.Max(2, at.Y), Math.Clamp(at.Z, -14, 14)) : new(Math.Clamp(at.X, -45, 45), Math.Clamp(at.Y, 2, 34), Math.Clamp(at.Z, -65, 35)));
    }

    protected override void Play(World world)
    {
        var hero = world.Hero.Eye - O; foreach (var s in _spawn) s.Before = s.At; foreach (var w in _winged) w.Before = w.At; Lead(world, hero);
        switch (Stage)
        {
            case 0: Drown(world, hero); break;
            case 1: Rise(world, hero); break;
            case 2: Fly(world, hero); break;
            case 3: Leave(world, hero); break;
        }
    }

    // ---- The five

    // Where a point of the star is: around the spawn in the sea, around the one who sings in the air.
    private Vector3 Corner(World world, Vector3 hero, Wing wing)
    {
        var middle = _mark?.At ?? hero; var ahead = _mark == null ? world.Hero.Forward : _mark.At - hero; ahead = Scale(ahead, 1 / MathF.Max(.1f, Length(ahead))); var right = new Vector3(-ahead.Z, 0, ahead.X); right = Scale(right, 1 / MathF.Max(.1f, Length(right))); var up = new Vector3(right.Y * ahead.Z - right.Z * ahead.Y, right.Z * ahead.X - right.X * ahead.Z, right.X * ahead.Y - right.Y * ahead.X);
        var (s, c) = SinCos(wing.Point * Math.Tau / 5 + Math.PI); float wide = _mark == null ? 5.5f : 8.5f; var at = middle + Scale(right, s * wide) + Scale(up, c * wide) + Scale(ahead, _mark == null ? 6 : -3); at.Y = MathF.Max(1.6f, at.Y); return at;
    }
    private void Lead(World world, Vector3 hero)
    {
        if (!Calls) _mark = null; else if (Stage == 0 && _mark is null or { Dead: true }) { float best = .82f; _mark = null; foreach (var s in _spawn) { var to = s.At - hero; float cos = Dot(to, world.Hero.Forward) / MathF.Max(.1f, Length(to)); if (!s.Dead && Length(to) < 40 && cos > best) (_mark, best) = (s, cos); } }
        if (_rest > 0) _rest--; bool star = _rest == 0 && Calls && (Stage == 2 || _mark != null); var (sy, cy) = SinCos(world.Hero.Yaw);
        foreach (var w in _wings)
        {
            w.Before = w.At; if (w.Dead || w.Taken) continue; if (w.Daze > 0) { w.Daze--; w.At.Y -= 2 * World.Dt; w.Lit = 0; continue; }
            var (s, c) = SinCos(Clock * .017 + w.Point * 1.7); float side = (w.Point - 2.5f) * 3.4f; var to = star ? Corner(world, hero, w) : hero + new Vector3(cy * side + sy * -4, s * .8f - 1, sy * side + cy * 4) + new Vector3(0, 0, c * .5f); var way = to - w.At; float far = Length(way), pace = Stage >= 2 ? 19 : 13; w.At += Scale(way, MathF.Min(.12f, pace * World.Dt / MathF.Max(.01f, far)));
            bool was = w.Lit >= 1; w.Lit = Math.Clamp(w.Lit + (star && far < 2.2f ? World.Dt / 2.1f : -World.Dt * 2), 0, 1); if (!was && w.Lit >= 1) world.Say("point", O + w.At, default, Points / 5f, "kin", $"{Points}");
        }
    }
    private void Lose(World world, Wing wing) { wing.Dead = true; wing.Lit = 0; world.Say("headless", O + wing.At, default, 1, "kin"); }

    // ---- In the sea: the spawn

    private Vector3 Tip(Spawn s, int k)
    {
        ref var arm = ref s.Arms[k]; var (sin, cos) = SinCos(k * Math.Tau / 6 + Clock * .006); var rest = new Vector3(cos * 7, -2.5f + SinCos(Clock * .03 + k * 2).Sin * 1.4f, sin * 7); var back = Scale(arm.Way, 4.6f) + new Vector3(0, 4.4f, 0);
        return s.At + arm.Now switch { Reach.Curl => Exact.Lerp(rest, back, MathF.Min(1, arm.Age / 30f)), Reach.Strike => arm.Age < Strike ? Exact.Lerp(back, Scale(arm.Way, Long), arm.Age / (float)Strike) : Exact.Lerp(Scale(arm.Way, Long), rest, (arm.Age - Strike) / 50f), Reach.Cut => Scale(rest, .35f), _ => rest };
    }
    private void Drown(World world, Vector3 hero)
    {
        if (_spawn.All(s => s.Dead) && ++_pause > (_wave == 0 ? 150 : 200))
        {
            _pause = 0; if (_wave == 3) { _left = Living; Next(world); return; } _wave++; int many = _wave == 1 ? 1 : 2; for (int i = 0; i < many; i++) { var at = many == 1 ? new Vector3(0, 32, -52) : new(i == 0 ? -34 : 34, 30, -46 + i * 14); float full = _wave == 3 && i == 1 ? 62 : Whole; _spawn.Add(new() { At = at, Before = at, Next = 120 + i * 40, Life = full, Full = full }); } world.Say("spawn", O + _spawn[^1].At, default, _wave / 3f, "spawn"); if (_wave == 2) world.Aim("Cut the arm that draws back"); if (_wave == 3) world.Aim("A great one. The star has to close three times");
            // A new flight takes the places of the fallen, but never all of them.
            if (Living < 3) { var w = _wings.First(w => w.Dead); (w.Dead, w.At, w.Before) = (false, City + new Vector3(0, 8, 0), City + new Vector3(0, 8, 0)); world.Say("join", O + w.At, default, 1, "kin"); }
        }
        foreach (var s in _spawn)
        {
            if (s.Dead) continue; if (Clock - s.Hit > 90) s.Life = MathF.Min(s.Full, s.Life + 2.2f * World.Dt); var to = City + new Vector3(0, 9, 0) - s.At; float far = Length(to); if (far > 9) s.At += Scale(to, 2.4f * World.Dt / far); else { _city -= World.Dt / 34; if (Clock % 60 == 0) world.Say("tear", O + City, default, 1 - _city, "stone"); if (_city <= 0) { world.Aim("The city has fallen"); Harm(world, 2, O + hero, 0); return; } }
            if (--s.Next <= 0)
            {
                // It takes the nearest one, and draws an arm back first.
                Wing? prey = null; float near = Length(hero - s.At); var at = hero; foreach (var w in _wings) if (!w.Dead && Length(w.At - s.At) is var d && d < near) (prey, near, at) = (w, d, w.At); int k = -1; for (int i = 0; i < 6; i++) if (s.Arms[i].Now == Reach.Rest) { k = i; break; }
                s.Next = _wave < 2 ? 110 : s.Full > Whole ? 48 : 72; if (near < Long + 1 && k >= 0) { s.Arms[k] = new() { Now = Reach.Curl, At = prey, Way = Scale(at - s.At, 1 / MathF.Max(.1f, near)) }; world.Say("curl", O + s.At, default, 1, "spawn"); }
            }
            for (int k = 0; k < 6; k++)
            {
                ref var arm = ref s.Arms[k]; arm.Age++; if (arm.Now is Reach.Curl or Reach.Strike && arm.Age < Strike) { var at = arm.At?.At ?? hero; var way = at - s.At; if (arm.Now == Reach.Curl) arm.Way = Scale(way, 1 / MathF.Max(.1f, Length(way))); }
                if (arm.Now == Reach.Curl && arm.Age > Curl) { arm.Now = Reach.Strike; arm.Age = 0; world.Say("lash", O + s.At, arm.Way, 1, "spawn"); }
                else if (arm.Now == Reach.Strike) { var tip = Tip(s, k); if (arm.Age <= Strike + 4) { foreach (var w in _wings) if (!w.Dead && Length(w.At - tip) < 1.8f) { Lose(world, w); arm.Age = Strike + 5; break; } if (Length(hero - tip) < 1.8f) { Harm(world, .36f, O + s.At, 10); arm.Age = Strike + 5; } } if (arm.Age > Strike + 50) { arm.Now = Reach.Rest; arm.Age = 0; } }
                else if (arm.Now == Reach.Cut && arm.Age > 420) { arm.Now = Reach.Rest; arm.Age = 0; world.Say("regrow", O + s.At, default, 1, "spawn"); }
            }
        }
    }

    // ---- The land sinks, and you rise

    private void Rise(World world, Vector3 hero)
    {
        _below += (Since < 200 ? 2 : 5.6f) * World.Dt; _below = MathF.Max(_below, hero.Y - 30);
        for (int i = 0; i < _slabs.Count; i++)
        {
            var s = _slabs[i]; s.At.Y -= s.Fall * World.Dt; var off = hero - s.At; float x = s.Size.X / 2 + .8f - MathF.Abs(off.X), y = s.Size.Y / 2 + 1 - MathF.Abs(off.Y), z = s.Size.Z / 2 + .8f - MathF.Abs(off.Z);
            if (x > 0 && y > 0 && z > 0) { if (!s.Hit) { s.Hit = true; Harm(world, .22f, O + s.At with { Y = hero.Y }, 5); world.Say("impact", O + hero, -Vector3.UnitY, 1, "stone"); } world.Hero.Eye += x < z ? new Vector3(off.X < 0 ? -.12f : .12f, -s.Fall * World.Dt, 0) : new(0, -s.Fall * World.Dt, off.Z < 0 ? -.12f : .12f); }
            foreach (var w in _wings) if (!w.Dead && w.Daze == 0 && MathF.Abs(w.At.X - s.At.X) < s.Size.X / 2 + .2f && MathF.Abs(w.At.Z - s.At.Z) < s.Size.Z / 2 + .2f && MathF.Abs(w.At.Y - s.At.Y) < s.Size.Y / 2 + .4f) { w.Daze = 50; world.Say("impact", O + w.At, default, .5f, "stone"); } _slabs[i] = s;
        }
        // Whoever has been struck comes back when somebody sings.
        foreach (var w in _wings) { if (Calls && w.Daze > 5) w.Daze = 5; if (!w.Dead && w.At.Y < _below + 4) Lose(world, w); }
        if (hero.Y < _below + 5) { Harm(world, .5f, O + new Vector3(hero.X, _below, hero.Z), 2); _below -= 9; world.Say("lash", O + hero, Vector3.UnitY, 1.4f, "spawn"); }
        if (hero.Y > Top) { _left = Living; world.Say("splash", O + hero, Vector3.UnitY, 1, "hero"); Next(world); }
    }

    // ---- In the air: the winged ones

    private void Fly(World world, Vector3 hero)
    {
        if (_winged.All(w => w.Dead) && ++_pause > 130)
        {
            _pause = 0; if (_wave == 3) { _left = Living; Next(world); return; } _wave++; for (int i = 0; i < 2 + _wave * 2; i++) { var (s, c) = SinCos(i * 1.7 + _wave); var at = new Vector3(s * 50, 74, c * 50 - 10); _winged.Add(new() { At = at, Before = at, Seed = i + _wave * 7, Age = -i * 45 }); } world.Say("buzz", O + new Vector3(0, 60, -10), default, _wave / 3f, "winged"); if (_wave == 2) world.Aim("Sing to close the star around you. Its light makes them solid");
        }
        foreach (var w in _winged)
        {
            if (w.Dead) continue; w.Age++; if (w.Solid > 0) w.Solid--; var target = w.Prey?.At ?? hero;
            switch (w.Now)
            {
                case Flight.Circle:
                    var (s, c) = SinCos(Clock * .012 + w.Seed * 1.1); var to = hero + new Vector3(s * 26, 9 + w.Seed % 3 * 4, c * 26); w.At += Shorten(Scale(to - w.At, .03f), 17 * World.Dt);
                    if (w.Age > 110 + w.Seed % 4 * 40) { w.Now = Flight.Dive; w.Age = 0; var free = _wings.Where(k => !k.Dead && !k.Taken).ToArray(); w.Prey = free.Length == 0 || Chance() < .4f ? null : free[(int)(Chance() * free.Length)]; world.Say("dive", O + w.At, default, 1, "winged"); } break;
                // Only what strikes is really there.
                case Flight.Dive:
                    w.Solid = Math.Max(w.Solid, 2); var way = target - w.At; float far = Length(way); w.Way = Exact.Lerp(w.Way, Scale(way, 25 / MathF.Max(.1f, far)), .10f); w.At += Scale(w.Way, World.Dt);
                    if (far < 2) { if (w.Prey is { Dead: false, Taken: false } prey) { prey.Taken = true; prey.Lit = 0; w.Now = Flight.Carry; w.Age = 0; world.Say("taken", O + w.At, default, 1, "kin"); world.Aim("It has one of yours. Shoot it down"); break; } if (w.Prey == null) Harm(world, .3f, O + w.At, 9); w.Now = Flight.Circle; w.Age = 0; } else if (w.Age > 200 || w.Prey is { Taken: true } or { Dead: true }) { w.Now = Flight.Circle; w.Age = 40; } break;
                case Flight.Carry: w.Solid = Math.Max(w.Solid, 2); w.At += Scale(new Vector3(SinCos(w.Seed).Sin * 2, 6.4f, SinCos(w.Seed).Cos * 2), World.Dt); w.Prey!.At = w.At - new Vector3(0, 2, 0); if (w.At.Y > 84) { Lose(world, w.Prey); w.Dead = true; world.Say("gone", O + w.At, default, 1, "winged"); } break;
            }
        }
    }

    // ---- The price

    private void Leave(World world, Vector3 hero)
    {
        var w = _winged[0]; float thin = Thin(hero.Y);
        if (_fail < 0)
        {
            // It is always just out of reach, and it does not need the air.
            var to = hero + new Vector3(0, 13 + 17 * (1 - thin), 0) + Scale(world.Hero.Forward, 7); w.At += Shorten(Scale(to - w.At, .05f), 17 * World.Dt); if (Since % 50 == 0) world.Say("wings", O + hero, Vector3.UnitY, 1 - thin, "hero"); if (thin < .3f && Since % 120 == 0) world.Aim(thin < .12f ? "The air ends here. It did not, once" : "Higher", O + w.At);
            if (thin < .035f || Since > 2400) { _fail = 0; world.Say("fail", O + hero, -Vector3.UnitY, 1, "hero"); world.Aim("You can fly to the stars no longer"); }
        }
        else
        {
            _fail++; w.At.Y += 26 * World.Dt; foreach (var k in _wings) if (!k.Dead && hero.Y < 34) k.At = Exact.Lerp(k.At, hero + new Vector3((k.Point - 2.5f) * 1.3f, -1.4f, 0), .08f);
            if (hero.Y < 34 && _fallen > 0) _fallen = MathF.Max(2, _fallen - 34 * World.Dt); if (hero.Y < 14 || _fail > 1100) { world.Say("caught", O + hero, default, 1, "kin"); Next(world); }
        }
    }

    protected override Vector3 Disturb(World world, Vector3 from, Vector3 way)
    {
        var eye = from - O; float far = 70; int points = Points;
        if (Stage == 2 && Calls && points >= 3)
        {
            // The star shines in all directions.
            _flash = Clock; _rest = 300; world.Say("star", from, way, points / 5f, "hero", $"{points}"); foreach (var w in _winged) if (!w.Dead && Length(w.At - eye) < 16 + points * 4) w.Solid = Math.Max(w.Solid, points * 34); foreach (var w in _wings) w.Lit = 0; return from + Scale(way, 6);
        }
        Winged? thing = null; foreach (var w in _winged) if (!w.Dead && Meets(eye, way, w.At, 1.5f) is >= 0 and var t && t < far) (far, thing) = (t, w); if (thing != null)
        {
            if (Stage == 3) { world.Say("through", O + thing.At, way, 1, "winged"); return O + thing.At; } if (thing.Solid <= 0) { world.Say("through", O + thing.At, way, .6f, "winged"); return from + Scale(way, 70); }
            thing.Dead = true; if (thing.Now == Flight.Carry) { thing.Prey!.Taken = false; world.Say("freed", O + thing.At, default, 1, "kin"); world.Aim("Drive them out of the sky"); } world.Say("banish", O + thing.At, way, 1, "winged"); return O + thing.At;
        }
        Spawn? body = null; int arm = -1; foreach (var s in _spawn)
        {
            if (s.Dead) continue; if (Meets(eye, way, s.At, 2.9f) is >= 0 and var t && t < far) (far, body, arm) = (t, s, -1); for (int k = 0; k < 6; k++) if (s.Arms[k].Now is Reach.Curl or Reach.Strike && Meets(eye, way, Tip(s, k), 1.5f) is >= 0 and var a && a < far + 3) (far, body, arm) = (a, s, k);
        }
        var at = from + Scale(way, far); if (body == null) return at; if (arm >= 0) { body.Arms[arm].Now = Reach.Cut; body.Arms[arm].Age = 0; world.Say("cut", at, way, 1, "spawn"); return at; }
        // One point is nothing, and five are everything.
        if (body != _mark) points = 1; body.Life -= points * points; body.Hit = Clock; world.Say(points > 1 ? "star" : "swallow", at, way, points / 5f, "spawn", $"{points}"); if (points > 1) { _flash = Clock; foreach (var w in _wings) w.Lit = 0; } if (body.Life > 0) return at; body.Dead = true; _mark = null; world.Say("banish", at, way, 1.4f, "spawn"); return at;
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Stage switch { 0 => _wave < 3 ? [("aim", "Close the star around it"), ("fire", "Cut an arm, or break it when all five points shine")] : [], 1 => [("aim", "Sing: bring back the ones who were struck")], 2 => _wave < 3 ? [("fire", "Shoot when they strike"), ("aim", "Close the star, then fire")] : [], _ => [] };
    public override string Where(World world) => $"{base.Where(world)} wings {Living} points {Points} city {_city:0.0} below {_below:0} {string.Join(" ", _spawn.Where(s => !s.Dead).Select(s => $"[{s.At:0} life {s.Life:0}]"))} {string.Join(" ", _winged.Where(s => !s.Dead).Select(s => $"[{s.Now} {s.At:0}]"))}";

    // ---- The one who plays by itself

    protected override PlayerCommand Think(World world)
    {
        var hero = world.Hero.Eye - O; PlayerCommand Shoot(Vector3 at, float size, PlayerCommand command) => Meets(hero, world.Hero.Forward, at, size) >= 0 && Ready ? command with { Pressed = PlayerButtons.Fire } : command;
        switch (Stage)
        {
            case 0:
                if ((_mark is { Dead: false } ? _mark : _spawn.Where(s => !s.Dead).OrderBy(s => Length(s.At - City)).FirstOrDefault()) is not { } foe) return Fly(world, City + new Vector3(0, 18, -20), new Vector3(0, 14, 10) - hero);
                var from = hero - foe.At; var stand = foe.At + Scale(from, 14.5f / MathF.Max(.1f, Length(from))); stand.Y = MathF.Max(6, stand.Y); foreach (var s in _spawn) if (!s.Dead) for (int k = 0; k < 6; k++) if (s.Arms[k].Now == Reach.Curl && s.Arms[k].Age > 18 && Length(s.At - hero) < 34) { var tip = Tip(s, k); return Shoot(tip, 1.1f, Walk.Toward(world, O + tip)) with { Held = _mark != null ? PlayerButtons.Aim : 0 }; }
                var go = stand - hero; var command = Length(go) > 3 && _mark == null ? Fly(world, foe.At, go) : Walk.Toward(world, O + foe.At); if (Length(foe.At - hero) < 34) command = command with { Held = PlayerButtons.Aim }; return Points > Living && Points > 1 && _mark == foe ? Shoot(foe.At, 2, command) with { Held = PlayerButtons.Aim } : command;
            case 1:
                var up = new Vector3(0, 10, 0); foreach (var s in _slabs) if (s.At.Y > hero.Y - 1 && s.At.Y < hero.Y + 13 && MathF.Abs(hero.X - s.At.X) < s.Size.X / 2 + 2 && MathF.Abs(hero.Z - s.At.Z) < s.Size.Z / 2 + 2) { float x = hero.X < s.At.X && s.At.X - s.Size.X / 2 > -11.5f || s.At.X + s.Size.X / 2 > 11.5f ? -1 : 1; up += new Vector3(x * 13, -5, 0); break; }
                return Walk.Toward(world, world.Hero.Eye + up) with { MoveY = 1, Pressed = Swoops && Since % 200 < 20 && up.X == 0 ? PlayerButtons.Sprint : 0, Held = _wings.Any(w => w.Daze > 0) ? PlayerButtons.Aim : 0 };
            case 2:
                if (_winged.Where(w => !w.Dead && w.Now == Flight.Carry).OrderByDescending(w => w.At.Y).FirstOrDefault() is { } thief) return Shoot(thief.At, 1.2f, Walk.Toward(world, O + thief.At) with { MoveY = 1 }); if (_winged.Where(w => !w.Dead && w.Solid > 4 | w.Now == Flight.Dive).OrderBy(w => Length(w.At - hero)).FirstOrDefault() is { } diver && Length(diver.At - hero) < 60) return Shoot(diver.At, 1.2f, Walk.Toward(world, O + diver.At));
                var home = new Vector3(0, 40, 0) - hero; var idle = Length(home) > 14 ? Fly(world, new Vector3(0, 46, -10), home) : Walk.Toward(world, O + (_winged.FirstOrDefault(w => !w.Dead)?.At ?? new(0, 50, -20))); return idle with { Held = PlayerButtons.Aim, Pressed = Calls && Points > Math.Max(2, Living) && Ready && _winged.Any(w => !w.Dead) ? PlayerButtons.Fire : 0 };
            default: return _fail < 0 ? Walk.Toward(world, O + _winged[0].At) with { MoveY = 1 } : Walk.Toward(world, world.Hero.Eye + new Vector3(0, 10, -4));
        }
    }

    // ---- The picture, plain

    private static readonly EnvironmentMap Water = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.14f, .30f, .34f), new(.02f, .05f, .07f), i / 16 / 7f))]), Sky = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.30f, .32f, .42f), new(.42f, .30f, .20f), i / 16 / 7f))]);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var kin = new List<Instance>(); var red = new List<Instance>(); var stone = new List<Instance>(); var flesh = new List<Instance>(); var glow = new List<Instance>(); var beams = new List<Instance>(); var ghosts = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend; var hero = sight.Eye - O; float thin = Stage == 3 ? Thin(hero.Y) : 1;
        scene.Environment = new EnvironmentLighting(Stage < 2 ? Water : Sky) { Intensity = .12f + .88f * thin }; scene.ClearColor = Stage < 2 ? new(.012f, .045f, .055f, 1) : new Vector4(new Vector3(.16f, .15f, .19f) * thin, 1); var tone = new Vector4(.45f, .43f, .36f, 1);
        if (Stage != 1) for (int i = 0; i < 46; i++) { float a = i * 2.399963f, r = 5 + MathF.Sqrt(i) * 8.5f, high = 4 + i * 7 % 11 * (Stage == 0 ? 1.1f : .7f); if (i < 3) high = 11; stone.Add(new(Set(O + City + new Vector3(MathF.Cos(a) * r, high / 2, MathF.Sin(a) * r), new(4.2f - i % 3, high, 4.2f - i % 4 * .6f), a), tone * (i < 3 ? .5f + .5f * _city : .8f))); if (i % 4 == 0) stone.Add(new(Set(O + City + new Vector3(MathF.Cos(a) * r, high + 1, MathF.Sin(a) * r), new(1.6f, 2.4f, 1.6f), a), tone)); }
        stone.Add(new(Set(O + new Vector3(0, Stage == 1 ? -40 : -.5f, -20), new(400, 1, 400)), new(.16f, .18f, .16f, 1)));
        foreach (var w in _wings) if (!w.Dead) { var at = O + Vector3.Lerp(w.Before, w.At, blend); Kin(kin, red, at - new Vector3(0, 1.1f, 0), w.Point, time + w.Point * 40); float beat = MathF.Sin(time * (Stage >= 2 ? .22f : .1f) + w.Point) * .7f; foreach (int k in (int[])[-1, 1]) kin.Add(new(Rod(at, at + new Vector3(k * 2.1f, .5f + beat, .5f), .26f), new(.42f, .4f, .33f, 1))); if (w.Lit > 0) { glow.Add(new(Set(at + new Vector3(0, 1.6f, 0), new(.2f + .5f * w.Lit)), new(.6f, 1, 1, 1))); if (w.Lit >= 1) { var next = _wings.FirstOrDefault(n => n.Point == w.Point + 1 && !n.Dead && n.Lit >= 1); if (next != null) beams.Add(new(Rod(at + new Vector3(0, 1.6f, 0), O + next.At + new Vector3(0, 1.6f, 0), .06f), Vector4.One)); } } }
        foreach (var s in _spawn)
        {
            if (s.Dead) continue; var at = O + Vector3.Lerp(s.Before, s.At, blend); float wide = s.Full > Whole ? 1.5f : 1; var skin = new Vector4(.10f, .22f, .15f, 1) * (.4f + .6f * s.Life / s.Full); for (int i = 0; i < 26; i++) { float a = i * 2.399963f, up = (i + .5f) / 13 - 1, r = MathF.Sqrt(1 - up * up); flesh.Add(new(Set(at + new Vector3(MathF.Cos(a) * r * 1.6f, up * 2.5f + .6f, MathF.Sin(a) * r * 1.6f) * wide, new(wide * 1.9f + .2f * MathF.Sin(time * .06f + i))), skin)); } foreach (int k in (int[])[-1, 1]) glow.Add(new(Set(at + Vector3.Normalize(sight.Eye - at) * 2.5f + new Vector3(k * .7f, .8f, 0), new(.5f)), new(1, .8f, .2f, 1)));
            for (int k = 0; k < 6; k++) { var tip = O + Tip(s, k); var last = at; for (int j = 1; j <= 7; j++) { float t = j / 7f; var p = Vector3.Lerp(at, tip, t) + new Vector3(MathF.Sin(time * .04f + j + k), MathF.Sin(t * MathF.PI) * -1.6f + MathF.Cos(time * .05f + j * 1.3f + k) * .4f, 0) * (1 - t * .7f); flesh.Add(new(Rod(last, p, 1.1f - t * .85f), skin)); last = p; } if (s.Arms[k].Now is Reach.Curl or Reach.Strike) glow.Add(new(Set(last, new(.8f + .3f * MathF.Sin(time * .4f))), new(1, .25f, .1f, 1))); }
            sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 4, 0), new Vector3(.4f, .9f, .4f) * 30, 16));
        }
        foreach (var s in _slabs) if (MathF.Abs(s.At.Y - hero.Y) < 70) stone.Add(new(Set(O + s.At, s.Size, 0), new(.24f, .32f, .26f, 1)));
        if (Stage == 1) { for (int k = 0; k < 14; k++) { var root = O + new Vector3(MathF.Cos(k * 2.4f) * 11, _below - 14, MathF.Sin(k * 2.4f) * 11); var last = root; for (int j = 1; j < 9; j++) { var p = root + new Vector3(MathF.Sin(time * .02f + j * .6f + k) * j * .5f, j * 2.1f, MathF.Cos(time * .023f + j * .5f + k * 2) * j * .5f); flesh.Add(new(Rod(last, p, 2.2f - j * .22f), new(.07f, .16f, .11f, 1))); last = p; } } foreach (int k in (int[])[-1, 1]) glow.Add(new(Set(O + new Vector3(k * 5, _below - 13, 0), new(3)), new(1, .8f, .2f, 1))); sight.Lights.Add(LocalLight.Point(O + new Vector3(0, MathF.Min(Top, hero.Y + 26), 0), new Vector3(.5f, .85f, 1) * 900, 60)); }
        foreach (var w in _winged)
        {
            if (w.Dead) continue; var at = O + Vector3.Lerp(w.Before, w.At, blend); var list = w.Solid > 0 ? flesh : ghosts; var skin = w.Solid > 0 ? new Vector4(.62f, .34f, .32f, 1) : new Vector4(.05f, .03f, .08f, 1); for (int i = 0; i < 5; i++) list.Add(new(Set(at + new Vector3(0, .5f - i * .34f, i * .3f), new(.95f - i * .12f)), skin)); foreach (int k in (int[])[-1, 1]) for (int j = 0; j < 2; j++) list.Add(new(Rod(at, at + new Vector3(k * 2.4f, (j == 0 ? 1 : -.2f) + MathF.Sin(time * .7f + j) * .8f, .6f + j * .8f), .3f), skin)); if (w.Now == Flight.Dive) glow.Add(new(Set(at + new Vector3(0, .9f, 0), new(.5f)), new(1, .3f, .7f, 1)));
        }
        if (Stage == 3) for (int i = 0; i < 260; i++) { float a = i * 2.399963f, up = (i + .5f) / 260; float r = MathF.Sqrt(1 - up * up); glow.Add(new(Set(sight.Eye + new Vector3(MathF.Cos(a) * r, up, MathF.Sin(a) * r) * 900, new(2.4f * (1 - thin))), new(.6f, .7f, .8f, 1))); }
        if (Stage < 2) for (int i = 0; i < 90; i++) { var p = new Vector3((i * 37.1f + hero.X * 0) % 60 - 30, ((i * 13.7f + time * .02f) % 40 + 40) % 40 - 20 + hero.Y, (i * 23.3f) % 60 - 40); beams.Add(new(Set(O + p, new(.05f)), new(.2f, .3f, .3f, 1))); }
        else if (Stage == 2) for (int i = 0; i < 40; i++) ghosts.Add(new(Set(O + new Vector3((i * 47.3f) % 190 - 95, 8 + i % 5 * 2, (i * 61.7f) % 190 - 95), new(20, 3, 14)), new(.35f, .33f, .36f, 1)));
        sight.Lights.Add(LocalLight.Point(O + City + new Vector3(0, 30, 16), new Vector3(.6f, .85f, 1) * (Stage == 0 ? 700 : 0), 90)); float flash = 1 - (time - _flash) / 26; if (flash is > 0 and <= 1) sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * 6, new Vector3(.6f, .95f, 1) * 1500 * flash, 60));
        foreach (var (from, to, at) in Rays) { float age = (time - at) / 24; if (age is < 0 or > 1 || Vector3.DistanceSquared(from, to) < .04f) continue; beams.Add(new(Rod(from, to, .07f * (1 - age)), Vector4.One)); }
        void Add(Mesh mesh, List<Instance> parts, string id) { if (parts.Count > 0) scene.Batches.Add(new(mesh, [.. parts]) { Id = id }); }
        Add(Block, kin, "wars-kin"); Add(Ball, red, "wars-red"); Add(Block, stone, "wars-stone"); Add(Ball, flesh, "wars-flesh"); Add(Glow, glow, "wars-glow"); Add(Beam, beams, "wars-beams"); Add(Ghost, ghosts, "wars-ghosts");
    }
}
