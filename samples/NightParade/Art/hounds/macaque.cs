#!/usr/bin/env dotnet
// Sculpt a snow monkey three times: at arm's length, across the water and from the road.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hounds/macaque.cs     Writes Assets/Hounds/macaque-near.cast, macaque-middle.cast and macaque-far.cast.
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
#:include ../../Great/SatoriBones.cs
#:include ../../Great/SatoriClay.cs
#:include ../../Great/SatoriFace.cs
#:include ../../Great/SatoriCoat.cs
#:include ../../Great/Toll.cs
#:include ../../Great/SaruBones.cs
#:include ../../Great/SaruClay.cs
#:include ../../Great/SaruFace.cs
#:include ../../Hounds/MacaqueBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;
using MantisProject.Hounds;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Hounds"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    var parts = MacaqueBody.Build(fine); string file = Path.Combine(to, $"macaque-{name}.cast"); Cast.Save(file, parts);
    Console.WriteLine($"macaque-{name}: {parts.Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
}
static string Here([CallerFilePath] string path = "") => path;
