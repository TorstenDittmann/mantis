#!/usr/bin/env dotnet
// How long the kappa takes to load, and how heavy it is. dotnet run -c Release samples/NightParade/Art/yokai/measure.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using MantisProject.Yokai;

foreach (var (name, make) in ((string, Func<Mantis.Rendering.SkinnedModel>)[])[("near", () => KappaLook.Near), ("middle", () => KappaLook.Middle), ("far", () => KappaLook.Far)])
{
    var clock = Stopwatch.StartNew(); var before = Process.GetCurrentProcess().TotalProcessorTime; var made = make();
    Console.WriteLine($"{name}: {made.Parts[0].Mesh.Indices.Length / 3:N0} triangles, {clock.Elapsed.TotalSeconds:F2} s, {(Process.GetCurrentProcess().TotalProcessorTime - before).TotalSeconds:F2} s of processor time");
}
for (int level = 0; level < 3; level++) { var hair = Stopwatch.StartNew(); var made = KappaLook.Hair(level); Console.WriteLine($"hair {level}: {made.Mesh.Indices.Length / 3:N0} triangles, {hair.Elapsed.TotalSeconds:F2} s"); }
Console.WriteLine($"lantern: {LanternLook.Model.Parts.Sum(p => p.Mesh.Indices.Length / 3):N0} triangles, plain: {LanternLook.Plain.Parts.Sum(p => p.Mesh.Indices.Length / 3):N0}, from six metres: {LanternLook.ModelFar.Parts.Sum(p => p.Mesh.Indices.Length / 3):N0} and {LanternLook.PlainFar.Parts.Sum(p => p.Mesh.Indices.Length / 3):N0}");
