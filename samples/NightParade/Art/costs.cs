#!/usr/bin/env dotnet
// What each part of the air and of the picture costs on this graphics card. One program draws a place with everything, then without one part after the other, round after round, so that heat and clock are the same for all.
// Usage: dotnet run -c Release samples/NightParade/Art/costs.cs -- place:momiji@20.5 [--size 1920x1080] [--rounds 3] [--frames 8] [--scale .75] [--picture FILE, which only draws one] [clouds mist lamps s10 ...] (the words of Air.Try in Skies/Heaven.cs)
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;
using MantisProject.Skies;

string Take(string name, string other) { int at = Array.IndexOf(args, name); if (at < 0) return other; string value = args[at + 1]; args = [.. args[..at], .. args[(at + 2)..]]; return value; }
var size = Take("--size", "960x540").Split('x').Select(int.Parse).ToArray(); int rounds = int.Parse(Take("--rounds", "3")), frames = int.Parse(Take("--frames", "6")); float scale = float.Parse(Take("--scale", "1"), System.Globalization.CultureInfo.InvariantCulture); string picture = Take("--picture", "");
string[] tries = ["all", .. args.Length > 1 ? args[1..] : ["clouds", "strokes", "mist", "lamps", "s10", "air"]];
var game = new ProjectGame { Staged = args[0], Output = new(size[0], size[1]) }; game.Reset(); foreach (float _ in game.Loading()) { }
using var host = new NativeHost(size[0], size[1], true, "Night Parade", "standard") { ProfileFrames = true, Resolution = new(null, scale, scale) };
for (int i = 0; i < 90; i++) game.StepCommand(i == 29 ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default);
for (int i = 0; i < 20; i++) { game.DrawFrame(true, size[0] / (float)size[1], 0, 1); Thread.Sleep(80); }
FrameStage[] stages = [FrameStage.Shadow, FrameStage.Depth, FrameStage.Occlusion, FrameStage.Opaque, FrameStage.Transparent, FrameStage.Atmosphere, FrameStage.PostProcess];
if (picture != "") { for (int i = 0; i < 24; i++) { game.StepCommand(default); host.Draw(game.DrawFrame(true, size[0] / (float)size[1], 0, 1), i == 23 ? picture : null); } return; }
var parts = new Dictionary<string, List<double>>(); void Part(string name, double? ms) { if (ms is not { } some) return; if (!parts.TryGetValue(name, out var list)) parts[name] = list = []; list.Add(some); }
var took = tries.ToDictionary(t => t, _ => stages.Select(_ => new List<double>()).ToArray());
for (int round = -1; round < rounds; round++)
    foreach (string t in tries)
    {
        Heaven.Tries = t == "all" ? [] : t.Split('+');
        for (int i = 0; i < frames; i++)
        {
            game.StepCommand(default); host.Draw(game.DrawFrame(true, size[0] / (float)size[1], 0, 1));
            if (round >= 0 && i >= frames / 2 && t == "all") { var c = host.LastTimings; Part("all without waiting", c.SubmissionMs); Part("upload", c.UploadMs); Part("shadow", c.ShadowMs); Part("depth", c.DepthMs); Part("views", c.ViewsMs); Part("color", c.ColorMs); Part("transparent", c.TransparentMs); Part("draws", host.DrawCalls); Part("KB sent", host.UploadedBytes / 1024.0); }
            // The first pictures after a change still belong to the one before.
            if (round >= 0 && i >= frames / 2) for (int s = 0; s < stages.Length; s++) if (host.GpuStageMs(stages[s]) is { } ms) took[t][s].Add(ms);
        }
    }
Console.WriteLine($"{args[0]} {size[0]} x {size[1]}, middle of {rounds} rounds in ms: " + string.Join(", ", stages));
foreach (string t in tries) Console.WriteLine($"{t,-16}" + string.Join(" ", took[t].Select(v => { v.Sort(); return $"{(v.Count == 0 ? 0 : v[v.Count / 2]),8:F2}"; })));
Console.WriteLine("the processor for one picture, in ms: " + string.Join(", ", parts.Select(p => $"{p.Key} {p.Value.Average():F2}")));
