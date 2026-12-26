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
/// The last part is in WarsGate.cs.
/// </summary>
internal sealed partial class Wars(Vector3 origin) : History(origin)
{
    protected override int Stages => 5;

    private sealed class Wing { public Vector3 At, Before; public int Point; public float Lit; public bool Dead, Taken; public int Daze; }
    private enum Reach { Rest, Curl, Strike, Cut }
    private struct Arm { public Reach Now; public int Age; public Wing? At; public Vector3 Way; }
    private sealed class Spawn { public Vector3 At, Before; public Vector3[]? Tips, TipsBefore; public float Life = Whole, Full = Whole; public readonly Arm[] Arms = new Arm[6]; public int Hit = -9999, Next; public bool Dead; }
    private enum Flight { Circle, Dive, Carry, Flee }
    private sealed class Winged { public Vector3 At, Before, Way; public Flight Now; public int Age, Solid, Seed; public Wing? Prey; public bool Dead; }
    private struct Slab { public Vector3 At, Size; public float Fall; public bool Hit; }

    private const float Whole = 25, Long = 11.5f, Top = 176, Heaven = 150; private const int Curl = 64, Strike = 16;
    private static readonly Vector3 City = new(0, 0, -20);
    private readonly List<Wing> _wings = []; private readonly List<Spawn> _spawn = []; private readonly List<Winged> _winged = []; private readonly List<Slab> _slabs = [];
    private Spawn? _mark; private int _rest, _wave, _pause, _seed, _flash = -999, _fail = -1; private float _city = 1, _below, _belowBefore, _fallen; private int _left = 4;

    private float Chance() { _seed = (_seed * 1103 + 12345) & 0x7fff; return _seed / 32768f; }
    private int Points => 1 + _wings.Count(w => !w.Dead && !w.Taken && w.Lit >= 1);
    private int Alive => _wings.Count(w => !w.Dead);

    protected override void Set(World world, int stage)
    {
        if (stage != 4) _halfway = null; _spawn.Clear(); _winged.Clear(); _slabs.Clear(); (_rest, _mark, _wave, _pause, _seed, _city, _flash, _fail, _below, _fallen) = (0, null, 0, 0, 31 + stage, 1, -999, -1, -14, 0); int many = stage switch { 0 => 4, 2 => Math.Max(3, _left), 4 => 0, _ => Math.Max(2, _left) };
        Hang(world, stage switch { 0 => new(0, 14, 16), 1 => new(0, 4, 0), 2 => new(0, 30, 20), _ => new(0, 12, 0) }, 0, stage == 1 ? 1.1 : stage == 3 ? 1 : 0); _wings.Clear(); for (int i = 0; i < many; i++) _wings.Add(new() { Point = i + 1, At = world.Hero.Eye - O + new Vector3((i - 1.5f) * 3, 0, 4), Before = world.Hero.Eye - O });
        switch (stage)
        {
            case 0: world.Aim("They come down on the city. Sing, and the others close the star"); world.Play("danger", .5f); break;
            case 1: for (int i = 0; i < 52; i++) _slabs.Add(new() { At = new((Chance() - .5f) * 24, 16 + i * 5.4f, (Chance() - .5f) * 24), Size = new(4 + Chance() * 5, 2 + Chance() * 3, 4 + Chance() * 5), Fall = 3 + Chance() * 4 }); world.Aim("The new land sinks, and takes them with it. Up, out of the water", O + new Vector3(0, Top, 0)); world.Play("danger", .7f); break;
            case 2: world.Aim("Others come out of the sky. A shot goes through them, unless they strike"); world.Play("danger", .9f); break;
            case 3: _winged.Add(new() { At = new(0, 34, -14), Before = new(0, 34, -14), Now = Flight.Flee, Solid = 9999 }); world.Aim("It flees to the stars. After it"); world.Play("awe", 1); break;
            case 4: world.Play("", 0); Dusk(world); break;
        }
    }

    private float Thin(float height) => Math.Clamp(1 - height / Heaven, 0, 1);
    protected override void Move(World world, in PlayerCommand command)
    {
        float high = world.Hero.Eye.Y - O.Y; if (Stage == 4) { Tread(world, command); return; }
        if (Stage == 3 && _fail >= 0) { _fallen = MathF.Min(46, _fallen + 13 * World.Dt); Swim(world, command, 3, .03f, at => new(Math.Clamp(at.X, -50, 50), MathF.Max(9, at.Y - _fallen * World.Dt), Math.Clamp(at.Z, -50, 50))); world.Hero.Roll = SinCos(Since * .031).Sin * .5f * MathF.Min(1, _fallen / 20); return; }
        // In the last stage the air gets thin, and the wings find nothing to beat against.
        if (Stage == 3) { Swim(world, command, .4f + 14 * MathF.Sqrt(Thin(high)), .035f, at => new(Math.Clamp(at.X, -50, 50), Math.Clamp(at.Y, 9, Heaven), Math.Clamp(at.Z, -50, 50))); return; }
        if (Stage == 2) Swim(world, command, 14, .035f, at => new(Math.Clamp(at.X, -65, 65), Math.Clamp(at.Y, 12, 78), Math.Clamp(at.Z, -65, 65))); else Swim(world, command, 8.4f, .06f, at => Stage == 1 ? new(Math.Clamp(at.X, -14, 14), MathF.Max(2, at.Y), Math.Clamp(at.Z, -14, 14)) : new(Math.Clamp(at.X, -45, 45), Math.Clamp(at.Y, 2, 34), Math.Clamp(at.Z, -65, 35)));
    }

    public override void Tick(World world, in PlayerCommand command)
    {
        base.Tick(world, command); foreach (var s in _spawn) if (!s.Dead && Down < 0) s.Tips = [.. Enumerable.Range(0, 6).Select(k => Tip(s, k))];
    }

    protected override void Play(World world)
    {
        var hero = world.Hero.Eye - O; foreach (var s in _spawn) (s.Before, s.TipsBefore) = (s.At, s.Tips); foreach (var w in _winged) w.Before = w.At; foreach (var g in _grasps) g.Before = Tip(g); (_belowBefore, _massBefore, _gateBefore) = (_below, _mass, _gate); Lead(world, hero);
        switch (Stage)
        {
            case 0: Drown(world, hero); break;
            case 1: Rise(world, hero); break;
            case 2: Fly(world, hero); break;
            case 3: Leave(world, hero); break;
            case 4: Flee(world); break;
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
            _pause = 0; if (_wave == 3) { _left = Alive; Next(world); return; } _wave++; int many = _wave == 1 ? 1 : 2; for (int i = 0; i < many; i++) { var at = many == 1 ? new Vector3(0, 32, -52) : new(i == 0 ? -34 : 34, 30, -46 + i * 14); float full = _wave == 3 && i == 1 ? 62 : Whole; _spawn.Add(new() { At = at, Before = at, Next = 120 + i * 40, Life = full, Full = full }); } world.Say("spawn", O + _spawn[^1].At, default, _wave / 3f, "spawn"); if (_wave == 2) world.Aim("Cut the arm that draws back"); if (_wave == 3) world.Aim("A great one. The star has to close three times");
            // A new flight takes the places of the fallen, but never all of them.
            if (Alive < 3) { var w = _wings.First(w => w.Dead); (w.Dead, w.At, w.Before) = (false, City + new Vector3(0, 8, 0), City + new Vector3(0, 8, 0)); world.Say("join", O + w.At, default, 1, "kin"); }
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
        if (hero.Y > Top) { _left = Alive; world.Say("splash", O + hero, Vector3.UnitY, 1, "hero"); Next(world); }
    }

    // ---- In the air: the winged ones

    private void Fly(World world, Vector3 hero)
    {
        if (_winged.All(w => w.Dead) && ++_pause > 130)
        {
            _pause = 0; if (_wave == 3) { _left = Alive; Next(world); return; } _wave++; for (int i = 0; i < 2 + _wave * 2; i++) { var (s, c) = SinCos(i * 1.7 + _wave); var at = new Vector3(s * 50, 74, c * 50 - 10); _winged.Add(new() { At = at, Before = at, Seed = i + _wave * 7, Age = -i * 45 }); } world.Say("buzz", O + new Vector3(0, 60, -10), default, _wave / 3f, "winged"); if (_wave == 2) world.Aim("Sing to close the star around you. Its light makes them solid");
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
        if (Stage == 4) return Spend(world, from, way); var eye = from - O; float far = 70; int points = Points;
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

    public override IEnumerable<(string, string)> Prompts(World world) => Stage switch { 0 => _wave < 3 ? [("aim", "Close the star around it"), ("fire", "Cut an arm, or break it when all five points shine")] : [], 1 => [("aim", "Sing: bring back the ones who were struck")], 2 => _wave < 3 ? [("fire", "Shoot when they strike"), ("aim", "Close the star, then fire")] : [], 4 => Asks, _ => [] };
    public override string Where(World world) => Stage == 4 ? $"{base.Where(world)} {Dusky}" : $"{base.Where(world)} wings {Alive} points {Points} city {_city:0.0} below {_below:0} {string.Join(" ", _spawn.Where(s => !s.Dead).Select(s => $"[{s.At:0} life {s.Life:0}]"))} {string.Join(" ", _winged.Where(s => !s.Dead).Select(s => $"[{s.Now} {s.At:0}]"))}";

    // ---- The one who plays by itself

    public override IEnumerable<Vector3> Marks(World world)
    {
        var hero = world.Hero.Eye - O; if (Stage == 4) return _souls.Where(s => s.Out && !s.Follows).Select(s => O + s.At + new Vector3(0, 2.6f, 0));
        if (Stage == 0) return (_mark is { Dead: false } ? _mark : _spawn.Where(s => !s.Dead).OrderBy(s => Length(s.At - City)).FirstOrDefault()) is { } foe ? [O + foe.At + new Vector3(0, foe.Full > Whole ? 9 : 6, 0)] : [];
        if (Stage == 2) return _winged.Where(w => !w.Dead && (w.Solid > 4 || w.Now is Flight.Dive or Flight.Carry)).Select(w => O + w.At + new Vector3(0, 1.4f, 0)); return Stage == 3 && _fail < 0 && _winged.Count > 0 ? [O + _winged[0].At + new Vector3(0, 1.4f, 0)] : [];
    }
    protected override PlayerCommand Think(World world)
    {
        var hero = world.Hero.Eye - O; PlayerCommand Shoot(Vector3 at, float size, PlayerCommand command) => Meets(hero, world.Hero.Forward, at, size) >= 0 && Ready ? command with { Pressed = PlayerButtons.Fire } : command;
        switch (Stage)
        {
            case 0:
                if ((_mark is { Dead: false } ? _mark : _spawn.Where(s => !s.Dead).OrderBy(s => Length(s.At - City)).FirstOrDefault()) is not { } foe) return Fly(world, City + new Vector3(0, 18, -20), new Vector3(0, 14, 10) - hero);
                var from = hero - foe.At; var stand = foe.At + Scale(from, 14.5f / MathF.Max(.1f, Length(from))); stand.Y = MathF.Max(6, stand.Y); foreach (var s in _spawn) if (!s.Dead) for (int k = 0; k < 6; k++) if (s.Arms[k].Now == Reach.Curl && s.Arms[k].Age > 18 && Length(s.At - hero) < 34) { var tip = Tip(s, k); return Shoot(tip, 1.1f, Walk.Toward(world, O + tip)) with { Held = _mark != null ? PlayerButtons.Aim : 0 }; }
                var go = stand - hero; var command = Length(go) > 3 && _mark == null ? Fly(world, foe.At, go) : Walk.Toward(world, O + foe.At); if (Length(foe.At - hero) < 34) command = command with { Held = PlayerButtons.Aim }; return Points > Alive && Points > 1 && _mark == foe ? Shoot(foe.At, 2, command) with { Held = PlayerButtons.Aim } : command;
            case 1:
                var up = new Vector3(0, 10, 0); foreach (var s in _slabs) if (s.At.Y > hero.Y - 1 && s.At.Y < hero.Y + 13 && MathF.Abs(hero.X - s.At.X) < s.Size.X / 2 + 2 && MathF.Abs(hero.Z - s.At.Z) < s.Size.Z / 2 + 2) { float x = hero.X < s.At.X && s.At.X - s.Size.X / 2 > -11.5f || s.At.X + s.Size.X / 2 > 11.5f ? -1 : 1; up += new Vector3(x * 13, -5, 0); break; }
                return Walk.Toward(world, world.Hero.Eye + up) with { MoveY = 1, Pressed = Swoops && Since % 200 < 20 && up.X == 0 ? PlayerButtons.Sprint : 0, Held = _wings.Any(w => w.Daze > 0) ? PlayerButtons.Aim : 0 };
            case 2:
                if (_winged.Where(w => !w.Dead && w.Now == Flight.Carry).OrderByDescending(w => w.At.Y).FirstOrDefault() is { } thief) return Shoot(thief.At, 1.2f, Walk.Toward(world, O + thief.At) with { MoveY = 1 }); if (_winged.Where(w => !w.Dead && w.Solid > 4 | w.Now == Flight.Dive).OrderBy(w => Length(w.At - hero)).FirstOrDefault() is { } diver && Length(diver.At - hero) < 60) return Shoot(diver.At, 1.2f, Walk.Toward(world, O + diver.At));
                var home = new Vector3(0, 40, 0) - hero; var idle = Length(home) > 14 ? Fly(world, new Vector3(0, 46, -10), home) : Walk.Toward(world, O + (_winged.FirstOrDefault(w => !w.Dead)?.At ?? new(0, 50, -20))); return idle with { Held = PlayerButtons.Aim, Pressed = Calls && Points > Math.Max(2, Alive) && Ready && _winged.Any(w => !w.Dead) ? PlayerButtons.Fire : 0 };
            case 4: return Shepherd(world);
            default: return _fail < 0 ? Walk.Toward(world, O + _winged[0].At) with { MoveY = 1 } : Walk.Toward(world, world.Hero.Eye + new Vector3(0, 10, -4));
        }
    }

    // ---- The picture. Verdigris for what came from outside, black for what is not really there, and gold only for the star.

    private static readonly EnvironmentMap Water = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.050f, .095f, .105f), new(.012f, .024f, .028f), i / 16 / 7f))]), Sky = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.10f, .085f, .080f), new(.085f, .050f, .028f), i / 16 / 7f))]);
    private readonly Dictionary<object, Living.Figure> _figures = []; private readonly Living.Flesh _flesh = new(); private readonly Dictionary<int, (Vertex[], uint[])> _chunks = []; private (Vertex[], uint[])? _town; private bool _landed; private static (Vertex[], uint[])? _shaft;
    private Living.Figure Figure(object of) { if (!_figures.TryGetValue(of, out var figure)) _figures[of] = figure = new(_figures.Count + 23); return figure; }
    private static readonly (Vertex[], uint[]) Floor = Living.Blocks([(new(-200, -1, -220), new(200, 0, 180))]), Stone = Living.Blocks([(new(-.5f), new(.5f))]);
    private static readonly (Vertex[], uint[]) Star = new Living.Shape().Plate(Living.Shape.Star(default, 1, .43f), default, 0, .12f, .35f, Living.Ochre).Turned(Matrix4x4.CreateRotationY(MathF.PI), s => s.Plate(Living.Shape.Star(default, 1, .43f), default, 0, .12f, .35f, Living.Ochre)).Done();
    // Clouds as they carved them: flat scrolls, one over the other.
    private static readonly (Vertex[], uint[]) Cloud = new Living.Shape().Turned(Matrix4x4.CreateRotationX(MathF.PI / 2), s => { for (int k = 0; k < 7; k++) { var middle = new Vector2((k - 3) * 4.2f, 2.4f * MathF.Sin(k * 2.3f)); float r = 5.5f - MathF.Abs(k - 3) * .9f; Vector2[] round = [.. Enumerable.Range(0, 28).Select(i => middle + r * new Vector2(MathF.Cos(i * MathF.Tau / 28), MathF.Sin(i * MathF.Tau / 28)))]; for (int j = 0; j < 3; j++) s.Plate([.. round.Select(p => middle + (p - middle) * (1 - j * .28f))], middle, j * .5f, j * .5f + .5f, .12f, j % 2 == 0 ? Living.Bare : Living.Ochre * new Vector4(.7f, .7f, .7f, 1)); } }).Done();
    // The winged ones: a jointed body like a shrimp, a head that is only feelers, and wings of thin plates.
    private static readonly Vector4 Rind = new(3.4f, 1.5f, 1.25f, .05f);
    private static readonly (Vertex[], uint[]) Husk = new Living.Shape().Rod([.. Enumerable.Range(0, 25).Select(i => i / 24f).Select(t => new Vector3(0, .75f - 1.7f * t, .15f + 1.1f * t * t))], [.. Enumerable.Range(0, 25).Select(i => i / 24f).Select(t => (.42f * MathF.Sqrt(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Min(1, t * .9f + .08f)))) + .02f) * (1 - .16f * MathF.Pow(MathF.Abs(MathF.Sin(t * 22)), 6)))], 14, Rind).Turned(Matrix4x4.Identity, s =>
    {
        for (int k = 0; k < 22; k++) { float a = k * 2.4f, up = k / 21f; var way = Vector3.Normalize(new(MathF.Cos(a) * MathF.Sqrt(1 - up * up), up * 1.2f - .1f, MathF.Sin(a) * MathF.Sqrt(1 - up * up) - .3f)); var root = new Vector3(0, .95f, -.05f); s.Rod([.. Enumerable.Range(0, 7).Select(i => root + way * (.12f + i * .085f) + new Vector3(0, .02f * i * MathF.Sin(k), 0))], [.. Enumerable.Range(0, 7).Select(i => .055f - .006f * i)], 6, Living.Ochre); }
        foreach (int side in (int[])[-1, 1]) for (int k = 0; k < 4; k++) { var root = new Vector3(side * .25f, .35f - k * .34f, .15f + k * .12f); var knee = root + new Vector3(side * (.75f - k * .07f), .22f, -.35f); var foot = knee + new Vector3(side * .12f, -.75f, -.30f); s.Rod([.. Enumerable.Range(0, 9).Select(i => Vector3.Lerp(root, knee, i / 8f)), .. Enumerable.Range(1, 8).Select(i => Vector3.Lerp(knee, foot, i / 8f))], [.. Enumerable.Range(0, 17).Select(i => .075f - .0035f * i)], 7, Rind); foreach (int j in (int[])[-1, 1]) s.Rod([foot, foot + new Vector3(j * .07f, -.08f, -.05f), foot + new Vector3(j * .03f, -.20f, -.06f)], [.035f, .035f, .006f], 5, Rind); }
    }).Done();
    private static readonly (Vertex[], uint[]) Vane = new Living.Shape().Turned(Matrix4x4.Identity, s =>
    {
        // One wing to +X: ribs that spread, and plates between them.
        Vector3 Tip(int k) { float a = .75f - k * .30f; return new(2.7f * MathF.Cos(a) * (1 - k * .06f), 1.7f * MathF.Sin(a), .25f + k * .22f); } for (int k = 0; k < 6; k++) { var tip = Tip(k); s.Rod([.. Enumerable.Range(0, 9).Select(i => tip * (i / 8f) + new Vector3(0, .22f * MathF.Sin(i / 8f * MathF.PI), 0))], [.. Enumerable.Range(0, 9).Select(i => .055f - .005f * i)], 6, Rind); if (k == 5) continue; var next = Tip(k + 1); for (int j = 1; j < 8; j++) { float t = j / 8f; Vector3 On(Vector3 to) => to * t + new Vector3(0, .22f * MathF.Sin(t * MathF.PI), 0); s.Rod([.. Enumerable.Range(0, 5).Select(i => Vector3.Lerp(On(tip), On(next), i / 4f))], [.. Enumerable.Repeat(.15f, 5)], 5, Living.Ochre * new Vector4(.55f, .5f, .5f, 1)); } }
    }).Done();

    private static readonly (Vertex[], uint[])[] Tower = [.. Enumerable.Range(0, 4).Select(k => { var storey = new Houses().Storey(default, 1, 3.1f - k * .5f, 2.9f - k * .5f, 3.5f, k * .31f, k + 3); if (k == 3) storey.House(new(0, 3.4f, 0), 2.2f, 3.5f, 8); return storey.Done(); })];
    private static (Vertex[], uint[]) Town(bool land)
    {
        // Under water they stand close and high, on land there are fewer and broader ones.
        var town = new Houses(); Vector3 last = default; float before = 0; for (int i = 3; i < 60; i++) { float a = i * 2.399963f, r = 8 + MathF.Sqrt(i) * 9.5f, high = (8 + i * 7 % 13) * (land ? .9f : 1.35f), wide = 5.5f + i % 4; var at = City + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r); town.House(at, wide, high, i + (land ? 100 : 0)); if (i % 3 == 0 && last != default && Vector3.Distance(at, last) < 60) town.Bridge(last with { Y = MathF.Min(before, high) * .55f }, at with { Y = MathF.Min(before, high) * .55f }, .8f); if (i % 3 == 0) (last, before) = (at, high); } return town.Done();
    }
    private static (Vertex[], uint[]) Shaft() { var all = new List<(Vector3, Vector3)>(); for (int i = 0; i < 16; i++) for (int k = 0; k < 9; k++) { float a = i * MathF.Tau / 16, far = 31 + (i * 5 + k * 7) % 6 * 1.4f; var at = new Vector3(MathF.Cos(a) * far, 0, MathF.Sin(a) * far); all.Add((at + new Vector3(-7, k * 20 - 30, -7), at + new Vector3(7, k * 20 - 10, 7))); } return Living.Blocks(all); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Stage == 4) { Night(scene, world, sight); return; }
        var stone = new List<Instance>(); var gold = new List<Instance>(); var stars = new List<Instance>(); var husks = new List<Instance>(); var vanes = new List<Instance>(); var shades = new List<Instance>(); var folds = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend; var hero = sight.Eye - O; float thin = Stage == 3 ? Thin(hero.Y) : 1; bool sea = Stage < 2; var whole = Matrix4x4.CreateTranslation(O);
        scene.Environment = new EnvironmentLighting(sea ? Water : Sky) { Intensity = .12f + .88f * thin }; scene.ClearColor = sea ? new(.012f, .030f, .034f, 1) : new Vector4(Vector3.Lerp(new(.006f, .008f, .013f), new(.120f, .074f, .040f), thin), 1);
        scene.Batches.Add(Living.Vault(sight.Eye, thin, sea)); if (Stage != 1)
        {
            if (_town == null || _landed != !sea) (_town, _landed) = (Town(!sea), !sea); scene.Batches.Add(Living.Thing(_town.Value, [new(whole, Vector4.One)], 1, "wars-town")); scene.Batches.Add(Living.Bed(Floor, [new(whole, Vector4.One)], "wars-bed"));
            // The three towers in the middle are what they tear at.
            List<Instance>[] towers = [[], [], [], []]; for (int i = 0; i < 3; i++) { var (s, c) = SinCos(i * Math.Tau / 3 + .5); for (int k = 0; k < 4; k++) { float gone = Math.Clamp((1 - _city) * 4 - (3 - k), 0, 1); if (gone < 1) towers[k].Add(new(Matrix4x4.CreateTranslation(O + City + new Vector3(s * 5, k * 3.5f - gone * 3.4f, c * 5)), Vector4.One)); } }
            for (int k = 0; k < 4; k++) if (towers[k].Count > 0) scene.Batches.Add(Living.Thing(Tower[k], [.. towers[k]], 1, "wars-tower"));
        }
        else scene.Batches.Add(Living.Bed(_shaft ??= Shaft(), [new(whole, Vector4.One)], "wars-shaft"));
        foreach (var w in _wings)
        {
            if (w.Dead) continue; var at = O + Vector3.Lerp(w.Before, w.At, blend); var figure = Figure(w.Point); figure.Move(Clock, O + w.At - new Vector3(0, 1.1f, 0), (float)world.Hero.Yaw, w.Daze > 0 || w.Taken ? "recoil" : "fly", at + sight.Forward * 9, at + sight.Forward * 9); if (Vector3.Distance(at, sight.Eye) > 2.4f) figure.Draw(scene, sight.Eye, blend, 1, "wars-kin", 0, 6);
            if (w.Lit <= 0) continue; var top = at + new Vector3(0, 1.7f, 0); stars.Add(new(Matrix4x4.CreateScale(.75f * w.Lit) * Matrix4x4.CreateRotationY(time * .03f + w.Point) * Matrix4x4.CreateTranslation(top), Vector4.One)); sight.Lights.Add(LocalLight.Point(top, new Vector3(1, .66f, .24f) * 26 * w.Lit, 9)); for (int k = 0; k < 10; k++) { var (s, c) = SinCos(k * Math.Tau / 10 + time * .01f); var out_ = new Vector3(s, c, 0); gold.Add(Living.Line(top + out_ * (1 + .2f * MathF.Sin(time * .2f + k)), out_ * (.6f * w.Lit), 1.6f)); }
            // Lit points are joined by strokes, as the carver joins the points of a star.
            foreach (var next in _wings) if (w.Lit >= 1 && next.Lit >= 1 && !next.Dead && next.Point > w.Point) { var end = O + Vector3.Lerp(next.Before, next.At, blend) + new Vector3(0, 1.7f, 0); int count = Math.Clamp((int)(Vector3.Distance(top, end) / .7f), 1, 40); for (int k = 0; k < count; k++) gold.Add(Living.Line(Vector3.Lerp(top, end, (k + .5f) / count), (end - top) / count * .7f, 1.4f)); }
        }
        int number = 0; foreach (var s in _spawn)
        {
            number += 40; if (s.Dead) continue; var at = O + Vector3.Lerp(s.Before, s.At, blend); float big = s.Full > Whole ? 1.5f : 1, slow = time / 60; var to = Vector3.Normalize(sight.Eye - at); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); Vector3 up = Vector3.UnitY;
            // A head like a bag over a body that hangs, and a beard of feelers.
            _flesh.Reach(at, at + up * 1.2f * big, at + (up * 2.6f + to * .4f) * big, at + (up * 3.6f + to * .1f) * big, 2.0f * big, 1.75f * big, slow, number); _flesh.Reach(at, at - up * 1.4f * big, at - (up * 3 - to * .4f) * big, at - (up * 4.6f + to * .8f) * big, 2.0f * big, .7f * big, slow, number + 1);
            for (int k = 0; k < 9; k++) { float a = (k - 4) * .26f, wave = MathF.Sin(slow * 2.2f + k * 1.3f); var way = Vector3.Normalize(to * MathF.Cos(a) + side * MathF.Sin(a)); var root = at + (up * 1.7f + way * 1.3f) * big; _flesh.Reach(root, root + way * .9f * big, root + (way * 1.2f - up * 1.2f + side * .3f * wave) * big, root + (way * (.8f + .3f * wave) - up * 2.5f + side * .5f * wave) * big, .34f * big, .08f, slow, number + 2 + k); }
            foreach (int k in (int[])[-1, 1]) _flesh.Eye(at + (up * 2.7f + to * 1.75f + side * k * .85f) * big, to + side * k * .25f, .46f * big, 1, 1.1f, number + k);
            foreach (int k in (int[])[-1, 1]) for (int j = 0; j < 3; j++) { var root = at + (side * k * 1.1f + up * .9f - to * 1.2f) * big; float beat = MathF.Sin(slow * 1.8f) * .8f; _flesh.Reach(root, root + (side * k * 2 + up * (2.6f - j)) * big, root + (side * k * (4.6f - j * .7f) + up * (2.4f - j * 1.5f + beat)) * big, root + (side * k * (5.6f - j * 1.2f) + up * (.6f - j * 1.6f + beat)) * big, .42f * big, .06f, slow, number + 12 + j + k * 4); }
            for (int k = 0; k < 6; k++)
            {
                var now = s.Tips?[k] ?? Tip(s, k); var tip = O + Vector3.Lerp(s.TipsBefore?[k] ?? now, now, blend); var way = tip - at; float far = way.Length(); var bend = new Vector3(MathF.Sin(time * .04f + k), -1.6f + .5f * MathF.Cos(time * .05f + k), MathF.Cos(time * .043f + k * 2)); _flesh.Reach(at + way / far * .8f, at + way * .35f + bend, at + way * .7f + bend * .6f, tip, .95f * big, .24f, slow, number + 20 + k);
                // The arm that draws back: strokes of gold stand round its tip.
                if (s.Arms[k].Now is Reach.Curl or Reach.Strike) { float open = s.Arms[k].Now == Reach.Strike ? 1 : Math.Clamp(s.Arms[k].Age / 40f, 0, 1); for (int j = 0; j < 14; j++) { float a = j * MathF.Tau / 14 + time * .05f; var out_ = side * MathF.Cos(a) + up * MathF.Sin(a); gold.Add(Living.Line(tip + out_ * (1.3f - .5f * open), out_ * (.35f + .7f * open), 3)); } sight.Lights.Add(LocalLight.Point(tip, new Vector3(1, .5f, .15f) * 40 * open, 8)); }
            }
            sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 5, 0) + to * 7 - side * 5, new Vector3(1, .88f, .60f) * 330, 24)); _flesh.Foreign(scene, 1 - s.Life / s.Full, $"wars-spawn{number}");
        }
        for (int i = 0; i < _slabs.Count; i++) { var s = _slabs[i]; if (MathF.Abs(s.At.Y - hero.Y) > 60) continue; if (!_chunks.TryGetValue(i, out var chunk)) _chunks[i] = chunk = new Houses().Torn(s.Size, i + 5).Done(); scene.Batches.Add(Living.Thing(chunk, [new(Matrix4x4.CreateTranslation(O + s.At - new Vector3(0, s.Fall * (1 - blend) / -60, 0)), Vector4.One)], 1, "wars-slab")); }
        if (Stage == 1)
        {
            // What pulls the land down reaches after them.
            float below = float.Lerp(_belowBefore, _below, sight.Blend);
            for (int k = 0; k < 14; k++) { var (s, c) = SinCos(k * 2.4); var root = O + new Vector3(c * 11, below - 14, s * 11); float a = time * .02f + k; _flesh.Reach(root, root + new Vector3(MathF.Sin(a) * 2, 6, MathF.Cos(a) * 2), root + new Vector3(MathF.Sin(a + 1.4f) * 4, 12, MathF.Cos(a * 1.1f + 2) * 4), root + new Vector3(MathF.Sin(a + 2.6f) * 5, 17, MathF.Cos(a * 1.1f + 3) * 5), 2.3f, .35f, time / 60, k); } foreach (int k in (int[])[-1, 1]) _flesh.Eye(O + new Vector3(k * 5, below - 13, 0), Vector3.Normalize(sight.Eye - O - new Vector3(k * 5, below - 13, 0)), 2.6f, 1, 1.4f, k + 5); _flesh.Foreign(scene, 0, "wars-deep");
            sight.Lights.Add(LocalLight.Point(O + new Vector3(4, MathF.Min(Top, hero.Y + 24), -6), new Vector3(.70f, 1, .88f) * 800, 62, true)); sight.Lights.Add(LocalLight.Point(O + new Vector3(0, below - 6, 0), new Vector3(1, .5f, .2f) * 260, 34)); sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * 2 - Vector3.UnitX * 4, new Vector3(1, .72f, .42f) * 190, 46)); sight.Lights.Add(LocalLight.Point(sight.Eye - sight.Forward * 2 - Vector3.UnitX * 3, new Vector3(1, .72f, .42f) * 40, 12));
        }
        foreach (var w in _winged)
        {
            if (w.Dead) continue; var at = O + Vector3.Lerp(w.Before, w.At, blend); var way = w.At - w.Before; way.Y = 0; if (way.LengthSquared() < 1e-6f) way = sight.Eye - at; float turn = MathF.Atan2(-way.X, -way.Z); bool real = w.Solid > 0; var stand = Matrix4x4.CreateScale(1.15f) * Matrix4x4.CreateRotationX(w.Now == Flight.Dive ? -.7f : -.2f) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); (real ? husks : shades).Add(new(stand, Vector4.One));
            foreach (int k in (int[])[0, 1]) for (int j = 0; j < 2; j++) (real ? vanes : folds).Add(new(Matrix4x4.CreateScale(j == 0 ? 1 : .72f) * Matrix4x4.CreateRotationZ(MathF.Sin(time * .7f + j + w.Seed) * .55f - j * .3f) * Matrix4x4.CreateRotationY(k * MathF.PI) * Matrix4x4.CreateTranslation(0, .35f - j * .4f, .2f) * stand, Vector4.One));
            if (Stage == 3) sight.Lights.Add(LocalLight.Point(at - new Vector3(3, 3, -3), new Vector3(1, .66f, .36f) * 120, 14)); if (w.Now == Flight.Dive) { sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 1, 0), new Vector3(1, .45f, .3f) * 24, 9)); for (int k = 0; k < 9; k++) { var (s, c) = SinCos(k * Math.Tau / 9); gold.Add(Living.Line(at + new Vector3(s, .4f + c, 0) * 1.6f, new Vector3(s, c, 0) * .7f, 2)); } }
        }
        if (Stage == 3) for (int i = 0; i < 260 && thin < .98f; i++) { float a = i * 2.399963f, up = (i + .5f) / 260, r = MathF.Sqrt(1 - up * up); var way = new Vector3(MathF.Cos(a) * r, up, MathF.Sin(a) * r); gold.Add(Living.Line(sight.Eye + way * 90, Vector3.Normalize(Vector3.Cross(way, Vector3.UnitX)) * ((1 - thin) * (.8f + i % 3 * .5f)), 7 * (1 - thin))); }
        if (sea) for (int i = 0; i < 90; i++) { var p = new Vector3((i * 37.1f) % 60 - 30, ((i * 13.7f + time * .02f) % 40 + 40) % 40 - 20 + hero.Y, (i * 23.3f) % 60 - 40); gold.Add(Living.Line(O + p, new(0, .10f, 0), .35f)); }
        if (Stage >= 2) { var clouds = new List<Instance>(); for (int i = 0; i < 46; i++) clouds.Add(new(Matrix4x4.CreateScale(1 + i % 3 * .5f, 1.4f, 1 + i % 3 * .4f) * Matrix4x4.CreateRotationY(i * 1.3f) * Matrix4x4.CreateTranslation(O + new Vector3((i * 47.3f + time * .02f) % 230 - 115, i % 4 == 3 ? 82 + i % 7 * 5 : 9 + i % 5 * 2.2f, (i * 61.7f) % 230 - 115)), Vector4.One)); scene.Batches.Add(Living.Thing(Cloud, [.. clouds], 1, "wars-clouds") with { Passes = RenderPass.Color }); }
        if (sea && Stage == 0) { sight.Lights.Add(LocalLight.Spot(O + new Vector3(-50, 70, 40), new Vector3(.66f, 1, .84f) * 2.4f, 260, Vector3.Normalize(new(50, -70, -66)), .6f, .9f, shadows: true) with { Falloff = 0, Scatter = .2f, Near = 25 }); sight.Lights.Add(LocalLight.Point(O + City + new Vector3(0, 6, 9), new Vector3(1, .62f, .30f) * 160, 34)); }
        else if (!sea) sight.Lights.Add(LocalLight.Spot(O + new Vector3(-160, 74, 60), new Vector3(1, .62f, .34f) * (3.4f * (.25f + .75f * thin)), 420, Vector3.Normalize(new(160, -44, -80)), .6f, .9f, shadows: true) with { Falloff = 0, Scatter = 0, Near = 50 });
        float flash = 1 - (time - _flash) / 26; if (flash is > 0 and <= 1) sight.Lights.Add(LocalLight.Point(sight.Eye + sight.Forward * 6, new Vector3(1, .70f, .30f) * 1100 * flash, 60));
        if (stone.Count > 0) scene.Batches.Add(Living.Thing(Stone, [.. stone], 1, "wars-stone")); if (stars.Count > 0) scene.Batches.Add(Living.Thing(Star, [.. stars], 1, "wars-stars") with { Passes = RenderPass.Color }); if (husks.Count > 0) { scene.Batches.Add(Living.Thing(Husk, [.. husks], 1, "wars-husks")); scene.Batches.Add(Living.Thing(Vane, [.. vanes], 1, "wars-vanes")); }
        if (shades.Count > 0) { scene.Batches.Add(Living.Shade(Husk, [.. shades], "wars-shades")); scene.Batches.Add(Living.Shade(Vane, [.. folds], "wars-folds")); }
        Living.Cuts(scene, Rays, time, _ => -9999); foreach (var (from, to, at) in Rays) { float gone = (time - at) / 24; if (gone is >= 0 and <= 1) sight.Lights.Add(LocalLight.Point(Vector3.Lerp(from, to, Math.Clamp(gone * 5, .3f, .96f)), new Vector3(1, .66f, .24f) * 40 * (1 - gone), 9)); }
        Living.Hold(scene, sight, Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0, time, Voice(blend), Charge, 1); if (gold.Count > 0) scene.Batches.Add(Living.Strokes([.. gold], "wars-gold"));
        // Above the city the sea is not deep. The land sinks far down, and on the way up the light comes back.
        if (sea) Shallows.Draw(scene, sight, O.Y + (Stage == 0 ? 46 : Top + 2), time, .5f, 1, new(.62f, 1, .80f));
    }
}
