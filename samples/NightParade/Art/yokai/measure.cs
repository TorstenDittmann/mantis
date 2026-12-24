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
var hair = Stopwatch.StartNew(); KappaLook.Hair(); Console.WriteLine($"hair: {hair.Elapsed.TotalSeconds:F2} s");
