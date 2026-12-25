#!/usr/bin/env dotnet
// What the graphics card really gets for a picture, over a whole chapter that plays itself: the triangles of every pass after the renderer has left out what a pass can't see.
// Usage: MAD_RUN=1 MAD_LIGHT=1 MAD_STAGE=city dotnet run samples/Madness/Art/cost.cs -c Release -- [--every SECONDS=30] [--from TICK] [--until TICK] [--top 6]
//   It prints a line for each moment: all triangles, those of the shadows, the depth, the picture and what is transparent, the draws, the faces of lamps with shadows, and the things that cost most.
//   With --pictures DIR it saves each moment twice, without the savings of Thrift.cs (a) and with them (b), and prints what both cost, with --top also the heaviest things.
//   What a thing costs is measured by drawing it alone with the same lamps, so it counts all its passes. Needs a graphics card, or VK_ICD_FILENAMES with a software one.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Numerics; using System.Reflection; using Mantis.Game; using Mantis.Graphics; using Mantis.Native; using Mantis.Rendering; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
int Option(string name, int other) => Array.IndexOf(args, name) is >= 0 and var at ? int.Parse(args[at + 1]) : other;
int every = Option("--every", 30) * 60, from = Option("--from", 240), until = Option("--until", 200000), top = Option("--top", 6);
var game = new ProjectGame { Alone = false }; var session = new GameSession(game, 0); game.Output = new(1920, 1080); foreach (float _ in game.Loading()) { }
int shots = Array.IndexOf(args, "--pictures"); string? into = shots < 0 ? null : args[shots + 1]; if (into != null) Directory.CreateDirectory(into);
using var host = new NativeHost(into == null ? 256 : Option("--size", 1280), into == null ? 144 : Option("--size", 1280) * 9 / 16, true, "Madness", "standard");
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!; int first = game.World.Chapter.Number; var watch = Stopwatch.StartNew(); string M(long n) => $"{n / 1e6,6:0.00}";
while (game.World.Chapter.Number == first && game.Tick < until && game.Journey.Phase is not (Phase.Title or Phase.Over))
{
    game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); if (game.Tick % 10 == 0) game.Draw(true, 16f / 9, 0, 1);
    // Pictures before it warm the shadows that stay from one picture to the next.
    int left = (game.Tick - from) % every; if (game.Tick < from - 1 || left != 0 && left != every - 1 && game.Tick != from - 1) continue;
    if (into != null)
    {
        if (left != 0) continue; string line = ""; Scene? seen = null;
        foreach (bool off in (bool[])[true, false])
        {
            Thrift.Off = off; for (int again = 0; again < 3; again++) { var shot = game.Draw(true, 16f / 9, 0, 1); shot.Temporal = null; shot.MotionBlur = null; shot.LodPixelError *= host.Width / 1920f; seen = shot; host.Draw(shot, again < 2 ? null : $"{into}/{game.World.Chapter.Number:00}-{game.Tick:00000}{(off ? 'a' : 'b')}.png"); }
            line += $" {M(host.Triangles)} (shadow {M(host.PassStats(FrameStage.Shadow).Triangles)}, picture {M(host.PassStats(FrameStage.Opaque).Triangles)}, {host.DrawCalls} draws)";
        }
        Console.WriteLine($"{game.World.Chapter.Number,2} {game.World.Beat.Name,-10} tick {game.Tick,6} |{line} faces {host.LocalShadowFaces}"); if (Array.IndexOf(args, "--top") >= 0) Parts(seen!, top); continue;
    }
    // Details are chosen as for a picture 1920 wide.
    var scene = game.Draw(true, 16f / 9, 0, 1); scene.LodPixelError *= host.Width / 1920f; host.Draw(scene, null); if (left != 0) continue; host.Draw(scene, null); host.Draw(scene, null);
    if (Array.IndexOf(args, "--list") >= 0) foreach (var b in scene.Batches.OrderByDescending(b => (long)b.Mesh.IndexCount * b.Instances.Length).Take(400)) Console.WriteLine($"   {b.Mesh.IndexCount / 3,7} x {b.Instances.Length,-4} of {b.Mesh.VertexCount,7} points {b.Passes,-6} {(b.Mesh.Shading?.Shader.Vertex != null ? "bends " : "")}{(b.Mesh.Skin != null ? "bones " : "")}{(b.Mesh.VertexRevision != 0 ? "changes " : "")}{b.Id}");
    if (Array.IndexOf(args, "--sun") >= 0) for (int f = 0; f < 6; f++) { if (f > 2) { game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); scene = game.Draw(true, 16f / 9, 0, 1); } host.Draw(scene, null); Console.WriteLine($"   sun {(f > 2 ? "next tick" : "same tick")}: {M(host.PassStats(FrameStage.Shadow).Triangles)} drawn, bypassed {host.StaticCascadeBypassed}, redrawn {Convert.ToString(host.StaticCascadeRedraws, 2)}, kept {string.Join(" ", Enumerable.Range(0, 4).Select(i => M(host.CachedCascadeStats(i).Triangles)))}, reused {host.ReusedSunDepth}"); }
    long whole = host.Triangles; long S(FrameStage s) => host.PassStats(s).Triangles; int faces = host.LocalShadowFaces, draws = host.DrawCalls;
    Console.WriteLine($"{game.World.Chapter.Number,2} {game.World.Beat.Name,-10} {game.Tick / 3600}:{game.Tick / 60 % 60:00} tick {game.Tick,6} | {M(whole)} = shadow {M(S(FrameStage.Shadow))} depth {M(S(FrameStage.Depth))} motion {M(S(FrameStage.Motion))} views {M(S(FrameStage.Views))} picture {M(S(FrameStage.Opaque))} clear {M(S(FrameStage.Transparent))} | {draws,4} draws, {faces,2} faces | {watch.Elapsed.TotalSeconds:0} s");
    Parts(scene, top);
}

// The things that cost most, each drawn alone, and how many triangles before the eye are smaller than a pixel of a picture 1920 wide.
void Parts(Scene scene, int top)
{
    if (top == 0) return; var batches = scene.Batches.ToArray(); string Name(Batch b) => new([.. (b.Id ?? "?").Where(c => !char.IsAsciiDigit(c))]); Console.WriteLine($"      smaller than a pixel: {Tiny(scene):0} %"); scene.Batches.Clear(); host.Draw(scene, null); long nothing = host.Triangles;
    var costs = new List<(string Name, long Whole, long Shadow, int Draws, long Full)>();
    foreach (var group in batches.GroupBy(Name).Select(g => (g.Key, Batches: g.ToArray(), Full: g.Sum(b => (long)b.Mesh.IndexCount / 3 * b.Instances.Length))).OrderByDescending(g => g.Full).Take(top + 10))
    { scene.Batches.Clear(); scene.Batches.AddRange(group.Batches); host.Draw(scene, null); costs.Add((group.Key, host.Triangles - nothing, host.PassStats(FrameStage.Shadow).Triangles, group.Batches.Length, group.Full)); }
    scene.Batches.Clear(); scene.Batches.AddRange(batches); foreach (var c in costs.OrderByDescending(c => c.Whole).Take(top)) Console.WriteLine($"      {M(c.Whole)} (shadow {M(c.Shadow)}, {c.Draws} draws, {M(c.Full).Trim()} full)  {c.Name}");
}
double Tiny(Scene scene)
{
    double tiny = 0, all = 0; var to = scene.ViewProjection;
    foreach (var b in scene.Batches) if ((b.Passes & RenderPass.Color) != 0 && b.Mesh is { Stored: null, CpuCopyDropped: false } mesh) for (int n = 0; n < b.Instances.Length; n++)
    {
        var at = b.Instances[n].Model * to; var points = mesh.Vertices; var order = mesh.Indices; int step = 3 * Math.Max(1, order.Length / 3 / 500);
        for (int t = 0; t + 2 < order.Length; t += step)
        {
            Vector4 p = Vector4.Transform(points[order[t]].Position, at), q = Vector4.Transform(points[order[t + 1]].Position, at), r = Vector4.Transform(points[order[t + 2]].Position, at);
            if (p.W < .05f || q.W < .05f || r.W < .05f || MathF.Abs(p.X) > p.W || MathF.Abs(p.Y) > p.W) continue;
            Vector2 In(Vector4 v) => new(v.X / v.W * 960, v.Y / v.W * 540); Vector2 u = In(q) - In(p), v = In(r) - In(p); all += step; if (MathF.Abs(u.X * v.Y - u.Y * v.X) / 2 < 1) tiny += step;
        }
    }
    return all > 0 ? tiny / all * 100 : 0;
}
