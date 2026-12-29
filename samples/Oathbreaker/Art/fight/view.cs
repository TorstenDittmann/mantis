#!/usr/bin/env dotnet
// Fight whole fights without a picture and count how often the knight stands between the camera and the foe, and how calm the camera is.
// Usage: dotnet run samples/Oathbreaker/Art/fight/view.cs -- [ROUNDS] [FIGHT...] [--free] [--trace]   Fights: ilie matei toma thralls strigoi radu
// --portrait measures the 9:16 frame used on a phone. --free fights without a lock, while the player turns the view towards the foe.
// --walk down-brisk plays the whole game instead and
// counts only while the lock holds the nearest foe, because at other times the player turns the view.
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using Mantis.Rendering;
using MantisProject;

bool free = args.Contains("--free"), trace = args.Contains("--trace"); int rounds = args.Where(a => int.TryParse(a, out _)).Select(int.Parse).FirstOrDefault(6); var wanted = args.Where(a => !a.StartsWith('-') && !int.TryParse(a, out _)).ToArray();
Tally.Aspect = args.Contains("--portrait") ? 9f / 16 : 16f / 9;
if (args.Contains("--walk"))
{
    string way = wanted.FirstOrDefault() ?? "down-brisk"; var game = new ProjectGame(); game.Reset(); var walker = new Walker(game, way.StartsWith("down"), way.EndsWith("-brisk")); var by = new Dictionary<string, Tally>(); int tick = 0;
    for (; tick < 60 * 60 * 25 && !game.IsComplete && !walker.Lost; tick++)
    {
        game.StepCommand(walker.Next()); var hero = game.World.Hero; if (game.Tale.Phase != Phase.Play || game.Tale.Cutscene != null || !hero.Alive) continue;
        if (game.World.Foes.Where(f => f.Alive && f.Mind != null && Vector3.Distance(f.Feet, hero.Feet) < 6 && Player.Sees(game.World, hero, f)).MinBy(f => Vector3.Distance(f.Feet, hero.Feet)) is not { } foe) continue;
        if (!by.TryGetValue(foe.Id, out var tally)) by[foe.Id] = tally = new() { From = tick, Trace = trace }; tally.To = tick; if (game.Tale.Marked != foe) { tally.Free++; tally.Cut(); continue; } tally.Look(game.World.Level, game.View, hero, foe, $"{tick}");
    }
    foreach (var (id, tally) in by) Console.WriteLine($"{id,-10} {tally.From}-{tally.To} without a lock {tally.Free} ticks {tally}"); Console.WriteLine($"{tick} ticks, {(game.IsComplete ? "complete" : "not finished")}"); return;
}
if (wanted.Length == 0) wanted = ["ilie", "matei", "toma", "thralls", "strigoi"];
foreach (string name in wanted)
{
    var tally = new Tally { Trace = trace };
    for (int round = 0; round < rounds; round++)
    {
        var level = new Level([new Pen()]); level.Reset(); var world = new World(level); world.Reset(new("view", default, 0)); world.Foes.Clear(); Pack.Forget(world); var hero = world.Hero = new("hero", new(0, 0, 5), MathF.PI) { Ready = true };
        void Add(string id, Kind kind, Vector3 at, Func<Post, int, IMind> mind) => world.Foes.Add(new(id, at, 0, kind) { Mind = mind(new(at, 0) { Sees = 30 }, round * 31 + world.Foes.Count) });
        switch (name)
        {
            case "ilie": Add(name, Brothers.Gate, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break; case "matei": Add(name, Brothers.Tower, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break; case "toma": Add(name, Brothers.Office, new(0, 0, -3), (p, s) => new BrotherMind(p, s)); break;
            case "thralls": Add("thrall-1", Thralls.Hook, new(0, 0, -3), (p, s) => new ThrallMind(p, s)); Add("thrall-2", Thralls.Fork, new(2, 0, -4), (p, s) => new ThrallMind(p, s)); Add("thrall-3", Thralls.Torch, new(-2, 0, -4), (p, s) => new ThrallMind(p, s)); break;
            case "radu": Add(name, Radu.Duel, new(0, 0, -3), (p, s) => new RaduMind(p, s)); break;
            default: Add("strigoi-1", Strigoi.Kind, new(0, 0, -4), (p, s) => new StrigoiMind(p, s)); break;
        }
        var bot = new Bot(.6f, (uint)round * 7 + 5); var eye = new Eye(world); tally.Cut(); Fighter? held = null;
        for (int t = 0; t < 60 * 60 && hero.Alive && world.Foes.Any(f => f.Alive); t++)
        {
            world.Advance(bot.Think(hero, world)); var foe = hero.Target is { Alive: true } aim ? aim : world.Foes.Where(f => f.Alive).MinBy(f => Vector3.Distance(f.Feet, hero.Feet)); if (foe == null) break;
            // A player changes the lock now and then, not with every step.
            if (held is not { Alive: true } || Vector3.Distance(held.Feet, hero.Feet) > Vector3.Distance(foe.Feet, hero.Feet) + 1) held = foe; var to = held.Feet - hero.Feet; float off = Turn.Wrap(MathF.Atan2(to.X, to.Z) - eye.Yaw);
            eye.Tick(world, free ? null : held, free && MathF.Abs(off) > .3f ? Math.Clamp(off * .08f, -.05f, .05f) : 0, 0); tally.Look(world.Level, eye.Pose, hero, held, $"round {round} tick {t}");
        }
    }
    Console.WriteLine($"{name,-8} {(free ? "free" : "lock")} {tally}");
}

/// <summary>Counts what the camera shows.</summary>
sealed class Tally
{
    public static float Aspect;
    public bool Trace; public int From, To, Free; private readonly int[] _ticks = new int[4]; private readonly int[,] _hidden = new int[4, 4]; private int _out, _crowded, _choked, _walled, _lost; private float _jolt; private Vector3? _was, _way; private float _turned; private readonly List<float> _spins = [];
    public void Cut() => (_was, _way) = (null, null);
    public void Look(Level level, CameraPose pose, Fighter hero, Fighter foe, string when)
    {
        pose = Eye.ForScreen(pose, Aspect);
        float apart = new Vector2(foe.Feet.X - hero.Feet.X, foe.Feet.Z - hero.Feet.Z).Length(); int band = apart < 1.5f ? 0 : apart < 2.5f ? 1 : apart < 4 ? 2 : 3; var eye = pose.Eye;
        var sight = Vector3.Normalize(pose.Target - eye);
        if (_was is { } was && _way is { } way && Vector3.Distance(was, eye) < 1) { float spin = MathF.Acos(Math.Clamp(Vector3.Dot(sight, way), -1, 1)) * 60; _spins.Add(spin); _jolt = MathF.Max(_jolt, MathF.Abs(spin - _turned)); if (Trace && MathF.Abs(spin - _turned) > 5) Console.WriteLine($"   {when} jolt {_turned:0.0} to {spin:0.0} hero {hero.Doing} {hero.Motion?.Name} {hero.Feet:0.0} foe {foe.Id} {foe.Doing} {foe.Motion?.Name} apart {apart:0.0} eye {was:0.00} to {eye:0.00}"); _turned = spin; } (_was, _way) = (eye, sight);
        bool head = Hidden(eye, foe.Joint(Rig.Head).Position + Vector3.UnitY * .08f, hero), chest = Hidden(eye, foe.Joint(Rig.Chest).Position, hero), hand = Hidden(eye, foe.Joint(Rig.HandR).Position, hero);
        _ticks[band]++; if (head) _hidden[band, 0]++; if (chest) _hidden[band, 1]++; if (hand) _hidden[band, 2]++; if (head && chest || chest && hand || head && hand) _hidden[band, 3]++;
        // Both should be well inside the picture.
        if (!Inside(pose, foe.Middle, .92f) || !Inside(pose, hero.Middle, .96f)) { _out++; if (Trace && _out % 20 == 1) Console.WriteLine($"   {when} off picture: {(Inside(pose, foe.Middle, .92f) ? "" : "foe ")}{(Inside(pose, hero.Middle, .96f) ? "" : "knight ")}{(hero.Target == foe ? "locked " : "")}apart {apart:0.0} hero {hero.Doing} {hero.Motion?.Name} {hero.Feet:0.0} foe {foe.Id} {foe.Doing} {foe.Motion?.Name} {foe.Feet:0.0} eye {eye:0.0} reach {Vector3.Distance(eye, hero.Joint(Rig.Head).Position):0.0}"); } if (Vector3.Distance(eye, hero.Joint(Rig.Head).Position) is < 1.3f and var gap) { _crowded++; if (gap < .6f) { _choked++; if (Trace && _choked % 10 == 1) Console.WriteLine($"   {when} choked: reach {gap:0.00} hero {hero.Doing} {hero.Feet:0.0} foe {foe.Id} {foe.Feet:0.0} eye {eye:0.0} {(hero.Target == foe ? "locked" : "")}"); } }
        // Stone, wood or a pew between the camera and one of the two.
        bool Behind(Vector3 at) => Clash.Wall(level, eye, eye, at, out _, out _, out _); bool walled = Behind(foe.Joint(Rig.Head).Position) && Behind(foe.Joint(Rig.Chest).Position), lost = Behind(hero.Joint(Rig.Chest).Position); if (walled) _walled++; if (lost) _lost++;
        if (Trace && (walled || lost)) Console.WriteLine($"   {when} behind something: {(walled ? "foe " : "")}{(lost ? "knight " : "")}apart {apart:0.0} hero {hero.Feet:0.0} foe {foe.Id} {foe.Feet:0.0} eye {eye:0.0}");
        if (Trace && head && chest) Console.WriteLine($"   {when} apart {apart:0.0} eye {Vector3.Transform(eye - hero.Feet, Turn.Yaw(-MathF.Atan2(foe.Feet.X - hero.Feet.X, foe.Feet.Z - hero.Feet.Z))):0.0} he {hero.Doing} {hero.Motion?.Name} foe {foe.Doing} {foe.Motion?.Name}");
    }
    private static readonly (int A, int B, float Radius)[] Body = [(Rig.Hips, Rig.Belly, .20f), (Rig.Belly, Rig.Neck, .25f), (Rig.Neck, Rig.Head, .15f), (Rig.ArmL, Rig.ForeL, .10f), (Rig.ForeL, Rig.HandL, .09f), (Rig.ArmR, Rig.ForeR, .10f), (Rig.ForeR, Rig.HandR, .09f), (Rig.ThighL, Rig.ShinL, .13f), (Rig.ThighR, Rig.ShinR, .13f)];
    private static bool Hidden(Vector3 eye, Vector3 at, Fighter hero)
    {
        foreach (var (a, b, radius) in Body) { Vector3 p = hero.Joint(a).Position, q = hero.Joint(b).Position; if (b == Rig.Head) q += Vector3.Normalize(q - p) * .10f; if (Clash.Closest(eye, at, p, q, out _, out _) < radius) return true; }
        var shield = hero.Joint(Rig.HandL).Position; return Clash.Closest(eye, at, shield, shield, out _, out _) < .26f;
    }
    private static bool Inside(CameraPose pose, Vector3 at, float edge) { var seen = Vector4.Transform(new Vector4(at, 1), pose.ViewProjection(Aspect, .05f, 900)); return seen.W > 0 && MathF.Abs(seen.X / seen.W) < edge && MathF.Abs(seen.Y / seen.W) < edge; }
    public override string ToString()
    {
        int all = Math.Max(1, _ticks.Sum()); _spins.Sort(); string Band(int b, string n) => _ticks[b] == 0 ? "" : $"{n} {100f * _ticks[b] / all,3:0}%: {100f * _hidden[b, 0] / _ticks[b],3:0}/{100f * _hidden[b, 1] / _ticks[b],3:0}/{100f * _hidden[b, 2] / _ticks[b],3:0}  "; float Of(int k) => 100f * Enumerable.Range(0, 4).Sum(b => _hidden[b, k]) / all;
        return $"hidden head {Of(0),3:0}% chest {Of(1),3:0}% hand {Of(2),3:0}% two of them {Of(3),3:0}% | {Band(0, "<1.5")}{Band(1, "<2.5")}{Band(2, "<4")}{Band(3, ">4")}| off picture {100f * _out / all:0.0}% crowded {100f * _crowded / all:0.0}% (choked {100f * _choked / all:0.0}%) behind stone {100f * _walled / all:0.0}%, the knight {100f * _lost / all:0.0}% | turns {_spins.DefaultIfEmpty().Average():0.00} rad/s, 95 in 100 under {(_spins.Count > 0 ? _spins[(int)(_spins.Count * .95f)] : 0):0.0}, most {(_spins.Count > 0 ? _spins[^1] : 0):0.0}, jolt {_jolt:0.0}";
    }
}

/// <summary>Plain ground with a wall around it.</summary>
sealed class Pen : Place
{
    public override void Lay(Level level) { level.Box(-9, 9, -1, 0, -9, 9); level.Box(-10, -9, 0, 6, -10, 10); level.Box(9, 10, 0, 6, -10, 10); level.Box(-10, 10, 0, 6, -10, -9); level.Box(-10, 10, 0, 6, 9, 10); }
    public override void Draw(Scene scene, World world, in Sight sight) { }
}
