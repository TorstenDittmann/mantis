#!/usr/bin/env dotnet
// Rehearse the chapters as the hosts do behind the title, without a picture. What fails here ends the game before its first page.
// Usage: dotnet run samples/Madness/Art/rehearse.cs -c Release [-- south pass ...]     All fourteen without a name.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using Mantis.Game; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
// Each chapter gets a program of its own, like a player who goes on from there. What an earlier chapter leaves in memory would hide what this one does not name.
if (args.Length != 1) return (args.Length > 0 ? args : [.. Book.All.Select(c => c.Name)]).Count(name => { using var one = System.Diagnostics.Process.Start(Environment.ProcessPath!, name); one.WaitForExit(); return one.ExitCode != 0; }) == 0 ? 0 : 1;
string[] names = args; int failed = 0;
foreach (string name in names)
{
    try
    {
        Stock.Unnamed.Clear(); Stock.Delayed.Clear(); var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(320, 180); var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var kind = held.GetType();
        // Whoever draws one picture in the middle of a chapter asks once, and it stays black when waiting did not bring everything.
        if (!Stock.Fetch(Book.All.First(c => c.Name == name), wait: true, whole: true)) throw new InvalidOperationException("it waited for its groups, and some were still not there");
        kind.GetMethods(All).First(m => m.Name == "Reset" && m.GetParameters().FirstOrDefault()?.ParameterType == typeof(string)).Invoke(held, [name]); foreach (float _ in game.Loading()) { }
        var beats = (System.Collections.IEnumerable)kind.GetMethod("Rehearse", All, [])!.Invoke(held, null)!; var guide = kind.GetMethod("Guide", All)!; int looks = 0;
        foreach (var beat in beats) for (int look = 0; look < 3; look++) { if (look == 1) game.World.Chapter.Rehearse(game.World); for (int t = 0; t < 45; t++) game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); game.Draw(true, 16f / 9, 0, 1); looks++; }
        if (Stock.Unnamed.Count > 0) { failed++; Console.WriteLine($"{name} FAILED: its Packs do not name {string.Join(", ", Stock.Unnamed)}"); } else Console.WriteLine($"{name}: {looks} looks are right{(Stock.Delayed.Count > 0 ? ", but these come a moment late because no list names them: " + string.Join(", ", Stock.Delayed.Order()) : "")}");
    }
    catch (Exception e) { failed++; Console.WriteLine($"{name} FAILED: {e.GetBaseException()}"); }
    GC.Collect();
}
return failed == 0 ? 0 : 1;
