#!/usr/bin/env dotnet
// How much memory each chapter holds after its beats were shown, and how much of that belongs to chapters before it. A page has 2 GB for everything.
// Usage: MAD_LIGHT=1 dotnet run samples/Madness/Art/memory.cs -c Release [-- south print ...]     Give one name alone to see a chapter in a fresh game.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using Mantis.Game; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(320, 180); var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var kind = held.GetType();
var open = kind.GetMethods(All).First(m => m.Name == "Reset" && m.GetParameters().FirstOrDefault()?.ParameterType == typeof(string)); var guide = kind.GetMethod("Guide", All)!;
foreach (string name in args.Length > 0 ? args : [.. Book.All.Select(c => c.Name)])
{
    open.Invoke(held, [name]); long left = Held(); foreach (float _ in game.Loading()) { } long loaded = Held(), most = loaded;
    foreach (var beat in (System.Collections.IEnumerable)kind.GetMethod("Rehearse", All)!.Invoke(held, null)!) { for (int look = 0; look < 3; look++) { if (look == 1) game.World.Chapter.Rehearse(game.World); for (int t = 0; t < 45; t++) game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); game.Draw(true, 16f / 9, 0, 1); } most = Math.Max(most, Held()); }
    Console.WriteLine($"{name,-9} {left,5} MB when it begins, {loaded,5} MB loaded, {most,5} MB at most in its beats");
}
// To look at it from outside, with a heap viewer.
if (int.TryParse(Environment.GetEnvironmentVariable("MAD_HOLD"), out int seconds)) { Console.WriteLine($"holding {Environment.ProcessId}"); Thread.Sleep(seconds * 1000); GC.KeepAlive(session); }
static long Held() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); return GC.GetTotalMemory(true) >> 20; }
