#!/usr/bin/env dotnet
// What the graphics card gets for one picture, by the names of the things in it: triangles, how many of them are in view, how many are smaller than a pixel, and how much of the picture they cover.
// Usage: MAD_RUN=1 MAD_STAGE=night:haul dotnet run samples/Madness/Art/weight.cs -c Release [TICK]     It lets the game play itself until that tick (default 300). MAD_LIGHT=1 shows a page's men.
// A thing with many triangles and few pixels is what to look at first. Shadows draw everything that casts one again, up to four times.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using Mantis.Game; using Mantis.Rendering; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
int until = args.Length > 0 ? int.Parse(args[0]) : 300; var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(1920, 1080); foreach (float _ in game.Loading()) { }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!;
for (int t = 0; t < until; t++) { game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); if (t % 10 == 0) game.Draw(true, 16f / 9, 0, 1); }
var scene = game.Draw(true, 16f / 9, 0, 1); var batches = scene.Batches.ToArray(); var found = new Dictionary<string, (int Draws, long Triangles, long Seen, long Tiny, double Pixels, long Casts)>();
foreach (var batch in batches)
{
    scene.Batches.Clear(); scene.Batches.Add(batch); var r = GeometryAudit.Inspect(scene, 1920, 1080);
    string name = new([.. (batch.Id ?? "?").Where(c => !char.IsAsciiDigit(c))]); var f = found.GetValueOrDefault(name); found[name] = (f.Draws + 1, f.Triangles + r.Triangles, f.Seen + r.FullyVisibleTriangles, f.Tiny + r.SubpixelTriangles, f.Pixels + r.ProjectedPixels, f.Casts + (batch.Passes.HasFlag(RenderPass.Shadow) ? r.Triangles : 0));
}
Console.WriteLine($"{game.World.Beat.Name} at {game.Tick}: {batches.Length} draws, {found.Values.Sum(f => f.Triangles) / 1e6:0.00} M triangles, {found.Values.Sum(f => f.Seen) / 1e6:0.00} M in view, {found.Values.Sum(f => f.Tiny) / 1e6:0.00} M of them smaller than a pixel, {found.Values.Sum(f => f.Casts) / 1e6:0.00} M cast shadows");
Console.WriteLine("  thousand      in view       tiny     shadow  draws  % of picture");
foreach (var (name, f) in found.OrderByDescending(f => f.Value.Triangles).Take(40)) Console.WriteLine($"{f.Triangles / 1e3,10:0.0} {f.Seen / 1e3,12:0.0} {f.Tiny / 1e3,10:0.0} {f.Casts / 1e3,10:0.0} {f.Draws,6} {f.Pixels / 20736,8:0.0}   {name}");
