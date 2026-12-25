#!/usr/bin/env dotnet
// Let one of the four histories play itself, without a picture, and print what happens in it, second by second.
// Usage: dotnet run --file samples/Madness/Art/carvings/bout.cs -- [coming|rebellion|wars|cold] [--minutes 8] [--all]     --all prints every cue, not only the great ones, --where everybody's place.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../Game.csproj
using MantisProject;

string which = args.FirstOrDefault(a => a is "coming" or "rebellion" or "wars" or "cold") ?? "rebellion"; bool all = args.Contains("--all"); double most = Array.IndexOf(args, "--minutes") is >= 0 and var m ? double.Parse(args[m + 1], System.Globalization.CultureInfo.InvariantCulture) : 8;
var world = new World(); new Journey(world).Reset("walls"); var role = new Remember(which); world.Be(role); if (role.Game is not { } game) { Console.WriteLine($"{which} is still a stand-in."); return 1; }
int stage = -1, falls = 0, began = 0; var counts = new SortedDictionary<string, int>(StringComparer.Ordinal); int tick = 0;
for (; !game.Over && tick < most * 3600; tick++)
{
    if (args.Contains("--where") && tick % 60 == 0) Console.WriteLine($"{Time(tick)}   {game.Where(world)}");
    if (game.Stage != stage || game.Falls != falls) { if (stage >= 0) Sum(); (stage, falls, began) = (game.Stage, game.Falls, tick); Console.WriteLine($"{Time(tick)}  stage {stage}, falls {falls}"); }
    world.Cues.Clear(); world.Advance(world.Role.Guide(world));
    foreach (var cue in world.Cues) { counts[cue.Name] = counts.GetValueOrDefault(cue.Name) + 1; if (all || cue.Name is "snuff" or "kindle" or "collapse" or "wake" or "safe" or "shriek" or "freeze" or "cut" or "star" or "taken" or "freed" or "gone" or "fail" or "caught" or "lash" or "placed" or "shaped" or "splash" or "fall-back" or "spring" or "burn" or "wound" or "headless" or "gate" or "banish" or "drown" or "divide" or "keystone" or "crush" or "goal" or "fallen" or "history") Console.WriteLine($"{Time(tick)}      {cue.Name} {cue.Who} {cue.What}{(cue.Name == "goal" ? world.Goal?.Text : "")}"); }
}
Sum(); Console.WriteLine($"{Time(tick)}  {(game.Over ? "over" : $"NOT OVER, hero at {world.Hero.Feet - Memory.Rebellion:0.0}")}, {game.Falls} falls"); return game.Over ? 0 : 1;
void Sum() { Console.WriteLine($"          {Time(tick - began)}: {string.Join(", ", counts.Where(c => c.Key is not ("glide" or "goal")).Select(c => $"{c.Key} {c.Value}"))}, life {game.Life:0.00}"); counts.Clear(); }
static string Time(int ticks) => $"{ticks / 3600}:{ticks / 60 % 60:00}";
