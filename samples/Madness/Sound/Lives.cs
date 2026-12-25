using Mantis.Core;
using System.Numerics;
using Mantis.Game;

namespace MantisProject;

/// <summary>
/// What sounds as long as somebody lives or something runs: feet, breath, the heart, a thing that rolls through a tunnel, engines, a sledge, oars. Nobody
/// has to say a cue for it. It also hears when a foe turns on the player and when it gives up, for foes that do not say so themselves.
/// </summary>
internal sealed class Lives
{
    /// <summary>Cues that it adds in this tick, and single sounds.</summary>
    public List<Cue> Now { get; } = [];
    public List<(Sound Sound, Vector3 At, float Strength)> Sounds { get; } = [];
    private readonly Dictionary<string, (Vector3 At, float Walked, bool Foe, int Next)> _seen = []; private readonly Dictionary<string, (string Family, Vector3? At, float Level, float Goal, float Pitch, float Near, float Far)> _loops = [];
    private uint _dice = 7; private int _tick, _breath, _beat, _talked; private Vector3 _was; private float _speed, _fear; private bool _engine; private int _dark;

    public void Reset() { Now.Clear(); Sounds.Clear(); _seen.Clear(); _loops.Clear(); _answers.Clear(); (_dice, _tick, _breath, _beat, _speed, _fear, _engine, _talked) = (7, 0, 0, 0, 0, 0, false, 0); }
    private float Chance() { _dice ^= _dice << 13; _dice ^= _dice >> 17; _dice ^= _dice << 5; return (_dice & 0xffff) / 65535f; }

    /// <summary>The air stands still for some seconds, so that something can be heard in it.</summary>
    public void Still() => _calm = 1;
    private bool _lies; private int _dumb, _drawn, _words, _spoke; private float _pull, _calm; private readonly Dictionary<string, (int Tick, Vector3 At, float Strength)> _lasts = [];
    public void Tick(World world, Vector3 ear, bool cut, float life, bool holds, float wind)
    {
        Now.Clear(); Sounds.Clear(); _tick++; if (cut) { _lasts.Clear(); (_pull, _calm, _passes) = (0, 0, 0); _seen.Clear(); _loops.Clear(); _answers.Clear(); _was = ear; _flown = null; } float moved = Vector3.Distance(ear, _was) * 60; _was = ear; _speed += ((moved > 200 ? 0 : moved) - _speed) * .08f;
        foreach (string key in _loops.Keys.ToArray()) _loops[key] = _loops[key] with { Goal = 0 };
        for (int i = _answers.Count - 1; i >= 0; i--) if (_answers[i].Due <= _tick) { Now.Add(_answers[i].Cue); _answers.RemoveAt(i); }
        float danger = 0; Being? it = null, shed = null; float itFar = 1e9f, shedFar = 60;
        foreach (var being in world.Beings)
        {
            float far = Vector3.Distance(being.Feet, ear); string kind = being.GetType().Name; if (!_seen.TryGetValue(being.Id, out var was)) { _seen[being.Id] = (being.Feet, 0, being.Foe, _tick + 120 + (int)(Chance() * 400)); continue; }
            if (being.Foe && !was.Foe) Answer(new("hears", being.Head, Who: being.Id)); else if (!being.Foe && was.Foe && !being.Dead) Answer(new("lost", being.Head, Who: being.Id)); if (being.Foe && !being.Dead && being.Doing is not ("lying" or "cut" or "frozen")) danger = MathF.Max(danger, 1 - far / 30);
            if (kind == "Shoggoth") { if (far < itFar) (it, itFar) = (being, far); } else if (kind == "Shed" && far < shedFar && !being.Dead) (shed, shedFar) = (being, far);
            float step = Vector3.Distance(being.Feet, was.At); if (step > 2) step = 0; float walked = was.Walked + step; int next = was.Next; float pace = step * 60;
            float stride = kind switch { "Dog" => .42f + .05f * pace, "OldOne" => 1.0f + .06f * pace, "Penguin" => being.Tall > 1 ? .55f : .3f, "Person" => .62f + .1f * pace, _ => 0 };
            if (stride > 0 && walked >= stride && being.Doing != "fly") { walked = 0; if (far < 45) Step(world, being, kind, pace); } else if (being.Doing == "fly" && kind == "OldOne" && being.Since % 34 == 0) Sounds.Add((new("elder_wings", .8f, 6, 90), being.Head, 1));
            if (_tick >= next && !being.Dead) { next = kind == "Person" && being.Doing == "lift" ? _tick + 170 + (int)(Chance() * 260) : _tick + 420 + (int)(Chance() * 900); if (far < 40) Idle(world, being, kind, life); }
            _seen[being.Id] = (being.Feet, walked, being.Foe, next);
        }
        if (it != null) { float near = Math.Clamp(1 - itFar / 140, 0, 1), roll = Math.Clamp(it.Speed / 7, .15f, 1); foreach (var cue in world.Cues) if (cue.Name == "grip" && cue.Who == it.Id) _pull = 1; if (world.Cues.Exists(c => c.Name == "blast" && c.Who == "charge")) _dumb = 75; if (world.Cues.Exists(c => c.Name == "feel")) (_dumb, _breath) = (330, 330); if (_dumb > 0) { _dumb--; _pull = 1.4f; } _pull *= .93f;
            // It gives way for an instant when an arm strikes, so that the strikes stand out of the rolling.
            float give = MathF.Max(0, 1 - .7f * _pull); Loop("it_weight", "it_weight", it.Feet + new Vector3(0, 1.5f, 0), .11f * roll * give, .8f + .3f * roll, 6, 160); Loop("it_wet", "it_wet", it.Head, .28f * near * give, .9f + .2f * roll, 4, 50); Loop("it_throats", "it_throats", it.Head, (.05f + .16f * near) * give, 1, 6, 120); danger = MathF.Max(danger, near); }
        // It goes past behind him, once, from the left to the right.
        foreach (var cue in world.Cues) if (cue.Name == "passes") { var look = world.Hero.Forward; var right = Vector3.Normalize(new Vector3(-look.Z, 0, look.X)); (_passes, _pastAt, _pastWay) = (_tick, cue.At, right); }
        if (_passes > 0 && _tick - _passes is >= 0 and < 285 and var gone) { float way = gone / 285f; Loop("pass-by", "it_passes", _pastAt + _pastWay * (way * 13 - 6.5f), .5f * MathF.Pow(MathF.Sin(way * MathF.PI), .8f), .95f + .08f * way, 7, 50); }
        if (shed != null) Loop("shed", "shed_crawls", shed.Head, shed.Speed > .2f ? .8f : .25f, 1, 3, 30);

        Fires(world, ear);

        // The engines run as long as the plane says so. Only a crash ends them all at once, until the next plane.
        if (world.Role is Fly now && now != _flown) (_flown, _engine, _boarded) = (now, true, _tick); foreach (var cue in world.Cues) if (cue.Who == "plane" && cue.Name == "crash") _engine = false;
        // What lasts and is said again and again while it does: the pipes and the blow in the pass, and a wing on the rock. They come from their side, however far the wall is.
        foreach (var cue in world.Cues) if (cue.Name is "pipe" or "scrape" or "sings" or "squeezes" or "chug" or "bores" || cue.Name == "gust" && cue.Who == "pass") { if (cue.Name == "gust" || cue.Name is "pipe" or "scrape" && (!_lasts.TryGetValue("gust", out var blow) || _tick - blow.Tick > 9)) _calm = 0; _lasts[cue.Name] = (_tick, cue.At, cue.Strength); }
        foreach (var (name, l) in _lasts)
        {
            int since = _tick - l.Tick; if (name == "gust" && since == 9) _calm = 1; if (since > (name == "sings" ? 26 : 8)) continue; var way = l.At - ear; var at = way.LengthSquared() > .01f ? ear + Vector3.Normalize(way) * 5 : ear; float s = Math.Clamp(l.Strength, 0, 1);
            // The rope under the hands: it begins low, before the blow is there, and climbs with it.
            if (name == "sings") { Loop("pass-sings", "wires", null, .10f + .75f * s, .52f + .60f * s); continue; }
            // The hide on the stone, as loud and as high as one pushes.
            if (name == "squeezes") { Loop("pass-squeezes", "squeezes", null, MathF.Pow(s, .7f), .82f + .3f * s); continue; }
            // The petrol engine of the drill, and the bit in the ice. They stand where they are.
            if (name == "chug") { Loop("pass-chug", "chug", l.At, .30f + .36f * s, .7f + .6f * s, 4, 90); continue; } if (name == "bores") { Loop("pass-bores", "bores", l.At, .12f + .62f * s, .85f + .3f * s, 3, 50); continue; }
            if (name == "pipe" && world.Chapter.Number == 2) Loop("pass-pipe", "bore_breath", at, MathF.Min(1, .1f + 3.2f * s), .85f + .5f * s, 2.5f, 30); else if (name == "pipe") Loop("pass-pipe", "cave_pipes", at, .12f + .88f * s * s, .72f + .62f * s, 6, 60); else if (name == "gust") Loop("pass-gust", "gust_frame", at, .5f + .5f * s, .85f + .2f * s, 6, 60); else Loop("pass-scrape", "scrape_metal", at, .6f + .4f * s, 1, 6, 60);
        }
        // After a blow the air stands still, and the engines alone go on.
        _calm *= .99f;
        string role = world.Role.GetType().Name; if (role != "Fly") _flown = null; if (world.Role is Shut) _loops.Clear(); _ground = world.Level.Ground; if (world.Role is Fly fly) Flies(fly);
        if (role == "Soar") Loop("wing", "wing_wind", null, Math.Clamp(_speed / 28, 0, .8f), .7f + .5f * Math.Clamp(_speed / 30, 0, 1)); 
        // Under the runners the snow changes with the way: soft and nearly silent, then packed by the wind and hard.
        if (role == "Sledge") { _way += _speed / 60; float hard = .5f + .5f * MathF.Sin(_way * .043f + 1.7f * MathF.Sin(_way * .0171f)); hard = hard * hard * (3 - 2 * hard); if (world.Role is Sledge { Team.Glides: > 0 and var ice }) hard += (1.25f - hard) * ice; Loop("sledge", "sledge", null, Math.Clamp(_speed / 8, 0, 1) * (.16f + .62f * hard), .66f + .035f * MathF.Min(_speed, 11) + .16f * hard); }
         if (role == "Haul") Loop("sledge", "sledge", null, Math.Clamp(_speed / 3, 0, 1) * (.14f + .38f * MathF.Pow(MathF.Abs(MathF.Sin(_tick * .038f)), 1.5f)), .6f + .05f * MathF.Min(_speed, 5));
        // The nearest tents beat in the wind.
        if (world.Air.Deep < .5f && wind > 6) { int n = 0; bool inside = world.Level.Room(ear)?.Echo == "tent"; foreach (var tent in world.Level.Zones.Where(z => z.Echo == "tent" && !z.Holds(ear)).OrderBy(z => Vector3.DistanceSquared((z.Low + z.High) / 2, ear)).Take(2)) if (Vector3.Distance((tent.Low + tent.High) / 2, ear) < 45) Loop($"canvas-{tent.Name}", $"canvas:{n++}", (tent.Low + tent.High) / 2 + new Vector3(0, 1, 0), Math.Clamp((wind - 6) / 20, 0, 1) * (inside ? .3f : 1), .85f + .012f * MathF.Min(wind, 30) + .06f * n, 5, 60); }
        foreach (var cue in world.Cues) if (cue.Name == "dark") _dark = 1; else if (cue.Name == "light") _dark = 0; if (cut) _dark = 0;
        if (world.Role is Lamp lamp && _dark == 0) { Loop("lamp", "lamp", null, .08f + .24f * lamp.Flame, .8f + .2f * lamp.Flame); Loop("stove", "stove", world.Hero.Feet + new Vector3(-2.2f, .5f, 2.4f), .5f, 1, 3, 20); } if (role == "Row") Loop("oars", "oars", null, Math.Clamp(.05f + _speed / 30, 0, .13f), .95f);
        if (world.Role is Job && world.Cues.Exists(c => c.Name == "drill")) _loops["drill"] = new("drill", null, 1, 1, 1, 1, 1); if (_loops.TryGetValue("drill", out var drill) && world.Role is Job) _loops["drill"] = drill with { Goal = drill.Level > .4f ? .35f : 0 };
        foreach (var (key, l) in _loops.ToArray()) { float level = l.Level + (l.Goal - l.Level) * (key.StartsWith("it_") ? .3f : key.StartsWith("pass-") ? l.Goal > l.Level ? .12f : .2f : _dark == 1 ? .2f : role == "Haul" ? .09f : .03f); if (level < .003f && l.Goal == 0) _loops.Remove(key); else _loops[key] = l with { Level = level }; }

        if (Voices.Self(world) != "elder" && role is not ("Soar" or "Remember" or "Shut")) Body(world, danger, life, holds);
    }

    // What one hears in the cabin: three engines that are never quite together, each where it hangs, the wind on the canvas, and a frame that takes every push. A pilot flies by it.
    private Vector3 _pastAt, _pastWay; private int _passes; private float _pushed, _steady, _news; private int _groans, _boarded; private float _rises, _rock, _way; private Vector3 _rockAt; private Terrain? _ground; private Fly? _flown;
    private void Flies(Fly fly)
    {
        var plane = fly.Plane; float strong = 0, turns = 0; int runs = 0; foreach (var e in plane.Engines) { strong += e.Power / 3; if (e.Runs) { turns += e.Rate; runs++; } } float share = _engine ? runs / 3f : 0, rate = runs > 0 ? turns / runs / 28 : .5f;
        // The thin air takes the voice from all of it.
        float thin = .72f + .28f * Math.Clamp(plane.Thick / .62f, 0, 1), still = 1 - .35f * _calm;
        // One stops hearing an engine that does the same for long, and hears it at once when it does something else. The three swell and fall against each other.
        _steady += (strong * runs - _steady) * .006f; float news = MathF.Min(1, MathF.Abs(strong * runs - _steady) * 3.5f + (_tick - _boarded < 240 ? 1 : 0)); _news += (news - _news) * (news > _news ? .06f : .005f); thin *= .36f + .64f * _news; float Swell(int i) => .72f + .28f * MathF.Sin(_tick * (.0105f + .0031f * i) + 2.1f * i);
         Loop("engine", "engine_in", null, share * (.16f + .46f * strong) * thin * still, .70f + .32f * rate);
        for (int i = 0; i < 3; i++) { var e = plane.Engines[i]; var at = plane.At + Vector3.Transform(i == 0 ? new(0, 0, -7.5f) : new(i == 1 ? -4.2f : 4.2f, -.2f, -3.6f), plane.Turn); Loop("engine-" + i, "engine_out", at, _engine && e.Runs ? (.12f + .52f * e.Power) * Swell(i) * thin * still : 0, .66f + .012f * e.Rate + .013f * (i - 1), 5, 60); }
        float fast = Math.Clamp(plane.Speed / 75, 0, 1.3f), uneven = MathF.Abs(plane.Load.Y - 1) + MathF.Abs(plane.Load.X); _pushed += (uneven - _pushed) * (uneven > _pushed ? .12f : .02f);
        Loop("wing", "wing_wind", null, (fast * fast * .42f + .5f * MathF.Min(1, _pushed)) * (1 - .85f * _calm), .72f + .36f * fast + .12f * MathF.Min(1, _pushed));
        // The ear finds what the eye looks for: air that rises, and rock that is too near.
        float rises = plane.Grounded ? 0 : Math.Clamp((plane.Wind.Y - 1.5f) / 11, 0, 1); _rises += (rises - _rises) * .02f; Loop("wires", "wires", null, MathF.Sqrt(_rises), 1.05f + .6f * _rises);
        if (_tick % 6 == 0) { _rock = 0; if (!plane.Grounded && _ground is { } ground) for (int k = 0; k < 16; k++) { float far = k < 8 ? 110 : 230; var to = plane.At + far * new Vector3(MathF.Cos(k * MathF.PI / 4), 0, MathF.Sin(k * MathF.PI / 4)); float near = 1 - far / 330 * .8f; if (plane.High(ground, to.X, to.Z) > plane.At.Y - 25 && near > _rock) (_rock, _rockAt) = (near, plane.At + 14 * Vector3.Normalize(to - plane.At)); } float below = plane.Grounded ? 0 : .55f * (1 - plane.Over / 130); if (below > _rock) (_rock, _rockAt) = (below, plane.At - 14 * Vector3.UnitY); }
        Loop("rock", "rock_back", _rockAt, _engine ? MathF.Max(0, _rock) * (.3f + .6f * strong) * share : 0, .66f + .32f * rate, 12, 90);
        if (_groans > 0) _groans--; else if (!plane.Grounded && _pushed > .16f && Chance() < .012f + .09f * _pushed) { _groans = 50 + (int)(Chance() * 150); Sounds.Add((new("load_creaks", .35f + .5f * MathF.Min(1, _pushed), 3, 30) { Pitch = .75f + .2f * Chance() }, plane.At + Vector3.Transform(new(Chance() * 3 - 1.5f, .8f, 1 + Chance() * 4), plane.Turn), 1)); }
    }

    // Where many see him in the same instant, one calls and the others answer, each after the one before.
    private readonly List<(int Due, Cue Cue)> _answers = [];
    private void Answer(Cue cue) => _answers.Add((_answers.Count == 0 ? _tick : Math.Max(_tick, _answers.Max(a => a.Due)) + 14 + (int)(Chance() * 40), cue));

    private void Step(World world, Being being, string kind, float pace)
    {
        if (kind == "OldOne") { Sounds.Add((new("elder_step", .8f, 3, 40), being.Feet, .5f + pace * .12f)); return; } if (kind == "Penguin") { Sounds.Add((new("penguin_steps", .6f, 2, 22), being.Feet, .7f)); return; }
        string on = world.Level.Of(-2, being.Feet).ToString().ToLowerInvariant(); Sounds.Add((new("step_" + on, kind == "Dog" ? .28f : .6f, 2, 30) { Pitch = kind == "Dog" ? 1.45f : 1, Vary = .07f }, being.Feet, kind == "Dog" ? .5f : .35f + pace * .13f));
    }

    // What it does when nothing happens.
    private void Idle(World world, Being being, string kind, float life)
    {
        if (life < .8f || being.Doing is "frozen" or "lying" or "cut" or "headless") return; bool speaks = world.Talk.Now != null;
        if (kind == "Dog" && !being.Foe) Sounds.Add((new(Chance() < .5f ? "dog_whines" : "dog_barks", .4f, 4, 80), being.Head, .7f)); else if (kind == "Penguin") Sounds.Add((new("penguin_calls", .5f, 5, 80), being.Head, .6f));
        // Men who build a wall are heard: the saw goes through the snow, and a block comes down on the others.
        else if (kind == "Person" && being.Doing == "lift") Sounds.Add((new(Chance() < .6f ? "saw_snow" : "block", .55f, 3, 40) { Vary = .06f }, being.Feet + new Vector3(0, .6f, 0), .8f));
        else if (kind == "OldOne" && !being.Foe && !speaks && world.Role.GetType().Name != "OnTable" && _tick - _talked > 200) { _talked = _tick; Sounds.Add((new("elder_talks", .6f, 5, 45), being.Head, .8f)); }
    }

    // While something hunts through the tunnels, its hands are the only pulse. The player's own chest. One hears it when it is quiet, after running, and when something is close.
    private void Body(World world, float danger, float life, bool holds)
    {
        // On the table every breath takes longer to come, and after the sixth there is none. Three of them talk over their work.
        if (world.Role.GetType().Name == "OnTable")
        {
            if (!_lies) (_lies, _drawn, _breath, _words) = (true, 0, 50, 90); if (--_breath <= 0 && _drawn < 6) { Sounds.Add((new("breath_ends", .85f - .09f * _drawn) { Close = true, Dry = true, Flat = true, Vary = .03f, Priority = 9 }, world.Hero.Eye, 1)); _breath = 108 + 26 * ++_drawn; }
            if (--_words <= 0) { var those = world.Beings.FindAll(b => b.GetType().Name == "OldOne"); if (those.Count > 0) Sounds.Add((new("elder_works", .8f, 2.5f, 20) { Flat = true, Vary = .02f, Priority = 9 }, those[_spoke++ % those.Count].Head, 1)); _words = 95 + (int)(110 * Chance()); }
            return;
        }
        _lies = false;
        if (holds) { _breath = Math.Max(_breath, 150); _beat = Math.Max(_beat, 170); return; }
        float tired = 1 - world.Needs.Breath, hurt = 1 - Math.Clamp(world.Needs.Life, 0, 1), quiet = 1 - life; bool speaks = world.Talk.Now is { } line && line.Who == Voices.Self(world); _fear += (MathF.Max(MathF.Max(danger, hurt * 1.2f), quiet) - _fear) * .02f;
        if (--_breath <= 0)
        {
            bool runs = world.Hero.Speed > 3 && tired > .12f; var (family, volume, wait) = runs ? ("breath_runs", .35f + .5f * tired, .74f) : tired > .3f || hurt > .5f ? ("breath_hard", .25f + .6f * MathF.Max(tired, hurt), 1.25f + .8f * (1 - tired)) : ("breath_calm", .35f + .5f * _fear, 3.1f - 1.2f * _fear);
            _breath = (int)(60 * wait * (.92f + .16f * Chance())); if (!speaks) Sounds.Add((new(family, Math.Clamp(volume, 0, 1) * (world.Role is Flee ? .55f : 1)) { Close = true, Dry = world.Air.Deep < .5f, Vary = .03f, Flat = true, Priority = 3 }, world.Hero.Eye, 1));
        }
        if (--_beat <= 0 && world.Needs.Beats) { _beat = 12; if (_fear > .3f && world.Role is not Flee) Sounds.Add((new("heart", Math.Clamp((_fear - .25f) * .45f, 0, .3f)) { Close = true, Dry = true, Vary = .01f, Flat = true, Priority = 4 }, world.Hero.Eye, 1)); }
    }

    private static SoundClip? Clip(string family) => family.IndexOf(':') is > 0 and var i ? Takes.Get(family[..i], family[i + 1] - '0') : Takes.Get(family);
    // What burns is heard for as long as it burns: the fuse in the hand and on the ground, a flare, a cloth in the wind, and the nearest pools of petrol.
    private void Fires(World world, Vector3 ear)
    {
        var arms = world.Arms; bool lit = arms.Act == Act.Lit; float left = Math.Clamp(arms.Burnt / (float)Arms.Fuse, 0, 1); var hand = world.Hero.Eye + world.Hero.Forward * .5f + new Vector3(0, -.15f, 0);
        if (lit && arms.Now?.Id == "dynamite") Loop("fuse", "fizz", hand, .85f + .15f * left, .95f + .35f * left, 1, 20); else if (lit && arms.Now?.Id == "bottle") Loop("cloth", "flare_burns", hand, .8f, .55f, 1, 15);
        Missile? stick = null, star = null; foreach (var m in world.Fray.Missiles)
        {
            if (m.Kind == "dynamite" && (stick == null || Vector3.DistanceSquared(m.At, ear) < Vector3.DistanceSquared(stick.At, ear))) stick = m; if (m.Kind == "flare" && (star == null || Vector3.DistanceSquared(m.At, ear) < Vector3.DistanceSquared(star.At, ear))) star = m;
            if (m.Kind == "bottle") Loop("cloth", "flare_burns", m.At, 1, .6f, 3, 40);
        }
        // Whoever hears it higher and higher should be somewhere else.
        if (stick != null) { float burnt = 1 - Math.Clamp(stick.Left / (float)Arms.Fuse, 0, 1); Loop("stick", "fizz", stick.At, .75f + .25f * burnt, .95f + .4f * burnt, 5, 50); }
        if (star != null) Loop("flare", "flare_burns", star.At, .6f * Math.Clamp(star.Left / 90f, 0, 1), 1, 2.5f, 45);
        int n = 0; foreach (var fire in world.Fray.Flames.OrderBy(f => Vector3.DistanceSquared(f.At, ear)).Take(2)) { float ends = Math.Clamp((fire.Until - world.Tick) / 120f, 0, 1), wide = Math.Clamp(fire.Wide / 1.9f, .3f, 1); Loop($"fire-{n}", "stove", fire.At, MathF.Min(1, 1.1f * wide) * ends, .85f - .15f * n, 3 * wide, 50); Loop($"flames-{n++}", "flare_burns", fire.At, .5f * wide * ends, .5f + .06f * n, 2.5f * wide, 45); }
        // The heap at the plane drags all its weight over the snow, and it is never quite still.
        if (world.Beings.Find(b => b is Risen { Dead: false }) is { } heap) { Loop("heap", "it_wet", heap.Head, heap.Speed > .2f ? .75f : .4f, .8f + .1f * heap.Speed, 3, 45); Loop("heap-drags", "shed_crawls", heap.Feet, heap.Speed > .2f ? .9f : .1f, .6f, 3, 45); }
    }
    private void Loop(string key, string family, Vector3? at, float goal, float pitch = 1, float near = 5, float far = 60)
    {
        var l = _loops.GetValueOrDefault(key); _loops[key] = (family, at, l.Level, Math.Clamp(goal, 0, 1), Math.Clamp(pitch, .5f, 2), near, far);
    }
    public void Loops(World world, AudioLoops loops, Vector3 ear)
    {
        foreach (var (key, l) in _loops) if (l.Level > .004f && Clip(l.Family) is { } clip && loops.Count < AudioLoops.Limit) loops.Add("life-" + key, l.At is { } at ? new(clip, at, l.Level, l.Near, l.Far, AudioGroup.Effects, l.Pitch) { DistanceLowPass = 1800, Occlusion = Rooms.Between(world, ear, at) * .6f, Priority = 13 } : new(clip, Volume: l.Level, Group: AudioGroup.Effects, Pitch: l.Pitch) { Priority = 12 });

    }
}
