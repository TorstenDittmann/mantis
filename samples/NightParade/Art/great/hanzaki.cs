#!/usr/bin/env dotnet
// Make her who lies in the hall of roots three times: at arm's length, across the hall and far away. Her head is one of the faces of Art/folk.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/nurse.cs     Writes Assets/Great/hanzaki-*.cast.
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
#:include ../../Great/HanzakiBones.cs
#:include ../../Great/HanzakiBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Great"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    var parts = HanzakiBody.Build(fine); string file = Path.Combine(to, $"hanzaki-{name}.cast"); Cast.Save(file, parts);
    Console.WriteLine($"hanzaki-{name}: {parts.Where(p => p.Name != "shade").Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
}
static string Here([CallerFilePath] string path = "") => path;
