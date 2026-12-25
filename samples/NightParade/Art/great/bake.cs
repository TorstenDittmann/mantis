#!/usr/bin/env dotnet
// Sculpt the giant ape three times, for the fight, for the other side of a clearing and for the wood. It takes seconds here and half a minute in a browser.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/bake.cs     Writes Assets/Great/ape-near.cast, ape-middle.cast and ape-far.cast.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../../Great/Clay.cs
#:include ../../Great/Flesh.cs
#:include ../../Great/Cast.cs
#:include ../../Great/ApeBones.cs
#:include ../../Great/ApeClay.cs
#:include ../../Great/ApeFace.cs
#:include ../../Great/ApeFinds.cs
#:include ../../Great/ApeCoat.cs
#:include ../../Great/ApeBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Great"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    var parts = ApeBody.Build(fine); string file = Path.Combine(to, $"ape-{name}.cast"); Cast.Save(file, parts);
    Console.WriteLine($"ape-{name}: {parts.Where(p => p.Name != "shade").Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
}
static string Here([CallerFilePath] string path = "") => path;
