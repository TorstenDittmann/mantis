#!/usr/bin/env dotnet
// Let a knight of adjustable skill fight the vampires hundreds of times without drawing anything, and report who wins and how.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/foes/arena.cs -- [ROUNDS] [FIGHT...]   Fights: ilie matei toma thralls thrall strigoi crypt radu (on plain ground) hall (radu in his house)
// With --player the Fight piece's own bot plays the knight, which reads later and is greedier. With --trace it tells one fight of each kind blow by blow, --skill=.8 tries only that one, and --round=7 begins with that round.
#:project ../../Game.csproj
#:property PublishAot=false
#:property NoWarn=CS0162;CS0649
using System.Diagnostics;
using System.Numerics;
using MantisProject;

bool trace = args.Contains("--trace"); int rounds = args.Where(a => int.TryParse(a, out _)).Select(int.Parse).FirstOrDefault(trace ? 1 : 40);
var wanted = args.Where(a => !a.StartsWith('-') && !int.TryParse(a, out _)).ToArray(); if (wanted.Length == 0) wanted = ["thrall", "thralls", "strigoi", "crypt", "ilie", "matei", "toma"];
foreach (string name in wanted)
    foreach (float skill in args.FirstOrDefault(a => a.StartsWith("--skill=")) is { } only ? (float[])[float.Parse(only[8..])] : trace ? [.6f] : [.25f, .5f, .75f, .95f])
    {
        int won = 0, ticks = 0, dark = 0; float left = 0; var blows = new SortedDictionary<string, (int Begun, int Hit, int Stopped)>(StringComparer.Ordinal); var hurts = new SortedDictionary<string, float>(StringComparer.Ordinal); object gate = new(); int stuck = 0; var clock = Stopwatch.StartNew(); long worst = 0;
        int first = args.FirstOrDefault(a => a.StartsWith("--round=")) is { } one ? int.Parse(one[8..]) : 0;
        Parallel.For(first, first + rounds, new ParallelOptions { MaxDegreeOfParallelism = trace ? 1 : 3 }, round =>
        {
            var world = Stage(name, round); var bot = new Fencer(skill, round * 7 + 5); var player = args.Contains("--player") ? new Bot(skill, (uint)round * 7 + 5) : null; var mine = new Dictionary<string, (int, int, int)>(); int t = 0; float health = world.Hero.Health; var last = new Dictionary<Fighter, (Move?, float)>();
            for (; t < 60 * 180 && world.Hero.Alive && world.Foes.Any(f => f.Alive); t++)
            {
                long began = Stopwatch.GetTimestamp(); world.Advance(player?.Think(world.Hero, world) ?? bot.Think(world)); double spent = Stopwatch.GetElapsedTime(began).TotalMilliseconds; if (trace && t > 100 && spent > 12) Tell($"    slow: {spent:0} ms");
                // The story breaks the roof open when the lord cannot be hurt any further.
                if (world.Facts.Contains("roof-open")) { world.Facts.Add("dawn"); world.Facts.Add("radu-burns"); }
                if (name == "radu" && world.Facts.Contains("radu-smashes") && world.Foes.Any(f => f.Floor > 0 && f.Health <= f.Floor)) world.Facts.Add("radu-burns");
                foreach (var foe in world.Foes) { var before = last.GetValueOrDefault(foe); if (foe.Motion is { } m && (m != before.Item1 || foe.At < before.Item2)) { Count(m.Name, 1, 0, 0); if (trace) Tell($"{foe.Id} {m.Name} at {Vector3.Distance(foe.Feet, world.Hero.Feet):0.0} m, he does {world.Hero.Doing} {world.Hero.Motion?.Name}"); } last[foe] = (foe.Motion, foe.At); }
                foreach (var cue in world.Cues)
                {
                    if (cue.Name is "hit" or "clash" or "parry" && cue.Who == "hero" && world.Foes.FirstOrDefault(f => f.Id == cue.By) is { Motion: { } move }) Count(move.Name, 0, cue.Name == "hit" ? 1 : 0, cue.Name == "hit" ? 0 : 1);
                    if (trace && cue.Name is "hit" or "clash" or "parry" or "evade" or "break" or "seize" or "death" or "kneel" or "clang" or "shriek" && trace) Tell($"    {cue.Name} {cue.Who} by {cue.By} {cue.Strength:0.0}  hero {world.Hero.Health:0} foe {string.Join(' ', world.Foes.Select(f => $"{f.Health:0}/{f.Stance:0}"))}");
                }
                if (world.Hero.Health < health) { string by = world.Cues.Where(c => c.Name == "hit" && c.Who == "hero").Select(c => world.Foes.FirstOrDefault(f => f.Id == c.By) is { } f ? f.Motion?.Name ?? f.Id : "stones").FirstOrDefault() ?? "else"; lock (gate) { hurts[by] = hurts.GetValueOrDefault(by) + health - world.Hero.Health; if (!world.Hero.Alive) { string end = "died in " + (world.Facts.Contains("radu-burns") ? "the morning" : world.Facts.Contains("radu-smashes") ? "the storm" : "the duel"); hurts[end] = hurts.GetValueOrDefault(end) + rounds; } } } health = world.Hero.Health;
                if (trace && t % 120 == 0) { var foe = world.Foes[0]; var map = Pack.Of(world).Map; var path = map.FindPath(foe.Feet, world.Hero.Feet); Tell($"    {foe.Id} {foe.Feet:0.00} {foe.Doing} {foe.Motor.Velocity.Length():0.0}, hero {world.Hero.Feet:0.00} {world.Hero.Doing}, way {(path == null ? "none" : $"{path.Points.Count} points {path.Length:0.0} m {(path.Complete ? "whole" : "part")} first {path.Points.ElementAtOrDefault(1):0.00}")}, straight {map.Walkable(foe.Feet, world.Hero.Feet)}, near {map.Nearest(foe.Feet, .5f, out _)} {map.Nearest(world.Hero.Feet, .5f, out _)}"); }
                if (!float.IsFinite(world.Hero.Feet.X) || world.Foes.Any(f => !float.IsFinite(f.Feet.X) || f.Feet.Y < -40)) { Interlocked.Increment(ref stuck); break; }
            }
            void Count(string move, int a, int b, int c) { var old = mine.GetValueOrDefault(move); mine[move] = (old.Item1 + a, old.Item2 + b, old.Item3 + c); }
            void Tell(string text) => Console.WriteLine($"{t / 60f,6:0.0}s {text}");
            lock (gate) { if (world.Hero.Alive && t < 60 * 180) { won++; left += world.Hero.Health; if (name == "hall" && !world.Facts.Contains("radu-burns")) dark++; } else if (world.Hero.Alive) { stuck++; Console.WriteLine($"    round {round} has no end: hero {world.Hero.Feet:0.0} {world.Hero.Doing} {world.Hero.Health:0} with {world.Hero.Flasks} flasks, {string.Join(", ", world.Foes.Select(f => $"{f.Id} {f.Feet:0.0} {f.Doing} {f.Health:0}"))}, {string.Join(' ', world.Facts)}"); } ticks += t; foreach (var (k, v) in mine) { var old = blows.GetValueOrDefault(k); blows[k] = (old.Begun + v.Item1, old.Hit + v.Item2, old.Stopped + v.Item3); } }
        });
        worst = clock.ElapsedMilliseconds; Console.WriteLine($"{name,-8} skill {skill:0.00}  won {100f * won / rounds,4:0}%  {ticks / 60f / rounds,5:0.0} s  health left {(won > 0 ? left / won : 0),3:0}  {(stuck > 0 ? $"{stuck} without an end  " : "")}{(dark > 0 ? $"{dark} won before the morning  " : "")}{1000f * worst * 3 / Math.Max(1, ticks),4:0} us a tick");
        if (skill is .5f or .6f || args.Any(a => a.StartsWith("--skill="))) Console.WriteLine("           " + string.Join("  ", blows.Select(b => $"{b.Key} {b.Value.Begun / (float)rounds:0.0}x {100f * b.Value.Hit / Math.Max(1, b.Value.Begun):0}%/{100f * b.Value.Stopped / Math.Max(1, b.Value.Begun):0}%")));
        if (blows.Count > 0 && (skill is .5f or .6f || args.Any(a => a.StartsWith("--skill=")))) Console.WriteLine("           health lost to " + string.Join("  ", hurts.OrderByDescending(h => h.Value).Select(h => $"{h.Key} {h.Value / rounds:0}")));
    }

World Stage(string name, int seed)
{
    var world = new World(name == "crypt" ? null : new([new Pen()])); world.Reset(new("arena", default, 0)); world.Foes.Clear(); Pack.Forget(world);
    world.Hero = new("hero", name == "crypt" ? new(15.5f, Layout.CryptFloor, -10) : new(0, 0, 5), MathF.PI);
    void Add(string id, Kind kind, Vector3 at, Func<Post, int, Mind> mind, Post? post = null) => world.Foes.Add(new(id, at, 0, kind) { Mind = mind(post ?? new(at, 0) { Sees = 30 }, seed * 31 + world.Foes.Count) });
    switch (name)
    {
        case "hall": { world = new World(); world.Reset(new("hall", new(0, Layout.HallFloor, -66), MathF.PI, "hall-open", "radu-stands", "radu-risen")); world.Foes.RemoveAll(f => f.Id != "radu"); world.Foes[0].Carry(new(0, Layout.HallFloor, -88), 0); break; }
        case "radu": Add("radu", Radu.Duel, new(0, 0, -3), (p, s) => new RaduMind(p with { Sees = 80, View = 180, Hears = 3 }, s)); world.Foes[0].Kneels = true; break; case "ilie": Add("ilie", Brothers.Gate, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break; case "matei": Add("matei", Brothers.Tower, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break; case "toma": Add("toma", Brothers.Office, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break;
        case "thrall": Add("thrall-1", Thralls.Hook, new(0, 0, -3), (p, s) => new ThrallMind(p, s)); break;
        case "thralls": Add("thrall-1", Thralls.Hook, new(0, 0, -3), (p, s) => new ThrallMind(p, s)); Add("thrall-2", Thralls.Fork, new(2, 0, -4), (p, s) => new ThrallMind(p, s)); Add("thrall-3", Thralls.Torch, new(-2, 0, -4), (p, s) => new ThrallMind(p, s)); break;
        case "strigoi": Add("strigoi-1", Strigoi.Kind, new(0, 0, -4), (p, s) => new StrigoiMind(p, s)); break;
        case "crypt": { var all = new World(); all.Reset(new("crypt", default, 0)); foreach (var foe in all.Foes.Where(f => f.Id.StartsWith("strigoi"))) world.Foes.Add(foe); break; }
        default: throw new ArgumentException($"No fight '{name}'.");
    }
    return world;
}

/// <summary>Plain ground with a wall around it.</summary>
sealed class Pen : Place
{
    public override void Lay(Level level) { level.Box(-14, 14, -1, 0, -14, 14); level.Box(-15, -14, 0, 6, -15, 15); level.Box(14, 15, 0, 6, -15, 15); level.Box(-15, 15, 0, 6, -15, -14); level.Box(-15, 15, 0, 6, 14, 15); }
    public override void Draw(Mantis.Rendering.Scene scene, World world, in Sight sight) { }
}

/// <summary>A knight who sees a blow after a while, answers it as well as he can, and strikes when he thinks he may.</summary>
sealed class Fencer(float skill, int seed)
{
    private readonly Random _luck = new(seed); private readonly Dictionary<Fighter, (Move Move, float At, int Answer)> _seen = []; private int _guard, _wait; private readonly int _reaction = (int)(26 - 12 * skill);
    public Intent Think(World world)
    {
        var hero = world.Hero; var foe = world.Foes.Where(f => f.Alive).OrderBy(f => Vector3.Distance(f.Feet, hero.Feet) + (f == hero.Target ? -1 : 0)).FirstOrDefault(); if (foe == null) return default; hero.Target = foe;
        var to = (foe.Feet - hero.Feet) with { Y = 0 }; float far = to.Length(); to = far > .01f ? to / far : hero.Heading; var face = foe.Middle; if (_wait > 0) _wait--;
        // What is on its way?
        foreach (var f in world.Foes)
        {
            if (!f.Alive || f.Motion is not { Cuts.Length: > 0 } move || f.Doing != Doing.Moving) { _seen.Remove(f); continue; }
            if (!_seen.TryGetValue(f, out var s) || s.Move != move || f.At < s.At) _seen[f] = s = (move, f.At, _luck.NextSingle() < skill * .55f + .4f ? _luck.NextSingle() < skill * .5f ? 1 : 2 : 0); _seen[f] = s with { At = f.At };
            var cut = move.Cuts.FirstOrDefault(c => f.At < c.To); float d = Vector3.Distance(f.Feet, hero.Feet); if (cut == null || s.Answer == 0 || f.At < Math.Min(_reaction, cut.From - 4) || d > move.Reach + 1.9f) continue;
            float left = cut.From - f.At; var away = (hero.Feet - f.Feet) with { Y = 0 }; away = away.LengthSquared() > .01f ? Vector3.Normalize(away) : -hero.Heading; var side = new Vector3(away.Z, 0, -away.X);
            if (s.Answer == 1 && (cut.Traits & (Traits.NoParry | Traits.NoBlock)) == 0) { if (left <= 2 + (1 - skill) * _luck.Next(6)) _guard = 14; return new(default, Pace.Walk, f.Middle, Guard: _guard > 0); }
            if (left <= 6 + (1 - skill) * _luck.Next(8) && left > -2 && (hero.Doing == Doing.Free || hero.Motion is { } mine && hero.At >= mine.Next)) { var way = _luck.Next(3) == 0 ? away : Vector3.Normalize(side * (_luck.Next(2) * 2 - 1) + away * .3f); return new(new(way.X, way.Z), Pace.Run, f.Middle, Act.Dodge); }
            if (left < 14) return new(new(away.X, away.Z), Pace.Run, f.Middle);
        }
        if (_guard > 0) { _guard--; return new(default, Pace.Walk, face, Guard: true); }
        if (hero.Health < 45 && hero.Flasks > 0 && (far > 4 || foe.Doing is Doing.Broken)) return new(default, Pace.Walk, face, Act.Heal);
        if (hero.Health < 35 && hero.Flasks > 0) return new(new(-to.X, -to.Z), Pace.Sprint, null);
        bool busy = foe.Doing == Doing.Moving && foe.Motion is { Cuts.Length: > 0 } m && foe.At < m.Cuts[^1].To, open = foe.Doing is Doing.Broken or Doing.Reeling || foe.Doing == Doing.Moving && !busy;
        if (far > 1.75f) return new(new(to.X, to.Z), far > 5 ? Pace.Sprint : Pace.Run, face);
        if (busy && _luck.NextSingle() < skill) return new(new(to.Z * .6f, -to.X * .6f), Pace.Walk, face);
        if (hero.Stamina < 25) return new(new(-to.X, -to.Z), Pace.Run, face);
        if (_wait == 0 && (open || _luck.NextSingle() < .06f)) { if (!open) _wait = 30 + _luck.Next(60); else if (_luck.Next(5) == 0) _wait = 40; return new(default, Pace.Walk, face, foe.Doing == Doing.Broken ? Act.Light : _luck.Next(6) == 0 ? Act.Heavy : Act.Light); }
        return new(new(to.Z * .5f, -to.X * .5f), Pace.Walk, face);
    }
}
