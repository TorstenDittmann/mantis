#!/usr/bin/env dotnet
// Play a chapter by itself and write for how long every prompt was wanted by its role, and for how long the player saw it.
// Usage: MAD_RUN=1 MAD_STAGE=CHAPTER dotnet run -c Release samples/Madness/Art/prompts.cs -- 26000
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using System.Linq; using System.Text.RegularExpressions; using Mantis.Game; using MantisProject;
var game = new ProjectGame { Alone = true }; var s = new GameSession(game, 0); foreach (float _ in game.Loading()) { }
var j = (Journey)typeof(ProjectGame).GetField("_journey", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(game)!;
var all = new Dictionary<string, (int Asked, int Shown, int Times, bool On)>();
for (int t = 0; t < int.Parse(args[0]); t++)
{
    game.StepCommand(default); var w = game.World; if (j.Phase != Phase.Play) continue; var seen = j.Hints.Prompts.Lines.Where(l => l.On > .3f).ToList(); var now = new HashSet<string>();
    foreach (var (k, x) in w.Role.Prompts(w)) { string p = Regex.Replace(x, @"\d+( %)?", "#"), id = $"{w.Role.GetType().Name,-10} {k,-8} {p}"; if (!now.Add(id)) continue; bool on = seen.Any(l => l.Key == k && Regex.Replace(l.Text, @"\d+( %)?", "#") == p); var a = all.GetValueOrDefault(id); all[id] = (a.Asked + 1, a.Shown + (on ? 1 : 0), a.Times + (on && !a.On ? 1 : 0), on); }
    foreach (var id in all.Keys.ToList()) if (!now.Contains(id)) all[id] = all[id] with { On = false };
}
foreach (var (id, a) in all.OrderByDescending(a => a.Value.Asked)) Console.WriteLine($"{a.Asked / 60f,6:0.0} s asked {a.Shown / 60f,6:0.0} s shown {a.Times,3} x  {id}");
