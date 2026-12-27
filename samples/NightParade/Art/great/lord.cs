#!/usr/bin/env dotnet
// Make the lord of the castle in the ice three times: at arm's length, across the hall and far away.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/lord.cs     Writes Assets/Great/lord-*.cast.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Great/Clay.cs
#:include ../../Great/Flesh.cs
#:include ../../Great/Cast.cs
#:include ../../Great/Toll.cs
#:include ../../Great/ApeBones.cs
#:include ../../Great/ApeClay.cs
#:include ../../Great/ApeFace.cs
#:include ../../Great/ApeFinds.cs
#:include ../../Great/ApeCoat.cs
#:include ../../Great/ApeBody.cs
#:include ../../Great/SatoriBones.cs
#:include ../../Great/SatoriClay.cs
#:include ../../Great/SatoriFace.cs
#:include ../../Great/SatoriCoat.cs
#:include ../../Great/SatoriBody.cs
#:include ../../Great/TenguBones.cs
#:include ../../Great/LordBones.cs
#:include ../../Great/LordBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Great"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    var parts = LordBody.Build(fine); string file = Path.Combine(to, $"lord-{name}.cast"); Cast.Save(file, parts);
    Console.WriteLine($"lord-{name}: {parts.Where(p => p.Name != "shade").Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
}
static string Here([CallerFilePath] string path = "") => path;
