#!/usr/bin/env dotnet
// Play the whole game with a player's buttons and nothing drawn, and tell what happened: places, fights, deaths and how long each took.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/story/walk.cs -- [down|up][-brisk] [SKILL] [SEED] [MINUTES] [FILE.json]
// Every place that the game keeps is also saved, and a second game must go on from it as a player does on the next day.
// FILE.json receives the buttons, for OATH_RUN or mantis --replay. Set OATH_STAGE to start further on, here and there.
#:project ../../Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using Mantis.Game;
using MantisProject;

string way = args.FirstOrDefault(a => a.StartsWith("down") || a.StartsWith("up")) ?? "down-brisk"; var numbers = args.Where(a => float.TryParse(a, out _)).Select(float.Parse).ToArray();
float skill = numbers.ElementAtOrDefault(0) is > 0 and var s ? s : .95f; int seed = (int)(numbers.Length > 1 ? numbers[1] : 7); int most = (int)(60 * 60 * (numbers.Length > 2 ? numbers[2] : 25));
string? file = args.FirstOrDefault(a => a.EndsWith(".json")); var pressed = new System.Text.StringBuilder();
var clock = Stopwatch.StartNew(); var game = new ProjectGame { Unseen = true }; string saves = Directory.CreateTempSubdirectory("oathbreaker").FullName; game.Profile.OpenFiles(saves); game.Reset(); var walker = new Walker(game, way.StartsWith("down"), way.EndsWith("-brisk"), skill, seed);
int tick = 0; string where = "", scene = ""; var facts = new HashSet<string>(); var phase = Phase.Title; float health = 0; Rest? back = null;
for (; tick < most && !game.IsComplete && !walker.Lost; tick++)
{
    var command = walker.Next(); if (file != null) pressed.Append(pressed.Length == 0 ? '[' : ',').Append($"{{\"tick\":{tick + 1},\"input\":{command.ToJson().ToJsonString()}}}\n");
    try { game.StepCommand(command); } catch (Exception e) { Tell("BROKE " + e); return 1; }
    var tale = game.Tale; var hero = game.World.Hero;
    if (tale.Phase != phase) { phase = tale.Phase; Tell($"phase {phase}"); }
    if (tale.Stage != where) { where = tale.Stage; Tell($"stage {where}"); }
    if ((tale.Cutscene?.Name ?? "") != scene) { scene = tale.Cutscene?.Name ?? ""; if (scene != "") Tell($"scene {scene}"); }
    if (tale.Kept != back) { back = tale.Kept; Tell($"  kept {back.Name} at [{back.Feet.X:0.0} {back.Feet.Y:0.0} {back.Feet.Z:0.0}], heading {back.Yaw * 57.3f:0}, flasks {back.Flasks}"); if (Again(back) is { } wrong) { Tell("BROKE Going on from there: " + wrong); return 1; } }
    foreach (string fact in game.World.Facts) if (facts.Add(fact)) Tell($"  fact {fact}"); facts.RemoveWhere(f => !game.World.Facts.Contains(f));
    foreach (var cue in game.World.Cues) if (cue.Name is "death" or "kneel" or "rest" or "fall-in" or "seize" or "break") Tell($"  {cue.Name} {cue.Who} by {cue.By}");
    if (hero.Health < health - 1) Tell($"  hurt to {hero.Health:0} by {string.Join(',', game.World.Cues.Where(c => c.Name == "hit" && c.Who == "hero").Select(c => c.By + "/" + game.World.Foes.Find(f => f.Id == c.By)?.Motion?.Name))}"); health = hero.Health;
}
if (file != null) File.WriteAllText(file, pressed.Append(']').ToString());
Tell($"{(game.IsComplete ? "COMPLETE" : walker.Lost ? "LOST, going to " + walker.Goal : "OUT OF TIME")} deaths {game.Tale.Deaths}, facing {string.Join(", ", game.World.Foes.Where(f => f.Alive).Select(f => $"{f.Id} in the {Tale.Where(f.Feet)}"))}. It took {clock.Elapsed.TotalSeconds:0} s.");
foreach (string line in game.Tale.Told) Tell("  told " + line);
return game.IsComplete ? 0 : 1;

// What is wrong when a new game goes on from what is saved, or null.
string? Again(Rest kept)
{
    if (Environment.GetEnvironmentVariable("OATH_STAGE") is { Length: > 0 } || kept.Name == "pass" && kept.Facts.Length == 0) return null;
    var other = new ProjectGame { Unseen = true }; other.Profile.OpenFiles(saves); other.Reset(); if (!other.Tale.CanContinue) return "nothing is saved";
    for (int t = 1; t <= 90; t++) other.StepCommand(new(Held: t is >= 70 and < 76 ? PlayerButtons.Jump : 0, Pressed: t == 70 ? PlayerButtons.Jump : 0, Released: t == 76 ? PlayerButtons.Jump : 0));
    var hero = other.World.Hero; string lost = string.Join(", ", kept.Facts.Where(f => !other.World.Facts.Contains(f)));
    return other.Tale.Phase != Phase.Play ? $"the game is in {other.Tale.Phase}" : lost != "" ? "it forgot " + lost : !hero.Alive || System.Numerics.Vector3.Distance(hero.Feet, kept.Feet) > 1 ? $"the knight is at {hero.Feet}" : other.Tale.Deaths != game.Tale.Deaths || Math.Abs(other.Tale.Spent - game.Tale.Spent) > 60 ? "it forgot how the night went so far" : null;
}

void Tell(string what) { var at = game.World.Hero.Feet; Console.WriteLine($"{tick / 3600}:{tick / 60 % 60:00}.{tick % 60:00} [{at.X:0.0} {at.Y:0.0} {at.Z:0.0}] {what}"); }
