#!/usr/bin/env dotnet
// Make the abbot and his wings three times: at arm's length, across the yard and far away.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/tengu.cs     Writes Assets/Great/tengu-*.cast and wings-*.cast.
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
#:include ../../Great/TenguFace.cs
#:include ../../Great/TenguRobe.cs
#:include ../../Great/TenguBody.cs
#:include ../../Great/Wings.cs
#:include ../../Great/WingBody.cs
using System.Runtime.CompilerServices;
using MantisProject.Great;

string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "Assets", "Great"); Directory.CreateDirectory(to);
foreach (var (name, fine) in ((string, float)[])[("near", 1), ("middle", 2), ("far", 4)])
{
    foreach (var (what, parts) in ((string, Cast[])[])[("tengu", TenguBody.Build(fine)), ("wings", WingBody.Build(fine))])
    {
        string file = Path.Combine(to, $"{what}-{name}.cast"); Cast.Save(file, parts); Console.WriteLine($"{what}-{name}: {parts.Where(p => p.Name != "shade").Sum(p => p.Indices.Length / 3):N0} triangles, {new FileInfo(file).Length / 1024:N0} KB: {string.Join(", ", parts.Select(p => $"{p.Name} {p.Indices.Length / 3:N0}"))}");
    }
}
static string Here([CallerFilePath] string path = "") => path;
