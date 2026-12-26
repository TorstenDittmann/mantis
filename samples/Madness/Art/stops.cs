#!/usr/bin/env dotnet
// Play a chapter as a player sees it, drawing every tick, and name the ticks where the picture stops for more than 25 ms. It ends with the chapter.
// Usage: dotnet run samples/Madness/Art/stops.cs -c Release -- [CHAPTER[:BEAT]] [TICKS] [--cold]     With --cold nobody looks ahead behind the page, see ProjectGame.Ahead. Not with MAD_STAGE, which waits for things that a player sees come. MAD_ALONE=1 loads with one thread like a browser.
#:property PublishAot=false
#:property AssemblyName=play
#:property CreateHardLinksForCopyAdditionalFilesIfPossible=true
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Numerics; using System.Reflection; using Mantis.Game; using MantisProject; using Mantis.Rendering;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
int until = 1500; string stage = "south"; bool cold = args.Contains("--cold"); foreach (string arg in args.Where(a => a != "--cold")) if (int.TryParse(arg, out int n)) until = n; else stage = arg; var game = new ProjectGame { Alone = false }; var session = new GameSession(game, 0); if (stage == "south") foreach (float _ in game.Loading()) { } if (stage == "south") foreach (var _ in game.Looks(true, 16f / 9)) { } game.Journey.Reset(stage); game.Output = new(1280, 720); { var all = Stopwatch.StartNew(); var one = Stopwatch.StartNew(); var steps = new List<double>(); foreach (float _ in game.Loading()) { steps.Add(one.Elapsed.TotalMilliseconds); one.Restart(); } Console.WriteLine($"loaded in {all.Elapsed.TotalSeconds:0.0} s, longest steps {string.Join(' ', steps.OrderDescending().Take(8).Select(s => s.ToString("0")))}"); }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!;
long mark = 0; var took = new Dictionary<string, double>(); Studio.Passed = part => { long now = Stopwatch.GetTimestamp(); took[part] = took.GetValueOrDefault(part) + Stopwatch.GetElapsedTime(mark, now).TotalMilliseconds; mark = now; }; double pauses = 0;
// Another ground in the middle of a chapter is waited for in the dark, like the page.
void Wait() { var all = Stopwatch.StartNew(); do { game.Draw(true, 16f / 9, 0, .5f); if (!cold) game.Ahead(true, 16f / 9, out _); } while (game.Waiting); Console.WriteLine($"{game.World.Beat.Name}: waited {all.Elapsed.TotalSeconds:0.0} s"); }
Wait(); var beside = new Scene(); var lighting = game.Draw(true, 16f / 9, 0, .5f).Lighting; int chapter = game.World.Chapter.Number;
for (int t = 0; t < until && game.World.Chapter.Number == chapter && !game.World.Over; t++)
{
    if (game.World.Level.Ready && game.World.Tick == 0 && t > 0) Wait();
    // The player who plays by himself looks for his way first, which nobody else has to.
    var command = (PlayerCommand)guide.Invoke(held, null)!; var at = Stopwatch.GetTimestamp(); game.StepCommand(command); double step = Stopwatch.GetElapsedTime(at).TotalMilliseconds, most = 0; string who = "something else"; var world = game.World;
    // Each part draws beside the picture first, so that the time it needs has a name.
    beside.Batches.Clear(); beside.Lighting = lighting; var pose = world.Role.Eyes(world); var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), world.Tick, .5f, []); at = Stopwatch.GetTimestamp();
    void Part(string name, Action draw) { long from = Stopwatch.GetTimestamp(); draw(); double took = Stopwatch.GetElapsedTime(from).TotalMilliseconds; if (took > most) (most, who) = (took, name); }
    foreach (var place in world.Level.Places) Part(place.GetType().Name, () => place.Draw(beside, world, sight)); foreach (var being in world.Beings) Part($"{being.GetType().Name} {being.Id}", () => being.Draw(beside, world, sight)); Part("the role " + world.Role.GetType().Name, () => world.Role.Draw(beside, world, sight));
    double parts = Stopwatch.GetElapsedTime(at).TotalMilliseconds; at = mark = Stopwatch.GetTimestamp(); took.Clear(); var scene = game.Draw(true, 16f / 9, 0, .5f); double draw = Stopwatch.GetElapsedTime(at).TotalMilliseconds; lighting = scene.Lighting; if (draw > most && took.Count > 0) { var worst = took.MaxBy(t => t.Value); (most, who) = (worst.Value, worst.Key); } double now = GC.GetTotalPauseDuration().TotalMilliseconds; string swept = now - pauses > 5 ? $", {now - pauses:0} ms of them the garbage collector" : ""; pauses = now;
    if (step > 25) Console.WriteLine($"{t}: {step:0} ms for the rules of the tick in {world.Beat.Name}, cues: {string.Join(' ', world.Cues.Select(c => c.Name).Distinct().Take(6))}{swept}"); if (parts > 25 || draw > 25) Console.WriteLine($"{t}: {Math.Max(parts, draw):0} ms to draw {world.Beat.Name}, most of it {most:0} ms in {who}{swept}");
}
