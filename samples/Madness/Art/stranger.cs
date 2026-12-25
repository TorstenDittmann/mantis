#!/usr/bin/env dotnet
// Play the game like somebody who has never seen it, without a picture, and report where such a person gets stuck, does not know what to do, dies, and how far back that throws him.
// Usage: dotnet run -c Release samples/Madness/Art/stranger.cs -- [CHAPTER[:BEAT]] ... [--runs N] [--seed FIRST] [--minutes N] [--out FILE.md] [--say]
// The same seed plays the same game again. --say writes what one stranger does and where he is.
// He reads the goal, but he does not know where it is until he sees it. He looks around, tries what he can reach, follows a friend who walks ahead, runs into walls, and presses wrong keys.
// After two and a half minutes without a clue he asks somebody, and that is written down.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Collections.Concurrent;
using System.Globalization;
using System.Numerics;
using System.Text;
using Mantis.Game;
using MantisProject;

int runs = 4, first = 1; double most = 45; string? file = null; bool say = false; var stages = new List<string>();
for (int i = 0; i < args.Length; i++)
    if (args[i] == "--runs") runs = int.Parse(args[++i]); else if (args[i] == "--seed") first = int.Parse(args[++i]); else if (args[i] == "--minutes") most = double.Parse(args[++i], CultureInfo.InvariantCulture);
    else if (args[i] == "--out") file = args[++i]; else if (args[i] == "--say") say = true; else stages.Add(args[i]);
if (stages.Count == 0) stages.AddRange(Book.All.Select(c => c.Name));
var games = new ConcurrentBag<Game>(); var clock = System.Diagnostics.Stopwatch.StartNew(); int over = 0;
Parallel.ForEach(from seed in Enumerable.Range(first, runs) from stage in stages select (stage, seed), new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, job =>
{
    var game = Play(job.stage, job.seed, most, say); games.Add(game); int n = Interlocked.Increment(ref over); lock (stages) Console.WriteLine($"{n,4}/{runs * stages.Count} {game.Name,-9} seed {game.Seed,-4} {(game.Broke != null ? "BROKE" : game.Done ? "played" : "gave up"),-8}{Time(game.Ticks)}  {game.Falls.Count} falls  {(game.Broke ?? game.Why)?.Split('\n')[0]}");
});
string report = Report([.. games.OrderBy(g => g.Number).ThenBy(g => g.Seed)], runs, first); foreach (var g in games.Where(g => g.Broke != null)) Console.WriteLine($"{g.Name} seed {g.Seed} broke after {Time(g.Ticks)}: {g.Broke}"); if (file != null) File.WriteAllText(file, report); else Console.WriteLine(report); Console.WriteLine($"{clock.Elapsed.TotalMinutes:0.0} minutes of work"); return games.Any(g => g.Broke != null) ? 1 : 0;

static string Time(double ticks) => $"{(int)(ticks / 3600)}:{(int)(ticks / 60) % 60:00}";

static Game Play(string stage, int seed, double most, bool say)
{
    var world = new World(); var journey = new Journey(world); var game = new Game { Name = stage, Seed = seed };
    try
    {
        journey.Reset(stage); game.Number = world.Chapter.Number; game.Name = world.Chapter.Name; var he = new Stranger(world, journey, game); string beat = world.Beat.Name; int here = 0, count = 0; var phase = journey.Phase; bool over = false;
        for (; game.Ticks < most * 3600; game.Ticks++)
        {
            if (journey.Phase is not (Phase.Play or Phase.Fallen or Phase.Book) || world.Chapter.Number != game.Number) { over = true; break; }
            var wish = he.Next(); world.Cues.Clear(); journey.Tick(wish); if (say) foreach (var c in world.Cues) if (c.Name == "wound") lock (game) Console.WriteLine($"{Time(game.Ticks)} wound {c.Strength:0.00} from {world.Hero.Eye - c.Direction:0.0} at {world.Hero.Feet:0.0}, life {world.Needs.Life:0.00}");
            if (journey.Phase == Phase.Fallen && phase != Phase.Fallen)
            {
                game.Falls.Add(new(beat, world.Lost ?? "asked for it", here, world.Hero.Feet, world.Goal?.Text ?? "")); he.Fell(); here = 0;
                if (++count == 9) { game.Why = $"gives up: nine falls in '{beat}' ({world.Lost})"; break; }
            }
            phase = journey.Phase; if (phase == Phase.Play) here++;
            if (world.Beat.Name != beat && phase == Phase.Play) { game.Beats.Add((beat, count)); (beat, here, count) = (world.Beat.Name, 0, 0); }
            if (he.Stuck is { } stuck) { game.Why = stuck; break; }
            if (say && game.Ticks % 120 == 0) lock (game) Console.WriteLine($"{Time(game.Ticks)} {world.Beat.Name,-9} {world.Hero.Feet,24:0.0} {he.Mind,-22} {journey.Phase} {world.Needs.Life:0.00} {world.Goal?.Text}{string.Concat(world.Beings.Where(b => b.Foe && !b.Dead).Take(3).Select(b => $" | {b.Id} {b.Feet:0.0} {b.Life:0.0}"))}");
        }
        if (over) { game.Beats.Add((beat, count)); game.Done = true; } else game.Why ??= $"not over after {most} minutes, in '{beat}' at {world.Hero.Feet:0.0}: {world.Goal?.Text}"; he.Close();
        if (!game.Done) game.Beats.Add((beat, count));
    }
    catch (Exception e) { game.Broke = e.ToString(); }
    return game;
}

static string Report(Game[] games, int runs, int first)
{
    var text = new StringBuilder(); text.Append($"# The game as a stranger plays it\n\n{runs} strangers for each chapter, seeds {first} to {first + runs - 1}. Made with `Art/stranger.cs`, which plays the same game again for the same seed: `-- CHAPTER --seed N --runs 1 --say`.\n");
    foreach (var chapter in games.GroupBy(g => (g.Number, g.Name)))
    {
        var all = chapter.ToArray(); var good = all.Where(g => g.Done).Select(g => g.Ticks).Order().ToArray(); text.Append($"\n## {chapter.Key.Number}. {chapter.Key.Name}\n\n{good.Length} of {all.Length} came to the end{(good.Length > 0 ? $", in {Time(good[0])} to {Time(good[^1])}, half of them within {Time(good[good.Length / 2])}" : "")}.\n");
        var bad = all.Where(g => !g.Done).ToArray(); if (bad.Length > 0) { text.Append("\n**Did not come to the end**\n\n"); foreach (var g in bad) text.Append($"- seed {g.Seed}, after {Time(g.Ticks)}: {(g.Broke ?? g.Why)!.Split('\n')[0]}\n"); }
        text.Append("\n| Beat | Strangers | Passed at the first try | Deaths, middle and most | A death costs, middle and most | Of what |\n|---|---|---|---|---|---|\n");
        foreach (var beat in all.SelectMany(g => g.Beats).GroupBy(b => b.Beat))
        {
            var falls = beat.Select(b => b.Falls).Order().ToArray(); var lost = all.SelectMany(g => g.Falls).Where(f => f.Beat == beat.Key).ToArray(); var cost = lost.Select(f => f.Ticks).Order().ToArray();
            text.Append($"| {beat.Key} | {falls.Length} | {falls.Count(f => f == 0) * 10.0 / falls.Length:0.0} of ten | {falls[falls.Length / 2]}, {falls[^1]} | {(cost.Length == 0 ? "" : $"{Time(cost[cost.Length / 2])}, {Time(cost[^1])}{(cost[^1] > 3600 ? " **too far**" : "")}")} | {string.Join(", ", lost.GroupBy(f => f.Why).OrderByDescending(f => f.Count()).Select(f => $"{f.Key} {f.Count()}"))} |\n");
        }
        var goals = all.SelectMany(g => g.Goals).GroupBy(g => (g.Beat, g.Text)).Select(g => (g.Key, All: g.ToArray(), Late: g.Where(x => x.Seconds > 40).ToArray())).Where(g => g.Late.Length > 0).OrderByDescending(g => g.Late.Length / (double)g.All.Length).ToArray();
        if (goals.Length > 0)
        {
            text.Append("\n| Goal that one looks for longer than 40 s | Beat | How many | Middle | Had to ask |\n|---|---|---|---|---|\n");
            foreach (var g in goals) { var seconds = g.All.Select(x => x.Seconds).Order().ToArray(); text.Append($"| {g.Key.Text} | {g.Key.Beat} | {g.Late.Length} of {g.All.Length} | {seconds[seconds.Length / 2]:0} s | {g.All.Count(x => x.Asked)} |\n"); }
        }
        var stuck = all.SelectMany(g => g.Snags.Select(s => (g.Seed, Snag: s))).GroupBy(s => (s.Snag.Beat, s.Snag.What, X: MathF.Round(s.Snag.At.X / 3), Z: MathF.Round(s.Snag.At.Z / 3))).OrderByDescending(s => s.Count()).ToArray();
        if (stuck.Length > 0) { text.Append("\n**Places**\n\n"); foreach (var s in stuck.Take(16)) text.Append($"- {s.Key.What} in '{s.Key.Beat}' at {s.First().Snag.At:0.0}, {s.Count()} times (seeds {string.Join(", ", s.Select(x => x.Seed).Distinct().Take(6))}). {s.First().Snag.Goal}\n"); }
    }
    return text.ToString();
}

/// <summary>What became of one game.</summary>
internal sealed class Game
{
    public string Name = ""; public int Number, Seed, Ticks; public bool Done; public string? Why, Broke;
    public readonly List<(string Beat, int Falls)> Beats = []; public readonly List<Fall> Falls = []; public readonly List<Sought> Goals = []; public readonly List<Snag> Snags = [];
}
internal sealed record Fall(string Beat, string Why, int Ticks, Vector3 At, string Goal);
internal sealed record Sought(string Beat, string Text, float Seconds, bool Asked);
internal sealed record Snag(string Beat, string What, Vector3 At, string Goal);

/// <summary>Somebody who sits down before this game for the first time.</summary>
internal sealed class Stranger
{
    private readonly World _world; private readonly Journey _journey; private readonly Game _game; private readonly Random _random;
    // How this person is: how long a reaction takes in ticks, how much the hand shakes, how curious, how restless.
    private readonly int _slow; private readonly double _shakes, _curious, _clumsy;
    private readonly PlayerCommand[] _late = new PlayerCommand[64]; private int _tick; private double _swayX, _swayY;
    /// <summary>Why this game cannot go on, or null.</summary>
    public string? Stuck { get; private set; }
    /// <summary>What he does right now, for whoever watches.</summary>
    public string Mind { get; private set; } = "";

    public Stranger(World world, Journey journey, Game game)
    {
        (_world, _journey, _game, _random) = (world, journey, game, new(game.Seed * 7919 + game.Number)); _slow = 18 + _random.Next(19); _shakes = .4 + 1.2 * _random.NextDouble(); _curious = .25 + .6 * _random.NextDouble(); _clumsy = .3 + 1.2 * _random.NextDouble(); Fencer.Skill = .12f + .33f * (float)_random.NextDouble();
    }

    public PlayerCommand Next()
    {
        _tick++; if (_journey.Phase != Phase.Play) { _late.AsSpan().Clear(); _again = true; return _journey.Guide(); } if (_again) { _again = false; _wayYaw = _first = _world.Hero.Yaw; _begun = _tick; _until = _tick + 60; }
        var world = _world; var goal = world.Goal; _lastAt = world.Hero.Feet; foreach (var cue in world.Cues) if (cue.Name == "mist" && cue.Strength > .6f) { if (_tick - _dreaded > 300) _until = 0; (_dread, _dreaded) = (cue.At, _tick); } Learn(goal); PlayerCommand wish;
        // Nobody explores while something wants to eat him, nor in a plane.
        bool walks = world.Role is Walk and not Homeward && goal is not null, danger = world.Beings.Any(b => b.Foe && !b.Dead && world.Hero.Flat(b.Feet) < 30 && world.Level.Sees(world.Hero.Eye, b.Head)) || world.Beings.Any(b => b is Person { Down: true }) || world.Arms.Bleeding > 0;
        if (!walks || danger) { _still = 0; Mind = danger ? "in danger" : world.Role.GetType().Name; _known |= danger && _known; wish = world.Role is Walk and not Homeward or Flee ? Late(world.Role.Guide(world)) : Learn(world.Role); _snag = _tick; _snagAt = world.Hero.Feet; if (walks) _lost = true; }
        else if (_still > 0) { _still--; Mind = "stands"; wish = Look(_wayYaw + .9 * Math.Sin(_tick * .02), .1 * Math.Sin(_tick * .013)); _snag = _tick; }
        else if (_touch != null) wish = Touch();
        else if (goal!.At is not { }) { Mind = "does as told"; wish = Late(world.Role.Guide(world)); if (wish == default && _random.NextDouble() < .7) wish = Look(_wayYaw + .7 * Math.Sin(_tick * .015), 0); _snag = _tick; }
        else if (_known) wish = Go(goal);
        else wish = Explore(goal);
        return Fumble(wish);
    }

    // ---- The hand

    // Eyes follow quickly, and buttons come a third to two thirds of a second after the reason for them.
    private PlayerCommand Late(PlayerCommand now)
    {
        _late[_tick & 63] = now; var then = _late[(_tick - _slow) & 63]; var step = _late[(_tick - _slow / 2) & 63]; var eye = _late[(_tick - 7) & 63];
        return new(step.MoveX, step.MoveY, eye.AbsoluteLook ? eye.LookX : eye.LookX * .4, eye.AbsoluteLook ? eye.LookY : eye.LookY * .4, step.Lean, then.Held, then.Pressed, then.Released, eye.AbsoluteLook);
    }

    // At a wheel, an oar or in another body he feels what his own hand does. But the first seconds he only tries what the keys do, and whenever something new happens he needs a moment.
    private readonly HashSet<Type> _knows = []; private Role? _role; private int _tries, _startled; private string? _told; private PlayerCommand _last;
    private PlayerCommand Learn(Role role)
    {
        var wish = role.Guide(_world); if (role != _role) { _role = role; _startled = _slow; if (_knows.Add(role.GetType())) _tries = 150 + _random.Next(400); }
        if (_world.Goal?.Text != _told) { _told = _world.Goal?.Text; _startled = _slow + _random.Next(50); } if (_world.Cues.Any(c => c.Name is "wound" or "alarm" or "blast")) _startled = _slow;
        if (_startled > 0) { _startled--; return _last with { LookX = 0, LookY = 0, Pressed = 0 }; }
        if (_tries > 0) { _tries--; if (_tick / 40 % 3 == 0) wish = _tick % 40 != 0 ? _last with { Pressed = 0 } : new(_random.Next(3) - 1, _random.Next(3) - 1, (_random.NextDouble() - .5) * .02, (_random.NextDouble() - .5) * .01, Held: (PlayerButtons)(1 << _random.Next(8))); }
        return _last = wish;
    }

    // The hand is never quite still, and now and then a finger lands on the wrong key.
    private PlayerCommand Fumble(PlayerCommand c)
    {
        _swayX = _swayX * .93 + (_random.NextDouble() - .5) * .0022 * _shakes; _swayY = _swayY * .93 + (_random.NextDouble() - .5) * .0014 * _shakes; if (!c.AbsoluteLook) c = c with { LookX = c.LookX + _swayX, LookY = c.LookY + _swayY };
        if (_random.NextDouble() < _clumsy / 1500) { PlayerButtons[] wrong = [PlayerButtons.Jump, PlayerButtons.Jump, PlayerButtons.Crouch, PlayerButtons.Use, PlayerButtons.Reload, PlayerButtons.Fire, PlayerButtons.Fire, PlayerButtons.Vault, PlayerButtons.Interact, PlayerButtons.Inventory]; var key = wrong[_random.Next(wrong.Length)]; if (key == PlayerButtons.Use) _dark = _tick + 90; c = c with { Pressed = c.Pressed | key, Held = c.Held | key }; }
        // Whoever has put out his light by mistake or bowed down puts that right a moment later.
        if (_dark > 0 && _tick > _dark) { _dark = 0; if (!_world.Hero.Lit) c = c with { Pressed = c.Pressed | PlayerButtons.Use }; }
        if (_world.Role is Walk && _world.Hero.Crouched && _world.Goal?.Text.StartsWith("Crawl") != true && Vector3.Distance(_crawled, _world.Hero.Feet) > 8 && _tick % 240 == 0 && Hero.Fits(_world, Posture.Stand, _world.Hero.Feet)) c = c with { Pressed = c.Pressed | PlayerButtons.Crouch };
        return c with { MoveX = Math.Clamp(c.MoveX, -1, 1), MoveY = Math.Clamp(c.MoveY, -1, 1) };
    }
    private int _dark; private bool _again = true; private Vector3 _crawled = new(1e9f, 0, 0), _dread; private int _dreaded = -9999; private double _first; private int _begun;
    // Where it went badly before. Nobody runs into the same thing gladly.
    private readonly List<Vector3> _deaths = []; private Vector3 _lastAt;

    private PlayerCommand Look(double yaw, double pitch) { double turn = yaw - _world.Hero.Yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; return new(LookX: Math.Clamp(turn * .09, -.075, .075), LookY: Math.Clamp((pitch - _world.Hero.Pitch) * .08, -.04, .04)); }
    private PlayerCommand Toward(Vector3 at) { var way = at - _world.Hero.Eye; return Look(Math.Atan2(way.X, -way.Z), Math.Atan2(way.Y, Math.Sqrt(way.X * way.X + way.Z * way.Z))); }
    private double Off(Vector3 at) { var way = at - _world.Hero.Eye; double turn = Math.Atan2(way.X, -way.Z) - _world.Hero.Yaw; return Math.Abs(turn - Math.Round(turn / Math.Tau) * Math.Tau); }

    // ---- What he knows

    private string? _text, _beat; private Vector3? _at; private bool _known, _asked, _lost; private int _since, _still; private readonly HashSet<string> _touched = [];
    private void Learn(Goal? goal)
    {
        if (_beat != _world.Beat.Name) { Tell(); (_beat, _text) = (_world.Beat.Name, null); _touched.Clear(); _wayYaw = _world.Hero.Yaw; }
        if (goal?.Text != _text || goal?.At is { } now && _at is { } old && Vector3.Distance(now, old) > 12 && !_known)
        {
            // He reads, and looks around before he goes.
            Tell(); (_text, _at, _known, _asked, _lost, _since) = (goal?.Text, goal?.At, false, false, false, 0); _way = []; _wayAt = _goes = _held = 0; _shut = false; if (goal != null && _world.Role is Walk) _still = 20 + _random.Next(70); if (_random.NextDouble() < .02 * _clumsy) _still += 1500 + _random.Next(2400);
        }
        if (goal?.At is { } at) _at = at; if (goal?.At == null || _known || _world.Role is not Walk or Homeward) return; _since++;
        if (_tick % 12 != 0) return; var hero = _world.Hero;
        // He sees it, or in the open the tent or the house that it is in, or he stands in it, or somebody who knows the way stands there.
        var shown = goal.Handle != null ? at0() : at0() + new Vector3(0, 1.2f, 0); float far = Vector3.Distance(hero.Eye, shown), sight = MathF.Min(_world.Air.Deep > .5f ? 26 : 140, Gale.Sight(_world, hero.Eye) * 1.3f);
        if (hero.Flat(at0()) < 2.5f && MathF.Abs(hero.Feet.Y - at0().Y) < 3 || far < sight && Off(shown) < .75 && _world.Level.Sees(hero.Eye, hero.Eye + (shown - hero.Eye) * MathF.Max(0, 1 - (_world.Air.Deep > .5f ? .35f : MathF.Min(7, far * .3f)) / far))) _known = true;
        else if (Been(goal.At!.Value)) _known = true; // He has been there before.
        else if (_since > 9000) { _known = _asked = true; Note("does not find the way"); }
        Vector3 at0() => goal.At!.Value;
    }
    private bool Been(Vector3 at) { foreach (var c in _crumbs) if (Vector3.Distance(c, at) < 3) return true; return false; }
    private void Tell() { if (_text != null && _at != null && _since > 0) _game.Goals.Add(new(_beat!, _text, _since / 60f, _asked)); _at = null; _since = 0; }
    public void Close() => Tell();
    /// <summary>He comes back at the start of the beat, and remembers what he has seen.</summary>
    public void Fell() { _deaths.Add(_lastAt); bool known = _known; Tell(); _text = _world.Goal?.Text; _known = known; _crumbs.Clear(); _touch = null; _still = 0; _snag = _tick; _goes = 0; _way = []; _wayAt = 0; _seen.Clear(); }
    private void Note(string what) => _game.Snags.Add(new(_world.Beat.Name, what, _world.Hero.Feet, _world.Goal?.Text ?? ""));

    // ---- Curiosity

    private Handle? _touch; private int _touches; private double _wayYaw; private int _until; private readonly Dictionary<(int, int, int), int> _seen = []; private bool _runs; private int _against;
    private static (int, int, int) Cell(Vector3 at) => ((int)MathF.Floor(at.X / 2.5f), (int)MathF.Floor(at.Y / 3 + .3f), (int)MathF.Floor(at.Z / 2.5f));

    private PlayerCommand Explore(Goal goal)
    {
        var hero = _world.Hero; Mind = "explores"; _lost = true; Crumb(); if (_tick % 15 == 0) { var c = Cell(hero.Feet); _seen[c] = _seen.GetValueOrDefault(c) + 1; }
        if (_tick % 30 == 0 && _random.NextDouble() < _curious && Something() is { } thing) { _touch = thing; _touches = 0; _way = []; return default; }
        if (_random.NextDouble() < .0004) { _still = 60 + _random.Next(500); return default; }
        // Somebody has shown him the way, or he has read it: he goes there for a while, as well as he has understood it.
        var clue = _journey.Hints.Clue; if (clue.Given > _heard) { _heard = clue.Given; _wayYaw = Math.Atan2(clue.Toward.X - hero.Feet.X, -(clue.Toward.Z - hero.Feet.Z)) + (_random.NextDouble() - .5) * .7; _until = _tick + 420 + _random.Next(300); _against = 0; } else if (clue.Given < _heard) _heard = clue.Given;
        // Whoever walks ahead knows more than he does.
        if (_world.Beings.OfType<Person>().Where(p => !p.Down && !p.Dead && p.Speed > .8f && hero.Flat(p.Feet) is > 2.5f and < 22 && Vector3.Dot(p.Feet - hero.Feet, hero.Forward) > 0 && _world.Level.Sees(hero.Eye, p.Head)).MinBy(p => hero.Flat(p.Feet)) is { } friend) { Mind = "follows " + friend.Id; _until = 0; var at = Toward(friend.Head); _wayYaw = hero.Yaw; return at with { MoveY = 1, Held = hero.Flat(friend.Feet) > 7 ? PlayerButtons.Sprint : 0 }; }
        bool blocked = hero.Speed < .35f; _against = blocked ? _against + 1 : 0; if (_tick > _until || _against > 45) { bool leaps = _against > 45 && _random.NextDouble() < .4; bool flees = _tick - _dreaded < 90 && _against < 45; Choose(); if (flees) (_wayYaw, _runs, _until) = (Math.Atan2(hero.Feet.X - _dread.X, -(hero.Feet.Z - _dread.Z)) + (_random.NextDouble() - .5) * .8, true, _tick + 200); if (_tick - _dreaded < 90) _still = 0; if (leaps) { _against = 0; return Look(_wayYaw, 0) with { MoveY = 1, Pressed = PlayerButtons.Jump, Held = PlayerButtons.Jump }; } _against = 0; }
        if (Snagged(1500)) { Note("gets stuck while he explores"); (_known, _asked) = (true, true); }
        // The edge of something: most people stop.
        if (_tick % 6 == 0 && !_reckless && !Ground(_wayYaw, 1.1f)) { _until = 0; return Look(_wayYaw, -.5) with { MoveY = hero.Speed > 1 ? -1 : 0 }; }
        var look = Look(_wayYaw, .12 * Math.Sin(_tick * .011)); return look with { MoveY = Math.Abs(look.LookX) > .05 ? .3 : 1, Held = _runs ? PlayerButtons.Sprint : 0 };
    }
    private bool _reckless; private int _heard;
    private bool Ground(double yaw, float far) { var hero = _world.Hero; if (!hero.Grounded) return true; var at = hero.Feet + new Vector3((float)Math.Sin(yaw), 0, -(float)Math.Cos(yaw)) * far; return _world.Level.Floor(at, 1.2f, 2.6f) != at; }

    // The most open way that he has not been, and rather ahead than back. At first he trusts that the game has turned him the right way. Over open land he goes to where something stands.
    private void Choose()
    {
        var hero = _world.Hero; double best = double.MinValue; double turn0 = _wayYaw; _reckless = _random.NextDouble() < .03 * _clumsy; _runs = _random.NextDouble() < .35; _until = _tick + (_world.Air.Deep > .5f ? 70 + _random.Next(170) : 150 + _random.Next(450));
        // Over open land a tent draws him, and between walls the gap.
        var from = hero.Feet + new Vector3(0, .8f, 0); var eye = from + new Vector3(0, 1.4f, 0); Span<bool> shut = stackalloc bool[20]; int stands = 0; for (int i = 0; i < 20; i++) if (shut[i] = !_world.Level.Sees(eye, eye + Way(i) * 110)) stands++;
        for (int i = 0; i < 20; i++)
        {
            double yaw = turn0 + i * Math.Tau / 20; var way = Way(i); float open = 22; while (open > .6f && !_world.Level.Sees(from, from + way * open)) open *= .8f; if (open < 1 && !_reckless || !_reckless && !Ground(yaw, 1.4f)) continue;
            double fresh = 0; for (float d = 2.5f; d <= 10 && d < open; d += 2.5f) fresh += 1.0 / (1 + _seen.GetValueOrDefault(Cell(hero.Feet + way * d))); bool draws = open >= 21 && stands is > 0 and < 20 && shut[i] == stands < 10;
            double worth = open / 22 + (draws ? 1.1 : 0) + .55 * fresh + (_world.Air.Deep > .5f ? .5 : 1) * Math.Cos(yaw - hero.Yaw) + 1.3 * Math.Exp(-(_tick - _begun) / 900.0) * Math.Cos(yaw - _first) + .8 * _random.NextDouble(); if (_deaths.Any(d => Vector3.Distance(d, hero.Feet) < 25 && Vector3.Dot(Vector3.Normalize(d - hero.Feet + new Vector3(.01f, 0, 0)), way) > .5f)) worth -= 1.5; if (_tick - _dreaded < 300 && Vector3.Distance(_dread, hero.Feet) < 45) worth -= 1.5 * Vector3.Dot(Vector3.Normalize(_dread - hero.Feet + new Vector3(.01f, 0, 0)), way); if (worth > best) (best, _wayYaw) = (worth, yaw);
        }
        Vector3 Way(int i) { double yaw = turn0 + i * Math.Tau / 20; return new((float)Math.Sin(yaw), 0, -(float)Math.Cos(yaw)); }
    }

    // Something to touch that he sees and has not tried.
    private Handle? Something()
    {
        var hero = _world.Hero; return _world.Level.Handles.Where(h => h.Open(_world) && !_touched.Contains(h.Id) && Vector3.Distance(h.At, hero.Eye) < 9 && Off(h.At) < 1.1 && _world.Level.Sees(hero.Eye, hero.Eye + (h.At - hero.Eye) * .9f)).MinBy(h => Vector3.Distance(h.At, hero.Eye));
    }
    private PlayerCommand Touch()
    {
        var hero = _world.Hero; var it = _touch!; Mind = "touches " + it.Id; Crumb(); if (++_touches > 420 + it.Hold * 60 || !it.Open(_world)) { _touched.Add(it.Id); _touch = null; _snag = _tick; return default; }
        float far = Vector3.Distance(it.At, hero.Eye); var look = Toward(it.At); bool on = (_world.Role as Walk)?.Aimed == it; if (on || far < it.Reach * .7f) return look with { Held = PlayerButtons.Interact, Pressed = on && _tick % 25 == 0 ? PlayerButtons.Interact : 0, MoveY = on ? 0 : _tick % 80 > 50 ? .4 : 0 };
        return look with { LookY = hero.Flat(it.At) > 3 ? Look(0, 0).LookY : look.LookY, MoveY = Math.Abs(look.LookX) > .05 ? .2 : .8 };
    }

    // ---- Going where he wants to go

    private Vector3[] _way = []; private int _wayAt, _held; private readonly List<Vector3> _crumbs = []; private int _snag; private Vector3 _snagAt;
    private void Crumb() { if (_world.Hero.Grounded && (_crumbs.Count == 0 || Vector3.Distance(_crumbs[^1], _world.Hero.Feet) > 1.5f)) _crumbs.Add(_world.Hero.Feet); if (_crumbs.Count > 4000) _crumbs.RemoveRange(0, 1000); }
    private bool Snagged(int ticks) { if (Vector3.Distance(_snagAt, _world.Hero.Feet) > 1.6f) (_snagAt, _snag) = (_world.Hero.Feet, _tick); if (_tick - _snag < ticks) return false; _snag = _tick; return true; }

    private PlayerCommand Go(Goal goal)
    {
        var hero = _world.Hero; Crumb(); var level = _world.Level; var handle = goal.Handle is { } id ? level.Handle(id) : null; var end = handle?.At ?? goal.At!.Value;
        if (_tick % 60 == 0 && _random.NextDouble() < _curious * .12 && Something() is { } thing && thing != handle) { _touch = thing; _touches = 0; return default; }
        if (handle == null && goal.Handle != null || !_lost) { Mind = "goes"; if (Snagged(3600)) { Note("stands and nothing happens"); if (++_held > 2) Stuck = $"stuck in '{_world.Beat.Name}' at {hero.Feet:0.0}: {goal.Text}"; _lost = true; } return Late(_world.Role.Guide(_world)); }
        Mind = "goes there"; if (++_goes > 10800) { _goes = 0; Trapped(goal); return default; } if (handle != null && Vector3.Distance(handle.At, hero.Eye) < handle.Reach * .75f && _tick % 600 < 540) { bool on = (_world.Role as Walk)?.Aimed == handle; if (Snagged(2400)) Trapped(goal); return Toward(handle.At) with { Held = PlayerButtons.Interact, Pressed = on && _tick % 25 == 0 ? PlayerButtons.Interact : 0, MoveY = on ? 0 : _tick % 90 > 60 ? hero.Flat(handle.At) < .7f ? -.7 : .5 : 0 }; }
        if (handle == null && hero.Flat(end) < .5f && MathF.Abs(hero.Feet.Y - end.Y) < 2) { if (Snagged(3000)) Trapped(goal); return Look(_wayYaw + .6 * Math.Sin(_tick * .015), 0); }
        // Where the search finds no way he goes back the way he came, to the place that was nearest to it, and else by the points that the chapter knows.
        if (_tick >= _wayAt)
        {
            float close = handle != null ? MathF.Max(1, handle.Reach * .6f) : .4f; _step = 0; _way = _shut && goal.Way != null ? [] : Paths.Find(level, hero.Feet, end, close, handle != null, 20000);
            if (_shut && goal.Way is { Length: > 0 } all) { var ways = all[Math.Min(all.Length - 1, Next(all, hero))..]; if (hero.Flat(ways[0]) < 2) _way = [.. ways, end]; else { _way = Paths.Find(level, hero.Feet, ways[0], .8f, false, 9000); if (_way.Length == 0) _way = Paths.Find(level, hero.Feet, ways[0], 2.6f, false, 9000); if (_way.Length > 0) _way = [.. _way, .. ways, end]; } }
            if (_way.Length == 0 && goal.Way is { } way) for (int i = way.Length - 1; i >= 0 && _way.Length == 0; i--) if (hero.Flat(way[i]) > 1.2f) { _way = Paths.Find(level, hero.Feet, way[i], .8f, false, 9000); if (_way.Length == 0 && hero.Flat(way[i]) > 3) _way = Paths.Find(level, hero.Feet, way[i], 2.6f, false, 9000); if (_way.Length > 0) _way = [.. _way, .. way[i..]]; }
            // No way for somebody who stands: then through the low hole that he sees before him.
            if (_way.Length == 0 && goal.Way is { } low) { int near = 0; for (int i = 0; i < low.Length; i++) if (hero.Flat(low[i]) < hero.Flat(low[near])) near = i; if (near < low.Length - 1 && hero.Flat(low[near + 1]) < Vector3.Distance(low[near], low[near + 1])) near++; _way = hero.Flat(low[near]) > 7 ? Back(low[0]) : [.. low[near..], end]; }
            if (_way.Length == 0 && goal.Way is null or { Length: 0 }) _way = Back(end);
            _vain = _way.Length == 0 ? Math.Min(_vain + 1, 5) : 0; _wayAt = _tick + (_way.Length == 0 ? 240 << _vain : 600 + 30 * _way.Length);
        }
        while (_step < _way.Length && hero.Flat(_way[_step]) < .5f) { _step++; if (_step == _way.Length) _wayAt = Math.Min(_wayAt, _tick + 10); }
        var at = _step < _way.Length ? _way[_step] : end; if (Snagged(2400)) Trapped(goal); bool pushed = _tick - _snag > 100; var look = Toward(at with { Y = hero.Eye.Y }); double turn = Math.Abs(look.LookX);
        bool Clear(float high) => level.Sees(hero.Feet + new Vector3(0, high, 0), hero.Feet + new Vector3(0, high, 0) + hero.Forward with { Y = 0 } * 1.3f);
        bool crawls = !hero.Crouched && (goal.Text.StartsWith("Crawl") && _goes > _slow * 3 || pushed && Clear(.5f) && !Clear(1.45f)); if (crawls) _crawled = hero.Feet; if (goal.Text.StartsWith("Crawl") && hero.Crouched) _crawled = hero.Feet; if (crawls && _tick % 40 == 0) return look with { Pressed = PlayerButtons.Crouch, Held = PlayerButtons.Crouch };
        return look with { MoveY = turn > .055 ? .25 : 1, MoveX = pushed ? (_tick / 70 % 2 == 0 ? .8 : -.8) : 0, Held = hero.Flat(end) > 12 && !pushed ? PlayerButtons.Sprint : 0, Pressed = pushed && _tick % 60 == 0 ? PlayerButtons.Jump : pushed && _tick % 400 == 30 ? PlayerButtons.Crouch : 0 };
    }
    // The point of the way that lies before him. Whoever is halfway does not begin at the first one again.
    private static int Next(Vector3[] way, Hero hero) { int near = 0; for (int i = 0; i < way.Length; i++) if (hero.Flat(way[i]) < hero.Flat(way[near])) near = i; return near + (near < way.Length - 1 && hero.Flat(way[near + 1]) < Vector3.Distance(way[near], way[near + 1]) ? 1 : 0); }
    private int _step, _vain; private bool _shut; // Bars are thinner than what the search sees: where it led him against them he tries the other way.

    // Along his own steps, with the short cuts between them, to the one that is nearest to where he wants to be.
    private Vector3[] Back(Vector3 end)
    {
        if (_crumbs.Count < 3) return []; var hero = _world.Hero; float Off(Vector3 a, Vector3 b) { var d = a - b; d.Y *= 3; return d.Length(); } int to = 0, from = 0; for (int i = 0; i < _crumbs.Count; i++) { if (Off(_crumbs[i], end) < Off(_crumbs[to], end)) to = i; if (Off(_crumbs[i], hero.Feet) <= Off(_crumbs[from], hero.Feet)) from = i; }
        if (Off(_crumbs[to], end) > Off(hero.Feet, end) - 1.5f) return []; var near = new Dictionary<(int, int), List<int>>(); (int, int) Box(Vector3 v) => ((int)MathF.Floor(v.X / 2), (int)MathF.Floor(v.Z / 2)); for (int i = 0; i < _crumbs.Count; i++) { if (!near.TryGetValue(Box(_crumbs[i]), out var list)) near[Box(_crumbs[i])] = list = []; list.Add(i); }
        var came = new Dictionary<int, int> { [from] = from }; var next = new Queue<int>(); next.Enqueue(from);
        while (next.TryDequeue(out int k) && k != to)
        {
            void Try(int n) { if (n >= 0 && n < _crumbs.Count && came.TryAdd(n, k)) next.Enqueue(n); } var (x, z) = Box(_crumbs[k]); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (near.TryGetValue((x + i, z + j), out var list)) foreach (int n in list) if (Off(_crumbs[n], _crumbs[k]) < 2 && !came.ContainsKey(n) && Paths.Open(_world.Level, _crumbs[k], _crumbs[n])) Try(n);
            if (Off(_crumbs[Math.Max(0, k - 1)], _crumbs[k]) < 4) Try(k - 1);
        }
        if (!came.ContainsKey(to)) return []; var way = new List<Vector3>(); for (int k = to; k != from; k = came[k]) way.Add(_crumbs[k]); way.Reverse(); return [.. way];
    }
    private int _goes;

    // Forty seconds in one place, though he knows where to go. First he goes back the way he came, then he begins the beat again.
    private void Trapped(Goal goal)
    {
        var hero = _world.Hero; _shut = !_shut; if (++_held == 1) { _way = Back(goal.At!.Value); _step = 0; _wayAt = _tick + 1500; if (_way.Length > 0) return; }
        Note(goal.Handle != null && _world.Level.Handle(goal.Handle) is { } h && Vector3.Distance(h.At, hero.Eye) < h.Reach + 1 ? "stands before it and cannot do it" : "cannot get away"); if (_held < 4) { _journey.Again(); return; }
        Stuck = $"stuck in '{_world.Beat.Name}' at {hero.Feet:0.0}: {goal.Text}";
    }
}
