// Let bots fight hundreds of test fights and print who wins, how long it takes and which blows decide it.
// Usage: dotnet run samples/Oathbreaker/Art/fight/bout.cs -- [--foe knight] [--fights 200] [--skill 0.2,0.5,0.8] [--mirror 0.5] [--tell SEED] [--pops 30 [--watch seed:tick:foe]]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Globalization;
using System.Numerics;
using MantisProject;

string Option(string name, string fallback) => args.SkipWhile(a => a != "--" + name).Skip(1).FirstOrDefault() ?? fallback;
float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);
string foe = Option("foe", "knight"); int fights = int.Parse(Option("fights", "200")); float mirror = Number(Option("mirror", ".5"));

if (Option("tell", "") is { Length: > 0 } seed) { Fight(Number(Option("skill", ".5").Split(',')[0]), uint.Parse(seed), Console.Out); return; }
if (Option("pops", "") is { Length: > 0 } most) { Pops(int.Parse(most)); return; }
foreach (string s in Option("skill", ".15,.35,.55,.75,.95").Split(','))
{
    var results = new Result[fights]; float skill = Number(s); Parallel.For(0, fights, i => results[i] = Fight(skill, (uint)i + 1, null));
    double Mean(Func<Result, double> f) => results.Average(f); var sorted = results.Select(r => r.Ticks / 60.0).Order().ToArray();
    Console.WriteLine($"skill {skill:0.00}: wins {Mean(r => r.Won ? 1 : 0),5:P0}  unfinished {Mean(r => r.Over ? 0 : 1),4:P0}  seconds {sorted[fights / 10]:0} / {sorted[fights / 2]:0} / {sorted[fights * 9 / 10]:0}  hits given {Mean(r => r.Given):0.0} taken {Mean(r => r.Taken):0.0}  parries {Mean(r => r.Parries):0.0}/{Mean(r => r.Parried):0.0}  blocks {Mean(r => r.Blocks):0.0}  evades {Mean(r => r.Evades):0.0}  breaks {Mean(r => r.Breaks):0.0}/{Mean(r => r.Broken):0.0}  clangs {Mean(r => r.Clangs):0.0}  flasks {Mean(r => r.Flasks):0.0}");
}

// Find movements that jump: joints whose speed changes too much within a tick, feet that slide and legs that tear.
void Pops(int most)
{
    string[] watch = Option("watch", "").Split(':');
    (int Bone, string Name, float Limit)[] joints = [(Rig.Hips, "hips", .035f), (Rig.Head, "head", .05f), (Rig.HandR, "hand.R", .11f), (Rig.HandL, "hand.L", .09f), (Rig.ForeR, "elbow.R", .11f), (Rig.ForeL, "elbow.L", .10f), (Rig.ShinL, "knee.L", .09f), (Rig.ShinR, "knee.R", .09f)];
    var found = new List<(float Size, string Text)>(); var torn = new List<(float Size, string Text)>(); var sums = new Dictionary<string, (int Count, float Worst)>();
    for (uint seed = 1; seed <= 12; seed++)
    {
        var level = new Level([new Ring()]); level.Reset(); var world = new World(level); world.Hero = new("hero", new(0, 0, 3), MathF.PI, Swordsman.Kind with { Health = 900 }); world.Foes.Add(new("foe", new(0, 0, -3), 0, Sheet.Kinds[foe]() with { Health = 900 }) { Mind = new Bot(.5f, seed * 7) });
        var bot = new Bot(.6f, seed); var was = world.Fighters.ToDictionary(f => f, f => new Vector3[Rig.Count]); var speed = world.Fighters.ToDictionary(f => f, f => new Vector3[Rig.Count]); var state = world.Fighters.ToDictionary(f => f, f => ""); var shaken = world.Fighters.ToDictionary(f => f, f => 0);
        for (int t = 0; t < 2400; t++)
        {
            world.Advance(bot.Think(world.Hero, world));
            foreach (var f in world.Fighters)
            {
                if (watch.Length == 3 && seed == uint.Parse(watch[0]) && Math.Abs(t - int.Parse(watch[1])) < 9 && f.Id == watch[2]) { string Foot(in Feet.One o) => $"{o.Why}{(o.Up ? "^" : "_")} {f.Soles.Phase:0.00} done {o.Done:0.00} left {o.Left:0.0} at {Vector3.Transform(o.At - f.Feet, Turn.Yaw(-f.Yaw)):0.00} heel {o.Heel:0.0}"; Console.WriteLine($"{t} {f.Doing} {f.At:0.0} yaw {f.Yaw:0.00} v {f.Soles.Speed:0.0} went {(f.Feet - f.Before).Length() * 60:0.0} hips {Vector3.Transform(f.Joint(Rig.Hips).Position - f.Feet, Turn.Yaw(-f.Yaw)):0.00} asked {f.Shown.Hips:0.00} L {Foot(f.Soles.Left)} R {Foot(f.Soles.Right)}"); }
                string now = $"{f.Doing} {f.Motion?.Name} {f.At:0.0}"; if (world.Cues.Any(c => (c.Who == f.Id || c.By == f.Id) && c.Name is "hit" or "clash" or "parry" or "seize" or "clang" or "reel")) shaken[f] = t; bool struck = t - shaken[f] < 14;
                for (int j = 0; j < joints.Length; j++)
                {
                    var (bone, name, limit) = joints[j]; var at = f.Joint(bone).Position; var v = at - was[f][bone]; float jump = (v - speed[f][bone]).Length() / limit; was[f][bone] = at; speed[f][bone] = v; if (t < 3 || struck || jump < 1) continue;
                    string kind = $"{name,-8} {f.Doing} {f.Motion?.Name}"; var sum = sums.GetValueOrDefault(kind); sums[kind] = (sum.Count + 1, Math.Max(sum.Worst, jump)); found.Add((jump, $"{seed}:{t,-5} {f.Id,-5} {name,-8} x{jump:0.0}  {state[f]} -> {now}"));
                }
                foreach (var (foot, sole) in new[] { (Rig.FootL, f.Soles.Left), (Rig.FootR, f.Soles.Right) })
                    if (!sole.Up && f.Doing != Doing.Dead) { float off = Vector3.Distance(f.Joint(foot).Position with { Y = 0 }, sole.At with { Y = 0 }); if (off > .16f) { string kind = $"torn leg {f.Doing} {f.Motion?.Name}"; var sum = sums.GetValueOrDefault(kind); sums[kind] = (sum.Count + 1, Math.Max(sum.Worst, off * 100)); torn.Add((off, $"{seed}:{t,-5} {f.Id,-5} leg off by {off:0.00}  {state[f]} -> {now}  {sole.Why} speed {f.Soles.Speed:0.0} other {(foot == Rig.FootL ? f.Soles.Right : f.Soles.Left).Why}/{(foot == Rig.FootL ? f.Soles.Right : f.Soles.Left).Up}")); } }
                state[f] = now;
            }
        }
    }
    foreach (var (kind, sum) in sums.OrderByDescending(s => s.Value.Worst * MathF.Sqrt(s.Value.Count)).Take(most)) Console.WriteLine($"{sum.Count,5} times, worst {sum.Worst,5:0.0}  {kind}");
    foreach (var (_, text) in torn.OrderByDescending(f => f.Size).Take(most)) Console.WriteLine(text);
    string only = Option("only", ""); foreach (var (_, text) in found.Where(f => only.Split(' ').All(w => f.Text.Contains(w))).OrderByDescending(f => f.Size).Take(only == "" ? most / 2 : most)) Console.WriteLine(text);
}

Result Fight(float skill, uint seed, TextWriter? tell)
{
    var level = new Level([new Ring()]); level.Reset(); var world = new World(level); var kind = Sheet.Kinds[foe]();
    world.Hero = new("hero", new(0, 0, 3), MathF.PI, Swordsman.Kind); world.Foes.Add(new("foe", new(0, 0, -3), 0, kind with { Flasks = 0 }) { Mind = new Bot(mirror, seed * 7 + 3) });
    var bot = new Bot(skill, seed); var r = new Result();
    for (int t = 0; t < 60 * 120; t++)
    {
        world.Advance(bot.Think(world.Hero, world));
        foreach (var cue in world.Cues)
        {
            bool mine = cue.Who == "hero";
            switch (cue.Name)
            {
                case "hit": if (mine) r.Taken++; else r.Given++; break; case "parry": if (mine) r.Parries++; else r.Parried++; break; case "clash": if (mine) r.Blocks++; break;
                case "evade": if (mine) r.Evades++; break; case "break": if (mine) r.Broken++; else r.Breaks++; break; case "clang": r.Clangs++; break; case "heal": r.Flasks++; break;
            }
            if (tell != null && cue.Name is not ("step" or "swing" or "raise")) tell.WriteLine($"{t,5} {cue.Name,-7} {cue.Who} by {cue.By}  hero {world.Hero.Health:0}/{world.Hero.Stamina:0}/{world.Hero.Stance:0} {world.Hero.Motion?.Name}  foe {world.Foes[0].Health:0}/{world.Foes[0].Stamina:0}/{world.Foes[0].Stance:0} {world.Foes[0].Motion?.Name}  apart {Vector3.Distance(world.Hero.Feet, world.Foes[0].Feet):0.00}");
        }
        r.Ticks = t; if (world.Hero.Alive && world.Foes.Any(f => f.Alive)) continue;
        r.Over = true; r.Won = world.Hero.Alive; break;
    }
    return r;
}

record struct Result { public bool Won, Over; public int Ticks, Given, Taken, Parries, Parried, Blocks, Evades, Breaks, Broken, Clangs, Flasks; }

/// <summary>A flat court of 14 by 14 metres between walls.</summary>
sealed class Ring : Place
{
    public override void Lay(Level level) { level.Box(-20, 20, -1, 0, -20, 20); level.Box(-8, -7, 0, 4, -8, 8); level.Box(7, 8, 0, 4, -8, 8); level.Box(-8, 8, 0, 4, -8, -7); level.Box(-8, 8, 0, 4, 7, 8); }
    public override void Draw(Mantis.Rendering.Scene scene, World world, in Sight sight) { }
}
