using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The coming of the Old Ones. First the fall: the air burns whoever flies alone, so you ride in the wake of another, and nobody can lead for long.
/// Then the making: living matter that you pull into a shape with your own hands, and that keeps it only while you sing to it. Then the first city:
/// the same creature is a prop, a bridge and a shield, and the hot springs decide when you need which. At last it does something that nobody told it.
/// </summary>
internal sealed class Coming(Vector3 origin) : History(origin)
{
    protected override int Stages => 4;
    protected override bool Armed => Stage == 0;

    // ---- The fall. The swarm hangs in the air and everything else comes at it. Ahead is -Z.

    private sealed class Rider { public Vector3 At, Before; public float Slot, Heat; public int Seed, Peel; public bool Dead, Back, Dived; }
    private struct Rock { public Vector3 At, Drift; public float Size; }
    private const int Fire = 17 * 60, Sea = 50 * 60, Splash = 58 * 60; private const float Rush = 62;
    private readonly List<Rider> _riders = []; private readonly List<Rock> _rocks = []; private float _heat; private int _seed, _lost; private Vector2 _slide;
    /// <summary>How many came down alive. They build the city.</summary>
    public int Landed { get; private set; } = 8;
    private bool _sheltered;

    // ---- The matter

    private Vector3 _at, _before, _size, _was, _to; private bool _held; private bool? _sends; private Vector3 _grip, _side; private float _reach;
    private const float Mass = 60, Least = 1.7f; private static readonly Vector3 Lump = new(3.92f);

    // ---- The city

    private enum Task { Lift, Bridge }
    private sealed class Job(Task task, Vector3 at, float needs) { public Task Task = task; public Vector3 At = at; public float Needs = needs, Done; public bool Ready; }
    private static readonly Vector3 Tower = new(0, 0, -30), Spring = new(0, 0, -50);
    private readonly List<Job> _jobs = []; private int _open, _kin, _boil, _wave; private readonly List<Vector3> _workers = [];
    private int _lesson, _hold; private static readonly string[] Lessons = ["Take hold of it and pull it upward", "Pull it out to one side", "Sing, and it goes where you look"]; private static readonly Vector3 Yonder = new(9, 0, -16);

    protected override void Set(World world, int stage)
    {
        (_held, _hold, _boil, _wave, _size, _was, _heat, _slide, _target, _sends) = (false, 0, 0, 0, Lump, Lump, 0, default, default, null);
        switch (stage)
        {
            case 0:
                Hang(world, default, 0, -.12); _riders.Clear(); _rocks.Clear(); (_seed, _lost) = (77, 0); for (int i = 0; i < 11; i++) { var (s, c) = SinCos(i * 2.4); _riders.Add(new() { Seed = i, Heat = i * 4 % 11 * .085f, Slot = -7 - i % 6 * 5, At = new(s * (4 + i % 4 * 2.6f), c * (3 + i % 3 * 2), -7 - i % 6 * 5) }); }
                world.Aim("Fly with the swarm"); break;
            case 1: Hang(world, new(0, 3.2f, 1), 0, -.1); _at = _before = new(0, 0, -9); _lesson = 0; _jobs.Clear(); world.Aim(Lessons[0]); break;
            case 2:
                Hang(world, new(0, 4, -8), 0, -.1); _at = _before = new(4, 0, -17); _kin = Math.Max(6, Landed); _jobs.Clear(); _open = 0;
                Plan(); _workers.Clear(); for (int i = 0; i < _kin; i++) _workers.Add(new(-13 + i % 4 * 2, 0, -20)); world.Aim("Raise the first city"); break;
            case 3: if (_jobs.Count == 0) Plan(); foreach (var job in _jobs) job.Ready = true; _at = _before = new(9, 0, -24); Hang(world, new(0, 3, -12), 0, .35); world.Aim("Look at what you have made"); break;
        }
    }

    private void Plan() => _jobs.AddRange([new(Task.Lift, new(-13, 0, -26), 7), new(Task.Bridge, new(14, 0, -27), 9.5f), new(Task.Lift, new(-13, 0, -36), 8.6f), new(Task.Bridge, new(14, 0, -37), 11.5f), new(Task.Lift, Tower, 10.6f)]);

    protected override void Move(World world, in PlayerCommand command)
    {
        if (Stage > 0) { Swim(world, command, 6.4f, .07f, Keep); return; }
        // Falling, the wings only choose where in the swarm you are.
        var hero = world.Hero; hero.Yaw = Math.Clamp(hero.Yaw, -.9, .9); hero.Pitch = Math.Clamp(hero.Pitch, -.8, .7); var at = hero.Eye - O; var want = new Vector2((float)Math.Clamp(command.MoveX, -1, 1) * 9, (float)Math.Clamp(command.MoveY, -1, 1) * 9); _slide += (want - _slide) * .07f;
        at.X = Math.Clamp(at.X + _slide.X * World.Dt, -17, 17); at.Y = Math.Clamp(at.Y + _slide.Y * World.Dt, -12, 12); at.Z = 0; hero.Eye = O + at; hero.Feet = hero.Eye - new Vector3(0, Tall, 0); hero.Speed = Rush; hero.Grounded = false; hero.Roll += (_slide.X * .035f - hero.Roll) * .1f;
    }
    private Vector3 Keep(Vector3 at)
    {
        at = new(Math.Clamp(at.X, -26, 26), Math.Clamp(at.Y, 1.6f, 15), Math.Clamp(at.Z, -52, 6)); var off = at - _at; float x = _size.X / 2 + .8f - MathF.Abs(off.X), z = _size.Z / 2 + .8f - MathF.Abs(off.Z); if (Stage == 3 || x <= 0 || z <= 0 || off.Y > _size.Y + .6f) return at;
        if (x < z) at.X += off.X < 0 ? -x : x; else at.Z += off.Z < 0 ? -z : z; return at;
    }

    protected override void Play(World world)
    {
        switch (Stage)
        {
            case 0: Fall(world); break;
            case 1: Knead(world); Teach(world); break;
            case 2: Knead(world); Build(world); break;
            case 3: Unasked(world); break;
        }
    }

    // ---- The rules of the fall

    private float Chance() { _seed = (_seed * 1103 + 12345) & 0x7fff; return _seed / 32768f; }
    private static float Across(Vector3 a, Vector3 b) { float x = a.X - b.X, y = a.Y - b.Y; return MathF.Sqrt(x * x + y * y); }
    private bool Behind(Vector3 at, Rider? me) { foreach (var r in _riders) if (r != me && !r.Dead && !r.Dived && at.Z - r.At.Z is > 2.5f and < 19 && Across(at, r.At) < 2.3f) return true; return false; }

    private void Fall(World world)
    {
        var hero = world.Hero.Eye - O; bool burns = Since > Fire && Since < Sea + 120; if (Since == Fire - 150) world.Aim("The air burns. Ride in the wake of another");
        foreach (var r in _riders)
        {
            if (r.Dead) continue; r.Before = r.At; var (s, c) = SinCos(Since * .008 + r.Seed * 1.3); var (s2, _) = SinCos(Since * .013 + r.Seed * 2.1); var to = new Vector3(s * (4 + r.Seed % 4 * 2.6f), s2 * (3 + r.Seed % 3 * 2) - 1, r.Slot);
            // Nobody can lead for long. Who has burned enough falls back and lets the next one go ahead.
            bool open = burns && !Behind(r.At, r) && !(hero.Z - r.At.Z < -2.5f && Across(hero, r.At) < 2.3f); if (burns) r.Heat = Math.Clamp(r.Heat + (open ? 1 / 600f : -1 / 220f), 0, 1); if (r.Heat >= 1 && !r.Back && _riders.Count(k => !k.Dead && k.Back) * 5 < _riders.Count(k => !k.Dead) * 2) { r.Back = true; world.Say("fall-back", O + r.At, default, 1, "kin"); } if (r.Back && r.Heat < .1f) r.Back = false;
            if (r.Back) to = new(hero.X * .8f + s * 3, hero.Y * .8f + s2 * 3, 9 + r.Seed % 3 * 3); if (r.Peel > 0) { r.Peel--; to.X += r.Seed % 2 == 0 ? 7 : -7; }
            if (Since > Sea + r.Seed * 14) { to = new((r.Seed % 4 - 1.5f) * 6.4f, (r.Seed % 3 - 1) * 6, -80); if (!r.Dived && r.At.Z < -52) { r.Dived = true; world.Say("splash", O + r.At, default, 1, "kin"); } }
            if (!r.Dived) r.At = Exact.Lerp(r.At, to, r.Peel > 0 ? .05f : .022f);
        }
        _sheltered = Behind(hero, null); if (burns) { _heat += _sheltered ? -1 / 150f : 1 / 330f; _heat = Math.Clamp(_heat, 0, 1.01f); if (_heat > 1) { _heat = .5f; Harm(world, .34f, O + hero + new Vector3(0, 0, -1), 0); world.Say("burn", O + hero, default, 1, "hero"); } if (Since % 30 == 0) world.Say("blaze", O + hero, default, _heat, "hero"); }
        if (Since < Sea - 60 && Since > 200 && Since % (Since < Fire ? 74 : 58) == 0)
        {
            var alive = _riders.Where(r => !r.Dead).ToArray(); var aim = Chance() < .34f || alive.Length == 0 ? hero : alive[(int)(Chance() * alive.Length)].At; var from = new Vector3(aim.X + (Chance() - .5f) * 60, aim.Y + (Chance() - .3f) * 40, -190); float time = (190 + MathF.Min(0, aim.Z)) / Rush;
            _rocks.Add(new() { At = from, Drift = new((aim.X - from.X) / time, (aim.Y - from.Y) / time, Rush), Size = 1.3f + Chance() * 1.3f }); world.Say("meteor", O + from, default, 1, "stone");
        }
        for (int i = _rocks.Count - 1; i >= 0; i--)
        {
            var rock = _rocks[i]; float z = rock.At.Z; rock.At += Scale(rock.Drift, World.Dt); _rocks[i] = rock; if (rock.At.Z > 25) { _rocks.RemoveAt(i); continue; }
            foreach (var r in _riders) if (!r.Dead && !r.Dived)
            {
                float left = (r.At.Z - rock.At.Z) / Rush; if (left is > 0 and < .5f && r.Peel == 0 && (r.Seed * 7 + i) % 3 != 0 && Across(rock.At + Scale(rock.Drift, left), r.At) < rock.Size + 1) r.Peel = 50;
                if (z < r.At.Z && rock.At.Z >= r.At.Z && Across(rock.At, r.At) < rock.Size + .5f) { r.Dead = true; _lost++; world.Say("headless", O + r.At, default, 1, "kin"); }
            }
            if (z < 0 && rock.At.Z >= 0) { if (Across(rock.At, hero) < rock.Size + .5f) { Harm(world, .4f, O + rock.At, 0); _slide = new(hero.X < rock.At.X ? -14 : 14, 4); world.Say("impact", O + hero, default, 1, "stone"); } else if (Across(rock.At, hero) < 7) world.Say("whoosh", O + rock.At, rock.Drift, 1, "stone"); }
        }
        if (Since == Sea) world.Aim("Dive where another has broken the water");
        if (Since < Splash) return; bool hole = _riders.Any(r => r.Dived && Across(hero, r.At) < 2.6f); world.Say("splash", O + hero, default, hole ? 1 : 2, "hero"); if (!hole) { Harm(world, .55f, O + hero, 0); if (Down >= 0) return; } Landed = _riders.Count(r => !r.Dead); Next(world);
    }

    protected override Vector3 Disturb(World world, Vector3 from, Vector3 way)
    {
        float far = 150; int hit = -1; for (int i = 0; i < _rocks.Count; i++) if (Meets(from - O, way, _rocks[i].At + Scale(_rocks[i].Drift, .04f), _rocks[i].Size + .7f) is >= 0 and var t && t < far) (far, hit) = (t, i);
        if (hit >= 0) { world.Say("shatter", O + _rocks[hit].At, way, 1, "stone"); _rocks.RemoveAt(hit); } return from + Scale(way, far);
    }

    // ---- Living matter under the hands

    private PlayerButtons _buttons;
    public override void Tick(World world, in PlayerCommand command) { _buttons = command.Held | command.Pressed; base.Tick(world, command); }

    // Whoever holds it pulls the side where the hand is. What it gains there it loses elsewhere, for there is never more of it.
    private void Knead(World world)
    {
        var eye = world.Hero.Eye - O; var way = world.Hero.Forward; _before = _at; _was = _size; bool pulls = (_buttons & PlayerButtons.Fire) != 0;
        if (pulls && !_held && Hits(eye, way) is >= 0 and var t && t < 19) { _held = true; _reach = t; _grip = eye + Scale(way, t); var off = _grip - _at; _side = new(off.X < 0 ? -1 : 1, 1, off.Z < 0 ? -1 : 1); world.Say("grip", O + _grip, default, 1, "hero", "matter"); }
        if (!pulls) _held = false;
        if (_held)
        {
// It is tough. The hand may be ahead of it, and it follows.
            var pull = eye + Scale(way, _reach) - _grip; float x = MathF.Abs(pull.X), y = MathF.Abs(pull.Y), z = MathF.Abs(pull.Z); int axis = y >= x && y >= z ? 1 : x >= z ? 0 : 2; float by = Math.Clamp(pull[axis] * .16f, -.045f, .045f); _grip[axis] += by; for (int i = 0; i < 3; i++) if (i != axis) _grip[i] += pull[i] * .05f; Stretch(axis, by * _side[axis] * 1.8f); if (Since % 20 == 0) world.Say("knead", O + _grip, pull, MathF.Min(1, Length(pull) * 10), "hero", "matter");
        }
        // Look at it and sing, and it keeps its shape. Look elsewhere and sing, and it goes there, for as long as you hold the note.
        if (!Calls) _sends = null; else _sends ??= Hits(eye, way) < 0; if (_sends == true && way.Y < -.02f && !_held) { float far = eye.Y / -way.Y; if (far < 45) _to = eye + Scale(way, far); var go = _to - _at; go.Y = 0; float left = Length(go); if (left > .2f) _at += Scale(go, MathF.Min(1, 6.2f / (1 + _size.Y * .07f) * World.Dt / left)); }
        // It forgets its shape, unless somebody sings.
        if (!Calls && !_held) _size = Exact.Lerp(_size, Lump, 1 / 700f); _at = new(Math.Clamp(_at.X, -22, 22), 0, Math.Clamp(_at.Z, -47, -3)); Even(-1);
    }
    private float Hits(Vector3 eye, Vector3 way)
    {
        float near = 0, far = 60; var low = _at - new Vector3(_size.X / 2 + .3f, 0, _size.Z / 2 + .3f); var high = low + new Vector3(_size.X + .6f, _size.Y + .5f, _size.Z + .6f);
        for (int i = 0; i < 3; i++) { if (MathF.Abs(way[i]) < 1e-5f) { if (eye[i] < low[i] || eye[i] > high[i]) return -1; continue; } float a = (low[i] - eye[i]) / way[i], b = (high[i] - eye[i]) / way[i]; if (a > b) (a, b) = (b, a); near = MathF.Max(near, a); far = MathF.Min(far, b); } return near > far ? -1 : near;
    }
    private void Stretch(int axis, float by) { _size[axis] = Math.Clamp(_size[axis] + Math.Clamp(by, -.35f, .35f), Least, 13); Even(axis); }
    private void Even(int kept)
    {
        // Two sides share what is left. If one of them gets too thin, the other gives.
        if (kept < 0) { float all = MathF.Cbrt(Mass / (_size.X * _size.Y * _size.Z)); _size = Scale(_size, all); return; } int a = (kept + 1) % 3, b = (kept + 2) % 3; float rest = Mass / _size[kept], now = _size[a] * _size[b], share = MathF.Sqrt(rest / now); _size[a] = MathF.Max(Least, _size[a] * share); _size[b] = rest / _size[a]; if (_size[b] < Least) { _size[b] = Least; _size[a] = rest / Least; }
    }

    private void Teach(World world)
    {
        bool good = _lesson switch { 0 => _size.Y > 7, 1 => _size.X > 8 || _size.Z > 8, _ => Length(_at - Yonder) < 2.2f }; if (!good) { _hold = 0; return; } if (++_hold < 30) return; _hold = 0; world.Say("shaped", O + _at, Vector3.UnitY, _lesson / 2f, "matter"); if (++_lesson >= 3) Next(world); else world.Aim(Lessons[_lesson], _lesson == 2 ? O + Yonder : null);
    }

    // ---- The city

    private bool Shields { get { var off = _at - Shelter; return MathF.Abs(off.X) < 3 && MathF.Abs(off.Z) < 3 && _size.X >= 5.6f && _size.Y >= 3.6f; } }
    private Vector3 Work => _jobs[Math.Min(_open, _jobs.Count - 1)].At;
    private Vector3 _target;
    /// <summary>Between the spring and those who work there.</summary>
    private Vector3 Shelter => new(_target.X, 0, _target == Tower ? -40 : _target.Z - 6.5f);
    private const int Warn = 500, Blow = 150;

    private bool Fits(Job job) { var off = _at - job.At; off.Y = 0; return Length(off) < 1.9f && (job.Task == Task.Lift ? _size.Y : _size.X) >= job.Needs; }

    private void Build(World world)
    {
        var hero = world.Hero.Eye - O; if (_open >= _jobs.Count) { if (++_hold > 200) Next(world); return; }
        // Two pieces of work wait at a time, and either may come first.
        bool any = false; for (int i = 0; i < _jobs.Count; i++)
        {
            var job = _jobs[i]; if (job.Ready || !Waits(i)) continue; if (Fits(job)) { any = true; int notch = (int)(job.Done * 3); job.Done += (_kin + 5) / 16f / 260f; if ((int)(job.Done * 3) > notch && job.Done < 1) world.Say("wedge", O + job.At, Vector3.UnitY, job.Done, "stone"); if (Since % 45 == 0) world.Say("work", O + job.At, default, job.Done, "kin"); if (job.Done < 1) continue; job.Ready = true; _open = _jobs.Count(j => j.Ready); world.Say("placed", O + job.At, Vector3.UnitY, _open / 5f, "stone"); world.Aim(_open == 4 ? "Raise the last stone, in the middle" : _open == 5 ? "The city stands" : "Raise the first city"); }
            else if (job.Done > 0)
            {
                // Every third of the way they wedge the stone, and it holds there by itself.
                job.Done = MathF.Max((int)(job.Done * 3 + .001f) / 3f, job.Done - 1 / 200f); if (job.Task == Task.Lift && job.Done * 3 % 1 > .05f && Since % 60 == 0) world.Say("slip", O + job.At, default, 1, "stone"); }
        }
        // The spring behind the city wakes again and again, and faster and faster. It boils whoever is not behind something.
        if (++_boil > (_open < 1 ? 1400 : _open < 4 ? 960 : 720) - Math.Min(200, _wave * 40) && _target == default) { var next = _jobs.Where((j, i) => !j.Ready && Waits(i)).OrderByDescending(j => j.Done).FirstOrDefault(); _target = next?.At ?? Tower; _boil = 0; _wave++; world.Say("spring", O + Spring, default, 1, "water"); world.Aim("The spring is waking. Make it a wall", O + Shelter); }
        if (_target == default) { Walk(any); return; }
        if (_boil > Warn && _boil < Warn + Blow)
        {
            bool safe = Shields; if (_boil % 30 == 1) world.Say("boil", O + Shelter, new(0, 0, 1), safe ? .5f : 1, "water"); if (!safe && _boil % 75 == 0 && _workers.Count > 0) { _kin--; _workers.RemoveAt(_workers.Count - 1); foreach (var job in _jobs) if (job.At == _target) job.Done = 0; world.Say("headless", O + _target, default, 1, "kin"); }
            var off = hero - _target; if (!safe && MathF.Abs(off.X) < 5 && off.Z > -10 && hero.Y < 9) Harm(world, .3f, O + hero - new Vector3(0, 0, 1), 12);
            if (_kin < 3) { Harm(world, 2, O + hero, 0); return; }
        }
        if (_boil >= Warn + Blow) { _target = default; _boil = 0; world.Aim(_open == 4 ? "Raise the last stone, in the middle" : "Raise the first city"); } Walk(any);
    }
    private bool Waits(int i) => i switch { 4 => _open == 4, 2 or 3 => _open >= 2, _ => true };
    private void Walk(bool any)
    {
        var go = _jobs.FirstOrDefault(j => !j.Ready && Fits(j)) ?? _jobs.Where((j, i) => !j.Ready && Waits(i)).OrderBy(j => Length(j.At - _at)).FirstOrDefault(); if (go == null) return;
        for (int i = 0; i < _workers.Count; i++) { var (s, c) = SinCos(i * 1.9 + Since * .002); var to = go.At + new Vector3(s * 4.4f, 0, c * 3 + 2); if (go.Task == Task.Bridge && go.Done > 0) to = go.At + new Vector3(-6.5f + 13 * ((i * .13f + go.Done * 1.6f) % 1), 0, 0); var way = to - _workers[i]; float left = Length(way); if (left > .1f) _workers[i] += Scale(way, MathF.Min(1, 4.4f * World.Dt / left)); }
    }

    // ---- The end: it was not told to

    private const int Quake = 330, Drop = 450; private Vector3 _under;
    private void Unasked(World world)
    {
        _before = _at; _was = _size; var hero = world.Hero.Eye - O; if (Since == Quake) { world.Say("quake", O + Tower, Vector3.UnitY, 1.5f, "stone"); _under = hero; } if (Since < Quake) { Knead(world); return; }
        var way = hero - _at; way.Y = 0; float left = Length(way); if (left > .1f && Since < Drop + 40) _at += Scale(way, MathF.Min(1, 17 * World.Dt / left)); _size = Exact.Lerp(_size, new(5.2f, hero.Y + 3, 4), .06f); if (Since == Drop) world.Say("crush", O + hero, -Vector3.UnitY, 1, "stone");
        if (Since == Drop + 50) world.Say("eye", O + hero, default, 1, "shoggoth"); if (Since == Drop + 60) world.Aim("Nobody told it to"); if (Since > Drop + 420) Next(world);
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Stage switch
    {
        0 => Since < 600 ? [("move", "Choose your place in the swarm"), ("fire", "Break the stones")] : [], 1 => _lesson < 2 ? [("fire", "Hold and pull")] : [("aim", "Sing")], 2 => _open == 0 ? [("fire", "Hold and pull"), ("aim", "Sing: it keeps its shape, or goes where you look")] : [], _ => [],
    };
    public override string Where(World world) => Stage == 0 ? $"{base.Where(world)} heat {_heat:0.00} {(_sheltered ? "in a wake" : "alone")} lost {_lost}" : $"{base.Where(world)} matter {_at:0.0} size {_size:0.0} open {_open} kin {_kin} boil {_boil} {string.Join(" ", _jobs.Select(j => $"{j.Done:0.0}"))}";

    // ---- The one who plays by itself

    protected override PlayerCommand Think(World world)
    {
        var hero = world.Hero.Eye - O; if (Stage == 0) return Ride(world, hero); if (Stage == 3) return Steer(world, O + (Since < Quake ? Tower + new Vector3(0, 7, 0) : _under + new Vector3(-2.1f, Since < Drop + 50 ? 3 : .5f, -2.9f)), default);
        if (Stage == 1) return _lesson == 0 ? Shape(world, hero, 1, 7.4f) : _lesson == 1 ? Shape(world, hero, 0, 8.6f) : Send(world, hero, Yonder);
        if (_open >= _jobs.Count) return Steer(world, O + Tower + new Vector3(0, 8, 0), default); if (_target != default) { if (Length(_at - Shelter) > 1.2f) return Send(world, hero, Shelter); if (_size.Y > 6.5f || _size.X > 9.4f) return _size.X > 9.4f ? Shape(world, hero, 1, 4.6f) : Shape(world, hero, 0, 6.5f); return _size.X < 6 ? Shape(world, hero, 0, 6.6f) : _size.Y < 3.9f ? Shape(world, hero, 1, 4.2f) : Sing(world, hero); }
        var job = _jobs.Where((j, i) => !j.Ready && Waits(i)).OrderBy(j => Length(j.At - _at)).First(); if (Length(_at - job.At) > 1.2f) return Send(world, hero, job.At); int axis = job.Task == Task.Lift ? 1 : 0; return _size[axis] < job.Needs + .25f ? Shape(world, hero, axis, job.Needs + .7f) : Sing(world, hero);
    }
    private PlayerCommand Ride(World world, Vector3 hero)
    {
        // Only a stone that will strike somebody is worth a shot.
        Rock? near = null; foreach (var rock in _rocks) if (rock.At.Z is < -6 and > -150 && (near == null || rock.At.Z > near.Value.At.Z)) { float left = -rock.At.Z / Rush; bool mine = Across(rock.At + Scale(rock.Drift, left), hero) < rock.Size + 1.6f; if (mine || Charge > 2 && _riders.Any(k => !k.Dead && !k.Dived && k.At.Z > rock.At.Z && Across(rock.At + Scale(rock.Drift, (k.At.Z - rock.At.Z) / Rush), k.At) < rock.Size + 1)) near = rock; }
        var look = near is { } r ? r.At + Scale(r.Drift, .1f) : new(hero.X, hero.Y - 3, -40); var command = MantisProject.Walk.Toward(world, O + look); bool on = near is { } n && Meets(hero, world.Hero.Forward, n.At + Scale(n.Drift, .04f), n.Size + .4f) >= 0;
        var place = hero; if (Since > Sea + 90) { float best = 99; foreach (var k in _riders) if (k.Dived && Across(k.At, hero) is var d && d < best) (best, place) = (d, k.At); } else if (Since > Fire - 200) { float best = 99; foreach (var k in _riders) if (!k.Dead && !k.Back && !k.Dived && k.At.Z is < -3 and > -17 && Across(k.At, hero) + k.Heat * 4 is var d && d < best) (best, place) = (d, k.At); }
        foreach (var rock in _rocks) if (rock.At.Z is < 0 and > -34) { var hit = rock.At + Scale(rock.Drift, -rock.At.Z / Rush); if (Across(hit, hero) < rock.Size + 1.2f && Charge < 1) place = hero + new Vector3(hero.X < hit.X ? -6 : 6, 0, 0); }
        double x = Math.Clamp((place.X - hero.X) * .5, -1, 1), y = Math.Clamp((place.Y - hero.Y) * .5, -1, 1); return command with { MoveX = Math.Round(x, 3), MoveY = Math.Round(y, 3), Pressed = on && Ready ? PlayerButtons.Fire : 0 };
    }
    // Stand ten metres south of it, take hold of the side or the top, and pull as far as the neck turns.
    private PlayerCommand Shape(World world, Vector3 hero, int axis, float size)
    {
        var stand = new Vector3(_at.X, 4, MathF.Min(5, _at.Z + _size.Z / 2 + 9)); var go = stand - hero; if (!_held && Length(go) > 2.4f) return Fly(world, _at + new Vector3(0, 2, 0), go);
        bool more = _size[axis] < size; if (!_held) { var grip = axis == 1 ? _at + new Vector3(0, more ? MathF.Min(_size.Y * .55f, 3) : _size.Y * .9f, _size.Z / 2) : _at + new Vector3(_size.X * (more ? .2f : .42f), _size.Y * .5f, _size.Z / 2); var look = MantisProject.Walk.Toward(world, O + grip); return Math.Abs(look.LookX) + Math.Abs(look.LookY) < .012 ? look with { Pressed = PlayerButtons.Fire, Held = PlayerButtons.Fire } : look; }
        double turn = more ? .02 : -.02; if (Math.Abs(axis == 1 ? world.Hero.Pitch : Math.IEEERemainder(world.Hero.Yaw, Math.Tau)) > .8) return default; return axis == 1 ? new(LookY: turn, Held: PlayerButtons.Fire) : new(LookX: turn, Held: PlayerButtons.Fire);
    }
    private PlayerCommand Send(World world, Vector3 hero, Vector3 to)
    {
        var stand = new Vector3((to.X + _at.X) / 2, 9, MathF.Min(5, MathF.Max(to.Z, _at.Z) + 9)); var go = stand - hero; if (_sends == true) return Fly(world, to, Length(go) > 2 ? go : default) with { Held = PlayerButtons.Aim };
        var free = _at + new Vector3(_size.X / 2 + 4, 0, 0); var look = Fly(world, free, Length(go) > 2 ? go : default); return look with { Held = _sends == null && Hits(hero, world.Hero.Forward) < 0 && world.Hero.Forward.Y < -.05f ? PlayerButtons.Aim : 0 };
    }
    private PlayerCommand Sing(World world, Vector3 hero) { if (_sends == true) return default; var stand = new Vector3(_at.X, 5, MathF.Min(5, _at.Z + 11)); var go = stand - hero; return Fly(world, _at + new Vector3(0, 2, 0), Length(go) > 2 ? go : default) with { Held = Hits(hero, world.Hero.Forward) >= 0 || _sends == false ? PlayerButtons.Aim : 0 }; }
    // Swimming goes where the eyes look, so what is above or below costs a stroke with the eyes elsewhere.
    private PlayerCommand Fly(World world, Vector3 look, Vector3 way)
    {
        float far = Length(way); if (far < .4f) return MantisProject.Walk.Toward(world, O + look); var ahead = world.Hero.Forward; var (s, c) = SinCos(world.Hero.Yaw); var right = new Vector3(c, 0, s); way = Scale(way, 1 / far); if (MathF.Abs(way.Y) > .45f) return MantisProject.Walk.Toward(world, world.Hero.Eye + Scale(way, 10)) with { MoveY = Dot(way, ahead) > .9f ? 1 : .2 };
        return MantisProject.Walk.Toward(world, O + look) with { MoveY = Math.Round(Dot(way, ahead with { Y = 0 }), 3), MoveX = Math.Round(Dot(way, right), 3) };
    }

    // ---- The picture, plain

    private static readonly EnvironmentMap Space = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.05f, .055f, .07f), 128)]), Deep = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.10f, .20f, .24f), new(.02f, .05f, .07f), i / 16 / 7f))]);
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var kin = new List<Instance>(); var red = new List<Instance>(); var stone = new List<Instance>(); var flesh = new List<Instance>(); var glow = new List<Instance>(); var beams = new List<Instance>(); float time = Clock - 1 + sight.Blend, since = Since - 1 + sight.Blend; float blend = sight.Blend; scene.Environment = new EnvironmentLighting(Stage == 0 ? Space : Deep) { Intensity = 1 };
        if (Stage == 0)
        {
            float share = since / Splash, fire = Math.Clamp((since - Fire) / 200, 0, 1) * Math.Clamp((Sea + 60 - since) / 120, 0, 1); foreach (var r in _riders) if (!r.Dead && !r.Dived) { var at = O + Vector3.Lerp(r.Before, r.At, blend); Kin(kin, red, at - new Vector3(0, 1.1f, 0), 0, time + r.Seed * 40); foreach (int k in (int[])[-1, 1]) kin.Add(new(Rod(at, at + new Vector3(k * 1.9f, .5f + .3f * MathF.Sin(time * .1f + r.Seed), .9f), .3f), new(.42f, .4f, .33f, 1))); if (fire > 0) for (int k = 0; k < 5; k++) glow.Add(new(Set(at + new Vector3(0, .2f, 1.4f + k * 1.8f), new(.34f - k * .06f)), new(1, .35f + r.Heat * .3f, .1f, 1))); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 1, 2), new Vector3(1, .5f, .2f) * (8 + 60 * fire), 9)); }
            foreach (var rock in _rocks) { var at = O + rock.At + rock.Drift * ((blend - 1) / 60); stone.Add(new(Set(at, new(rock.Size * 1.5f), time * .07f), new(.35f, .3f, .27f, 1))); glow.Add(new(Set(at + new Vector3(0, 0, -rock.Size * .8f), new(rock.Size * .9f)), new(1, .5f, .15f, 1))); }
            float size = 60 + 900 * share * share; flesh.Add(new(Set(O + new Vector3(0, -size * .52f, -size * .55f - 260), new(size)), new(.06f, .16f, .24f, 1))); for (int i = 0; i < 240; i++) { float a = i * 2.399f, d = 14 + i % 17 * 5, z = -(((i * 37.7f - time * 1.5f) % 220 + 220) % 220); beams.Add(new(Set(O + new Vector3(MathF.Cos(a) * d, MathF.Sin(a) * d, z), new(.03f, .03f, .5f + fire * 5)), new(1, 1 - fire * .5f, 1 - fire * .8f, 1))); }
            foreach (var r in _riders) if (r.Dived) for (int k = 0; k < 10; k++) { var (s, c) = SinCos(k * Math.Tau / 10); beams.Add(new(Set(O + new Vector3(r.At.X + s * 2.4f, r.At.Y + c * 2.4f, -MathF.Max(1, (Splash - since) * .9f)), new(.35f)), Vector4.One)); }
            if (fire > 0) sight.Lights.Add(LocalLight.Point(sight.Eye + new Vector3(0, .5f, -2.4f), new Vector3(1, .42f, .12f) * (6 + 120 * _heat) * fire, 12));
        }
        else
        {
            stone.Add(new(Set(O + new Vector3(0, -.5f, -24), new(70, 1, 80)), new(.20f, .22f, .20f, 1))); var at = O + Vector3.Lerp(_before, _at, blend); var size = Vector3.Lerp(_was, _size, blend);
            if (Stage == 3 && since > Quake + 30) for (int i = 0; i < 130; i++) { float a = i * 2.399963f, up = (i + .5f) / 130, low = Math.Clamp((since - Quake - 30) / 70, 0, 1), r = MathF.Sqrt(1 - up * up) * 4.6f, beat = .5f + .5f * MathF.Sin(time * .04f + i * 1.7f); if (up < .75f && MathF.Cos(a - .6f) > .55f) continue; flesh.Add(new(Set(O + _under with { Y = 0 } + new Vector3(MathF.Cos(a) * r, up * (_under.Y + 3.6f) * low, MathF.Sin(a) * r), new(1.7f + .35f * beat)), new(.07f, .10f, .085f, 1))); }
            else for (int i = 0; i < 90; i++) { float a = i * 2.399963f, up = (i + .5f) / 90, r = MathF.Sqrt((i * .618034f) % 1); var p = new Vector3(MathF.Cos(a) * r * .46f, up * .94f, MathF.Sin(a) * r * .46f); float beat = .5f + .5f * MathF.Sin(time * .04f + i * 1.7f); flesh.Add(new(Set(at + p * size, new Vector3(MathF.Min(size.X, 5), MathF.Min(size.Y, 5), MathF.Min(size.Z, 5)) * (.26f + .08f * beat)), new(.07f, .10f, .085f, 1))); }
            sight.Lights.Add(LocalLight.Point(at + new Vector3(0, size.Y + 1, 0), new Vector3(.3f, .8f, .5f) * 26, 16)); sight.Lights.Add(LocalLight.Point(O + new Vector3(0, 13, -8), new Vector3(.45f, .8f, 1) * 160, 45)); sight.Lights.Add(LocalLight.Point(O + new Vector3(0, 14, -40), new Vector3(.45f, .8f, 1) * 160, 45));
            void Dots(Vector3 middle, Vector3 box, Vector4 color) { for (int i = 0; i < 36; i++) { var (s, c) = SinCos(i * Math.Tau / 36); float n = MathF.Pow(MathF.Pow(MathF.Abs(s), 8) + MathF.Pow(MathF.Abs(c), 8), -1 / 8f); glow.Add(new(Set(O + middle + new Vector3(s * n * box.X / 2, box.Y / 2 + c * n * box.Y / 2, box.Z / 2), new(.16f)), color)); } }
            if (Stage == 1) { if (_lesson == 0) Dots(_at, new(2.9f, 7, 2.9f), new(.5f, 1, .5f, 1)); if (_lesson == 1) Dots(_at, new(8, 2.7f, 2.7f), new(.5f, 1, .5f, 1)); if (_lesson == 2) Dots(Yonder, new(3.9f), new(.5f, 1, .5f, 1)); for (int i = 0; i < Landed; i++) { var (s, c) = SinCos(i * .5 + 1.8); Kin(kin, red, O + new Vector3(s * 13, 0, -9 - c * 13), i * .5f + 1.8f, time + i * 30); } }
            for (int i = 0; i < _jobs.Count; i++)
            {
                var job = _jobs[i]; bool fits = Fits(job) && !job.Ready; if (!job.Ready && Stage == 2 && Waits(i)) Dots(job.At, job.Task == Task.Lift ? new(2.8f, job.Needs, 2.8f) : new(job.Needs, 2.5f, 2.5f), fits ? new(1, 1, .5f, 1) : new(.3f, .7f, .5f, 1)); var tone = new Vector4(.45f, .43f, .36f, 1);
                if (job.Task == Task.Lift) { foreach (int k in (int[])[-1, 1]) stone.Add(new(Set(O + job.At + new Vector3(k * 2.9f, (job.Needs + .4f) / 2, 0), new(1.4f, job.Needs + .4f, 2.2f)), tone)); stone.Add(new(Set(O + job.At + new Vector3(0, job.Ready ? job.Needs + 1 : Length(_at - job.At) < 1.9f ? MathF.Min(size.Y, job.Needs + 1) + .55f : .55f, 0), new(job == _jobs[4] ? 9 : 7.6f, 1.1f, 2.4f)), tone * 1.15f)); }
                else foreach (int k in (int[])[-1, 1]) { stone.Add(new(Set(O + job.At + new Vector3(k * (job.Needs / 2 + 1.2f), 1.6f, 0), new(2.6f, 3.2f, 4.4f)), tone)); if (job.Ready) for (int h = 0; h < 3; h++) stone.Add(new(Set(O + job.At + new Vector3(k * (job.Needs / 2 + 1.2f), 4.2f + h * 2, 0), new(2.2f - h * .5f, 2, 3.4f - h * .8f)), tone)); }
            }
            foreach (var (w, i) in _workers.Select((w, i) => (w, i))) if (Stage >= 2) Kin(kin, red, O + w, i, time + i * 33);
            if (Stage == 2) { stone.Add(new(Set(O + Spring, new(5, 2, 5)), new(.3f, .16f, .12f, 1))); if (_target != default) { if (_boil <= Warn) { Dots(Shelter, new(6, 4, 2.5f), new(1, .4f, .2f, 1)); } else for (int i = 0; i < 90; i++) { float t = (i * .618f + time * .02f) % 1; var from = Spring + new Vector3(0, 1.5f, 0); var to = Shields ? Shelter + new Vector3(0, 2, -1.5f) : _target + new Vector3(0, 1.5f, 9); glow.Add(new(Set(O + Vector3.Lerp(from, to, t) + new Vector3(MathF.Sin(i * 3.1f) * 2.6f * t, MathF.Sin(i * 5.3f + time * .1f) * 1.7f * t, 0), new(.25f + t * .9f)), new(1, .55f, .35f, 1))); } sight.Lights.Add(LocalLight.Point(O + Spring + new Vector3(0, 3, 3), new Vector3(1, .4f, .2f) * (_boil > Warn ? 300 : 20 + _boil * .3f), 26)); } }
            if (Stage == 3 && since > Quake) { float t = Math.Clamp((since - Drop + 45) / 45, 0, 1); var top = O + _under with { Y = 0 } + new Vector3(0, _under.Y + 5.2f, 0); stone.Add(new(Set(Vector3.Lerp(top + new Vector3(0, 16, 0), top, t * t), new(4.4f, 1.5f, 3), .3f), new(.45f, .43f, .36f, 1))); if (since > Drop + 50) { glow.Add(new(Set(O + _under + new Vector3(0, .5f, 0) + Vector3.Normalize(new(-1, 0, -1.4f)) * 3.6f, new(1.5f * Math.Clamp((since - Drop - 50) / 20, 0, 1))), new(.55f, 1, .35f, 1))); } }
        }
        foreach (var (from, to, at) in Rays) { float age = (time - at) / 24; if (age is < 0 or > 1) continue; beams.Add(new(Rod(from, to, .07f * (1 - age)), Vector4.One)); }
        void Add(Mesh mesh, List<Instance> parts, string id) { if (parts.Count > 0) scene.Batches.Add(new(mesh, [.. parts]) { Id = id }); }
        Add(Block, kin, "coming-kin"); Add(Ball, red, "coming-red"); Add(Block, stone, "coming-stone"); Add(Ball, flesh, "coming-flesh"); Add(Glow, glow, "coming-glow"); Add(Beam, beams, "coming-beams");
    }
}
