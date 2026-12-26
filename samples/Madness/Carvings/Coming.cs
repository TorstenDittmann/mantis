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

    private Vector3 _at, _before, _size, _was, _to; private bool _held; private bool? _sends; private Vector3 _grip, _side; private float _reach, _order, _ordered;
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
                world.Aim("Fly with the swarm"); world.Play("awe", .8f); break;
            case 1: Hang(world, new(0, 3.2f, 1), 0, -.1); _at = _before = new(0, 0, -9); _lesson = 0; _jobs.Clear(); world.Aim(Lessons[0]); world.Play("elder", .4f); break;
            case 2:
                Hang(world, new(0, 4, -8), 0, -.1); _at = _before = new(4, 0, -17); _kin = Math.Max(6, Landed); _jobs.Clear(); _open = 0;
                Plan(); _workers.Clear(); for (int i = 0; i < _kin; i++) _workers.Add(new(-13 + i % 4 * 2, 0, -20)); world.Aim("Raise the first city"); world.Play("elder", .8f); break;
            case 3: if (_jobs.Count == 0) Plan(); foreach (var job in _jobs) job.Ready = true; _at = _before = new(9, 0, -24); Hang(world, new(0, 3, -12), 0, .35); world.Aim("Look at what you have made"); world.Play("awe", .5f); break;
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
        // The song lays its blisters in rows and gives it edges. A hand that pulls does half of that. Left alone it is a heap again.
        _ordered = _order; _order += Math.Clamp((Calls ? 1 : _held ? .55f : 0) - _order, -.012f, .035f);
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
        _before = _at; _was = _size; _ordered = _order; var hero = world.Hero.Eye - O; if (Since >= Quake) _order = MathF.Max(0, _order - .05f); if (Since == Quake) { world.Say("quake", O + Tower, Vector3.UnitY, 1.5f, "stone"); _under = hero; } if (Since < Quake) { Knead(world); return; }
        var way = hero - _at; way.Y = 0; float left = Length(way); if (left > .1f && Since < Drop + 40) _at += Scale(way, MathF.Min(1, 17 * World.Dt / left)); _size = Exact.Lerp(_size, new(5.2f, hero.Y + 3, 4), .06f); if (Since == Drop) world.Say("crush", O + hero, -Vector3.UnitY, 1, "stone");
        if (Since == Drop - 60) world.Play("", 0); if (Since == Drop + 50) world.Play("dread", 1); if (Since == Drop + 50) world.Say("eye", O + hero, default, 1, "shoggoth"); if (Since == Drop + 60) world.Aim("Nobody told it to"); if (Since > Drop + 420) Next(world);
    }

    public override IEnumerable<(string, string)> Prompts(World world) => Stage switch
    {
        0 => Since < 600 ? [("move", "Choose your place in the swarm"), ("fire", "Break the stones")] : [], 1 => _lesson < 2 ? [("fire", "Hold and pull")] : [("aim", "Sing")], 2 => _open == 0 ? [("fire", "Hold and pull"), ("aim", "Sing: it keeps its shape, or goes where you look")] : [], _ => [],
    };
    public override string Where(World world) => Stage == 0 ? $"{base.Where(world)} heat {_heat:0.00} {(_sheltered ? "in a wake" : "alone")} lost {_lost}" : $"{base.Where(world)} matter {_at:0.0} size {_size:0.0} open {_open} kin {_kin} boil {_boil} {string.Join(" ", _jobs.Select(j => $"{j.Done:0.0}"))}";

    // ---- The one who plays by itself

    public override IEnumerable<Vector3> Marks(World world)
    {
        var hero = world.Hero.Eye - O; if (Stage == 0) { bool dives = Since > Sea + 90, burns = Since > Fire - 150; var lead = _riders.Where(r => !r.Dead && (dives ? r.Dived : !r.Dived && !r.Back && r.At.Z < -3)).OrderBy(r => Across(r.At, hero) + (burns ? r.Heat * 4 : 0)).FirstOrDefault(); return lead == null ? [] : [O + lead.At + new Vector3(0, 1.2f, 0)]; }
        if (Stage == 1) return [O + _at + new Vector3(0, _size.Y + .8f, 0)]; if (Stage == 3) return Since < Quake ? [O + Tower + new Vector3(0, 7, 0)] : []; return _open >= _jobs.Count ? [O + Tower + new Vector3(0, 9, 0)] : _jobs.Where((j, i) => !j.Ready && Waits(i)).Select(j => O + j.At + new Vector3(0, 2.5f, 0));
    }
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

    // ---- The picture. The oldest carving, and the most careful: slate for the sky, gold for the stars, and one green sea.

    private static readonly EnvironmentMap Space = EnvironmentMap.Bake(16, 8, [.. Enumerable.Repeat(new Vector3(.036f, .046f, .070f), 128)]), Deep = EnvironmentMap.Bake(16, 8, [.. Enumerable.Range(0, 128).Select(i => Vector3.Lerp(new(.050f, .095f, .105f), new(.012f, .024f, .028f), i / 16 / 7f))]);
    private readonly Dictionary<object, Living.Figure> _figures = []; private readonly Living.Flesh _flesh = new();
    private Living.Figure Figure(object of) { if (!_figures.TryGetValue(of, out var figure)) _figures[of] = figure = new(_figures.Count + 11); return figure; }
    private static readonly (Vertex[], uint[]) Boulder = new Living.Shape().Rod([.. Enumerable.Range(0, 7).Select(i => new Vector3(.10f * MathF.Sin(i * 2.1f), .10f * MathF.Cos(i * 1.7f), i / 3f - 1))], [.02f, .62f, .92f, 1.0f, .84f, .58f, .02f], 7, Living.Bare).Done();
    // A dome around the pole. Its UV is the place on it, seen from above.
    private static readonly (Vertex[], uint[]) Pole = Dome(); private static (Vertex[], uint[]) Dome()
    {
        var points = new List<Vertex>(); var order = new List<uint>(); for (uint i = 0; i <= 60; i++) for (uint j = 0; j <= 120; j++) { var (s, c) = MathF.SinCos(j * MathF.Tau / 120); var (r, up) = MathF.SinCos(i / 60f * 1.75f); var n = new Vector3(c * r, s * r, up); points.Add(new(n, n, Vector4.One, new(n.X * 1.6f, n.Y * 1.6f))); if (i == 60 || j == 120) continue; uint a = i * 121 + j, b = a + 121; order.AddRange([a, b, a + 1, a + 1, b, b + 1]); } return ([.. points], [.. order]);
    }
    private static readonly (Vertex[], uint[]) Floor = Living.Blocks([(new(-90, -1, -90), new(90, 0, 40))]), Stone = Living.Blocks([(new(-.5f), new(.5f))]);
    private static readonly (Vertex[], uint[]) Star = new Living.Shape().Plate(Living.Shape.Star(default, 1, .43f), default, 0, .09f, .35f, Living.Ochre).Done();
    private static readonly (Vertex[], uint[]) Capstone = new Living.Shape().Plate(Living.Shape.Box(new(-.5f, -.5f), new(.5f, .5f)), default, -.5f, .5f, .04f, Living.Bare).Turned(Matrix4x4.CreateRotationY(MathF.PI), s => s.Plate(Living.Shape.Box(new(-.5f, -.5f), new(.5f, .5f)), default, -.5f, .5f, .04f, Living.Bare)).Turned(Matrix4x4.CreateRotationX(-MathF.PI / 2), s => s.Plate(Living.Shape.Box(new(-.5f, -.5f), new(.5f, .5f)), default, -.5f, .5f, 0, Living.Bare)).Turned(Matrix4x4.CreateRotationX(MathF.PI / 2), s => s.Plate(Living.Shape.Box(new(-.5f, -.5f), new(.5f, .5f)), default, -.5f, .5f, 0, Living.Bare)).Done();
    private static readonly (Vertex[], uint[]) Chimney = new Living.Shape().Rod([.. Enumerable.Range(0, 13).Select(i => new Vector3(.12f * MathF.Sin(i * 1.3f), i * .24f, .12f * MathF.Cos(i * 1.7f)))], [.. Enumerable.Range(0, 13).Select(i => (2.7f - i * .13f) * (i % 2 == 0 ? 1 : .90f))], 9, Living.Bare).Done();
    // The picture has a frame, as every picture on their walls: cliffs behind and beside it, with the same story cut into them.
    private static (Vertex[], uint[])? _cliffs;
    private static (Vertex[], uint[]) Cliffs() { var all = new List<(Vector3, Vector3)>(); for (int i = 0; i < 26; i++) { float a = -1.75f + i * .14f, far = 62 + i * 7 % 5 * 3, x = MathF.Sin(a) * far, z = -22 - MathF.Cos(a) * far, high = 15 + i * 11 % 9 * 2.6f; for (int k = 0; k < 3; k++) all.Add((new(x - 7 + k * 1.6f, high * k / 3, z - 7 + k * 1.6f), new(x + 7 - k * 1.6f, high * (k + 1) / 3, z + 7 - k * 1.6f))); } return Living.Blocks(all); }

    public override void Draw(Scene scene, World world, in Sight sight)
    {
        var stone = new List<Instance>(); var caps = new List<Instance>(); var gold = new List<Instance>(); var fire = new List<Instance>(); var stars = new List<Instance>(); float blend = sight.Blend, time = Clock - 1 + blend, since = Since - 1 + blend; var hero = sight.Eye - O; scene.Environment = new EnvironmentLighting(Stage == 0 ? Space : Deep) { Intensity = 1 }; scene.ClearColor = Stage == 0 ? new(.008f, .010f, .016f, 1) : new(.012f, .030f, .034f, 1);
        // A flame from a place along a way, so long and so wide.
        void Burn(Vector3 at, Vector3 way, float size, float hot, int number) { float far = way.Length(); var y = way / far; var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(y.X) > .9f ? Vector3.UnitY : Vector3.UnitX, y)) * size; var z = Vector3.Cross(x, y); y *= far; fire.Add(new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), new(hot, 0, number * .37f, 1))); }
        void Stroke(Vector3 at, Vector3 way, float wide) { float far = way.Length(); var y = way / far; var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(y.X) > .9f ? Vector3.UnitY : Vector3.UnitX, y)); var z = Vector3.Cross(x, y); x *= wide; z *= wide; y *= far / .34f; gold.Add(new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1), Vector4.One)); }
        if (Stage == 0)
        {
            float share = since / Splash, burns = Math.Clamp((since - Fire) / 200, 0, 1) * Math.Clamp((Sea + 60 - since) / 120, 0, 1);
            foreach (var r in _riders)
            {
                if (r.Dead || r.Dived) continue; var at = O + Vector3.Lerp(r.Before, r.At, blend); var figure = Figure(r); figure.Move(Clock, O + r.At - new Vector3(0, 1.1f, 0), 0, "fly", at - new Vector3(0, 0, 9), at - new Vector3(0, 0, 9)); figure.Draw(scene, sight.Eye, blend, 1, "coming-kin", 0, 6);
                if (burns > 0) { Burn(at + new Vector3(0, .1f, -1.1f), new(0, .15f, 2.2f + 3 * r.Heat), 1.7f + r.Heat, burns * (.35f + .65f * r.Heat), r.Seed); sight.Lights.Add(LocalLight.Point(at + new Vector3(0, .4f, -1.6f), new Vector3(1, .5f, .2f) * (30 + 60 * r.Heat) * burns, 9)); }
            }
            foreach (var rock in _rocks) { var at = O + rock.At + rock.Drift * ((blend - 1) / 60); stone.Add(new(Matrix4x4.CreateScale(rock.Size) * Matrix4x4.CreateFromYawPitchRoll(time * .05f + rock.Size * 9, time * .031f, 0) * Matrix4x4.CreateTranslation(at), Vector4.One)); Burn(at + new Vector3(0, 0, rock.Size * 1.1f), -rock.Drift / Rush * (5 + rock.Size * 3), rock.Size * 3.4f, 1, (int)(rock.Size * 90)); if (rock.At.Z > -90) sight.Lights.Add(LocalLight.Point(at + new Vector3(0, 0, rock.Size + 1), new Vector3(1, .5f, .18f) * 60, 12)); }
            if (stone.Count > 0) scene.Batches.Add(Living.Thing(Boulder, [.. stone], 0, "coming-rocks"));
            // The earth grows under the swarm, until it is only sea.
            float size = 110 + 1500 * share * share * share, left = (Splash - since) * .9f, near = 2 + (left < 200 ? MathF.Max(0, left) : 200 + (left - 200) * .2f); scene.Batches.Add(Living.Globe(Pole, [new(Matrix4x4.CreateRotationZ(time * .0002f) * Matrix4x4.CreateRotationX(-.12f * (1 - share)) * Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(O + new Vector3(30 * (1 - share), -40 * (1 - share), -size - near)), Vector4.One)], "coming-earth"));
            // Stars are strokes of the chisel with gold in them. When one falls fast enough they become long.
            for (int i = 0; i < 260; i++) { float a = i * 2.399f, d = 16 + i % 17 * 6, z = -(((i * 37.7f - time * (1.2f + 2.4f * burns)) % 260 + 260) % 260); Stroke(O + new Vector3(MathF.Cos(a) * d, MathF.Sin(a) * d, z), new(0, 0, .5f + 5 * burns), 1.6f + i % 3 * 1.4f); }
            foreach (var r in _riders) if (r.Dived) for (int k = 0; k < 16; k++) { var (s, c) = SinCos(k * Math.Tau / 16); var way = new Vector3(s, c, 0); float open = 1 + .15f * MathF.Sin(time * .12f + k); Stroke(O + new Vector3(r.At.X, r.At.Y, -near + .4f) + way * 2.6f * open, way * (k % 2 == 0 ? 4.4f : 2.4f), 12); }
            // The sun stands behind them to the left, as in every picture that they made of this.
            sight.Lights.Add(LocalLight.Spot(O + new Vector3(-60, 46, 40), new Vector3(1, .80f, .55f) * 3.2f, 900, Vector3.Normalize(new(60, -46, -95)), .9f, 1.2f) with { Falloff = 0, Scatter = 0 }); if (burns > 0) sight.Lights.Add(LocalLight.Point(sight.Eye + new Vector3(0, 1.4f, -4.4f), new Vector3(1, .42f, .12f) * (6 + 70 * _heat) * burns, 12));
        }
        else
        {
            var whole = Matrix4x4.CreateTranslation(O); scene.Batches.Add(Living.Vault(sight.Eye, 1, true)); scene.Batches.Add(Living.Bed(Floor, [new(whole, Vector4.One)], "coming-bed")); scene.Batches.Add(Living.Bed(_cliffs ??= Cliffs(), [new(whole, Vector4.One)], "coming-cliffs") with { Passes = RenderPass.Both }); var at = O + Vector3.Lerp(_before, _at, blend); var size = Vector3.Lerp(_was, _size, blend);
            // Light falls through the water from one side.
            sight.Lights.Add(LocalLight.Spot(O + new Vector3(-34, 44, 14), new Vector3(.66f, 1, .84f) * 2.4f, 170, Vector3.Normalize(new(34, -44, -36)), .55f, .85f, shadows: true) with { Falloff = 0, Scatter = .25f, Near = 14 }); sight.Lights.Add(LocalLight.Point(O + new Vector3(22, 6, 2), new Vector3(1, .62f, .30f) * 60, 40)); sight.Lights.Add(LocalLight.Point(O + new Vector3(0, 12, -62), new Vector3(.30f, .75f, .62f) * 160, 50));
            if (Stage == 3 && since > Quake + 30)
            {
                // It stands over the one who made it, on all its arms.
                float low = Math.Clamp((since - Quake - 30) / 70, 0, 1); low *= low * (3 - 2 * low); var middle = O + _under with { Y = 0 }; float high = _under.Y + 4.2f; for (int i = 0; i < 15; i++) { float a = i * MathF.Tau / 15 + .2f; if (MathF.Cos(a - .6f) > .72f) continue; var out_ = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var foot = middle + out_ * (4.9f + .4f * (i % 2)); _flesh.Reach(foot, foot + out_ * .5f + new Vector3(0, high * .6f * low, 0), middle + out_ * 3.2f + new Vector3(0, high * 1.15f * low, 0), middle - out_ * .8f + new Vector3(0, high * low, 0), 1.25f, .75f, time / 60, i); } _flesh.Mound(middle + new Vector3(0, high * low - 1.1f, 0), new(7.5f, 2.6f, 7.5f), time / 60, 3);
                // The matter is thin enough for the light of the sea. It closes, one sees where one is, and then something else opens.
                float seeps = Math.Clamp((since - Quake - 50) / 60, 0, 1) * .5f + .5f * Math.Clamp((since - Drop - 50) / 20, 0, 1); var toEye = Vector3.Normalize(new(-1, 0, -1.4f)); sight.Lights.Add(LocalLight.Point(O + _under + new Vector3(0, 1.3f, 0) + toEye * 1.1f + Vector3.Cross(toEye, Vector3.UnitY) * 1.2f, new Vector3(.62f, .78f, .52f) * 9 * seeps, 9) with { Specular = .8f });
                if (since > Drop + 50) { float open = Math.Clamp((since - Drop - 50) / 20, 0, 1); var way = Vector3.Normalize(new(-1, 0, -1.4f)); _flesh.Eye(O + _under + new Vector3(0, .5f, 0) + way * 3.7f, -way, .85f * (.5f + .5f * open), open, 1.2f, 4); }
            }
            else { float order = _ordered + (_order - _ordered) * blend; _flesh.Stage = 1.5f * (1 - order); _flesh.Mound(at, size, time / 60, 2, order * order * (3 - 2 * order)); }
            _flesh.Young(scene, "coming-matter");
            var eye = sight.Eye; void Kin(object of, Vector3 feet, float yaw, string? act, Vector3 look) { var figure = Figure(of); figure.Move(Clock, O + feet, yaw, act, O + look, O + look); figure.Draw(scene, eye, blend, 1, "coming-kin", 0, 11); }
            if (Stage == 1) { if (_lesson == 2) stars.Add(new(Matrix4x4.CreateScale(2.6f, 2.6f, 1) * Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(O + Yonder), Vector4.One)); for (int i = 0; i < Landed; i++) { var (s, c) = SinCos(i * .5 + 1.8); var feet = new Vector3(s * 13, 0, -9 - c * 13); Kin((1, i), feet, i * .5f + 1.8f + MathF.PI, i % 3 == 0 ? "pipe" : "listen", _at + new Vector3(0, 2, 0)); } }
            for (int i = 0; i < _jobs.Count; i++)
            {
                // The gold line on a pillar says how high, and the star says where.
                var job = _jobs[i]; if (!job.Ready && Stage == 2 && Waits(i)) stars.Add(new(Matrix4x4.CreateScale(1.7f, 1.7f, 1) * Matrix4x4.CreateRotationX(-MathF.PI / 2) * Matrix4x4.CreateTranslation(O + job.At + new Vector3(0, 0, 3.4f)), Vector4.One));
                if (job.Task == Task.Lift) { foreach (int k in (int[])[-1, 1]) { var foot = O + job.At + new Vector3(k * 2.9f, 0, 0); stone.Add(new(Set(foot + new Vector3(0, (job.Needs + .4f) / 2, 0), new(1.4f, job.Needs + .4f, 2.2f)), Vector4.One)); stone.Add(new(Set(foot + new Vector3(0, .35f, 0), new(1.9f, .7f, 2.7f)), Vector4.One)); for (int h = 1; h <= 3; h++) stars.Add(new(Matrix4x4.CreateScale(.42f) * Matrix4x4.CreateTranslation(foot + new Vector3(0, job.Needs * h / 3 - .35f, 1.1f)), Vector4.One)); } caps.Add(new(Set(O + job.At + new Vector3(0, job.Ready ? job.Needs + 1 : Length(_at - job.At) < 1.9f ? MathF.Min(size.Y, job.Needs + 1) + .55f : .55f, 0), new(job == _jobs[4] ? 9 : 7.6f, 1.1f, 2.4f)), Vector4.One)); }
                else foreach (int k in (int[])[-1, 1]) { var foot = O + job.At + new Vector3(k * (job.Needs / 2 + 1.2f), 0, 0); stone.Add(new(Set(foot + new Vector3(0, 1.6f, 0), new(2.6f, 3.2f, 4.4f)), Vector4.One)); stone.Add(new(Set(foot + new Vector3(0, .3f, 0), new(3.1f, .6f, 5f)), Vector4.One)); if (job.Ready) for (int h = 0; h < 3; h++) stone.Add(new(Set(foot + new Vector3(0, 4.2f + h * 2, 0), new(2.2f - h * .5f, 2, 3.4f - h * .8f)), Vector4.One)); }
            }
            if (Stage >= 2) for (int i = 0; i < _workers.Count; i++) { var near = _jobs.OrderBy(j => Length(j.At - _workers[i])).First().At; var way = near - _workers[i]; Kin((2, i), _workers[i], MathF.Atan2(way.X, -way.Z), Stage == 3 ? "listen" : "examine", near + new Vector3(0, 1.4f, 0)); }
            if (Stage == 2)
            {
                scene.Batches.Add(Living.Thing(Chimney, [new(Matrix4x4.CreateTranslation(O + Spring), Vector4.One)], 0, "coming-spring")); float wakes = _target == default ? 0 : Math.Clamp(_boil / (float)Warn, 0, 1);
                // While it wakes, small flames creep over the ground, and so one sees where it will go. Then it comes.
                if (_target != default) { bool blows = _boil > Warn; var from = Spring + new Vector3(0, blows ? 1.8f : .1f, 2.4f); var to = Shields || !blows ? Shelter + new Vector3(0, blows ? 2 : .1f, -1.5f) : _target + new Vector3(0, 1.5f, 9); int count = blows ? 54 : 26; for (int i = 0; i < count; i++) { float t = blows ? (i * .618f + time * .02f) % 1 : (i + .5f) / count; if (!blows && t > wakes * 1.1f) continue; var spot = Vector3.Lerp(from, to, t) + new Vector3(MathF.Sin(i * 3.1f) * (blows ? 2.6f : .5f) * t, blows ? MathF.Sin(i * 5.3f + time * .1f) * 1.7f * t : 0, 0); Burn(O + spot, blows ? Vector3.Normalize(to - from) * (1.6f + t * 1.6f) : new(0, .30f + .4f * wakes, 0), blows ? 1.3f + t * 1.8f : .8f, blows ? .9f : .35f + .4f * wakes, i); } }
                Burn(O + Spring + new Vector3(0, 2.7f, 0), new(0, 1 + 2 * wakes, 0), 1.6f + 1.4f * wakes, .4f + .6f * wakes, 77); sight.Lights.Add(LocalLight.Point(O + Spring + new Vector3(0, 4, 3), new Vector3(1, .45f, .18f) * (_target != default && _boil > Warn ? 420 : 50 + 200 * wakes), 30));
            }
            if (Stage == 3 && since > Quake) { float t = Math.Clamp((since - Drop + 45) / 45, 0, 1); var top = O + _under with { Y = 0 } + new Vector3(0, _under.Y + 5.2f, 0); caps.Add(new(Set(Vector3.Lerp(top + new Vector3(0, 16, 0), top, t * t), new(4.4f, 1.5f, 3), .3f), Vector4.One)); }
            if (stone.Count > 0) scene.Batches.Add(Living.Thing(Stone, [.. stone], 1, "coming-stone")); if (caps.Count > 0) scene.Batches.Add(Living.Thing(Capstone, [.. caps], 1, "coming-caps")); if (stars.Count > 0) scene.Batches.Add(Living.Thing(Star, [.. stars], 1, "coming-stars") with { Passes = RenderPass.Color });
        }
        if (Armed) { foreach (var (from, to, at) in Rays) { float gone = (time - at) / 24; if (gone is >= 0 and <= 1) sight.Lights.Add(LocalLight.Point(from, new Vector3(1, .66f, .24f) * 20 * (1 - gone), 9)); } Living.Cuts(scene, Rays, time, _ => -9999); Living.Hold(scene, sight, Rays.Count > 0 ? MathF.Max(0, 1 - (time - Rays[^1].At) / 10) : 0, time, Voice(blend), Charge, 1); }
        if (gold.Count > 0) scene.Batches.Add(Living.Strokes([.. gold], "coming-gold")); if (fire.Count > 0) scene.Batches.Add(Living.Blaze([.. fire], "coming-fire"));
        if (Stage > 0 && (Stage < 3 || since < Quake)) Shallows.Draw(scene, sight, O.Y + 52, time, .45f, 1, new(.62f, 1, .80f));
    }
}
