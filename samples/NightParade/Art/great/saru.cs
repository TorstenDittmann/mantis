#!/usr/bin/env dotnet
// Sculpt Sarugami three times: at arm's length, across a clearing and far away.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/saru.cs     Writes Assets/Great/saru-near.cast, saru-middle.cast and saru-far.cast.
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
#:include ../../Great/SaruBones.cs
#:include ../../Great/SaruClay.cs
#:include ../../Great/SaruFace.cs
#:include ../../Great/SaruRobe.cs
#:include ../../Great/SaruCoat.cs
#:include ../../Great/SaruBody.cs
#:include ../../Great/TroopBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Great"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    var parts = SaruBody.Build(fine); string file = Path.Combine(to, $"saru-{name}.cast"); Cast.Save(file, parts);
    Console.WriteLine($"saru-{name}: {parts.Where(p => p.Name != "shade").Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
}
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 1.9f), ("far", 3.4f)]) { var parts = TroopBody.Build(fine); string file = Path.Combine(to, $"troop-{name}.cast"); Cast.Save(file, parts); Console.WriteLine($"troop-{name}: {parts.Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}"); }
static string Here([CallerFilePath] string path = "") => path;
