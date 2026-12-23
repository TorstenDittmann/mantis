#!/usr/bin/env dotnet
// Play the whole game with a player's buttons and nothing drawn, and tell what happened: places, fights, deaths and how long each took.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/story/walk.cs -- [down|up][-brisk] [SKILL] [SEED] [MINUTES] [FILE.json]
// FILE.json receives the buttons, for OATH_RUN or mantis --replay. Set OATH_STAGE to start further on, here and there.
#:project ../../Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using MantisProject;

string way = args.FirstOrDefault(a => a.StartsWith("down") || a.StartsWith("up")) ?? "down-brisk"; var numbers = args.Where(a => float.TryParse(a, out _)).Select(float.Parse).ToArray();
float skill = numbers.ElementAtOrDefault(0) is > 0 and var s ? s : .95f; int seed = (int)(numbers.Length > 1 ? numbers[1] : 7); int most = (int)(60 * 60 * (numbers.Length > 2 ? numbers[2] : 25));
string? file = args.FirstOrDefault(a => a.EndsWith(".json")); var pressed = new System.Text.StringBuilder();
var clock = Stopwatch.StartNew(); var game = new ProjectGame { Unseen = true }; game.Reset(); var walker = new Walker(game, way.StartsWith("down"), way.EndsWith("-brisk"), skill, seed);
int tick = 0; string where = "", scene = ""; var facts = new HashSet<string>(); var phase = Phase.Title; float health = 0; Rest? back = null;
for (; tick < most && !game.IsComplete && !walker.Lost; tick++)
{
    var command = walker.Next(); if (file != null) pressed.Append(pressed.Length == 0 ? '[' : ',').Append($"{{\"tick\":{tick + 1},\"input\":{command.ToJson().ToJsonString()}}}\n");
    try { game.StepCommand(command); } catch (Exception e) { Tell("BROKE " + e); return 1; }
    var tale = game.Tale; var hero = game.World.Hero;
    if (tale.Phase != phase) { phase = tale.Phase; Tell($"phase {phase}"); }
    if (tale.Stage != where) { where = tale.Stage; Tell($"stage {where}"); }
    if ((tale.Cutscene?.Name ?? "") != scene) { scene = tale.Cutscene?.Name ?? ""; if (scene != "") Tell($"scene {scene}"); }
    if (tale.Kept != back) { back = tale.Kept; Tell($"  kept {back.Name} at [{back.Feet.X:0.0} {back.Feet.Y:0.0} {back.Feet.Z:0.0}], heading {back.Yaw * 57.3f:0}, flasks {back.Flasks}"); }
    foreach (string fact in game.World.Facts) if (facts.Add(fact)) Tell($"  fact {fact}"); facts.RemoveWhere(f => !game.World.Facts.Contains(f));
    foreach (var cue in game.World.Cues) if (cue.Name is "death" or "kneel" or "rest" or "fall-in" or "seize" or "break") Tell($"  {cue.Name} {cue.Who} by {cue.By}");
    if (hero.Health < health - 1) Tell($"  hurt to {hero.Health:0} by {string.Join(',', game.World.Cues.Where(c => c.Name == "hit" && c.Who == "hero").Select(c => c.By + "/" + game.World.Foes.Find(f => f.Id == c.By)?.Motion?.Name))}"); health = hero.Health;
}
if (file != null) File.WriteAllText(file, pressed.Append(']').ToString());
Tell($"{(game.IsComplete ? "COMPLETE" : walker.Lost ? "LOST, going to " + walker.Goal : "OUT OF TIME")} deaths {game.Tale.Deaths}, facing {string.Join(", ", game.World.Foes.Where(f => f.Alive).Select(f => $"{f.Id} in the {Tale.Where(f.Feet)}"))}. It took {clock.Elapsed.TotalSeconds:0} s.");
return game.IsComplete ? 0 : 1;

void Tell(string what) { var at = game.World.Hero.Feet; Console.WriteLine($"{tick / 3600}:{tick / 60 % 60:00}.{tick % 60:00} [{at.X:0.0} {at.Y:0.0} {at.Z:0.0}] {what}"); }
