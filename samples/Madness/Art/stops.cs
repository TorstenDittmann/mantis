#!/usr/bin/env dotnet
// Play a chapter as a player sees it, drawing every tick, and name the ticks where the picture stops for more than 25 ms. The first ones are behind the page.
// Usage: MAD_RUN=1 MAD_STAGE=city:roofs dotnet run samples/Madness/Art/stops.cs -c Release [TICKS]     MAD_ALONE=1 loads with one thread like a browser.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Reflection; using Mantis.Game; using MantisProject; using Mantis.Rendering;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
int until = args.Length > 0 ? int.Parse(args[0]) : 1500; var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(1280, 720); { var all = Stopwatch.StartNew(); var one = Stopwatch.StartNew(); var steps = new List<double>(); foreach (float _ in game.Loading()) { steps.Add(one.Elapsed.TotalMilliseconds); one.Restart(); } Console.WriteLine($"loaded in {all.Elapsed.TotalSeconds:0.0} s, longest steps {string.Join(' ', steps.OrderDescending().Take(8).Select(s => s.ToString("0")))}"); }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!;
for (int t = 0; t < until; t++) { var a = Stopwatch.GetTimestamp(); game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); double s = Stopwatch.GetElapsedTime(a).TotalMilliseconds; a = Stopwatch.GetTimestamp(); game.Draw(true, 16f / 9, 0, .5f); double d = Stopwatch.GetElapsedTime(a).TotalMilliseconds; if (s > 25 || d > 25) Console.WriteLine($"{t}: step {s:0} draw {d:0}   {game.World.Beat.Name} {string.Join(',', game.World.Beings.OfType<Person>().Select(p => p.Id))}"); }
