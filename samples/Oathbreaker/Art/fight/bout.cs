// Let bots fight hundreds of test fights and print who wins, how long it takes and which blows decide it.
// Usage: dotnet run samples/Oathbreaker/Art/fight/bout.cs -- [--foe knight] [--fights 200] [--skill 0.2,0.5,0.8] [--mirror 0.5] [--tell SEED]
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
foreach (string s in Option("skill", ".15,.35,.55,.75,.95").Split(','))
{
    var results = new Result[fights]; float skill = Number(s); Parallel.For(0, fights, i => results[i] = Fight(skill, (uint)i + 1, null));
    double Mean(Func<Result, double> f) => results.Average(f); var sorted = results.Select(r => r.Ticks / 60.0).Order().ToArray();
    Console.WriteLine($"skill {skill:0.00}: wins {Mean(r => r.Won ? 1 : 0),5:P0}  unfinished {Mean(r => r.Over ? 0 : 1),4:P0}  seconds {sorted[fights / 10]:0} / {sorted[fights / 2]:0} / {sorted[fights * 9 / 10]:0}  hits given {Mean(r => r.Given):0.0} taken {Mean(r => r.Taken):0.0}  parries {Mean(r => r.Parries):0.0}/{Mean(r => r.Parried):0.0}  blocks {Mean(r => r.Blocks):0.0}  evades {Mean(r => r.Evades):0.0}  breaks {Mean(r => r.Breaks):0.0}/{Mean(r => r.Broken):0.0}  clangs {Mean(r => r.Clangs):0.0}  flasks {Mean(r => r.Flasks):0.0}");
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
